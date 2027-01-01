// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: mouth open, draws the dagger back to his side, brings it forwards across the belly and thrusts it straight out with a stretched arm.
/// The bandit's blow lands at 0.25 s, the thief's at 0.33 s (one more frame): the blade stays far out until then.
/// Here: he shrinks back onto his rear foot, the dagger drawn to his ribs with the point still on the victim, the free hand up as a guard, the cloak's front
/// swinging open. Then the left foot lunges, the hips drive forwards, the torso untwists and bows, and the short arm shoots out level from the side to the
/// middle, the free arm flung back. At full reach a small push and a twist of the blade. He snatches it back while the free hand grabs for loot, leans
/// back a little too far and settles; hem and hood point swing out last. The eyes never leave the victim.
/// The wrist undoes the turns of body and arm, so that the blade always points ahead: change twist, bow or the k curves, and it must be aimed again.
sealed class ThiefAttack : Motion {
	public ThiefAttack() { Length = 0.8f; Hit = 0.25f; Frames = new[] { 10, 11, 12, 0 }; Fps = 12; }

	static readonly Curve
		hipX = new Curve(0, 0, 0.1f, 0.5f, 0.25f, -0.3f, 0.33f, -0.4f, 0.5f, 0.2f, 0.8f, 0),
		hipY = new Curve(0, 0, 0.1f, -0.7f, 0.17f, -0.2f, 0.25f, -0.6f, 0.33f, -0.75f, 0.47f, 0, 0.58f, -0.35f, 0.8f, 0),
		hipZ = new Curve(0, 0, 0.1f, -1.6f, 0.225f, 2.3f, 0.33f, 2.7f, 0.5f, -0.8f, 0.65f, 0.2f, 0.8f, 0),
		stepY = new Curve(0, 0, 0.09f, 0, 0.15f, 1.1f, 0.21f, 0, 0.36f, 0, 0.43f, 0.9f, 0.52f, 0, 0.8f, 0),
		stepZ = new Curve(0, 0, 0.09f, 0, 0.21f, 3.7f, 0.36f, 3.7f, 0.52f, 0, 0.8f, 0),
		twist = new Curve(0, 0, 0.11f, -31, 0.235f, 34, 0.33f, 39, 0.49f, -13, 0.64f, 4, 0.8f, 0),
		bow = new Curve(0, 0, 0.11f, -10, 0.24f, 22, 0.33f, 25, 0.5f, -9, 0.66f, 3, 0.8f, 0),
		headYaw = new Curve(0, 0, 0.06f, 16, 0.11f, 27, 0.15f, 14, 0.18f, -7, 0.21f, -26, 0.25f, -36, 0.33f, -40, 0.39f, -24, 0.45f, 2, 0.5f, 10, 0.64f, -3, 0.8f, 0),
		headNod = new Curve(0, 0, 0.11f, 7, 0.18f, -6, 0.25f, -18, 0.33f, -20, 0.39f, -14, 0.5f, 7, 0.66f, -3, 0.8f, 0),
		headTilt = new Curve(0, 0, 0.11f, -3, 0.25f, -10, 0.33f, -11, 0.5f, 0, 0.8f, 0),
		kx = new Curve(0, -3, 0.12f, -5.5f, 0.18f, -4.6f, 0.25f, -1.4f, 0.33f, -1, 0.44f, -4.2f, 0.58f, -3.6f, 0.8f, -3),
		ky = new Curve(0, 4.2f, 0.12f, 6.1f, 0.18f, 4.9f, 0.25f, 4.8f, 0.33f, 4.9f, 0.45f, 5, 0.8f, 4.2f),
		kz = new Curve(0, 5.2f, 0.12f, 0.2f, 0.18f, 4, 0.25f, 11.6f, 0.33f, 12, 0.46f, 4, 0.62f, 5.4f, 0.8f, 5.2f),
		fx = new Curve(0, 4.1f, 0.11f, 2.6f, 0.27f, 6.3f, 0.35f, 6.5f, 0.48f, 2.6f, 0.58f, 3.2f, 0.8f, 4.1f),
		fy = new Curve(0, 4.6f, 0.11f, 5.6f, 0.27f, 4.5f, 0.35f, 4.8f, 0.48f, 5.6f, 0.8f, 4.6f),
		fz = new Curve(0, 4.6f, 0.11f, 6.6f, 0.27f, -1.8f, 0.35f, -2.2f, 0.48f, 7.5f, 0.58f, 5.4f, 0.8f, 4.6f),
		more = new Curve(0, 0, 0.15f, 0, 0.25f, 1, 0.34f, 1, 0.42f, 0, 0.8f, 0),
		wristYaw = new Curve(0, 0, 0.06f, 20, 0.11f, 50, 0.15f, 50, 0.18f, 15, 0.21f, -10, 0.25f, -13, 0.33f, -18, 0.42f, 22, 0.5f, 25, 0.62f, 15, 0.8f, 0),
		wristPitch = new Curve(0, 0, 0.06f, 24, 0.11f, 25, 0.15f, 50, 0.18f, 70, 0.21f, 51, 0.25f, 42, 0.33f, 42, 0.42f, 24, 0.5f, -5, 0.62f, 15, 0.8f, 0),
		bladeYaw = new Curve(0, 0, 0.06f, 3, 0.13f, 13, 0.16f, -2, 0.19f, -21, 0.21f, -1, 0.33f, 0, 0.39f, -8, 0.45f, 2, 0.8f, 0),
		bladePitch = new Curve(0, 0, 0.06f, 3, 0.11f, 12, 0.155f, 20, 0.19f, 8, 0.21f, -1, 0.25f, -2, 0.33f, -1, 0.45f, -4, 0.8f, 0),
		spin = new Curve(0, 0, 0.2f, 0, 0.25f, 15, 0.33f, 75, 0.5f, 0, 0.8f, 0),
		grab = new Curve(0, 0, 0.1f, -15, 0.26f, -20, 0.42f, -25, 0.5f, 65, 0.62f, 60, 0.8f, 0),
		mouth = new Curve(0, 0, 0.05f, 1, 0.5f, 1, 0.6f, 0, 0.8f, 0),
		front = new Curve(0, 0, 0.11f, -24, 0.25f, -6, 0.36f, -10, 0.48f, -18, 0.62f, 2, 0.72f, -3, 0.8f, 0),
		rear = new Curve(0, 0, 0.1f, 3, 0.25f, -20, 0.34f, -24, 0.5f, 3, 0.64f, -7, 0.8f, 0),
		tip = new Curve(0, 0, 0.12f, -10, 0.25f, 24, 0.34f, 14, 0.5f, -16, 0.66f, 9, 0.8f, 0);

	public override void Pose(Poser p, float t) {
		p["hips"].Move(hipX.At(t), hipY.At(t), hipZ.At(t));
		p.Plant("legL", "shinL", "footL", 0, stepY.At(t), stepZ.At(t)); p.Plant("legR", "shinR", "footR");
		p["torso"].Turn(twist.At(t), bow.At(t));
		p["head"].Turn(headYaw.At(t), headNod.At(t), headTilt.At(t));
		p.Reach("armL", "foreL", "handL", kx.At(t), ky.At(t), kz.At(t));
		p.Reach("armR", "foreR", "handR", fx.At(t), fy.At(t), fz.At(t));
		float m = more.At(t);
		p["armL"].Size(1, 1, 1 + 0.12f * m); p["foreL"].Size(1, 1, 1 + 0.12f * m); p["handL"].Z += m; p["handL"].Turn(wristYaw.At(t), wristPitch.At(t));
		p["knife"].Turn(bladeYaw.At(t), bladePitch.At(t), spin.At(t));
		p["finger1"].Pitch += grab.At(t - 0.02f); p["finger2"].Pitch += grab.At(t); p["finger3"].Pitch += grab.At(t + 0.02f);
		p["mouth"].Show = mouth.At(t);
		p["hemL"].Pitch += front.At(t); p["hemR"].Pitch += front.At(t - 0.03f) * 0.7f;
		p["hemBL"].Pitch += rear.At(t); p["hemBR"].Pitch += rear.At(t - 0.02f) * 0.85f;
		p["tip1"].Pitch += tip.At(t); p["tip2"].Pitch += tip.At(t - 0.05f) * 1.3f;
	}
}
}
