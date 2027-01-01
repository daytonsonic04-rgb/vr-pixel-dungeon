// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid bat = new BatBody();
	static readonly Moves batMoves = new BatMoves();

	static partial void Sheet_bat(string key, int fx, int fy, ref CharLook l) {
		if (key != "bat") return;
		Give(ref l, bat);
		if (fx < 4 * 15) { l.Moves = batMoves; l.RestX = 0; } // not while it dies
	}
}

/// Original (BatSprite, frames of 15 x 15 px; Bat: flies, bites only what is next to it, and drinks itself healthy with it; it has no other attack):
/// Idle 0 1 at 8 fps: it never stops flapping, 4 beats a second. 0: both wings up in a V, tips outwards; 1: wings folded down like an
/// umbrella, and the body 1 px higher, lifted by the beat.
/// Attack 2 3 0 1 at 12 fps, the bite counts at the end (0.33 s): 2: wings thrown up high and steep, a small red mouth opens, body low; 3: wings
/// beaten down as far as they go, tips pointing at the floor, body 1 px higher, the red mouth torn wide open; 0 1: one more beat of the idle.
/// Running is the idle's flapping at 12 fps.
sealed class BatMoves : Moves {
	public BatMoves() { Idle = new BatIdle(); Attack = new BatAttack(); }
}

/// A vampire bat that hovers upright: a round furry head and body, big ears with dark red insides, red eyes, and two wings of skin, each
/// stretched between an arm, three long fingers and the hip.
/// Frames: 0 wings up, 1 wings down, 2 wings high, 3 wings beaten far down (2 3 is the bite), 4 tumbling, 5 and 6 lying on the floor.
/// Parts, at rest in frame 0 (wings up). The left ones are mirrored: the SAME numbers on R and L move both wings alike.
///   bat      the whole animal, pivot in its middle: hovering, lunging, bowing. Holds the belly.
///   chest    the mane with the shoulders, pivot at the waist; carries wings and head: breathing, curling.
///   head     pivot at the neck: skull, muzzle, eyes. earR earL: from their roots. lids (hidden): closed eyes.
///   jaw      (hidden) chin with the red mouth on it: Show = 1 and Pitch 0 (shut) to 40 with Y -0.8 (torn open). fangs (hidden): two teeth under the muzzle.
///   footR footL   the tucked feet with claws. tail: the short tail.
///   armR     the wing from the shoulder, with the skin down to the hip. Roll > 0 lowers it, < 0 raises it; Yaw < 0 swings it forwards, > 0 back; Pitch twists it.
///   foreR    the forearm and thumb from the elbow; all that follows hangs on it. Roll -12 at most, or the skin leaves the hip (armR: -25).
///   handR    from the wrist: first and second finger with their skin. Roll > 0 folds it down.
///   tipR     the outer half of the first finger: comes late in every beat.
///   fingerR  from the wrist: third finger with the skin towards the hip. Turn it HALF as far as handR, so that the skin folds like a fan.
///   Wings of the other frames, to add to the rest: 1: armR Roll 8 Yaw -16, handR Roll 78, fingerR 39. 2: armR -20 Yaw 17, handR -4, fingerR -2.
///   3: armR 30 Yaw -46, handR 80, fingerR 40.
sealed class BatBody : Solid {
	struct Pose {
		/// Degrees above level: the arm, and the hand with its fingers.
		public float Arm, Hand;
		/// Wings swung forwards, degrees.
		public float Sweep;
		/// The whole bat: up, forwards, bow, lean. Gape: how far the jaw is open, px.
		public float Up, Ahead, Bow, Lean, Gape;
		/// 1 = awake, smaller = flattened on the floor
		public float Flat;
	}

	static Pose At(int frame) {
		switch (frame) {
			case 0: return new Pose { Arm = 38, Hand = 48, Sweep = -8, Flat = 1 };
			case 1: return new Pose { Arm = 30, Hand = -38, Sweep = 8, Up = 1, Flat = 1 };
			case 2: return new Pose { Arm = 58, Hand = 72, Sweep = -25, Up = 0.5f, Ahead = -1, Bow = -14, Gape = 1.2f, Flat = 1 };
			case 3: return new Pose { Arm = 8, Hand = -62, Sweep = 38, Up = 0.5f, Ahead = 5, Bow = 24, Gape = 1.8f, Flat = 1 };
			case 4: return new Pose { Arm = 50, Hand = 20, Sweep = -20, Up = 1, Bow = -40, Lean = 35, Gape = 1, Flat = 1 };
			case 5: return new Pose { Arm = 12, Hand = -12, Sweep = 12, Bow = 80, Flat = 0.9f };
			default: return new Pose { Arm = 2, Hand = -4, Sweep = 18, Bow = 90, Flat = 0.6f };
		}
	}

	struct P {
		public float X, Y, Z;
		public P(float x, float y, float z) { X = x; Y = y; Z = z; }
		public static P operator +(P a, P b) => new P(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
		public static P operator -(P a, P b) => new P(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
		public static P operator *(P a, float f) => new P(a.X * f, a.Y * f, a.Z * f);
		public static float Dot(P a, P b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
		/// Raised by so many degrees, then swung forwards.
		public P Turned(float raise, float sweep) {
			float c = Sculptor.Cos(raise), s = Sculptor.Sin(raise), x = X * c - Y * s, y = X * s + Y * c;
			c = Sculptor.Cos(sweep); s = Sculptor.Sin(sweep);
			return new P(x * c - Z * s, y, x * s + Z * c);
		}
	}

	public override void Build(Sculptor s) {
		int f = s.Column;
		var p = At(f);
		bool dead = f >= 5;
		Ink fur = s.At(5, 6), tip = s.At(0, 2), skin = s.At(3, 6), eye = s.At(7, 5);
		Ink mouth = new Ink(s.BaseX + 2 * s.FrameW + 8, s.BaseY + 7); // only the biting frames show it

		if (dead) { // on its belly, wings spread over the floor
			s.Size(1, p.Flat, 1);
			s.Move(0, 2.2f, -7.5f);
			s.Turn(0, p.Bow);
			s.Move(0, -0.5f, 0);
			s.Move(0, -5, 0);
		} else {
			s.Move(0, p.Up + 7.5f, p.Ahead);
			s.Turn(0, p.Bow, p.Lean);
			s.Move(0, -7.5f, 0);
		}

		Part(s, "bat", 0, 7.5f, 0);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			// a foot with two claws, tucked up
			Part(s, side > 0 ? "footR" : "footL", 1.1f, 5.8f, 0);
			s.Limb(1.1f, 5.8f, 0, 1.3f, 5, 0.9f, 0.9f, 0.7f, fur);
			s.Box(0.75f, 4.5f, 1.25f, 0.5f, 1, 1, tip); s.Box(1.75f, 4.5f, 1.25f, 0.5f, 1, 1, tip);
			Done(s);
			s.Pop();
		}
		s.Ball(0, 7.4f, -0.2f, 2.5f, 2.8f, 2.2f, fur);
		Part(s, "tail", 0, 5.6f, -1);
		s.Limb(0, 5.6f, -1, 0, 4.2f, -2, 0.9f, 0.6f, skin);
		Done(s);
		Tufts(s, tip);

		Part(s, "chest", 0, 7.2f, -0.2f);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			Wing(s, p, side > 0 ? "R" : "L", tip, skin);
			s.Pop();
		}
		// for the still frames, where all is one piece: belly and tail cover the edge of the skin
		s.Painting = true; s.Ball(0, 7.4f, -0.2f, 2.5f, 2.8f, 2.2f, fur); s.Limb(0, 5.6f, -1, 0, 4.2f, -2, 0.9f, 0.6f, skin); s.Painting = false;
		Mane(s, fur);
		Tufts(s, tip);
		Head(s, p, dead, fur, tip, skin, eye, mouth);
		Done(s);
		Done(s);
	}

	/// Begins a part that turns round this place, until Done; what follows is still measured from the same origin.
	static void Part(Sculptor s, string name, float x, float y, float z, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Bone(name, hidden); s.Move(-x, -y, -z);
	}
	static void Part(Sculptor s, string name, P at) => Part(s, name, at.X, at.Y, at.Z);
	static void Done(Sculptor s) { s.End(); s.Pop(); }

	static void Mane(Sculptor s, Ink fur) {
		// a shaggy mane all round the shoulders: it ends in points
		s.Ball(0, 8.8f, 0, 2.9f, 2.1f, 2.6f, (x, y, z) => {
			float a = (float)(Math.Atan2(x, z) * 4 / Math.PI), d = Math.Abs(a - (float)Math.Round(a)) * 2; // 0 at a point, 1 between two
			return y < -1.8f + d * 2 ? Ink.None : fur;
		});
	}

	/// In two parts, belly and mane, which both show some of it.
	static void Tufts(Sculptor s, Ink tip) {
		// tufts that catch the light: a bib on the chest, two rows of locks down the back
		s.Name('t', tip);
		s.Draw(Face.Front, "tttttttt/tttttttt/.tttttt./.t.tt.t./...tt...", -2, 8.8f, 0.5f);
		s.Draw(Face.Back, "tttttttttt/.tt.tt.tt./.t..tt..t./........../..tttttt../..tt..tt../..t....t..", -2.5f, 9.3f, 0.5f);
	}

	static void Head(Sculptor s, Pose p, bool dead, Ink fur, Ink tip, Ink skin, Ink eye, Ink mouth) {
		Part(s, "head", 0, 9.2f, 0.1f);
		s.Push();
		s.Move(0, 10.6f, 0.6f);
		if (p.Bow > 0) s.Turn(0, -p.Bow * (dead ? 0.35f : 0.7f)); // it looks where it goes
		s.Ball(0, 0, 0, 2.7f, 2.4f, 2.4f, fur);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			// ear: a tall pointed shell, hollow in front
			s.Push();
			s.Move(1.5f, 1.3f, -0.2f);
			s.Turn(12, 0, 16);
			s.Bone(side > 0 ? "earR" : "earL");
			s.Fill(0, 2, 0, 1.5f, 2.3f, 1, (x, y, z) => { float w = Ear(y); return Math.Abs(x) <= w && z * z <= 0.85f; },
				(x, y, z) => z > 0.2f && Math.Abs(x) < Ear(y) - 0.5f ? skin : tip);
			s.End();
			s.Pop();
			s.Pop();
		}
		// muzzle with a turned up nose, and the jaw
		s.Ball(0, -0.8f, 2.1f, 1.3f, 0.9f, 1.2f, tip);
		s.Box(0, -0.4f, 3.2f, 1, 0.5f, 0.6f, skin);
		float g = p.Gape;
		if (g > 0) {
			s.Box(0, -1.2f - g / 2, 1.9f, 2, g + 0.5f, 1.6f, mouth);
			s.Ball(0, -1.6f - g, 1.7f, 1.3f, 0.6f, 1.3f, tip);
			for (int side = -1; side <= 1; side += 2) s.Box(side * 0.75f, -2, 2.9f, 0.5f, 1.1f, 0.8f, fur); // fangs
		}
		if (!dead) { s.Name('e', eye); s.Draw(Face.Front, "e....e/ee..ee", -1.5f, 1.25f, 0.5f); }

		// what only the motions show
		Part(s, "jaw", 0, -0.9f, 0.9f, true); // built shut; the red stands on it inside the head and comes out when it opens
		s.Box(0, -0.5f, 2, 2, 1.9f, 1.9f, mouth);
		s.Ball(0, -1.6f, 1.8f, 1.3f, 0.6f, 1.3f, tip);
		Done(s);
		Part(s, "fangs", 0, -1, 2.8f, true);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 0.75f, -1.5f, 3, 0.5f, 1, 0.5f, fur);
		Done(s);
		Part(s, "lids", 0, 0.75f, 1.5f, true);
		s.Ball(0, 0, 0, 3.1f, 2.8f, 2.8f, (x, y, z) => y > 0.1f && y < 1.4f && Math.Abs(x) < 1.7f && z > 1.5f ? fur : Ink.None);
		Done(s);
		s.Pop();
		Done(s);
	}
	static float Ear(float y) => y < -0.8f ? 1.4f : 1.4f * (2.3f - y) / 3.1f + 0.15f;

	static void Wing(Sculptor s, Pose p, string side, Ink bone, Ink skin) {
		P shoulder = new P(1.8f, 8.9f, -0.6f), hip = new P(1.3f, 5.4f, -1.2f);
		P elbow = shoulder + new P(2, -0.7f, -0.6f).Turned(p.Arm, p.Sweep), wrist = shoulder + new P(4, 0.6f, 0.4f).Turned(p.Arm, p.Sweep);
		P one = wrist + new P(5, -0.2f, -0.8f).Turned(p.Hand, p.Sweep), two = wrist + new P(3.6f, -4.4f, -2).Turned(p.Hand, p.Sweep),
			three = wrist + new P(0.4f, -5.8f, -2.4f).Turned((p.Arm + p.Hand) / 2, p.Sweep), half = wrist + (one - wrist) * 0.5f;
		// bones come after all skins, so that they lie on top in the still frames too
		Part(s, "arm" + side, shoulder);
		Skinned(s, wrist, hip, shoulder, 0, skin);
		Part(s, "fore" + side, elbow);

		// the skin between the second and the third finger is there twice, in the hand and in the third finger, so that no gap opens when the fan spreads
		Part(s, "finger" + side, wrist);
		Skinned(s, wrist, two, three, 0.22f, skin);
		Skinned(s, wrist, three, hip, 0.25f, skin);
		Ridge(s, wrist, three, bone);
		s.Ball(three.X, three.Y, three.Z, 0.6f, bone);
		Done(s);

		Part(s, "hand" + side, wrist);
		Skinned(s, wrist, one, two, 0.22f, skin, -1, 0.65f);
		Skinned(s, wrist, two, three, 0.22f, skin);
		Part(s, "tip" + side, half);
		Skinned(s, wrist, one, two, 0.22f, skin, 0.42f, 2);
		Bone(s, half, one, 0.57f, 0.5f, bone);
		Done(s);
		Bone(s, wrist, half, 0.65f, 0.57f, bone);
		Ridge(s, wrist, two, bone); Ridge(s, wrist, three, bone);
		s.Ball(two.X, two.Y, two.Z, 0.6f, bone);
		Done(s);

		Bone(s, elbow, wrist, 0.7f, 0.7f, bone);
		Bone(s, wrist, wrist + new P(0.1f, 1.2f, 0.7f), 0.55f, 0.4f, bone); // the thumb
		Done(s);
		Bone(s, shoulder, elbow, 0.9f, 0.7f, bone);
		Done(s);
	}

	/// The other fingers are ridges in the skin.
	static void Ridge(Sculptor s, P a, P b, Ink ink) {
		s.Painting = true; Bone(s, a, b, 0.5f, 0.5f, ink); s.Painting = false;
	}

	static void Bone(Sculptor s, P a, P b, float ra, float rb, Ink ink) => s.Limb(a.X, a.Y, a.Z, b.X, b.Y, b.Z, ra, rb, ink);

	/// Skin stretched between a-b and a-c; the free edge b-c curves in by this part of its distance from a.
	/// from, to: only this stretch of it, measured along a-b: 0 at a, 1 at b.
	static void Skinned(Sculptor s, P a, P b, P c, float hollow, Ink ink, float from = -1, float to = 2) {
		const float Half = 0.45f; // just thick enough to have no holes at any slant
		P u = b - a, v = c - a, n = new P(u.Y * v.Z - u.Z * v.Y, u.Z * v.X - u.X * v.Z, u.X * v.Y - u.Y * v.X);
		float l = (float)Math.Sqrt(P.Dot(n, n));
		if (l < 0.1f) return;
		n = n * (1 / l);
		float uu = P.Dot(u, u), uv = P.Dot(u, v), vv = P.Dot(v, v), d = uu * vv - uv * uv;
		float x0 = Math.Min(a.X, Math.Min(b.X, c.X)), x1 = Math.Max(a.X, Math.Max(b.X, c.X)), y0 = Math.Min(a.Y, Math.Min(b.Y, c.Y)),
			y1 = Math.Max(a.Y, Math.Max(b.Y, c.Y)), z0 = Math.Min(a.Z, Math.Min(b.Z, c.Z)), z1 = Math.Max(a.Z, Math.Max(b.Z, c.Z));
		P mid = new P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
		s.Fill(mid.X, mid.Y, mid.Z, (x1 - x0) / 2 + Half, (y1 - y0) / 2 + Half, (z1 - z0) / 2 + Half, (x, y, z) => {
			P q = new P(x, y, z) + mid - a;
			if (Math.Abs(P.Dot(q, n)) > Half) return false;
			float qu = P.Dot(q, u), qv = P.Dot(q, v), i = (vv * qu - uv * qv) / d, j = (uu * qv - uv * qu) / d, r = i + j;
			if (i < -0.02f || j < -0.02f || i < from || i > to) return false;
			return r < 0.01f || r <= 1 - hollow * 4 * i * j / (r * r);
		}, (x, y, z) => ink);
	}
}
}
