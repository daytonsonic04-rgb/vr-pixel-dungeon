// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid spiritHawk = new SpiritHawkBody();
	static readonly Moves spiritHawkMoves = new SpiritHawkMoves();

	static partial void Sheet_spirit_hawk(string key, int fx, int fy, ref CharLook l) {
		if (key != "spirit_hawk") return;
		Give(ref l, spiritHawk);
		l.Scale = 0.75f;
		if (fx < 4 * 15) { l.Moves = spiritHawkMoves; l.RestX = 0; } // not while it fades away
	}
}

/// Original (SpiritHawk.HawkSprite), frames of 15 x 15 px:
/// Idle 0 1 at 6 fps (and flying 0 1 at 8 fps): it hovers on the spot with slow, wide wing beats, three in a second. In 0 both wings are raised in a wide V, the
/// fingertips highest; in 1 they are bent down like an umbrella, the tips hanging beside the feet, and the body and head are a pixel higher, pushed up by
/// the beat. The shining eyes look straight ahead, the black feet hang below, the tail tip shows below on one side.
/// Attack 2 3 0 1 at 12 fps, the blow lands after all four (0.33 s): in 2 it rears up, both wings thrown up steeply and close together, the feet drawn
/// up apart; in 3 the wings are slammed down, the body rises and both feet shoot forward side by side with the talons spread, white as a flash; then
/// 0 1, one ordinary wing beat.
/// It only ever fights an adjacent enemy with its talons (actors/hero/abilities/huntress/SpiritHawk.java): no shot, no spell, no second attack.
sealed class SpiritHawkMoves : Moves {
	public SpiritHawkMoves() { Idle = new SpiritHawkIdle(); Attack = new SpiritHawkAttack(); }
}

/// The huntress' hawk, hovering: purple head, back and shoulders, blue breast, light blue flight feathers, shining cyan eyes.
/// Frames: 0 1 wings up and down, 2 rearing up with the wings high, 3 striking with white talons, 4-6 falling and fading from the
/// wing tips inwards, 7 empty.
///
/// Parts (the body of frame 0 is moved: wings raised, breast up by 32 degrees). Everything hangs on "torso"; there are no feet to plant, it hovers.
/// On both sides +x points OUTWARDS: the same numbers for R and L are mirror images.
///   torso         the whole bird, turning round the middle of its body, along level axes. pitch below 0 raises the breast further.
///   breast        for breathing: a copy of the upper breast, a little smaller and so inside at rest. Size 1.2..1.4 makes it swell out; 1 is at rest.
///   head          with eyes, brows, nape and beak, level axes, turns round the neck.
///   tail          the whole fan round its root. pitch above 0 raises its tip, below 0 lowers it; Size(1.3, 1, 1) spreads the fan, 0.8 closes it.
///   wingR/L       the whole wing round the shoulder, level axes: ROLL is the beat, above 0 down, below 0 up (frame 1: +38); yaw above 0 sweeps it back,
///                 below 0 forward; pitch is the twist: above 0 turns the front edge down, below 0 up. Holds the arm with its coverts.
///   secondR/L     in wing: the inner flight feathers as one flap; pitch above 0 lifts their ends (the air, on the way down), below 0 lowers them.
///   handR/L       in wing: the outer half from the wrist. Roll above 0 bends the tip down, below 0 up (frame 1: +42); yaw above 0 folds it back.
///   primR/L       in hand: the fan of its five long feathers. pitch above 0: ends down, below 0: up; yaw above 0 folds them back, below 0 spreads them.
///   legR/L        the thigh round the hip: pitch below 0 swings the leg forwards. shinR/L: from the knee. footR/L: with the talons, along the slant of
///                 the foot: pitch below 0 turns the soles forwards to grab; Size(1.3, 1, 1.3) spreads the talons.
///                 The legs are longer inside than they look: shin.Y and foot.Y down to -1.5 each stretch the leg without a gap, for the strike
///                 (there the original's leg is almost twice as long).
///   flashR/L      (hidden) in foot: the white talons of the strike, thicker, over the black ones: Show = 1 (between 0 and 1 the black ones show through: switch quickly).
///   hooksR/L      (hidden) in foot: long white claws, spread apart, beyond the toes of flash: show them together with it.
/// (Parts get a hair thicker with their number, so about 18 that show at rest are the most this body can have without looking different.)
sealed class SpiritHawkBody : Solid {
	struct Pose {
		/// Height of the middle of the body, how far it is thrust forwards, degrees its breast is raised, and the head bowed.
		public float Y, Z, Rear, Nod;
		/// Degrees: the arm of the wing raised, its hand raised on top of that, the hand swept back, the front edge tilted up. Long: length of the flight feathers.
		public float Arm, Hand, Sweep, Long, Tilt;
		/// Where the feet are, from the hips; degrees the toes point up; spread of the tail.
		public float FootY, FootZ, Toes, Fan;
	}

	static readonly Pose[] poses = {
		new Pose { Y = 7.5f, Rear = 32, Arm = 30, Hand = 14, Tilt = 40, Sweep = 6, Long = 1, FootY = -3, FootZ = 0.3f, Toes = -25, Fan = 15 },
		new Pose { Y = 8.5f, Rear = 28, Arm = -8, Hand = -28, Tilt = 35, Sweep = 12, Long = 1, FootY = -2.8f, FootZ = -0.3f, Toes = -35, Fan = 12 },
		new Pose { Y = 8, Z = -2, Rear = 50, Nod = 8, Arm = 48, Hand = 12, Tilt = 50, Sweep = 4, Long = 1, FootY = -2.6f, FootZ = 1.8f, Toes = 0, Fan = 18 },
		new Pose { Y = 8, Z = 4, Rear = 42, Nod = 12, Arm = -2, Hand = -26, Tilt = 30, Sweep = 20, Long = 1, FootY = -1.2f, FootZ = 5, Toes = 35, Fan = 20 },
		new Pose { Y = 6.5f, Rear = 12, Nod = 10, Arm = 45, Hand = 25, Tilt = 20, Sweep = 20, Long = 0.85f, FootY = -2.6f, FootZ = -1, Toes = -50, Fan = 10 },
		new Pose { Y = 4.5f, Rear = -8, Nod = 15, Arm = 28, Hand = 10, Tilt = 10, Sweep = 35, Long = 0.65f, FootY = -1.5f, FootZ = -2, Toes = -60, Fan = 7 },
		new Pose { Y = 2.6f, Rear = -4, Nod = 18, Arm = -8, Hand = -2, Tilt = 0, Sweep = 45, Long = 0.5f, FootY = -1, FootZ = -2, Toes = -60, Fan = 5 },
	};

	public override void Build(Sculptor s) {
		if (s.Column >= poses.Length) return; // nothing there in the original either
		var p = poses[s.Column];
		bool strike = s.Column == 3;
		Ink violet = s.At(6, 4), dark = s.At(7, 4), sky = s.At(2, 5), blue = s.At(6, 7), eye = s.At(7, 5), black = s.At(6, 9), white = s.At(53, 7);

		s.Move(0, p.Y, p.Z);
		s.Bone("torso");
		// ---- body: an egg, breast forwards and up
		s.Push();
		s.Turn(0, -p.Rear);
		s.Ball(0, 0, 0, 2.8f, 2.7f, 4.6f, (x, y, z) => y > 0.9f ? violet : y > 0.3f ? dark : blue);
		Breast(0);
		s.Pop();
		// The kit draws every later part a hair thicker. With parts the wings come first and the small feet last, or it would show at rest (from about the 20th on).
		if (s.Rigged) Sides(false, true);
		Tail(s, p, violet, dark, sky, blue);
		s.Push();
		s.Turn(0, -p.Rear);
		s.Move(0, 2, 4.6f);
		s.Turn(0, p.Rear + p.Nod); // held level
		s.Bone("head");
		Head(s, violet, dark, sky, blue, eye, black);
		s.End();
		s.Pop();
		Sides(true, !s.Rigged);
		if (s.Rigged) { // the same once more, a little smaller and so inside at rest, to swell when it breathes
			s.Push();
			s.Turn(0, -p.Rear);
			s.Move(0, 0.9f, 3);
			s.Bone("breast");
			s.Move(0, -0.9f, -3);
			Breast(0.4f);
			s.End();
			s.Pop();
		}
		s.End();

		void Breast(float less) => s.Ball(0, 0.9f, 3, 2.2f - less, 2.1f - less, 2.6f - less, (x, y, z) => z > 0.8f && y < 1 || y < 0 ? blue : violet);

		void Sides(bool legs, bool wings) {
			for (int side = -1; side <= 1; side += 2) {
				s.Push();
				if (side < 0) s.Mirror();
				if (legs) Leg(s, p, side > 0 ? right : left, blue, strike ? white : black, white);
				if (wings) Wing(s, p, side > 0 ? right : left, violet, dark, sky, blue);
				s.Pop();
			}
		}
	}

	/// A fan of five feathers with a dark band.
	static void Tail(Sculptor s, Pose p, Ink violet, Ink dark, Ink sky, Ink blue) {
		s.Push();
		s.Turn(0, -p.Rear);
		s.Move(0, 0.4f, -3.4f);
		s.Turn(0, p.Rear * 0.4f);
		s.Bone("tail");
		for (int i = -2; i <= 2; i++) Feather(s, i * 0.6f, i == 0 ? 0.3f : 0, 0, i * p.Fan, 6.8f - Math.Abs(i) * 0.5f, 2, sky, blue, dark, true);
		s.Ball(0, 0.4f, 0, 1.8f, 1.2f, 2.2f, violet);
		s.End();
		s.Pop();
	}

	sealed class Names {
		public readonly string Wing, Second, Hand, Prim, Leg, Shin, Foot, Flash, Hooks;
		public Names(string side) {
			Wing = "wing" + side; Second = "second" + side; Hand = "hand" + side; Leg = "leg" + side; Shin = "shin" + side; Foot = "foot" + side;
			Flash = "flash" + side; Hooks = "hooks" + side; Prim = "prim" + side;
		}
	}
	static readonly Names right = new Names("R"), left = new Names("L");

	static void Head(Sculptor s, Ink violet, Ink dark, Ink sky, Ink blue, Ink eye, Ink black) {
		s.Ball(0, 0.6f, 0, 2.3f, 2.2f, 2.7f, (x, y, z) => y < -0.9f ? blue : z > 0.6f && y < 0.7f ? dark : violet);
		for (int i = -1; i <= 1; i++) s.Limb(i * 0.8f, 1.2f, -1, i * 1.1f, i == 0 ? 0.9f : 0.3f, -3.2f, 1, 0.6f, i == 0 ? violet : dark); // ruffled nape
		for (int side = -1; side <= 1; side += 2) {
			s.Ball(side * 1.4f, 0.6f, 1.8f, 0.8f, 0.8f, 0.8f, eye);
			s.Limb(side * 0.6f, 1.35f, 2.5f, side * 1.9f, 1.75f, 1.1f, 0.6f, 0.6f, violet); // stern brows
		}
		// hooked beak
		s.Limb(0, 0.1f, 2.1f, 0, -0.1f, 3.6f, 1, 0.75f, sky);
		s.Box(0, -0.2f, 4.2f, 1, 1, 1.5f, black);
		s.Box(0, -1, 4.6f, 1, 1.2f, 0.75f, black);
	}

	static void Leg(Sculptor s, in Pose p, Names n, Ink blue, Ink claw, Ink white) {
		float hy = -1.6f, hz = -0.3f, ky = p.FootY * 0.5f, kz = p.FootZ * 0.5f;
		s.Push();
		s.Move(1.5f, hy, hz);
		s.Bone(n.Leg);
		s.Limb(0, 0, 0, 0.5f, ky, kz, 1.4f, 1, blue);
		s.Move(0.5f, ky, kz);
		s.Bone(n.Shin);
		s.Limb(-0.5f, -ky, -kz, 0, 0, 0, 0.7f, 0.7f, blue); // inside the thigh, for a longer leg
		s.Limb(0, 0, 0, 0.25f, ky, kz, 0.7f, 0.7f, blue);
		s.Move(0.25f, ky, kz);
		s.Turn(0, -p.Toes);
		s.Bone(n.Foot);
		s.Push();
		s.Turn(0, p.Toes);
		s.Limb(-0.25f, -ky, -kz, 0, 0, 0, 0.6f, 0.6f, blue); // inside the shin
		s.Pop();
		Talons(s, claw, 0);
		s.Bone(n.Flash, true); Talons(s, white, 0.5f); s.End();
		s.Bone(n.Hooks, true);
		for (int i = -1; i <= 1; i++) { // in an arc: out, then hooked down
			float far = i == 0 ? 0.7f : 0;
			s.Limb(i * 1.4f, 0.1f, 1.4f, i * 2.3f, 0, 3.4f + far, 0.6f, 0.45f, white);
			s.Limb(i * 2.3f, 0, 3.4f + far, i * 2.5f, -1.5f, 4.1f + far, 0.45f, 0.2f, white);
		}
		s.End();
		s.End(); s.End(); s.End();
		s.Pop();
	}

	static void Talons(Sculptor s, Ink claw, float more) {
		for (int i = -1; i <= 1; i++) {
			s.Limb(0, 0, 0, i * 1.3f, 0.1f, 1.4f, 0.55f + more, 0.5f + more, claw);
			s.Limb(i * 1.3f, 0.1f, 1.4f, i * 1.3f, -0.7f, 1.8f, 0.5f + more, 0.45f + more, claw);
		}
		s.Limb(0, 0, 0, 0, -0.5f, -1.2f, 0.55f + more, 0.5f + more, claw);
	}

	const float Arm = 4.2f, Hand = 2.2f;
	/// The arm of the wing and its coverts, and the hand and its; carve: takes their place out of the flight feathers, so that these do not cover them.
	static void Inner(Sculptor s, Ink violet, Ink dark, bool carve) {
		s.Carving = carve;
		s.Limb(-0.5f, 0, 0, Arm, 0, 0.8f, 1.3f, 1.1f, violet);
		for (int i = 0; i < 4; i++) Feather(s, 0.4f + i * 1.25f, 0.5f, 0.3f, 2 + i * 3, 3.1f, 1.7f, dark, violet, violet, false);
		s.Carving = false;
	}
	static void Outer(Sculptor s, Ink violet, Ink dark, bool carve) {
		s.Carving = carve;
		s.Limb(0, 0, 0, Hand, 0, -0.2f, 1.1f, 0.8f, violet);
		for (int i = 0; i < 3; i++) Feather(s, 0.5f + i * 0.8f, 0.5f, 0.2f, 14 + i * 24, 2.7f, 1.7f, dark, violet, violet, false);
		s.Carving = false;
	}

	static void Wing(Sculptor s, in Pose p, Names n, Ink violet, Ink dark, Ink sky, Ink blue) {
		s.Push();
		s.Move(1.6f, 1.6f, 1.2f);
		s.Bone(n.Wing);
		s.Turn(0, 0, -p.Arm);
		s.Turn(0, -p.Tilt); // the front edge up, so that the air is pushed down and forwards
		// secondaries, then the hand with its primaries spread like fingers; the coverts lie over their roots
		s.Bone(n.Second);
		for (int i = 0; i < 4; i++) Feather(s, 0.6f + i * 1.25f, 0, 0, 2 + i * 3, 5.6f * (0.5f + p.Long / 2), 1.7f, sky, blue, blue, false);
		Inner(s, violet, dark, true);
		s.End();
		Inner(s, violet, dark, false);
		s.Move(Arm, 0, 0.8f);
		s.Turn(p.Sweep, 0, -p.Hand);
		s.Bone(n.Hand);
		s.Push();
		s.Move(1.5f, 0, 0);
		s.Turn(130); // z along the middle one
		s.Bone(n.Prim);
		s.Turn(-130);
		s.Move(-1.5f, 0, 0);
		for (int i = 0; i < 5; i++) Feather(s, 0.5f + i * 0.5f, 0, 0, 12 + i * 16, (5.6f + (i > 0 && i < 4 ? 0.7f : 0)) * p.Long, 1.5f, sky, blue, blue, false);
		Outer(s, violet, dark, true);
		s.End();
		s.Pop();
		Outer(s, violet, dark, false);
		s.End(); s.End();
		s.Pop();
	}

	/// A flat feather from (x, y, z) backwards, turned outwards by so many degrees: one edge and the end have colours of their own.
	static void Feather(Sculptor s, float x, float y, float z, float outwards, float length, float width, Ink ink, Ink edge, Ink end, bool band) {
		s.Push();
		s.Move(x, y, z);
		s.Turn(180 - outwards);
		float half = width / 2;
		s.Fill(0, 0, length / 2, half, 0.5f, length / 2, (a, b, c) => {
			float left = length / 2 - c; // to the tip
			return left > half || a * a + (half - left) * (half - left) <= half * half;
		}, (a, b, c) => {
			float left = length / 2 - c;
			if (band ? left > 1 && left < 2.2f : left < 0.6f) return end;
			return a < -half + 0.5f && left < length - 2.2f ? edge : ink; // plain at the root, where it only makes specks
		});
		s.Pop();
	}
}
}
