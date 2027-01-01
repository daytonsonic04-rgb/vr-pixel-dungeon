// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The blow close by. The original: the hand before the chest is drawn back to the shoulder, then that arm shoots out dead straight at shoulder height and stays for
/// two frames, while the other hand drops to the hip. Here the left arm strikes; the blow lands when the four frames are over.
/// 0-0.13 s: he sinks onto the back foot and twists, the left elbow goes far back with the fist at the ribs, the right hand comes forward as a guard; the mask stays on
/// the target. 0.13-0.27 s: hips, then torso, then shoulder, last the forearm snaps straight towards the middle line, while the right fist is torn back to the hip and the
/// back heel leaves the floor. A moment dead straight; then the elbow bends first, the arm folds before the chest, the body sways back a little too far and settles.
/// Aprons, sash ends and the tip of the hood come late and swing out.
sealed class TenguAttack : Motion {
	public TenguAttack() { Length = 0.85f; Hit = 0.27f; Frames = new[] { 6, 7, 7, 0 }; Fps = 15; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.11f, -1.9f, 0.14f, -2, 0.25f, 3, 0.27f, 3.1f, 0.31f, 3, 0.56f, -0.9f, 0.72f, 0.2f, 0.85f, 0),
		sink = new Curve(0, 0, 0.12f, -1.5f, 0.25f, -0.9f, 0.31f, -1, 0.5f, 0, 0.64f, -0.5f, 0.85f, 0),
		twist = new Curve(0, 0, 0.12f, -40, 0.15f, -42, 0.26f, 45, 0.31f, 44, 0.58f, -11, 0.74f, 3, 0.85f, 0),
		bow = new Curve(0, 0, 0.13f, -6, 0.26f, 12, 0.31f, 12, 0.58f, -5, 0.74f, 1, 0.85f, 0),
		nod = new Curve(0, 0, 0.13f, 6, 0.26f, -10, 0.32f, -9, 0.6f, 5, 0.76f, -1, 0.85f, 0),
		// the striking arm
		armL = new Curve(0, 0, 0.12f, 84, 0.16f, 86, 0.265f, -70, 0.31f, -69, 0.45f, -18, 0.6f, 10, 0.75f, -2, 0.85f, 0),
		outL = new Curve(0, 0, 0.13f, 6, 0.2f, 16, 0.27f, 20, 0.31f, 20, 0.5f, 8, 0.85f, 0),
		foreL = new Curve(0, 0, 0.12f, -36, 0.19f, -34, 0.27f, 85, 0.305f, 84, 0.45f, 12, 0.59f, -12, 0.72f, 3, 0.85f, 0),
		turnL = new Curve(0, 0, 0.12f, 45, 0.18f, 45, 0.25f, 0, 0.31f, 0, 0.85f, 0),
		snap = new Curve(0, 1, 0.2f, 1, 0.27f, 1.14f, 0.31f, 1.1f, 0.42f, 1, 0.85f, 1), // the arm stretches a little in the blow
		// the other one: guard, then to the hip
		armR = new Curve(0, 0, 0.11f, -60, 0.15f, -62, 0.255f, 44, 0.32f, 42, 0.62f, -9, 0.76f, 2, 0.85f, 0),
		outR = new Curve(0, 0, 0.12f, 18, 0.26f, 12, 0.32f, 12, 0.85f, 0),
		foreR = new Curve(0, 0, 0.12f, -14, 0.15f, -12, 0.25f, -66, 0.33f, -62, 0.66f, 8, 0.78f, -2, 0.85f, 0),
		heel = new Curve(0, 0, 0.15f, 0, 0.26f, 22, 0.32f, 22, 0.48f, 0, 0.85f, 0),
		// what hangs loose; positive: to the back
		cloth = new Curve(0, 0, 0.1f, -14, 0.24f, 26, 0.37f, -20, 0.55f, 11, 0.7f, -4, 0.85f, 0),
		ends = new Curve(0, 0, 0.12f, -12, 0.27f, 48, 0.42f, -10, 0.58f, 18, 0.73f, -5, 0.85f, 0),
		tips = new Curve(0, 0, 0.15f, -12, 0.31f, 50, 0.47f, -22, 0.63f, 16, 0.76f, -6, 0.85f, 0),
		hood = new Curve(0, 0, 0.12f, -8, 0.25f, 26, 0.37f, -14, 0.52f, 8, 0.68f, -3, 0.85f, 0);

	public override void Pose(Poser p, float t) {
		float y = twist.At(t), b = bow.At(t), h = heel.At(t);
		p["body"].Move(y * 0.01f, sink.At(t), ahead.At(t));
		p["torso"].Turn(y, b);
		p["head"].Turn(-y * 0.94f, nod.At(t));
		p["armL"].Turn(0, armL.At(t), outL.At(t)); p["foreL"].Turn(0, foreL.At(t), turnL.At(t));
		float n = snap.At(t); p["armL"].Size(1, n, 1); p["handL"].Size(1, 1 / n, 1);
		p["armR"].Turn(0, armR.At(t), outR.At(t)); p["foreR"].Turn(0, foreR.At(t));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL", 0, h * 0.045f, 0); p["footL"].Pitch += h;
		float c = cloth.At(t), e = ends.At(t), f = tips.At(t);
		p["apronF"].Turn(0, c * 0.7f, -y * 0.15f); p["apronB"].Turn(0, c, -y * 0.2f);
		p["sashR"].Turn(0, e, y * 0.3f); p["sashR2"].Turn(0, f); p["sashL"].Turn(0, e * 0.8f, y * 0.45f); p["sashL2"].Turn(0, f * 1.15f);
		p["hoodTip"].Turn(-y * 0.25f, hood.At(t));
	}
}
}
