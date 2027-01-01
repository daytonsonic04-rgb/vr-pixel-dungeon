// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// From afar: commands the stones, and a boulder flies from where it lies, or rocks fall from the ceiling. Original: the same frames as up close, 2 3 0 at
/// 12 fps: one arm out in front, the other drawn back and then swept across. The boulder leaves at once, so the gesture must be there after a tenth of a second.
/// Here: the knees give and both open claws drop low and back, as if they gripped a rock in the ground; it heaves itself upright and flings the left arm
/// forward and up at the target with spread claws (0.1 s). Howling, mane on end, it then hauls the boulder through with that arm, slowly and trembling, low across the chest to
/// the other side, hips and trunk leaning and twisting after it, the right arm flung out ahead. At 0.54 s both paws, now fists, are torn down to the hips: the rocks crash; it bows, the satchel and its
/// stones jump, the tail whips. Then it sinks back into its stoop. The feet stay where they are, and no stone is ever in its hands.
sealed class GnollSapperZap : Motion {
	public GnollSapperZap() { Length = 1.1f; Hit = 0.1f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		rise = new Curve(0, 0, 0.04f, -0.8f, 0.1f, 0.4f, 0.3f, 0.3f, 0.45f, 0.7f, 0.54f, -1, 0.64f, -0.4f, 0.8f, -0.6f, 0.95f, -0.1f, 1.1f, 0),
		ahead = new Curve(0, 0, 0.045f, -0.6f, 0.1f, 0.8f, 0.2f, 0.5f, 0.43f, -0.5f, 0.53f, 0.3f, 1.1f, 0),
		hips = new Curve(0, 0, 0.04f, -5, 0.11f, 5, 0.2f, 5, 0.45f, 15, 0.55f, 2, 0.66f, -3, 0.85f, 0, 1.1f, 0),
		over = new Curve(0, 0, 0.04f, -0.3f, 0.11f, -0.5f, 0.2f, -0.5f, 0.45f, 0.9f, 0.56f, 0.1f, 1.1f, 0),
		bow = new Curve(0, 0, 0.04f, 11, 0.1f, -15, 0.3f, -20, 0.45f, -27, 0.54f, 19, 0.65f, 7, 0.8f, 7, 0.95f, -1, 1.1f, 0),
		twist = new Curve(0, 0, 0.04f, -10, 0.1f, 18, 0.18f, 18, 0.3f, 24, 0.44f, 44, 0.54f, 8, 0.64f, -4, 0.85f, 0, 1.1f, 0),
		headPitch = new Curve(0, 0, 0.04f, -10, 0.1f, 0, 0.22f, -16, 0.42f, -18, 0.55f, 4, 0.67f, -12, 0.82f, 2, 1.1f, 0),
		headYaw = new Curve(0, 0, 0.04f, 12, 0.1f, -16, 0.2f, -14, 0.45f, -42, 0.55f, -8, 0.7f, 6, 1.1f, 0),
		jaw = new Curve(0, 0, 0.04f, 4, 0.1f, 20, 0.2f, 32, 0.44f, 30, 0.53f, 2, 0.66f, 16, 0.8f, 5, 0.9f, 8, 1.1f, 0),
		armLPitch = new Curve(0, 0, 0.04f, 14, 0.065f, -34, 0.085f, -68, 0.1f, -88, 0.15f, -96, 0.3f, -67, 0.45f, -62, 0.545f, -28, 0.64f, -16, 0.8f, -10, 1.1f, 0),
		armLYaw = new Curve(0, 0, 0.04f, 0, 0.1f, -28, 0.16f, -30, 0.3f, 4, 0.45f, 20, 0.54f, 6, 1.1f, 0),
		armLRoll = new Curve(0, 0, 0.04f, 8, 0.1f, 24, 0.2f, 22, 0.32f, 0, 0.45f, -15, 0.545f, 26, 0.7f, 12, 1.1f, 0),
		reach = new Curve(0, 0, 0.04f, 0, 0.1f, 0.6f, 0.2f, 0.6f, 0.45f, 1.3f, 0.54f, 0, 1.1f, 0),
		foreL = new Curve(0, 0, 0.04f, 14, 0.1f, 22, 0.17f, 20, 0.3f, 4, 0.45f, 22, 0.545f, -34, 0.64f, -42, 0.88f, -10, 1.1f, 0),
		handL = new Curve(0, 0, 0.04f, 16, 0.1f, 26, 0.2f, 20, 0.45f, 4, 0.54f, 10, 1.1f, 0),
		clawsL = new Curve(0, 0, 0.04f, -30, 0.1f, -26, 0.2f, -30, 0.43f, -22, 0.51f, 60, 0.66f, 50, 0.95f, 0, 1.1f, 0),
		armRPitch = new Curve(0, 0, 0.04f, 22, 0.11f, -12, 0.2f, -8, 0.33f, -26, 0.45f, -58, 0.56f, -24, 0.67f, -10, 0.84f, -8, 1.1f, 0),
		armRRoll = new Curve(0, 0, 0.04f, -8, 0.11f, -16, 0.2f, -22, 0.33f, -34, 0.45f, -30, 0.56f, -26, 0.72f, -10, 1.1f, 0),
		armRYaw = new Curve(0, 0, 0.15f, 0, 0.45f, -8, 0.555f, 0, 1.1f, 0),
		foreR = new Curve(0, 0, 0.04f, 14, 0.11f, -18, 0.2f, -20, 0.33f, -10, 0.45f, 10, 0.56f, -38, 0.68f, -44, 0.92f, -8, 1.1f, 0),
		clawsR = new Curve(0, 0, 0.045f, -30, 0.11f, -40, 0.43f, -35, 0.52f, 60, 0.68f, 50, 0.98f, 0, 1.1f, 0),
		bristle = new Curve(0, 0, 0.05f, -0.2f, 0.17f, 1, 0.45f, 0.9f, 0.58f, -0.3f, 0.75f, 0.2f, 1.1f, 0),
		strain = new Curve(0, 0, 0.1f, 0, 0.2f, 1, 0.42f, 1, 0.5f, 0, 1.1f, 0),
		tailLift = new Curve(0, 0, 0.06f, -15, 0.18f, 40, 0.45f, 50, 0.6f, -18, 0.76f, 16, 0.94f, -4, 1.1f, 0),
		tailWag = new Curve(0, 0, 0.08f, 14, 0.2f, -12, 0.46f, -35, 0.6f, 38, 0.74f, -20, 0.9f, 8, 1.1f, 0),
		bag = new Curve(0, 0, 0.06f, -4, 0.15f, -20, 0.27f, 2, 0.45f, -12, 0.53f, -8, 0.61f, -5, 0.74f, 7, 0.88f, -6, 1.1f, 0),
		hop1 = new Curve(0, 0, 0.1f, 0, 0.15f, 0.6f, 0.22f, 0, 0.54f, 0, 0.61f, 2.4f, 0.69f, 0, 0.75f, 0.5f, 0.81f, 0),
		hop2 = new Curve(0, 0, 0.11f, 0, 0.17f, 0.5f, 0.24f, 0, 0.56f, 0, 0.64f, 2.1f, 0.73f, 0);

	public override void Pose(Poser p, float t) {
		float s = strain.At(t), shake = Wave.Free(t, 17) * s, shiver = Wave.Free(t, 21, 0.3f) * s, hair = bristle.At(t), late = bristle.At(t - 0.03f);
		p["body"].Move(over.At(t), rise.At(t), ahead.At(t)); p["body"].Yaw += hips.At(t);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(twist.At(t) + shake * 0.6f, bow.At(t));
		p["head"].Turn(headYaw.At(t), headPitch.At(t) + shiver * 1.2f);
		p["jaw"].Pitch += jaw.At(t) + shake * 2;
		p["armL"].Turn(armLYaw.At(t) + shiver * 1.5f, armLPitch.At(t) + shake * 2.5f, armLRoll.At(t));
		p["armL"].Move(reach.At(t) * 0.7f, 0, reach.At(t));
		p["foreL"].Pitch += foreL.At(t) + shiver * 3; p["handL"].Pitch += handL.At(t); p["fingersL"].Pitch += clawsL.At(t) + shake * 5;
		p["armR"].Turn(armRYaw.At(t), armRPitch.At(t) + shiver * 2, armRRoll.At(t));
		p["foreR"].Pitch += foreR.At(t) + shake * 3; p["fingersR"].Pitch += clawsR.At(t) + shiver * 5;
		p["crest1"].Pitch += hair * 38 + shake * 3; p["crest2"].Pitch += hair * 32; p["crest3"].Pitch += late * 24;
		p["mane1"].Pitch -= hair * 26; p["mane2"].Pitch -= late * 32 + shiver * 3; p["mane3"].Pitch -= late * 36;
		p["earR"].Pitch -= hair * 24; p["earL"].Pitch -= late * 28;
		p["tail1"].Turn(tailWag.At(t), tailLift.At(t)); p["tail2"].Turn(tailWag.At(t - 0.04f) * 1.1f, tailLift.At(t - 0.04f) * 0.8f);
		p["satchel"].Turn(0, bag.At(t), bag.At(t - 0.03f) * 0.3f); float up = hop1.At(t); p["satchel"].Move(0, up * 0.3f, up * 0.45f); p["stone1"].Move(0, up, up * 0.8f); up = hop2.At(t); p["stone2"].Move(0, up, up * 0.8f);
	}
}
}
