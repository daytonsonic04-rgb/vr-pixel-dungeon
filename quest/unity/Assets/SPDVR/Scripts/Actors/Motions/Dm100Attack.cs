// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Close up. Original: the right arm is drawn in and back, then the body rises and steps forward and the arm is flung at the enemy; the left one stays propped on the floor.
/// Here: it sinks and twists back, hauling the right claw up behind its elbow, open; the left claw stays on the floor as a prop and the lens on the enemy. Then the right foot stamps
/// forward, hips, hull and shoulder follow one after the other while the hull rises on its piston, and last the long forearm whips over the top and stabs at the enemy's chest,
/// where the claw snaps shut. A shudder; the arm swings down in a wide arc, the hull untwists too far, the foot steps back, the claw is set down and bounces, the pack rattles out.
sealed class Dm100Attack : Motion {
	public Dm100Attack() { Length = 0.95f; Hit = 0.33f; Frames = new[] { 2, 3, 4, 0 }; Fps = 12; }

	static readonly Curve
		// the foot leaves first, then hips, twist, bow: each a little later
		step = new Curve(0, 0, 0.14f, 0, 0.27f, 3.6f, 0.47f, 3.6f, 0.66f, 0, 0.95f, 0),
		lift = new Curve(0, 0, 0.14f, 0, 0.2f, 1.5f, 0.27f, 0, 0.47f, 0, 0.56f, 1.1f, 0.66f, 0, 0.95f, 0),
		hipZ = new Curve(0, 0, 0.14f, -1.2f, 0.3f, 2.1f, 0.38f, 2.2f, 0.68f, -0.4f, 0.95f, 0),
		hipY = new Curve(0, 0, 0.13f, -0.9f, 0.3f, 0.6f, 0.38f, 0.5f, 0.56f, 0.1f, 0.7f, -0.5f, 0.84f, 0.1f, 0.95f, 0),
		hipYaw = new Curve(0, 0, 0.13f, 8, 0.29f, -9, 0.38f, -9, 0.66f, 2, 0.95f, 0),
		rise = new Curve(0, 0, 0.13f, -0.3f, 0.3f, 1.8f, 0.38f, 1.5f, 0.64f, -0.3f, 0.8f, 0.15f, 0.95f, 0),
		yaw = new Curve(0, 0, 0.15f, 22, 0.32f, -16, 0.38f, -16, 0.62f, 7, 0.8f, -2, 0.95f, 0),
		pitch = new Curve(0, 0, 0.15f, -9, 0.33f, 13, 0.38f, 12, 0.6f, -5, 0.77f, 2, 0.95f, 0),
		roll = new Curve(0, 0, 0.15f, -5, 0.24f, -4, 0.34f, 5, 0.6f, -2, 0.95f, 0),
		// the right wrist, in the body's space
		x = new Curve(0, 6.93f, 0.1f, 6.7f, 0.16f, 7.2f, 0.24f, 6.8f, 0.33f, 2.3f, 0.37f, 2.4f, 0.5f, 7.8f, 0.6f, 9.4f, 0.74f, 6.93f, 0.95f, 6.93f),
		y = new Curve(0, 2.62f, 0.1f, 5, 0.16f, 8, 0.24f, 13.4f, 0.33f, 8.2f, 0.37f, 7.9f, 0.5f, 6.2f, 0.6f, 4.6f, 0.74f, 2.62f, 0.8f, 3.2f, 0.87f, 2.62f, 0.95f, 2.62f),
		z = new Curve(0, 1.3f, 0.1f, -3.2f, 0.16f, -5.5f, 0.24f, 1, 0.33f, 10.7f, 0.37f, 10.5f, 0.5f, 7, 0.6f, 4, 0.74f, 1.3f, 0.95f, 1.3f),
		// where the elbow goes: its turn before the reach
		armPitch = new Curve(0, 0, 0.1f, -40, 0.17f, -25, 0.3f, -50, 0.38f, -45, 0.74f, 0, 0.95f, 0),
		armRoll = new Curve(0, 0, 0.1f, -12, 0.17f, -25, 0.3f, -15, 0.38f, -12, 0.74f, 0, 0.8f, -6, 0.88f, 1, 0.95f, 0),
		armYaw = new Curve(0, 0, 0.12f, -10, 0.28f, 0, 0.95f, 0),
		hand = new Curve(0, 0, 0.1f, 25, 0.25f, 30, 0.33f, -4, 0.45f, 12, 0.6f, -12, 0.74f, 0, 0.95f, 0),
		open = new Curve(0, 0, 0.13f, 32, 0.295f, 36, 0.33f, -19, 0.4f, -17, 0.56f, 14, 0.74f, 0, 0.95f, 0),
		grip = new Curve(0, 0, 0.14f, 6, 0.3f, 16, 0.42f, 15, 0.7f, 0, 0.95f, 0),
		shudder = new Curve(0, 0, 0.33f, 0, 0.345f, 1, 0.48f, 0, 0.95f, 0),
		eye = new Curve(0, 0, 0.15f, -0.2f, 0.33f, 0.1f, 0.36f, 0.35f, 0.5f, 0, 0.95f, 0),
		pack = new Curve(0, 0, 0.15f, 0.1f, 0.26f, -0.5f, 0.36f, 0.1f, 0.44f, -0.35f, 0.54f, 0.05f, 0.64f, -0.2f, 0.74f, 0, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		float a = yaw.At(t), b = pitch.At(t), hy = hipYaw.At(t), s = shudder.At(t), o = open.At(t);
		ref var hips = ref p["hips"]; hips.Move(0, hipY.At(t), hipZ.At(t)); hips.Turn(hy, 0);
		ref var hull = ref p["hull"]; hull.Move(0, rise.At(t), 0);
		hull.Turn(a + s * 2.5f * Wave.Free(t, 22), b + s * 1.5f * Wave.Free(t, 27, 0.3f), roll.At(t));
		p.Plant("legR", "shinR", "footR", 0, lift.At(t), step.At(t));
		p.Plant("legL", "shinL", "footL");
		p.Reach("armL", "foreL", "handL", -6.93f, 2.62f, 1.3f, 0);
		p["armR"].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t));
		p.Reach("armR", "foreR", "handR", x.At(t), y.At(t), z.At(t), 0);
		p["handR"].Turn(0, hand.At(t));
		p["clawR"].Pitch -= o; p["thumbR"].Pitch += o;
		// the prop digs its fingers in while it carries the swing
		float g = grip.At(t); p["clawL"].Pitch -= g; p["thumbL"].Pitch += g;
		// the lens looks back at the enemy, whatever the hull does
		p["lens"].Move(-(a + hy) * 0.012f, b * 0.015f, eye.At(t) * 0.5f); p["eye"].Z += eye.At(t);
		p["pack"].Z += pack.At(t) + s * 0.12f * Wave.Free(t, 31); p["pack"].Roll += s * 4 * Wave.Free(t, 19, 0.2f);
	}
}
}
