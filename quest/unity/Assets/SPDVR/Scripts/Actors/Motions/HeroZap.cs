// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original uses the three attack frames (13 14 15 0 at 15 fps, 0.27 s) for wands, thrown weapons and the bow: wide stance with both arms out, arm at
/// the left of the picture (armL) up beside the head, body swings round and the hand comes across to the front. But the bolt or missile leaves at once,
/// when the animation begins. No light in the hand and no weapon is drawn.
/// Here, for a wand, a thrown knife and a bow alike, in all six heroes: 0 to 0.08 s: no wind-up but a snap: armL shoots from the hip straight forward to
/// shoulder height, the shoulder turned in behind it, the foot below it steps out and its knee bends, the head sinks behind the arm and looks along it.
/// Held for 0.03 s. Then the recoil: wrist, forearm and arm are thrown up and out, the fist beside the head (the original's raised arm), the shoulders twist open,
/// the weight rocks onto the rear foot (0.24 s). From there the arm swings across in front of the chest, the body turning in with it (0.43 s), and sinks;
/// the feet come home one after the other, a breath too upright at 0.67 s, rest at 0.8 s. armR stays out at the side and balances, always a little later.
/// Everything loose blows backwards at the shot, falls forward with the recoil and swings out. Unlike the blow: straight arm, high line, body upright.
sealed class HeroZap : Motion {
	public HeroZap() { Length = 0.8f; Hit = 0.08f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	static readonly Curve
		sink = new Curve(0, 0, 0.08f, -1.4f, 0.12f, -1.5f, 0.24f, -0.4f, 0.44f, -1.2f, 0.67f, 0.2f, 0.8f, 0),
		ahead = new Curve(0, 0, 0.075f, 1.9f, 0.11f, 2, 0.24f, -0.7f, 0.43f, 0.6f, 0.67f, -0.15f, 0.8f, 0),
		hips = new Curve(0, 0, 0.07f, 14, 0.105f, 14, 0.23f, -5, 0.42f, 13, 0.66f, -2, 0.8f, 0),
		twist = new Curve(0, 0, 0.08f, 27, 0.11f, 27, 0.245f, -10, 0.44f, 23, 0.67f, -6, 0.8f, 0),
		bow = new Curve(0, 0, 0.08f, 5, 0.11f, 4, 0.24f, -10, 0.44f, 9, 0.67f, -4, 0.8f, 0),
		// the arm that shoots: up (pitch), away from the body (roll), elbow, the way the elbow folds, wrist
		up = new Curve(0, 0, 0.08f, -93, 0.105f, -93, 0.16f, -108, 0.23f, -84, 0.28f, -80, 0.37f, -84, 0.46f, -62, 0.57f, -30, 0.68f, 12, 0.8f, 0),
		wide = new Curve(0, 0, 0.08f, 32, 0.105f, 32, 0.16f, 46, 0.235f, 78, 0.275f, 76, 0.36f, 22, 0.46f, -12, 0.57f, -6, 0.7f, 3, 0.8f, 0),
		elbow = new Curve(0, 0, 0.03f, -14, 0.08f, 21, 0.105f, 21, 0.16f, -34, 0.24f, -52, 0.28f, -46, 0.36f, -6, 0.47f, -40, 0.58f, -26, 0.7f, 5, 0.8f, 0),
		fold = new Curve(0, 0, 0.27f, 0, 0.44f, 55, 0.56f, 40, 0.7f, 0, 0.8f, 0),
		wrist = new Curve(0, 0, 0.08f, 6, 0.1f, 6, 0.15f, -38, 0.25f, -18, 0.34f, 16, 0.46f, -8, 0.8f, 0),
		reach = new Curve(0, 1, 0.08f, 1.14f, 0.11f, 1.14f, 0.2f, 1.08f, 0.45f, 1, 0.8f, 1),
		shrug = new Curve(0, 0, 0.08f, 0.3f, 0.24f, 1.1f, 0.43f, 0.1f, 0.8f, 0),
		// the other one: out at the side, a little later
		otherUp = new Curve(0, 0, 0.09f, 26, 0.13f, 28, 0.28f, -22, 0.46f, 24, 0.7f, -5, 0.8f, 0),
		otherWide = new Curve(0, 0, 0.09f, -46, 0.27f, -60, 0.46f, -36, 0.7f, -2, 0.8f, 0),
		otherElbow = new Curve(0, 0, 0.09f, 8, 0.27f, -18, 0.46f, -26, 0.7f, 4, 0.8f, 0),
		// the feet
		stepL = new Curve(0, 0, 0.075f, 1, 0.48f, 1, 0.6f, 0), liftL = new Curve(0, 0, 0.04f, 0.7f, 0.075f, 0, 0.48f, 0, 0.54f, 0.8f, 0.6f, 0),
		stepR = new Curve(0, 0, 0.07f, 1, 0.58f, 1, 0.7f, 0), liftR = new Curve(0, 0, 0.035f, 0.3f, 0.07f, 0, 0.58f, 0, 0.64f, 0.7f, 0.7f, 0),
		// the head leans behind the arm, then out of its way
		aim = new Curve(0, 0, 0.08f, -7, 0.11f, -7, 0.23f, 6, 0.4f, 0, 0.8f, 0),
		lids = new Curve(0.11f, 0, 0.13f, 1, 0.16f, 1, 0.19f, 0),
		// 1: what is loose is blown back
		blown = new Curve(0, 0, 0.03f, 0.1f, 0.115f, 1, 0.17f, 0.75f, 0.3f, -0.6f, 0.43f, 0.45f, 0.56f, -0.25f, 0.68f, 0.12f, 0.8f, 0);

	static readonly string[] braids = { "braid1", "braid2", "braid3", "braid4", "braid5", "braid6", "braid7" };

	public override void Pose(Poser p, float t) {
		float y = sink.At(t), z = ahead.At(t), h = hips.At(t), w = twist.At(t), b = bow.At(t), all = (h + w) * 0.95f;
		p["body"].Move(0, y, z); p["body"].Yaw += h;
		p["torso"].Turn(w, b);
		float tilt = aim.At(t) - b * 0.8f * Sculptor.Sin(all);
		p["head"].Turn(-all, -b * 0.8f, tilt);
		p["lids"].Show = Math.Max(p["lids"].Show, lids.At(t)); p["lids"].Size(1, 1, 0.75f);

		float a = stepL.At(t), c = stepR.At(t);
		Leg(p, "legL", "shinL", "footL", -1, -0.5f * a, liftL.At(t), 3.2f * a, y, z, h);
		Leg(p, "legR", "shinR", "footR", 1, 0.9f * c, liftR.At(t), -2 * c, y, z, h);

		float u = up.At(t), v = wide.At(t), o = otherUp.At(t), q = otherWide.At(t), s = shrug.At(t);
		p["armL"].Turn(0, u, v); p["armL"].Y += s; p["armL"].Size(1, reach.At(t), 1); p["foreL"].Turn(fold.At(t), elbow.At(t)); p["handL"].Pitch += wrist.At(t);
		p["armR"].Turn(0, o, q); p["foreR"].Pitch += otherElbow.At(t);
		p["padL"].Turn(0, u * 0.18f, v * 0.3f); p["padL"].Y += s * 0.8f; p["padR"].Turn(0, o * 0.2f, q * 0.3f);

		float d = blown.At(t), d2 = blown.At(t - 0.03f), d3 = blown.At(t - 0.055f);
		// the skirt opens as far as the feet are before and behind the hips, the long robe further
		bool robe = p.Row == 6 && p.Has("collar"); float front = Math.Max(0, 3.2f * a - z), rear = Math.Max(0, 2 * c + z), tall = 1 + Math.Min(0, y) * (robe ? 0.17f : 0.06f);
		p["skirtF"].Turn(-w * 0.45f, -(robe ? 11 * front : 11 * Math.Min(front, 2)) + (robe ? 2 : 4) * d - b * 0.5f); p["skirtF"].Size(1 + 0.1f * a, tall, 1 + (robe ? 0.1f : 0.3f) * a);
		p["skirtB"].Turn(-w * 0.45f, (robe ? 7 : 4) * rear + 7 * d2 - b * 0.3f); p["skirtB"].Size(1 + 0.1f * c, tall, 1 + 0.1f * c);
		Loose(p, d, d2, d3, h + w, b, Math.Min(0, y), tilt);
	}

	/// What only some of them have.
	static void Loose(Poser p, float d, float d2, float d3, float turned, float bow, float sink, float tilt) {
		if (p.Has("beard")) { // warrior
			p["beard"].Turn(0, 12 * d); p["moustache"].Turn(0, 7 * d); p["crest"].Turn(0, -15 * d); p["nape"].Turn(0, 16 * d2);
			p["tuftR"].Turn(16 * d, 0, 0); p["tuftL"].Turn(-16 * d, 0, 0);
			for (int i = 0; i < 3; i++) { Flame(p, fireL[i], d2, i); Flame(p, fireR[i], d2, i + 3); }
		} else if (p.Has("collar")) { // mage
			p["fringe"].Turn(8 * d, -7 * d); p["crown"].Turn(0, -9 * d2); p["nape"].Turn(0, 3 * d2); p["goatee"].Turn(0, 14 * d);
			p["collar"].Turn(-turned * 0.93f, -bow * 0.8f - 2 * Math.Max(0, d2), tilt); // along with the head and round the same neck, or hair and ears come through
			p["collar"].Move(1.8f * Sculptor.Sin(turned * 0.93f), 0, 1.8f * (1 - Sculptor.Cos(turned * 0.93f)));
		} else if (p.Has("scarfR")) { // rogue
			p["fringe"].Turn(0, -9 * d);
			p["scarfR"].Turn(0, d > 0 ? 95 * d : 14 * d); p["scarfL"].Turn(0, d2 > 0 ? 80 * d2 : 14 * d2);
			p["scarfR"].Size(1, 1 + 0.7f * Math.Max(0, d), 1); p["scarfL"].Size(1, 1 + 0.7f * Math.Max(0, d2), 1);
		} else if (p.Has("lock1")) { // huntress; inside the hood the lock can only swing forward
			bool hood = p.Row == 6;
			p["lock1"].Turn(0, hood ? d > 0 ? 3 * d : 20 * d : 34 * d); p["lock2"].Turn(0, hood ? d2 > 0 ? 4 * d2 : 26 * d2 : 36 * d2);
			p["lockR"].Turn(0, 20 * d); p["knot"].Turn(0, 10 * d); p["wisp"].Turn(0, 28 * d2); p["hoodTip"].Turn(0, 11 * d); p["hoodBack"].Turn(0, 10 * d2);
		} else if (p.Has("cape1")) { // duelist
			for (int i = 0; i < 7; i++) p[braids[i]].Turn(0, d > 0 ? 44 * d : 6 * d);
			p["sideA1"].Turn(0, 34 * d); p["sideA2"].Turn(0, 30 * d2); p["sideB1"].Turn(0, 30 * d2); p["sideB2"].Turn(0, 28 * d3);
			p["cape1"].Turn(0, 3 * d); p["cape2"].Turn(0, 24 * Math.Max(-0.2f, d2)); p["cape3"].Turn(0, 36 * Math.Max(-0.3f, d3));
			float tall = 1 + sink * 0.1f; p["cape2"].Size(1, tall, 1); p["cape3"].Size(1, tall, 1); // the hem stays off the floor
		} else if (p.Has("fringeR")) { // cleric
			p["fringeR"].Turn(0, -15 * d, -12 * d); p["fringeL"].Turn(0, -15 * d, 12 * d); p["curlR"].Turn(0, 0, -30 * d2); p["curlL"].Turn(0, 0, 30 * d2); p["nape"].Turn(0, 20 * d2);
		}
	}

	static readonly string[] fireL = { "fireL0", "fireL1", "fireL2" }, fireR = { "fireR0", "fireR1", "fireR2" };
	static void Flame(Poser p, string name, float blown, int n) {
		float q = Wave.Flicker(p.Time, 2.2f, n + p.Seed), f = Math.Abs(blown);
		p[name].Size(1 + 0.2f * f, 1 + f * (0.7f + 0.3f * q), 1 + 0.2f * f); p[name].Turn(0, -30 * blown);
	}

	/// A foot on its spot, and the knee bent as much as the way to it asks for.
	static void Leg(Poser p, string thigh, string shin, string foot, int side, float x, float y, float z, float sink, float ahead, float yaw) {
		float dx = side * 1.56f * (Sculptor.Cos(yaw) - 1) - x, dz = ahead - side * 1.56f * Sculptor.Sin(yaw) - z, dy = 4.5f + sink - y;
		float way = Math.Min(1, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / 4.5f), bend = (float)(Math.Acos(way) * 180 / Math.PI) * 0.5f;
		p[thigh].Pitch -= bend; p[shin].Pitch += 2 * bend;
		p[foot].Y -= Math.Min(0.8f, 0.3f * (Math.Abs(dz) + Math.Abs(dx))); // a slanting shin ends higher in the boot, not in the floor
		p.Plant(thigh, shin, foot, x, y, z);
	}
}
}
