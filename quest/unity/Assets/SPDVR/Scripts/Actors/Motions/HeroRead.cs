// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original (19, 20 for eight frames, 19, at 20 fps, 0.5 s): for an instant he faces us with a small rolled scroll in both hands before the belly;
/// then the parchment is open and tall, held up before chest and chin, one hand above at its edge on the right of the picture, the other below on the
/// left; for the last instant it is rolled up at the belly again. The eyes look over it.
/// Here: 0 to 0.1 s: both hands come before the belly, knees give, the scroll appears there rolled up and is pulled open upwards: armR lifts the upper
/// roller, armL holds the lower one; it snaps taut a little too far. It stands open before chest and chin until 0.5 s while the head, bowed, follows
/// two lines from side to side and down; the sheet trembles. At 0.5 s (the magic happens) a jerk: he shoots up, chin up, chest out, the scroll stretched.
/// Then it is rolled together downwards and is gone by 0.75 s, the hands part and sink, the knees give once more.
/// The hands hang on the rollers: the places for Reach are taken from the posed scroll itself.
sealed class HeroRead : Motion {
	public HeroRead() { Length = 1.1f; Hit = 0.5f; Frames = new[] { 19, 20, 20, 20, 20, 20, 20, 20, 20, 19 }; Fps = 20; }

	/// How much the hands belong to the scroll; how large it is; px between the rollers; where its middle is.
	static readonly Curve hold = new Curve(0, 0, 0.09f, 1, 0.74f, 1, 1.02f, 0, 1.1f, 0), there = new Curve(0, 0, 0.035f, 0, 0.085f, 1, 0.7f, 1, 0.76f, 0, 1.1f, 0),
		gap = new Curve(0, 1.3f, 0.1f, 1.3f, 0.2f, 6.3f, 0.26f, 5.6f, 0.48f, 5.7f, 0.54f, 6.6f, 0.59f, 6.2f, 0.7f, 1.3f, 1.1f, 1.3f),
		high = new Curve(0, 5.8f, 0.09f, 6, 0.2f, 7.4f, 0.26f, 7, 0.48f, 6.8f, 0.54f, 8.2f, 0.59f, 8, 0.71f, 6, 1.1f, 5.5f),
		ahead = new Curve(0, 4.4f, 0.1f, 4.5f, 0.2f, 4.9f, 0.48f, 4.9f, 0.54f, 4.9f, 0.6f, 4.6f, 0.71f, 4.4f, 1.1f, 4.3f),
		tip = new Curve(0, -25, 0.1f, -25, 0.21f, 10, 0.48f, 14, 0.54f, 3, 0.71f, -25, 1.1f, -25),
		lean = new Curve(0, 0, 0.1f, 3, 0.2f, -7, 0.27f, -5, 0.48f, -5, 0.54f, -9, 0.71f, 2, 1.1f, 0);
	static readonly Curve sink = new Curve(0, 0, 0.1f, -0.7f, 0.22f, 0.05f, 0.45f, -0.45f, 0.54f, 0.15f, 0.72f, -0.55f, 0.95f, 0.05f, 1.1f, 0),
		bow = new Curve(0, 0, 0.1f, 9, 0.22f, 0, 0.45f, 5, 0.54f, -8, 0.6f, -7, 0.74f, 7, 0.95f, -1, 1.1f, 0),
		twist = new Curve(0, 0, 0.1f, -4, 0.22f, 4, 0.48f, 4, 0.55f, 4, 0.64f, 4, 0.78f, -2, 1.1f, 0),
		nod = new Curve(0, 0, 0.1f, 11, 0.22f, 3, 0.34f, 9, 0.46f, 14, 0.55f, -14, 0.62f, -11, 0.76f, 9, 0.96f, -2, 1.04f, 0),
		lines = new Curve(0, 0, 0.12f, 0, 0.21f, -13, 0.32f, 13, 0.36f, -13, 0.46f, 13, 0.54f, 0, 1.1f, 0),
		blink = new Curve(0, 0, 0.63f, 0, 0.66f, 1, 0.69f, 1, 0.73f, 0, 1.1f, 0);

	public override void Pose(Poser p, float t) {
		float w = hold.At(t), open = (gap.At(t) - 1.3f) / 4.7f;
		float y = sink.At(t), b = bow.At(t), tw = twist.At(t);
		p["body"].Y += y; p["torso"].Turn(tw, b);
		p["head"].Turn(lines.At(t) - tw * 0.8f, nod.At(t), lines.At(t) * 0.15f);
		p["lids"].Show += blink.At(t);
		p["skirtF"].Pitch -= bow.At(t - 0.05f) * 0.8f + y * 5; p["skirtB"].Pitch += y * -4;
		// shoulders go along: forwards, the lifting one up; elbows out
		p["armR"].Turn(0, -50 * w, -22 * w); p["armL"].Turn(0, -40 * w, 22 * w);
		p["armR"].Move(0, (0.2f + 0.8f * open) * w, (0.9f + 0.4f * open) * w); p["armL"].Move(0, -0.8f * open * w, (0.9f + 0.4f * open) * w);
		p["padR"].Turn(0, -12 * w, 8 * open * w); p["padL"].Turn(0, -12 * w); p["padR"].Move(0, 0.6f * open * w, 0.5f * w); p["padL"].Z += 0.5f * w;
		// what hangs on him comes late: by as much as head and torso turned within the last moment
		float nods = Late(nod, t) + Late(bow, t), bows = Late(bow, t), turns = Late(lines, t) * 0.7f, flame = Wave.Flicker(p.Time, 2.2f, 1 + p.Seed) * 0.2f, flame2 = Wave.Flicker(p.Time, 2.2f, 2 + p.Seed) * 0.2f;
		Loose(p, "nape", nods, turns); Loose(p, "beard", -0.5f * nods, turns); Loose(p, "moustache", 0.4f * nods, 0); Loose(p, "goatee", -nods, turns); Loose(p, "crest", 0.6f * nods, 0); Loose(p, "crown", 0.4f * nods, 0);
		Loose(p, "fringe", 0.3f * nods, 0); Loose(p, "fringeR", 0.3f * nods, 0); Loose(p, "fringeL", 0.3f * nods, 0); Loose(p, "scarfR", 1.5f * nods, 1.5f * turns); Loose(p, "scarfL", 1.2f * nods, turns);
		Loose(p, "lock1", 0.7f * nods, turns); Loose(p, "lock2", nods, 0); Loose(p, "lockR", 0.7f * nods, turns); Loose(p, "wisp", nods, turns); Loose(p, "hoodTip", 0.8f * nods, turns);
		Loose(p, "sideA1", 0.6f * nods, turns); Loose(p, "sideA2", nods, 0); Loose(p, "sideB1", 0.5f * nods, turns); Loose(p, "sideB2", 0.8f * nods, 0);
		Loose(p, "braid1", nods, turns); Loose(p, "braid2", 0.9f * nods, turns); Loose(p, "braid3", nods, turns); Loose(p, "braid4", 0.8f * nods, turns); Loose(p, "braid5", nods, turns); Loose(p, "braid6", 0.9f * nods, turns); Loose(p, "braid7", nods, turns);
		Loose(p, "cape1", Math.Max(0, bows), 0); Loose(p, "cape2", bows, 0); Loose(p, "cape3", 1.3f * bows, 0);
		Flame(p, "fireR0", flame); Flame(p, "fireR1", flame2); Flame(p, "fireR2", -flame); Flame(p, "fireL0", flame2); Flame(p, "fireL1", flame); Flame(p, "fireL2", -flame2);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// the scroll, in the body's space; its own axes are tipped at rest
		int at = p.Rig.Find("scroll"); if (at < 0) return;
		var r = p.Rig.Bones[at].Rest; ref var s = ref p["scroll"];
		float g = gap.At(t), shiver = Wave.Flicker(t, 9, 1) * open, dy = high.At(t) - r.Y, dz = ahead.At(t) - r.Z, pitch = tip.At(t) + 12 + shiver * 1.5f, roll = lean.At(t) + shiver;
		s.Move(r.A * -r.X + r.D * dy + r.G * dz, r.B * -r.X + r.E * dy + r.H * dz, r.C * -r.X + r.F * dy + r.I * dz);
		s.Turn(tw * 0.5f, pitch, roll); s.Show = there.At(t);
		p["scrollSheet"].Show = p["scrollHigh"].Show = p["scrollLow"].Show = 1;
		p["scrollSheet"].Size(1, g / 6, 1); p["scrollHigh"].Y += g / 2 - 3; p["scrollLow"].Y += 3 - g / 2;

		if (w <= 0) return;
		r.X = r.Y = r.Z = 0; var m = r * Affine.Turn(tw * 0.5f, pitch, roll); // the axes of the rollers now
		p.Solve(); // to know where idle and torso have brought the hands
		var (bx, by, bz) = p.Where("body"); by += high.At(t); bz += ahead.At(t);
		Hold(p, "armR", "foreR", "handR", bx + m.A * Grip + m.B * g / 2, by + m.D * Grip + m.E * g / 2, bz + m.G * Grip + m.H * g / 2, w);
		Hold(p, "armL", "foreL", "handL", bx - m.A * Grip - m.B * g / 2, by - m.D * Grip - m.E * g / 2, bz - m.G * Grip - m.H * g / 2, w);
	}
	static float Late(Curve c, float t) => c.At(t - 0.06f) - c.At(t);
	/// Not every hero has every part.
	static void Loose(Poser p, string part, float pitch, float yaw) { if (p.Has(part)) p[part].Turn(yaw, pitch); }
	static void Flame(Poser p, string part, float f) { if (p.Has(part)) p[part].Size(1, 1 + f, 1); }
	/// Where the fists sit on the rollers, px from the middle.
	const float Grip = 3;
	static void Hold(Poser p, string arm, string fore, string hand, float x, float y, float z, float w) {
		var (hx, hy, hz) = p.Where(hand); p.Reach(arm, fore, hand, hx + (x - hx) * w, hy + (y - hy) * w, hz + (z - hz) * w);
	}
}
}
