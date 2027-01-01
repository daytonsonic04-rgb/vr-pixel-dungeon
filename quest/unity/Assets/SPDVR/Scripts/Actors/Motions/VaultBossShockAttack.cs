// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The quickest of the three: a discharge. It snaps together and jumps back, white hot, sulking, quivering, its side bolts cocked up and backwards,
/// one higher than the other, while loose sparks are sucked in. Then the brows drop, the mouth tears open and it shoots at the one beside it, stretched along its path; the bolts
/// draw in, swing round and stab forwards on both sides of him, the right one a moment before the left. At the blow it flattens, arcs flash all over its
/// skin and sparks spray from the place it hit. It sticks there for an instant, rattling, is flung back past its place, shakes twice, and the white
/// heat goes out flickering like a bad lamp while the bolts crackle back to its sides.
/// The leaping of the lightning is the idle's, which goes on; what this needs for itself it takes over for as long as it lasts.
sealed class VaultBossShockAttack : Motion {
	public VaultBossShockAttack() { Length = 0.8f; Hit = 0.25f; Calm = 1; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly Curve ahead = new Curve(0, 0, 0.1f, -3.4f, 0.125f, -3.5f, 0.25f, 7.4f, 0.285f, 7.2f, 0.43f, -3, 0.55f, 1.3f, 0.66f, -0.6f, 0.78f, 0),
		up = new Curve(0, 0, 0.1f, -1.5f, 0.19f, 1, 0.25f, 0, 0.29f, -0.3f, 0.4f, 2.4f, 0.53f, -0.9f, 0.65f, 0.4f, 0.78f, 0),
		bow = new Curve(0, 0, 0.1f, -17, 0.12f, -17, 0.24f, 9, 0.29f, 6, 0.42f, -13, 0.54f, 6, 0.66f, -2.5f, 0.78f, 0),
		twist = new Curve(0, 0, 0.11f, 9, 0.24f, -6, 0.275f, 5, 0.42f, -7, 0.54f, 5, 0.66f, -2, 0.78f, 0),
		lean = new Curve(0, 0, 0.12f, 8, 0.25f, -5, 0.3f, 3, 0.43f, -8, 0.54f, 7, 0.65f, -4, 0.78f, 0),
		along = new Curve(0, 1, 0.08f, 0.8f, 0.11f, 0.81f, 0.19f, 1.25f, 0.25f, 1.05f, 0.28f, 0.76f, 0.38f, 1.12f, 0.49f, 0.94f, 0.6f, 1.03f, 0.76f, 1),
		across = new Curve(0, 1, 0.09f, 0.87f, 0.14f, 0.9f, 0.2f, 0.9f, 0.25f, 1.02f, 0.28f, 1.15f, 0.38f, 0.94f, 0.49f, 1.04f, 0.6f, 0.98f, 0.76f, 1),
		quiver = new Curve(0, 0, 0.06f, 0.5f, 0.14f, 1, 0.18f, 0, 0.245f, 0.1f, 0.265f, 1.2f, 0.3f, 1, 0.5f, 0.4f, 0.76f, 0),
		own = new Curve(0, 0, 0.06f, 1, 0.56f, 1, 0.78f, 0),
		// the side bolts: degrees backwards, up, their length, how far outwards they stand
		swing = new Curve(0, 0, 0.09f, 32, 0.105f, 32, 0.25f, -68, 0.29f, -67, 0.42f, 30, 0.54f, -16, 0.66f, 7, 0.78f, 0),
		raise = new Curve(0, 0, 0.1f, 1, 0.115f, 1, 0.25f, 0, 0.3f, 0, 0.43f, -0.7f, 0.56f, 0.5f, 0.76f, 0),
		reach = new Curve(0, 1, 0.09f, 1.7f, 0.115f, 1.68f, 0.175f, 0.62f, 0.2f, 0.7f, 0.25f, 1.6f, 0.29f, 1.6f, 0.39f, 0.8f, 0.52f, 1.5f, 0.76f, 1),
		stand = new Curve(0.12f, 0, 0.25f, 1, 0.31f, 1, 0.42f, 0),
		trail = new Curve(0, 0, 0.1f, -0.6f, 0.14f, -0.5f, 0.23f, 0.7f, 0.29f, 0.5f, 0.42f, -0.5f, 0.56f, 0.2f, 0.72f, 0),
		roar = new Curve(0.17f, 0, 0.235f, 1, 0.32f, 1, 0.4f, 0), sulk = new Curve(0.01f, 0.84f, 0.06f, 0.955f, 0.13f, 0.97f, 0.16f, 1), scream = new Curve(0.14f, 0.88f, 0.185f, 1.02f, 0.25f, 1.05f, 0.33f, 1.04f, 0.42f, 1);

	static readonly string[] boltR = { "boltR", "boltR1", "boltR2", "boltR3" }, boltL = { "boltL", "boltL1", "boltL2", "boltL3" },
		arc = { "arc0", "arc1", "arc2", "arc3", "arc4", "arc5" }, spark = { "spark0", "spark1", "spark2", "spark3", "spark4", "spark5" };

	/// 0..1, another number for every n and which.
	static float Any(int n, int which) {
		unchecked { uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; }
	}
	/// Takes this much of what the idle does with a part away.
	static void Take(ref Joint j, float k) {
		float f = 1 - k;
		j.X *= f; j.Y *= f; j.Z *= f; j.Yaw *= f; j.Pitch *= f; j.Roll *= f; j.SX = 1 + (j.SX - 1) * f; j.SY = 1 + (j.SY - 1) * f; j.SZ = 1 + (j.SZ - 1) * f;
	}

	public override void Pose(Poser p, float t) {
		float mine = own.At(t), q = quiver.At(t), time = p.Time + p.Seed * 37;
		int beat = (int)(time * 30);

		ref var ball = ref p["ball"]; Take(ref ball, mine);
		ball.Move(Wave.Free(time, 27) * 0.4f * q, up.At(t) + Wave.Free(time, 23, 0.3f) * 0.3f * q, ahead.At(t));
		ball.Turn(twist.At(t), bow.At(t), lean.At(t) + Wave.Free(time, 25, 0.6f) * 2.5f * q);
		ball.Size(across.At(t), across.At(t), along.At(t));
		Take(ref p["eyeR"], mine); Take(ref p["eyeL"], mine);

		// the two white skins, over each other; at the end the heat flickers out
		bool lit = t < 0.37f || t < 0.6f && Any(beat, 7) > (t - 0.34f) * 3.4f;
		p["sulk"].Show = t > 0.015f && t < 0.2f ? sulk.At(t) : 0;
		float white = t > 0.14f && lit ? scream.At(t) : 0;
		p["hot"].Show = white;
		float torn = roar.At(t); ref var maw = ref p["maw"];
		maw.Show = torn; maw.Size(1, 1.2f, 1); maw.Move(0, -1.2f, 1.5f * torn);

		Side(p, boltR, t, mine, 44, time, 0); Side(p, boltL, t - 0.018f, mine, 30, time, 9);
		float tr = trail.At(t);
		ref var bR = ref p["backR"]; Take(ref bR, mine); bR.Turn(tr * 45, 0); bR.Size(1 + tr * 0.8f, 1, 1);
		tr = trail.At(t - 0.015f);
		ref var bL = ref p["backL"]; Take(ref bL, mine); bL.Turn(tr * 45, 0); bL.Size(1 + tr * 0.8f, 1, 1);

		// discharges: the idle's, lifted on to the white skin; at the blow all over it, none across the face
		bool blow = t >= 0.235f && t < 0.43f;
		for (int i = 0; i < 6; i++) {
			ref var a = ref p[arc[i]];
			if (blow) {
				Take(ref a, 1);
				float r = Any(beat / 2, 20 + i), r2 = Any(beat / 2, 30 + i);
				a.Show = Any(beat, 40 + i) > (t < 0.31f ? 0.15f : 0.5f) ? 1 : 0;
				if (i == 0 || i == 5) a.Turn((i == 0 ? 1 : -1) * (r * 20 - 20), -72 - r2 * 14, 90 + (r - 0.5f) * 30);
				else a.Turn((i == 1 ? 12 : i == 4 ? -12 : 0) + (r - 0.5f) * 24, (r2 - 0.5f) * 40, (r - 0.5f) * (i == 1 || i == 4 ? 50 : 100));
			}
			if (white > 0.9f) a.Size(1.13f); else if (t > 0.03f && t < 0.2f) a.Size(1.05f);
		}

		for (int i = 0; i < 6; i++) Spark(p, i, t);
	}

	static void Side(Poser p, string[] link, float t, float mine, float high, float time, int which) {
		ref var root = ref p[link[0]]; Take(ref root, mine);
		float s = stand.At(t), r = raise.At(t);
		root.Move(2.8f * s, 0, 3 * s);
		root.Turn(swing.At(t), 0, -high * r + Wave.Flicker(time, 9, which) * 6 * mine);
		root.Size(reach.At(t) / (1 + (along.At(t) - 1) * s), 1 + 0.45f * s, 1 + 0.45f * s);
		for (int i = 1; i < 4; i++) {
			ref var l = ref p[link[i]]; Take(ref l, mine * 0.6f); // it goes on leaping, less
			l.Turn(r * 14 - s * 15, 0, 0); // in the blow they bend inwards, like claws
		}
	}

	/// Sucked in from all round before the blow, and sprayed from the place of the blow after it. Its way is given in the ball's axes.
	static void Spark(Poser p, int i, float t) {
		float a = i * 60, x0 = (float)Math.Floor(Sculptor.Sin(a) * 12) + 0.5f, y0 = i % 3 * 4 - 3.5f, z0 = (float)Math.Floor(Sculptor.Cos(a) * 12) + 0.5f, x, y, z, show;
		if (t < 0.02f || t > 0.62f) return; // the idle's
		if (t < 0.15f) {
			float u = (t - 0.02f - i * 2 % 3 * 0.015f) / 0.1f; if (u < 0) u = 0; if (u > 1) u = 1;
			float far = 18 - 9 * u * u, turn = a + 30 + 50 * u;
			x = Sculptor.Sin(turn) * far; z = Sculptor.Cos(turn) * far; y = y0 * 1.6f * (1 - u); show = u > 0 && u < 1 ? 1 - 0.5f * u : 0;
		} else {
			float u = (t - 0.25f - i * 2 % 3 * 0.01f) / 0.34f; if (u < 0 || u > 1) { p[spark[i]].Show = 0; return; }
			float w = i * 60 + 25 + i % 2 * 14, far = 10 + (8 + i * 5 % 4 * 1.5f) * (1 - (1 - u) * (1 - u));
			x = Sculptor.Cos(w) * far; y = Sculptor.Sin(w) * far * 0.8f + 2 - 11 * u * u; z = 9 + 3 * u - (ahead.At(t) - 7.4f) * 0.8f; // stays where the blow was
			show = Math.Min(1, (1 - u) * 1.8f) * 1.15f;
		}
		x -= x0; y -= y0; z -= z0;
		float s = Sculptor.Sin(a), c = Sculptor.Cos(a);
		ref var j = ref p[spark[i]]; Take(ref j, 1);
		j.Move(x * c - z * s, y, x * s + z * c); j.Roll = t * (i % 2 * 2 - 1) * 700; j.Show = show;
	}
}
}
