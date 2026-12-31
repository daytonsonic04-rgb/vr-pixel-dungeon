// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.UI {

/// A position and rotation in rig space. Uses only managed math, so the logic also runs outside Unity.
public struct UiPose {
	public Vector3 Pos;
	public Quaternion Rot;
	public UiPose(Vector3 pos, Quaternion rot) { Pos = pos; Rot = rot; }

	public Vector3 ToLocal(Vector3 p) => new Quaternion(-Rot.x, -Rot.y, -Rot.z, Rot.w) * (p - Pos);
	public Vector3 DirToLocal(Vector3 d) => new Quaternion(-Rot.x, -Rot.y, -Rot.z, Rot.w) * d;
	public Vector3 ToParent(Vector3 p) => Pos + Rot * p;

	/// Unit vector for a yaw (right positive) and pitch (up positive) in degrees.
	public static Vector3 Dir(float yaw, float pitch) {
		float y = yaw * Mathf.Deg2Rad, p = pitch * Mathf.Deg2Rad, c = Mathf.Cos(p);
		return new Vector3(Mathf.Sin(y) * c, Mathf.Sin(p), Mathf.Cos(y) * c);
	}

	/// The rotation whose forward axis is Dir(yaw, pitch), without roll.
	public static Quaternion Look(float yaw, float pitch) {
		float y = yaw * 0.5f * Mathf.Deg2Rad, x = -pitch * 0.5f * Mathf.Deg2Rad;
		float sy = Mathf.Sin(y), cy = Mathf.Cos(y), sx = Mathf.Sin(x), cx = Mathf.Cos(x);
		return new Quaternion(cy * sx, sy * cx, -sy * sx, cy * cx);
	}

	public static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
	public static float PitchOf(Vector3 d) => Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg;

	/// A pose at a point, facing the eye.
	public static UiPose Facing(Vector3 at, Vector3 eye) {
		Vector3 d = at - eye;
		return new UiPose(at, Look(YawOf(d), PitchOf(d)));
	}
}

/// A flat or cylindrically bent sheet. Panel space: x right along the sheet, y up, z away from the reader; the sheet
/// goes through the origin and its sides come towards the reader when Radius > 0.
public struct SheetGeometry {
	public float Radius; // metres; 0 = flat

	public SheetGeometry(float radius) { Radius = radius; }

	/// Point on the sheet, or at a depth behind (+) or before (-) it.
	public Vector3 Point(float s, float y, float depth = 0) {
		if (Radius <= 0) return new Vector3(s, y, depth);
		float a = s / Radius, r = Radius + depth;
		return new Vector3(r * Mathf.Sin(a), y, r * Mathf.Cos(a) - Radius);
	}

	/// Sheet coordinates (s, y) and signed depth of a point: negative is on the reader's side.
	public Vector3 Unroll(Vector3 p) {
		if (Radius <= 0) return p;
		float z = p.z + Radius;
		return new Vector3(Mathf.Atan2(p.x, z) * Radius, p.y, Mathf.Sqrt(p.x * p.x + z * z) - Radius);
	}

	/// Hits the endless sheet from the reader's side. dir must be normalised; t is the distance.
	public bool Raycast(Vector3 o, Vector3 dir, out Vector2 at, out float t) {
		at = default; t = 0;
		if (Radius <= 0) {
			if (dir.z < 1e-4f || o.z > 0) return false;
			t = -o.z / dir.z;
			at = new Vector2(o.x + dir.x * t, o.y + dir.y * t);
			return true;
		}
		float oz = o.z + Radius, a = dir.x * dir.x + dir.z * dir.z;
		if (a < 1e-6f) return false;
		float b = o.x * dir.x + oz * dir.z, c = o.x * o.x + oz * oz - Radius * Radius;
		float disc = b * b - a * c;
		if (disc < 0) return false;
		t = (-b + Mathf.Sqrt(disc)) / a; // leaving the cylinder: its inner side faces the reader
		if (t <= 0) return false;
		float x = o.x + dir.x * t, z = oz + dir.z * t;
		if (z <= 0) return false; // the half behind the reader
		at = new Vector2(Mathf.Atan2(x, z) * Radius, o.y + dir.y * t);
		return true;
	}
}

/// How a rectangle of surface pixels (y down) lies on a sheet: pixel Ref is the origin, Mpp metres per pixel.
public struct PixelSheet {
	public SheetGeometry Sheet;
	public Vector2 Ref;
	public float Mpp;

	public Vector2 ToSheet(float px, float py) => new Vector2((px - Ref.x) * Mpp, (Ref.y - py) * Mpp);
	public Vector2 ToPixels(Vector2 s) => new Vector2(s.x / Mpp + Ref.x, Ref.y - s.y / Mpp);
	public Vector3 PixelPoint(float px, float py, float depth = 0) {
		var s = ToSheet(px, py);
		return Sheet.Point(s.x, s.y, depth);
	}
}

public struct PxRect {
	public float X, Y, W, H;
	public PxRect(float x, float y, float w, float h) { X = x; Y = y; W = w; H = h; }
	public float Right => X + W;
	public float Bottom => Y + H;
	public bool Contains(float x, float y) => x >= X && y >= Y && x < X + W && y < Y + H;
	public bool Overlaps(in PxRect o) => X < o.X + o.W && o.X < X + W && Y < o.Y + o.H && o.Y < Y + H;
	public bool Same(in PxRect o) => X == o.X && Y == o.Y && W == o.W && H == o.H;
}

/// Cuts a rectangle into cells: along the edges of the rectangles lying over it, which leave holes, and into columns
/// narrow enough for the curve.
public static class PanelCutter {
	static readonly List<float> xs = new List<float>(64), ys = new List<float>(32);

	/// Calls nothing and allocates nothing after warm-up; the cells are appended to result.
	public static void Cut(in PxRect r, List<PxRect> over, float maxColumn, List<PxRect> result) {
		xs.Clear(); ys.Clear();
		xs.Add(r.X); xs.Add(r.Right); ys.Add(r.Y); ys.Add(r.Bottom);
		if (over != null)
			for (int i = 0; i < over.Count; i++) {
				var o = over[i];
				if (!r.Overlaps(o)) continue;
				AddInside(xs, o.X, r.X, r.Right); AddInside(xs, o.Right, r.X, r.Right);
				AddInside(ys, o.Y, r.Y, r.Bottom); AddInside(ys, o.Bottom, r.Y, r.Bottom);
			}
		if (maxColumn > 0) {
			int n = Mathf.CeilToInt(r.W / maxColumn);
			for (int i = 1; i < n; i++) AddInside(xs, r.X + r.W * i / n, r.X, r.Right);
		}
		xs.Sort(); ys.Sort();
		for (int j = 0; j + 1 < ys.Count; j++)
			for (int i = 0; i + 1 < xs.Count; i++) {
				float w = xs[i + 1] - xs[i], h = ys[j + 1] - ys[j];
				if (w < 1e-3f || h < 1e-3f) continue;
				float cx = xs[i] + w * 0.5f, cy = ys[j] + h * 0.5f;
				bool hole = false;
				if (over != null) for (int k = 0; k < over.Count && !hole; k++) hole = over[k].Contains(cx, cy);
				if (!hole) result.Add(new PxRect(xs[i], ys[j], w, h));
			}
	}

	static void AddInside(List<float> l, float v, float min, float max) { if (v > min && v < max) l.Add(v); }
}
}
