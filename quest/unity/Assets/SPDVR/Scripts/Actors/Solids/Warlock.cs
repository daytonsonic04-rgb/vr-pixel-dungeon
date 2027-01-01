// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid warlock = new WarlockBody();
	static readonly Moves warlockMoves = new WarlockMoves();

	static partial void Sheet_warlock(string key, int fx, int fy, ref CharLook l) {
		if (key == "warlock") { Give(ref l, warlock); l.Moves = warlockMoves; l.RestX = 0; }
	}
}

/// Original (WarlockSprite, 12 x 15 px):
/// Idle: frames 0 0 0 1 0 0 1 1 at 2 per second, 4 s. He stands stooped with both hands hanging before his robe and looks half to the side; now and
/// then (after 1.5 s for half a second, after 3 s for a whole one) only his head moves: it turns to look straight at you. The body stays still.
/// Attack: frames 0 5 6 at 12 per second; the blow lands when they are over, 0.25 s. The right hand comes off the robe (5), then the whole upper body
/// shifts forwards and the bare right arm shoots out level at chest height (6), the palm against the foe. Only when he stands next to him.
/// Zap: the same frames, for everybody further away: a bolt of shadow (black and violet sparks) leaves at the very start, while the arm comes up, and
/// may weaken the hero's gear. So it has a motion of its own: close he strikes with the claw, from afar he casts.
/// Run 0 2 3 4 and die 0 7 8 8 9 10 stay frame by frame.
sealed class WarlockMoves : Moves {
	public WarlockMoves() { Idle = new WarlockIdle(); Attack = new WarlockAttack(); Zap = new WarlockZap(); }
}

/// A stooped dwarf with pale green skin: a horned skull as a helmet, a brown beard, a shaggy pale mantle over the shoulders and a purple
/// robe down to the floor. The original looks half to the right: the pale hump on the left is the mantle on his back.
/// Frames: 0 1 idle, 2-4 walking, 5 6 casting (also his blow), 7-10 sinking into a heap.
///
/// Moving parts (R at +x; what is indented hangs on the one above). L arm parts are MIRRORED: the same numbers give the mirror image, +x is outwards.
///   footR footL    on the floor by themselves; they stay when hips and robe move. No legs to plant: the robe hides them.
///   skirt          the robe from the knees down, pivot at its top (y 4), on the floor by itself: turn it to let the cloth swing, at most 4 degrees (more digs
///                  into the floor behind and shows that the feet have no legs)
///     hem          its lowest 2.5 px, pivot y 2, late after the skirt
///   hips           the robe above the knees, pivot at the waist (y 5.5): sinking, shifting weight (up to 1.5 px either way stays closed)
///     torso        chest; bows and turns at the waist
///       mantle     the fur over back and shoulders, pivot at the nape: swell it to breathe, let it slide late
///         furR furL furB   its lower fringe right, left, behind. Outwards: furR roll < 0, furL roll > 0 (not mirrored), furB pitch > 0; up to 35
///       shoulderR/L   the round fur cap; move it up or forwards to shrug or reach further
///         armR foreR handR (and L)   shoulder, elbow, wrist. Pitch < 0 lifts forwards. At rest the hand is already in front of
///                         him, so armR pitch -45 is level at chest height and -80 is before the face. Short: together 6 px
///           fingR1 fingR2 fingR3 thumbR (and L)   hooked claws that hang down; pitch -90..-150 opens them, Size y 1.3-1.6 makes them long
///           orb    HIDDEN, a ball of shadow before the right palm; wisp1 wisp2 wisp3 in it: HIDDEN sparks, pivot at its middle, so turning them lets them circle
///       head       face, nose, hair behind; pivot at the chin
///         helmet   the horned skull with the eye holes: can rattle and slip a little
///           glare  HIDDEN violet light in the eye holes
///         beard    moustache and beard, pivot at the mouth: pitch < 0 swings it forwards, moving it down a little = he speaks
///           beardTip   its end, late after the beard
sealed class WarlockBody : Solid {
	struct Pose {
		/// Upper body: up or down, bowing forwards, turning to +x. Head: nodding down, turning.
		public float Up, Bow, Twist, Nod, Look;
		/// How far each foot is ahead (right, left), and lifted.
		public float StepR, StepL, LiftR, LiftL;
		/// The hands, from the shoulder: outwards, up, forwards. Cast: the right palm is turned up against the foe, fingers spread.
		public float RX, RY, RZ, LX, LY, LZ;
		public bool Cast;
	}

	static Pose Of(int f) {
		var p = new Pose { Bow = 6, RX = 1.5f, RY = -4, RZ = 3.6f, LX = 1.5f, LY = -4, LZ = 3.6f };
		switch (f) {
			case 1: p.Nod = -9; p.Look = 10; p.Up = 0.25f; p.RY = p.LY = -3.6f; p.RX = p.LX = 1.9f; break;
			case 2: p.Up = 1; p.StepR = 2; p.StepL = -2.6f; p.LiftL = 1; p.Twist = -7; p.RZ = 2; p.LZ = 4.8f; break;
			case 3: p.Up = 0.5f; p.LiftR = 0.5f; break;
			case 4: p.Up = 1; p.StepL = 2; p.StepR = -2.6f; p.LiftR = 1; p.Twist = 7; p.LZ = 2; p.RZ = 4.8f; break;
			case 5: p.Bow = -3; p.Twist = 16; p.RX = 2.6f; p.RY = 0.5f; p.RZ = 0.8f; p.LX = 1; p.LZ = 4.5f; p.Cast = true; break;
			case 6: p.Bow = 13; p.Twist = -14; p.Nod = -8; p.RX = -0.6f; p.RY = 1.6f; p.RZ = 8; p.LX = 2.6f; p.LY = -3.4f; p.LZ = -1; p.Cast = true; break;
			case 7: p.Up = -1.2f; p.Bow = 10; p.Nod = 6; p.RZ = p.LZ = 2.5f; break;
			case 8: p.Up = -2.4f; p.Bow = 16; p.Nod = 10; p.RX = p.LX = 2.5f; p.RZ = p.LZ = 2.5f; break;
			case 9: p.Up = -4; p.Bow = 32; p.Nod = 8; p.RX = p.LX = 3; p.RY = p.LY = -3; p.RZ = p.LZ = 2.5f; break;
			case 10: p.Up = -5.5f; p.Bow = 62; p.Nod = -12; p.RX = p.LX = 3.5f; p.RY = p.LY = 0; p.RZ = p.LZ = 2.5f; break;
		}
		return p;
	}

	/// 0 at the middle of each of n tufts round the body, 1 between them.
	static float Tuft(float x, float z, int n, float shift) {
		double t = Math.Atan2(x, z) / (2 * Math.PI) * n + shift;
		return (float)Math.Abs(t - Math.Round(t)) * 2;
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink purple = s.At(6, 10), shade = s.At(4, 12), fold = s.At(1, 12), hem = s.At(9, 13), under = s.At(5, 14),
			skin = s.At(8, 5), dim = s.At(8, 9), deep = s.At(9, 9), face = s.At(6, 5),
			fur = s.At(2, 7), gloss = s.At(1, 6), strand = s.At(3, 7);

		// ---- feet and the robe
		for (int side = -1; side <= 1; side += 2) {
			float step = side > 0 ? p.StepR : p.StepL, lift = side > 0 ? p.LiftR : p.LiftL;
			s.Push(); s.Move(side * 2.3f, 0.8f + lift, 3.6f + step); s.Bone(side > 0 ? "footR" : "footL");
			s.Ball(0, 0, 0, 1.4f, 1, 2, (x, y, z) => z > 1 ? dim : deep);
			s.End(); s.Pop();
		}
		float waist = Math.Max(2, 6.5f + p.Up), wide = 4.5f + Math.Max(0, 6.5f - waist) * 0.28f, drift = (p.StepR + p.StepL) * 0.2f;
		void Robe(float from, float to) => s.Fill(0, waist / 2, 0, wide + 1, waist / 2, wide + 1, (x, y, z) => {
			if (y + waist / 2 < from || y + waist / 2 > to) return false;
			float v = 0.5f - y / waist, r = 3.3f + (wide - 3.3f) * v - Tuft(x, z, 9, 0) * 0.5f * v;
			z -= drift * v;
			return x * x + z * z <= r * r;
		}, (x, y, z) => {
			float low = y + waist / 2, t = Tuft(x, z, 9, 0);
			if (low < 0.5f) return under;
			if (low < 1) return hem;
			return t > 0.72f ? fold : low < 3 && t > 0.3f ? shade : purple;
		});
		s.Push(); s.Move(0, 4, 0); s.Bone("skirt"); s.Move(0, -4, 0);
		Robe(1.5f, 5);
		s.Move(0, 2, 0); s.Bone("hem"); s.Move(0, -2, 0);
		Robe(0, 2.5f);
		s.End(); s.End(); s.Pop();
		s.Push(); s.Move(0, 5.5f, 0); s.Bone("hips"); s.Move(0, -5.5f, 0);
		Robe(3, 99);

		// ---- upper body
		s.Push();
		s.Move(0, 5.5f + p.Up, 0);
		s.Turn(p.Twist, p.Bow);
		s.Bone("torso");
		s.Ball(0, 1.8f, 0, 3.4f, 3.4f, 3, (x, y, z) => Math.Abs(x) < 0.5f ? fold : purple);

		// ---- head. In the rig it comes before the arms: each part is drawn a hair larger than the one before, and the eye holes must not close
		void Top() {
			s.Push();
			s.Move(0, 3.2f, 1.6f);
			s.Turn(p.Look - p.Twist, p.Nod - p.Bow * 0.7f);
			s.Bone("head");
			Head(s, face, dim, skin);
			s.End();
			s.Pop();
		}
		if (s.Rigged) Top();

		// the mantle: two layers of tufts, open in front
		void Mantle(int piece) => s.Fill(0, 2.2f, -0.6f, 5.6f, 3.6f, 5.4f, (x, y, z) => {
			float v = (3.4f - y) / 6.2f, t = Tuft(x, z, 11, 0.5f);
			if (v < 0 || v > 1 - t * 0.2f) return false;
			if (piece == 0 ? v > 0.62f : v < 0.45f) return false;
			if (piece > 0) { // the fringe: a shell in three pieces which overlap a little
				float w = (float)(Math.Atan2(x, -z) * 180 / Math.PI); // 0 behind, 90 at +x
				if (piece == 3 ? Math.Abs(w) > 52 : (piece == 1 ? w : -w) < 44) return false;
				if (x * x + z * z < 2.5f * 2.5f) return false;
			}
			if (z > 0 && Math.Abs(x) < 1 + v * 1.6f) return false;
			float r = 2.3f + 2.7f * (float)Math.Sqrt(Math.Min(1, v * 1.7f)) - (v > 0.55f ? 0.35f : 0) - t * 0.3f;
			return x * x + z * z <= r * r;
		}, (x, y, z) => {
			float v = (3.4f - y) / 6.2f, t = Tuft(x, z, 11, 0.5f), q = Tuft(x, z, 11, 0);
			if (v > 0.9f - t * 0.2f) return deep;
			if (v > 0.8f - t * 0.2f) return strand;
			if (v > 0.55f) return t > 0.75f ? strand : fur;
			if (v > 0.47f - q * 0.12f) return strand;
			return v < 0.2f ? gloss : fur;
		});
		s.Push(); s.Move(0, 3, -0.6f); s.Bone("mantle"); s.Move(0, -3, 0.6f);
		Mantle(0);
		for (int i = 1; i <= 3; i++) {
			float px = i == 1 ? 3.6f : i == 2 ? -3.6f : 0, pz = i == 3 ? -4.2f : -0.6f;
			s.Push(); s.Move(px, 0.4f, pz); s.Bone(i == 1 ? "furR" : i == 2 ? "furL" : "furB"); s.Move(-px, -0.4f, -pz);
			Mantle(i);
			s.End(); s.Pop();
		}
		s.End(); s.Pop();

		// ---- arms, bare, out of the mantle
		for (int side = -1; side <= 1; side += 2) {
			bool cast = p.Cast && side > 0;
			float hx = side > 0 ? p.RX : p.LX, hy = side > 0 ? p.RY : p.LY, hz = side > 0 ? p.RZ : p.LZ;
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(3.7f, 3, 0.2f);
			float ex = hx * 0.5f + 0.9f, ey = hy * 0.5f - 0.8f, ez = hz * 0.45f - 0.3f;
			string k = side > 0 ? "R" : "L";
			s.Bone("shoulder" + k);
			s.Bone("arm" + k);
			bool rigged = s.Rigged;
			s.Limb(0, 0, 0, ex, ey, ez, 1.3f, 1.1f, (x, y, z) => rigged && x * x + y * y + z * z is float q && q > 2 && q < 3.6f ? Ink.None : skin); // just under the fur cap it is left out, or it would show through
			s.Move(ex, ey, ez); s.Bone("fore" + k);
			s.Limb(0, 0, 0, hx - ex, hy - ey, hz - ez, 1.1f, 0.9f, (x, y, z) => y < -0.3f ? deep : skin);
			s.Move(hx - ex, hy - ey, hz - ez); s.Bone("hand" + k);
			if (cast) { // the palm forwards, five fingers up and out
				s.Ball(0, 0.4f, 0.4f, 1.5f, 1.5f, 0.9f, (x, y, z) => z > 0.3f ? skin : deep);
				for (int i = -1; i <= 1; i++) s.Limb(i * 0.9f, 1.3f, 0.6f, i * 1.6f, 3.1f - Math.Abs(i) * 0.4f, 1.3f, 0.65f, 0.6f, deep);
				s.Limb(-1, 0.2f, 0.6f, -2.4f, 0.8f, 1.4f, 0.65f, 0.6f, deep);
			} else {
				s.Ball(0, -0.2f, 0.3f, 1.4f, 1.2f, 1.3f, deep);
				for (int i = -1; i <= 1; i++) { // hooked fingers
					s.Push(); s.Move(i * 0.9f, 0.2f, 1.1f); s.Bone("fing" + k + (i + 2));
					s.Limb(0, 0, 0, i * 0.2f, -1.1f - (i == 0 ? 0.4f : 0), 0.4f, 0.6f, 0.6f, i == 0 ? skin : deep);
					s.End(); s.Pop();
				}
				s.Push(); s.Move(-1, 0.3f, 0.5f); s.Bone("thumb" + k);
				s.Limb(0, 0, 0, -0.7f, -0.3f, 1, 0.6f, 0.6f, dim);
				s.End(); s.Pop();
			}
			if (side > 0) Shadow(s);
			s.End(); s.End(); s.End();
			s.Ball(0.1f, 0, 0, 1.9f, 1.8f, 1.9f, (x, y, z) => y < -1 ? strand : y > 0.9f ? gloss : fur); // the mantle over the shoulder
			s.End();
			s.Pop();
		}

		if (!s.Rigged) Top();
		s.End(); // torso
		s.Pop();
		s.End(); // hips
		s.Pop();
	}

	/// What he casts: the black and violet of the original's sparks of shadow, before the right palm. Only a motion shows it.
	static void Shadow(Sculptor s) {
		Ink black = s.At(6, 4), violet = s.At(6, 10), night = s.At(5, 14);
		s.Push(); s.Move(0, -0.2f, 3.4f); s.Bone("orb", true);
		s.Ball(0, 0, 0, 1.8f, 1.8f, 1.8f, (x, y, z) => { float w = (float)Math.Sin(x * 2.1f + y * 1.3f) + (float)Math.Sin(z * 2.3f - y * 1.7f); return w > 0.7f ? violet : w > 0 ? night : black; });
		for (int i = 0; i < 3; i++) {
			s.Push(); s.Turn(i * 120, 0, i * 35 - 35); s.Bone("wisp" + (i + 1), true);
			s.Limb(2.7f, 0, 0, 2.3f, 0.2f, -1.6f, 0.7f, 0.35f, (x, y, z) => z < 0.5f ? violet : night);
			s.End(); s.Pop();
		}
		s.End(); s.Pop();
	}

	/// From the chin (y = 0) up; the beard hangs below.
	static void Head(Sculptor s, Ink face, Ink dim, Ink skin) {
		Ink bone = s.At(5, 2), pale = s.At(5, 4), worn = s.At(3, 3), horn = s.At(2, 2), eye = s.At(6, 4), brown = s.At(6, 7), dark = s.At(4, 7);
		// hair behind, the face, the beard
		s.Ball(0, 0.9f, -0.5f, 2.5f, 2.2f, 2.6f, dark);
		s.Ball(0, 1.2f, 0.5f, 2.6f, 1.8f, 2.6f, (x, y, z) => Math.Abs(x) > 1.8f ? dim : face);
		s.Ball(0, 1.5f, 3.1f, 0.8f, 0.7f, 0.8f, skin);
		s.Carving = true; s.Box(1.25f, 2.75f, 3.2f, 1.5f, 1.5f, 1.4f, eye); s.Box(-1.25f, 2.75f, 3.2f, 1.5f, 1.5f, 1.4f, eye); s.Carving = false; // the face gives way to the eye holes of the helmet too
		void Beard(float from, float to) => s.Fill(0, -1, 2, 2.8f, 2.4f, 1.9f, (x, y, z) => {
			float v = (2.4f - y) / 4.8f, w = v < 0.6f ? 2.7f : 2.7f - (v - 0.6f) * 3.2f;
			if (y < from || y > to) return false;
			if (y > 1.3f && Math.Abs(x) < 1.9f) return false; // the moustache ends under the nose
			return Math.Abs(x) <= w && x * x / (w * w) + z * z / 3.4f <= 1.05f;
		}, (x, y, z) => {
			float v = (2.4f - y) / 4.8f, w = v < 0.6f ? 2.7f : 2.7f - (v - 0.6f) * 3.2f, a = Math.Abs(x);
			if (y < -1.7f) return dark;
			if (z < 0.3f) return z < -0.2f && z > -1.3f && y < 1.2f ? brown : dark; // a strand on the side too
			return a > w - 0.5f || a > 0.9f && a < 1.5f && y < 0.2f ? dark : brown; // three strands
		});
		s.Push(); s.Move(0, 0.8f, 1.6f); s.Bone("beard"); s.Move(0, -0.8f, -1.6f);
		Beard(-1, 99);
		s.Move(0, -1.2f, 1.8f); s.Bone("beardTip"); s.Move(0, 1.2f, -1.8f);
		Beard(-99, 0);
		s.End(); s.End(); s.Pop();

		// the skull: a high dome, hollow eyes, cheekbones at the sides
		s.Push(); s.Move(0, 2.6f, 0); s.Bone("helmet"); s.Move(0, -2.6f, 0);
		s.Ball(0, 3.7f, 0, 3.2f, 2.9f, 3.3f, (x, y, z) => y < -1.9f ? Ink.None : y < -0.4f ? Math.Abs(x) > 2.3f || z < -1 ? worn : pale : z < -2.2f && Math.Abs(x) < 0.5f ? worn : bone);
		s.Box(0, 2.5f, 1.7f, 5.5f, 1.5f, 3, (x, y, z) => Math.Abs(x) > 2.3f ? worn : pale, 0.7f);
		for (int side = -1; side <= 1; side += 2) {
			s.Carving = true; s.Box(side * 1.25f, 2.75f, 3.2f, 1.5f, 1.5f, 1.4f, eye); s.Carving = false;
			s.Box(side * 1.25f, 2.75f, 2.3f, 1.5f, 1.5f, 0.6f, eye);
			s.Push();
			if (side < 0) s.Mirror();
			s.Limb(2.6f, 4, 0, 4.1f, 4.3f, 0.1f, 1.1f, 0.95f, horn);
			s.Limb(4.1f, 4.3f, 0.1f, 4.5f, 6.4f, 0.5f, 0.95f, 0.6f, horn);
			s.Pop();
		}
		s.Push(); s.Move(0, 2.75f, 2.6f); s.Bone("glare", true);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.25f, 0, 0, 1, 1, 0.5f, s.At(6, 10));
		s.End(); s.Pop();
		s.End(); s.Pop();
	}
}
}
