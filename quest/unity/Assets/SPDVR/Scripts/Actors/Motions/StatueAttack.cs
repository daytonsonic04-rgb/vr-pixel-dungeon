// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 8 both arms spread wide, eyes red; 9 the left fist (-x) up beside the helmet, the right arm stays out as a counterweight; 10 the body
/// turns and steps forward, and the fist comes down across the chest. The blow lands after the three frames (0.25 s).
/// Here one heavy hammer blow: eyes red, arms thrown wide while the knees sink; the torso winds up to the striking side with the fist above the
/// helmet; hips, torso, shoulder, elbow follow each other into a step, the fist falls in an arc to the target's chest, sticks there with a jolt,
/// sinks on, and the stone slowly pulls itself upright, a little too far, sets the foot back and goes grey.
sealed class StatueAttack : Motion {
	public StatueAttack() { Length = 1.05f; Hit = 0.25f; Frames = new[] { 8, 9, 10 }; Fps = 12; }

	static readonly Curve
		eyes = new Curve(0, 0, 0.03f, 1, 0.74f, 1, 1.03f, 0),
		sink = new Curve(0, 0, 0.05f, -0.6f, 0.13f, -0.1f, 0.25f, -0.7f, 0.34f, -0.85f, 0.75f, -0.1f, 0.88f, -0.4f, 1.05f, 0),
		ahead = new Curve(0, 0, 0.05f, -0.2f, 0.12f, -1, 0.24f, 1.7f, 0.34f, 1.8f, 0.75f, -0.3f, 1.05f, 0),
		hipTurn = new Curve(0, 0, 0.11f, -8, 0.22f, 14, 0.34f, 13, 0.75f, -1, 1.05f, 0),
		// the front goes to -x (the striking side) and then to +x
		turn = new Curve(0, 0, 0.05f, -5, 0.13f, -15, 0.25f, 30, 0.36f, 35, 0.75f, -3, 1.05f, 0),
		bow = new Curve(0, 0, 0.05f, -3, 0.13f, -9, 0.25f, 20, 0.28f, 17, 0.38f, 24, 0.76f, -3, 1.05f, 0),
		lean = new Curve(0, 0, 0.13f, -5, 0.25f, 4, 0.37f, 5, 0.75f, 0),
		upL = new Curve(0, 0, 0.05f, -25, 0.125f, -126, 0.165f, -128, 0.25f, -80, 0.28f, -83, 0.42f, -42, 0.75f, 5, 0.9f, -2, 1.05f, 0),
		outL = new Curve(0, 0, 0.05f, 72, 0.125f, 54, 0.17f, 45, 0.25f, 18, 0.29f, 14, 0.42f, -10, 0.62f, 4, 0.8f, 7, 1.05f, 0),
		// swings the raised arm forwards round the shoulder, out from behind the helmet
		roundL = new Curve(0, 0, 0.05f, 8, 0.13f, 54, 0.18f, 42, 0.25f, 0),
		foreL = new Curve(0, 0, 0.05f, -4, 0.125f, -38, 0.17f, -46, 0.25f, 8, 0.28f, 1, 0.42f, -22, 0.75f, -12, 1.05f, 0),
		upR = new Curve(0, 0, 0.05f, 0, 0.14f, -15, 0.27f, 38, 0.4f, 45, 0.86f, -7, 1.05f, 0),
		outR = new Curve(0, 0, 0.05f, -68, 0.14f, -82, 0.27f, -42, 0.4f, -38, 0.7f, -20, 0.92f, 3, 1.05f, 0),
		foreR = new Curve(0, 0, 0.06f, -6, 0.15f, -8, 0.29f, -34, 0.42f, -22, 0.8f, -8, 1.05f, 0),
		// the shoulder goes up with the fist and is thrust out with the blow
		shoulderUp = new Curve(0, 0, 0.05f, 0.3f, 0.13f, 2.3f, 0.17f, 2.2f, 0.25f, 0.3f, 0.42f, -0.3f, 0.75f, 0), thrust = new Curve(0, 0, 0.14f, -0.6f, 0.25f, 1.5f, 0.3f, 1.4f, 0.7f, 0),
		reach = new Curve(0, 1, 0.06f, 1.04f, 0.14f, 1.15f, 0.25f, 1.22f, 0.3f, 1.15f, 0.5f, 1),
		step = new Curve(0, 0, 0.11f, 0, 0.23f, 3, 0.52f, 3, 0.82f, 0),
		lift = new Curve(0, 0, 0.11f, 0, 0.17f, 1.3f, 0.23f, 0, 0.52f, 0, 0.66f, 0.8f, 0.82f, 0),
		jolt = new Curve(0, 0, 0.25f, 0, 0.275f, 1, 0.31f, -0.5f, 0.35f, 0.2f, 0.4f, 0),
		skirtSwing = new Curve(0, 0, 0.08f, 3, 0.17f, 10, 0.28f, -16, 0.4f, -9, 0.56f, -14, 0.82f, 6, 0.94f, -2, 1.05f, 0);

	public override void Pose(Poser p, float t) {
		p["eyeR"].Show = p["eyeL"].Show = System.Math.Max(p["eyeL"].Show, eyes.At(t)); // they may be red already
		float j = jolt.At(t), y = sink.At(t), z = ahead.At(t), h = hipTurn.At(t), w = turn.At(t), b = bow.At(t), l = lean.At(t);
		foreach (var part in moved) p[part].Move(0, y, z);
		p["torso"].Turn(w + h * 0.3f, b, l);
		p["head"].Turn(-(w + h * 0.3f) * 0.85f, -b * 0.75f + j * 7, -l * 0.8f);
		p["skirt"].Turn(-w * 0.35f, skirtSwing.At(t));
		float aL = upL.At(t), oL = outL.At(t), oR = outR.At(t);
		p["armL"].Turn(roundL.At(t), aL + j * 3, oL); p["foreL"].Turn(0, foreL.At(t));
		float up = shoulderUp.At(t), fwd = thrust.At(t); p["armL"].Move(0, up, fwd); p["padL"].Move(0, up, fwd);
		p["armL"].Size(1, reach.At(t), 1);
		p["armR"].Turn(0, upR.At(t), oR); p["foreR"].Turn(0, foreR.At(t));
		p["padL"].Turn(0, aL * 0.2f, oL * 0.3f); p["padL"].Y += j * 0.35f;
		p["padR"].Turn(0, 0, oR * 0.3f); p["padR"].Y += j * 0.25f;
		// a slanting shin would come through its sole: such a foot stands a hair higher
		float s = step.At(t);
		p.Plant("legL", "shinL", "footL", 0, lift.At(t) + 0.12f * System.Math.Abs(s - z), s);
		p.Plant("legR", "shinR", "footR", 0, 0.12f * System.Math.Abs(z), 0);
	}
	static readonly string[] moved = { "torso", "legL", "legR" };
}
}
