// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: frames 6 7 8 at 10 fps, the blow lands at 0.3 s. Opens both arms wide, the signs lit from top to bottom; draws itself up, the near beam raised, the other lower; then the near arm comes round in front across the chest.
/// Here: both beams swing open and the signs light up from top to bottom, even on the hood; the right beam goes up beside the hood while the trunk rises and twists away and the hood keeps its aim;
/// then hips, trunk, shoulder and beam, each a little later, crash forwards, down and inwards until the beam lies across in front of the chest, the right pillar stepping under it and the left beam thrown out and up as a counterweight; all signs on the trunk flash gold.
/// A short shudder, the pillars squashed; then slowly the trunk straightens, the arms grind back up, overshoot and settle, and the signs go out one by one, the topmost on the hood last.
sealed class GolemAttack : Motion {
	public GolemAttack() { Length = 1.2f; Hit = 0.3f; Frames = new[] { 6, 7, 8 }; Fps = 10; }

	static readonly Curve
		// the trunk
		ahead = new Curve(0, 0, 0.08f, -0.8f, 0.14f, -1.5f, 0.2f, 0.4f, 0.28f, 3.1f, 0.37f, 3, 0.72f, 0.4f, 1, 0, 1.2f, 0),
		lift = new Curve(0, 0, 0.08f, 0.3f, 0.18f, 1.1f, 0.3f, -1.5f, 0.38f, -1.2f, 0.7f, 0.25f, 0.95f, -0.1f, 1.2f, 0),
		hipTwist = new Curve(0, 0, 0.07f, 3, 0.14f, 11, 0.26f, -14, 0.36f, -13, 0.72f, 1.5f, 1.2f, 0),
		twist = new Curve(0, 0, 0.07f, 1, 0.15f, 10, 0.29f, -17, 0.37f, -16, 0.78f, 2, 1.2f, 0),
		bow = new Curve(0, 0, 0.08f, -9, 0.15f, -11, 0.3f, 16, 0.37f, 14, 0.72f, -2, 0.95f, 0.6f, 1.2f, 0),
		// the striking beam
		pushX = new Curve(0, 0, 0.2f, 0, 0.3f, -0.5f, 0.38f, -0.5f, 0.75f, 0, 1.2f, 0), pushY = new Curve(0, 0, 0.14f, 1, 0.3f, -2.3f, 0.4f, -2.5f, 0.8f, 0, 1.2f, 0), pushZ = new Curve(0, 0, 0.15f, -1, 0.22f, 0, 0.3f, 2.4f, 0.38f, 2, 0.8f, 0, 1.2f, 0),
		raiseR = new Curve(0, 0, 0.06f, -8, 0.14f, -90, 0.18f, -79, 0.22f, -55, 0.26f, -28, 0.3f, -9, 0.38f, -5, 0.6f, 8, 0.85f, -5, 1.03f, 1.5f, 1.2f, 0),
		swingR = new Curve(0, 0, 0.065f, 60, 0.15f, 10, 0.22f, 3, 0.3f, -9, 0.42f, -16, 0.62f, -6, 0.88f, 4, 1.2f, 0),
		bendR = new Curve(0, 0, 0.1f, 4, 0.16f, -22, 0.2f, -20, 0.3f, 2, 0.45f, 2, 0.85f, -3, 1.2f, 0),
		foldR = new Curve(0, 0, 0.17f, 0, 0.3f, -18, 0.42f, -32, 0.7f, -8, 0.92f, 2, 1.2f, 0),
		// the other one
		swingL = new Curve(0, 0, 0.08f, -72, 0.16f, -56, 0.31f, -68, 0.44f, -78, 0.76f, -18, 0.97f, 5, 1.2f, 0),
		raiseL = new Curve(0, 0, 0.08f, -4, 0.17f, 15, 0.31f, -17, 0.4f, -12, 0.58f, 11, 0.85f, 4, 1.05f, -2, 1.2f, 0),
		// the pillars
		step = new Curve(0, 0, 0.17f, 0, 0.27f, 2.8f, 0.5f, 2.8f, 0.72f, 0, 1.2f, 0), stepUp = new Curve(0, 0, 0.17f, 0, 0.22f, 0.9f, 0.27f, 0, 0.5f, 0, 0.61f, 0.6f, 0.72f, 0, 1.2f, 0),
		lean = new Curve(0, 0, 0.16f, -3, 0.3f, 6, 0.4f, 5, 0.75f, -0.5f, 1.2f, 0),
		squash = new Curve(0, 1, 0.17f, 1.03f, 0.26f, 1, 0.31f, 0.86f, 0.4f, 0.92f, 0.52f, 1, 1.2f, 1),
		shudder = new Curve(0, 0, 0.295f, 0, 0.31f, 1, 0.42f, 0, 1.2f, 0);
	static readonly string[] gold = { "gold1", "gold2", "gold3", "gold4", "gold5", "gold6", "gold7" }, amber = { "amber1", "amber2", "amber3", "amber4", "amber5", "amber6", "amber7" },
		none = { "out1", "out2", "out3", "out4", "out5", "out6", "out7" }, face = { "face1", "face2", "face3", "face4", "face5" };
	const string Rest = "ag-a-g-";

	public override void Pose(Poser p, float t) {
		float shake = shudder.At(t) * Wave.Free(t, 24);
		p["hips"].Move(shake * 0.3f, lift.At(t), ahead.At(t)); p["hips"].Turn(hipTwist.At(t), bow.At(t) * 0.3f);
		p["torso"].Turn(twist.At(t), bow.At(t) * 0.8f + shake * 1.2f);
		p["head"].Turn(-(hipTwist.At(t) + twist.At(t)) * 0.9f, -bow.At(t) * 0.8f + shake * 1.5f);

		p["shoulderR"].Move(pushX.At(t), pushY.At(t), pushZ.At(t));
		p["armR"].Turn(swingR.At(t), raiseR.At(t) + shake * 2); p["foreR"].Turn(foldR.At(t), bendR.At(t));
		p["armL"].Turn(swingL.At(t), raiseL.At(t)); p["foreL"].Turn(swingL.At(t - 0.04f) * 0.1f, raiseL.At(t - 0.04f) * 0.3f);

		p["footR"].Move(0, stepUp.At(t), step.At(t));
		float l = lean.At(t), q = squash.At(t);
		p["shinR"].Pitch += l * 0.3f; p["legR"].Pitch += l * 0.3f; p["shinL"].Pitch += l * 0.8f; p["legL"].Pitch += l * 0.8f;
		p["shinR"].Squash(q); p["shinL"].Squash(1 + (q - 1) * 0.6f);

		// the signs: on from top to bottom as the arms open, all gold at the blow, out again one by one from the bottom up
		bool blow = t > 0.285f && t < 0.4f;
		if (t > 0.01f && t < Length - 0.01f) for (int i = 0; i < 7; i++) { // whatever the idle shows there, this has the say
			bool on = t > 0.015f + i * 0.008f && t < 1.02f - i * 0.05f, yellow = on ? blow || (i & 1) == 1 : Rest[i] == 'g';
			p[gold[i]].Show = yellow ? 1 : 0; p[amber[i]].Show = !yellow && (on || Rest[i] == 'a') ? 1 : 0; p[none[i]].Show = !on && Rest[i] == '-' ? 1 : 0;
		}
		for (int i = 0; i < 5; i++) if (t > 0.03f + i * 0.012f && t < (i == 4 ? 1.06f : 0.5f + (3 - i) * 0.13f)) p[face[i]].Show = 1;
	}
}
}
