// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: Supple and precise, a swinging blow from the shoulder. She opens both arms and steps apart; to 0.13 s she rocks back on the rear foot, armL up
/// and bent beside the head as if she drew a bow, the head leaning out of its way, armR stretched straight at the target. To 0.267 s the hips whip
/// round, then the torso, and the fist comes past the cheek in a wide arc to the front at breast height, while armR is pulled back to the ribs. It goes
/// on across the chest as she sinks into the front knee, holds shortly, and she comes home one foot after the other with a light bounce. The lock
/// flies behind and then swings forward (inside the hood it only swings forward), bun, loose end and hood come after.
sealed class HuntressAttack : Motion {
	public HuntressAttack() { Length = 0.8f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	// the force goes up through her: foot, hips, torso, shoulder, elbow, each a little later
	static readonly Curve
		sink = new Curve(0, 0, 0.1f, -0.7f, 0.17f, -0.45f, 0.267f, -1, 0.33f, -1.2f, 0.44f, -0.8f, 0.6f, 0.15f, 0.7f, -0.12f, 0.8f, 0),
		ahead = new Curve(0, 0, 0.12f, -1.5f, 0.15f, -1.4f, 0.25f, 1.9f, 0.33f, 2.2f, 0.43f, 1.6f, 0.64f, -0.25f, 0.8f, 0),
		hips = new Curve(0, 0, 0.11f, -12, 0.135f, -11, 0.235f, 20, 0.31f, 24, 0.42f, 17, 0.64f, -3, 0.8f, 0),
		twist = new Curve(0, 0, 0.13f, -18, 0.16f, -17, 0.262f, 24, 0.33f, 35, 0.45f, 25, 0.67f, -5, 0.8f, 0),
		bow = new Curve(0, 0, 0.13f, -8, 0.16f, -7.5f, 0.267f, 10, 0.34f, 15, 0.46f, 10, 0.67f, -2.5f, 0.8f, 0),
		lean = new Curve(0, 0, 0.13f, 3, 0.267f, -5, 0.35f, -3, 0.66f, 1, 0.8f, 0),
		// the striking arm: up (pitch), from far behind over and across to the front (yaw), the elbow, and the way the elbow folds
		up = new Curve(0, 0, 0.06f, -66, 0.13f, -104, 0.17f, -108, 0.21f, -104, 0.267f, -96, 0.33f, -86, 0.45f, -68, 0.67f, 7, 0.8f, 0),
		across = new Curve(0, 0, 0.06f, -30, 0.13f, -3, 0.165f, -12, 0.215f, -42, 0.267f, -24, 0.33f, 11, 0.45f, 13, 0.64f, 2, 0.8f, 0),
		elbow = new Curve(0, 0, 0.07f, -28, 0.13f, -36, 0.17f, -46, 0.22f, -40, 0.267f, 14, 0.29f, 8, 0.36f, -34, 0.5f, -36, 0.66f, -6, 0.8f, 0),
		fold = new Curve(0, 0, 0.13f, -8, 0.18f, -14, 0.25f, 10, 0.34f, 60, 0.48f, 50, 0.66f, 0, 0.8f, 0),
		shrug = new Curve(0, 0, 0.13f, 1, 0.19f, 1, 0.3f, 0.1f, 0.5f, 0, 0.8f, 0),
		// the head leans out of the way of the cocked fist, and the shoulder goes out
		clear = new Curve(0, 0, 0.12f, 1, 0.18f, 1, 0.255f, 0, 0.8f, 0),
		// the other arm aims at the target, then is pulled back to the ribs
		otherUp = new Curve(0, 0, 0.06f, -44, 0.12f, -82, 0.155f, -80, 0.265f, 40, 0.33f, 45, 0.45f, 32, 0.68f, -6, 0.8f, 0),
		otherTurn = new Curve(0, 0, 0.12f, 26, 0.155f, 24, 0.25f, 0, 0.8f, 0),
		otherWide = new Curve(0, 0, 0.06f, -26, 0.12f, -4, 0.155f, -4, 0.265f, -18, 0.45f, -14, 0.8f, 0),
		otherElbow = new Curve(0, 0, 0.12f, 18, 0.16f, 18, 0.265f, -70, 0.34f, -76, 0.47f, -46, 0.7f, 4, 0.8f, 0),
		// the feet part and come home one after the other
		stepR = new Curve(0, 0, 0.1f, 1, 0.5f, 1, 0.64f, 0), liftR = new Curve(0, 0, 0.05f, 0.7f, 0.1f, 0, 0.5f, 0, 0.57f, 0.7f, 0.64f, 0),
		stepL = new Curve(0.01f, 0, 0.11f, 1, 0.4f, 1, 0.54f, 0), liftL = new Curve(0.01f, 0, 0.06f, 0.5f, 0.11f, 0, 0.4f, 0, 0.47f, 0.8f, 0.54f, 0),
		// hair and hood: 1 = thrown back, -1 = swung forward; sway: to her left (+x) and back
		drag = new Curve(0, 0, 0.09f, -0.25f, 0.15f, -0.1f, 0.25f, 1, 0.37f, -0.9f, 0.5f, 0.5f, 0.62f, -0.3f, 0.72f, 0.1f, 0.8f, 0),
		sway = new Curve(0, 0, 0.1f, 0.6f, 0.24f, -1, 0.38f, 0.9f, 0.52f, -0.5f, 0.66f, 0.2f, 0.8f, 0);

	public override void Pose(Poser p, float t) {
		float y = sink.At(t), z = ahead.At(t), h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t), u = up.At(t), o = otherUp.At(t);
		p["body"].Move(0, y, z); p["body"].Yaw += h;
		p["torso"].Turn(w, b, l);
		float turned = (h + w) * 0.9f;
		float e = clear.At(t);
		p["head"].X += 0.5f * e;
		p["head"].Turn(-turned, -b * 0.75f, 7 * e - l * 0.8f - b * 0.7f * Sculptor.Sin(turned));

		float a = stepR.At(t), c = stepL.At(t);
		Leg(p, "legR", "shinR", "footR", 1, 0.9f * a, liftR.At(t), 2.4f * a, y, z, h);
		Leg(p, "legL", "shinL", "footL", -1, -0.9f * c, liftL.At(t), -2.1f * c, y, z, h);

		p["armL"].Move(-0.7f * e, shrug.At(t), 0); p["armL"].Turn(across.At(t), u);
		p["foreL"].Turn(fold.At(t), elbow.At(t));
		p["armR"].Turn(otherTurn.At(t), o, otherWide.At(t)); p["foreR"].Pitch += otherElbow.At(t);
		p["padL"].Y += shrug.At(t) * 0.8f; p["padL"].Turn(across.At(t) * 0.2f, u * 0.16f); p["padR"].Turn(0, o * 0.18f);

		float d = drag.At(t), d2 = drag.At(t - 0.035f), s = sway.At(t), s2 = sway.At(t - 0.035f);
		p["skirtF"].Turn(-w * 0.45f, -16 * a + 7 * d - b * 0.5f); p["skirtB"].Turn(-w * 0.45f, 12 * c + 7 * d);
		if (p.Row == 6) { // inside the hood it can only swing forward
			p["lock1"].Turn(0, d > 0 ? 3 * d : 20 * d, -5 * Math.Abs(s)); p["lock2"].Turn(0, d2 > 0 ? 4 * d2 : 26 * d2, -6 * Math.Abs(s2));
		} else { p["lock1"].Turn(0, 32 * d, 10 * Math.Abs(d) - 14 * s); p["lock2"].Turn(0, 34 * d2, -20 * s2); }
		p["lockR"].Turn(0, 20 * d, -10 * s);
		p["knot"].Turn(10 * s, 9 * d, 7 * s); p["wisp"].Turn(30 * s2, 25 * d2, 12 * s2);
		p["hoodTip"].Turn(9 * s, 10 * d, 9 * s2); p["hoodBack"].Turn(8 * s, 9 * d2);
	}

	/// A foot on its spot, and the knee bent as much as the way to it asks for.
	static void Leg(Poser p, string thigh, string shin, string foot, int side, float x, float y, float z, float sink, float ahead, float yaw) {
		float dx = side * 1.51f * (Sculptor.Cos(yaw) - 1) - x, dz = ahead - side * 1.51f * Sculptor.Sin(yaw) - z, dy = 4.5f + sink - y;
		float way = Math.Min(1, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / 4.5f), bend = (float)(Math.Acos(way) * 180 / Math.PI) * 0.5f;
		p[thigh].Pitch -= bend; p[shin].Pitch += 2 * bend;
		p[foot].Y -= Math.Min(0.8f, 0.3f * (Math.Abs(dz) + Math.Abs(dx))); // a slanting shin ends higher in the boot, not in the floor
		p.Plant(thigh, shin, foot, x, y, z);
	}
}
}
