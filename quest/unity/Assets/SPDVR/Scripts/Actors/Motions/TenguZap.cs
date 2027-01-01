// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The throw from afar: shuriken, bomb, shock device, fire. The original has the same frames as for the blow, but the missile leaves at once: a flick.
/// Here the right arm throws, over the shoulder, with the hidden part "star" between the fingers until Hit.
/// 0-0.045 s: the low right hand whips up outside the hood, elbow out and high, the torso twists back after it and the left arm points at the target.
/// 0.045-0.08 s: hips, then torso, then shoulder come round, the hand passes the mask and the missile is gone. 0.08-0.24 s: the picture of the original's
/// frame 7: the right arm dead straight at shoulder height with the whole right side behind it, the left arm flung down and back, the back heel off the
/// floor, the mask still on the target; the pose keeps sinking a little deeper, so that it never freezes. Then the left arm
/// swings through below and folds back before the chest, while the right hand, a beat later, sinks outwards in an arc to its low place; the body sways
/// slightly too far back and settles into the stance.
/// Aprons, sash ends and the tip of the hood come late and swing out.
sealed class TenguZap : Motion {
	public TenguZap() { Length = 0.9f; Hit = 0.08f; Frames = new[] { 6, 7, 7, 0 }; Fps = 15; }

	// The arms in the terms of Figure.Arm: raised forwards, outwards, bend of the elbow; the first and last values are those of the model at rest.
	static readonly Affine restR = Affine.Turn(0, 12, -30).Inverse(), restL = Affine.Turn(0, -38, 12).Inverse(), restForeL = Affine.Turn(50, -85, 0).Inverse();
	static readonly Curve
		raiseR = new Curve(0, -12, 0.0139f, 38, 0.0278f, 67, 0.0417f, 102, 0.05f, 110, 0.0694f, 109, 0.0833f, 107, 0.118f, 102, 0.23f, 99, 0.38f, 68, 0.52f, 28, 0.69f, -20, 0.79f, -9, 0.9f, -12),
		outR = new Curve(0, 30, 0.0139f, 37, 0.042f, 60, 0.0556f, 58, 0.0694f, 51, 0.0833f, 43, 0.115f, 31, 0.23f, 29, 0.4f, 36, 0.53f, 46, 0.7f, 34, 0.9f, 30),
		bendR = new Curve(0, 45, 0.0139f, 60, 0.0278f, 69, 0.0417f, 79, 0.0556f, 71, 0.0694f, 56, 0.0833f, 37, 0.0972f, 17, 0.116f, 0, 0.22f, 2, 0.38f, 34, 0.52f, 54, 0.68f, 52, 0.8f, 44, 0.9f, 45),
		raiseL = new Curve(0, 38, 0.045f, 90, 0.058f, 86, 0.165f, -50, 0.24f, -47, 0.37f, 6, 0.52f, 47, 0.67f, 35, 0.79f, 38.5f, 0.9f, 38),
		outL = new Curve(0, 12, 0.045f, 32, 0.11f, 42, 0.165f, 34, 0.24f, 33, 0.42f, 24, 0.62f, 12, 0.9f, 12),
		bendL = new Curve(0, 85, 0.045f, 8, 0.16f, 14, 0.24f, 20, 0.37f, 66, 0.51f, 95, 0.67f, 82, 0.9f, 85),
		inL = new Curve(0, 50, 0.045f, 5, 0.24f, 5, 0.46f, 55, 0.64f, 50, 0.9f, 50),
		// the body
		ahead = new Curve(0, 0, 0.036f, -0.9f, 0.12f, 2.2f, 0.22f, 2.7f, 0.56f, -0.7f, 0.74f, 0.15f, 0.9f, 0),
		sink = new Curve(0, 0, 0.045f, -0.6f, 0.11f, -1.1f, 0.22f, -1.4f, 0.48f, 0, 0.64f, -0.4f, 0.9f, 0),
		hips = new Curve(0, 0, 0.035f, 7, 0.09f, -12, 0.22f, -13, 0.54f, 3, 0.72f, -1, 0.9f, 0),
		twist = new Curve(0, 0, 0.036f, 24, 0.0556f, 12, 0.0833f, -12, 0.118f, -31, 0.22f, -34, 0.58f, 9, 0.76f, -2, 0.9f, 0),
		bow = new Curve(0, 0, 0.045f, -7, 0.12f, 11, 0.22f, 13, 0.58f, -5, 0.76f, 1, 0.9f, 0),
		heel = new Curve(0, 0, 0.05f, 0, 0.12f, 20, 0.23f, 22, 0.42f, 0, 0.9f, 0),
		// what hangs loose; positive: to the back
		cloth = new Curve(0, 0, 0.05f, -8, 0.14f, 24, 0.27f, -12, 0.46f, -18, 0.62f, 10, 0.77f, -4, 0.9f, 0),
		ends = new Curve(0, 0, 0.06f, -8, 0.17f, 46, 0.32f, 6, 0.48f, -12, 0.64f, 16, 0.78f, -5, 0.9f, 0),
		tips = new Curve(0, 0, 0.08f, -10, 0.21f, 48, 0.37f, -10, 0.53f, -14, 0.69f, 15, 0.81f, -5, 0.9f, 0),
		hood = new Curve(0, 0, 0.05f, -8, 0.13f, 24, 0.25f, -10, 0.4f, -6, 0.58f, 9, 0.74f, -3, 0.9f, 0),
		snap = new Curve(0, 1, 0.06f, 1, 0.11f, 1.12f, 0.15f, 1.08f, 0.24f, 1.05f, 0.38f, 1, 0.9f, 1), // the arm stretches a little in the throw
		star = new Curve(0, 0, 0.014f, 0, 0.028f, 1, 0.9f, 1);

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t), e = heel.At(t);
		p["body"].Turn(h, 0); p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(w, b);
		p["head"].Turn(-(w + h) * 0.96f, -b * 0.85f);

		Take(ref p["armR"], restR * Affine.Turn(0, -raiseR.At(t), -outR.At(t)));
		p["foreR"].Turn(0, 45 - bendR.At(t));
		float n = snap.At(t); p["armR"].Size(1, n, 1); p["handR"].Size(1, 1 / n, 1);
		Take(ref p["armL"], restL * Affine.Turn(0, -raiseL.At(t), outL.At(t)));
		Take(ref p["foreL"], restForeL * Affine.Turn(inL.At(t), -bendL.At(t), 0));
		if (t < Hit) p["star"].Show = star.At(t);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL", 0, e * 0.045f, 0); p["footL"].Pitch += e;

		float c = cloth.At(t), s = ends.At(t), f = tips.At(t);
		p["apronF"].Turn(0, c * 0.7f, -w * 0.15f); p["apronB"].Turn(0, c, -w * 0.2f);
		p["sashR"].Turn(0, s, w * 0.3f); p["sashR2"].Turn(0, f); p["sashL"].Turn(0, s * 0.8f, w * 0.45f); p["sashL2"].Turn(0, f * 1.15f);
		p["hoodTip"].Turn(-w * 0.25f, hood.At(t));
	}

	/// Adds a turn, given as a matrix, to a joint: taken apart in the order of Affine.Turn.
	static void Take(ref Joint j, in Affine m) {
		const float deg = (float)(180 / Math.PI);
		j.Turn((float)Math.Atan2(m.C, m.I) * deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * deg, (float)Math.Atan2(-m.D, m.E) * deg);
	}
}
}
