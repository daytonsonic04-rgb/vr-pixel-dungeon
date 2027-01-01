// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Up close: a blow with a pickaxe of rock that grows in its right paw (hidden part "pick"). The original has no such thing: it is the user's wish. It is timed as the
/// original's attack, 2 3 0 at 12 fps: arms flung apart, near arm swept across the belly, back; the blow lands at the end, after 0.25 s.
/// 0 to 0.12: the pick swells out of the fist while the arm swings it up over the shoulder; it rises, turns the right shoulder away, and flings the left paw out, claws
/// open (the original's frame 2). To 0.25: a step of the right foot, hips, torso, shoulder, elbow, wrist, each a little later: the point comes over the top in an arc and
/// drives down in front of the muzzle, the left arm is torn back. It bites and jolts; then it wrenches the pick loose, rises a little too far, and the pick sinks back
/// into the fist, while mane, ears and tail swing on. The pick passes outside the muzzle both ways. In rock the slabs of its mane only rattle.
sealed class GnollGeomancerAttack : Motion {
	public GnollGeomancerAttack() { Length = 1.1f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// hips and feet
		ahead = new Curve(0, 0, 0.11f, -1.3f, 0.21f, 2.3f, 0.3f, 2.5f, 0.42f, 2, 0.66f, -0.4f, 0.95f, 0),
		down = new Curve(0, 0, 0.06f, -0.5f, 0.13f, 0.1f, 0.24f, -1, 0.29f, -1.2f, 0.42f, -0.8f, 0.68f, 0.1f, 0.95f, 0),
		step = new Curve(0, 0, 0.1f, 0, 0.21f, 2.6f, 0.56f, 2.6f, 0.76f, 0), lift = new Curve(0, 0, 0.1f, 0, 0.16f, 1, 0.21f, 0, 0.56f, 0, 0.66f, 0.8f, 0.76f, 0),
		// torso; the head undoes most of it, so the mask stays on the target
		bow = new Curve(0, 0, 0.12f, -20, 0.23f, 23, 0.28f, 25, 0.34f, 21, 0.42f, 22, 0.68f, -8, 0.9f, 2.5f, 1.06f, 0),
		twist = new Curve(0, 0, 0.12f, 26, 0.23f, -18, 0.3f, -20, 0.42f, -10, 0.68f, 6, 0.95f, 0),
		lean = new Curve(0, 0, 0.12f, -7, 0.24f, 6, 0.4f, 5, 0.7f, -1.5f, 0.95f, 0),
		// the arm with the pick
		arm = new Curve(0, 0, 0.12f, -142, 0.14f, -143, 0.245f, -106, 0.29f, -105, 0.36f, -108, 0.46f, -72, 0.72f, 9, 0.9f, -3, 1.04f, 0),
		wide = new Curve(0, 0, 0.07f, -30, 0.13f, -52, 0.19f, -50, 0.25f, -38, 0.3f, -37, 0.44f, -44, 0.7f, -8, 0.95f, 0),
		elbow = new Curve(0, 0, 0.13f, 4, 0.18f, -12, 0.25f, 20, 0.29f, 22, 0.38f, 6, 0.48f, -12, 0.76f, -5, 1, 0),
		wrist = new Curve(0, 0, 0.13f, 45, 0.18f, 32, 0.25f, 107, 0.285f, 106, 0.34f, 92, 0.46f, 66, 0.75f, -4, 0.98f, 0),
		inward = new Curve(0, 0, 0.14f, -6, 0.25f, 30, 0.3f, 32, 0.41f, -6, 0.52f, -14, 0.85f, 0),
		show = new Curve(0, 0, 0.12f, 42, 0.17f, 36, 0.24f, 0, 0.34f, 0, 0.44f, 14, 0.56f, -6, 0.8f, 0), // turns the pick round its shaft; wrenches it loose
		grow = new Curve(0, 0, 0.02f, 0, 0.12f, 1.06f, 0.16f, 1, 0.56f, 1, 0.85f, 0),
		// the other arm
		otherArm = new Curve(0, 0, 0.12f, -62, 0.255f, 60, 0.32f, 64, 0.46f, 40, 0.74f, -8, 1, 0),
		otherWide = new Curve(0, 0, 0.11f, 50, 0.19f, 30, 0.27f, 32, 0.5f, 18, 0.76f, -2, 1, 0),
		otherElbow = new Curve(0, 0, 0.13f, 22, 0.19f, -12, 0.27f, 0, 0.34f, 4, 0.55f, -12, 0.8f, 4, 1, 0),
		otherClaws = new Curve(0, 0, 0.11f, -45, 0.25f, 35, 0.4f, 25, 0.75f, -5, 1, 0),
		jaw = new Curve(0, 0, 0.12f, 12, 0.22f, 30, 0.33f, 26, 0.5f, 8, 0.7f, 0),
		// the bite of the point, and what it shakes
		jolt = new Curve(0.25f, 0, 0.27f, 1, 0.3f, -0.8f, 0.335f, 0.5f, 0.37f, -0.3f, 0.41f, 0),
		drag = new Curve(0, 0, 0.1f, 14, 0.2f, -26, 0.29f, 24, 0.42f, -10, 0.58f, 9, 0.76f, -6, 0.9f, 3, 1, 0);

	public override void Pose(Poser p, float t) {
		float b = bow.At(t), w = twist.At(t), l = lean.At(t), j = jolt.At(t), soft = p.Row == 1 ? 0.4f : 1;
		p["body"].Move(0, down.At(t), ahead.At(t));
		p.Plant("legL", "shinL", "footL"); p.Plant("legR", "shinR", "footR", 0, lift.At(t), step.At(t));
		p["torso"].Turn(w, b + j * 1.5f, l);
		p["head"].Turn(-w * 0.85f, -b * 0.75f + j * 3, -l * 0.8f);
		p["jaw"].Pitch += jaw.At(t);

		p["armR"].Turn(0, arm.At(t) + j * 2, wide.At(t)); p["foreR"].Turn(0, elbow.At(t), inward.At(t)); p["handR"].Turn(0, wrist.At(t) + j * 3, show.At(t));
		p["clawsR"].Pitch += 30 * grow.At(t); p["pick"].Show = grow.At(t);
		p["armL"].Turn(0, otherArm.At(t), otherWide.At(t)); p["foreL"].Pitch += otherElbow.At(t - 0.015f); p["clawsL"].Pitch += otherClaws.At(t - 0.02f);

		// late, from front to back
		p["crest1"].Pitch += soft * drag.At(t); p["crest2"].Pitch += soft * 0.9f * drag.At(t - 0.02f); p["crest3"].Pitch += soft * 0.8f * drag.At(t - 0.035f);
		p["mane1"].Pitch += soft * 0.8f * drag.At(t - 0.03f); p["mane2"].Pitch += soft * 0.9f * drag.At(t - 0.05f); p["mane3"].Pitch += soft * drag.At(t - 0.07f);
		p["earR"].Turn(0, drag.At(t - 0.01f), -5 * j); p["earL"].Turn(0, 0.85f * drag.At(t - 0.03f), 7 * j);
		p["cheekR"].Roll += 5 * j; p["cheekL"].Roll += 5 * j;
		p["slabR"].Turn(0, 3 * j, 3 * j); p["slabL"].Turn(0, -3 * j, 3 * j);
		p["tail1"].Turn(-0.7f * twist.At(t - 0.05f), 1.1f * drag.At(t - 0.05f)); p["tail2"].Turn(-0.8f * twist.At(t - 0.09f), 1.2f * drag.At(t - 0.09f));
	}
}
}
