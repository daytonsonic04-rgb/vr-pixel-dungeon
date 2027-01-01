// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: a heavy overhand hammer blow. 0 to 0.13 s: the left foot steps out to the front, the other slides back, the knees sink; he leans back and over
/// the loaded side, armL goes out and up in a bow until the fist is beside and above the ear, armR points at the target. To 0.267 s: hips first, then
/// torso, then the arm, past the outside of the face, over and down to the front: fist at breast height before the middle of the chest, torso bowed and
/// turned in, the other arm flung back. The body goes on: until 0.34 s he sinks deeper and the fist drops to the belt. Then he comes up heavily, the rear
/// foot comes home first and the front one after it; at 0.7 s he is a little too upright, chest out and arms swung past, and settles until 0.95 s. The
/// head stays on the target; beard, hair, skirt and shoulder plates swing on; the flames flare up with the blow.
sealed class WarriorAttack : Motion {
	public WarriorAttack() { Length = 0.95f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	// the force goes up through him: hips, torso, shoulder, arm, forearm, each a little later
	static readonly Curve
		sink = new Curve(0, 0, 0.1f, -0.9f, 0.16f, -0.6f, 0.267f, -1.3f, 0.34f, -1.7f, 0.42f, -1.55f, 0.68f, 0.2f, 0.79f, -0.3f, 0.95f, 0),
		ahead = new Curve(0, 0, 0.12f, -0.7f, 0.25f, 1.9f, 0.34f, 2.3f, 0.44f, 1.9f, 0.74f, -0.25f, 0.95f, 0),
		hips = new Curve(0, 0, 0.11f, -8, 0.16f, -4, 0.235f, 18, 0.32f, 20, 0.44f, 16, 0.72f, -3, 0.95f, 0),
		twist = new Curve(0, 0, 0.13f, -16, 0.165f, -15, 0.264f, 27, 0.33f, 31, 0.46f, 24, 0.73f, -7, 0.86f, 1, 0.95f, 0),
		bow = new Curve(0, 0, 0.13f, -13, 0.16f, -12, 0.267f, 17, 0.34f, 22, 0.46f, 18, 0.7f, -6.5f, 0.84f, 1, 0.95f, 0),
		lean = new Curve(0, 0, 0.13f, -9, 0.267f, 4, 0.4f, 5, 0.76f, -1, 0.95f, 0),
		// the striking arm: up (pitch), away from the body (roll), across (yaw), elbow
		up = new Curve(0, 0, 0.06f, -62, 0.13f, -116, 0.17f, -124, 0.21f, -124, 0.267f, -92, 0.34f, -74, 0.46f, -60, 0.75f, 14, 0.87f, -3, 0.95f, 0),
		wide = new Curve(0, 0, 0.07f, 10, 0.14f, 4, 0.267f, -6, 0.4f, -4, 0.62f, 12, 0.95f, 0),
		across = new Curve(0, 0, 0.06f, -30, 0.13f, -46, 0.17f, -60, 0.205f, -62, 0.267f, -22, 0.34f, -8, 0.5f, -4, 0.95f, 0),
		elbow = new Curve(0, 0, 0.08f, -26, 0.13f, -24, 0.18f, -22, 0.215f, -26, 0.267f, 16, 0.31f, 16, 0.45f, -18, 0.7f, -14, 0.95f, 0),
		shrug = new Curve(0, 0, 0.13f, 0.9f, 0.19f, 1, 0.3f, -0.2f, 0.5f, 0, 0.95f, 0),
		reach = new Curve(0, 1, 0.13f, 1.12f, 0.28f, 1.15f, 0.42f, 1, 0.95f, 1),
		// the other one: points at the target, then is flung back
		otherUp = new Curve(0, 0, 0.12f, -62, 0.16f, -58, 0.28f, 48, 0.36f, 58, 0.5f, 42, 0.77f, -14, 0.88f, 2, 0.95f, 0),
		otherWide = new Curve(0, 0, 0.12f, -26, 0.27f, -24, 0.37f, -30, 0.6f, -14, 0.95f, 0),
		otherElbow = new Curve(0, 0, 0.13f, 8, 0.28f, -36, 0.4f, -30, 0.8f, 5, 0.95f, 0),
		// the feet: one steps out to the front, the other slides back; later both come home, one after the other
		stepR = new Curve(0, 0, 0.1f, 1, 0.6f, 1, 0.76f, 0), liftR = new Curve(0, 0, 0.05f, 0.7f, 0.1f, 0, 0.6f, 0, 0.68f, 0.8f, 0.76f, 0),
		stepL = new Curve(0.02f, 0, 0.12f, 1, 0.46f, 1, 0.62f, 0), liftL = new Curve(0.02f, 0, 0.07f, 0.4f, 0.12f, 0, 0.46f, 0, 0.54f, 0.9f, 0.62f, 0),
		// what hangs on him comes late and swings on
		drag = new Curve(0, 0, 0.1f, 0.5f, 0.17f, 0.6f, 0.25f, -1, 0.35f, 0.9f, 0.49f, -0.5f, 0.64f, 0.35f, 0.79f, -0.15f, 0.95f, 0),
		sway = new Curve(0, 0, 0.09f, 0.7f, 0.2f, -1, 0.36f, 0.8f, 0.52f, -0.45f, 0.68f, 0.25f, 0.95f, 0),
		flare = new Curve(0, 0, 0.12f, 0.25f, 0.2f, 0.3f, 0.29f, 1, 0.4f, 0.75f, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		float y = sink.At(t), z = ahead.At(t), h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t), d = drag.At(t), s = sway.At(t), f = flare.At(t);
		p["body"].Move(0, y, z); p["body"].Yaw += h;
		p["torso"].Turn(w, b, l);
		p["head"].Turn(-(h + w) * 0.9f, -b * 0.75f, -l * 0.8f - b * 0.75f * Sculptor.Sin((h + w) * 0.9f));

		float a = stepR.At(t), c = stepL.At(t);
		Leg(p, "legR", "shinR", "footR", 1, 1.2f * a, liftR.At(t), 2.5f * a, y, z, h);
		Leg(p, "legL", "shinL", "footL", -1, -1.2f * c, liftL.At(t), -2.1f * c, y, z, h);

		p["armL"].Turn(across.At(t), up.At(t), wide.At(t)); p["foreL"].Pitch += elbow.At(t);
		p["armL"].Y += shrug.At(t); p["armL"].Size(1, reach.At(t), 1); p["padL"].Y += shrug.At(t) * 0.8f;
		p["armR"].Turn(0, otherUp.At(t), otherWide.At(t)); p["foreR"].Pitch += otherElbow.At(t);
		p["padL"].Turn(0, up.At(t) * 0.16f, wide.At(t) * 0.3f); p["padR"].Turn(0, otherUp.At(t) * 0.2f, otherWide.At(t) * 0.3f);

		p["skirtF"].Size(1 + 0.16f * a, 1 - 0.24f * a, 1 + 0.4f * a); p["skirtF"].Turn(-w * 0.4f, -20 * a + 9 * d - b * 0.95f); p["skirtB"].Size(1 + 0.08f * c, 1 - 0.18f * c, 1 + 0.15f * c); p["skirtB"].Turn(-w * 0.4f, 14 * c + 9 * d);
		p["beard"].Turn(7 * s, -14 * d); p["moustache"].Turn(0, -7 * d, 5 * s);
		p["crest"].Turn(0, -15 * d, 7 * s); p["nape"].Turn(6 * s, 16 * d);
		p["tuftR"].Turn(12 * s, 0, -12 * d); p["tuftL"].Turn(12 * s, 0, 12 * d);

		Flames(p, "fireL0", "fireL1", "fireL2", 1, f, d, 0); Flames(p, "fireR0", "fireR1", "fireR2", -1, f, d, 3);
	}

	/// A foot on its spot, and the knee bent as much as the way to it asks for.
	static void Leg(Poser p, string thigh, string shin, string foot, int side, float x, float y, float z, float sink, float ahead, float yaw) {
		float dx = side * 1.61f * (Sculptor.Cos(yaw) - 1) - x, dz = ahead - side * 1.61f * Sculptor.Sin(yaw) - z, dy = 4.5f + sink - y;
		float way = Math.Min(1, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz) / 4.5f), bend = (float)(Math.Acos(way) * 180 / Math.PI) * 0.5f;
		p[thigh].Pitch -= bend; p[shin].Pitch += 2 * bend;
		p[foot].Y -= Math.Min(0.8f, 0.3f * (Math.Abs(dz) + Math.Abs(dx))); // a slanting shin ends higher in the boot, not in the floor
		p.Plant(thigh, shin, foot, x, y, z);
	}

	static void Flames(Poser p, string a, string b, string c, int side, float f, float drag, int n) { Flame(p, a, side, f, drag, n); Flame(p, b, side, f, drag, n + 1); Flame(p, c, side, f, drag, n + 2); }
	static void Flame(Poser p, string name, int side, float f, float drag, int n) {
		float q = Wave.Flicker(p.Time, 2.2f, n + p.Seed);
		p[name].Size(1 + 0.25f * f, 1 + f * (0.9f + 0.35f * q), 1 + 0.25f * f); p[name].Turn(0, -22 * drag, side * 10 * f * q);
	}
}
}
