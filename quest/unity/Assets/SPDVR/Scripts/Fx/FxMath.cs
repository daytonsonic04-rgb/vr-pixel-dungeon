// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Fx {

/// Allocation-free helpers written in managed code, so they also run in tests without the engine.
public static class FxMath {
	/// How far (px, to the right) a number must move to stand beside its icon. FloatingText.java: its width, w, is that of the
	/// words and of the icon less half a pixel; the icon is flush with the left or the right end.
	public static float BesideIcon(float x, float w, float iconX, float iconW) {
		float words = w - iconW + 0.5f, apart = (words + iconW) / 2 - 0.5f;
		return iconX + (iconX - x > words / 2 ? -apart : apart) - x;
	}

	/// 0..1 from an id and a salt; the same inputs always give the same number.
	public static float Hash(uint id, uint salt) {
		uint h = id * 2654435761u ^ salt * 2246822519u;
		h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
		return (h & 0xFFFFFF) / 16777216f;
	}

	public static float Smooth(float a, float b, float x) {
		float t = Mathf.Clamp01((x - a) / (b - a));
		return t * t * (3 - 2 * t);
	}

	/// Rotation whose axes are the given orthonormal, left-handed basis (x right, y up, z forward).
	public static Quaternion FromBasis(Vector3 x, Vector3 y, Vector3 z) {
		float trace = x.x + y.y + z.z;
		if (trace > 0) {
			float s = Mathf.Sqrt(trace + 1) * 2;
			return new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, s / 4);
		}
		if (x.x > y.y && x.x > z.z) {
			float s = Mathf.Sqrt(1 + x.x - y.y - z.z) * 2;
			return new Quaternion(s / 4, (y.x + x.y) / s, (z.x + x.z) / s, (y.z - z.y) / s);
		}
		if (y.y > z.z) {
			float s = Mathf.Sqrt(1 + y.y - x.x - z.z) * 2;
			return new Quaternion((y.x + x.y) / s, s / 4, (z.y + y.z) / s, (z.x - x.z) / s);
		}
		float q = Mathf.Sqrt(1 + z.z - x.x - y.y) * 2;
		return new Quaternion((z.x + x.z) / q, (z.y + y.z) / q, s4(q), (x.y - y.x) / q);
	}
	static float s4(float s) => s / 4;

	/// A picture at 'at' that faces 'head': its x axis is the viewer's right and y stays as upright as possible.
	public static Quaternion Face(Vector3 at, Vector3 head) {
		Vector3 z = at - head; // a quad seen from its -z side
		float m = z.magnitude;
		if (m < 1e-4f) return new Quaternion(0, 0, 0, 1);
		z /= m;
		Vector3 x = new Vector3(z.z, 0, -z.x); // up cross z
		float l = Mathf.Sqrt(x.x * x.x + x.z * x.z);
		if (l < 1e-3f) return FromBasis(new Vector3(1, 0, 0), new Vector3(0, 0, z.y > 0 ? -1 : 1), new Vector3(0, z.y > 0 ? 1 : -1, 0));
		x /= l;
		return FromBasis(x, Vector3.Cross(z, x), z);
	}

	/// The same, turning about the vertical axis only.
	public static Quaternion FaceYaw(Vector3 at, Vector3 head) { head.y = at.y; return Face(at, head); }

	/// The viewer's right at a point, horizontal.
	public static Vector3 RightAt(Vector3 at, Vector3 head) {
		float zx = at.x - head.x, zz = at.z - head.z;
		float l = Mathf.Sqrt(zx * zx + zz * zz);
		return l < 1e-4f ? new Vector3(1, 0, 0) : new Vector3(zz / l, 0, -zx / l);
	}

	/// x runs along 'axis' (unit length) and the flat side turns about it towards the head: beams and lightning.
	public static Quaternion Axial(Vector3 axis, Vector3 at, Vector3 head) {
		Vector3 z = at - head;
		z -= axis * Vector3.Dot(z, axis);
		float m = z.magnitude;
		if (m < 1e-4f) { z = Mathf.Abs(axis.y) < 0.9f ? new Vector3(0, 1, 0) : new Vector3(1, 0, 0); z -= axis * Vector3.Dot(z, axis); m = z.magnitude; }
		z /= m;
		return FromBasis(axis, Vector3.Cross(z, axis), z);
	}

	/// Rotation about the local z axis, counterclockwise seen from -z with x to the right... in degrees.
	public static Quaternion Roll(float degrees) {
		float a = degrees * Mathf.Deg2Rad / 2;
		return new Quaternion(0, 0, Mathf.Sin(a), Mathf.Cos(a));
	}
	public static Quaternion Yaw(float degrees) {
		float a = degrees * Mathf.Deg2Rad / 2;
		return new Quaternion(0, Mathf.Sin(a), 0, Mathf.Cos(a));
	}
	public static Quaternion Pitch(float degrees) {
		float a = degrees * Mathf.Deg2Rad / 2;
		return new Quaternion(Mathf.Sin(a), 0, 0, Mathf.Cos(a));
	}
	/// A picture lying on the floor: its x axis is world x, its y axis world +z, visible from above.
	public static readonly Quaternion Flat = Pitch(90);
}
}
