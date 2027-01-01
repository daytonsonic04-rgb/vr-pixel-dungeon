// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original's 1 0 1 2: a boxer's bounce in the guard. Up, then head, trunk and fists sink a pixel as the knees give and spread, up, and down
/// again a little further back; the fists stay beside the beard. Here: four springing dips from the knees, by turns over the front left foot and, further
/// back, over the right one, whose heel comes up when the weight leaves it. Trunk, then fists follow late and not in step, beard and sash ends swing after.
/// Then the calm of a monk: he rises, draws one long breath with closed eyes while the shoulders roll back and the fists part, lets it go, opens the
/// eyes, pulls the guard tight and drops into the bounce again. The head stays level all the time. The senior does the same with less bounce and a deeper breath.
sealed class MonkIdle : Motion {
	const float Round = 3.6f;
	public MonkIdle() { Length = Round; Frames = new[] { 1, 0, 1, 2 }; Fps = 6; }

	static readonly Curve
		sink = new Curve(0, 0, 0.24f, -1.1f, 0.52f, 0, 0.58f, 0, 0.82f, -1.2f, 1.1f, 0, 1.16f, 0, 1.4f, -1.1f, 1.68f, 0, 1.74f, 0, 1.98f, -1.25f, 2.34f, 0.1f, 2.85f, 0.45f, 3.25f, -0.15f, 3.42f, 0.05f, 3.6f, 0),
		// -1: over the front left foot, 1: over the back right one
		weight = new Curve(0, 0, 0.28f, -1, 0.84f, 1, 1.42f, -1, 2, 1, 2.6f, 0, 3.6f, 0),
		air = new Curve(0, 0, 0.3f, -0.3f, 0.56f, 0.3f, 0.86f, -0.3f, 1.14f, 0.3f, 1.44f, -0.3f, 1.7f, 0.3f, 2.05f, -0.4f, 2.8f, 1, 2.92f, 1, 3.3f, -0.25f, 3.6f, 0),
		// the calm: in with the breath, and the guard that is pulled tight after it
		calm = new Curve(0, 0, 2.15f, 0, 2.75f, 1, 2.9f, 1, 3.28f, 0, 3.6f, 0),
		tight = new Curve(0, 0, 2.95f, 0, 3.16f, -0.7f, 3.34f, 1, 3.42f, 1, 3.6f, 0),
		back = new Curve(0, 0, 2.25f, 0, 2.5f, -0.3f, 2.85f, 1, 3.2f, 0, 3.6f, 0),
		up = new Curve(0, 0, 2.15f, 0, 2.55f, 1, 2.95f, 0.3f, 3.15f, -0.5f, 3.4f, 0, 3.6f, 0),
		lids = new Curve(0, 0, 2.48f, 0, 2.58f, 1, 3.05f, 1, 3.13f, 0, 3.6f, 0);

	static float At(Curve c, float t) => c.At(t < 0 ? t + Round : t);
	/// px per second, what loose things feel
	static float Speed(Curve c, float t) => (At(c, t) - At(c, t - 0.05f)) * 20;

	public override void Pose(Poser p, float t) {
		float b = p.Row == 0 ? 1 : 0.8f, deep = p.Row == 0 ? 1 : 1.2f; // the bounce, the breath
		float s = At(sink, t) * b, w = At(weight, t) * b, s1 = At(sink, t - 0.05f) * b, w1 = At(weight, t - 0.06f) * b, a = At(air, t) * deep, c = At(calm, t) * deep;

		// hips, and the knees that carry them
		float hx = w * 0.55f, hz = -0.15f * Math.Abs(w) - 0.5f * w;
		p["hips"].Move(hx, s, hz);
		p["hips"].Turn(w * 5, 0, w * 1.5f);
		Leg(p, "legR", "shinR", "footR", 1, hx, s, hz, Math.Max(0, -w) * 16);
		Leg(p, "legL", "shinL", "footL", -1, hx, s, hz, 0);

		// trunk and shoulders a moment later
		float yaw = w1 * 4 - w * 2, bow = -2.5f * s1 - 6 * c, lean = w1 * 2.5f - w * 1.5f;
		p["torso"].Turn(yaw * 0.5f, bow * 0.5f, lean * 0.5f);
		p["chest"].Turn(yaw * 0.5f, bow * 0.5f, lean * 0.5f);
		float wide = 1 + 0.035f * a, high = 1 + 0.03f * a, thick = 1 + 0.07f * a;
		p["chest"].Size(wide, high, thick);
		// the head stays level and looks at the enemy
		p["head"].Size(1 / wide, 1 / high, 1 / thick);
		p["head"].Turn(-yaw - w * 5, -bow - 4 * c, -lean - w * 1.5f);
		p["head"].Move(-hx * 0.35f, -s * 0.3f, 0);
		p["lids"].Show = At(lids, t);

		// fists: late, each on its own small circle beside the beard
		float tg = At(tight, t), bk = At(back, t), u = At(up, t);
		p["armR"].Move(0, 0.8f * u, -0.7f * bk); p["armL"].Move(0, 0.8f * At(up, t - 0.05f), -0.7f * At(back, t - 0.05f));
		float ry = At(sink, t - 0.09f) * b, ly = At(sink, t - 0.05f) * b, rz = At(sink, t - 0.2f) * b, lz = At(sink, t - 0.16f) * b;
		float turn = (yaw + w * 5) * 0.045f; // they go with the shoulders
		p.Reach("armR", "foreR", "handR", 3.9f + 0.6f * w1 + 1 * c - 0.25f * tg, 8.6f + ry * 1.1f - 0.5f * c + 0.5f * tg, 4.2f + hz * 0.8f - 0.5f * rz - 0.4f * c - turn + 0.3f * tg);
		p.Reach("armL", "foreL", "handL", -3.9f + 0.6f * w1 - 1 * c + 0.25f * tg, 9 + ly * 1.1f - 0.7f * c + 0.5f * tg, 5.4f + hz * 0.8f + 0.5f * lz - 0.6f * c + turn + 0.3f * tg);

		// what hangs loose
		float fall = Speed(sink, t - 0.05f) - 0.45f * Speed(sink, t - 0.24f), fall2 = Speed(sink, t - 0.1f) - 0.45f * Speed(sink, t - 0.3f), side = Speed(weight, t - 0.08f);
		p["beard"].Turn(0, Loose(fall * 2.6f * b, 7), side * 1.2f * b);
		p["sashR"].Turn(0, Loose(fall * 6 * b, 6), side * 3 * b);
		p["sashL"].Turn(0, Loose(fall2 * 7 * b, 6), Speed(weight, t - 0.14f) * 3.5f * b);
	}

	/// Backwards it soon meets the body.
	static float Loose(float pitch, float most) => pitch <= 0 ? pitch : most * pitch / (most + pitch);

	/// A knee that really bends, as much as the hip came nearer to the ankle; Plant does the rest. heel: degrees that the heel is up, on the toes.
	static void Leg(Poser p, string leg, string shin, string foot, int side, float x, float y, float z, float heel) {
		const float Half = 2.7f;
		float raise = heel * 0.045f, dx = 2.2f * side - x, dy = -4 + raise - y, dz = (side > 0 ? -1.8f : 1.4f) - z;
		float bend = Knee(Half, 4, 2.2f, side > 0 ? 1.8f : 1.4f) - Knee(Half, dy, dx, dz);
		p[leg].Turn(0, -bend / 2, -side * bend * 0.12f);
		p[shin].Turn(0, bend, side * bend * 0.2f);
		p[foot].Pitch += heel;
		p.Plant(leg, shin, foot, 0, raise, 0);
	}
	/// The angle inside the knee, in degrees.
	static float Knee(float half, float a, float b, float c) => (float)(2 * Math.Asin(Math.Min(1, Math.Sqrt(a * a + b * b + c * c) / (2 * half))) * 180 / Math.PI);
}
}
