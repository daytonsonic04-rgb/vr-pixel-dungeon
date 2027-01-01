// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The leap at someone three or more cells away. The original shows one frame (12) for 0.1 s per cell, mostly 0.3 to 0.5 s: trunk nearly level, both arms and claws out ahead,
/// legs trailing behind. Hit: it lands on its victim. The game lifts and carries the body itself; what comes after Hit plays where it landed.
/// 0 to 0.1 s it bursts out of its crouch: the legs stretch and push off, the trunk pitches forwards, the arms whip up and ahead. To 0.3 s it flies: trunk nearly level, both arms
/// stretched out with the hooks spread, the far one (armR) a little ahead, legs trailing with hanging feet, skull up, jaw open, eyes flaring. To 0.4 s the legs swing under it and
/// both claws are torn down and inwards. Then it has landed: the knees give, the arms drag on down and through, the blow throws it back a little, it straightens, overshoots and settles.
sealed class RipperLeap : Motion {
	public RipperLeap() { Length = 0.95f; Hit = 0.4f; Frames = new[] { 12 }; Fps = 1; Calm = 0.15f; }

	static readonly Curve
		// hips: down for the push, up in the air, deep at the landing
		sink = new Curve(0, 0, 0.035f, -0.9f, 0.13f, 0.8f, 0.28f, 0.7f, 0.4f, -0.8f, 0.49f, -2.1f, 0.57f, -1.6f, 0.77f, 0.35f, 0.95f, 0),
		ahead = new Curve(0, 0, 0.14f, -2.4f, 0.3f, -2.8f, 0.4f, -0.8f, 0.47f, -0.6f, 0.58f, -1.9f, 0.8f, 0.3f, 0.95f, 0),
		hips = new Curve(0, 0, 0.12f, 27, 0.3f, 29, 0.4f, 16, 0.5f, 11, 0.62f, 3, 0.8f, -2, 0.95f, 0),
		belly = new Curve(0, 0, 0.035f, -3, 0.14f, 29, 0.3f, 31, 0.41f, 22, 0.49f, 20, 0.62f, 5, 0.8f, -2.5f, 0.95f, 0),
		chest = new Curve(0, 0, 0.04f, -5, 0.155f, 25, 0.3f, 23, 0.42f, 22, 0.5f, 23, 0.64f, 3, 0.82f, -3, 0.95f, 0),
		look = new Curve(0, 0, 0.04f, 5, 0.155f, -74, 0.3f, -76, 0.41f, -48, 0.5f, -36, 0.64f, -4, 0.82f, 4, 0.95f, 0),
		twist = new Curve(0, 0, 0.05f, 4, 0.18f, -9, 0.3f, -7, 0.42f, 7, 0.52f, 10, 0.68f, -2, 0.95f, 0),
		jaw = new Curve(0, 0, 0.05f, 0, 0.15f, 22, 0.36f, 25, 0.43f, 6, 0.5f, 14, 0.7f, 3, 0.85f, 0, 0.95f, 0),
		neck = new Curve(0, 0, 0.05f, 0, 0.16f, 1, 0.32f, 1, 0.44f, 0.4f, 0.6f, 0, 0.95f, 0),
		flare = new Curve(0, 0, 0.06f, 1, 0.45f, 1, 0.62f, 0, 0.95f, 0),
		// arms: pitch; they whip from behind up and ahead, and come down through the victim
		armR = new Curve(0, 0, 0.045f, 42, 0.15f, -154, 0.31f, -160, 0.4f, -98, 0.49f, -24, 0.58f, 0, 0.78f, 5, 0.95f, 0),
		armL = new Curve(0, 0, 0.055f, 46, 0.165f, -134, 0.32f, -142, 0.415f, -84, 0.5f, -16, 0.6f, 4, 0.8f, 4, 0.95f, 0),
		foreR = new Curve(0, 0, 0.045f, -26, 0.155f, 62, 0.31f, 66, 0.4f, 26, 0.5f, -26, 0.62f, -18, 0.8f, 3, 0.95f, 0),
		foreL = new Curve(0, 0, 0.055f, -30, 0.17f, 48, 0.32f, 52, 0.415f, 24, 0.51f, -34, 0.64f, -18, 0.82f, 3, 0.95f, 0),
		open = new Curve(0, 0, 0.05f, 4, 0.16f, -8, 0.3f, -12, 0.4f, 8, 0.5f, 12, 0.66f, -3, 0.95f, 0),
		wrist = new Curve(0, 0, 0.05f, 18, 0.18f, -4, 0.3f, -10, 0.4f, 10, 0.5f, -12, 0.68f, -6, 0.95f, 0),
		hook = new Curve(0, 0, 0.06f, 10, 0.18f, -18, 0.31f, -24, 0.41f, 26, 0.52f, 28, 0.7f, -4, 0.95f, 0),
		fan = new Curve(0, 0, 0.07f, 0, 0.18f, 18, 0.31f, 20, 0.41f, -4, 0.52f, -6, 0.72f, 2, 0.95f, 0),
		// feet, from where they stand: the far one leaves last and lands first
		backR = new Curve(0, 0, 0.035f, 0, 0.15f, -7.4f, 0.27f, -7.9f, 0.34f, -3.2f, 0.395f, 0, 0.95f, 0),
		backL = new Curve(0, 0, 0.02f, 0, 0.14f, -5.2f, 0.28f, -5.8f, 0.36f, -2, 0.41f, 0, 0.95f, 0),
		upR = new Curve(0, 0, 0.04f, 0, 0.09f, 0.9f, 0.18f, 3.1f, 0.27f, 3.3f, 0.34f, 2, 0.395f, 0, 0.95f, 0),
		upL = new Curve(0, 0, 0.02f, 0, 0.08f, 1.1f, 0.16f, 2.6f, 0.28f, 3, 0.35f, 1.9f, 0.41f, 0, 0.95f, 0),
		kneeR = new Curve(0, 0, 0.03f, 0, 0.09f, -22, 0.15f, -66, 0.2f, -58, 0.28f, -42, 0.35f, -4, 0.41f, 0, 0.95f, 0),
		kneeL = new Curve(0, 0, 0.02f, 0, 0.1f, -56, 0.18f, -40, 0.28f, -26, 0.35f, 2, 0.42f, 28, 0.49f, 56, 0.57f, 58, 0.66f, 34, 0.77f, 0, 0.95f, 0),
		footR = new Curve(0, 0, 0.04f, 4, 0.09f, 34, 0.2f, 62, 0.28f, 58, 0.36f, -14, 0.41f, 0, 0.95f, 0),
		footL = new Curve(0, 0, 0.02f, 4, 0.08f, 42, 0.18f, 74, 0.29f, 70, 0.37f, -12, 0.425f, 0, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		p["hips"].Move(0, sink.At(t), ahead.At(t)); p["hips"].Pitch += hips.At(t);
		p["belly"].Turn(twist.At(t) * 0.4f, belly.At(t)); p["chest"].Turn(twist.At(t), chest.At(t));
		p["head"].Turn(-twist.At(t) * 1.2f, look.At(t));
		float j = jaw.At(t); p["jaw"].Pitch += j; p["head"].Move(0, neck.At(t) * 1.3f, j * 0.04f - neck.At(t) * 1.5f); p["flare"].Show = flare.At(t);
		p["armR"].Turn(0, armR.At(t), open.At(t)); p["armL"].Turn(0, armL.At(t), open.At(t) * 1.2f);
		p["foreR"].Pitch += foreR.At(t); p["foreL"].Pitch += foreL.At(t);
		Claws(p, "handR", "hookR1", "hookR2", t); Claws(p, "handL", "hookL1", "hookL2", t - 0.012f);
		// Planted all the time, with the spot carried along in the air: the idle below plants the feet too, and what is not planted anew here would stay on the floor.
		// The feet turn against the floor, whatever the legs do.
		Foot(p, "legR", "shinR", "footR", kneeR.At(t), footR.At(t), upR.At(t), backR.At(t));
		Foot(p, "legL", "shinL", "footL", kneeL.At(t), footL.At(t), upL.At(t), backL.At(t));
	}

	static void Foot(Poser p, string leg, string shin, string foot, float knee, float heel, float up, float back) {
		p[shin].Pitch += knee; p[foot].Pitch += heel;
		p.Plant(leg, shin, foot, 0, System.Math.Max(up, Sculptor.Sin(heel) * 3.7f), back); // the toes stay above the floor when the heel lifts
	}

	static void Claws(Poser p, string hand, string outer, string inner, float t) {
		p[hand].Pitch += wrist.At(t);
		p[outer].Turn(fan.At(t), hook.At(t)); p[inner].Turn(-fan.At(t), hook.At(t - 0.01f));
	}
}
}
