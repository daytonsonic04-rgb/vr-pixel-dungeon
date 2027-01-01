// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: frames 2 3 0 at 12 fps, the blow lands after 0.25 s; the armoured one only 2 3, after 0.17 s. Frame 2: the far fist (R, +x) comes out in front
/// as a guard, the near fist (L, -x) is cocked with the elbow out behind him. Frame 3: the near forearm swings level across the chest to the front, a
/// heavy hook, the far arm is drawn in. Then he stands again.
/// Here, on the bare brute's clock: until 0.12 s he leans back and turns his left-hand shoulder away, armL goes out behind him with the elbow bent, armR comes up
/// before him as a guard (beside the muzzle, never through it), his eyes stay on the target. Then hips, torso, shoulder and elbow whip round one after the
/// other and the fist flies in a level arc from outside to the front of his chest, furthest (+z) at 0.25, with a roar; armR is pulled back to the ribs. After
/// 0.03 s the fist sweeps on across to the other side, he sags over it, the helmet tips forward late; then he heaves himself upright, a little too far, and
/// settles. Mane, tail, loincloth or skirt trail the turn. Feet stay planted. The head turns along for a third, or the mane would come through the cheek.
/// Serves both rows; they differ only in the time until the hit. Write all curves for the bare brute (hit at 0.25 s) and read them at Beat(t).
sealed class BruteAttack : Motion {
	const float Blow = 0.25f, Cocked = 0.12f;
	readonly float cocked;
	public BruteAttack(bool armoured) {
		cocked = armoured ? 0.068f : Cocked; Hit = armoured ? 0.167f : Blow; Length = 1 - Blow + Hit; Frames = armoured ? new[] { 2, 3 } : new[] { 2, 3, 0 }; Fps = 12;
	}
	/// Time on the bare brute's clock, 0..1 s, with the blow at 0.25: the armoured one only winds up faster.
	float Beat(float t) => t < cocked ? t * Cocked / cocked : t < Hit ? Cocked + (t - cocked) * (Blow - Cocked) / (Hit - cocked) : t - Hit + Blow;

	// times on the bare brute's clock. The force climbs from the hips: each next curve turns round a little later.
	static readonly Curve
		hips = new Curve(0, 0, 0.1f, -10, 0.21f, 13, 0.33f, 15, 0.62f, 4, 0.82f, -2, 1, 0),
		twist = new Curve(0, 0, 0.12f, -24, 0.24f, 37, 0.38f, 42, 0.66f, 13, 0.86f, -4, 1, 0),
		bow = new Curve(0, 0, 0.11f, -12, 0.25f, 9, 0.38f, 15, 0.55f, 13, 0.82f, -2.5f, 1, 0),
		ahead = new Curve(0, 0, 0.11f, -1.2f, 0.25f, 2.8f, 0.4f, 1.8f, 0.75f, -0.2f, 1, 0),
		sink = new Curve(0, 0, 0.11f, -0.2f, 0.25f, -0.4f, 0.38f, -0.7f, 0.55f, -0.5f, 0.8f, 0.1f, 1, 0),
		// the striking arm: lift to the level of the chest, sweep from out behind him (-) across (+), fold of the elbow in the level of the swing
		lift = new Curve(0, 0, 0.12f, -36, 0.18f, -62, 0.25f, -84, 0.28f, -84, 0.41f, -68, 0.7f, -18, 0.88f, 4, 1, 0),
		sweep = new Curve(0, 0, 0.06f, -36, 0.13f, -78, 0.25f, -38, 0.28f, -33, 0.42f, 18, 0.7f, 6, 1, 0),
		fold = new Curve(0, 0, 0.12f, -50, 0.18f, -46, 0.25f, -10, 0.28f, -12, 0.42f, -52, 0.74f, -16, 1, 0),
		shoulder = new Curve(0, 0, 0.12f, -0.5f, 0.25f, 1.1f, 0.3f, 1, 0.6f, 0, 1, 0),
		straight = new Curve(0, 0, 0.12f, 30, 0.25f, 30, 0.3f, 30, 0.5f, 12, 0.8f, -4, 1, 0),
		// the other one: guards, then is pulled back beside the ribs
		guard = new Curve(0, 0, 0.11f, -58, 0.16f, -46, 0.24f, 42, 0.36f, 48, 0.66f, 12, 0.86f, -5, 1, 0),
		guardIn = new Curve(0, 0, 0.11f, 22, 0.24f, 8, 0.4f, 6, 0.8f, 0, 1, 0),
		guardBend = new Curve(0, 0, 0.11f, -6, 0.24f, -42, 0.4f, -30, 0.8f, 3, 1, 0),
		lean = new Curve(0, 0, 0.11f, 5, 0.25f, -3, 0.42f, 4, 0.7f, -1, 1, 0),
		jaw = new Curve(0, 0, 0.12f, 9, 0.22f, 27, 0.27f, 25, 0.39f, 9, 0.6f, 5, 0.8f, 0, 1, 0),
		pot = new Curve(0, 0, 0.14f, -3, 0.25f, -5, 0.37f, 8, 0.52f, -2, 0.66f, 1.5f, 0.85f, 0, 1, 0);

	public override void Pose(Poser p, float t) {
		t = Beat(t);
		float h = hips.At(t), w = twist.At(t), b = bow.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t) * 0.4f); p["body"].Yaw += h;
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(w, b, lean.At(t)); p["torso"].Z += ahead.At(t) * 0.6f;
		p["head"].Turn(-0.68f * (h + w), -0.75f * b, -0.7f * lean.At(t));

		p["armL"].Turn(sweep.At(t), lift.At(t)); p["armL"].Z += shoulder.At(t); p["foreL"].Turn(0, straight.At(t), fold.At(t));
		p["armR"].Turn(guardIn.At(t), guard.At(t)); p["foreR"].Pitch += guardBend.At(t);
		p["jaw"].Pitch += jaw.At(t); p["helmet"].Pitch += pot.At(t);

		// what hangs on him stays behind the turn and swings on after it
		float late = Turned(t - 0.05f) - Turned(t), later = Turned(t - 0.1f) - Turned(t - 0.03f), nod = bow.At(t - 0.06f) - b;
		p["clothF"].Turn(0, nod * 0.5f - b * 0.5f, -late * 0.22f); p["clothB"].Turn(0, nod * 0.5f - b * 0.3f, late * 0.22f);
		p["clothR"].Turn(0, late * 0.3f); p["clothL"].Turn(0, -late * 0.3f);
		p["tail1"].Turn(late * 0.7f, 0); p["tail2"].Turn(later * 0.8f, 0);
		p["maneTop"].Turn(late * 0.3f, -nod * 0.8f - Math.Max(0, w) * 0.35f); p["maneTop"].Z -= Math.Max(0, w) * 0.02f; p["maneBack"].Turn(later * 0.3f, -nod);
		p["padR"].Turn(0, -guard.At(t) * 0.1f); p["padL"].Turn(0, -lift.At(t) * 0.1f);
	}
	static float Turned(float t) => hips.At(t) + twist.At(t);
}
}
