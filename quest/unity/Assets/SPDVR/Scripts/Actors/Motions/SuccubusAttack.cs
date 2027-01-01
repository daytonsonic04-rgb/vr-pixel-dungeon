// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: both arms spread low and wide, the near fist (armR, as in the still bodies) goes up beside the head, then she throws herself forwards behind it: the arm comes down
/// across the chest, the rear leg is stretched out behind, the mouth opens to bared teeth ("snarl"). The blow lands at the end of the third frame.
/// Here: she opens up, arms low and wide, and turns the striking shoulder back, weight on the rear leg; the fist whips up beside her head. Hips, torso, shoulder, elbow
/// and fist then come round one after the other into a long step of the same side's leg, the other arm swings back as a counterweight, and the fist hammers down in an arc
/// that is furthest ahead at the hit. It follows through to her other hip while the hair flies past the face and the skirt plates flap; she draws herself
/// up proudly, a little too far back, steps home, and the hair settles last.
sealed class SuccubusAttack : Motion {
	public SuccubusAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 9, 10, 11 }; Fps = 12; }

	// yaw > 0 takes the right shoulder back, < 0 brings it ahead
	static readonly Curve
		hips = new Curve(0, 0, 0.08f, 9, 0.13f, 8, 0.22f, -13, 0.32f, -13, 0.62f, 2, 0.8f, 0),
		ahead = new Curve(0, 0, 0.09f, -1.1f, 0.14f, -0.7f, 0.24f, 2.6f, 0.36f, 2.8f, 0.66f, -0.5f, 0.86f, 0),
		sink = new Curve(0, 0, 0.08f, -0.35f, 0.15f, 0.15f, 0.25f, -0.5f, 0.36f, -0.7f, 0.66f, 0.4f, 0.86f, 0),
		twist = new Curve(0, 0, 0.1f, 20, 0.15f, 17, 0.245f, -18, 0.29f, -19, 0.4f, -23, 0.68f, 4, 0.88f, 0),
		bow = new Curve(0, 0, 0.07f, 3, 0.14f, -8, 0.25f, 18, 0.29f, 18, 0.39f, 22, 0.67f, -11, 0.83f, 2, 0.93f, 0),
		lean = new Curve(0, 0, 0.14f, -5, 0.25f, 4, 0.4f, 6, 0.7f, -2, 0.9f, 0),
		// the striking arm
		raise = new Curve(0, 0, 0.06f, 22, 0.14f, -128, 0.175f, -126, 0.25f, -80, 0.285f, -73, 0.4f, -38, 0.53f, -34, 0.74f, 17, 0.94f, 0),
		across = new Curve(0, 0, 0.06f, -26, 0.14f, -66, 0.18f, -60, 0.22f, -26, 0.25f, 4, 0.285f, 12, 0.4f, 52, 0.51f, 46, 0.74f, -20, 0.94f, 0),
		elbow = new Curve(0, 0, 0.06f, -16, 0.14f, -48, 0.19f, -50, 0.25f, 16, 0.285f, 12, 0.4f, -12, 0.56f, -34, 0.78f, 5, 0.95f, 0),
		shrug = new Curve(0, 0, 0.06f, 0, 0.14f, 1, 0.19f, 1, 0.25f, 0.5f, 0.3f, 0.45f, 0.42f, 0.4f, 0.6f, 0), // lifts the shoulder and lengthens the short arm, past the hair
		// the other one
		raise2 = new Curve(0, 0, 0.07f, 16, 0.15f, -30, 0.26f, 48, 0.38f, 56, 0.68f, 10, 0.78f, -5, 0.93f, 0),
		out2 = new Curve(0, 0, 0.07f, 30, 0.15f, 46, 0.26f, 22, 0.38f, 26, 0.67f, 18, 0.9f, 0),
		elbow2 = new Curve(0, 0, 0.08f, -20, 0.16f, -34, 0.28f, -16, 0.4f, -32, 0.74f, 2, 0.95f, 0),
		// feet
		step = new Curve(0, 0, 0.13f, 0, 0.235f, 3.6f, 0.5f, 3.6f, 0.68f, 0), stepUp = new Curve(0, 0, 0.12f, 0, 0.18f, 1.1f, 0.235f, 0, 0.5f, 0, 0.59f, 0.8f, 0.68f, 0),
		back = new Curve(0, 0, 0.15f, 0, 0.26f, -0.3f, 0.6f, -0.3f, 0.74f, 0), backUp = new Curve(0, 0, 0.16f, 0, 0.24f, 0.75f, 0.55f, 0.75f, 0.66f, 0.9f, 0.74f, 0),
		// what hangs comes late
		hair = new Curve(0, 0, 0.12f, -7, 0.24f, 24, 0.37f, -20, 0.52f, -10, 0.7f, 14, 0.84f, -5, 0.95f, 0),
		tip = new Curve(0, 0, 0.15f, -6, 0.28f, 26, 0.42f, -18, 0.57f, -12, 0.75f, 16, 0.87f, -6, 0.95f, 0),
		sway = new Curve(0, 0, 0.13f, -8, 0.25f, 14, 0.38f, -9, 0.56f, 4, 0.75f, -4, 0.95f, 0),
		flap = new Curve(0, 0, 0.12f, -6, 0.25f, 16, 0.38f, -14, 0.55f, 8, 0.75f, -5, 0.95f, 0),
		snarl = new Curve(0, 0, 0.14f, 0, 0.18f, 1, 0.46f, 1, 0.54f, 0);

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t)); p["body"].Yaw += h;
		p["torso"].Turn(w, b, l);
		p["head"].Turn(-(h + w) * 0.9f, -b * 0.72f, -l * 0.6f);
		p["chest"].Size(1, 1, 1 - b * 0.003f);
		float u = shrug.At(t);
		p["armR"].Move(u * 0.7f, u * 0.9f, 0); p["armR"].Size(1, 1 + u * 0.24f, 1);
		p["armR"].Turn(0, raise.At(t), across.At(t)); p["foreR"].Pitch += elbow.At(t);
		p["armL"].Turn(0, raise2.At(t), out2.At(t)); p["foreL"].Pitch += elbow2.At(t);
		p.Plant("legR", "shinR", "footR", 0, stepUp.At(t), step.At(t));
		p.Plant("legL", "shinL", "footL", 0, backUp.At(t), back.At(t));
		float a = hair.At(t), s = sway.At(t), f = flap.At(t);
		p["hairB"].Pitch += a; p["tipB"].Pitch += tip.At(t);
		p["hairR"].Turn(0, a * 0.8f, s); p["hairL"].Turn(0, a * 0.65f, s);
		p["skirtF"].Pitch -= System.Math.Abs(f) * 0.9f; p["skirtB"].Pitch += f;
		p["snarl"].Show = snarl.At(t);
	}
}
}
