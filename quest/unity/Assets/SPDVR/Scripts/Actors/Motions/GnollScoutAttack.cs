// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Rakes with the bare left paw, as the original's frames 2 3 0. To 0.11 s it coils: weight on the back foot, chest opened, the left paw far back, out and up with
/// the claws spread, the right one in front as a guard, jaw open, fangs bare, ears flat. Then the hips start, chest, shoulder, elbow and paw follow: the claws
/// shoot forwards past the snout at belly to chest height and are furthest at 0.25 s. They curl and rake down across the middle, the jaw snaps shut, the body
/// rocks back a little behind its rest, and mane and tail settle last. The feet stay planted and the eyes on the target.
sealed class GnollScoutAttack : Motion {
	public GnollScoutAttack() { Length = 0.85f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// the whole body: back, then ahead; down into the knees
		ahead = new Curve(0, 0, 0.1f, -1.3f, 0.23f, 2.5f, 0.29f, 2.6f, 0.55f, -0.5f, 0.72f, 0.1f, 0.85f, 0),
		down = new Curve(0, 0, 0.1f, -0.35f, 0.16f, -0.5f, 0.25f, -0.55f, 0.32f, -0.65f, 0.52f, 0.1f, 0.7f, 0, 0.85f, 0),
		side = new Curve(0, 0, 0.1f, 0.5f, 0.25f, -0.5f, 0.5f, 0.15f, 0.85f, 0),
		twist = new Curve(0, 0, 0.11f, -34, 0.24f, 34, 0.33f, 40, 0.58f, -6, 0.74f, 1.5f, 0.85f, 0),
		bow = new Curve(0, 0, 0.11f, -14, 0.25f, 13, 0.32f, 17, 0.56f, -5, 0.72f, 1, 0.85f, 0),
		// the striking arm
		raise = new Curve(0, 0, 0.12f, 74, 0.17f, 34, 0.25f, -82, 0.28f, -84, 0.4f, -40, 0.6f, 6, 0.74f, -2, 0.85f, 0),
		outwards = new Curve(0, 0, 0.12f, 70, 0.17f, 56, 0.25f, 0, 0.4f, -6, 0.62f, 3, 0.85f, 0),
		reach = new Curve(0, 0, 0.12f, -0.5f, 0.25f, 1.9f, 0.29f, 1.9f, 0.45f, 0.3f, 0.6f, -0.2f, 0.85f, 0),
		swing = new Curve(0, 0, 0.12f, -8, 0.25f, -14, 0.29f, -6, 0.38f, 32, 0.46f, 24, 0.64f, -3, 0.85f, 0),
		elbow = new Curve(0, 0, 0.12f, -14, 0.18f, -50, 0.25f, 34, 0.29f, 32, 0.42f, -18, 0.62f, 5, 0.85f, 0),
		wrist = new Curve(0, 0, 0.14f, 20, 0.25f, -12, 0.28f, -8, 0.37f, 34, 0.6f, -6, 0.85f, 0),
		claws = new Curve(0, 0, 0.13f, -34, 0.25f, -20, 0.28f, -14, 0.36f, 46, 0.5f, 26, 0.7f, -4, 0.85f, 0),
		// the guard, then thrown back
		guard = new Curve(0, 0, 0.11f, -30, 0.26f, 52, 0.34f, 58, 0.62f, -7, 0.85f, 0),
		guardElbow = new Curve(0, 0, 0.12f, -10, 0.27f, 8, 0.4f, -14, 0.66f, 4, 0.85f, 0),
		jaw = new Curve(0, 0, 0.1f, 18, 0.24f, 25, 0.31f, 24, 0.38f, -2, 0.44f, 4, 0.52f, 0, 0.85f, 0),
		fangs = new Curve(0, 0, 0.05f, 1, 0.33f, 1, 0.4f, 0, 0.85f, 0),
		ears = new Curve(0, 0, 0.1f, -34, 0.32f, -42, 0.56f, 9, 0.72f, -3, 0.85f, 0),
		// dragged along: late, and on after the body has stopped
		mane = new Curve(0, 0, 0.07f, -8, 0.15f, 12, 0.24f, -24, 0.36f, 24, 0.52f, -11, 0.68f, 6, 0.85f, 0),
		tail = new Curve(0, 0, 0.14f, 26, 0.28f, -36, 0.46f, 28, 0.64f, -12, 0.77f, 4, 0.85f, 0);

	public override void Pose(Poser p, float t) {
		float tw = twist.At(t), b = bow.At(t);
		p["body"].Move(side.At(t), down.At(t), ahead.At(t));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(tw, b);
		p["head"].Turn(-tw * 0.92f, -b * 0.85f, tw < 0 ? tw * 0.3f : 0);
		p["armL"].Turn(swing.At(t), raise.At(t), outwards.At(t)); p["armL"].Z += reach.At(t); p["foreL"].Pitch += elbow.At(t); p["handL"].Pitch += wrist.At(t); p["clawsL"].Pitch += claws.At(t);
		p["armR"].Pitch += guard.At(t); p["foreR"].Pitch += guardElbow.At(t);
		p["jaw"].Pitch += jaw.At(t); p["fangs"].Show = fangs.At(t);
		float e = ears.At(t); p["earL"].Pitch += e; p["earR"].Pitch += e * 0.9f;
		float m = mane.At(t); p["mane1"].Pitch += m * 0.6f; p["mane2"].Pitch += m * 0.8f; p["mane3"].Pitch += m; p["mane4"].Pitch += m; p["mane5"].Pitch += m * 0.8f; p["mane6"].Pitch += m * 0.6f;
		p["tail1"].Turn(tail.At(t), m * 0.5f); p["tail2"].Turn(tail.At(t - 0.03f), m * 0.5f);
	}
}
}
