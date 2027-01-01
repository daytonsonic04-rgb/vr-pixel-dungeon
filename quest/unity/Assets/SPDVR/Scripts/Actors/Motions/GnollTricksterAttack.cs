// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Throws the dart with the left arm, as the original's frames 2 3 0. The game lets the dart go at once, so the wind-up is a flick (to 0.04 s): chest open, the
/// dart level beside the ear, the other paw in front. At 0.08 s the arm is straight, pointing at the target, and the paw is empty. The story is told after that:
/// the body goes on turning and bows over the left foot, which steps out, the empty paw sweeps down across the belly, the right arm flies back (0.16-0.28 s).
/// Coming up again it cackles at its victim, head askew, while the paw feels for the pouch; a tug (0.64 s), and a new dart comes out, twirls once
/// round the fist and is back where it was. Mane, ears, pouch and tail come late.
sealed class GnollTricksterAttack : Motion {
	public GnollTricksterAttack() { Length = 1; Hit = 0.08f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.03f, -0.6f, 0.083f, 1.4f, 0.15f, 2.4f, 0.22f, 2.6f, 0.44f, -0.7f, 0.63f, 0, 0.7f, -0.5f, 0.84f, 0.15f, 1, 0),
		down = new Curve(0, 0, 0.04f, 0.15f, 0.18f, -0.6f, 0.27f, -0.55f, 0.44f, 0.1f, 0.63f, -0.3f, 0.72f, 0.2f, 0.86f, -0.15f, 1, 0),
		side = new Curve(0, 0, 0.04f, 0.4f, 0.18f, -0.7f, 0.28f, -0.6f, 0.5f, 0.4f, 0.64f, 0.45f, 0.84f, -0.1f, 1, 0),
		twist = new Curve(0, 0, 0.033f, -18, 0.055f, -2, 0.083f, 24, 0.16f, 43, 0.22f, 46, 0.44f, -3, 0.6f, 10, 0.72f, -12, 0.86f, 3, 1, 0),
		bow = new Curve(0, 0, 0.03f, -8, 0.083f, 7, 0.16f, 20, 0.22f, 22, 0.43f, -9, 0.62f, 4, 0.72f, -6, 0.86f, 1.5f, 1, 0),
		// the left foot steps out and comes back
		step = new Curve(0, 0, 0.03f, 0, 0.11f, 3.3f, 0.3f, 3.3f, 0.44f, 0, 1, 0),
		lift = new Curve(0, 0, 0.03f, 0, 0.07f, 1, 0.11f, 0, 0.3f, 0, 0.37f, 1, 0.44f, 0, 1, 0),
		// how much of the idle stays in the left arm
		own = new Curve(0, 1, 0.03f, 0, 0.84f, 0, 1, 1),
		armYaw = new Curve(0, 0, 0.014f, -7, 0.033f, -26, 0.042f, -12, 0.055f, 0, 0.07f, 4, 0.083f, 2, 0.1f, -1, 0.15f, 14, 0.21f, -15, 0.31f, 1, 0.47f, 14, 0.62f, 11, 0.65f, 11, 0.72f, -4, 0.79f, -1, 0.87f, 10, 1, 0),
		armPitch = new Curve(0, 0, 0.014f, -6, 0.033f, -22, 0.042f, -28, 0.055f, -40, 0.07f, -57, 0.083f, -68, 0.1f, -58, 0.15f, -38, 0.21f, -27, 0.31f, -42, 0.47f, -34, 0.62f, -41, 0.65f, -41, 0.72f, -18, 0.79f, -12, 0.87f, 2, 1, 0),
		armRoll = new Curve(0, 0, 0.014f, 34, 0.033f, 58, 0.042f, 54, 0.055f, 44, 0.07f, 31, 0.083f, 23, 0.1f, 15, 0.15f, -20, 0.21f, -58, 0.31f, -41, 0.47f, 0, 0.62f, -21, 0.65f, -21, 0.72f, 37, 0.79f, 38, 0.87f, 23, 1, 0),
		elbow = new Curve(0, 0, 0.014f, -15, 0.033f, -26, 0.042f, -15, 0.055f, 8, 0.07f, 35, 0.083f, 54, 0.1f, 44, 0.15f, 28, 0.21f, 58, 0.31f, 58, 0.47f, 28, 0.62f, 50, 0.65f, 50, 0.72f, 4, 0.79f, -2, 0.87f, -5, 1, 0),
		reach = new Curve(0, 0, 0.03f, -0.2f, 0.083f, 1.2f, 0.2f, 1, 0.45f, 0, 1, 0),
		wrist = new Curve(0, 0, 0.033f, 8, 0.083f, -8, 0.15f, 0, 0.22f, -14, 0.32f, 10, 0.5f, 0, 1, 0),
		dartYaw = new Curve(0, 0, 0.014f, 4, 0.033f, 27, 0.042f, 22, 0.055f, 15, 0.07f, 7, 0.083f, 5, 0.1f, 1, 0.6f, -18, 0.66f, -18, 0.69f, -10, 0.715f, 16, 0.74f, 38, 0.76f, 24, 0.785f, -8, 0.84f, -7, 0.87f, -7, 1, 0),
		dartPitch = new Curve(0, 0, 0.014f, 52, 0.033f, 92, 0.042f, 97, 0.055f, 96, 0.07f, 81, 0.083f, 66, 0.1f, 57, 0.6f, 445, 0.64f, 445, 0.68f, 388, 0.715f, 330, 0.745f, 243, 0.765f, 170, 0.79f, 112, 0.81f, 80, 0.84f, 35, 0.87f, 8, 0.91f, -4, 1, 0),
		dartRoll = new Curve(0, 0, 0.014f, 2, 0.033f, 27, 0.042f, 20, 0.055f, 9, 0.07f, 0, 0.083f, -4, 0.1f, -6, 0.6f, -20, 0.68f, -10, 0.715f, -42, 0.745f, -55, 0.76f, -50, 0.785f, -16, 0.81f, -10, 0.84f, -19, 0.87f, -26, 1, 0),
		dart = new Curve(0, 1, 0.07f, 1, 0.095f, 0, 0.63f, 0, 0.68f, 0.45f, 0.735f, 1, 1, 1),
		claws = new Curve(0, 0, 0.07f, 0, 0.095f, 1, 0.62f, 1, 0.66f, 0, 1, 0),
		curl = new Curve(0, 0, 0.1f, -35, 0.2f, -38, 0.33f, -15, 0.52f, -25, 0.62f, 45, 1, 45),
		other = new Curve(0, 0, 0.04f, -34, 0.16f, 58, 0.23f, 64, 0.44f, -14, 0.62f, 4, 0.74f, 12, 0.88f, -3, 1, 0),
		otherOut = new Curve(0, 0, 0.16f, 14, 0.23f, 20, 0.47f, -3, 0.72f, 8, 1, 0),
		otherElbow = new Curve(0, 0, 0.05f, -12, 0.19f, 14, 0.34f, -16, 0.55f, 5, 0.75f, -10, 1, 0),
		// the cackle: three times, weaker and weaker
		jaw = new Curve(0, 0, 0.04f, 10, 0.1f, 22, 0.24f, 14, 0.32f, 27, 0.37f, 12, 0.42f, 27, 0.47f, 12, 0.52f, 23, 0.58f, 10, 0.66f, 2, 0.75f, 8, 0.9f, 0, 1, 0),
		back = new Curve(0, 0, 0.24f, 0, 0.38f, 7, 0.54f, 6, 0.68f, -3, 0.84f, 1, 1, 0),
		laugh = new Curve(0, 0, 0.27f, 0, 0.32f, 1, 0.37f, -0.2f, 0.42f, 1, 0.47f, -0.2f, 0.52f, 0.8f, 0.58f, 0, 1, 0),
		askew = new Curve(0, 0, 0.1f, -3, 0.25f, 0, 0.4f, 13, 0.56f, 14, 0.72f, -5, 0.88f, 1, 1, 0),
		ears = new Curve(0, 0, 0.05f, -24, 0.18f, -34, 0.36f, 10, 0.5f, -5, 0.68f, 8, 0.84f, -3, 1, 0),
		mane = new Curve(0, 0, 0.05f, 10, 0.12f, -22, 0.25f, 26, 0.42f, -14, 0.58f, 7, 0.74f, -7, 0.88f, 3, 1, 0),
		tail = new Curve(0, 0, 0.07f, 22, 0.22f, -38, 0.42f, 30, 0.6f, -14, 0.78f, 12, 0.92f, -3, 1, 0),
		pouch = new Curve(0, 0, 0.06f, -8, 0.17f, 24, 0.3f, -16, 0.42f, 9, 0.55f, 0, 0.6f, 12, 0.66f, -32, 0.74f, 16, 0.84f, -8, 0.93f, 3, 1, 0);

	static void Less(ref Joint j, float k) { j.X *= k; j.Y *= k; j.Z *= k; j.Yaw *= k; j.Pitch *= k; j.Roll *= k; }

	public override void Pose(Poser p, float t) {
		float tw = twist.At(t), b = bow.At(t), j = jaw.At(t);
		float k = own.At(t); // the left arm leaves its game with the dart, or the throw would go astray
		Less(ref p["armL"], k); Less(ref p["foreL"], k); Less(ref p["handL"], k); Less(ref p["dart"], k);
		p["body"].Move(side.At(t), down.At(t), ahead.At(t));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL", 0, lift.At(t), step.At(t));
		float ha = laugh.At(t), ha2 = laugh.At(t - 0.015f); // the shoulders shake with it
		p["torso"].Turn(tw, b - ha * 3); p["torso"].Y += ha * 0.35f; p["chest"].Size(1 + ha * 0.02f, 1, 1 + ha * 0.05f);
		p["armR"].Y += ha2 * 0.5f; p["armL"].Y += ha2 * 0.4f;
		p["head"].Turn(-tw * 0.93f, -b * 0.85f - back.At(t) - j * 0.3f, askew.At(t));
		p["armL"].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t)); p["armL"].Z += reach.At(t); p["foreL"].Pitch += elbow.At(t); p["handL"].Pitch += wrist.At(t);
		p["dart"].Turn(dartYaw.At(t), dartPitch.At(t), dartRoll.At(t)); p["dart"].Show = dart.At(t);
		p["clawsL"].Pitch += curl.At(t); p["clawsL"].Show = claws.At(t);
		p["armR"].Turn(0, other.At(t), otherOut.At(t)); p["foreR"].Pitch += otherElbow.At(t);
		p["jaw"].Pitch += j;
		float e = ears.At(t); p["earL"].Pitch += e; p["earR"].Pitch += e * 0.9f;
		float m = mane.At(t); p["mane1"].Pitch += m * 0.6f; p["mane2"].Pitch += m * 0.8f; p["mane3"].Pitch += m; p["mane4"].Pitch += m; p["mane5"].Pitch += m * 0.8f; p["mane6"].Pitch += m * 0.6f;
		p["tail1"].Turn(tail.At(t), m * 0.5f); p["tail2"].Turn(tail.At(t - 0.03f), m * 0.5f);
		p["pouch"].Turn(pouch.At(t) * 0.4f, -pouch.At(t) * 0.6f, pouch.At(t) * 0.5f);
	}
}
}
