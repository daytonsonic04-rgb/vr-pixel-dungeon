// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Draws itself up and back, then the right claw (+x) shoots out of the crouch at the throat, straight ahead at chest height.
/// Original: 0 8 9 at 12 fps: crouch; back swells and the far arm (R) lifts; that arm thrust out level. The near arm (L) stays low, the feet stay put.
/// 0-0.12 s: rears up and back, chest swelling, right shoulder drawn back, elbow winged out and folded, claws spread beside the ribs, jaw parting.
/// To 0.25: hips lunge over the planted feet, the torso whips round and bows, the upper arm rises to level, the forearm straightens, the claws snap
/// forward last, clear of the face; jaw agape, the left arm swings back low as counterweight. Then the claws shut on flesh and the folding arm tears
/// it down and in to the belly (0.45) with a jerk of the head. It sags back into the crouch, a little too deep; kerchief and left arm settle last.
/// The head turns against the torso all the while: the eyes never leave the target.
sealed class GhoulAttack : Motion {
	public GhoulAttack() { Length = 0.9f; Hit = 0.25f; Frames = new[] { 0, 8, 9 }; Fps = 12; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.11f, -1.5f, 0.2f, 2.2f, 0.25f, 2.5f, 0.27f, 2.4f, 0.5f, 0, 0.68f, -0.4f, 0.9f, 0),
		sink = new Curve(0, 0, 0.11f, -0.35f, 0.25f, 0.1f, 0.3f, 0, 0.48f, -0.7f, 0.68f, -0.4f, 0.9f, 0),
		yaw = new Curve(0, 0, 0.12f, 24, 0.24f, -28, 0.27f, -28, 0.5f, 8, 0.72f, -2, 0.9f, 0),
		bow = new Curve(0, 0, 0.11f, -18, 0.24f, 14, 0.29f, 14, 0.46f, 1, 0.68f, 4, 0.9f, 0),
		swell = new Curve(0, 0, 0.11f, 1, 0.24f, -0.3f, 0.45f, 0, 0.65f, 0.3f, 0.9f, 0),
		armPitch = new Curve(0, 0, 0.12f, 48, 0.25f, -88, 0.27f, -87, 0.45f, 26, 0.7f, -4, 0.9f, 0),
		armYaw = new Curve(0, 0, 0.12f, 0, 0.25f, 24, 0.3f, 22, 0.46f, 0, 0.9f, 0),
		armRoll = new Curve(0, 0, 0.12f, -30, 0.19f, -14, 0.25f, 0, 0.46f, -14, 0.7f, 2, 0.9f, 0),
		forePitch = new Curve(0, 0, 0.13f, -84, 0.25f, 28, 0.27f, 25, 0.4f, -74, 0.48f, -78, 0.72f, 3, 0.9f, 0),
		handPitch = new Curve(0, 0, 0.14f, 12, 0.19f, 30, 0.25f, 8, 0.31f, 20, 0.42f, 30, 0.7f, -5, 0.9f, 0),
		claws = new Curve(0, 0, 0.12f, -40, 0.19f, -34, 0.25f, 10, 0.33f, 56, 0.48f, 46, 0.75f, -6, 0.9f, 0),
		leftPitch = new Curve(0, 0, 0.12f, -12, 0.27f, 48, 0.34f, 44, 0.58f, -6, 0.77f, 3, 0.9f, 0),
		leftFore = new Curve(0, 0, 0.14f, -14, 0.3f, -12, 0.44f, -38, 0.66f, -10, 0.8f, 2, 0.9f, 0),
		leftClaws = new Curve(0, 0, 0.13f, -25, 0.3f, -30, 0.5f, 15, 0.9f, 0),
		nod = new Curve(0, 0, 0.27f, 0, 0.37f, 11, 0.52f, -5, 0.7f, 1, 0.9f, 0),
		jaw = new Curve(0, 0, 0.11f, 10, 0.24f, 30, 0.31f, 28, 0.4f, 8, 0.48f, 14, 0.66f, 0, 0.9f, 0),
		scarf = new Curve(0, 0, 0.13f, -6, 0.2f, 0, 0.3f, -32, 0.46f, 0, 0.58f, -12, 0.74f, 0, 0.82f, -3, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float y = yaw.At(t), b = bow.At(t), s = swell.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(y, b);
		p["chest"].Turn(0, -3 * s); p["chest"].Size(1 + 0.07f * s, 1 + 0.05f * s, 1 + 0.09f * s);
		p["head"].Turn(-y * 0.95f, -b * 0.9f + nod.At(t), 7 * s);
		p["jaw"].Pitch += jaw.At(t);
		p["scarf"].Pitch += scarf.At(t);
		p["armR"].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t)); p["armR"].Y += 0.4f * s;
		p["foreR"].Pitch += forePitch.At(t); p["handR"].Pitch += handPitch.At(t); p["clawsR"].Pitch += claws.At(t);
		p["armL"].Turn(0, leftPitch.At(t)); p["armL"].Y += 0.4f * s;
		p["foreL"].Pitch += leftFore.At(t); p["clawsL"].Pitch += leftClaws.At(t);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
