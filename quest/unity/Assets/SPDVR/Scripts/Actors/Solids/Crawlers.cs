// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid crab = new CrabBody();
	static readonly Moves crabMoves = new CrabMoves(new CrabIdle(), new CrabAttack()), hermitCrabMoves = new CrabMoves(new HermitCrabIdle(), new HermitCrabAttack()),
		greatCrabMoves = new CrabMoves(new GreatCrabIdle(), new GreatCrabAttack());

	static partial void Crawlers(string key, int fx, int fy, ref CharLook l) {
		if (key != "crab") return;
		Give(ref l, crab);
		if (fx >= 10 * 16) return; // dying: picture by picture
		l.Moves = fy < 16 ? crabMoves : fy < 32 ? hermitCrabMoves : greatCrabMoves; l.RestX = 0;
	}
}

/// Original (CrabSprite, HermitCrabSprite, GreatCrabSprite: the same pictures and speeds for all three, only running differs):
/// Idle 0 1 0 2 at 5 fps (0.8 s): stands high, then the body sinks by a pixel and slides to one side, rises, sinks and slides to the other side. The feet stay, so the
/// legs of one side fold and those of the other stretch. The claws stay up and ride along.
/// Attack 7 8 9 at 12 fps, the blow lands at the end (0.25 s): 7 the body sinks and draws aside, the claw on the left of the picture (armL) goes up and back, wide open;
/// 8 it swells and swings up over the head in a high arc; 9 it reaches right over to the enemy, flat and long, and snaps shut, the body pushed after it. The other claw stays up as a guard.
/// All three fight only close by; none shoots, casts or leaps. The great crab parries blows and wands with a sound and a word only: the original has no picture for it.
sealed class CrabMoves : Moves {
	public CrabMoves(Motion idle, Motion attack) { Idle = idle; Attack = attack; }
}

/// Keeps the eight feet on the floor. Not with p.Plant: that needs a part for every foot, and it pulls knees that bend sideways out of place even at rest.
static class CrabLegs {
	static readonly string[] legs = { "legR1", "legR2", "legR3", "legR4", "legL1", "legL2", "legL3", "legL4" }, shins = { "shinR1", "shinR2", "shinR3", "shinR4", "shinL1", "shinL2", "shinL3", "shinL4" };
	/// Where the legs stand, at +x, in px: as CrabBody.Legs builds them.
	const float FootX = 7.6f, FootY = 0.5f;
	static float FootZ(int i) => (2.6f - i * 1.9f) * 2.1f;

	/// All feet stay on their spots while "hull" moves, sinks and turns. Call it LAST in every Pose, idle and attack: it reads what was done to the hull until then
	/// and sets (does not add) the turns of all leg and shin parts.
	public static void Stand(Poser p) { for (int side = -1; side <= 1; side += 2) for (int i = 1; i <= 4; i++) Foot(p, side, i); }

	/// One foot this far from its spot, for a step or a tap; call it after Stand. side: 1 = R, -1 = L; number: 1 in front .. 4 behind; outwards, up and forwards in px.
	/// A leg reaches about 2 px further than it does at rest.
	public static void Foot(Poser p, int side, int number, float outwards = 0, float up = 0, float ahead = 0) {
		int n = number - 1 + (side > 0 ? 0 : 4), h = p.Rig.Find("hull"), l = p.Rig.Find(legs[n]), k = p.Rig.Find(shins[n]);
		if (h < 0 || l < 0 || k < 0) { p.Missing = legs[n]; return; }
		ref var hull = ref p.Joints[h]; var bones = p.Rig.Bones;
		var place = bones[h].FromParent * new Affine { A = 1, E = 1, I = 1, X = hull.X, Y = hull.Y, Z = hull.Z } * Affine.Turn(hull.Yaw, hull.Pitch, hull.Roll)
			* new Affine { A = hull.SX, E = hull.SY, I = hull.SZ } * bones[l].FromParent;
		// everything from the hip, along the axes of the leg: u to the knee, f from there to the tip, t to where the tip should be
		var knee = bones[k].FromParent; var hip = bones[l].Rest; float ux = knee.X, uy = knee.Y, uz = knee.Z;
		float fx = FootX - Math.Abs(hip.X) - ux, fy = FootY - hip.Y - uy, fz = FootZ(number - 1) - hip.Z - uz;
		var to = place.Inverse() * new Affine { X = (FootX + outwards) * side, Y = FootY + up, Z = FootZ(number - 1) + ahead };
		float d = Length(to.X, to.Y, to.Z), l1 = Length(ux, uy, uz), l2 = Length(fx, fy, fz); if (d < 0.1f) return;
		float dx = to.X / d, dy = to.Y / d, dz = to.Z / d; d = Math.Max(Math.Abs(l1 - l2) + 0.01f, Math.Min(l1 + l2 - 0.01f, d));
		// the knee stays on the side where it is
		float c = ux * dx + uy * dy + uz * dz, px = ux - c * dx, py = uy - c * dy, pz = uz - c * dz, q = Math.Max(1e-3f, Length(px, py, pz));
		float along = (l1 * l1 - l2 * l2 + d * d) / (2 * d), off = (float)Math.Sqrt(Math.Max(0, l1 * l1 - along * along)) / q;
		float kx = dx * along + px * off, ky = dy * along + py * off, kz = dz * along + pz * off;
		var thigh = Affine.Between(ux, uy, uz, kx, ky, kz); var back = thigh.Inverse();
		var w = back * new Affine { X = dx * d - kx, Y = dy * d - ky, Z = dz * d - kz };
		Set(ref p.Joints[l], thigh); Set(ref p.Joints[k], Affine.Between(fx, fy, fz, w.X, w.Y, w.Z));
	}
	static float Length(float x, float y, float z) => (float)Math.Sqrt(x * x + y * y + z * z);
	static void Set(ref Joint j, in Affine m) {
		const float Degrees = 57.29578f;
		j.Pitch = (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * Degrees; j.Roll = (float)Math.Atan2(-m.D, m.E) * Degrees; j.Yaw = (float)Math.Atan2(m.C, m.I) * Degrees;
	}
}

/// A crab on eight bent legs with its claws held up. Row 0: the common red one; row 1: the hermit crab, which carries a turban shell and
/// peeks out of its dark mouth; row 2: the great crab, blue, with one huge claw on the left of the picture and a small one.
/// Frames: 0-2 idle, 3-6 running, 7-9 striking with the claw on the left of the picture (-x), 10-13 bursting into a puddle.
///
/// Parts (R at +x, L at -x; L is the striking side and the great crab's huge claw). The axes of all L parts are mirrored: the same yaw and roll on both sides is symmetrical,
/// +x and a positive roll lead outwards, away from the middle.
///   hull                          everything hangs on it: shell, belly; pivot in its middle, 4 px up. Move it down 1 and aside 0.75 as the original does; then CrabLegs.Stand(p).
///   eyeR eyeL                     stalk with the eye, pivot at the root of the stalk (the hermit's look out of the shell's mouth).
///   mouthR mouthL                 the two feelers of the mouth, pivot at the top: roll or pitch them for chewing.
///   house                         only the hermit: the turban shell with its dark mouth, pivot at the seat on the back. Lags behind the hull; up to about 8 degrees.
///   legR1..4 shinR1..4            (and L) walking legs, 1 in front, 4 behind: hip to knee, knee to tip. CrabLegs.Stand(p) poses them all, CrabLegs.Foot(p, side, number, ...) a single one.
///   armR foreR clawR              (and L) shoulder to elbow, elbow to wrist, the whole claw, pivot at the wrist. They point up at rest: positive pitch lets them fall FORWARDS, negative back,
///                                 roll outwards, yaw of the claw turns it round its own length. Flat forwards, as in the original's blow: clawL pitch about 76 in all.
///   thumbR thumbL                 (in claw) the movable finger: positive roll shuts it (22 shut; the great crab's small claw and right claws are already 60 % shut, so 9), negative opens wider.
///   tipR tipL                     (in claw) the hooked end of the fixed finger: NEGATIVE roll closes it on the thumb (-19 shut).
sealed class CrabBody : Solid {
	struct Pose {
		/// Body: sunk, moved to +x and forwards, bowed. Legs: how far they slide apart, and which set steps (-1, 0, 1).
		public float Sink, Shift, Ahead, Bow, Splay, Step;
		/// The striking claw: 0 held up, -1 drawn back, 1 stretched out forwards. Nip: both claws close, 0..1. Grow: size of the striking one.
		public float Strike, Nip, Grow;
		/// Claws sunk down, 0..1. Burst: 0 whole, 1-3 how far it has burst.
		public float Drop; public int Burst;
	}

	static Pose At(int frame) {
		var p = new Pose { Grow = 1 };
		switch (frame) {
			case 1: p.Sink = 1; p.Shift = -0.75f; break;
			case 2: p.Sink = 1; p.Shift = 0.75f; break;
			case 3: p.Nip = 0.8f; p.Step = 1; break;
			case 4: p.Nip = 0.5f; p.Sink = 0.5f; break;
			case 5: p.Nip = 0.8f; p.Step = -1; break;
			case 6: p.Nip = 0.5f; p.Sink = 0.5f; break;
			case 7: p.Strike = -1; p.Sink = 1; p.Ahead = -1; p.Bow = -6; break;
			case 8: p.Strike = 0.45f; p.Grow = 1.2f; p.Ahead = 1; break;
			case 9: p.Strike = 1; p.Grow = 1.25f; p.Ahead = 3; p.Sink = 0.5f; p.Bow = 4; p.Nip = 0.6f; break;
			case 10: p.Burst = 1; break;
			case 11: p.Burst = 2; p.Sink = 0.5f; p.Splay = 0.5f; p.Drop = 0.15f; break;
			case 12: p.Burst = 3; p.Sink = 1.75f; p.Splay = 1.5f; p.Drop = 0.5f; break;
		}
		return p;
	}

	struct Inks {
		public Ink Light, Mid, Red, Dark, Joint, Shell, Top, Edge, Rim, RimLight, Belly, Eye, Leg, LegLight, LegDark, Goo, GooPale, GooShade, GooDark;
	}

	static Inks Colours(Sculptor s, int kind) {
		bool great = kind == 2, hermit = kind == 1;
		return new Inks {
			Light = s.At(2, 3), Mid = great ? s.At(2, 5) : s.At(2, 4), Red = great ? s.At(3, 5) : s.At(2, 5), Dark = great ? s.At(5, 7) : s.At(4, 7),
			Joint = great ? s.At(3, 7) : s.At(3, 8),
			Top = hermit ? s.At(4, 10) : s.At(6, 9), Shell = hermit ? s.At(4, 11) : great ? s.At(7, 10) : s.At(8, 10), Edge = great ? s.At(3, 11) : s.At(2, 5),
			Rim = s.At(4, 12), RimLight = s.At(6, 12), Belly = s.At(5, 13), Eye = s.At(7, 11),
			Leg = s.At(2, 14), LegLight = s.At(2, 13), LegDark = s.At(5, 14),
			Goo = s.At(208, 15), GooPale = s.At(209, 15), GooShade = s.At(221, 15), GooDark = s.At(215, 15)
		};
	}

	public override void Build(Sculptor s) {
		int kind = Math.Min(s.Row, 2), frame = s.Column;
		var c = Colours(s, kind);
		if (frame >= 13) { Remains(s, c, kind); return; }
		var p = At(frame);
		s.Push();
		s.Move(0, 4, 0); s.Bone("hull"); s.Move(0, -4, 0);
		// The kit draws every later part a hair larger, so with parts the many small legs come last, all but the front ones, which the arms cover.
		if (!s.Rigged) for (int side = -1; side <= 1; side += 2) Legs(s, c, p, side, 0, 4);
		s.Push();
		s.Move(p.Shift, -p.Sink, p.Ahead);
		s.Turn(0, p.Bow);
		Body(s, c, kind);
		if (kind == 1) Turban(s, false, c);
		if (s.Rigged) { s.Pop(); for (int side = -1; side <= 1; side += 2) Legs(s, c, p, side, 0, 1); s.Push(); s.Move(p.Shift, -p.Sink, p.Ahead); s.Turn(0, p.Bow); }
		for (int side = -1; side <= 1; side += 2) Arm(s, c, p, side, kind);
		if (p.Burst > 0) Burst(s, c, p.Burst, kind);
		s.Pop();
		if (s.Rigged) for (int side = -1; side <= 1; side += 2) Legs(s, c, p, side, 1, 4);
		s.End();
		s.Pop();
	}

	/// Begins a moving part that turns round this place; go on in the same coordinates as before.
	static void Part(Sculptor s, string name, int side, float x, float y, float z, string number = "") {
		s.Move(x, y, z); s.Bone(name + (side > 0 ? "R" : "L") + number); s.Move(-x, -y, -z);
	}

	// ---- body

	static void Body(Sculptor s, Inks c, int kind) {
		const float W = 5.5f, D = 4.6f, Up = 3.6f, Down = 2.1f;
		s.Fill(0, 4, 0, W, Up, D, (x, y, z) => {
			float w = W * (z < 0 ? 1 + 0.06f * z : 1), h = y > 0 ? Up : Down; // narrower behind
			float r = x * x / (w * w) + z * z / (D * D), v = Math.Abs(y) / h;
			return r + v * v * v <= 1;
		}, (x, y, z) => {
			if (y < -1) return c.Belly;
			if (y < 0.5f) return z > 1.5f && Math.Abs(x) < 4 ? c.RimLight : c.Rim;
			if (y < 1.5f && (z < 1 || Math.Abs(x) > 4.2f)) return c.Edge;
			return y > 2.5f ? c.Top : c.Shell;
		});
		// the back: two curved grooves, as real crabs have
		if (kind != 1) {
			s.Name('e', c.Edge);
			s.Draw(Face.Top, ".e..e./.e..e./e....e/e....e/.e..e.", -3, 2.5f);
		}
		// eyes on short stalks, and the mouth parts below
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			if (kind != 1 || !s.Rigged) { // with parts, the hermit's eyes are made with its shell, which covers the roots
				s.Push(); Part(s, "eye", side, 1.5f, 5.5f, 2.8f);
				s.Limb(1.5f, 5.5f, 2.8f, 1.5f, 6.7f, 3.9f, 1, 1, c.Shell);
				s.Box(1.5f, 6.25f, 4.75f, 1, 1.5f, 1, c.Eye);
				s.End(); s.Pop();
			}
			s.Push(); Part(s, "mouth", side, 0.9f, 3.2f, 4);
			s.Limb(0.9f, 3.2f, 4, 0.6f, 2.3f, 4.2f, 0.7f, 0.6f, c.Joint);
			s.End(); s.Pop();
			s.Pop();
			if (kind == 2) for (int i = 0; i < 3; i++) s.Ball(side * (5.3f - i * 0.15f), 4.6f, 1.5f - i * 1.7f, 0.9f, c.Light); // a toothed edge
		}
	}

	static void Legs(Sculptor s, Inks c, Pose p, int side, int from, int to) {
		s.Push();
		if (side < 0) s.Mirror();
		for (int i = from; i < to; i++) {
			float z = 2.6f - i * 1.9f, turn = (i & 1) == 0 == side > 0 ? p.Step : -p.Step, lift = Math.Max(0, turn) * 1.2f, sink = p.Sink;
			float hx = 3.8f + p.Shift * side, hy = 3.4f - sink, hz = z * 0.7f + p.Ahead;
			float kx = 6.4f + p.Splay, ky = 4.9f - sink * 0.6f + lift * 0.6f - p.Splay * 0.8f, kz = z * 1.5f + turn * 0.7f + p.Ahead * 0.5f;
			float fx = 7.6f + p.Splay * 1.5f, fz = z * 2.1f + turn * 1.3f;
			bool front = i == 0;
			string n = (i + 1).ToString(); float fy = 0.5f + lift;
			s.Push();
			Part(s, "leg", side, hx, hy, hz, n);
			s.Limb(hx, hy, hz, kx, ky, kz, 1, 0.95f, front ? c.Leg : c.LegDark);
			s.Painting = true; s.Ball(kx, ky, kz, 0.95f, c.LegLight); s.Painting = false; // the knee has one colour in both halves, so that they do not flicker when it bends
			Part(s, "shin", side, kx, ky, kz, n);
			s.Limb(kx, ky, kz, fx, 0.5f + lift, fz, 0.95f, 0.6f, (x, y, q) => q < 0.6f ? c.LegLight : q < 3.2f ? c.Leg : c.LegDark);
			s.End(); s.End();
			s.Pop();
		}
		s.Pop();
	}

	// ---- claws

	static void Arm(Sculptor s, Inks c, Pose p, int side, int kind) {
		bool striker = side < 0;
		float size = kind == 2 ? striker ? 1.4f : 0.65f : 1, strike = striker ? p.Strike : 0, hit = Math.Max(0, strike), back = Math.Max(0, -strike);
		if (striker) size *= p.Grow;
		bool small = kind == 2 && !striker;
		// elbow and wrist, held up; then mixed with stretched out
		float ex = 6.6f, ey = 6.2f, ez = 3.4f, wx = 6.3f, wy = 8, wz = 3.8f, pitch = 12, roll = 4;
		if (small) { ex = 6.2f; ey = 5; ez = 4.6f; wx = 4.8f; wy = 4.6f; wz = 6; pitch = 62; roll = -25; }
		ey -= p.Drop * 3; wy -= p.Drop * 6; wz += p.Drop * 2; wx += p.Drop; pitch += p.Drop * 80;
		ez -= back * 1.5f; wz -= back * 3.5f; pitch -= back * 32;
		ex += (5.4f - ex) * hit; ey += (7 - ey) * hit; ez += (6 - ez) * hit;
		wx += (3.4f - wx) * hit; wy += (8.3f - wy) * hit; wz += (8.5f - wz) * hit; pitch += (88 - pitch) * hit; roll += (-14 - roll) * hit;
		// half way through the strike it swings high
		float arc = hit * (1 - hit) * 4; wy += arc * 3.5f; ey += arc;
		s.Push();
		if (side < 0) s.Mirror();
		float thick = small ? 0.9f : 1.15f;
		Part(s, "arm", side, 4.2f, 4.6f, 2.8f);
		s.Limb(4.2f, 4.6f, 2.8f, ex, ey, ez, thick, thick, c.Mid);
		s.Painting = true; s.Ball(ex, ey, ez, thick, c.Red); s.Painting = false;
		Part(s, "fore", side, ex, ey, ez);
		s.Limb(ex, ey, ez, wx, wy, wz, thick, thick * 0.9f, c.Red);
		s.Move(wx, wy, wz);
		s.Bone(side > 0 ? "clawR" : "clawL");
		s.Turn(small ? 0 : 26 * (1 - hit), pitch, roll); // half turned, so that the pincers show from the side too
		s.Size(size);
		Claw(s, c, striker ? p.Nip : Math.Max(0.6f, p.Nip), side);
		s.End(); s.End(); s.End();
		s.Pop();
	}

	/// Points up from the wrist, the thick fixed finger outside (+x), the moving one inside.
	static void Claw(Sculptor s, Inks c, float nip, int side) {
		s.Ball(0.1f, 1.5f, 0, 2, 1.9f, 1.8f, (x, y, z) => x > 0.9f ? c.Light : y < -0.9f ? c.Joint : x > -0.6f ? c.Mid : c.Red);
		s.Limb(1, 2.4f, 0, 1.7f, 4.4f, 0, 1.3f, 1.1f, (x, y, z) => x > 0 ? c.Light : c.Red);
		s.Push();
		Part(s, "tip", side, 1.7f, 4.4f, 0);
		s.Limb(1.7f, 4.4f, 0, 0.6f - nip * 0.9f, 6.4f - nip * 0.2f, 0, 1.1f, 0.6f, (x, y, z) => y > 0 ? c.Light : c.Red);
		s.End();
		s.Pop();
		s.Push();
		s.Move(-1, 2.4f, 0);
		s.Bone(side > 0 ? "thumbR" : "thumbL");
		s.Turn(0, 0, nip * 22);
		s.Limb(0, 0, 0, -0.5f, 1.6f, 0, 1, 0.9f, c.Red);
		s.Limb(-0.5f, 1.6f, 0, 0.1f, 3, 0, 0.9f, 0.6f, c.Dark);
		s.End();
		s.Pop();
	}

	// ---- the hermit's house

	/// Three whorls on top of each other, leaning back, parted by black seams, with a dark mouth in front.
	static void Turban(Sculptor s, bool empty, Inks c) {
		Ink black = s.At(7, 7), brown = s.At(8, 5), pale = s.At(6, 5), low = s.At(6, 4), inside = s.At(6, 10);
		s.Push();
		s.Move(0, 5.5f, -0.5f); s.Bone("house"); s.Move(0, -5.5f, 0.5f);
		s.Push();
		s.Move(0, 7.2f, -1.8f);
		s.Turn(0, -14);
		s.Ball(0, 0, 0, 5.5f, 3.6f, 5.5f, (x, y, z) => y < -1.7f ? black : y > 0.2f ? brown : low);
		s.Ball(0, 2.8f, -0.4f, 4.7f, 2.9f, 4.7f, (x, y, z) => y > 0.8f ? pale : brown);
		s.Ball(0, 5.2f, -1, 3, 1.9f, 3, brown);
		s.Ball(0, 6.7f, -1.4f, 1.6f, 1.1f, 1.6f, black);
		s.Painting = true; // the seams
		s.Box(0, 2, 0, 12, 0.9f, 12, black); s.Box(0, 5.1f, -1, 12, 0.7f, 12, black);
		s.Painting = false;
		s.Pop();
		// the mouth of the shell: a black lip round a dark hole, in its shadow the face
		s.Ball(0, 6, 1.9f, 4.9f, 3.2f, 2.6f, (x, y, z) => x * x / 15 + y * y / 5 > 1 ? black : empty ? y < -0.5f ? c.Goo : inside : y > 0.9f ? inside : s.At(5, 11));
		s.End();
		s.Pop();
		if (empty) return;
		for (int side = -1; side <= 1; side += 2) { // the eyes look out of it
			s.Push();
			if (side < 0) s.Mirror();
			Part(s, "eye", side, 1.5f, 6, 2.6f);
			if (s.Rigged) s.Limb(1.5f, 5.5f, 2.8f, 1.5f, 6.7f, 3.9f, 1, 1, c.Shell);
			s.Limb(1.5f, 6.3f, 3, 1.5f, 6.5f, 4.1f, 1, 1, s.At(4, 11));
			s.Box(1.5f, 6.25f, 4.95f, 1, 1.5f, 1, s.At(7, 11));
			s.End();
			s.Pop();
		}
	}

	// ---- death

	/// What is inside comes out at the top.
	static void Burst(Sculptor s, Inks c, int stage, int kind) {
		float top = kind == 1 ? 8 : 6.5f, front = kind == 1 ? 3.5f : 1.5f;
		Skin goo = (x, y, z) => y > 0.5f ? c.GooPale : z > 0 || y > -0.6f ? c.Goo : c.GooShade;
		if (stage == 1) { s.Ball(0, top, front, 1.8f, 1.5f, 1.6f, goo); s.Limb(0, top, front, 0.6f, top + 3, front, 1.2f, 0.7f, c.Goo); return; }
		bool high = stage == 2;
		s.Ball(0, top, front * 0.6f, high ? 3.8f : 4.4f, high ? 2.8f : 1.6f, high ? 3.4f : 3.8f, goo);
		for (int i = 0; i < 6; i++) { // spurts all round, and drops that have come off
			float a = i * 60 + 20, x = Sculptor.Sin(a), z = Sculptor.Cos(a), far = high ? 4.6f : 5.6f, y = high ? top + 2.4f + i % 3 : top - 2.2f;
			s.Limb(x * 2, top + 0.4f, front * 0.6f + z * 2, x * far, y, front * 0.6f + z * far, 1.7f, high ? 0.7f : 1.2f, (i & 1) == 0 ? c.Goo : c.GooPale);
			if (high && (i & 1) == 0) s.Ball(x * 6, y + 2.6f, front * 0.6f + z * 6, 1.1f, 1.1f, 1.1f, goo);
		}
		if (high) s.Limb(0.5f, top + 1, front * 0.6f, 0.2f, top + 5.5f, front * 0.6f, 2, 0.7f, c.Goo);
	}

	/// Pieces of shell, claws and legs in a puddle.
	static void Remains(Sculptor s, Inks c, int kind) {
		s.Fill(0, 0, 0.5f, 11, 1.4f, 10, (x, y, z) => {
			float a = (float)Math.Atan2(x, z), r = 0.84f + 0.13f * (float)Math.Sin(a * 5 + 1);
			return x * x / 121 + z * z / 100 <= r * r * (1 - Math.Max(0, y) * 0.3f);
		}, (x, y, z) => { float q = x * x / 121 + z * z / 100; return y < 0.5f ? c.GooShade : q < 0.3f ? c.GooPale : c.Goo; });
		if (kind == 1) { s.Push(); s.Move(0, -3, 0.5f); Turban(s, true, c); s.Pop(); }
		else {
			// the shell, cracked open and full of goo
			s.Ball(0, 0.8f, -0.5f, 5.6f, 3, 4.6f, (x, y, z) => y > 1.7f ? c.Top : y > 0.9f ? c.Shell : c.Edge);
			s.Carving = true;
			s.Ball(0.5f, 3.9f, 0.6f, 2.6f, 2, 2.6f, c.Goo);
			s.Box(-1.2f, 3.5f, 3, 1.4f, 3, 4, c.Goo); s.Box(2.8f, 3.5f, -1.5f, 4, 3, 1.2f, c.Goo);
			s.Carving = false;
			s.Ball(0.3f, 1.2f, 0.4f, 3.2f, 1.5f, 3.4f, (x, y, z) => x * x + z * z > 4 ? c.Goo : c.GooPale);
		}
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Push(); s.Move(5.2f, 1.7f, 3.2f); s.Turn(side < 0 ? 50 : 20, 88); if (kind == 2) s.Size(side < 0 ? 1.3f : 0.7f); Claw(s, c, 0.6f, side); s.Pop();
			s.Limb(5, 1.2f, -2, 8.5f, 0.9f, -3.5f, 0.9f, 0.7f, c.Leg);
			s.Limb(4, 1.2f, -4, 6, 0.9f, -7, 0.9f, 0.7f, c.LegDark);
			s.Pop();
		}
	}
}
}
