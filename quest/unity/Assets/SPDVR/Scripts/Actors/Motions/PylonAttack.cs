// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The discharge. The original flashes white and in the same moment throws two lightnings to opposite neighbouring cells, once every turn; so the hit comes as
/// early as it can.
/// 0-0.035 s: the insulator is squeezed down on the rod, leaning back; its plates close up, the struts pull in.
/// 0.035-0.08: light shoots up the rod and through the insulator, which bursts up and nods at the player; the plates spring apart and hang on the column of
/// light, the tip jumps out with a star on it, the struts are kicked off the foot, the bolts start. A lightning stands out to the front, its twin to the back.
/// 0.08-0.33: each lightning jumps to another course twice and flickers out, its outer half a little later. A second pair answers to the sides, while the whole
/// crown turns a little: the hub of the slowly turning wheel. The light pulses twice and sinks back down the rod, a spark runs round the plates.
/// 0.3-0.9: the crown falls, goes a little too deep and rebounds; the plates clatter down one after the other and roll out like dropped coins, lowest first.
/// The bolts are drawn in last. The foot never moves.
sealed class PylonAttack : Motion {
	public PylonAttack() { Length = 0.9f; Hit = 0.08f; Calm = 0.3f; Frames = new[] { 1 }; Fps = 1; }

	static readonly Curve
		// the crown on the rod, and the lean of both
		rise = new Curve(0, 0, 0.035f, -1.2f, 0.08f, 2.8f, 0.12f, 3.1f, 0.18f, 2.4f, 0.24f, 2.8f, 0.3f, 2.3f, 0.4f, -0.6f, 0.48f, 0.5f, 0.56f, -0.15f, 0.64f, 0),
		tall = new Curve(0, 1, 0.035f, 0.86f, 0.08f, 1.08f, 0.16f, 1, 0.36f, 1.03f, 0.41f, 0.9f, 0.49f, 1.04f, 0.58f, 1),
		lean = new Curve(0, 0, 0.035f, -4, 0.08f, 7, 0.12f, 6, 0.22f, -3.5f, 0.33f, 2, 0.44f, -1.5f, 0.56f, 0.8f, 0.7f, 0),
		sway = new Curve(0, 0, 0.08f, 0, 0.16f, 3.5f, 0.27f, -3, 0.39f, 2, 0.5f, -1, 0.65f, 0),
		wheel = new Curve(0, 0, 0.09f, 0, 0.3f, 26, 0.42f, 24, 0.72f, -3, 0.88f, 0),
		// the plates, from their places on the crown, and how far each is tilted
		low = new Curve(0, 0, 0.035f, 0.5f, 0.075f, -1, 0.14f, -0.8f, 0.3f, -0.9f, 0.37f, 0.3f, 0.43f, 0),
		mid = new Curve(0, 0, 0.035f, 0.1f, 0.08f, 0.5f, 0.14f, 0.7f, 0.3f, 0.6f, 0.41f, 0, 0.46f, 0.3f, 0.51f, 0),
		top = new Curve(0, 0, 0.035f, -0.5f, 0.085f, 2.3f, 0.14f, 2.6f, 0.2f, 2, 0.26f, 2.4f, 0.31f, 2.1f, 0.42f, 0, 0.49f, 0.9f, 0.56f, 0, 0.6f, 0.3f, 0.64f, 0),
		tip = new Curve(0, 0, 0.035f, -0.3f, 0.09f, 1.4f, 0.16f, 1, 0.24f, 1.3f, 0.33f, 0.9f, 0.46f, 0, 0.52f, 0.5f, 0.59f, 0),
		lowTilt = new Curve(0, 0, 0.04f, 0, 0.09f, 5, 0.3f, 3, 0.38f, 7, 0.68f, 0), midTilt = new Curve(0, 0, 0.04f, 0, 0.1f, 4, 0.3f, 3, 0.43f, 8, 0.77f, 0),
		topTilt = new Curve(0, 0, 0.04f, 0, 0.11f, 7, 0.3f, 5, 0.45f, 10, 0.87f, 0),
		// iron
		kickF = new Curve(0, 0, 0.035f, 5, 0.08f, -25, 0.14f, -22, 0.25f, 3, 0.31f, -5, 0.38f, 0), kickB = new Curve(0, 0, 0.04f, 5, 0.095f, -22, 0.16f, -20, 0.29f, 3, 0.35f, -4, 0.42f, 0),
		hop = new Curve(0, 0, 0.035f, -0.2f, 0.085f, 0.8f, 0.2f, 0, 0.25f, 0.2f, 0.3f, 0),
		bolt = new Curve(0, 0, 0.05f, 0, 0.1f, 1, 0.5f, 0.9f, 0.68f, 0),
		// light: how far up the rod it reaches, in px above the collar, and how wide it is
		beam = new Curve(0, 0, 0.03f, 1, 0.07f, 16, 0.36f, 15.5f, 0.43f, 6, 0.5f, 2.5f, 0.6f, 0),
		wide = new Curve(0, 0.9f, 0.06f, 1, 0.085f, 1.07f, 0.14f, 0.88f, 0.19f, 1.05f, 0.24f, 0.88f, 0.28f, 1, 0.34f, 0.9f, 0.56f, 0.85f),
		star = new Curve(0, 0, 0.055f, 0, 0.08f, 1.35f, 0.13f, 0.75f, 0.18f, 1.15f, 0.23f, 0.6f, 0.27f, 0.85f, 0.36f, 0);

	public override void Pose(Poser p, float t) {
		p["rod"].Turn(0, lean.At(t), sway.At(t));
		ref var crown = ref p["crown"];
		crown.Y += rise.At(t); crown.Yaw += wheel.At(t); crown.Pitch += lean.At(t - 0.015f) * 0.3f; crown.Squash(tall.At(t));

		// plates; what one leans on the one below lifts it
		float a = lowTilt.At(t), b = midTilt.At(t), c = topTilt.At(t), m = mid.At(t) + b * 0.03f, h = top.At(t) + b * 0.03f + c * 0.04f;
		Coin(ref p["plateLow"], t, a, low.At(t), 4.2f, 0.1f); Coin(ref p["plateMid"], t, b, m, -3.6f, 0.45f); Coin(ref p["plateTop"], t, c, h, 4.6f, 0.7f);
		Coin(ref p["tip"], t, c, h + tip.At(t), 4.6f, 0.7f);

		// iron
		ref var collar = ref p["collar"];
		collar.Y += hop.At(t); collar.Turn(0, lean.At(t - 0.01f) * 0.3f, sway.At(t - 0.01f) * 0.4f);
		p["strutFR"].Pitch += kickF.At(t); p["strutFL"].Pitch += kickF.At(t - 0.008f) * 0.9f; p["strutBR"].Pitch += kickB.At(t); p["strutBL"].Pitch += kickB.At(t - 0.01f) * 1.1f;
		Unscrew(ref p["boltF"], t); Unscrew(ref p["boltR"], t - 0.05f); Unscrew(ref p["boltB"], t - 0.02f); Unscrew(ref p["boltL"], t - 0.09f);

		// light
		float up = Math.Min(beam.At(t), 11 + rise.At(t) + h), w = wide.At(t); // it ends within the top plate
		if (up > 0.05f) { ref var g = ref p["glow"]; g.Show = 1; g.SX = g.SZ = w; g.SY = up / 6.5f; g.Y = 0; }
		ref var flare = ref p["flare"];
		flare.Show = Math.Max(flare.Show, star.At(t)); flare.Y += h + tip.At(t); flare.Yaw += t * 300;

		// lightnings: a pair to the front and back, its echo to the sides
		Arc(ref p["arcF"], ref p["arcF2"], t, m, 1); Arc(ref p["arcB"], ref p["arcB2"], t - 0.006f, m, -1);
		Arc(ref p["arcR"], ref p["arcR2"], t - 0.09f, m, -1); Arc(ref p["arcL"], ref p["arcL2"], t - 0.096f, m, 1);

		// sparks left over: round the plates, over the foot, on the rod
		Spark(ref p["spark3"], t, 0.12f, 0.4f, 40, 75, m); Spark(ref p["spark4"], t, 0.2f, 0.36f, 45, 90, 0);
		Spark(ref p["spark1"], t, 0.36f, 0.48f, -30, 110, 0); Spark(ref p["spark2"], t, 0.44f, 0.56f, 20, -100, -1);
	}

	/// A plate that is tilted this much, the tilt running round it.
	static void Coin(ref Joint j, float t, float tilt, float y, float rounds, float from) {
		float o = (t * rounds + from) * 360;
		j.Y += y; j.Pitch += Sculptor.Cos(o) * tilt; j.Roll += Sculptor.Sin(o) * tilt;
	}

	static void Unscrew(ref Joint j, float t) { float o = bolt.At(t); j.Z += o; j.Roll += o * 45; }

	/// One lightning: shoots out within three frames, whips over to two other courses, thins to a thread and is gone. The outer half is a little later.
	static void Arc(ref Joint near, ref Joint end, float t, float y, int side) {
		if (t < 0.037f || t > 0.305f) return;
		float reach = Math.Min(1, (t - 0.036f) / 0.042f) * Math.Min(1, (0.306f - t) / 0.045f), thick = thin.At(t);
		near.Show = 1; near.Y += y; near.Size(thick, thick, Math.Max(0.05f, Math.Min(1, reach / 0.42f))); end.Show = Math.Max(0.01f, (reach - 0.42f) / 0.58f);
		near.Turn(side * arcYaw.At(t), arcPitch.At(t), side * arcRoll.At(t));
		t -= 0.014f;
		end.Turn(side * endYaw.At(t), endPitch.At(t), side * endRoll.At(t));
	}
	static readonly Curve thin = new Curve(0, 1, 0.1f, 1, 0.12f, 0.6f, 0.14f, 1.1f, 0.165f, 1, 0.185f, 0.5f, 0.205f, 1.1f, 0.225f, 0.9f, 0.255f, 0.0005f),
		arcYaw = new Curve(0, 0, 0.105f, 0, 0.135f, 12, 0.172f, 11, 0.204f, -9), arcPitch = new Curve(0, 1, 0.105f, 1, 0.135f, -9, 0.172f, -8, 0.202f, 4),
		arcRoll = new Curve(0, 8, 0.105f, 8, 0.135f, -48, 0.172f, -52, 0.204f, 5), endYaw = new Curve(0, 4, 0.105f, 4, 0.135f, -14, 0.172f, -14, 0.202f, 12),
		endPitch = new Curve(0, -6, 0.105f, -6, 0.135f, 6, 0.172f, 6, 0.202f, -10), endRoll = new Curve(0, 0, 0.105f, 0, 0.135f, 35, 0.172f, 35, 0.202f, -25);

	/// A spark that jumps on by this many degrees every 0.04 s.
	static void Spark(ref Joint j, float t, float from, float to, float yaw, float step, float y) {
		if (t < from || t > to) return;
		int n = (int)((t - from) / 0.04f);
		j.Show = Math.Max(j.Show, n % 2 == 0 ? 1.1f : 0.8f) * (to - t < 0.03f ? 0.6f : 1); j.Yaw = yaw + n * step; j.Y += y;
	}
}
}
