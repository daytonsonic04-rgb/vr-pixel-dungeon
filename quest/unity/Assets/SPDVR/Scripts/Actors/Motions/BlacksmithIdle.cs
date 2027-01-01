// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The troll forges without a pause. The original, 0.8 s: the hammer rests on the iron (7 frames), is lifted to the belly (1), held up before the
/// chest (3), and drops (1), at 0.73 s; the iron flares up yellow, and as that frame ends the game throws sparks with a clink.
/// Here four such strokes, 3.2 s, so that every blow (0.73, 1.53, 2.33, 3.13 s) keeps step with the game's sparks: an ordinary one, a light one,
/// an ordinary one, a big one.
/// Each stroke: the hammer bounces off the iron and settles, he leans on it and breathes out; the hips go back, belly and chest straighten and turn to
/// the hammer's side, the fist follows in an arc outwards and up while the hammer's head hangs behind and then tips back over the shoulder; a short
/// hang; then he drops: hips, belly, chest, arm, and last the hammer's head, which whips down on the iron. Iron hops and flares, crumbs fly, the brow
/// comes down, the jaw jolts, ears, mane and tufts swing on. While the hammer is up, the tongs turn the iron a little.
/// His own act: he lifts his head and looks gruffly at the visitor, strikes the light blow without looking, grunts, and turns back to his work.
sealed class BlacksmithIdle : Motion {
	public BlacksmithIdle() { Length = 3.2f; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 3 }; Fps = 15; }

	const float Beat = 0.8f, First = 11 / 15f;
	/// How strong the blow at the end of each stroke is.
	static readonly float[] force = { 0.95f, 0.5f, 0.9f, 1.25f };

	// One stroke, u = seconds since the last blow; the next one is at 0.8. Keys beyond the ends give the speed at the blow.
	// up: 0 on the iron, 1 raised. The fist goes back first, then out, then up; in the drop it swings forwards.
	static readonly Curve
		fistX = new Curve(0.2f, 0, 0.36f, 0.4f, 0.5f, 0.95f, 0.58f, 1, 0.67f, 1, 0.74f, 0.6f, 0.8f, 0, 0.84f, -0.4f),
		fistY = new Curve(0.17f, 0, 0.27f, 0.13f, 0.36f, 0.36f, 0.48f, 0.82f, 0.58f, 1, 0.64f, 1.03f, 0.69f, 0.98f, 0.75f, 0.6f, 0.8f, 0, 0.84f, -0.5f),
		fistZ = new Curve(0.2f, 0, 0.35f, 0.65f, 0.48f, 1, 0.66f, 1, 0.72f, 0.3f, 0.765f, -0.3f, 0.8f, 0, 0.84f, 0.3f),
		tip = new Curve(0.27f, 0, 0.36f, 0.14f, 0.46f, -0.3f, 0.56f, -0.97f, 0.64f, -1.08f, 0.7f, -1.03f, 0.75f, -0.75f, 0.8f, 0, 0.83f, 0.45f),
		// -1 reared back, +1 bowed into the blow: each part a little later than the one below it
		hips = new Curve(0, 0.9f, 0.05f, 1, 0.2f, 0.3f, 0.42f, -0.9f, 0.56f, -1, 0.63f, -0.9f, 0.73f, 0.4f, 0.8f, 0.9f),
		belly = new Curve(0, 0.95f, 0.05f, 1, 0.22f, 0.35f, 0.46f, -0.9f, 0.58f, -1, 0.65f, -0.9f, 0.74f, 0.3f, 0.8f, 0.95f),
		chest = new Curve(0, 0.9f, 0.06f, 1, 0.24f, 0.4f, 0.5f, -0.92f, 0.6f, -1, 0.67f, -0.9f, 0.75f, 0.1f, 0.8f, 0.9f),
		head = new Curve(0, 0.5f, 0.08f, 1, 0.26f, 0.3f, 0.52f, -0.8f, 0.63f, -1, 0.7f, -0.9f, 0.8f, 0.5f),
		// after the blow
		bounce = new Curve(-0.03f, -0.5f, 0, 0, 0.05f, 1, 0.12f, 0, 0.15f, 0.2f, 0.19f, 0),
		hop = new Curve(-0.02f, -0.6f, 0, 0, 0.035f, 1, 0.08f, 0, 0.1f, 0.2f, 0.12f, 0),
		flare = new Curve(0, 1.06f, 0.07f, 1, 0.15f, 0.8f),
		jolt = new Curve(0, 0.3f, 0.045f, 1, 0.12f, 0.2f, 0.2f, 0, 0.74f, 0, 0.8f, 0.3f),
		breath = new Curve(0, -0.4f, 0.17f, -1, 0.5f, 0.8f, 0.6f, 1, 0.7f, 0.4f, 0.8f, -0.4f);

	// over the whole loop, seconds since the big blow
	static readonly Curve
		look = new Curve(0.84f, 0, 0.9f, -0.08f, 1.12f, 1, 1.25f, 0.95f, 1.84f, 1, 2.1f, -0.08f, 2.25f, 0),
		grunt = new Curve(1.68f, 0, 1.75f, 1, 1.84f, 0.75f, 1.93f, 0),
		turnIron = new Curve(0, 0, 0.25f, 0, 0.5f, -9, 0.62f, -8, 1.8f, -8, 2.06f, 6, 2.2f, 5, 2.65f, 5, 2.95f, 0, 3.2f, 0);

	static readonly string[] spark = { "spark1", "spark2", "spark3", "spark4", "spark5" };
	static readonly float[] sparkX = { -13, 12, 4, -6, 17 }, sparkY = { 17, 20, 24, 23, 13 }, sparkZ = { 5, 7, 11, 9, 2 };

	static float Ring(float u, float late, float perSecond) { u -= late; return u <= 0 ? 0 : (float)(Math.Exp(-6.5 * u) * Math.Sin(u * perSecond * 2 * Math.PI)); }

	public override void Pose(Poser p, float t) {
		float s = t + Beat - First; if (s >= Length) s -= Length;
		int n = Math.Min(3, (int)(s / Beat)); float u = s - n * Beat, a = force[n], was = force[(n + 3) & 3];
		// bowed: as strong as the blow it belongs to; reared back: as strong as the one that comes
		float h = hips.At(u), b = belly.At(u), c = chest.At(u), d = head.At(u), air = breath.At(u), seen = look.At(s), jar = jolt.At(u) * (u < 0.5f ? was : a);
		float late = Math.Min(1.1f, u < 0.3f ? was : a); // no deeper, or the chin meets the fist
		 h *= h > 0 ? late : a; b *= b > 0 ? late : a; c *= c > 0 ? late : a; d *= d > 0 ? late : a;

		// ---- the body: hips back and up, then forwards and down; turned to the hammer's side, then into the blow
		p["hips"].Move(h * 0.45f, h > 0 ? h * -0.65f : h * -0.25f, h * 0.7f);
		p["hips"].Turn(h * 4, h * 3, h * 1.5f);
		p["belly"].Turn(b > 0 ? b * 3 : b * 5, b * 5);
		float twist = c > 0 ? c * 3 : c * 9, bow = c > 0 ? c * 5 : c * 7;
		p["chest"].Turn(twist, bow, c * -2);
		p["chest"].Y += air * 0.35f;
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// ---- the head stays with the iron, or with the visitor
		float yaw = h * 4 + (b > 0 ? b * 3 : b * 5) + twist, pitch = h * 3 + b * 5 + bow;
		p["head"].Turn(-yaw * 0.9f + seen * 17, -pitch * (pitch > 0 ? 0.95f : 0.65f) + d * 3 + jar * 3 - seen * 21 - grunt.At(s) * 5, seen * 3);
		p["brow"].Y += seen * 0.5f - jar * 0.4f - (1 - seen) * 0.1f * (1 - air);
		p["jaw"].Pitch += jar * 9 + grunt.At(s) * 24;
		float swing = Ring(u, 0.02f, 3.6f) * was, after = Ring(u, 0.07f, 3.1f) * was;
		p["earR"].Turn(after * 12, 0, swing * 24 - d * 5); p["earL"].Turn(after * -10, 0, after * -26 + d * 5);
		p["mane"].Pitch += swing * 12 - d * 4 + seen * 9; p["maneTip"].Pitch += after * 20 - d * 5 + seen * 7;
		p["crest1"].Pitch += swing * 10; p["crest2"].Pitch += after * 12; p["crest3"].Pitch += Ring(u, 0.11f, 2.8f) * was * 14;

		// ---- the iron, and the tongs that hold it: turned round its middle as one
		float turn = turnIron.At(s), up = hop.At(u) * was * 0.35f, sin = Sculptor.Sin(turn), cos = Sculptor.Cos(turn);
		p["iron"].Turn(turn, 0); p["iron"].Y += up; p["flare"].Turn(turn, 0); p["flare"].Y += up;
		if (u < 0.15f) p["flare"].Show = flare.At(u) * (0.94f + 0.06f * was);
		for (int i = 0; i < 5; i++) {
			float life = 0.3f + 0.05f * ((i * 3 + n) % 4); if (u >= life || i >= 2 + was * 2.5f) continue;
			ref var j = ref p[spark[i]]; float side = (n & 1) == 0 ? 1 : -1, v = 0.6f + 0.4f * was;
			j.Show = 1 - u / life * u / life; j.Move(sparkX[i] * side * v * u, sparkY[i] * v * u - 50 * u * u, sparkZ[i] * v * u); j.Turn(u * 700, u * 500);
		}
		p.Reach("armR", "foreR", "handR", cos * 4.9f - sin * 3.3f, 5.8f + up * 0.5f, 8.5f - sin * 4.9f - cos * 3.3f);

		// ---- the arm with the hammer
		float off = bounce.At(u) * was, x = fistX.At(u) * a, y = fistY.At(u) * a, z = fistZ.At(u) * a;
		p["armL"].Turn(0, 12 * Math.Max(0, c), 26 * Math.Max(0, c)); // keeps the elbow outside when he bows over it
		p.Reach("armL", "foreL", "handL", -3.8f - 4 * x, 6.6f + 5 * y + off * 0.4f, 4.8f + off * 0.25f - 2.6f * z);

		// both tools are aimed in the body's space, whatever the arms do
		p.Solve();
		Aim(p, "foreL", "handL", 42, 42 - 47 * x, tip.At(u) * 97 * a - off * 9, 0);
		Aim(p, "foreR", "handR", 0, turn, up * 3, 0);
	}

	/// Turns a hand so that its tool stands as Turn(yaw, pitch, roll) would place it in the body; built: the yaw it was built with on the forearm.
	static void Aim(Poser p, string fore, string hand, float built, float yaw, float pitch, float roll) {
		int o = p.Rig.Find(fore) * 12; var m = p.Out;
		// the forearm stands along the body's axes at rest, so its matrix is its turn (Out has z the other way round); the inverse of a turn is its mirror
		Affine back = default;
		back.A = m[o]; back.D = m[o + 1]; back.G = -m[o + 2]; back.B = m[o + 4]; back.E = m[o + 5]; back.H = -m[o + 6]; back.C = -m[o + 8]; back.F = -m[o + 9]; back.I = m[o + 10];
		var r = Affine.Turn(-built, 0, 0) * back * Affine.Turn(yaw, pitch, roll);
		const double Deg = 180 / Math.PI;
		p[hand].Turn((float)(Math.Atan2(r.C, r.I) * Deg), (float)(Math.Asin(Math.Max(-1, Math.Min(1, -r.F))) * Deg), (float)(Math.Atan2(-r.D, r.E) * Deg));
	}
}
}
