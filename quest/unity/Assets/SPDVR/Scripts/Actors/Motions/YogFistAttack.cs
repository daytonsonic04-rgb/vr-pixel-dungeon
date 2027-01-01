// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the whole fist leaps 9 px up and smashes down on its place; as it lands, at 0.33 s, the blow falls and the screen shakes.
/// The GAME lifts the body (highest at 0.165 s, down at 0.33 s), which the film does not show: add no more than about 3 px of height here. All six fists.
/// Here: it ducks and clenches (0.06 s), shoots up and rears back with the knuckles high, turned to show its thumb (0.18 s), whips over and comes down knuckles first on the
/// victim (0.33 s), is flattened for an instant, hops back off the blow, drops on its heel, and trembles until it stands. The fingers stay shut and only jolt.
/// What hangs on it comes late: it streams behind the fall, is thrown forwards by the impact and swings out.
sealed class YogFistAttack : Motion {
	public YogFistAttack() { Length = 1; Hit = 0.33f; Calm = 0.6f; Frames = new[] { 0 }; Fps = 3; }

	// the fist itself
	static readonly Curve
		nod = new Curve(0, 0, 0.06f, 7, 0.16f, -29, 0.205f, -32, 0.33f, 21, 0.375f, 14, 0.5f, -12, 0.63f, 5, 0.77f, -2.2f, 0.92f, 0),
		yaw = new Curve(0, 0, 0.06f, -3, 0.19f, 16, 0.33f, -8, 0.37f, -7, 0.54f, 5, 0.72f, -1.5f, 0.9f, 0),
		roll = new Curve(0, 0, 0.06f, 2, 0.19f, -9, 0.33f, 5, 0.38f, 4, 0.53f, -4, 0.68f, 2, 0.84f, 0),
		tall = new Curve(0, 1, 0.055f, 0.82f, 0.14f, 1.16f, 0.2f, 1.06f, 0.28f, 1.18f, 0.305f, 1.08f, 0.337f, 0.76f, 0.37f, 0.74f, 0.46f, 1.12f, 0.57f, 0.89f, 0.69f, 1.04f, 0.82f, 0.99f, 0.93f, 1),
		up = new Curve(0, 0, 0.055f, 0, 0.15f, 2.7f, 0.21f, 3, 0.325f, 0, 0.375f, 0, 0.465f, 2, 0.56f, 0, 1, 0),
		ahead = new Curve(0, 0, 0.06f, -0.8f, 0.19f, -3.5f, 0.33f, 6, 0.375f, 6, 0.56f, 0.8f, 0.7f, -0.3f, 0.85f, 0),
		shake = new Curve(0, 0, 0.33f, 0, 0.36f, 1, 0.55f, 0.6f, 0.92f, 0),
	// fingers: below 0 clenches, above 0 jolts open; the thumb: above 0 presses
		grip = new Curve(0, 0, 0.06f, -4, 0.2f, -5, 0.32f, -5, 0.355f, 6, 0.44f, -3, 0.56f, 1.5f, 0.7f, 0),
		thumb = new Curve(0, 0, 0.06f, 4, 0.3f, 5, 0.36f, -13, 0.46f, 3, 0.58f, -3, 0.72f, 0),
	// what hangs on it, in degrees: whip for what stands up, tail for what sticks out behind; gust: how tall it is drawn
		whip = new Curve(0, 0, 0.07f, -8, 0.16f, 20, 0.27f, -38, 0.32f, -28, 0.41f, 30, 0.52f, -17, 0.65f, 9, 0.77f, -4, 0.88f, 0),
		tail = new Curve(0, 0, 0.06f, 4, 0.14f, -7, 0.22f, 3, 0.31f, -9, 0.38f, 16, 0.5f, -12, 0.63f, 6, 0.76f, -3, 0.88f, 0),
		gust = new Curve(0, 0, 0.07f, 0.15f, 0.15f, -0.3f, 0.27f, 0.4f, 0.37f, -0.28f, 0.48f, 0.38f, 0.62f, -0.12f, 0.78f, 0.04f, 0.88f, 0),
	// the light bursts as it lands
		flash = new Curve(0, 0, 0.16f, -0.3f, 0.26f, -0.2f, 0.36f, 0.5f, 0.52f, 0.1f, 0.64f, 0.18f, 0.85f, 0);

	static readonly string[] fingers = { "index1", "middle1", "ring1", "little1" }, flames = { "flame1", "flame5", "flame2", "flame3", "flame4" },
		grass = { "grass1", "grass2", "grass3", "grass4", "grass5", "grass6" }, boils = { "boil1", "boil2", "boil3", "boil4" },
		rays = { "ray1", "ray2", "ray3", "ray4", "ray5", "ray6", "ray7" },
		roots = { "root1", "root1b", "root1c", "root2", "root2b", "root2c", "root3", "root3b", "root3c" },
		shadows = { "shadow1", "shadow1b", "shadow1c", "shadow2", "shadow2b", "shadow2c", "shadow3", "shadow3b", "shadow3c", "shadow4", "shadow4b", "shadow4c" };

	public override void Pose(Poser p, float t) {
		float n = nod.At(t), r = shake.At(t);
		p["hand"].Move(0, up.At(t), ahead.At(t)); p["hand"].Squash(tall.At(t));
		// it turns round its middle; the edge that would go through the floor lifts it
		float s = Sculptor.Sin(n), c = Sculptor.Cos(n), edge = n > 0 ? 7.6f * c + 7.4f * s - 7.6f : 7 * c - 8 * s - 7;
		p["fist"].Y += Math.Max(0, edge) + (p.Has("root1") ? 0.03f * Math.Abs(n) : 0); // clods stick out below
		p["fist"].Turn(yaw.At(t) + r * 2 * Wave.Free(t, 13), n + r * 1.2f * Wave.Free(t, 17, 0.3f), roll.At(t) + r * 2.5f * Wave.Free(t, 15, 0.6f));

		float stiff = p.Has("plate") ? 0.5f : 1; // iron
		for (int i = 0; i < 4; i++) p[fingers[i]].Yaw += grip.At(t - i * 0.012f) * stiff;
		p["thumb"].Pitch += thumb.At(t);
		p["wrist"].Turn(-0.5f * yaw.At(t - 0.05f), tail.At(t), -0.6f * roll.At(t - 0.05f));

		if (p.Has("flame1")) for (int i = 0; i < 5; i++) {
			float late = t - 0.012f * i, tongue = i < 2 ? 1 : 0.8f;
			p[flames[i]].Turn(0, whip.At(late) * tongue, (i % 2 == 0 ? 9 : -9) * gust.At(late - 0.03f)); float g = gust.At(late); p[flames[i]].Size(1 - 0.25f * g, 1 + g, 1 - 0.25f * g);
		}
		if (p.Has("root1")) {
			for (int i = 0; i < 6; i++) p[grass[i]].Turn(0, whip.At(t - 0.01f * i) * 0.9f, 6 * gust.At(t - 0.05f - 0.01f * i));
			for (int i = 0; i < 9; i++) { float late = t - 0.03f * (i % 3) - 0.01f * (i / 3); p[roots[i]].Turn((i < 3 ? 10 : -10) * gust.At(late), tail.At(late) * (0.8f + 0.4f * (i % 3))); }
		}
		if (p.Has("boil1")) {
			for (int i = 0; i < 4; i++) p[boils[i]].Squash(1 + 0.8f * gust.At(t - 0.015f * i));
			p["arm1"].Turn(6 * gust.At(t - 0.03f), tail.At(t - 0.03f) * 1.1f); p["arm2"].Turn(-8 * gust.At(t - 0.05f), tail.At(t - 0.05f) * 1.3f);
		}
		if (p.Has("plate")) {
			float jolt = shake.At(t);
			p["plate"].X += 0.5f * jolt * (1 + Wave.Free(t, 14)) * 0.5f; p["plate"].Turn(3 * jolt * Wave.Free(t, 14), 4 * jolt * Wave.Free(t, 11));
			p["cuff"].Turn(0, tail.At(t - 0.03f) * 0.2f, 5 * jolt * Wave.Free(t, 12)); p["cuff"].Z += 1.2f * gust.At(t - 0.02f);
		}
		if (p.Has("ray1")) {
			for (int i = 0; i < 7; i++) { float late = t - 0.012f * Math.Abs(i - 3); bool low = i == 0 || i == 6; p[rays[i]].Pitch += whip.At(late) * 0.35f; p[rays[i]].Size(1, 1 + flash.At(late) * (low ? 0.4f : 1), 1); }
			p["halo"].Size(1 + 0.6f * flash.At(t));
		}
		if (p.Has("shadow1")) for (int i = 0; i < 12; i++) {
			float late = t - 0.03f * (i % 3) - 0.008f * (i / 3);
			p[shadows[i]].Turn((i / 3 == 1 ? 12 : i / 3 == 2 ? -12 : 0) * gust.At(late), whip.At(late) * (0.45f + 0.15f * (i % 3)));
		}
	}
}
}
