// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: a righteous mace blow, plain and firm. 0 to 0.13 s: both feet step wide, one after the other; he rises, chest open, armL goes out and up until the
/// fist is above and beside the head, armR is held out in front like a shield. To 0.267 s: hips, torso, arm; the fist comes over from above, before the
/// body, to the height of the belly, both knees give, the torso bows and turns in over the blow, armR is drawn to the chest. He sinks a little deeper, the
/// fist drops to the belt and bounces up once (0.37 s). Then he straightens with dignity: the shield hand comes down first, the feet come home one by one,
/// the striking hand last; a short blink at 0.62 s, a breath too upright at 0.7 s, rest at 0.9 s. The head stays level and on the target all the time.
/// Fringe, curls and nape fly up and fall back, each later than the one before; shoulder plates lift with the arms.
sealed class ClericAttack : Motion {
	public ClericAttack() { Length = 0.9f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	static readonly Curve
		sink = new Curve(0, 0, 0.055f, -0.6f, 0.14f, -0.1f, 0.267f, -1.3f, 0.315f, -1.6f, 0.4f, -1.4f, 0.68f, 0.12f, 0.8f, -0.12f, 0.9f, 0),
		ahead = new Curve(0, 0, 0.13f, -0.8f, 0.255f, 1.7f, 0.33f, 1.7f, 0.42f, 1.5f, 0.72f, -0.2f, 0.9f, 0),
		hips = new Curve(0, 0, 0.1f, -5, 0.24f, 13, 0.32f, 14, 0.42f, 11, 0.72f, -2, 0.9f, 0),
		twist = new Curve(0, 0, 0.12f, -8, 0.16f, -9, 0.262f, 20, 0.32f, 22, 0.44f, 16, 0.72f, -3, 0.9f, 0),
		bow = new Curve(0, 0, 0.13f, -10, 0.165f, -11, 0.267f, 19, 0.32f, 24, 0.43f, 19, 0.7f, -4, 0.82f, 0.8f, 0.9f, 0),
		lean = new Curve(0, 0, 0.13f, 7, 0.17f, 7, 0.267f, -2, 0.4f, -2, 0.9f, 0),
		// the striking arm: up (pitch), away from the body (roll), across (yaw), elbow
		up = new Curve(0, 0, 0.06f, -72, 0.125f, -122, 0.165f, -131, 0.205f, -133, 0.267f, -96, 0.285f, -90, 0.32f, -73, 0.37f, -86, 0.5f, -62, 0.76f, 8, 0.86f, -1, 0.9f, 0),
		wide = new Curve(0, 0, 0.06f, 28, 0.125f, 36, 0.17f, 35, 0.235f, 10, 0.267f, -6, 0.4f, -5, 0.6f, 5, 0.9f, 0),
		across = new Curve(0, 0, 0.12f, -14, 0.17f, -16, 0.267f, 6, 0.4f, 6, 0.9f, 0),
		elbow = new Curve(0, 0, 0.065f, -36, 0.13f, -8, 0.175f, -26, 0.21f, -30, 0.267f, 17, 0.31f, 17, 0.37f, -10, 0.5f, -24, 0.76f, -4, 0.9f, 0),
		shrug = new Curve(0, 0, 0.13f, 1.3f, 0.19f, 1.2f, 0.3f, -0.2f, 0.5f, 0, 0.9f, 0),
		reach = new Curve(0, 1, 0.13f, 1.14f, 0.28f, 1.14f, 0.42f, 1, 0.9f, 1),
		// the other one: a shield before him, then drawn to the chest
		otherUp = new Curve(0, 0, 0.12f, -62, 0.16f, -62, 0.267f, 12, 0.33f, 16, 0.46f, 9, 0.66f, 8, 0.8f, -2, 0.9f, 0),
		otherWide = new Curve(0, 0, 0.12f, -6, 0.267f, -10, 0.45f, -8, 0.9f, 0),
		otherAcross = new Curve(0, 0, 0.12f, 10, 0.267f, -30, 0.42f, -24, 0.6f, 0, 0.9f, 0),
		otherElbow = new Curve(0, 0, 0.12f, -22, 0.16f, -24, 0.267f, -98, 0.35f, -103, 0.44f, -84, 0.62f, -8, 0.72f, 6, 0.9f, 0),
		// both feet go wide, one after the other, and come home the same way
		stepL = new Curve(0, 0, 0.08f, 1, 0.56f, 1, 0.7f, 0), liftL = new Curve(0, 0, 0.04f, 0.7f, 0.08f, 0, 0.56f, 0, 0.63f, 0.7f, 0.7f, 0),
		stepR = new Curve(0.04f, 0, 0.13f, 1, 0.44f, 1, 0.58f, 0), liftR = new Curve(0.04f, 0, 0.085f, 0.8f, 0.13f, 0, 0.44f, 0, 0.51f, 0.7f, 0.58f, 0),
		// hair and cloth come late and swing on
		drag = new Curve(0, 0, 0.09f, 0.4f, 0.16f, 0.5f, 0.25f, -1, 0.35f, 0.9f, 0.48f, -0.45f, 0.62f, 0.3f, 0.76f, -0.12f, 0.9f, 0),
		late = new Curve(0, 0, 0.12f, 0.4f, 0.2f, 0.5f, 0.285f, -1, 0.39f, 1, 0.52f, -0.5f, 0.67f, 0.3f, 0.8f, -0.1f, 0.9f, 0),
		blink = new Curve(0.56f, 0, 0.6f, 1, 0.65f, 1, 0.7f, 0);

	public override void Pose(Poser p, float t) {
		float y = sink.At(t), z = ahead.At(t), h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t), d = drag.At(t), e = late.At(t), a = stepR.At(t), c = stepL.At(t);
		p["body"].Move(0, y, z); p["body"].Yaw += h;
		p["torso"].Turn(w, b, l); p["torso"].Z += Math.Max(0, b) * 0.03f; // the belt stays before the thighs
		p["head"].Turn(-(h + w) * 0.9f, -b * 0.8f, -l * 0.7f - b * 0.8f * Sculptor.Sin((h + w) * 0.9f));
		p["lids"].Show = Math.Max(p["lids"].Show, blink.At(t));
		Leg(p, "legR", "shinR", "footR", 1, 1.3f * a, liftR.At(t), 1.3f * a, y, z, h);
		Leg(p, "legL", "shinL", "footL", -1, -1.3f * c, liftL.At(t), -0.9f * c, y, z, h);

		float u = up.At(t), v = wide.At(t), o = otherUp.At(t), s = shrug.At(t);
		p["armL"].Turn(across.At(t), u, v); p["armL"].Y += s; p["armL"].Size(1, reach.At(t), 1); p["foreL"].Pitch += elbow.At(t);
		p["armR"].Turn(otherAcross.At(t), o, otherWide.At(t)); p["foreR"].Pitch += otherElbow.At(t);
		p["padL"].Turn(0, u * 0.16f, v * 0.5f); p["padL"].Y += s * 0.8f; p["padR"].Turn(0, o * 0.2f, 0);

		p["skirtF"].Turn(-w * 0.4f, -4 * a + 5 * d - b * 0.2f); p["skirtF"].Size(1 + 0.15f * a, 1, 1);
		p["skirtB"].Turn(-w * 0.4f, 8 * c + 8 * d); p["skirtB"].Size(1 + 0.15f * c, 1, 1 + 0.15f * c);
		p["fringeR"].Turn(0, -17 * d, -15 * d); p["fringeL"].Turn(0, -14 * d, 17 * d);
		p["curlR"].Turn(0, 0, -34 * e); p["curlL"].Turn(0, 0, 30 * e);
		p["nape"].Turn(-5 * e, -28 * e);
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
