// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid yogFist = new YogFistBody();
	static readonly Moves yogFistMoves = new YogFistMoves(new YogFistZap()), yogBrightMoves = new YogFistMoves(new YogFistBeam());

	static partial void Sheet_yog_fists(string key, int fx, int fy, ref CharLook l) {
		if (key != "yog_fists") return;
		Give(ref l, yogFist);
		int row = fy / 17, column = fx / 24;
		if (column < 2 || column > 4) { l.Moves = row == 4 ? yogBrightMoves : yogFistMoves; l.RestX = 0; } // 2-4: melting away
		l.Glow = row == 0 ? 0.55f : row == 4 ? 0.5f : 0;
	}
}

/// Original (FistSprite), the same for all six:
/// Idle 0 0 1 at 2 fps (1.5 s): the clenched fist stands still for a second, then for half a second it sinks by a pixel and gets tighter: the index
/// finger and the thumb duck, the gaps between the fingers shift. One slow, heavy clench. From each something rises all the time: flames, leaves, poison, rust, sparks, shadow.
/// Attack 0 for 0.33 s: the picture does not change, but the whole fist leaps 9 px up and comes down on its place (the GAME moves it: up at 0.165 s, down at 0.33 s);
/// as it lands the blow falls and the screen shakes. Only next to its victim.
/// Zap 0 5 6 at 8 fps (0.375 s): the clenched fist; then it thrusts forward and the thumb comes off the fingers; then all four fingers are thrown open, straight out to the
/// victim, the thumb lies along the top. The bolt (fire, leaves, poison, rust, shadow) leaves at the very start. From any distance each 8-12 turns; next to its victim too,
/// except bright and dark, which do it each turn from afar. The bright one sends no bolt: a ray of light stands at once between its palm and the victim and fades in about a second: a motion of its own.
sealed class YogFistMoves : Moves {
	public YogFistMoves(Motion zap) { Idle = new YogFistIdle(); Attack = new YogFistAttack(); Zap = zap; }
}

/// A giant left hand, cut off at the wrist, clenched and standing on its little finger: the original looks at its palm side, with the
/// fingers to the right. So the knuckles are in front (+z), the thumb is on top and lies across the fingers at -x, the back of the hand is at +x.
/// Rows: 0 burning, 1 soiled, 2 rotting, 3 rusted, 4 bright, 5 dark. Frames: 0 1 idle, 2-4 melting away, 5 6 casting: it thrusts
/// forward and throws its fingers open. (Its blow is frame 0, moved by the game.)
/// Parts of all: hand (everything; turns on the floor under its middle; straight axes, +z is to the victim: squash, lean and thrust with this one) > fist (the same round its own
/// middle, 8 px up: for rolling and nodding) > index1-3, middle1-3, ring1-3, little1-3 (from the knuckle to the tip. Yaw +87, +85, +116 of the three opens a finger straight
/// forwards; yaw below 0 on the first clenches it, pitch fans it up and down. The index and middle finger need the thumb out of the way first), thumb (from its root on top; pitch -50
/// lifts it off the fingers and lays it along the top, a little above 0 presses it down), wrist (the stump behind, up to about 20 degrees), charge (hidden: what it is about to cast,
/// 11 px in front, between the open fingers and the thumb).
/// Burning: flame1 flame5 (on top of the fist), flame2-4 (on the stump). Soiled: grass1-6 on top; root1-3, rootNb, rootNc: each further out. Rotting: boil1-4; arm1 arm2: the bones of
/// the arm. Rusted: plate (on the back of the hand), cuff (round the stump). Bright: ray1-7, a fan round the halo, each with its own y outwards. Dark: shadow1-4, shadowNb, shadowNc:
/// streaming from the stump, each further out.
/// The body with parts (s.Rigged) leaves out or flattens what nobody sees at rest: at most 10000 triangles, of which the burning one needs nearly all.
sealed class YogFistBody : Solid {
	/// Tall, Wide: stretched. Reach: thrust forwards. Open: of the fingers, 0 to 1. ThumbUp: off the fingers, 0 to 1. Turn: so that who stands in front sees the thumb on the fingers too. Melt: 0 to 3.
	struct Pose { public float Tall, Wide, Reach, Open, ThumbUp, Turn; public int Melt; }
	/// A slope of one in three: even steps, few triangles.
	const float Aside = 18.43f;
	static Pose PoseOf(int f) => f switch {
		1 => new Pose { Tall = 0.9375f, Wide = 1.03f, Turn = Aside },
		2 => new Pose { Tall = 0.875f, Wide = 1.05f, Turn = Aside, Melt = 1 },
		3 => new Pose { Tall = 0.75f, Wide = 1.1f, Turn = Aside, Melt = 2, ThumbUp = 0.15f },
		4 => new Pose { Tall = 0.52f, Wide = 1.16f, Turn = Aside, Melt = 3, ThumbUp = 0.3f },
		5 => new Pose { Tall = 1, Wide = 1, Reach = 4, ThumbUp = 0.6f, Turn = 12 },
		6 => new Pose { Tall = 1, Wide = 1, Reach = 6, ThumbUp = 1, Open = 1, Turn = 12 },
		_ => new Pose { Tall = 1, Wide = 1, Turn = Aside }
	};

	/// From the light to the dark: lit, half lit, shade, gap; and the two outlines, the lighter and the darker one.
	struct Inks { public Ink Hi, Mid, Low, Dark, Edge, Line; }
	static Inks InksOf(Sculptor s, int melt) {
		Ink P(int x, int y) => s.At(melt == 0 ? x : (melt + 1) * s.FrameW + x, y); // the dying frames have darker colours of their own
		return melt switch {
			1 => new Inks { Hi = P(17, 7), Mid = P(8, 11), Low = P(18, 9), Dark = P(19, 12), Edge = P(5, 4), Line = P(10, 6) },
			2 => new Inks { Hi = P(4, 10), Mid = P(15, 11), Low = P(12, 11), Dark = P(16, 13), Edge = P(4, 8), Line = P(5, 12) },
			3 => new Inks { Hi = P(5, 10), Mid = P(8, 12), Low = P(10, 14), Dark = P(13, 13), Edge = P(2, 14), Line = P(15, 12) },
			_ => new Inks { Hi = P(5, 6), Mid = P(8, 5), Low = P(10, 14), Dark = P(9, 5), Edge = P(3, 7), Line = P(9, 0) }
		};
	}

	// the fingers from the index to the little one: height, thickness, how far they stand out in front
	static readonly float[] FingerY = { 14, 10, 6, 2 }, FingerR = { 1.65f, 1.65f, 1.65f, 1.65f }, FingerZ = { 5.5f, 6.25f, 5.75f, 4.75f }, FingerX = { 3.3f, 3.8f, 3.6f, 3 };

	static float Mix(float a, float b, float t) => a + (b - a) * t;

	/// One bone of a finger: a rod with flat sides, which takes far fewer triangles than a round one. Iron ones have sharper edges.
	/// cut: without its round start, which is inside the bone before it. half: only the side that shows in a fist is rounded, the other flat and of one colour; tip: its end is rounded too.
	static void Bone(Sculptor s, bool block, float ax, float ay, float az, float bx, float by, float bz, float ra, float rb, Skin skin, bool cut = false, bool half = false, bool tip = true) {
		float dx = bx - ax, dy = by - ay, dz = bz - az, flat = (float)Math.Sqrt(dx * dx + dz * dz), l = (float)Math.Sqrt(flat * flat + dy * dy), r = Math.Max(ra, rb);
		s.Push();
		s.Move(ax, ay, az);
		s.Turn((float)(Math.Atan2(dx, dz) * 180 / Math.PI), (float)(Math.Atan2(-dy, flat) * 180 / Math.PI));
		if (half) { // only its visible half is rounded: fewer triangles
			float e = block ? 0.7f : r * 0.6f, a = r - e, d = l / 2 + r * 0.85f;
			s.Fill(0, 0, l / 2, r, r, d, (x, y, z) => {
				if (z < -l / 2) return false;
				if (x < 0) return true;
				x = Math.Max(0, x - a); y = Math.Max(0, Math.Abs(y) - a); z = tip ? Math.Max(0, Math.Abs(z) - d + e) : 0;
				return x * x + y * y + z * z <= e * e;
			}, (x, y, z) => x < 0.75f - r && Math.Abs(y) < r - 0.5f ? skin(0, r * 0.9f, -9) : skin(x, y, z));
		} else s.Box(0, 0, l / 2, r * 2, r * 2, l + r * 1.7f, cut ? (x, y, z) => z < -l / 2 ? Ink.None : skin(x, y, z) : skin, block ? 0.7f : r * 0.6f);
		s.Pop();
	}

	/// The tone for a place from 1 (looks up into the light) to -1 (underneath).
	static Ink Tone(Inks c, float v) => v > 0.2f ? c.Hi : v > -0.42f ? c.Mid : v > -0.72f ? c.Low : c.Line;
	/// A finger bone of radius r: light above, dark below. The bands must run on from bone to bone, so they depend on the height only;
	/// from: behind this place it lies in the shadow of the thumb; shade: all of it darker.
	static Skin Rounded(Inks c, float r, float shade = 0, float from = 99) => (x, y, z) => Tone(c, y / r - shade - (z > from ? 0.5f : 0));

	/// A line painted on the surface: x, y, z of each corner.
	static void Line(Sculptor s, Ink ink, float r, params float[] at) {
		s.Painting = true;
		for (int i = 0; i + 5 < at.Length; i += 3) s.Limb(at[i], at[i + 1], at[i + 2], at[i + 3], at[i + 4], at[i + 5], r, r, ink);
		s.Painting = false;
	}
	static void Stain(Sculptor s, Ink ink, float x, float y, float z, float rx, float ry, float rz) { s.Painting = true; s.Ball(x, y, z, rx, ry, rz, ink); s.Painting = false; }
	/// Something thin and bent through three places, thinner towards its end, in three links: name, nameb, namec.
	static void Curl(Sculptor s, string name, Ink root, Ink tip, float r, float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz) {
		float mid = Mix(r, 0.6f, 0.5f), hx = (bx + cx) / 2, hy = (by + cy) / 2, hz = (bz + cz) / 2;
		Part(s, name, ax, ay, az);
		s.Limb(ax, ay, az, bx, by, bz, r, mid, root);
		Part(s, name + "b", bx, by, bz);
		s.Limb(bx, by, bz, hx, hy, hz, mid, Mix(mid, 0.6f, 0.5f), tip);
		Part(s, name + "c", hx, hy, hz);
		s.Limb(hx, hy, hz, cx, cy, cz, Mix(mid, 0.6f, 0.5f), 0.6f, tip);
		Done(s, hx, hy, hz); Done(s, bx, by, bz); Done(s, ax, ay, az);
	}

	public override void Build(Sculptor s) {
		int f = s.Column, kind = s.Row;
		var p = PoseOf(f);
		var c = InksOf(s, p.Melt);
		if (kind == 4) c.Line = c.Dark; // its outline is hardly darker than its shade
		if (kind == 5) c.Low = c.Mid; // its shade is as black as its gaps, which would eat up the fingers
		if (p.Melt > 0) Puddle(s, c, p.Melt);
		s.Move(0, 0, p.Reach);
		s.Bone("hand");
		s.Move(0, 8, -1); s.Bone("fist"); s.Move(0, -8, 1);
		s.Turn(p.Turn);
		s.Move(0, 0, 1.5f);
		s.Size(p.Wide, p.Tall, p.Wide);
		void Stump(bool box, bool rest) {
			s.Move(0.5f, 8, -7.5f); s.Bone("wrist"); s.Move(-0.5f, -8, 7.5f);
			if (box) Wrist(s, c, kind == 3);
			if (rest) switch (kind) {
				case 0: BurningWrist(s, c, f); break;
				case 1: SoiledWrist(s, c); break;
				case 2: RottingWrist(s, c); break;
				case 3: RustedWrist(s, c); break;
				case 4: Bright(s, c, f); break;
				default: Dark(s, c, f); break;
			}
			s.End(); s.Move(-0.5f, -8, 7.5f);
		}
		void Extras() {
			switch (kind) {
				case 0: Burning(s, c, f); Cracks(s, c); break;
				case 1: Soiled(s, c); break;
				case 2: Rotting(s, c); break;
				case 3: Rusted(s, c); break;
			}
		}
		if (s.Rigged && kind == 0) { Burning(s, c, f); Stump(true, true); Hand(s, c, p, false, false); Cracks(s, c); }
		else if (s.Rigged) { Hand(s, c, p, kind == 3, kind == 2); Stump(true, true); Extras(); }
		else { Stump(true, false); Hand(s, c, p, kind == 3, kind == 2); Extras(); Stump(false, true); } // in a still what grows on it comes last
		Charge(s, c, kind, p.Turn);
		s.End();
		s.End();
	}

	static readonly string[] Fingers = { "index", "middle", "ring", "little" };
	/// A part that turns round (x, y, z); what follows keeps its axes and places.
	static void Part(Sculptor s, string name, float x, float y, float z, bool hidden = false) { s.Move(x, y, z); s.Bone(name, hidden); s.Move(-x, -y, -z); s.Push(); }
	static void Done(Sculptor s, float x, float y, float z) { s.Pop(); s.End(); s.Move(-x, -y, -z); }

	/// What it is about to cast.
	static void Charge(Sculptor s, Inks c, int kind, float turn) {
		Ink core = kind switch { 0 => c.Edge, 1 => c.Low, 2 => c.Edge, 3 => c.Line, 4 => c.Hi, _ => c.Dark }, rim = kind switch { 0 => c.Line, 1 => c.Mid, 2 => c.Mid, 3 => c.Mid, 4 => c.Edge, _ => c.Edge };
		Part(s, "charge", -0.5f, 8, 11, true);
		s.Move(-0.5f, 8, 11); s.Turn(-turn); s.Move(0.5f, -8, -11); // straight to the grid: few triangles
		s.Box(-0.5f, 8, 11, 4, 4, 4, core);
		if (kind == 1 || kind == 2) { s.Box(-2.5f, 9.5f, 11.5f, 3, 3, 3, rim); s.Box(1.5f, 7, 12.5f, 3, 3, 3, rim); s.Box(-1, 6, 9.5f, 3, 3, 3, rim); } // clods, bubbles
		else if (kind == 0) s.Box(-0.5f, 11, 11, 2, 3, 2, rim); // a tongue of fire on it
		else { s.Box(-0.5f, 8, 11, 1, 8, 1, rim); s.Box(-0.5f, 8, 11, 8, 1, 1, rim); s.Box(-0.5f, 8, 11, 1, 1, 8, rim); }
		Done(s, -0.5f, 8, 11);
	}

	static void Puddle(Sculptor s, Inks c, int melt) {
		float r = 8 + melt * 1.3f, h = 1 + melt * 1.3f;
		s.Drum(0, 0.5f, -0.5f, 1, r, r - 0.7f, c.Dark, 1.1f);
		s.Ball(0, 0, -0.5f, r - 1.2f, h, r * 1.1f - 1.2f, (x, y, z) => y > h * 0.55f ? c.Mid : c.Low);
	}

	static void Wrist(Sculptor s, Inks c, bool iron) {
		float end = s.Rigged ? 1.5f : 99; // inside the palm, flat
		// ---- the wrist, cut off: a rim and a dark inside. It lies in the shadow of the hand
		s.Box(0.5f, 8, -9.5f, 7, 9, 5, (x, y, z) => z > end ? Ink.None : z < -2 && Math.Abs(x) < 2.6f && Math.Abs(y) < 3.5f ? c.Dark : z < -1.5f || z > 0.2f ? c.Line : y > 2 ? c.Mid : y > -2 ? c.Low : c.Line, iron ? 1 : 2.4f);
	}

	static void Hand(Sculptor s, Inks c, Pose p, bool iron, bool rotten) {
		// ---- the palm with the two pads that the original shows, and the back of the hand
		s.Box(0.5f, 8, -2.5f, 8.5f, 14.5f, 12.5f, (x, y, z) => x < -2 && y < 4 ? y > 0 ? c.Mid : y > -5 ? c.Low : c.Line : Tone(c, (y + 1.5f) / 7.5f), iron ? 1.5f : 3.4f);
		s.Box(-2.8f, 11, -4.4f, 6, 8, 8, (x, y, z) => Tone(c, y / 4 + 0.2f - (z > 2.5f ? 0.4f : 0)), 2.6f);
		s.Box(-2.8f, 3.9f, -4, 5.4f, 6.4f, 8.5f, (x, y, z) => Tone(c, y / 3.2f + 0.05f - (z > 2.5f ? 0.4f : 0)), 2.3f);
		Line(s, c.Line, 0.7f, -5, 7.1f, -7.5f, -5, 7.1f, -2.5f); // the crease between them
		// ---- what is dark between the fingers
		float u = p.ThumbUp, jx = -4.6f, jy = 14.3f, jz = -2.2f, ex = Mix(-7.2f, -5, u), ey = Mix(9.4f, 15.2f, u), ez = Mix(4, 5, u);
		// a line beside the thumb, on each part that it crosses
		void Beside() { s.Painting = true; Bone(s, iron, jx + 0.9f, jy - 2, jz + 1.6f, ex + 1.5f, ey, ez + 0.6f, 2, 1.9f, (x, y, z) => !s.Rigged || x > 0.2f ? c.Line : Ink.None); s.Painting = false; }
		if (p.Open < 0.5f) {
			if (s.Rigged) { s.Push(); s.Turn(-p.Turn); s.Box(1.25f, 7.3f, 3, 6.5f, 11.5f, 3, c.Dark); s.Pop(); } // straight to the grid again
			else s.Box(0, 7.3f, 3.4f, 7.6f, 11.5f, 3.6f, c.Dark);
			s.Box(-3, 7.3f, 1.8f, 3.2f, 11.5f, 5.6f, c.Dark);
		} else s.Box(0.5f, 8, 3, 7.5f, 13, 3.5f, (x, y, z) => z > 0.5f ? c.Low : c.Mid, 1.7f);
		Beside();
		// ---- the fingers: from the knuckle across the front, back along the palm, and with the tip into it
		for (int i = 0; i < 4; i++) {
			float y = FingerY[i], r = FingerR[i], z = FingerZ[i], o = p.Open, fan = (1.5f - i) * 0.35f * o, rot = rotten && i == 2 ? 0.45f : 0;
			float kx = Mix(FingerX[i], 1.2f, o * 0.7f), ax = Mix(-FingerX[i], 1, o), az = Mix(z, z + 3.5f, o), bx = Mix(-4, 0.4f, o), bz = Mix(0.5f, z + 7, o), tx = Mix(-2, -0.6f, o), tz = Mix(-0.5f, z + 9.5f, o);
			float under = i < 2 && p.ThumbUp < 0.5f ? i == 0 ? 0.3f : 1.5f : 99; // the thumb throws its shadow on two of them
			string name = Fingers[i];
			void Spot() { Beside(); if (rotten && i == 0) Stain(s, c.Mid, 2.5f, 14, 7, 2.6f, 2, 2); } // gone green
			Part(s, name + "1", kx, y, z - 0.3f);
			Bone(s, iron, kx, y, z - 0.3f, ax, y + fan, az, r, r, Rounded(c, r, rot), s.Rigged, s.Rigged && rot == 0);
			Spot();
			Part(s, name + "2", ax, y + fan, az);
			if (rotten && i == 2) { // the flesh is gone here
				s.Limb(ax, y + fan, az - 1.2f, bx, y + fan * 2, bz, 1, 0.8f, c.Hi);
				s.Ball(bx, y + fan * 2, bz, 1.3f, c.Hi);
			} else Bone(s, iron, ax, y + fan, az, bx, y + fan * 2, bz, r, r, Rounded(c, r, 0, under), s.Rigged, s.Rigged, false);
			Spot();
			Part(s, name + "3", bx, y + fan * 2, bz);
			if (s.Rigged && !(rotten && i == 2)) { // at rest it is inside the palm: straight to the grid, which saves many triangles
				s.Push(); s.Move(bx, y, bz); s.Turn(-p.Turn); s.Box(1.3f, 0, 0, 3.4f, r * 1.8f, r * 1.8f, Rounded(c, r * 0.9f, rot)); s.Pop();
			} else { Bone(s, iron, bx, y + fan * 2, bz, tx, y + fan * 2.5f, tz, r, r * 0.85f, Rounded(c, r, rot)); Spot(); }
			Done(s, bx, y + fan * 2, bz); Done(s, ax, y + fan, az); Done(s, kx, y, z - 0.3f);
			// the knuckle, with a dark fold to the next, and the tendon behind it
			Skin knuckle = (x, q, w) => Tone(c, q / r - rot);
			if (s.Rigged) { // the same, but flat where it is inside the finger and the palm
				float e = iron ? 0.8f : 1, kx2 = iron ? 3.4f : FingerX[i] - 0.2f, hw = iron ? 2 : 2.25f, kz = iron ? z - 1.5f : z - 1.3f, hd = iron ? 2 : 2.5f;
				s.Fill(kx2, y, kz, hw, r, hd, (x, q, w) => {
					if (x < -1 || w + kz < 2) return false;
					x = Math.Max(0, x - hw + e); q = Math.Max(0, Math.Abs(q) - r + e); w = Math.Max(0, w - hd + e);
					return x * x + q * q + w * w <= e * e;
				}, knuckle);
			} else
			if (iron) s.Box(3.4f, y, z - 1.5f, 4, r * 2, 4, knuckle, 0.8f); else s.Box(FingerX[i] - 0.2f, y, z - 1.3f, 4.5f, r * 2, 5, knuckle, 1);
			if (i < 3) Line(s, c.Line, 0.6f, 4.8f, y - 1.9f, 1.5f, 4.8f, 8 + (y - 2 - 8) * 0.6f, -2.5f);
		}
		// ---- the thumb: up from the wrist, then down across the fingers
		Beside();
		Skin flesh = (x, y, z) => Tone(c, y / 2.05f + 0.2f - (x > 0.9f ? 0.9f : z > 6.5f ? 0.5f : 0)), shadow = (x, y, z) => s.Rigged && y > 0.4f ? Ink.None : c.Dark;
		Bone(s, iron, -3.5f, 9, -5.8f, jx, jy, jz, 2.5f, 2.2f, (x, y, z) => z > 1.5f && x < 0.9f ? c.Hi : c.Mid);
		Beside();
		if (rotten) Stain(s, c.Mid, -6, 12, -5, 2, 2, 2);
		Part(s, "thumb", jx, jy, jz);
		Bone(s, iron, jx + 0.6f, jy - 1.6f, jz + 0.2f, ex + 0.8f, ey - 1.3f, ez - 0.9f, 1.9f, 1.7f, shadow, s.Rigged); // its shadow sets it off from the fingers
		Beside();
		Bone(s, iron, jx, jy, jz, ex, ey, ez, 2.05f, 1.75f, flesh, s.Rigged);
		if (!iron) s.Ball(ex - 1.1f, ey, ez + 0.5f, 0.9f, 1.2f, 1.3f, s.Row == 4 ? c.Low : c.Edge); // its nail
		Done(s, jx, jy, jz);
	}

	// ------------------------------------------------------------------ what each is made of

	/// A tongue of fire: broad below, its tip blown to (bx, bz).
	static void Flame(Sculptor s, string name, Inks c, float x, float y, float z, float h, float r, float bx, float bz, float sunk = 0) { // sunk: what is below this height is inside the hand
		Part(s, name, x, y, z);
		float w = r * 1.1f + Math.Max(Math.Abs(bx), Math.Abs(bz)) + 0.6f;
		s.Fill(x, y + h / 2, z, w, h / 2, w, (a, b, d) => {
			float t = b / h + 0.5f; if (s.Rigged && y + h / 2 + b < sunk) return false;
			float k = r * (1 - t) * (1 + 1.5f * t) + 0.3f, q = t * t, wave = 0.9f * Sculptor.Sin(t * 300);
			a -= bx * q + wave; d -= bz * q;
			return a * a + d * d <= k * k;
		}, (a, b, d) => { // yellow tongues lick up into the red
			float up = b / h + 0.5f, lick = Math.Abs(a - bx * up * up) < r * 0.4f || Math.Abs(d - bz * up * up) < r * 0.4f ? 0.22f : 0;
			return up < 0.35f + lick ? c.Edge : c.Line;
		});
		Done(s, x, y, z);
	}

	static void Burning(Sculptor s, Inks c, int f) {
		bool even = f % 2 == 0;
		float k = even ? 1 : 0.75f, n = even ? 0.75f : 1; // they flicker
		Flame(s, "flame1", c, 1.5f, 14, -4, 8 * k, 2.4f, 1, -1.5f, 14.4f);
		Flame(s, "flame5", c, 3, 14.5f, 1.5f, 4.5f * n, 1.6f, 0.5f, -1, 15);
	}

	static void Cracks(Sculptor s, Inks c) { // glowing, in the back of the hand
		Line(s, c.Line, 0.6f, 5, 13, -6, 5, 10, -4, 5, 7, -5, 5, 4, -2.5f);
		Line(s, c.Line, 0.6f, 5, 10, -4, 5, 10.5f, -1);
	}
	static void BurningWrist(Sculptor s, Inks c, int f) {
		bool even = f % 2 == 0;
		float k = even ? 1 : 0.75f, n = even ? 0.75f : 1; // they flicker
		Flame(s, "flame2", c, -1.5f, 12.5f, -8, 8 * n, 2.3f, -1, -1.5f);
		Flame(s, "flame3", c, 2.4f, 10, -10, 8 * n, 2.2f, 1, -2);
		Flame(s, "flame4", c, -1, 4.5f, -11, 8 * k, 2.3f, -1, -2);
	}

	static void Soiled(Sculptor s, Inks c) {
		// clods and stones in it
		s.Ball(4.4f, 11, -5, 1.6f, 2.2f, 2.6f, c.Mid); s.Ball(4.5f, 4, -3, 1.5f, 1.8f, 2.4f, c.Mid); s.Ball(4.9f, 7.5f, -1.5f, 1, 1.1f, 1.3f, c.Edge);
		s.Ball(-1.5f, 14.6f, 1.5f, 1.8f, 1.2f, 2, c.Mid); s.Ball(-5.3f, 3.5f, -6, 1, 1.1f, 1.3f, c.Edge);
		s.Ball(4, 0.5f, -5, 2.5f, 1.5f, 3, c.Low); s.Ball(-3.5f, 0.5f, -3, 2.6f, 1.3f, 3.5f, c.Low); s.Ball(0, 0.4f, 4.5f, 4.5f, 1, 3, c.Low);
		// moss and grass on top
		s.Ball(1.5f, 15, -4, 3.4f, 1.1f, 3.8f, c.Low);
		for (int i = 0; i < 6; i++) {
			float a = i * 60, x = 1.5f + 1.9f * Sculptor.Sin(a), z = -4 + 2.2f * Sculptor.Cos(a);
			Part(s, "grass" + (i + 1), x, 15, z);
			s.Limb(x, 15, z, x + 1.2f * Sculptor.Sin(a), 17.5f + i % 3 * 0.8f, z + 1.2f * Sculptor.Cos(a), 0.8f, 0.6f, i % 2 == 0 ? c.Low : c.Mid);
			Done(s, x, 15, z);
		}
	}
	static void SoiledWrist(Sculptor s, Inks c) {
		// torn off roots
		Curl(s, "root1", c.Line, c.Edge, 1.2f, 1.5f, 10, -11, 2, 11, -14, 3.5f, 9, -16);
		Curl(s, "root2", c.Line, c.Edge, 1.1f, -1.5f, 8, -11, -2.5f, 7, -14, -2, 4, -15.5f);
		Curl(s, "root3", c.Line, c.Edge, 1.1f, 1.5f, 6, -11, 2.5f, 4, -13.5f, 2, 1, -14);
	}

	static void Rotting(Sculptor s, Inks c) {
		// patches gone green
		Stain(s, c.Mid, 5, 11, -5, 1.5f, 3, 3.5f); Stain(s, c.Low, 5, 11, -5.5f, 1.5f, 1.6f, 2);
		Stain(s, c.Mid, 1, 15.5f, -1, 3, 1.5f, 3.5f); Stain(s, c.Mid, -6, 12, -5, 2, 2, 2); Stain(s, c.Mid, 2.5f, 14, 7, 2.6f, 2, 2);
		// a hole in the back of the hand with the bones showing
		s.Carving = true; s.Ball(5.4f, 5.5f, -3, 1.8f, 3, 3.8f, c.Dark); s.Carving = false;
		Stain(s, c.Dark, 4.6f, 5.5f, -3, 2.4f, 3.4f, 4.2f);
		s.Limb(4, 6.8f, -6, 4, 6.8f, 0, 0.8f, 0.8f, c.Hi); s.Limb(4, 4.3f, -5.5f, 4, 4.3f, 0, 0.8f, 0.8f, c.Hi);
		// boils
		Boil(s, "boil1", 4.9f, 13, -1.5f, 1.3f, 1.3f, c.Edge); Boil(s, "boil2", -5.6f, 4.2f, -5, 1.2f, 1.2f, c.Edge); Boil(s, "boil3", 3, 15.2f, -5, 1.4f, 1.2f, c.Edge); Boil(s, "boil4", -1, 15.2f, 2, 1.1f, 1.1f, c.Edge);
	}
	static void Boil(Sculptor s, string name, float x, float y, float z, float r, float h, Ink ink) { Part(s, name, x, y, z); s.Ball(x, y, z, r, h, r, ink); Done(s, x, y, z); }
	static void RottingWrist(Sculptor s, Inks c) {
		// the two bones of the arm
		Part(s, "arm1", 2, 10, -10); s.Limb(2, 10, -10, 2, 10.5f, -14, 1.3f, 1.2f, c.Hi); s.Ball(2, 10.5f, -14, 1.7f, c.Hi); Done(s, 2, 10, -10);
		Part(s, "arm2", -1, 5.8f, -10); s.Limb(-1, 5.8f, -10, -1, 5.5f, -13, 1.2f, 1.1f, c.Hi); s.Ball(-1, 5.5f, -13, 1.5f, c.Hi); Done(s, -1, 5.8f, -10);
	}

	static void Rusted(Sculptor s, Inks c) {
		// the plate on the back of the hand, with rivets
		Part(s, "plate", 4.4f, 8, -3.5f);
		s.Box(4.7f, 8, -3.5f, 1.6f, 11, 7, (x, y, z) => Math.Abs(y) > 4.9f || Math.Abs(z) > 2.9f ? c.Low : c.Mid, 0.5f);
		for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) s.Ball(5.5f, 8 + a * 3.8f, -3.5f + b * 2, 0.8f, c.Hi);
		Stain(s, c.Line, 5.6f, 11, -5.5f, 1, 1.6f, 1.4f); Stain(s, c.Line, 5.6f, 5, -1.5f, 1, 1.2f, 1.6f); // eaten by rust
		Done(s, 4.4f, 8, -3.5f);
		Stain(s, c.Line, 5.6f, 11, -5.5f, 1, 1.6f, 1.4f); Stain(s, c.Line, 5.6f, 5, -1.5f, 1, 1.2f, 1.6f); Stain(s, c.Low, 1.5f, 15.3f, -3, 2.4f, 1, 2);
	}
	static void RustedWrist(Sculptor s, Inks c) {
		// a cuff with a hollow in it
		void Hollow() { s.Carving = true; s.Box(0.5f, 8, -12, 6.5f, 9, 2.5f, c.Dark); s.Carving = false; Stain(s, c.Dark, 0.5f, 8, -11, 3.4f, 4.7f, 1.2f); }
		Hollow();
		Part(s, "cuff", 0.5f, 8, -10.5f);
		s.Box(0.5f, 8, -10.5f, 9.5f, 12, 3.5f, (x, y, z) => Math.Abs(z) > 1.2f ? c.Line : y > -3 ? c.Mid : c.Low, 1);
		Hollow();
		for (int a = -1; a <= 1; a++) { s.Ball(5.2f, 8 + a * 4, -10.5f, 0.8f, c.Hi); s.Ball(-4.2f, 8 + a * 4, -10.5f, 0.8f, c.Hi); }
		Done(s, 0.5f, 8, -10.5f);
	}

	static void Bright(Sculptor s, Inks c, int f) {
		// a burst of light behind it
		for (int i = 0; i < 7; i++) {
			float a = i * 45 - 135, l = (i + f & 1) == 0 ? 10.5f : 8.5f;
			s.Push();
			s.Move(0.5f, 8, -10.5f);
			s.Turn(0, 0, a);
			s.Bone("ray" + (i + 1));
			s.Fill(0, l / 2, 0, 1.3f, l / 2, 1.3f, (p, q, z) => { float k = 1.3f * (0.5f - q / l) + 0.3f; return Math.Abs(p) <= k && Math.Abs(z) <= k; }, (p, q, z) => q > l * 0.15f ? c.Hi : c.Edge);
			s.End();
			s.Pop();
		}
		Part(s, "halo", 0.5f, 8, -11); s.Ball(0.5f, 8, -11.5f, 3, 3.8f, 2, (x, y, z) => s.Rigged && z > 0.6f ? Ink.None : c.Hi); Done(s, 0.5f, 8, -11);
	}

	static void Dark(Sculptor s, Inks c, int f) {
		// shadow streaming from it
		float w = f % 2 == 0 ? 1 : -1;
		Curl(s, "shadow1", c.Mid, c.Edge, 2.1f, 1, 12, -9, 2, 15 + w * 0.5f, -12, 1, 20, -12.5f);
		Curl(s, "shadow2", c.Mid, c.Edge, 2, 2, 8, -10.5f, 4.5f + w * 0.5f, 9, -14, 6, 14, -14.5f);
		Curl(s, "shadow3", c.Mid, c.Edge, 2, -1.5f, 8, -10.5f, -4.5f - w * 0.5f, 8.5f, -13.5f, -5.5f, 14, -14.5f);
		Curl(s, "shadow4", c.Mid, c.Edge, 1.8f, 0.5f, 4.5f, -10.5f, 0.5f + w * 0.5f, 3, -14.5f, 0, 7, -17);
	}
}
}
