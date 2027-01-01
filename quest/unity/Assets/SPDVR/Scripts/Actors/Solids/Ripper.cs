// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid ripper = new RipperBody();
	static readonly Moves ripperMoves = new RipperMoves();

	static partial void Sheet_ripper(string key, int fx, int fy, ref CharLook l) {
		if (key != "ripper") return;
		Give(ref l, ripper);
		if (fx / 15 <= 12) { l.Moves = ripperMoves; l.RestX = 15; } // frame 1: drawn up, where the idle spends half its time
	}
}

/// What the original does (RipperSprite; frames are columns of the sheet):
/// Idle 1 0 1 2 at 4 fps, a loop of one second: it stands drawn up, sinks a pixel into its bent knees, feet where they are, comes up again, and
/// sinks a second time, now with skull and hands a pixel further ahead: a pent-up, crouching bob. The claws stay open in front of it all the time.
/// Attack, two blows by turns, each 4 frames at 12 fps, the damage at the end (0.33 s). Both begin with 0 (sunk) and 9 (coiled: lower, leaning
/// back, the claws drawn in to the hips) and end with 9. Between them for 0.08 s:
/// 10, the slash: the trunk throws itself forwards over the knees and the far hand (+x, armR) sweeps up in front of the face, claws upwards, the near one stays down at the hip.
/// 11, the stab: the same throw, but the near arm (-x, armL) shoots out level at the height of the chest, claws straight ahead like a blade, the other arm is pulled back.
/// Before a leap (from three cells away or more) it holds 9 for as long as half a turn to one and a half: coiled and aiming, which is the player's warning.
/// Leap 12, 0.1 s for each cell (mostly 0.3 to 0.5 s): stretched out in the air, trunk nearly level, both arms and claws out ahead, both legs trailing behind;
/// at the end it hits whoever stands there, who bleeds, and it bounces to the cell beside. The game lifts and carries the body itself.
/// It has no other attack from afar.
sealed class RipperMoves : Moves {
	readonly Motion stab = new RipperStab(), prep = new RipperPrep(), leap = new RipperLeap();
	public RipperMoves() { Idle = new RipperIdle(); Attack = new RipperAttack(); }
	/// The bridge sends all but the first blow as Other: the stab begins with frame 0, getting ready is 9, the leap 12.
	public override Motion For(Act a, int column, bool far) =>
		a != Act.Other ? base.For(a, column, far) : column == 9 ? prep : column == 12 ? leap : column > 12 ? null : stab;
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() {
		yield return ("idle", Idle); yield return ("attack", Attack); yield return ("stab", stab); yield return ("prep", prep); yield return ("leap", leap);
	}
}

/// A demon leaning back: a bare grey skull with burning eyes sunk between red shoulders, dark breeches, red feet with toes, and for hands
/// two long hooked claws and a thumb of bone. The original shows it half turned to the right; its near arm is the one at -x.
/// Frames: 0-2 idle, 3-8 running, 9 coiled back before a blow or a leap, 10 slash (+x), 11 stab (-x), 12 leaping, 13-16 dying.
///
/// Parts (R at +x; those of the left side are built mirrored: for them +yaw, +roll and +x all go to -x, outwards, so the same numbers give the mirrored pose).
/// All axes are those of the body (y up, z ahead), whatever way the part itself points.
/// hips: pelvis, and everything else hangs from it; move it to sink, shift weight or thrust, with Plant on both legs.
///   legR shinR footR: breeches to the knee, lower leg, foot with its toes. Same with L.
///   belly: the waist, turns on the pelvis. chest: rib cage and neck, turns on the waist and carries head and arms. Bend the back with both.
///     head: skull, eyes, upper teeth. jaw: drops with +pitch (15 to 25; with head.Z about +1, or it sinks into the breast; at +2 the neck shows behind the skull) and then shows two lower fangs and a dark red throat.
///       flare (hidden): the burning eyes, larger; Show = 1 when it aims or strikes.
///     armR: shoulder ball and upper arm. foreR: from the elbow. handR: from the wrist, with the thumb.
///       hookR1 (outer) hookR2 (inner): a whole claw from its knuckle. +pitch curls it down and in, -pitch lifts it open, yaw spreads or closes the pair. Same with L.
/// Neither more parts nor another order without looking at the rest pose: the kit makes each later part wider by 0.003 px, and the claws at the end look thicker than approved.
sealed class RipperBody : Solid {
	struct Spot {
		public float X, Y, Z;
		public Spot(float x, float y, float z) { X = x; Y = y; Z = z; }
	}
	/// Points are given for the side at +x and mirrored for the other. Everything else follows: knees and elbows find their own place.
	struct Pose {
		public Spot Hip, Head;
		/// Hands, and the soles under the ankles. R is the side at +x.
		public Spot HandR, HandL, FootR, FootL;
		/// Degrees: back bows forwards, shoulders turn to +x, face down.
		public float Bow, Twist, Nod;
		/// Degrees: where the claws point, 0 ahead, 90 down, negative up; and the heel lifted.
		public float ClawR, ClawL, HeelR, HeelL;
		public bool Dead;
	}

	/// Standing and running it leans back over bent knees: hips ahead, shoulders and skull behind them, the face level, the claws held out in front.
	static Pose Stand(float down, float ahead) => new Pose {
		Hip = new Spot(0, 5.4f - down, 2), Head = new Spot(0, 13.4f - down, -0.4f + ahead * 0.5f), Bow = -21 - down * 2 + ahead * 3,
		HandR = new Spot(5, 7 - down, 4 + ahead * 0.5f), HandL = new Spot(5, 6.6f - down, 3.2f + ahead * 0.5f), ClawR = 4, ClawL = 10,
		FootR = new Spot(3.5f, 0, 3), FootL = new Spot(3.5f, 0, -1.4f),
	};

	/// Bent forwards: striking and dying.
	static Pose Lunge(float down, float ahead) => new Pose {
		Hip = new Spot(0, 5.9f - down, -1.4f), Head = new Spot(0, 11.5f - down, 2 + ahead), Bow = 24 + down * 5 + ahead * 7,
		HandR = new Spot(5, 6.4f - down, 4 + ahead), HandL = new Spot(5, 6 - down, 3 + ahead), ClawR = 8, ClawL = 14,
		FootR = new Spot(3.5f, 0, 2), FootL = new Spot(3.5f, 0, -2.2f),
	};

	static Pose At(int f) {
		Pose p;
		if (f == 0) return Stand(1, 0);
		if (f == 2) return Stand(1, 1);
		if (f >= 3 && f <= 8) {
			p = Stand(f == 5 || f == 8 ? 1 : 0, 1);
			float phase = (f - 3) * 60 + 30;
			Step(phase, out p.FootR, out p.HeelR); Step(phase + 180, out p.FootL, out p.HeelL);
			float swing = Sculptor.Cos(phase) * 1.6f;
			p.HandR.Z -= swing; p.HandL.Z += swing; p.Twist = swing * 5;
			return p;
		}
		switch (f) {
			case 9: // coiled: further back and lower, the claws drawn in
				p = Stand(1.6f, -0.6f);
				p.HandR = new Spot(5.8f, 6.2f, 2.6f); p.HandL = new Spot(6.2f, 5.4f, 1.4f); p.ClawL = 24;
				return p;
			case 10: case 11:
				p = Lunge(1.2f, 0.6f);
				p.Bow = 48;
				p.HandR = new Spot(6, 5, 2.4f); p.HandL = new Spot(6.4f, 4.2f, 0.6f); p.ClawL = 30;
				if (f == 10) { p.Twist = -24; p.HandR = new Spot(3.2f, 8, 8.4f); p.ClawR = -38; p.Head.Z += 0.8f; }
				if (f == 11) { p.Twist = 26; p.HandL = new Spot(2.6f, 7.2f, 9); p.ClawL = -4; p.HandR = new Spot(6.2f, 5, -0.5f); p.Head.Z += 0.8f; }
				return p;
			case 12:
				return new Pose {
					Hip = new Spot(0, 5.6f, -3), Head = new Spot(0, 11, 3.6f), Bow = 54, Nod = -6,
					HandR = new Spot(4.8f, 8.4f, 8), HandL = new Spot(4.8f, 7, 7), ClawR = -22, ClawL = -8,
					FootR = new Spot(2.8f, 2.2f, -4.6f), FootL = new Spot(3, 1.4f, -7.4f), HeelR = 45, HeelL = 65,
				};
			case 13:
				p = Lunge(2, 0.6f);
				p.Head.Y = 8.8f; p.Nod = 16; p.Dead = true;
				p.HandR = new Spot(5.4f, 3, 3.4f); p.HandL = new Spot(5.4f, 2.6f, 2.6f); p.ClawR = p.ClawL = 45;
				return p;
			case 14:
				return new Pose {
					Hip = new Spot(0, 2.6f, -2), Head = new Spot(0, 7.6f, 3), Bow = 42, Nod = 26, Dead = true,
					HandR = new Spot(5.2f, 1.8f, 3.6f), HandL = new Spot(5.2f, 1.7f, 2.8f), ClawR = 22, ClawL = 22,
					FootR = new Spot(4, 0, 1), FootL = new Spot(3.8f, 0, -4), HeelL = 50,
				};
			case 15:
				return new Pose {
					Hip = new Spot(0, 2.4f, -3), Head = new Spot(0, 5.2f, 3.4f), Bow = 62, Nod = 42, Dead = true,
					HandR = new Spot(5.6f, 1.5f, 4), HandL = new Spot(5.4f, 1.5f, 3), ClawR = 8, ClawL = 8,
					FootR = new Spot(4.4f, 0, -2), FootL = new Spot(3.6f, 0.4f, -7), HeelL = 70,
				};
			case 16: // flat on its belly, only the top of the skull to be seen from ahead
				return new Pose {
					Hip = new Spot(0, 2, -4.6f), Head = new Spot(0, 2.9f, 3.8f), Bow = 84, Nod = 72, Dead = true,
					HandR = new Spot(6, 1.4f, 4.6f), HandL = new Spot(5.8f, 1.4f, 2.4f), ClawR = 6, ClawL = 6,
					FootR = new Spot(3.6f, 0.4f, -9.6f), FootL = new Spot(3.2f, 0.4f, -10.4f), HeelR = 80, HeelL = 80,
				};
			default: return Stand(0, 0);
		}
	}

	/// A foot in the cycle of running: on the floor from ahead to behind, then lifted and swung forwards.
	static void Step(float phase, out Spot foot, out float heel) {
		float lift = Math.Max(0, -Sculptor.Sin(phase));
		foot = new Spot(2.6f, lift * 2.4f, Sculptor.Cos(phase) * 4.2f + 1);
		heel = lift * 45;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		Ink red = s.At(3, 5), lit = s.At(4, 5), crease = s.At(3, 4), deep = s.At(1, 7), cloth = s.At(4, 10);

		Joint(s, "hips", p.Hip);

		Legs(s, p);

		// ---- trunk: a narrow waist and a broad bent back with a ridge of knobs
		s.Push();
		s.Move(p.Hip.X, p.Hip.Y, p.Hip.Z);
		s.Ball(0, 0, 0, 2.8f, 1.9f, 2.2f, cloth);
		s.Pop();
		Joint(s, "belly", Spine(p, 0, 0.5f, 0));
		s.Push();
		s.Move(p.Hip.X, p.Hip.Y, p.Hip.Z);
		s.Turn(p.Twist, p.Bow);
		s.Ball(0, 2.1f, 0, 2.5f, 2.4f, 2.1f, (x, y, z) => y < -0.9f ? deep : z > 1 && Math.Abs(x) < 0.5f ? crease : red);
		s.Ball(0, 1.4f, -1.6f, 0.7f, 0.6f, 0.7f, deep);
		s.Pop();
		Joint(s, "chest", Spine(p, 0, 3.1f, 0));
		s.Push();
		s.Move(p.Hip.X, p.Hip.Y, p.Hip.Z);
		s.Turn(p.Twist, p.Bow);
		s.Ball(0, 4.9f, -0.3f, 3.7f, 2.9f, 2.9f, (x, y, z) => {
			if (z > 0.5f) return Math.Abs(x) < 0.5f || y < -1.7f || y < 0.3f && y > -0.7f ? crease : lit; // breast bone and ribs
			if (y < -1.2f && y > -2 || y < 0.6f && y > -0.2f && Math.Abs(x) > 1.2f && Math.Abs(x) < 3.2f) return crease; // shoulder blades
			return red;
		});
		for (int i = 1; i < 4; i++) s.Ball(0, 1.4f + i * 1.7f, i == 3 ? -2.2f : -2.6f, 0.7f, 0.6f, 0.7f, deep);
		s.Pop();

		Head(s, p); // before the arms, or the face would be drawn on a claw in front of it
		Arms(s, p);
		s.End(); s.End(); // chest, belly
		s.End(); // hips
	}

	static void Legs(Sculptor s, in Pose p) {
		Ink deep = s.At(1, 7), toe = s.At(2, 13), cloth = s.At(4, 10), fold = s.At(3, 10), edge = s.At(9, 10);
		for (int side = -1; side <= 1; side += 2) {
			string k = side > 0 ? "R" : "L";
			var foot = side > 0 ? p.FootR : p.FootL;
			float heel = side > 0 ? p.HeelR : p.HeelL;
			s.Push();
			if (side < 0) s.Mirror();
			float ay = foot.Y + 1.5f + heel * 0.02f, az = foot.Z - 0.5f;
			var hip = new Spot(1.8f, p.Hip.Y, p.Hip.Z);
			var ankle = new Spot(foot.X, ay, az);
			var knee = Bend(hip, ankle, 3.2f, 3, new Spot(0.5f, 0.25f, 1));
			Joint(s, "leg" + k, hip);
			s.Limb(hip.X, hip.Y, hip.Z, knee.X, knee.Y, knee.Z, 1.9f, 1.3f, cloth);
			Joint(s, "shin" + k, knee);
			s.Limb(knee.X, knee.Y, knee.Z, ankle.X, ankle.Y, ankle.Z, 1.25f, 0.95f, (x, y, z) => z > 2 ? fold : edge);
			Joint(s, "foot" + k, ankle);
			s.Move(ankle.X, ankle.Y, ankle.Z);
			s.Turn(14, heel);
			s.Ball(0, -0.5f, -0.2f, 1.2f, 1, 1.4f, deep);
			s.Box(0, -0.7f, 1.2f, 2.4f, 1.4f, 2.6f, deep, 0.6f);
			for (int i = -1; i <= 1; i++) s.Limb(i * 1.05f, -0.8f, 2, i * 1.35f, -0.9f, i == 0 ? 3.4f : 3, 0.7f, 0.6f, toe);
			s.End(); s.End(); s.End();
			s.Pop();
		}
	}

	static void Head(Sculptor s, in Pose p) {
		Ink crease = s.At(3, 4);
		var top = Spine(p, 0, 6, 0);
		s.Limb(0, top.Y, top.Z, p.Head.X, p.Head.Y - 0.5f, p.Head.Z - 0.5f, 2.2f, 2, crease);
		Joint(s, "head", new Spot(p.Head.X, p.Head.Y - 1.2f, p.Head.Z - 0.6f));
		s.Push();
		s.Move(p.Head.X, p.Head.Y, p.Head.Z);
		s.Turn(0, p.Nod);
		Skull(s, p.Dead);
		s.Pop();
		s.End();
	}

	static void Arms(Sculptor s, in Pose p) {
		Ink red = s.At(3, 5), lit = s.At(4, 5), crease = s.At(3, 4), deep = s.At(1, 7), bone = s.At(5, 8), ivory = s.At(4, 9);
		for (int side = -1; side <= 1; side += 2) {
			var hand = side > 0 ? p.HandR : p.HandL;
			float claw = side > 0 ? p.ClawR : p.ClawL;
			string k = side > 0 ? "R" : "L";
			var sh = Spine(p, side * 3.4f, 5.6f, 0);
			if (side < 0) sh.X = -sh.X; // in the mirror
			s.Push();
			if (side < 0) s.Mirror();
			var elbow = Bend(sh, hand, 3.3f, 3.3f, new Spot(0.9f, -0.5f, -0.7f));
			Joint(s, "arm" + k, sh);
			s.Ball(sh.X, sh.Y, sh.Z, 1.9f, lit);
			s.Limb(sh.X, sh.Y, sh.Z, elbow.X, elbow.Y, elbow.Z, 1.5f, 1.1f, red);
			Joint(s, "fore" + k, elbow);
			s.Limb(elbow.X, elbow.Y, elbow.Z, hand.X, hand.Y, hand.Z, 1.1f, 1.2f, (x, y, z) => z > 2.2f ? deep : crease);
			Joint(s, "hand" + k, hand);
			s.Move(hand.X, hand.Y, hand.Z);
			s.Turn(-6, claw);
			s.Ball(0, 0, 0.2f, 1.5f, 1.1f, 1.3f, deep);
			for (int i = 1; i >= -1; i -= 2) { // the long hooks
				string n = k + (i > 0 ? "1" : "2");
				Joint(s, "hook" + n, new Spot(i * 0.9f, 0.3f, 0.9f));
				s.Limb(i * 0.9f, 0.3f, 0.9f, i * 1.5f, 0.8f, 2.6f, 0.65f, 0.65f, bone);
				s.Limb(i * 1.5f, 0.8f, 2.6f, i * 1.6f, 0, 4.2f, 0.65f, 0.6f, bone);
				s.Limb(i * 1.6f, 0, 4.2f, i * 1.4f, -1.3f, 4.8f, 0.6f, 0.6f, ivory);
				s.End();
			}
			s.Limb(-1, -0.6f, 0.6f, -1.3f, -1.8f, 2, 0.65f, 0.6f, ivory); // the thumb
			s.End(); s.End(); s.End();
			s.Pop();
		}
	}

	/// Begins a part that turns round this place, along the axes that are current; the axes and the origin stay what they were.
	static void Joint(Sculptor s, string name, Spot at) {
		s.Push(); s.Move(at.X, at.Y, at.Z); s.Bone(name); s.Pop(); s.Move(-at.X, -at.Y, -at.Z); // End goes back to the state before Push
	}

	static void Skull(Sculptor s, bool dead) {
		Ink rim = s.At(4, 1), dome = s.At(5, 2), face = s.At(5, 3), jaw = s.At(5, 4), dark = s.At(5, 5), eye = dead ? s.At(13 * 15 + 8, 4) : s.At(6, 3);
		s.Ball(0, 0.4f, -0.2f, 3, 2.6f, 3.2f, (x, y, z) => y < -0.6f ? face : z < -1.6f || y < 0.3f ? rim : dome);
		s.Box(0, -0.75f, 1, 5, 1.5f, 4, face, 0.5f);      // cheek bones
		s.Box(0, -1.75f, 1.25f, 4, 1.5f, 4.5f, jaw, 0.5f); // muzzle
		Joint(s, "jaw", new Spot(0, -2.2f, -0.8f));
		s.Box(0, -2.5f, 1, 3, 1, 4, dark, 0.5f);
		s.Box(0, -1.5f, 0.5f, 3, 1.5f, 2.5f, s.At(1, 7)); // the throat and two lower fangs, within the muzzle until the jaw drops
		for (int i = -1; i <= 1; i += 2) s.Box(i * 1.25f, -1.75f, 2.5f, 0.5f, 0.5f, 0.5f, s.At(4, 9));
		s.End();
		s.Push(); s.Move(0, 0, 2.4f); s.Bone("flare", true); s.Move(0, 0, -2.4f);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.5f, 0, 2.75f, 1.5f, 1, 1, eye);
		s.End(); s.Pop();
		s.Box(0, 1, 2.5f, 5, 1, 1.5f, rim, 0.3f);         // brow
		s.Name('#', dark); s.Name('g', jaw); s.Name('o', eye);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.5f, 0, 2.4f, 0.9f, 0.9f, 1.2f, eye);
		s.Draw(Face.Front, "googgggoog/googgggoog/.gg....gg.", -2.5f, 0.5f, 0.5f, 99, 1); // eyes in their sockets
		s.Draw(Face.Front, "#..#", -1, -1, 0.5f, 99, 1);                                  // nostrils
		s.Draw(Face.Front, "#g#gg#g#", -2, -2, 0.5f, 99, 1);                              // teeth
	}

	// ------------------------------------------------------------------ joints

	/// A place given along the back (y up it from the hips), after it is bent and turned.
	static Spot Spine(in Pose p, float x, float y, float z) {
		float c = Sculptor.Cos(p.Bow), n = Sculptor.Sin(p.Bow), yy = c * y - n * z, zz = n * y + c * z;
		c = Sculptor.Cos(p.Twist); n = Sculptor.Sin(p.Twist);
		return new Spot(p.Hip.X + c * x + n * zz, p.Hip.Y + yy, p.Hip.Z + c * zz - n * x);
	}

	/// The joint between a and b, with bones of these lengths, pushed out towards way.
	static Spot Bend(Spot a, Spot b, float first, float second, Spot way) {
		float dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z, d = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz));
		dx /= d; dy /= d; dz /= d;
		float along = d >= first + second ? d * first / (first + second) : Math.Min(first, Math.Max(-first, (d * d + first * first - second * second) / (2 * d)));
		float off = d >= first + second ? 0 : (float)Math.Sqrt(Math.Max(0, first * first - along * along));
		float k = way.X * dx + way.Y * dy + way.Z * dz, wx = way.X - k * dx, wy = way.Y - k * dy, wz = way.Z - k * dz,
			l = Math.Max(0.01f, (float)Math.Sqrt(wx * wx + wy * wy + wz * wz));
		return new Spot(a.X + dx * along + wx / l * off, Math.Max(1.4f, a.Y + dy * along + wy / l * off), a.Z + dz * along + wz / l * off);
	}
}
}
