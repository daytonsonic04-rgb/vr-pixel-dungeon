// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original, 0.3 s round, over and over: the ball hangs still with sleepy slits for eyes; only the glow round it changes: pixels stick out to the left
/// and right and jump to the other side. Static sparks round it.
///
/// Here, 4 s, and nothing in it is smooth. The ball hums with a fine trembling and twitches aside: snap, hold, half back, home. The bolts never grow or
/// sway, they are suddenly different: each on an uneven clock of its own flips its zigzag, kinks anew and jumps in length and height, and
/// the strong ones change sides, upper right with lower left, then upper left with lower right, as the original's pixels do. Arcs flash out of
/// its sides and back for a few hundredths, each time somewhere else, never across the face, and sparks fly off and fall in kinks.
/// Its own act, at 2.1 s: it charges. The bolts are drawn in, the ball shrinks, shivers and squints; then it discharges with a jolt: all
/// bolts shoot out at once, four arcs stand round it; two more jerks, and it hums on.
///
/// What is random goes by p.Time, so no round is like the one before. arc5..8 and spark4 are left to the attack and the shot.
sealed class ElementalShockIdle : Motion {
	public ElementalShockIdle() { Length = 4; Frames = new[] { 0, 1, 2 }; Fps = 10; }

	const float Pop = 2.62f;
	// two points close together: a snap
	static readonly Curve aside = new Curve(0.62f, 0, 0.66f, 1.3f, 0.8f, 1.2f, 0.83f, 0.45f, 0.98f, 0.4f, 1.02f, 0, 1.5f, 0, 1.54f, -1.5f, 1.66f, -1.4f, 1.7f, -0.3f, 1.84f, -0.4f, 1.88f, 0,
		Pop, 0, 2.68f, -0.9f, 2.74f, -0.8f, 2.8f, 0.7f, 2.92f, 0.7f, 2.96f, 0, 3.5f, 0, 3.54f, 0.8f, 3.62f, 0.7f, 3.66f, 0);
	static readonly Curve height = new Curve(0, 0, 0.62f, 0, 0.66f, 0.5f, 0.8f, 0.5f, 0.84f, 0, 1.5f, 0, 1.54f, -0.5f, 1.68f, -0.5f, 1.72f, 0.2f, 1.9f, 0, 2.15f, 0, 2.58f, -0.8f, Pop, -0.8f, 2.68f, 1.4f, 2.78f, 1.3f, 2.82f, 0.3f, 3.1f, 0, 4, 0);
	/// 0 as always, -1 all drawn in, 1 the discharge.
	static readonly Curve charge = new Curve(2.1f, 0, 2.45f, -0.9f, Pop, -1, 2.68f, 1, 2.84f, 0.8f, 3.05f, 0);
	static readonly Curve wince = new Curve(2.38f, 0, 2.42f, 1, Pop, 1, 2.65f, 0);

	/// 0..1, another for every n and which.
	static float Any(int n, int which) {
		unchecked {
			uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
			return (h & 0xffff) / 65535f;
		}
	}
	/// An uneven clock with about this many ticks per second: which tick it is; past: how much of it is over, 0..1.
	static int Tick(float time, float perSecond, int which, out float past) {
		double x = time * perSecond + which * 7.31 + 0.3 * Math.Sin(time * perSecond * 2.3 + which * 1.7);
		double n = Math.Floor(x); past = (float)(x - n); return (int)n;
	}

	static readonly string[] bolt = { "bolt1", "bolt2", "bolt3", "bolt4", "bolt5", "bolt6" }, boltB = { "bolt1b", "bolt2b", "bolt3b", "bolt4b", "bolt5b", "bolt6b" },
		boltC = { "bolt1c", "bolt2c", "bolt3c", "bolt4c", "bolt5c", "bolt6c" }, arc = { "arc1", "arc2", "arc3", "arc4" }, spark = { "spark1", "spark2", "spark3" };
	static readonly float[] pace = { 9.3f, 8.1f, 7.2f, 10.1f, 5.7f, 6.6f };

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, c = charge.At(t), tight = Math.Max(0, -c), burst = Math.Max(0, c), x = aside.At(t);

		float hum = 0.18f + 0.2f * tight + 0.15f * burst;
		ref var ball = ref p["ball"];
		ball.Move(x + Wave.Flicker(time, 4.1f, 1) * hum, height.At(t) + Wave.Of(t, Length, 2) * 0.25f + Wave.Flicker(time, 4.7f, 2) * hum, Wave.Flicker(time, 3.7f, 3) * hum - 0.5f * tight + 0.6f * burst);
		ball.Turn(x * 7 + Wave.Flicker(time, 3.3f, 4) * 1.5f, tight * 6 - burst * 7, x * 6 + Wave.Flicker(time, 3.9f, 5) * 1.5f);
		ball.Size(1 - 0.08f * tight + 0.07f * burst); ball.Squash(1 + 0.05f * burst - 0.04f * tight);
		ref var lids = ref p["lids"]; // only the upper half: a squint, a dark line stays
		lids.Show += wince.At(t); lids.Size(0.94f, 0.5f, 1); lids.Move(0, 0.75f, -0.95f);

		// which pair is the strong one
		bool rising = (Tick(time, 6.5f, 20, out _) & 1) == 0;
		for (int i = 0; i < 6; i++) {
			int n = Tick(time, pace[i], i, out _), w = i * 10;
			bool strong = i >= 4 ? Any(n, w) > 0.5f : (i == 0 || i == 3) == rising;
			float length = (strong ? 1 + 0.22f * Any(n, w + 1) : 0.42f + 0.3f * Any(n, w + 1)) * (1 - 0.7f * tight);
			length += (1.3f - length) * burst;
			float up = Any(n, w + 2) * 30 - (i < 2 ? 12 : i < 4 ? 0 : 15), roll = i < 4 ? i * 35 : 0; // up in the axes of the body, not in those of the rolled bolt
			ref var b = ref p[bolt[i]];
			b.Turn(-up * Sculptor.Sin(roll), -up * Sculptor.Cos(roll), (n & 1) * 180); b.Size(0.8f, 1.1f, length); // sharper than at rest
			p[boltB[i]].Roll += (Any(n, w + 3) - 0.5f) * 60;
			p[boltC[i]].Turn((Any(n, w + 4) - 0.5f) * 30, (Any(n, w + 5) - 0.5f) * 24);
		}

		for (int i = 0; i < 4; i++) {
			int n = Tick(time, 2.3f + i * 0.37f, 30 + i, out float past), w = 100 + i * 10;
			float on = past < 0.24f ? 1 : 0; if (burst > 0.3f) on = 1;
			if (on == 0 || tight > 0.5f) continue;
			int k = (int)(time * 24) + i; // it writhes while it stands
			ref var a = ref p[arc[i]];
			a.Show += 0.85f + 0.2f * Any(k, w); a.Size(0.85f, 1.2f, 0.9f + 0.3f * Any(k, w + 1));
			a.Turn((i % 2 == 0 ? 1 : -1) * (70 + 95 * Any(n, w + 2)) + (Any(k, w + 3) - 0.5f) * 10, -60 + 82 * Any(n, w + 4), (k & 1) * 180 + 90 * Any(n, w + 5));
		}

		for (int i = 0; i < 3; i++) {
			int n = Tick(time, 1.5f + i * 0.23f, 40 + i, out float past), w = 200 + i * 10;
			Fly(p, spark[i], past / 0.75f, (i % 2 == 0 ? 1 : -1) * (50 + 110 * Any(n, w)), -60 + 80 * Any(n, w + 1), ball.X, ball.Y);
		}
	}

	/// A spark on its way out of the ball, k 0..1: fast at first, one kink, falls and goes out.
	static void Fly(Poser p, string name, float k, float yaw, float pitch, float x, float y) {
		if (k >= 1) return;
		if (k > 0.45f) { yaw += 14; pitch -= 12; }
		float far = 4 + 7.5f * (1 - (1 - k) * (1 - k)), flat = Sculptor.Cos(pitch) * far;
		ref var s = ref p[name];
		s.Show += k < 0.6f ? 1.1f : 1.1f * (1 - k) / 0.4f;
		s.Move(Sculptor.Sin(yaw) * flat + x, -Sculptor.Sin(pitch) * far - 4 * k * k + y, Sculptor.Cos(yaw) * flat);
		s.Turn(yaw, pitch + 60 * k);
	}
}
}
