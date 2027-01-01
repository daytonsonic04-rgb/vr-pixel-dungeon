// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Calls up the lines of sparks; no shot, no lunge. It drops flat and bows, eyes squeezed shut, its bolts folded down, while loose sparks run in to it
/// from all sides, as they soon will through the hall. Then it springs up, tall, white hot and screaming at the ceiling, and throws both side bolts up
/// like raised arms; lightning strikes upwards out of its head, and at the hit a jagged hoop bursts from its middle, runs out in jerks and flickers
/// away. The lightning strikes by turns, right, left, right, left, each time another zigzag, and every stroke knocks the ball down a little and to the
/// other side. Then the heat goes out, it drops too deep, bounces twice; one arm falls, then the other, and the last sparks pop off.
sealed class VaultBossShockOperate : Motion {
	public VaultBossShockOperate() { Length = 1.1f; Hit = 0.25f; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly string[] arcs = { "arc0", "arc1", "arc2", "arc3", "arc4", "arc5" }, sparks = { "spark0", "spark1", "spark2", "spark3", "spark4", "spark5" };

	static readonly Curve
		rise = new Curve(0,0, 0.1f,-2.6f, 0.14f,-2.8f, 0.24f,4.2f, 0.32f,3.4f, 0.5f,3.6f, 0.655f,-2.4f, 0.77f,2.1f, 0.875f,-0.9f, 0.97f,0.6f, 1.06f,0),
		tall = new Curve(0,1, 0.1f,0.76f, 0.14f,0.75f, 0.225f,1.25f, 0.3f,1.03f, 0.38f,1.1f, 0.5f,1.08f, 0.57f,1.1f, 0.665f,0.8f, 0.765f,1.1f, 0.88f,0.93f, 0.97f,1.03f, 1.06f,1),
		bow = new Curve(0,0, 0.12f,13, 0.25f,-15, 0.34f,-11, 0.5f,-13, 0.67f,9, 0.8f,-4, 0.92f,1.5f, 1.02f,0),
		shiver = new Curve(0,0, 0.06f,0.25f, 0.14f,0.5f, 0.25f,1, 0.46f,0.8f, 0.58f,0),
		crackle = new Curve(0.2f,0, 0.3f,1, 0.46f,0.8f, 0.6f,0),
		lids = new Curve(0,1, 0.05f,0.3f, 0.15f,0.3f, 0.19f,1, 0.62f,1, 0.67f,0.35f, 0.74f,0.35f, 0.8f,1),
		// inside the ball up to 0.9, over it at 1
		sulk = new Curve(0.055f,0, 0.08f,0.9f, 0.11f,0.98f, 0.17f,1),
		heat = new Curve(0.155f,0.9f, 0.18f,1.01f, 0.25f,1.04f, 0.33f,1, 0.5f,1, 0.53f,0.87f, 0.6f,0),
		mouth = new Curve(0,0, 0.13f,0, 0.18f,1, 0.56f,1, 0.7f,0),
		// the arms: degrees upwards, how long, and the links that come after
		arm = new Curve(0,0, 0.085f,-60, 0.11f,-61, 0.17f,-13, 0.23f,35, 0.285f,55, 0.35f,47, 0.5f,54, 0.645f,-30, 0.75f,14, 0.85f,-5, 0.93f,0),
		whip = new Curve(0,0, 0.1f,-6, 0.16f,-10, 0.31f,13, 0.39f,8, 0.5f,10, 0.58f,24, 0.68f,-16, 0.79f,9, 0.88f,0),
		reach = new Curve(0,1, 0.1f,0.8f, 0.15f,0.82f, 0.31f,1.65f, 0.5f,1.65f, 0.64f,0.9f, 0.75f,1.08f, 0.85f,1),
		wide = new Curve(0.2f,0.6f, 0.25f,1.05f, 0.33f,1.45f, 0.44f,1.62f, 0.6f,1.7f),
		sink = new Curve(0.2f,-3, 0.26f,-5.5f, 0.4f,-8, 0.6f,-11.5f),
		jag = new Curve(0.2f,0.3f, 0.26f,1.4f, 0.4f,1, 0.6f,0.6f);

	// the strokes of lightning: when, how long it stands, and which way it is turned
	static readonly float[] whenR = { 0.205f, 0.355f, 0.475f }, lastR = { 0.1f, 0.075f, 0.05f }, yawR = { 0, 155, 40 }, rollR = { -8, 12, -2 },
		whenL = { 0.225f, 0.295f, 0.42f }, lastL = { 0.055f, 0.075f, 0.065f }, yawL = { 0, -140, -35 }, rollL = { -4, 10, -8 };

	static float Ease(float x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
	static float Any(int n, int which) {
		unchecked { uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; }
	}
	/// -1..1: leaps to another value, holds it, leaps on.
	static float Leap(float beats, int which) {
		int n = (int)Math.Floor(beats); float a = Any(n - 1, which), b = Any(n, which);
		return (a + (b - a) * Ease((beats - n) / 0.6f)) * 2 - 1;
	}

	public override void Pose(Poser p, float t) {
		float q = shiver.At(t), r = crackle.At(t), up = bow.At(t), time = p.Time + p.Seed * 37;
		float right = Stroke(ref p["skyR"], t, whenR, lastR, yawR, rollR), left = Stroke(ref p["skyL"], t, whenL, lastL, yawL, rollL);

		ref var ball = ref p["ball"];
		ball.Move(Wave.Flicker(t, 9, 1) * 0.5f * q + (left - right) * 0.7f, rise.At(t) - Math.Max(right, left) * 0.8f, 0);
		ball.Turn(Wave.Flicker(t, 8, 3) * 3 * q, up, (left - right) * 5 + Wave.Flicker(t, 8, 5) * 2 * q);
		ball.Squash(tall.At(t));
		float lid = lids.At(t), shut = 1 - lid;
		ref var eR = ref p["eyeR"]; eR.Size(1, lid, 1); eR.Z += shut; ref var eL = ref p["eyeL"]; eL.Size(1, lid, 1); eL.Z += shut;
		p["sulk"].Show = t > 0.055f && t < 0.18f ? sulk.At(t) : 0; p["hot"].Show = t > 0.155f ? heat.At(t) : 0; p["maw"].Show = mouth.At(t);

		Arm(p, "boltR", "boltR1", "boltR2", "boltR3", t, 0, time * 11, 0, r);
		Arm(p, "boltL", "boltL1", "boltL2", "boltL3", t, 0.13f, time * 10.3f + 0.4f, 20, r);
		Rear(p, "backR", "backR1", "backR2", t, 0.03f, 0, time * 10.7f, 40, r);
		Rear(p, "backL", "backL1", "backL2", t, 0.12f, 1, time * 9.7f, 60, r);

		// the hoop stays level, turns on by a tooth at a time, and goes out flickering
		ref var ring = ref p["ring"];
		ring.Show = t > 0.232f && (t < 0.45f || t > 0.475f && t < 0.52f || t > 0.55f && t < 0.58f) ? 1 : 0;
		float w = wide.At(t), beat = Math.Max(0, t - 0.25f) / 0.06f; int n = (int)beat;
		ring.Size(w, jag.At(t), w); float turn = (n + Ease((beat - n) / 0.35f)) * 26, s0 = Sculptor.Sin(turn), c0 = Sculptor.Cos(turn);
		ring.Turn(turn, -up * c0 - ball.Roll * s0, up * s0 - ball.Roll * c0); ring.Y += sink.At(t);

		// discharges run up over its skin to the head while it springs
		for (int i = 1; i < 5; i++) { // not those over its face
			float k = (t - 0.1f - i * 3 % 5 * 0.07f) / 0.1f; if (k <= 0 || k >= 1) continue;
			ref var a = ref p[arcs[i]];
			a.Show = 1; a.Size(1.1f, 0.9f, 1.1f);
			a.Turn(Wave.Flicker(t, 6, i) * 12, -30 * k, 0);
		}

		// sparks: first they run in, then the last ones pop off, by turns
		float mine = Ease(t / 0.05f) * Ease((Length - t) / 0.08f);
		for (int i = 0; i < 6; i++) {
			ref var s = ref p[sparks[i]];
			s.Show *= 1 - mine; s.X *= 1 - mine; s.Y *= 1 - mine; s.Z *= 1 - mine; s.Roll *= 1 - mine;
			if (t < 0.25f) {
				float k = (t - i * 2 % 5 * 0.012f) / 0.13f; if (k <= 0 || k >= 1) continue;
				s.Show = Ease(k / 0.25f) * Ease((1 - k) / 0.2f) * 1.2f; s.Move(i == 0 ? 7 + 8 * (1 - k) : 0, (i % 3 - 1) * -3 * k, 9 * (1 - k * k) - 2.5f); s.Roll += 120 * k;
			} else {
				float k = (t - 0.6f - i * 5 % 6 * 0.035f) / 0.26f; if (k <= 0 || k >= 1) continue;
				s.Show = Ease(k / 0.12f) * Ease((1 - k) / 0.35f) * 1.1f; s.Move(i == 0 ? 9 + 6 * k : 0, 9 * k - 15 * k * k, 7 * k - 1); s.Roll += (i % 2 * 2 - 1) * 260 * k;
			}
		}
	}

	/// Shoots up, stands, grows thin and is gone. Gives how hard it pushes now.
	static float Stroke(ref Joint sky, float t, float[] when, float[] last, float[] yaw, float[] roll) {
		for (int i = 0; i < when.Length; i++) {
			float s = t - when[i]; if (s < 0 || s > last[i]) continue;
			float u = s / last[i], thin = 1.25f - 0.75f * u * u;
			sky.Show = 1; sky.Size(thin, (0.35f + 0.65f * Ease(s / 0.022f)) * (1.12f - i * 0.12f), thin); sky.Turn(yaw[i], 0, roll[i]);
			return Ease(s / 0.02f) * (1 - u);
		}
		return 0;
	}

	/// An arm of lightning. late: how much later than the other one it comes down.
	static void Arm(Poser p, string a, string b, string c, string d, float t, float late, float beats, int which, float q) {
		t -= late * Ease((t - 0.3f) / 0.2f);
		float y = whip.At(t), y2 = whip.At(t - 0.02f), l = reach.At(t);
		ref var root = ref p[a];
		root.Turn(Leap(beats, which) * 12 * q, 0, -arm.At(t) + Leap(beats, which + 1) * 6 * q); root.Size(l, 1, 1);
		p[b].Turn(0, 0, -y + Leap(beats - 0.1f, which + 2) * 16 * q);
		p[c].Turn(0, 0, -y * 0.8f + Leap(beats - 0.2f, which + 3) * 20 * q);
		p[d].Turn(0, 0, -y2 * 0.8f + Leap(beats - 0.3f, which + 4) * 24 * q);
	}
	/// The short ones behind rise with them. low: 1 for the one that hangs low at rest.
	static void Rear(Poser p, string a, string b, string c, float t, float late, float low, float beats, int which, float q) {
		t -= 0.015f + late * Ease((t - 0.3f) / 0.2f);
		float r = arm.At(t), y = whip.At(t), l = 1 + (reach.At(t) - 1) * 0.7f;
		ref var root = ref p[a];
		root.Y += Math.Max(0, r) * 0.11f * low; root.Turn(Leap(beats, which) * 10 * q, 0, -r * (r > 0 ? 0.35f + low : 0.6f)); root.Size(l, l, 1);
		p[b].Turn(0, 0, -y * 0.8f + Leap(beats - 0.1f, which + 1) * 18 * q); p[c].Turn(0, 0, -y + Leap(beats - 0.2f, which + 2) * 22 * q);
	}
}
}
