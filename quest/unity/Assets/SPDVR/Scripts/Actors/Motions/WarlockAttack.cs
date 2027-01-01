// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, next to his foe: the right hand comes off the robe (frame 5), then the upper body shifts forwards and the bare right arm shoots out level at
/// chest height (frame 6); it lands at 0.25 s. The feet do not move.
/// Here: he sinks and coils, the right shoulder turned away, the elbow behind him, the hand beside the ribs with its claws spread wide, the left hand
/// forwards, the eyes on the foe (0.12 s). Hips, chest, shoulder, arm and hand then unwind one after the other into a thrust of the open claw (0.25 s), the
/// left arm swinging back. The claws snap shut, and he tears the hand down and across to himself, sways back past his stoop and sinks into it again.
/// Fur, beard, hem and the loose skull on his head come late and swing on. No magic: everything is in the hand.
sealed class WarlockAttack : Motion {
	public WarlockAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 0, 5, 6 }; Fps = 12; }

	static readonly Curve
		// the robe
		hipZ = new Curve(0, 0, 0.1f, -1.5f, 0.21f, 1.9f, 0.29f, 1.8f, 0.58f, -0.6f, 0.8f, 0.1f, 0.95f, 0),
		hipY = new Curve(0, 0, 0.1f, -0.7f, 0.2f, 0.1f, 0.3f, -0.3f, 0.5f, 0.15f, 0.95f, 0),
		hipYaw = new Curve(0, 0, 0.1f, 9, 0.21f, -9, 0.3f, -8, 0.58f, 3, 0.95f, 0),
		hem = new Curve(0, 0, 0.14f, 5, 0.3f, -7, 0.48f, 6, 0.68f, -3, 0.95f, 0),
		// the chest
		twist = new Curve(0, 0, 0.12f, 30, 0.235f, -30, 0.28f, -30, 0.4f, -20, 0.6f, 10, 0.8f, -2, 0.95f, 0),
		bow = new Curve(0, 0, 0.11f, -14, 0.24f, 17, 0.28f, 17, 0.4f, 14, 0.62f, -6, 0.82f, 1, 0.95f, 0),
		nod = new Curve(0, 0, 0.12f, 11, 0.24f, -15, 0.3f, -14, 0.62f, 5, 0.95f, 0),
		// the right arm
		capZ = new Curve(0, 0, 0.12f, -0.8f, 0.245f, 1.5f, 0.3f, 1.4f, 0.6f, -0.3f, 0.95f, 0),
		armPitch = new Curve(0, 0, 0.12f, 58, 0.16f, 42, 0.25f, -73, 0.275f, -72, 0.37f, -42, 0.48f, -2, 0.66f, 12, 0.95f, 0),
		armYaw = new Curve(0, 0, 0.12f, 10, 0.25f, 21, 0.28f, 19, 0.4f, -12, 0.5f, -12, 0.7f, 3, 0.95f, 0),
		forePitch = new Curve(0, 0, 0.12f, -62, 0.17f, -56, 0.25f, 30, 0.28f, 29, 0.37f, 10, 0.48f, -16, 0.66f, -8, 0.95f, 0),
		handPitch = new Curve(0, 0, 0.13f, -15, 0.25f, -8, 0.29f, 4, 0.4f, 24, 0.66f, 6, 0.95f, 0),
		claws = new Curve(0, 0, 0.11f, -95, 0.19f, -112, 0.25f, -82, 0.265f, -70, 0.32f, -5, 0.46f, 18, 0.7f, -14, 0.95f, 0),
		spread = new Curve(0, 0, 0.11f, 1, 0.25f, 1, 0.32f, 0, 0.95f, 0),
		// the left arm
		leftPitch = new Curve(0, 0, 0.13f, -32, 0.26f, 42, 0.34f, 40, 0.62f, -9, 0.95f, 0),
		leftFore = new Curve(0, 0, 0.13f, 8, 0.28f, -24, 0.62f, 6, 0.95f, 0),
		// what hangs loose
		fur = new Curve(0, 0, 0.1f, -4, 0.19f, 26, 0.33f, -4, 0.47f, 18, 0.66f, -3, 0.82f, 4, 0.95f, 0),
		beard = new Curve(0, 0, 0.14f, -8, 0.22f, 9, 0.33f, -13, 0.5f, 7, 0.7f, -5, 0.95f, 0),
		tip = new Curve(0, 0, 0.16f, -9, 0.25f, 12, 0.38f, -15, 0.56f, 12, 0.75f, -6, 0.95f, 0),
		rattle = new Curve(0, 0, 0.24f, -3, 0.29f, 7, 0.34f, -5, 0.4f, 3.5f, 0.47f, -2, 0.55f, 1, 0.7f, 0, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		float z = hipZ.At(t), tw = twist.At(t), yaw = hipYaw.At(t), c = claws.At(t), w = spread.At(t), f = fur.At(t);
		p["hips"].Move(0, hipY.At(t), z); p["hips"].Turn(yaw, 0);
		p["skirt"].Move(0, 0, z * 0.6f); p["skirt"].Turn(yaw * 0.6f, z * 1.8f); p["hem"].Turn(0, hem.At(t) * 0.5f);
		p["torso"].Turn(tw, bow.At(t));
		p["head"].Turn(-(tw + yaw) * 0.92f, nod.At(t));

		float cap = capZ.At(t); p["shoulderR"].Move(cap > 0 ? cap * 0.45f : 0, 0, cap); // outwards too, clear of the beard
		p["armR"].Turn(armYaw.At(t), armPitch.At(t)); p["foreR"].Turn(0, forePitch.At(t)); p["handR"].Turn(0, handPitch.At(t));
		p["fingR1"].Turn(-42 * w, c); p["fingR2"].Turn(0, c * 1.08f); p["fingR3"].Turn(42 * w, c * 0.94f);
		p["thumbR"].Turn(-45 * w, -25 * w);
		float l = 1 + 0.5f * w; p["fingR1"].Size(1, l, 1); p["fingR2"].Size(1, l, 1); p["fingR3"].Size(1, l, 1);

		float a = leftPitch.At(t);
		p["shoulderL"].Z -= a * 0.015f; p["armL"].Turn(0, a); p["foreL"].Turn(0, leftFore.At(t));

		p["mantle"].Turn(-tw * 0.12f, 0);
		p["furR"].Roll -= f; p["furL"].Roll += f * 0.8f; p["furB"].Pitch += f * 1.1f;
		p["beard"].Turn(0, beard.At(t)); p["beardTip"].Turn(0, tip.At(t));
		float r = rattle.At(t); p["helmet"].Turn(r * 0.5f, r * 0.7f, -r * 0.6f); p["helmet"].Y += r > 0 ? r * 0.05f : 0;
	}
}
}
