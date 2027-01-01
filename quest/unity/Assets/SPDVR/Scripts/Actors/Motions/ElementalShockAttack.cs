// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: turns white-hot and small, swells, then is at its largest with the mouth wide open (0.2 s), and the blow lands; lightning springs over
/// to others nearby.
///
/// Here, 0.75 s, all in snaps, as the idle:
/// 0-0.11 s: it flares white-hot, jerks back and down and shrinks, leaning away; all six bolts fold back along the ball, sparks are sucked in, short arcs
/// run over it and it trembles more and more, while it already swells and the mouth begins to open.
/// 0.11-0.2 s: one single jerk forwards, stretched, mouth wide open. The bolts whip round from behind and stab ahead like a crown of fangs, two over the
/// brow, two at the temples, two from below, and the fork of lightning strikes out of the mouth link by link; its tip arrives at the hit.
/// To 0.34 s: it stands there and glares. The fork flashes three times, each time another zigzag and a shorter one; the arcs flash with it, at first ahead, then
/// wider, at last to the sides: to those who stand nearby. Sparks burst off.
/// Meanwhile it is thrown back in two jerks with a halt between, splutters hot and cool, and shuts its mouth.
/// 0.38-0.55 s: spent: the bolts hang down limp, the eyes squint, the ball sags. Then one bolt after the other springs out again, a little too far, and it hums on.
sealed class ElementalShockAttack : Motion {
	public ElementalShockAttack() { Length = 0.75f; Hit = 0.2f; Calm = 0; Frames = new[] { 4, 5, 6, 0 }; Fps = 15; }

	// two points close together: a snap
	static readonly Curve
		ahead = new Curve(0, 0, 0.055f, -2.2f, 0.11f, -2.8f, 0.2f, 4, 0.245f, 3.8f, 0.275f, 1.4f, 0.325f, 1.5f, 0.355f, -1.3f, 0.41f, -1.1f, 0.56f, 0.2f, 0.66f, 0),
		height = new Curve(0, 0, 0.055f, -0.6f, 0.11f, -0.9f, 0.2f, 1, 0.245f, 0.9f, 0.275f, 0.9f, 0.325f, 0.7f, 0.355f, 0.5f, 0.48f, -1, 0.59f, 0.5f, 0.68f, 0),
		bow = new Curve(0, 0, 0.06f, -11, 0.11f, -13, 0.2f, 6, 0.245f, 5, 0.275f, -9, 0.325f, -6, 0.355f, -13, 0.48f, 9, 0.6f, -3, 0.7f, 0),
		lean = new Curve(0, 0, 0.06f, -5, 0.14f, -7, 0.2f, 2, 0.245f, 2, 0.275f, 9, 0.325f, 8, 0.355f, -7, 0.42f, -6, 0.56f, 2, 0.68f, 0),
		size = new Curve(0, 1, 0.055f, 0.87f, 0.09f, 0.9f, 0.14f, 1, 0.2f, 1.14f, 0.245f, 1.12f, 0.34f, 1.04f, 0.45f, 0.95f, 0.59f, 1.03f, 0.7f, 1),
		stretch = new Curve(0, 1, 0.055f, 0.94f, 0.11f, 0.92f, 0.17f, 1.13f, 0.205f, 1.03f, 0.245f, 1, 0.28f, 0.92f, 0.34f, 1, 0.7f, 1),
		mouth = new Curve(0.06f, 0.25f, 0.13f, 0.5f, 0.19f, 1.2f, 0.25f, 1.15f, 0.34f, 0.3f),
		tremble = new Curve(0, 0, 0.14f, 0.5f, 0.17f, 0, 0.2f, 0.1f, 0.215f, 0.4f, 0.34f, 0.3f, 0.42f, 0, 0.75f, 0),
		fold = new Curve(0, 0, 0.065f, 1, 0.09f, 1, 0.17f, 0),
		stab = new Curve(0.09f, 0, 0.2f, 1, 0.3f, 0.95f, 0.37f, 0),
		limp = new Curve(0.3f, 0, 0.39f, 1, 0.5f, 1.08f, 0.57f, -0.22f, 0.64f, 0.07f, 0.69f, 0),
		reach = new Curve(0, 1, 0.065f, 0.5f, 0.1f, 0.45f, 0.15f, 0.8f, 0.2f, 1.45f, 0.235f, 1.4f, 0.25f, 1.1f, 0.27f, 1.4f, 0.3f, 1.2f, 0.35f, 0.8f, 0.42f, 1.1f, 0.5f, 1.05f, 0.57f, 1.3f, 0.64f, 0.93f, 0.69f, 1);

	static readonly string[] bolt = { "bolt1", "bolt2", "bolt3", "bolt4", "bolt5", "bolt6" }, boltB = { "bolt1b", "bolt2b", "bolt3b", "bolt4b", "bolt5b", "bolt6b" },
		boltC = { "bolt1c", "bolt2c", "bolt3c", "bolt4c", "bolt5c", "bolt6c" }, arc = { "arc1", "arc2", "arc3", "arc4", "arc5", "arc6", "arc7", "arc8" },
		spark = { "spark1", "spark2", "spark3", "spark4" };
	// where the bolts point: as the model builds them, folded back, stabbing ahead, limp; in degrees, pitch > 0 down
	static readonly float[] yaw0 = { 90, -90, 90, -90, 145, -145 }, pitch0 = { -34, -16, 16, 34, -15, -15 }, roll0 = { 0, 35, 70, 105, 0, 0 },
		yawFold = { 155, -160, 150, -155, 185, -180 }, pitchFold = { -40, -25, 20, 35, -30, 5 },
		yawStab = { 38, -44, 40, -34, 12, -15 }, pitchStab = { -32, -24, 24, 32, -36, -31 },
		yawLimp = { 112, -100, 96, -112, 155, -146 }, pitchLimp = { 52, 60, 64, 58, 40, 50 };
	// how far the foot of a bolt slides over the ball for the stab
	static readonly float[] slideX = { -0.3f, 0.3f, -1, 1.2f, -0.6f, 0.4f }, slideY = { 0.6f, 1, -1.6f, -1, 2.6f, 2.4f }, slideZ = { 0.6f, 0.6f, 0.8f, 0.8f, 3, 3 };
	static readonly float[] early = { 0.004f, 0.01f, 0.014f, 0, 0.02f, 0.017f }, late = { 0, 0.03f, 0.014f, 0.045f, 0.05f, 0.022f };

	static bool In(float t, float from, float to) => t >= from && t < to;
	static float Mix(float a, float b, float k) => a + (b - a) * k;
	/// 0..1, another for every n and which.
	static float Any(int n, int which) {
		unchecked {
			uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
			return (h & 0xffff) / 65535f;
		}
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, shake = tremble.At(t), side = p.Seed < 0.5f ? 1 : -1, big = size.At(t), slim = stretch.At(t);
		int n = (int)(time * 30), blow = (int)((time - t) * 20 + 0.5f); // n: another 30 times a second; blow: another for every attack

		ref var ball = ref p["ball"];
		ball.Move(Wave.Flicker(time, 6.1f, 1) * shake, height.At(t) + Wave.Flicker(time, 6.7f, 2) * shake, ahead.At(t) + Wave.Flicker(time, 5.7f, 3) * shake * 0.4f);
		ball.Turn(side * lean.At(t) * 0.8f + Wave.Flicker(time, 5.3f, 4) * shake * 5, bow.At(t), side * lean.At(t) + Wave.Flicker(time, 5.9f, 5) * shake * 7);
		float w = big / (float)Math.Sqrt(slim); ball.Size(w, w, big * slim);

		// white-hot; it splutters out
		if (In(t, 0.025f, 0.325f) || In(t, 0.35f, 0.378f)) {
			p["hot"].Show += 1;
			if (In(t, 0.055f, 0.325f)) { p["maw"].Show += 1; p["maw"].Size(Mix(0.75f, 1.05f, mouth.At(t)), mouth.At(t), 1); }
		}
		if (In(t, 0.4f, 0.54f)) { ref var lids = ref p["lids"]; lids.Show += 1; lids.Size(0.94f, 0.5f, 1); lids.Move(0, 0.85f, -0.95f); } // only the upper half: a squint

		for (int i = 0; i < 6; i++) {
			float ts = t < 0.2f ? Math.Min(0.2f, t + early[i] * Math.Min(1, t * 12)) : t, tl = t - late[i] * Math.Min(1, Math.Max(0, (0.75f - t) * 5)) * (t > 0.3f ? Math.Min(1, (t - 0.3f) * 12) : 0);
			float f = fold.At(ts), s = stab.At(t > 0.3f ? tl : ts), l = limp.At(tl);
			float yaw = yaw0[i] + (yawFold[i] - yaw0[i]) * f + (yawStab[i] - yaw0[i]) * s + (yawLimp[i] - yaw0[i]) * l;
			float pitch = pitch0[i] + (pitchFold[i] - pitch0[i]) * f + (pitchStab[i] - pitch0[i]) * s + (pitchLimp[i] - pitch0[i]) * l;
			var axes = Affine.Turn(yaw0[i], pitch0[i], roll0[i]).Inverse();
			var m = axes * Affine.Turn(yaw, pitch, roll0[i]);
			ref var b = ref p[bolt[i]];
			const float deg = (float)(180 / Math.PI);
			b.Turn((float)Math.Atan2(m.C, m.I) * deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * deg, (float)Math.Atan2(-m.D, m.E) * deg);
			float x = slideX[i] * s, y = slideY[i] * s, z = slideZ[i] * s;
			b.Move(axes.A * x + axes.B * y + axes.C * z, axes.D * x + axes.E * y + axes.F * z, axes.G * x + axes.H * y + axes.I * z);
			b.Size(1 - 0.25f * s, 1 - 0.1f * s, reach.At(t > 0.3f ? tl : ts));
			// crackles: kinks anew
			float live = Math.Min(1, shake * 2.5f);
			p[boltB[i]].Roll += (Any(n + i, i * 7) - 0.5f) * 70 * live;
			p[boltC[i]].Turn((Any(n + i, i * 7 + 1) - 0.5f) * 30 * live, (Any(n + i, i * 7 + 2) - 0.5f) * 30 * live + 22 * l);
		}

		// the fork: link by link, then twice more
		int flash = In(t, 0.16f, 0.238f) ? 1 : In(t, 0.256f, 0.29f) ? 2 : In(t, 0.308f, 0.335f) ? 3 : 0;
		if (flash > 0) {
			ref var fork = ref p["fork"];
			float thick = flash == 1 ? 1 : flash == 2 ? 0.85f : 0.7f;
			fork.Show += 1; fork.Move(0, -1.1f, 0); fork.Turn(flash == 2 ? 7 : flash == 3 ? -8 : 0, -15, (flash - 1) * 150 + (n & 1) * 20);
			fork.Size(thick * 0.8f, thick, flash == 1 ? 1 : flash == 2 ? 1.05f : 0.8f);
			if (t >= 0.174f) p["forkb"].Show += 1;
			if (t >= 0.187f) p["forkc"].Show += 1;
			p["forkb"].Turn(0, 16 * Any(n, 90)); p["forkc"].Turn(20 * (Any(n, 91) - 0.5f), -14 * Any(n, 92)); // it writhes
		}

		// arcs: run over the ball as it charges; then flash with the fork, ever wider
		if (In(t, 0.03f, 0.135f)) for (int i = 0; i < 4; i++) {
			int k = (int)(t * 36) + i; if (Any(k, blow + i * 5) < 0.4f) continue;
			ref var a = ref p[arc[i]];
			a.Show += 0.8f; a.Size(0.9f, 1.3f, 0.85f); a.Turn((i % 2 == 0 ? 1 : -1) * (60 + 110 * Any(k, blow + i * 5 + 1)), -70 + 110 * Any(k, blow + i * 5 + 2), 360 * Any(k, i));
		}
		else if (flash > 0 && t > 0.186f) for (int i = 0; i < 8; i++) {
			if (flash != 2 && i % 2 == flash / 2) continue;
			float round = flash == 1 ? (i < 4 ? 45 : 225) + (i % 4 - 1) * 35 + 20 * Any(flash, blow + i) : i * 45 + 22 + 30 * Any(flash, blow + i), wide = flash == 1 ? 66 : flash == 2 ? 68 : 98;
			wide += 14 * (Any(flash, blow + i + 20) - 0.5f);
			// round: where on the cone; yaw and pitch of that direction
			float dx = Sculptor.Cos(round) * Sculptor.Sin(wide), dy = Sculptor.Sin(round) * Sculptor.Sin(wide), dz = Sculptor.Cos(wide);
			ref var a = ref p[arc[i]];
			a.Show += 1; a.Size(0.8f, 1.2f, flash == 1 ? 0.95f : 1.2f);
			a.Turn((float)(Math.Atan2(dx, dz) * 180 / Math.PI), (float)(-Math.Asin(dy) * 180 / Math.PI), (n & 1) * 180 + i * 40);
		}

		// sparks: sucked in, then they burst off and fall
		for (int i = 0; i < 4; i++) {
			bool gather = t < 0.13f; float k = gather ? 1 - t / 0.13f : (t - 0.2f - i * 0.014f) / 0.29f;
			if (k <= 0 || k >= 1) continue;
			float yaw = (i % 2 == 0 ? 1 : -1) * (gather ? 50 + 90 * Any(i, blow) : 28 + 80 * Any(i, blow + 3)), pitch = -65 + 75 * Any(i, blow + 7);
			if (!gather && k > 0.45f) { yaw += 13; pitch -= 12; } // a kink
			float far = gather ? 4 + 6 * k : 4.5f + 9 * (1 - (1 - k) * (1 - k)), flat = Sculptor.Cos(pitch) * far;
			ref var s = ref p[spark[i]];
			s.Show += gather ? Math.Min(1, (1 - k) * 4) : k < 0.6f ? 1.2f : 1.2f * (1 - k) / 0.4f;
			s.Move(Sculptor.Sin(yaw) * flat + ball.X, -Sculptor.Sin(pitch) * far - (gather ? 0 : 8 * k * k) + ball.Y, Sculptor.Cos(yaw) * flat + (gather ? ball.Z : 3));
			s.Turn(yaw, pitch + (gather ? 0 : 60 * k));
		}
	}
}
}
