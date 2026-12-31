// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Fx {

/// The few small meshes that all instanced effects are made of. Unit size, centred.
public static class FxMeshes {
	static Mesh quad, cube, slab, ball;

	public static Mesh Quad => quad != null ? quad : quad = MakeSlab("fx quad", 1);
	/// Parallel copies of a picture: seen from the side it has a thickness, so flat pixel art reads as a solid piece.
	public static Mesh Slab => slab != null ? slab : slab = MakeSlab("fx slab", 5);
	public static Mesh Cube => cube != null ? cube : cube = MakeCube();
	public static Mesh Ball => ball != null ? ball : ball = MakeBall(16, 10);

	static Mesh Make(string name, Vector3[] v, Vector3[] n, Vector2[] uv, int[] t) {
		var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
		m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
		m.UploadMeshData(true);
		return m;
	}

	static Mesh MakeSlab(string name, int layers) {
		var v = new Vector3[layers * 4]; var n = new Vector3[layers * 4]; var uv = new Vector2[layers * 4];
		var t = new int[layers * 6];
		for (int l = 0; l < layers; l++) {
			float z = layers == 1 ? 0 : l / (layers - 1f) - 0.5f;
			for (int i = 0; i < 4; i++) {
				float x = i & 1, y = i >> 1;
				v[l * 4 + i] = new Vector3(x - 0.5f, y - 0.5f, z);
				n[l * 4 + i] = new Vector3(0, 0, -1);
				uv[l * 4 + i] = new Vector2(x, y);
			}
			int a = l * 4, k = l * 6;
			t[k] = a; t[k + 1] = a + 2; t[k + 2] = a + 1; t[k + 3] = a + 1; t[k + 4] = a + 2; t[k + 5] = a + 3;
		}
		return Make(name, v, n, uv, t);
	}

	static Mesh MakeCube() {
		var v = new Vector3[24]; var n = new Vector3[24]; var uv = new Vector2[24]; var t = new int[36];
		for (int f = 0; f < 6; f++) {
			int axis = f >> 1;
			float s = (f & 1) == 0 ? -1 : 1;
			Vector3 z = Vector3.zero, x = Vector3.zero;
			z[axis] = s; x[(axis + 1) % 3] = 1;
			Vector3 y = Vector3.Cross(z, x);
			for (int i = 0; i < 4; i++) {
				float a = (i & 1) - 0.5f, b = (i >> 1) - 0.5f;
				v[f * 4 + i] = z * 0.5f + x * a + y * b;
				n[f * 4 + i] = z;
				uv[f * 4 + i] = new Vector2(a + 0.5f, b + 0.5f);
			}
			// clockwise seen from outside, whichever way the face points
			int k = f * 6, o = f * 4;
			t[k] = o; t[k + 1] = o + 1; t[k + 2] = o + 2; t[k + 3] = o + 1; t[k + 4] = o + 3; t[k + 5] = o + 2;
			if (Vector3.Dot(Vector3.Cross(v[o + 1] - v[o], v[o + 2] - v[o]), z) < 0) {
				t[k + 1] = o + 2; t[k + 2] = o + 1; t[k + 4] = o + 2; t[k + 5] = o + 3;
			}
		}
		return Make("fx cube", v, n, uv, t);
	}

	static Mesh MakeBall(int around, int rows) {
		int w = around + 1;
		var v = new Vector3[w * (rows + 1)]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length];
		var t = new int[around * rows * 6];
		for (int r = 0, i = 0; r <= rows; r++)
			for (int a = 0; a < w; a++, i++) {
				float p = Mathf.PI * r / rows, q = 2 * Mathf.PI * a / around;
				n[i] = new Vector3(Mathf.Sin(p) * Mathf.Cos(q), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(q));
				v[i] = n[i] * 0.5f;
				uv[i] = new Vector2((float)a / around, 1 - (float)r / rows);
			}
		for (int r = 0, k = 0; r < rows; r++)
			for (int a = 0; a < around; a++) {
				int i = r * w + a;
				t[k++] = i; t[k++] = i + 1; t[k++] = i + w;
				t[k++] = i + 1; t[k++] = i + w + 1; t[k++] = i + w;
			}
		return Make("fx ball", v, n, uv, t);
	}
}
}
