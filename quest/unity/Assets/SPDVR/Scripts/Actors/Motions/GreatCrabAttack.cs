// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 7 sinks aside, the huge claw back and open; 8 it swings high over the head; 9 it reaches flat and long over to the enemy and shuts. Blow after 3 frames at 12 fps.
/// Here: the whole body winds up under the weight, the huge claw comes over like a hammer, turning on its side so that the light finger is on top as in the original, and shuts at the hit;
/// two feet stamp forwards with it. The hull is dragged after it, sinks deep on shuddering legs while the claw thuds on the floor and bounces, leans back and heaves it up again slowly, the claw hanging behind until the last.
/// Meanwhile the small right claw points at the enemy, then draws in to the mouth and nibbles.
sealed class GreatCrabAttack : Motion {
	public GreatCrabAttack() { Length = 1.15f; Hit = 0.25f; Frames = new[] { 7, 8, 9 }; Fps = 12; }
	static readonly Curve
		// the hull: leads the wind-up and the blow, is dragged after the claw, leans back to heave
		side = new Curve(0, 0, 0.1f, -1, 0.25f, 0.6f, 0.36f, 0.8f, 0.7f, -0.6f, 0.95f, 0.15f, 1.15f, 0),
		rise = new Curve(0, 0, 0.09f, -1.2f, 0.17f, 0.6f, 0.25f, -0.4f, 0.33f, -1.45f, 0.46f, -1.25f, 0.72f, 0.4f, 0.93f, -0.25f, 1.15f, 0),
		ahead = new Curve(0, 0, 0.1f, -2, 0.25f, 2.8f, 0.33f, 2.9f, 0.46f, 2.3f, 0.73f, -1.2f, 0.95f, 0.25f, 1.15f, 0),
		yaw = new Curve(0, 0, 0.1f, -17, 0.245f, 9, 0.35f, 13, 0.48f, 10, 0.76f, -6, 0.97f, 1.5f, 1.15f, 0),
		bow = new Curve(0, 0, 0.1f, -11, 0.24f, 4, 0.33f, 5, 0.46f, 2, 0.69f, -9, 0.93f, 1.5f, 1.15f, 0),
		lean = new Curve(0, 0, 0.1f, -10, 0.24f, 3, 0.34f, -6, 0.48f, -5, 0.74f, 4, 0.96f, -1, 1.15f, 0),
		// the huge claw: shoulder, elbow, wrist, each a little later
		arm = new Curve(0, 0, 0.1f, -17, 0.145f, -5, 0.195f, 20, 0.245f, 42, 0.33f, 43, 0.42f, 38, 0.52f, 40, 0.76f, -8, 0.97f, 2, 1.15f, 0),
		fore = new Curve(0, 0, 0.105f, -12, 0.15f, -3, 0.2f, 17, 0.25f, 37, 0.335f, 39, 0.43f, 32, 0.54f, 39, 0.8f, -7, 1, 2, 1.15f, 0),
		claw = new Curve(0, 0, 0.115f, -18, 0.16f, -15, 0.25f, -4, 0.35f, -2, 0.58f, 3, 0.85f, -10, 1.03f, 2.5f, 1.15f, 0),
		outwards = new Curve(0, 0, 0.11f, 19, 0.25f, -4, 0.36f, -4, 0.52f, -2, 0.8f, 7, 1, -1.5f, 1.15f, 0),
		twist = new Curve(0, 0, 0.11f, -42, 0.16f, -22, 0.25f, 46, 0.36f, 52, 0.56f, 48, 0.86f, -9, 1.03f, 2, 1.15f, 0),
		wide = new Curve(0, 0, 0.12f, 0.04f, 0.2f, 0.14f, 0.3f, 0.08f, 0.6f, 0, 1.15f, 0),
		tall = new Curve(0, 0, 0.12f, 0, 0.25f, 0.24f, 0.32f, 0.17f, 0.6f, 0, 1.15f, 0),
		shut = new Curve(0, 0, 0.11f, -26, 0.215f, -26, 0.25f, 20, 0.27f, 23, 0.5f, 21, 0.82f, -8, 1, 3, 1.15f, 0),
		// the small claw: 1 at the mouth, -1 stretched out at the enemy
		small = new Curve(0, 0, 0.12f, -1, 0.29f, 0.9f, 0.4f, 1, 0.68f, 0.9f, 0.9f, -0.15f, 1.15f, 0),
		nibble = new Curve(0, 0, 0.12f, -16, 0.28f, 8, 0.4f, 8, 0.45f, -12, 0.5f, 7, 0.55f, -12, 0.6f, 7, 0.68f, -8, 0.8f, 0, 1.15f, 0),
		squint = new Curve(0, 0, 0.12f, 0, 0.25f, 0.35f, 0.34f, 0.35f, 0.46f, 0, 1.15f, 0),
		shudder = new Curve(0, 0, 0.27f, 0, 0.31f, 1, 0.52f, 0, 1.15f, 0),
		// two feet step along: how far, how high
		stepL = new Curve(0, 0, 0.13f, 0, 0.245f, 2.2f, 0.62f, 2.2f, 0.74f, 0, 1.15f, 0), liftL = new Curve(0, 0, 0.12f, 0, 0.19f, 1.5f, 0.25f, 0, 0.61f, 0, 0.68f, 1, 0.75f, 0, 1.15f, 0),
		stepR = new Curve(0, 0, 0.17f, 0, 0.29f, 1.8f, 0.7f, 1.8f, 0.83f, 0, 1.15f, 0), liftR = new Curve(0, 0, 0.16f, 0, 0.23f, 1.2f, 0.295f, 0, 0.69f, 0, 0.76f, 1, 0.84f, 0, 1.15f, 0);

	public override void Pose(Poser p, float t) {
		ref var hull = ref p["hull"];
		float shake = shudder.At(t), y = yaw.At(t), b = bow.At(t);
		hull.Move(side.At(t) + shake * 0.22f * Wave.Free(t, 15), rise.At(t) + shake * 0.3f * Wave.Free(t, 11, 0.3f), ahead.At(t)); hull.Turn(y, b, lean.At(t) + shake * 1.6f * Wave.Free(t, 13, 0.6f));

		float o = outwards.At(t), s = shut.At(t), w = 1 + wide.At(t);
		p["armL"].Turn(0, arm.At(t), o); p["foreL"].Turn(0, fore.At(t), o * 0.3f);
		p["clawL"].Turn(twist.At(t), claw.At(t), o * 0.5f); p["clawL"].Size(w, 1 + tall.At(t), w);
		p["thumbL"].Roll += s; p["tipL"].Roll -= s * 0.85f;

		float m = small.At(t), n = nibble.At(t);
		p["armR"].Turn(-14 * m, 9 * m * m, -6 * m); p["foreR"].Turn(-20 * m, 8 * m * m); p["clawR"].Turn(-16 * m, 6 * m, -8 * m);
		p["thumbR"].Roll += n; p["tipR"].Roll -= n * 0.6f;
		p["mouthR"].Turn(0, -n * 0.8f, n * 0.9f); p["mouthL"].Turn(0, n * 0.6f, -n * 0.7f);

		// the eyes keep to the enemy (the axes of the left one are mirrored) and flinch at the blow
		float q = squint.At(t);
		p["eyeR"].Turn(-y * 0.6f, -b * 0.7f - q * 20); p["eyeL"].Turn(y * 0.6f, -b * 0.7f - q * 26); p["eyeR"].SY *= 1 - q * 0.6f; p["eyeL"].SY *= 1 - q * 0.8f;

		CrabLegs.Stand(p); // after all that moves the hull: keeps the feet on their spots
		CrabLegs.Foot(p, -1, 1, 0.3f * liftL.At(t), liftL.At(t), stepL.At(t));
		CrabLegs.Foot(p, 1, 1, 0.3f * liftR.At(t), liftR.At(t), stepR.At(t));
	}
}
}
