// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.Actors {

/// The room that a solid takes up, as a few small boxes for each of its moving parts. The mesh itself lives on the GPU only; with these one
/// can ask where a line leaves the body, in the pose it has at that moment.
public sealed class SolidBoxes {
	/// Size of a box, px. Finer ones follow the surface more closely and cost more to ask.
	const float Wide = 4, High = 3;
	const int Most = 12; // boxes side by side, and on top of each other, in one part

	struct Box { public Vector3 Min, Max; public static Box Empty => new Box { Min = Vector3.positiveInfinity, Max = Vector3.negativeInfinity }; }
	readonly Box[] wholes, boxes;
	readonly int[] first; // the boxes of part i: first[i] .. first[i + 1] - 1
	public int Parts => wholes.Length;
	public int Count => boxes.Length;

	SolidBoxes(Box[] wholes, Box[] boxes, int[] first) { this.wholes = wholes; this.boxes = boxes; this.first = first; }

	/// From what the extruder has just built. Runs on its thread.
	public static SolidBoxes From(SpriteExtruder x) {
		int parts = x.Rig?.Count ?? 1;
		var wholes = new Box[parts]; var first = new int[parts + 1]; var list = new List<Box>();
		for (int p = 0; p < parts; p++) wholes[p] = Box.Empty;
		for (int i = 0; i < x.VertexCount; i++) Hold(ref wholes[PartOf(x, i)], x.Vertices[i]);
		var cells = new Box[Most * Most];
		for (int p = 0; p < parts; p++) {
			first[p] = list.Count;
			var w = wholes[p];
			if (w.Min.x > w.Max.x) continue;
			int nx = Number(w.Max.x - w.Min.x, Wide), ny = Number(w.Max.y - w.Min.y, High);
			float sx = (w.Max.x - w.Min.x) / nx, sy = (w.Max.y - w.Min.y) / ny;
			for (int i = 0; i < nx * ny; i++) cells[i] = Box.Empty;
			for (int v = 0; v + 3 < x.VertexCount; v += 4) { // every face is a rectangle
				if (PartOf(x, v) != p) continue;
				var q = Box.Empty;
				for (int k = 0; k < 4; k++) Hold(ref q, x.Vertices[v + k]);
				int x0 = At(q.Min.x - w.Min.x, sx, nx), x1 = At(q.Max.x - w.Min.x, sx, nx), y0 = At(q.Min.y - w.Min.y, sy, ny), y1 = At(q.Max.y - w.Min.y, sy, ny);
				for (int b = y0; b <= y1; b++) for (int a = x0; a <= x1; a++) {
					ref var c = ref cells[b * nx + a];
					var lo = new Vector3(Mathf.Max(q.Min.x, w.Min.x + a * sx), Mathf.Max(q.Min.y, w.Min.y + b * sy), q.Min.z);
					var hi = new Vector3(Mathf.Min(q.Max.x, w.Min.x + (a + 1) * sx), Mathf.Min(q.Max.y, w.Min.y + (b + 1) * sy), q.Max.z);
					c.Min = Vector3.Min(c.Min, lo); c.Max = Vector3.Max(c.Max, hi);
				}
			}
			for (int i = 0; i < nx * ny; i++) if (cells[i].Min.x <= cells[i].Max.x) list.Add(cells[i]);
		}
		first[parts] = list.Count;
		return new SolidBoxes(wholes, list.ToArray(), first);
	}

	static int PartOf(SpriteExtruder x, int vertex) => x.Rig == null ? 0 : x.Vertices[vertex].NW;
	static void Hold(ref Box b, in VoxelVertex v) { var p = new Vector3(v.X, v.Y, v.Z); b.Min = Vector3.Min(b.Min, p); b.Max = Vector3.Max(b.Max, p); }
	static int Number(float length, float px) => Mathf.Clamp(Mathf.CeilToInt(length * SpriteExtruder.PxPerCell / px), 1, Most);
	static int At(float x, float size, int n) => size > 0 ? Mathf.Clamp((int)(x / size), 0, n - 1) : 0;

	/// The greatest t at which p + t * d leaves one of the boxes of a part, or 'best' if that is greater. All in the space of the part at rest.
	public float Leaves(int part, Vector3 p, Vector3 d, float best) {
		if (Leaves(wholes[part], p, d) <= best) return best;
		for (int i = first[part]; i < first[part + 1]; i++) best = Math.Max(best, Leaves(boxes[i], p, d));
		return best;
	}

	static float Leaves(in Box b, Vector3 p, Vector3 d) { // 0: does not meet it
		float from = 0, to = float.MaxValue;
		for (int i = 0; i < 3; i++) {
			float v = d[i], lo = b.Min[i] - p[i], hi = b.Max[i] - p[i];
			if (v > -1e-6f && v < 1e-6f) { if (lo > 0 || hi < 0) return 0; continue; }
			lo /= v; hi /= v;
			if (lo > hi) { float s = lo; lo = hi; hi = s; }
			if (lo > from) from = lo;
			if (hi < to) to = hi;
			if (from > to) return 0;
		}
		return to == float.MaxValue ? 0 : to;
	}
}
}
