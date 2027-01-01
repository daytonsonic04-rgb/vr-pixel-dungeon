// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 8 9 10 at 12 fps: fists out to the sides, the L fist cocked beside the helmet, and the punch across the chest, leaning over a long back leg.
/// 0-0.12 s: he sinks and turns the L shoulder back; the L fist goes up beside the helmet, elbow out, while the R arm comes out in front as balance and the
/// L foot leaves the floor. The window of the helmet stays on his target.
/// 0.12-0.25 s: the L foot stamps down in front, the R leg stays long behind; hips, torso, shoulder and elbow whip round one after the other and the steel
/// fist shoots out in front of his chest, furthest at 0.25 s. The R arm is torn back beside the ribs, the helmet is low.
/// 0.25-0.29 s: he stands in the blow; the helmet jolts.
/// 0.29-0.95 s: the fist drops in an arc, the foot steps home, the torso swings a little past rest and settles. The skirt lifts with the thighs and falls
/// late, and the chain behind flies up and swings out last.
sealed class GuardAttack : Motion {
	public GuardAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 8, 9, 10 }; Fps = 12; }

	// the force climbs from the floor: each next group turns round a little later
	static readonly Curve
		hips = new Curve(0, 0, 0.1f, -9, 0.21f, 14, 0.3f, 17, 0.6f, 4, 0.78f, -3, 0.95f, 0),
		ahead = new Curve(0, 0, 0.1f, -1, 0.24f, 3, 0.33f, 2.8f, 0.66f, 0.1f, 0.8f, -0.4f, 0.95f, 0),
		sink = new Curve(0, 0, 0.1f, -0.5f, 0.17f, -0.2f, 0.25f, -0.9f, 0.32f, -1.05f, 0.56f, -0.3f, 0.68f, -0.7f, 0.84f, 0.1f, 0.95f, 0),
		stepZ = new Curve(0, 0, 0.07f, 0, 0.2f, 4.8f, 0.42f, 4.8f, 0.64f, 0, 0.95f, 0),
		stepY = new Curve(0, 0, 0.05f, 0.2f, 0.14f, 1.7f, 0.2f, 0, 0.42f, 0, 0.54f, 1.1f, 0.64f, 0, 0.95f, 0),
		twist = new Curve(0, 0, 0.12f, -19, 0.24f, 31, 0.3f, 34, 0.58f, 8, 0.76f, -9, 0.95f, 0),
		bow = new Curve(0, 0, 0.11f, -8, 0.25f, 15, 0.31f, 18, 0.58f, 7, 0.77f, -4, 0.95f, 0),
		jolt = new Curve(0, 0, 0.24f, 0, 0.27f, 9, 0.32f, -3, 0.4f, 0, 0.63f, 0, 0.69f, 4, 0.8f, -1, 0.95f, 0),
		// the striking arm: up to the shoulder's height, from out at the side to the front, and the elbow
		lift = new Curve(0, 0, 0.12f, -84, 0.18f, -98, 0.25f, -117, 0.29f, -114, 0.47f, -66, 0.7f, -4, 0.82f, 12, 0.95f, 0),
		wide = new Curve(0, 0, 0.12f, 80, 0.17f, 68, 0.25f, 12, 0.3f, 8, 0.47f, 12, 0.7f, 12, 0.95f, 0),
		front = new Curve(0, 0, 0.12f, 52, 0.17f, 24, 0.25f, -9, 0.3f, -7, 0.5f, 0, 0.95f, 0),
		fold = new Curve(0, 0, 0.12f, -42, 0.17f, -52, 0.25f, 23, 0.29f, 20, 0.45f, -34, 0.68f, -14, 0.83f, 8, 0.95f, 0),
		reach = new Curve(0, 0, 0.17f, 0, 0.25f, 0.5f, 0.29f, 0.45f, 0.42f, 0, 0.95f, 0),
		// the other one: out in front, then torn back
		guard = new Curve(0, 0, 0.12f, -36, 0.25f, 46, 0.33f, 52, 0.6f, 12, 0.8f, -12, 0.95f, 0),
		guardOut = new Curve(0, 0, 0.12f, -38, 0.26f, -26, 0.42f, -20, 0.7f, -8, 0.95f, 0),
		guardFold = new Curve(0, 0, 0.12f, -14, 0.25f, -66, 0.34f, -58, 0.62f, -14, 0.82f, 6, 0.95f, 0),
		// what hangs on him
		skirtL = new Curve(0, 0, 0.16f, -24, 0.24f, -30, 0.44f, -24, 0.54f, -18, 0.66f, 7, 0.78f, -3, 0.95f, 0),
		skirtR = new Curve(0, 0, 0.12f, -5, 0.27f, 16, 0.42f, 10, 0.62f, -8, 0.76f, 3, 0.95f, 0),
		chain = new Curve(0, 0, 0.12f, -6, 0.3f, 52, 0.46f, 4, 0.58f, 20, 0.7f, -5, 0.83f, 6, 0.95f, 0),
		chainRock = new Curve(0, 0, 0.15f, -12, 0.31f, 18, 0.47f, -13, 0.62f, 9, 0.78f, -4, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t)); p["body"].Yaw += h;
		p.Plant("legL", "shinL", "footL", -0.1f * stepZ.At(t), stepY.At(t), stepZ.At(t)); p.Plant("legR", "shinR", "footR");
		float slim = 1 - 0.3f * stepZ.At(t) / 4.8f; p["shinL"].Size(slim, 1, slim); p["shinR"].Size(slim, 1, slim); // so that slanting shins stay inside the shoes
		p["torso"].Turn(w, b, -0.6f * b * Sculptor.Sin(h + w)); // bows to the target, not to where the chest looks
		p["head"].Turn(-0.9f * (h + w), -0.55f * b + jolt.At(t));

		p["armL"].Turn(front.At(t), lift.At(t), wide.At(t)); p["foreL"].Turn(0, fold.At(t)); p["foreL"].Y -= reach.At(t); p["handL"].Y -= reach.At(t);
		p["armR"].Turn(0, guard.At(t), guardOut.At(t)); p["foreR"].Turn(0, guardFold.At(t));

		p["flapR"].Turn(0, skirtR.At(t)); p["flapL"].Turn(0, skirtL.At(t));
		p["loop"].Turn(0, chain.At(t), chainRock.At(t));
	}
}
}
