// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: eyes blazing throughout, the left fist (armL, on the viewer's left) is lifted, raised beside the head, and driven forwards across the chest
/// with the whole body turning behind it; the other arm stays out as a balance; the legs end in a stride. The blow lands after 3 frames, 0.25 s.
/// Here: 0-0.13 s it sinks, turns its left shoulder back and hoists the fist beside the helm, the right fist goes out in front; 0.13-0.25 s it stamps its left
/// foot forwards, the hips whip round, then the torso, then the shoulder, and last the elbow opens and the fist shoots out at chest height, a little across the
/// middle, while the right arm is torn back. The fist stands still for 0.04 s and the stones run on into the stop: chest slabs and shoulder boulders jolt late,
/// brow down. Then a slow heavy way back: the fist drops in a wide arc, the torso swings past rest, the feet step home one after the other,
/// the boulders settle last and the eyes go out.
sealed class GuardianAttack : Motion {
	public GuardianAttack() { Length = 1.1f; Hit = 0.25f; Frames = new[] { 8, 9, 10 }; Fps = 12; }

	static readonly Curve
		eyes = new Curve(0, 0, 0.03f, 1, 1.0f, 1, 1.1f, 0), frown = new Curve(0, 0, 0.08f, 1, 0.5f, 1, 0.95f, 0),
		// hips (the whole body; the feet are planted)
		sink = new Curve(0, 0, 0.12f, -0.6f, 0.18f, -0.35f, 0.27f, -0.6f, 0.5f, -0.4f, 0.72f, -0.3f, 0.86f, 0.1f, 1.1f, 0),
		ahead = new Curve(0, 0, 0.12f, -1.1f, 0.25f, 1.8f, 0.3f, 1.6f, 0.5f, 1, 0.82f, -0.3f, 1.1f, 0),
		hips = new Curve(0, 0, 0.1f, -7, 0.22f, 13, 0.3f, 12, 0.52f, 5, 0.8f, -3, 1.1f, 0),
		// torso
		twist = new Curve(0, 0, 0.13f, -22, 0.25f, 32, 0.3f, 31, 0.52f, 14, 0.82f, -8, 1.1f, 0),
		bow = new Curve(0, 0, 0.12f, -11, 0.25f, 15, 0.3f, 16, 0.52f, 8, 0.82f, -4, 1.1f, 0),
		lean = new Curve(0, 0, 0.12f, 5, 0.25f, -3, 0.5f, -2, 0.84f, 1.5f, 1.1f, 0),
		// the striking arm
		lYaw = new Curve(0, 0, 0.07f, -46, 0.14f, -58, 0.19f, -48, 0.25f, -24, 0.3f, -22, 0.5f, -35, 0.75f, -12, 1.1f, 0),
		lPitch = new Curve(0, 0, 0.07f, -72, 0.14f, -128, 0.19f, -126, 0.25f, -112, 0.3f, -107, 0.55f, -48, 0.82f, 12, 0.97f, -3, 1.1f, 0),
		lRoll = new Curve(0, 0, 0.13f, 8, 0.25f, 0, 0.6f, 14, 0.9f, 4, 1.1f, 0),
		lElbow = new Curve(0, 0, 0.08f, -58, 0.15f, -60, 0.19f, -56, 0.25f, 0, 0.3f, -4, 0.5f, -38, 0.8f, -12, 1.1f, 0),
		lUp = new Curve(0, 0, 0.13f, 1.7f, 0.25f, 0.5f, 0.5f, 0.2f, 0.9f, -0.15f, 1.1f, 0), lOut = new Curve(0, 0, 0.13f, -0.6f, 0.25f, 1.6f, 0.3f, 1.5f, 0.55f, 0.3f, 1.1f, 0),
		// the balancing arm
		rYaw = new Curve(0, 0, 0.13f, 14, 0.27f, 30, 0.6f, 12, 1.1f, 0),
		rPitch = new Curve(0, 0, 0.13f, -58, 0.27f, 42, 0.33f, 44, 0.6f, 8, 0.85f, -12, 1.1f, 0),
		rRoll = new Curve(0, 0, 0.13f, -24, 0.27f, -22, 0.55f, -17, 0.9f, -4, 1.1f, 0),
		rElbow = new Curve(0, 0, 0.13f, -24, 0.27f, -72, 0.35f, -70, 0.65f, -22, 1.1f, 0),
		// loose stones
		jolt = new Curve(0, 0, 0.14f, -0.25f, 0.24f, -0.15f, 0.29f, 0.9f, 0.37f, -0.2f, 0.46f, 0.15f, 0.6f, 0), heave = new Curve(0, 0, 0.13f, 0.5f, 0.25f, 0, 0.32f, 0.9f, 0.42f, -0.15f, 0.55f, 0.1f, 0.88f, 0.3f, 1, -0.1f, 1.1f, 0),
		// feet: forwards, up
		lFoot = new Curve(0, 0, 0.11f, 0, 0.23f, 3.3f, 0.58f, 3.3f, 0.78f, 0, 1.1f, 0), lStep = new Curve(0, 0, 0.1f, 0, 0.17f, 1.1f, 0.23f, 0, 0.58f, 0, 0.68f, 0.9f, 0.78f, 0, 1.1f, 0),
		rFoot = new Curve(0, 0, 0.05f, 0, 0.14f, -1.9f, 0.76f, -1.9f, 0.94f, 0, 1.1f, 0), rStep = new Curve(0, 0, 0.05f, 0, 0.095f, 0.6f, 0.14f, 0, 0.76f, 0, 0.85f, 0.7f, 0.94f, 0, 1.1f, 0),
		heel = new Curve(0, 0, 0.14f, 0, 0.25f, 1, 0.34f, 0.9f, 0.6f, 0, 1.1f, 0);

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t), f = frown.At(t);
		ref var body = ref p["body"]; body.Move(0, sink.At(t), ahead.At(t)); body.Turn(h, 0);
		p["torso"].Turn(w, b, l);
		p["head"].Turn(-(h + w) * 0.9f, -b * 0.75f + f * 3, -l * 0.8f); // keeps looking at the target

		p["armL"].Move(0, lUp.At(t), lOut.At(t)); p["armL"].Turn(lYaw.At(t), lPitch.At(t), lRoll.At(t));
		p["foreL"].Pitch += lElbow.At(t);
		p["armR"].Turn(rYaw.At(t), rPitch.At(t), rRoll.At(t)); p["foreR"].Pitch += rElbow.At(t);
		p["handL"].Pitch += lElbow.At(t) * 0.1f; p["handR"].Pitch += rElbow.At(t - 0.03f) * 0.2f;

		p["chestL"].Z += jolt.At(t); p["chestR"].Z += jolt.At(t - 0.02f) * 0.8f;
		p["shoulderL"].Y += heave.At(t); p["shoulderR"].Y += heave.At(t - 0.03f) * 0.8f;
		p["brow"].Y -= f * 0.2f; p["brow"].Pitch += f * 5;

		float e = eyes.At(t); p["eyeR"].Show = Math.Max(p["eyeR"].Show, e); p["eyeL"].Show = Math.Max(p["eyeL"].Show, e);

		p.Plant("legL", "shinL", "footL", 0, lStep.At(t), lFoot.At(t));
		p.Plant("legR", "shinR", "footR", 0, rStep.At(t) + heel.At(t) * 0.85f, rFoot.At(t)); p["footR"].Pitch += heel.At(t) * 18; // pushes off over its toes
	}
}
}
