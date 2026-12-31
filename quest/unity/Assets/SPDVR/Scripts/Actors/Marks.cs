// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Actors {

/// Health bars and price tags, drawn as flat quads that face the viewer.
public static class Marks {
	static readonly Color32 Ground = new Color32(0xAA, 0, 0, 255), Shield = new Color32(255, 255, 255, 255), Health = new Color32(0, 0xEE, 0, 255),
		Hurt = new Color32(0, 0x8A, 0, 255), Frame = new Color32(12, 10, 14, 255), Coin = new Color32(255, 208, 48, 255), CoinDark = new Color32(190, 130, 20, 255),
		Ink = new Color32(255, 246, 200, 255);

	/// Axes of a quad at p that faces the eye. The step towards the eye keeps stacked quads apart.
	static void Axes(Vector3 p, Vector3 eye, out Vector3 right, out Vector3 up, out Vector3 near) {
		near = eye - p;
		if (near.sqrMagnitude < 1e-6f) near = Vector3.back;
		near.Normalize();
		right = Vector3.Cross(Vector3.up, -near);
		right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
		up = Vector3.Cross(-near, right);
	}

	/// hp of ht with a shield on top, as ui/HealthBar of the original: shares are of max(hp + shield, ht). dot: health that
	/// present poison and the like will still take.
	public static void HealthBar(QuadBatch q, Vector3 p, Vector3 eye, float width, float height, int hp, int ht, int shield, float dot) {
		float all = Mathf.Max(1, Mathf.Max(hp + shield, ht));
		float health = Mathf.Clamp01(hp / all), covered = Mathf.Clamp01((hp + shield) / all);
		if (hp > 0) health = Mathf.Max(health, 1f / 16);
		Axes(p, eye, out var r, out var u, out var n);
		float w = width / 2, h = height / 2, edge = height * 0.22f;
		q.Add(p, r * (w + edge), u * (h + edge), Frame);
		Part(q, p + n * 0.004f, r, u, w, h, 0, 1, Ground);
		Part(q, p + n * 0.008f, r, u, w, h, 0, covered, Shield);
		Part(q, p + n * 0.012f, r, u, w, h, 0, health, Health);
		if (dot > 0) Part(q, p + n * 0.016f, r, u, w, h, Mathf.Max(0, health - dot), health, Hurt);
	}

	static void Part(QuadBatch q, Vector3 p, Vector3 r, Vector3 u, float w, float h, float from, float to, Color32 c) {
		if (to <= from) return;
		q.Add(p + r * (w * (from + to - 1)), r * (w * (to - from)), u * h, c);
	}

	/// An arrow head on the floor before the feet, built of steps like everything else here. dir: (x, z), unit length.
	public static void Heading(QuadBatch q, Vector3 ground, Vector2 dir, float size) {
		var f = new Vector3(dir.x, 0, dir.y); var side = new Vector3(dir.y, 0, -dir.x);
		var p = ground + f * (0.42f * size); p.y = ground.y + 0.03f;
		for (int i = 0; i < 4; i++) q.Add(p + f * (0.06f * i * size), side * (0.2f * size * (1 - i * 0.26f)), f * (0.03f * size), Guard);
	}
	static readonly Color32 Guard = new Color32(255, 176, 40, 255);

	// 3 x 5 pixel digits, one octal digit per row from the top, most significant bit on the left
	static readonly int[] digits = { 0x7B6F, 0x2C97, 0x73E7, 0x73CF, 0x5BC9, 0x79CF, 0x79EF, 0x7249, 0x7BEF, 0x7BCF };

	/// A coin and the number, centred on p. px: size of one pixel in cells.
	public static void Price(QuadBatch q, Vector3 p, Vector3 eye, int price, float px) {
		int n = 1;
		for (int v = price; v >= 10; v /= 10) n++;
		Axes(p, eye, out var r, out var u, out var near);
		r *= px; u *= px; near *= 0.004f;
		float wide = 5 + n * 4, left = -wide / 2;
		q.Add(p, r * (wide / 2 + 1), u * 3.5f, Frame);
		var c = p + near;
		q.Add(c + r * (left + 2), r * 1.5f, u * 2.5f, Coin);
		q.Add(c + r * (left + 2), r * 2f, u * 1.5f, Coin);
		q.Add(c + near + r * (left + 2), r * 0.5f, u * 1.5f, CoinDark);
		int rest = price;
		for (int i = n - 1; i >= 0; i--, rest /= 10) {
			int bits = digits[rest % 10];
			float x0 = left + 5 + i * 4;
			for (int row = 0; row < 5; row++) {
				int b = bits >> (4 - row) * 3 & 7;
				// runs of lit pixels
				for (int x = 0; x < 3; x++) {
					if ((b & 4 >> x) == 0) continue;
					int e = x + 1;
					while (e < 3 && (b & 4 >> e) != 0) e++;
					q.Add(c + r * (x0 + (x + e) * 0.5f) + u * (2 - row), r * ((e - x) * 0.5f), u * 0.5f, Ink);
					x = e;
				}
			}
		}
	}
	/// For tests: the pixels of a digit, 15 bits.
	public static int Digit(int d) => digits[d];
}
}
