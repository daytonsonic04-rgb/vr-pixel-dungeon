// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, beside its victim: both paws go out to the sides, then the near arm (armL) sweeps flat across the chest to the other side while the other arm
/// stays back; the blow lands after 3 frames. A claw swipe, no magic.
/// Here: it sinks and coils with both paws flung wide and the claws spread, armL furthest back. Then hips, torso, shoulder, elbow, wrist and claws whip round one
/// after the other behind a short step of the left foot: a flat hook under the muzzle, furthest forward at the hit, armR thrown back against it. The paw runs on
/// to the far side and hangs there a moment before it comes back, a little too far, and settles. The mask stays on the victim; ears, mane, ruff and tail are late.
sealed class ShamanAttack : Motion {
	public ShamanAttack() { Length = 0.9f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// the whole body: back and down, then into the blow
		ahead = new Curve(0, 0, 0.1f, -1.3f, 0.24f, 3, 0.3f, 3, 0.46f, 2.3f, 0.7f, -0.3f, 0.9f, 0),
		sink = new Curve(0, 0, 0.1f, -1.1f, 0.17f, -0.4f, 0.26f, -0.9f, 0.42f, -0.7f, 0.68f, 0.2f, 0.9f, 0),
		hips = new Curve(0, 0, 0.09f, -9, 0.22f, 13, 0.36f, 14, 0.68f, -2, 0.9f, 0),
		stepZ = new Curve(0, 0, 0.1f, 0, 0.22f, 3, 0.5f, 3, 0.68f, 0, 0.9f, 0), stepY = new Curve(0, 0, 0.1f, 0, 0.16f, 0.9f, 0.22f, 0, 0.5f, 0, 0.59f, 0.7f, 0.68f, 0, 0.9f, 0),
		twist = new Curve(0, 0, 0.11f, -25, 0.25f, 24, 0.38f, 33, 0.7f, -5, 0.9f, 0),
		bow = new Curve(0, 0, 0.11f, -13, 0.25f, 9, 0.38f, 8, 0.68f, -2.5f, 0.9f, 0),
		lean = new Curve(0, 0, 0.11f, -6, 0.27f, 6, 0.42f, 7, 0.7f, -1, 0.9f, 0),
		// the striking arm: lifted to the height of the chest (up), swung round in that plane (round)
		up = new Curve(0, 0, 0.1f, -64, 0.17f, -68, 0.25f, -89, 0.42f, -88, 0.52f, -72, 0.76f, 5, 0.9f, 0),
		round = new Curve(0, 0, 0.11f, -88, 0.14f, -84, 0.25f, -14, 0.28f, -8, 0.38f, 8, 0.47f, 7, 0.62f, -24, 0.76f, -6, 0.9f, 0),
		elbow = new Curve(0, 0, 0.11f, 28, 0.2f, 34, 0.26f, 37, 0.3f, 36, 0.44f, 26, 0.76f, -5, 0.9f, 0),
		hook = new Curve(0, 0, 0.13f, 14, 0.25f, -12, 0.4f, -50, 0.48f, -46, 0.62f, -10, 0.78f, 4, 0.9f, 0),
		wrist = new Curve(0, 0, 0.15f, 30, 0.25f, -4, 0.43f, -22, 0.52f, -18, 0.66f, 6, 0.8f, 5, 0.9f, 0),
		spread = new Curve(0, 1, 0.1f, 1.22f, 0.28f, 1.22f, 0.45f, 1.08f, 0.9f, 1),
		rake = new Curve(0, 0, 0.13f, 30, 0.19f, 26, 0.27f, -14, 0.45f, -24, 0.7f, 8, 0.9f, 0),
		// the other arm: out to the side, then far back
		upR = new Curve(0, 0, 0.1f, -14, 0.27f, 44, 0.42f, 48, 0.76f, -6, 0.9f, 0),
		outR = new Curve(0, 0, 0.1f, -66, 0.26f, -34, 0.44f, -22, 0.78f, 3, 0.9f, 0),
		roundR = new Curve(0, 0, 0.1f, 26, 0.26f, 0, 0.9f, 0),
		elbowR = new Curve(0, 0, 0.12f, 22, 0.28f, 6, 0.46f, -14, 0.8f, 4, 0.9f, 0),
		// what comes late
		ears = new Curve(0, 0, 0.1f, 8, 0.26f, -36, 0.42f, -28, 0.64f, 8, 0.9f, 0),
		whip = new Curve(0, 0, 0.14f, 14, 0.3f, -26, 0.48f, 20, 0.66f, -9, 0.8f, 3, 0.9f, 0),
		lift = new Curve(0, 0, 0.13f, -8, 0.3f, 20, 0.46f, -10, 0.66f, 6, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float w = twist.At(t), h = hips.At(t), b = bow.At(t), l = lean.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t)); p["body"].Turn(h, 0);
		p["torso"].Turn(w, b, l);
		p["head"].Turn(-(w + h) * 0.85f, -b * 0.9f - 2 * (sink.At(t) < 0 ? -sink.At(t) : 0), -l * 0.6f); p["head"].Z -= System.Math.Max(0, ahead.At(t)) * 0.3f;
		p["chest"].Size(1, 1 + b * 0.002f, 1 - b * 0.003f);

		p["armL"].Turn(round.At(t), up.At(t));
		p["foreL"].Turn(0, elbow.At(t), hook.At(t));
		p["handL"].Turn(0, 0, wrist.At(t));
		p["clawsL"].Turn(0, 0, rake.At(t)); p["clawsL"].Size(spread.At(t), 1 + (spread.At(t) - 1) * 0.35f, 1);

		p["armR"].Turn(roundR.At(t), upR.At(t), outR.At(t));
		p["foreR"].Turn(0, elbowR.At(t));
		p["handR"].Turn(0, elbowR.At(t - 0.04f) * 0.8f);
		p["clawsR"].Turn(0, elbowR.At(t - 0.06f)); p["clawsR"].Size(spread.At(t), 1 + (spread.At(t) - 1) * 0.3f, 1);

		p["earR"].Turn(0, ears.At(t), ears.At(t) * -0.3f); p["earL"].Turn(0, ears.At(t - 0.02f), ears.At(t - 0.02f) * 0.3f);
		p["mane"].Turn(whip.At(t) * 0.5f, lift.At(t) * 0.6f);
		p["ruff"].Turn(whip.At(t - 0.02f) * 0.6f, lift.At(t - 0.02f) * 0.6f);
		p["tail1"].Turn(whip.At(t) * 1.3f, lift.At(t)); p["tail2"].Turn(whip.At(t - 0.05f) * 1.6f, lift.At(t - 0.05f) * 1.3f);

		p.Plant("legL", "shinL", "footL", 0, stepY.At(t), stepZ.At(t)); p.Plant("legR", "shinR", "footR");
	}
}
}
