// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: A fencer's lunge. 0 to 0.12 s: the rear foot (R) steps back and turns out, the weight goes onto it, the torso turns away; armL is cocked beside
/// the head with a high elbow, armR reaches out behind for balance. To 0.267 s the front foot (L), toes up, steps far forward and lands first, then hips,
/// torso and at last the arm follow: front knee bent, back leg stretched, torso turned in, the arm straight out at breast height: one clean line from
/// the rear heel to the fist. Held for exactly 0.04 s, only hair and cape fly on. Then she pushes off backwards into an upright guard, the fist before
/// the chest draws a small flourish from the wrist, she blinks and brings her feet together. The braids stream back and fall over the shoulder; the
/// cape billows link by link, wraps round after her and swings out.
sealed class DuelistAttack : Motion {
	public DuelistAttack() { Length = 0.8f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	static readonly Curve
		// hips
		sink = new Curve(0, 0, 0.11f, -0.9f, 0.16f, -1, 0.25f, -2.1f, 0.307f, -2.1f, 0.43f, -0.7f, 0.58f, -0.45f, 0.72f, 0.12f, 0.8f, 0),
		ahead = new Curve(0, 0, 0.11f, -1.6f, 0.135f, -1.5f, 0.255f, 3.5f, 0.307f, 3.5f, 0.45f, -1.1f, 0.58f, -0.8f, 0.74f, 0.1f, 0.8f, 0),
		hips = new Curve(0, 0, 0.11f, -4, 0.245f, 26, 0.307f, 26, 0.45f, 12, 0.6f, 8, 0.74f, -1, 0.8f, 0),
		// above them, each a little later
		twist = new Curve(0, 0, 0.12f, -13, 0.15f, -12, 0.267f, 40, 0.307f, 40, 0.46f, 10, 0.6f, 6, 0.74f, -3, 0.8f, 0),
		bow = new Curve(0, 0, 0.12f, -7, 0.267f, 15, 0.307f, 15, 0.44f, -6, 0.6f, -4, 0.74f, 1.5f, 0.8f, 0),
		// the arm that strikes: cocked beside the head, straight out, guard before the chest, down
		raise = new Curve(0, 0, 0.12f, -70, 0.17f, -80, 0.267f, -99, 0.307f, -99, 0.45f, -42, 0.6f, -38, 0.74f, 5, 0.8f, 0),
		away = new Curve(0, 0, 0.12f, 66, 0.17f, 72, 0.267f, 61, 0.307f, 61, 0.45f, 18, 0.6f, 14, 0.74f, 2, 0.8f, 0),
		bend = new Curve(0, 0, 0.12f, -70, 0.17f, -76, 0.267f, 21, 0.307f, 21, 0.44f, -56, 0.6f, -54, 0.74f, 4, 0.8f, 0),
		// the flourish: a small circle of forearm and fist
		circleA = new Curve(0, 0, 0.34f, 0, 0.43f, 30, 0.53f, -28, 0.62f, 10, 0.72f, 0, 0.8f, 0),
		circleB = new Curve(0, 0, 0.38f, 0, 0.48f, -16, 0.58f, 14, 0.68f, 0, 0.8f, 0),
		// the other arm: out behind, stretched back, to the hip
		raiseR = new Curve(0, 0, 0.12f, 30, 0.267f, 36, 0.307f, 36, 0.45f, 0, 0.6f, 5, 0.74f, -3, 0.8f, 0),
		awayR = new Curve(0, 0, 0.12f, -62, 0.267f, -50, 0.307f, -46, 0.47f, -30, 0.6f, -18, 0.74f, 0, 0.8f, 0),
		bendR = new Curve(0, 0, 0.12f, 0, 0.267f, 18, 0.307f, 18, 0.47f, -40, 0.6f, -40, 0.74f, 4, 0.8f, 0),
		// feet
		stepL = new Curve(0, 0, 0.12f, 0, 0.235f, 7, 0.32f, 7, 0.44f, 0.9f, 0.62f, 0.9f, 0.72f, 0, 0.8f, 0),
		liftL = new Curve(0, 0, 0.11f, 0, 0.175f, 1.3f, 0.235f, 0, 0.32f, 0, 0.38f, 0.9f, 0.44f, 0, 0.62f, 0, 0.67f, 0.4f, 0.72f, 0, 0.8f, 0),
		toesL = new Curve(0, 0, 0.11f, 0, 0.19f, -28, 0.245f, 0, 0.32f, 0, 0.38f, 14, 0.44f, 0, 0.8f, 0),
		kneeL = new Curve(0, 0, 0.12f, 12, 0.18f, 62, 0.25f, 50, 0.307f, 50, 0.44f, 18, 0.6f, 12, 0.74f, 0, 0.8f, 0),
		stepR = new Curve(0, 0, 0.02f, 0, 0.1f, -2, 0.5f, -2, 0.6f, 0, 0.8f, 0),
		liftR = new Curve(0, 0, 0.02f, 0, 0.06f, 0.7f, 0.1f, 0, 0.14f, 0, 0.24f, 0.5f, 0.32f, 0.5f, 0.41f, 0, 0.5f, 0, 0.55f, 0.5f, 0.6f, 0, 0.8f, 0),
		outR = new Curve(0, 0, 0.02f, 0, 0.1f, 45, 0.5f, 45, 0.6f, 0, 0.8f, 0),
		heelR = new Curve(0, 0, 0.14f, 0, 0.24f, 14, 0.32f, 14, 0.41f, 0, 0.8f, 0),
		kneeR = new Curve(0, 0, 0.11f, 34, 0.15f, 30, 0.25f, 0, 0.307f, 0, 0.44f, 22, 0.6f, 10, 0.74f, 0, 0.8f, 0),
		lids = new Curve(0, 0, 0.42f, 0, 0.45f, 1, 0.48f, 1, 0.53f, 0, 0.8f, 0),
		// what hangs loose: back is positive
		braids = new Curve(0, 0, 0.1f, -3, 0.15f, 4, 0.27f, 52, 0.33f, 40, 0.44f, 5, 0.52f, 12, 0.63f, 0, 0.7f, 4, 0.8f, 0),
		side = new Curve(0, 0, 0.1f, -14, 0.15f, 6, 0.27f, 62, 0.32f, 48, 0.42f, -30, 0.53f, 12, 0.64f, -6, 0.73f, 2, 0.8f, 0),
		cloth = new Curve(0, 0, 0.1f, 6, 0.15f, 13, 0.27f, 38, 0.33f, 34, 0.45f, 9, 0.55f, 14, 0.66f, 3, 0.73f, 4, 0.8f, 0),
		wrap = new Curve(0, 0, 0.12f, 2, 0.26f, -22, 0.34f, -17, 0.46f, 5, 0.58f, -4, 0.7f, 2, 0.8f, 0);

	const float Deg = 180 / 3.14159265f;
	static readonly string[] row = { "braid1", "braid2", "braid3", "braid4", "braid5", "braid6", "braid7" };

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t)); p["body"].Turn(h, 0);
		float kl = kneeL.At(t), kr = kneeR.At(t);
		p["legL"].Turn(0, -kl * 0.5f); p["shinL"].Turn(0, kl); p["legR"].Turn(0, -kr * 0.5f); p["shinR"].Turn(0, kr);
		p["footL"].Turn(0, toesL.At(t)); p["footR"].Turn(outR.At(t), heelR.At(t));
		p.Plant("legL", "shinL", "footL", 0, liftL.At(t), stepL.At(t));
		p.Plant("legR", "shinR", "footR", 0, liftR.At(t), stepR.At(t));

		// leans towards the target, however far she is turned
		float all = (w + h) / Deg, sb = (float)System.Math.Sin(b / Deg), cb = (float)System.Math.Cos(b / Deg), sw = (float)System.Math.Sin(all), cw = (float)System.Math.Cos(all);
		float pitch = (float)System.Math.Asin(sb * cw) * Deg, roll = (float)System.Math.Atan2(-sb * sw, cb) * Deg;
		p["torso"].Turn((float)System.Math.Atan2(sw, cb * cw) * Deg - h, pitch, roll);
		p["skirtF"].Turn(-w * 0.5f, -pitch - 8 * sb); p["skirtB"].Turn(-w * 0.5f, pitch * 0.3f);
		float fold = 1 + System.Math.Min(0, sink.At(t)) * (p.Row == 4 ? 0.2f : 0.06f); // a long tunic gathers on the thighs
		p["skirtF"].Size(1, fold, 1.1f - 0.1f * fold); p["skirtB"].Size(1, fold, 1.1f - 0.1f * fold);
		p["head"].Turn(-(w + h), -b * 0.9f);
		p["lids"].Show = lids.At(t);

		float r = raise.At(t), o = away.At(t), ca = circleA.At(t), cb2 = circleB.At(t);
		p["armL"].Turn(0, r, o); p["foreL"].Turn(ca, bend.At(t) + cb2); p["handL"].Turn(ca * 1.2f, cb2 * 1.2f);
		p["padL"].Turn(0, r * 0.25f, o * 0.35f);
		p["armR"].Turn(0, raiseR.At(t), awayR.At(t)); p["foreR"].Turn(0, bendR.At(t));
		p["padR"].Turn(0, raiseR.At(t) * 0.25f, awayR.At(t) * 0.35f);

		for (int i = 0; i < 7; i++) p[row[i]].Turn(0, braids.At(t - System.Math.Abs(i - 2) * 0.008f), wrap.At(t - i * 0.006f) * 0.5f);
		p["sideA1"].Turn(0, side.At(t) * 0.7f); p["sideA2"].Turn(0, side.At(t - 0.03f) * 0.6f);
		p["sideB1"].Turn(0, side.At(t - 0.015f) * 0.6f); p["sideB2"].Turn(0, side.At(t - 0.045f) * 0.6f);

		float up = 1 + System.Math.Min(0, sink.At(t)) * 0.1f; // the hem stays off the floor
		p["cape2"].Size(1, up, 1); p["cape3"].Size(1, up, 1);
		p["cape1"].Turn(wrap.At(t) * 0.3f, cloth.At(t) * 0.3f, wrap.At(t) * 0.5f);
		p["cape2"].Turn(wrap.At(t - 0.025f) * 0.5f, cloth.At(t - 0.02f) * 0.7f, wrap.At(t - 0.025f) * 0.6f);
		p["cape3"].Turn(wrap.At(t - 0.05f) * 0.6f, cloth.At(t - 0.04f), wrap.At(t - 0.05f) * 0.8f);
	}
}
}
