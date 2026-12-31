// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.UI {

/// The hall in which the menus hang: a round chamber of rough stone, eight pillars with torches, and the way down
/// behind the panel. One mesh, one material; the light is computed once into the vertices.
public sealed class Lobby {
	const float Radius = 5.6f, Height = 4.6f, Block = 0.4f;
	readonly GameObject go;
	readonly Mesh mesh;
	readonly Material mat;
	readonly Texture2D stone;

	readonly List<Vector3> pos = new List<Vector3>(); readonly List<Color> col = new List<Color>();
	readonly List<Vector2> uv = new List<Vector2>(), sway = new List<Vector2>(); readonly List<int> tri = new List<int>();
	readonly List<Vector3> torches = new List<Vector3>();
	readonly System.Random rnd = new System.Random(7);

	public Lobby(Transform parent) {
		go = new GameObject("Lobby");
		go.transform.SetParent(parent, false);
		mat = UiAssets.LobbyMaterial();
		mat.mainTexture = stone = Stone();
		mesh = new Mesh { name = "Lobby", hideFlags = HideFlags.DontSave };
		Build();
		mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
		mesh.SetVertices(pos); mesh.SetColors(col); mesh.SetUVs(0, uv); mesh.SetUVs(1, sway); mesh.SetTriangles(tri, 0);
		mesh.RecalculateBounds();
		go.AddComponent<MeshFilter>().sharedMesh = mesh;
		var r = go.AddComponent<MeshRenderer>();
		r.sharedMaterial = mat;
		r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		r.receiveShadows = false;
		go.SetActive(false);
	}

	public int Triangles => tri.Count / 3;
	public bool Visible { get => go.activeSelf; set { if (go.activeSelf != value) go.SetActive(value); } }
	/// The panel hangs before the stairs, wherever the player looks from.
	public void Face(float yaw, Vector3 centre) {
		go.transform.localRotation = UiPose.Look(yaw, 0);
		go.transform.localPosition = new Vector3(centre.x, 0, centre.z);
	}

	/// Stone blocks, 64x64, four 16 px tiles in different shapes.
	Texture2D Stone() {
		const int n = 64;
		var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave, name = "Lobby stone" };
		var c = new Color32[n * n];
		for (int y = 0; y < n; y++)
			for (int x = 0; x < n; x++) {
				int row = y / 8, shift = (row & 1) * 8, bx = (x + shift) % 16, by = y % 8;
				bool joint = bx == 0 || by == 0, light = by == 7 || bx == 1;
				int block = ((x + shift) % n) / 16 * 7 + row * 13;
				float v = joint ? 0.42f : 0.74f + (block * 37 % 11) * 0.014f + (light ? 0.1f : 0) + (float)rnd.NextDouble() * 0.09f;
				byte b = (byte)(Mathf.Clamp01(v) * 255);
				c[y * n + x] = new Color32(b, b, (byte)Mathf.Min(255, b + 5), 255);
			}
		t.SetPixels32(c);
		t.Apply(true, true);
		return t;
	}

	void Build() {
		const int sides = 32, pillars = 8;
		for (int i = 0; i < pillars; i++) {
			float a = 2 * Mathf.PI * (i + 0.5f) / pillars;
			torches.Add(new Vector3(Mathf.Sin(a) * (Radius - 0.95f), 2.05f, Mathf.Cos(a) * (Radius - 0.95f)));
		}
		var wall = new Color(0.46f, 0.47f, 0.52f);
		// the wall with an opening ahead (+z), in courses so that the light has vertices to live in
		for (int i = 0; i < sides; i++) {
			float a = 2 * Mathf.PI * (i - 0.5f) / sides, b = 2 * Mathf.PI * (i + 0.5f) / sides;
			bool gate = i <= 1 || i == sides - 1;
			for (int k = 0; k < 9; k++) {
				float y0 = Height * k / 9, y1 = Height * (k + 1) / 9;
				if (gate && y1 < 3.1f) continue;
				var p = On(a, Radius); var q = On(b, Radius);
				Face(p + Up(y1), q + Up(y1), q + Up(y0), p + Up(y0), -(p + q).normalized, wall, 0);
			}
		}
		// floor and vault
		var floor = new Color(0.40f, 0.41f, 0.45f);
		for (float x = -Radius; x < Radius; x += Block * 1.5f)
			for (float z = -Radius; z < Radius + 2.4f; z += Block * 1.5f) {
				float s = Block * 1.5f, cx = x + s / 2, cz = z + s / 2;
				bool corridor = Mathf.Abs(cx) < 1.7f && cz > 0;
				if (cx * cx + cz * cz > (Radius + 0.5f) * (Radius + 0.5f) && !corridor) continue;
				if (corridor && cz > Radius - 0.2f) continue; // the stairs start here
				float h = (float)rnd.NextDouble() * 0.02f, shade = 0.88f + (float)rnd.NextDouble() * 0.2f;
				Face(new Vector3(x, h, z + s), new Vector3(x + s, h, z + s), new Vector3(x + s, h, z), new Vector3(x, h, z), Vector3.up, floor * shade, 0);
			}
		// what shows in the joints between the slabs, and the dark at the end of the stairs
		var dark = new Color(0.05f, 0.05f, 0.06f);
		float e = Radius + 0.6f, end = Radius + 3.2f;
		Face(new Vector3(-e, -0.02f, Radius - 0.3f), new Vector3(e, -0.02f, Radius - 0.3f), new Vector3(e, -0.02f, -e), new Vector3(-e, -0.02f, -e), Vector3.up, dark, 0);
		Face(new Vector3(-2, 4, end), new Vector3(2, 4, end), new Vector3(2, -4, end), new Vector3(-2, -4, end), Vector3.back, dark * 0.3f, 0);
		Face(new Vector3(-2, 3.05f, end), new Vector3(2, 3.05f, end), new Vector3(2, 3.05f, Radius), new Vector3(-2, 3.05f, Radius), Vector3.down, dark, 0);
		for (int i = 0; i < sides; i++) {
			float a = 2 * Mathf.PI * (i - 0.5f) / sides, b = 2 * Mathf.PI * (i + 0.5f) / sides;
			float r0 = Radius, y0 = Height;
			for (int k = 1; k <= 4; k++) {
				float r1 = Radius * (1 - k / 4f), y1 = Height + 1.4f * Mathf.Sin(k / 4f * Mathf.PI / 2);
				Vector3 p0 = On(a, r0) + Up(y0), q0 = On(b, r0) + Up(y0), p1 = On(a, r1) + Up(y1), q1 = On(b, r1) + Up(y1);
				Face(p1, q1, q0, p0, Vector3.down, wall * 0.8f, 0);
				r0 = r1; y0 = y1;
			}
		}
		// stairs down into the dark
		for (int i = 0; i < 9; i++) {
			float z = Radius - 0.3f + i * 0.35f, y = -0.2f * (i + 1);
			Box(new Vector3(0, y, z + 0.175f), new Vector3(2.4f, 0.4f, 0.35f), floor * (1 - i * 0.09f), 0);
		}
		for (int s = -1; s <= 1; s += 2) {
			Box(new Vector3(s * 1.5f, 1.2f, Radius + 0.1f), new Vector3(0.55f, 3.8f, 0.7f), wall * 1.25f, 0);
			for (int k = 0; k < 5; k++) Box(new Vector3(s * 1.4f, 0.1f, Radius + 0.75f + k * 0.6f), new Vector3(0.3f, 6.4f, 0.6f), wall * (0.7f - k * 0.13f), 0);
		}
		Box(new Vector3(0, 3.25f, Radius + 0.1f), new Vector3(3.6f, 0.5f, 0.8f), wall * 1.3f, 0);
		Box(new Vector3(0, 3.3f, Radius - 0.3f), new Vector3(0.5f, 0.6f, 0.2f), wall * 1.5f, 0);
		// pillars, each with a torch turned to the middle
		for (int i = 0; i < pillars; i++) {
			float a = 2 * Mathf.PI * (i + 0.5f) / pillars;
			Vector3 at = On(a, Radius - 0.55f), inward = -On(a, 1);
			for (int k = 0; k < 6; k++) Box(at + Up(0.35f + k * 0.72f), new Vector3(0.52f, 0.72f, 0.52f), wall * 1.1f, a);
			Box(at + Up(0.12f), new Vector3(0.8f, 0.24f, 0.8f), wall * 1.2f, a);
			Box(at + Up(4.3f), new Vector3(0.8f, 0.3f, 0.8f), wall * 1.2f, a);
			Vector3 t = at + inward * 0.4f;
			Box(t + Up(1.72f), new Vector3(0.07f, 0.44f, 0.07f), new Color(0.35f, 0.2f, 0.1f), a);
			Box(t + Up(1.92f), new Vector3(0.14f, 0.07f, 0.14f), new Color(0.3f, 0.3f, 0.32f), a);
			float phase = i * 1.9f;
			Glow(t + Up(2.02f), 0.13f, new Color(3.2f, 1.05f, 0.18f), a, 0.006f, phase);
			Glow(t + Up(2.12f), 0.10f, new Color(3.6f, 1.9f, 0.4f), a, 0.014f, phase);
			Glow(t + Up(2.21f), 0.06f, new Color(3.8f, 2.8f, 1.0f), a, 0.024f, phase);
		}
	}

	static Vector3 On(float a, float r) => new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
	static Vector3 Up(float y) => new Vector3(0, y, 0);

	/// Warm light of the torches on a point, and a cold one from below the stairs.
	Color Light(Vector3 p, Vector3 n, out float share) {
		var c = new Color(0.07f, 0.08f, 0.14f);
		float warm = 0;
		foreach (var t in torches) {
			Vector3 d = t - p;
			float r2 = d.sqrMagnitude + 0.12f, facing = Mathf.Max(0, Vector3.Dot(n, d / Mathf.Sqrt(r2))) * 0.8f + 0.2f;
			warm += facing * 1.7f / (0.3f + r2 * 1.7f);
		}
		c += new Color(1.0f, 0.56f, 0.24f) * warm;
		share = warm / (warm + 0.15f);
		return c;
	}

	void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color color, float phase) {
		// front side towards n
		if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0) { var x = b; b = d; d = x; }
		int i = pos.Count;
		Vector3 u = Mathf.Abs(n.y) > 0.7f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized, v = Mathf.Abs(n.y) > 0.7f ? Vector3.forward : Vector3.up;
		Add(a, n, color, u, v); Add(b, n, color, u, v); Add(c, n, color, u, v); Add(d, n, color, u, v);
		tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
	}

	void Add(Vector3 p, Vector3 n, Color color, Vector3 u, Vector3 v) {
		var l = Light(p, n, out float share);
		var c = new Color(color.r * l.r, color.g * l.g, color.b * l.b, share);
		pos.Add(p); col.Add(c); sway.Add(Vector2.zero);
		uv.Add(new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) / 1.6f); // 16 px = 0.4 m
	}

	void Box(Vector3 at, Vector3 size, Color color, float turn) {
		var r = UiPose.Look(turn * Mathf.Rad2Deg, 0);
		Vector3 x = r * Vector3.right * size.x / 2, y = Vector3.up * size.y / 2, z = r * Vector3.forward * size.z / 2;
		Face(at + x + y - z, at + x + y + z, at + x - y + z, at + x - y - z, x.normalized, color, 0);
		Face(at - x + y - z, at - x + y + z, at - x - y + z, at - x - y - z, -x.normalized, color, 0);
		Face(at - x + y - z, at + x + y - z, at + x + y + z, at - x + y + z, Vector3.up, color, 0);
		Face(at - x - y - z, at + x - y - z, at + x - y + z, at - x - y + z, Vector3.down, color, 0);
		Face(at - x + y + z, at + x + y + z, at + x - y + z, at - x - y + z, z.normalized, color, 0);
		Face(at - x + y - z, at + x + y - z, at + x - y - z, at - x - y - z, -z.normalized, color, 0);
	}

	/// A block of flame: bright by itself, and it moves.
	void Glow(Vector3 at, float size, Color c, float turn, float amount, float phase) {
		int from = pos.Count;
		Box(at, Vector3.one * size, Color.white, turn);
		for (int i = from; i < pos.Count; i++) { col[i] = new Color(c.r, c.g, c.b, 1); sway[i] = new Vector2(amount, phase); uv[i] = new Vector2(0.14f, 0.06f); }
	}

	public void Dispose() { UiAssets.Kill(mesh); UiAssets.Kill(mat); UiAssets.Kill(stone); UiAssets.Kill(go); }
}
}
