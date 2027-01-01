// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original stands perfectly still on one frame. Here the log stands just as stubbornly, but it is a badly balanced decoy in loose clothes. No face, no will of its own:
/// everything comes from a draught and from gravity.
/// 0 - 0.6 s: the draught plays with the empty sleeves and the two ends of the scarf, the wood hardly stirs.
/// 0.6 - 1.75 s: a gust lifts sleeves, hem and scarf and rocks the log twice, the third time it goes up on its rim to -x, the left of who looks at it (the way it falls when it is destroyed); there it hangs, nearly over.
/// 1.75 - 3.1 s: it drops back, tips over to the other side and clatters round on its rim like a coin that comes to rest, ever smaller and faster; the sleeves are flung out, cuffs later than sleeves,
/// and they, the pouch, the twig and the scarf swing on after the wood has stopped. 3.1 - 4 s: only the draught again.
sealed class NinjaLogIdle : Motion {
	public NinjaLogIdle() { Length = 4; Frames = new[] { 0 }; Fps = 1; }

	// ---- the wood: leaning to +x, and forwards a quarter of a swing later, so that it runs round its rim
	static readonly Curve lean = new Curve(0, 0, 0.3f, -0.8f, 0.62f, 1.2f, 0.84f, -1.8f, 1.06f, 2.4f, 1.5f, -11, 1.76f, -12.5f, 2.05f, 8, 2.34f, -5.5f, 2.58f, 3.6f, 2.78f, -2.2f, 2.94f, 1.2f, 3.07f, -0.5f, 3.17f, 0, 4, 0);
	static readonly Curve bow = new Curve(0, 0, 1, 0, 1.62f, 2, 1.9f, 4.5f, 2.2f, -4.2f, 2.46f, 3.4f, 2.68f, -2.3f, 2.86f, 1.4f, 3, -0.7f, 3.12f, 0, 4, 0);
	static readonly Curve twist = new Curve(0, 0, 1, 0, 1.7f, 6, 2.12f, -5, 2.46f, 3, 2.76f, -1.5f, 3.1f, 0, 4, 0);
	/// The near sleeve is on the side that the gust comes from: it cannot fly out, so it flaps forwards along the log.
	static readonly Curve flap = new Curve(0, 0, 0.6f, 0, 0.9f, 26, 1.12f, 8, 1.34f, 30, 1.58f, 9, 1.82f, 16, 2.1f, 0, 4, 0);
	// ---- the clothes: out is away from the log
	static readonly Curve gust = new Curve(0, 0, 0.5f, 0, 1.05f, 1, 1.5f, 0.75f, 1.9f, 0, 4, 0);
	static readonly Curve outR = new Curve(0, 0, 0.6f, 0, 1.1f, 5, 1.65f, 0, 1.95f, 8, 2.2f, 46, 2.52f, 6, 2.8f, 24, 3.12f, -2, 3.42f, 9, 3.72f, -1, 4, 0);
	static readonly Curve outL = new Curve(0, 0, 0.6f, 0, 1.1f, 30, 1.45f, 24, 1.75f, 34, 2.05f, 4, 2.4f, 38, 2.72f, 3, 3, 17, 3.3f, -2, 3.6f, 6, 3.85f, 0, 4, 0);
	static readonly Curve fling = new Curve(0, 0, 0.7f, 0, 1.15f, 20, 1.6f, 10, 1.95f, 0, 2.25f, 34, 2.6f, 2, 2.9f, 15, 3.25f, -3, 3.55f, 4, 3.8f, 0, 4, 0);
	static readonly Curve swing = new Curve(0, 0, 0.9f, 0, 1.6f, 9, 2.1f, -14, 2.45f, 11, 2.75f, -7, 3.05f, 5, 3.35f, -2, 3.65f, 0, 4, 0);

	static readonly string[] tailR = { "tailR1", "tailR2", "tailR3", "tailR4" }, tailL = { "tailL1", "tailL2", "tailL3" };

	/// A curve some time ago, round the loop.
	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float roll = lean.At(t), pitch = bow.At(t);
		p["log"].Turn(twist.At(t), pitch, roll);
		p["log"].Move(0, 3.6f * Sculptor.Sin((float)Math.Sqrt(roll * roll + pitch * pitch)), 0); // on its rim, not into the floor

		float wind = gust.At(t);
		p["sleeveR"].Turn(0, -flap.At(t) - 5 * Wave.Of(t, Length, 2, 0.1f) - 0.5f * Late(fling, t, 0.05f), -4 - 4 * Wave.Of(t, Length, 2) - outR.At(t));
		p["cuffR"].Turn(0, -0.8f * Late(flap, t, 0.09f) - 7 * Wave.Of(t, Length, 2, -0.05f) - 0.5f * Late(fling, t, 0.15f), -5 * Wave.Of(t, Length, 2, -0.17f) - 0.6f * Late(outR, t, 0.12f));
		p["sleeveL"].Turn(0, -5 * Wave.Of(t, Length, 3, 0.5f) - 0.4f * Late(fling, t, 0.14f), -4 - 4 * Wave.Of(t, Length, 3, 0.4f) - outL.At(t));
		p["cuffL"].Turn(0, -6 * Wave.Of(t, Length, 3, 0.35f) - 0.5f * Late(fling, t, 0.25f), -5 * Wave.Of(t, Length, 3, 0.24f) - 0.6f * Late(outL, t, 0.12f));

		float puff = 1.03f + 0.02f * Wave.Of(t, Length, 2, 0.3f) + 0.05f * Late(gust, t, 0.1f);
		p["skirt"].Size(puff, 1, puff);
		float late = Late(swing, t, 0.06f);
		p["tunic"].Turn(0, 0, late * 0.06f);
		p["belt"].Turn(0, 0, late * 0.18f);
		p["pouch"].Turn(0, 4 * Wave.Of(t, Length, 2, 0.6f) + Late(swing, t, 0.16f), Late(swing, t, 0.1f) * 1.6f);
		p["collar"].Turn(0, 0, Late(swing, t, 0.05f) * 0.16f);
		p["wrap"].Turn(0, 0, Late(swing, t, 0.09f) * 0.05f);
		p["branch"].Turn(0, Late(swing, t, 0.02f) * 0.5f, Late(swing, t, 0.08f) * 0.6f);

		for (int i = 0; i < tailR.Length; i++)
			p[tailR[i]].Turn(0, 5 + 7 * Wave.Of(t, Length, 2, -0.13f * i) + 11 * Late(gust, t, 0.08f * i) + 0.35f * Late(fling, t, 0.09f * i),
				3 * Wave.Of(t, Length, 1, -0.1f * i) + 5 * Late(gust, t, 0.08f * i) + 0.5f * Late(swing, t, 0.1f + 0.09f * i));
		for (int i = 0; i < tailL.Length; i++)
			p[tailL[i]].Turn(0, 5 + 8 * Wave.Of(t, Length, 3, 0.4f - 0.15f * i) + 13 * Late(gust, t, 0.05f + 0.07f * i) + 0.4f * Late(fling, t, 0.05f + 0.08f * i),
				4 * Wave.Of(t, Length, 2, 0.3f - 0.12f * i) + 8 * Late(gust, t, 0.07f * i) + 0.6f * Late(swing, t, 0.05f + 0.08f * i));
	}
}
}
