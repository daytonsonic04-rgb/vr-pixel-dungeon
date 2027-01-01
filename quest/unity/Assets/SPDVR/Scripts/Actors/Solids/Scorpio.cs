// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid scorpio = new ScorpioBody();
	static readonly Moves scorpioMoves = new ScorpioMoves();

	static partial void Sheet_scorpio(string key, int fx, int fy, ref CharLook l) {
		if (key != "scorpio") return;
		Give(ref l, scorpio);
		if (fx < 5 * 17) { l.Moves = scorpioMoves; l.RestX = 0; } // 5 6 run, 7-10 die: frame by frame
	}
}

/// Original (ScorpioSprite, AcidicSprite: the same in both rows).
/// Idle 0 x8, 1 2 1 2 1 2 at 12 fps, 1.17 s: it stands quite still for 0.67 s; then the body with eyes and face sinks by a pixel while the claws stay
/// on the floor, and the tail nods: in 1 the bulb is still up (the tail is drawn out long), in 2 the bulb has come down after the body and a
/// pixel to the front. Three quick nods, 0.5 s: a lurking animal that bobs, its sting always hanging ready over its back.
/// Attack 0 3 4 at 15 fps, 0.2 s: claws and body stay as they are, only the tail acts. 3: the bulb tips up, so that the sting, which hung down, points level
/// at the target. 4: the tail whips out long over the head, the bulb far in front and lower, the sting level. When this is over a spear
/// (ScorpioShot) leaves it. zap is a copy of attack and is what the game plays: a scorpio never strikes at a neighbour (Scorpio.canAttack), it
/// backs off and shoots, so there is one attack and no other motion for close by.
sealed class ScorpioMoves : Moves {
	public ScorpioMoves() { Idle = new ScorpioIdle(); Attack = new ScorpioAttack(); }
	// Act.Zap falls back to Attack; All() lists both
}

/// A scorpion on eight legs: a plated body, two big claws in front, and a tail that arches over the back with a shining bulb and a sting.
/// The original shows it from the front. Frames: 0-2 idle, 3 4 attack (the tail strikes), 5 6 run, 7-10 die (it leaks green blood).
/// The second row is the acidic one, the same animal in green.
/// Moving parts (R at +x, L its mirror image: with the same numbers both sides do the same, yaw > 0 outwards):
///   trunk          all but the feet: bob, lunge and bow here, and Plant the eight legs. Pivot in the middle, 5 px up.
///     head         the head shield with the red eyes and the mouth; small turns only (up to 12 degrees)
///       fangR fangL   the two little jaws under the mouth
///     leg1R shin1R foot1R ... leg4R shin4R foot4R (and L)   1 is the foremost pair; p.Plant("leg1R", "shin1R", "foot1R")
///                  for all eight whenever the trunk moves (foot: only the place on the floor, it has no shape of its own)
///     armR foreR clawR (and L)   shoulder, elbow and wrist of the claws; p.Reach works. At rest the claws lie almost on the floor:
///                  when the trunk sinks or bows by more than half a px, lift them with arm pitch < 0 or Reach
///       fingerR fingerL   the inner finger: yaw < 0 opens the claw, > 0 closes it (at rest it is 14 degrees open)
///     abdomen      the three hind plates, and the tail with them: pitch > 0 lifts the tail end
///       tail1 ... tail6   the links from the root to the bulb, each inside the one before. All have the axes of the body: pitch > 0 curls the tail
///                    up and forwards over the back, whichever link it is; < 0 stretches it out behind; roll > 0 leans it to +x
///         bulb     the venom bulb with its white glint; pitch < 0 lifts the sting to point forwards (from rest about -50 to be level)
///           sting  the thorn; its own z points out of the tip, so Move z or Size z makes it thrust
///             venom (hidden)   a green drop at the tip, for the moment before the shot
sealed class ScorpioBody : Solid {
	struct Pose {
		/// Height of the body, and how far it lunges; bow of the body (degrees, nose down).
		public float Up, Ahead, Bow;
		/// The tail: direction of its first link (0 backwards, 90 up, 180 forwards), how much each link bends on, length of a link,
		/// how far it falls over to the side, and the direction of the sting.
		public float Tail, Curl, Link, Fall, Sting;
		/// How far the claws are open, pushed forwards and raised.
		public float Open, Reach, Raise;
		/// Legs: stride of the two sets of legs, how far they slide apart.
		public float Step, Splay;
		/// Green blood, 0 to 1.
		public float Blood;
	}

	static Pose Of(int frame) {
		var p = new Pose { Up = 5, Tail = 42, Curl = 30, Link = 2.9f, Sting = 250, Open = 14 };
		switch (frame) {
			case 1: p.Up = 4.5f; p.Open = 20; break;
			case 2: p.Up = 4.5f; p.Tail = 46; p.Curl = 31; p.Open = 8; break;
			case 3: p.Up = 5.5f; p.Ahead = -1; p.Tail = 32; p.Curl = 30; p.Link = 3; p.Sting = 215; p.Open = 30; p.Raise = 1.5f; break;
			case 4: p.Up = 4.5f; p.Ahead = 3; p.Tail = 116; p.Curl = 11; p.Link = 3.6f; p.Sting = 208; p.Open = 34; p.Reach = 1.5f; p.Raise = 0.5f; break;
			case 5: p.Step = 1.6f; p.Open = 24; p.Reach = 0.5f; break;
			case 6: p.Step = -1.6f; p.Up = 5.5f; p.Tail = 45; p.Open = 24; p.Reach = -0.5f; break;
			case 7: p.Up = 4.5f; p.Bow = 4; p.Fall = 12; p.Blood = 0.25f; break;
			case 8: p.Up = 3.8f; p.Splay = 0.8f; p.Fall = 35; p.Blood = 0.5f; p.Open = 8; break;
			case 9: p.Up = 3.2f; p.Splay = 1.6f; p.Fall = 62; p.Blood = 0.75f; p.Open = 4; break;
			case 10: p.Up = 2.8f; p.Splay = 2.2f; p.Fall = 84; p.Blood = 1; p.Open = 0; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink shell = s.At(7, 8), light = s.At(8, 9), edge = s.At(9, 12), dark = s.At(7, 7), shade = s.At(7, 10), mid = s.At(4, 14),
			white = s.At(7, 1), red = s.At(7, 11), mouth = s.At(8, 11), blood = s.At(s.FrameW * 10 + 6, 12), gore = s.At(s.FrameW * 10 + 7, 10);

		if (p.Blood > 0.6f) { s.Drum(1, 0.25f, 3, 0.5f, 7 * p.Blood, 7 * p.Blood, blood); s.Drum(-4, 0.25f, -3, 0.5f, 4.5f * p.Blood, 4.5f * p.Blood, blood); s.Drum(5, 0.25f, -3, 0.5f, 3 * p.Blood, 3 * p.Blood, blood); }

		s.Push(); s.Move(0, p.Up, p.Ahead); s.Bone("trunk"); s.Move(0, -p.Up, -p.Ahead);
		if (!s.Rigged) { Limbs(true, true); Middle(); }
		else { Middle(); Limbs(false, true); Limbs(true, false); } // the faces of later parts are a little larger: the thin legs last
		s.End(); s.Pop();

		void Limbs(bool legs, bool claws) {
			for (int side = -1; side <= 1; side += 2) {
				s.Push();
				if (side < 0) s.Mirror();
				for (int i = 0; legs && i < 4; i++) Leg(s, p, side, i, edge, dark);
				if (claws) Claw(s, p, side, shell, light, edge, dark, mid);
				s.Pop();
			}
		}
		void Middle() {
			s.Push();
			s.Move(0, p.Up, p.Ahead);
			s.Turn(0, p.Bow);
			s.Push(); s.Move(0, 0, -2); s.Bone("abdomen"); s.Move(0, 0, 2);
			for (int i = 3; i > 0; i--) Plate(s, i, shell, light, dark, shade);
			if (p.Blood == 0) Tail(s, p, shell, light, edge, dark, white, gore);
			s.End(); s.Pop();
			Plate(s, 0, shell, light, dark, shade);
			Head(s, shell, light, edge, red, mouth);
			if (p.Blood > 0) {
				s.Painting = true;
				s.Ball(1.5f, 2, 1, 5 * p.Blood, blood); s.Ball(-2, 2, -3, 3.5f * p.Blood, blood); s.Ball(2, 2.5f, -5, 2 * p.Blood, gore); s.Ball(-1, 2.5f, 2, 1.5f * p.Blood, gore);
				s.Painting = false;
			}
			if (p.Blood > 0) Tail(s, p, shell, light, edge, dark, white, gore); // over the blood
			s.Pop();
		}
	}

	/// The plates of the back, 0 to 3 from front to back, each a little over the next.
	static void Plate(Sculptor s, int i, Ink shell, Ink light, Ink dark, Ink shade) {
		float w = 4.4f - i * i * 0.2f, h = 2.7f - i * 0.25f;
		s.Fill(0, 0, -0.3f - i * 2, w, h, 1.5f, (x, y, z) => { float k = 0.9f - z * 0.07f; return y > -1.5f && x * x / (w * w) + y * y / (h * h) <= k * k; },
			(x, y, z) => y < -0.8f ? shade : z < -1 ? dark : Math.Abs(x) < 1.5f && y > 0 ? light : shell);
	}

	static void Head(Sculptor s, Ink shell, Ink light, Ink edge, Ink red, Ink mouth) {
		s.Push(); s.Move(0, 0, 1); s.Bone("head"); s.Move(0, 0, -1);
		s.Ball(0, 0, 2.6f, 4, 2.8f, 3.6f, (x, y, z) => y < -1 ? edge : y > 1.2f && Math.Abs(x) < 2.2f ? light : shell);
		// the face: two red eyes and the dark mouth between them
		s.Box(0, -0.25f, 5.5f, 2, 1.5f, 1.5f, mouth);
		for (int side = -1; side <= 1; side += 2) {
			s.Ball(side * 1.8f, 0.1f, 5.4f, 1, red);
			s.Push(); if (side < 0) s.Mirror();
			s.Move(0.9f, -1.3f, 5); s.Bone(side > 0 ? "fangR" : "fangL");
			s.Limb(0, 0, 0, -0.3f, -0.4f, 1.6f, 0.9f, 0.6f, edge);
			s.End(); s.Pop();
		}
		s.End(); s.Pop();
	}

	static readonly string[] legs = { "leg1", "leg2", "leg3", "leg4" }, shins = { "shin1", "shin2", "shin3", "shin4" }, feet = { "foot1", "foot2", "foot3", "foot4" };

	static void Leg(Sculptor s, in Pose p, int side, int i, Ink edge, Ink dark) {
		float step = ((i & 1) == 0 ? p.Step : -p.Step) * side, z = 2 - i * 1.7f, fan = 2.6f - i * 2.3f;
		float knee = p.Up + 1.6f - p.Splay * 1.3f, lift = Math.Max(0, step) * 0.6f, outwards = 6.2f + p.Splay * 0.5f, foot = 9 + p.Splay * 0.5f;
		string lr = side > 0 ? "R" : "L";
		float hz = z + p.Ahead, kx = outwards - 3, ky = knee + lift - (p.Up - 1), kz = z + fan * 0.35f + step * 0.5f + p.Ahead * 0.5f - hz,
			fx = foot - outwards, fy = 0.5f - knee, fz = z + fan + step - (hz + kz);
		s.Push(); s.Move(3, p.Up - 1, hz); s.Bone(legs[i] + lr);
		s.Limb(0, 0, 0, kx, ky, kz, 0.9f, 0.9f, dark);
		s.Move(kx, ky, kz); s.Bone(shins[i] + lr);
		s.Limb(0, 0, 0, fx, fy, fz, 0.8f, 0.7f, (x, y, d) => d < 1 ? dark : edge);
		s.Move(fx, fy, fz); s.Bone(feet[i] + lr); // only the place where it stands: the shin ends round
		s.End(); s.End(); s.End(); s.Pop();
	}

	static void Claw(Sculptor s, in Pose p, int side, Ink shell, Ink light, Ink edge, Ink dark, Ink mid) {
		float y = Math.Max(2.5f, p.Up - 2 + p.Raise), z = 6.5f + p.Ahead + p.Reach, ex = 7.4f, ez = 3.8f + p.Ahead + p.Reach * 0.5f;
		string lr = side > 0 ? "R" : "L";
		s.Push(); s.Move(3, p.Up - 0.5f, 3.5f + p.Ahead); s.Bone("arm" + lr);
		s.Limb(0, 0, 0, ex - 3, 0.8f, ez - 3.5f - p.Ahead, 1.1f, 1.2f, edge);
		s.Move(ex - 3, 0.8f, ez - 3.5f - p.Ahead); s.Bone("fore" + lr);
		s.Limb(0, 0, 0, 7 - ex, y - p.Up - 0.3f, z - 1 - ez, 1.2f, 1.2f, dark);
		s.Move(7 - ex, y - p.Up - 0.3f, z - 1 - ez); s.Bone("claw" + lr);
		s.Move(-0.25f, 0, 1);
		s.Ball(-0.25f, 0, 1, 2.5f, 2.25f, 3, (a, b, c) => b > 0.4f ? light : b < -1.2f ? edge : mid);
		s.Turn(-14);
		s.Push(); s.Move(1.2f, 0, 2.6f); s.Turn(p.Open * 0.5f);  // the fixed outer finger
		s.Limb(0, 0, 0, 0.6f, 0, 2.2f, 1.4f, 1.1f, shell); s.Limb(0.6f, 0, 2.2f, -0.6f, 0, 4.6f, 1.1f, 0.6f, edge);
		s.Pop();
		s.Push(); s.Move(-1.3f, 0, 2.6f); s.Turn(-p.Open); s.Bone("finger" + lr); // the inner one moves
		s.Limb(0, 0, 0, -0.5f, 0, 1.8f, 1, 0.9f, light); s.Limb(-0.5f, 0, 1.8f, 0.6f, 0, 3.8f, 0.9f, 0.6f, edge);
		s.End(); s.Pop();
		s.End(); s.End(); s.End(); s.Pop();
	}

	static readonly string[] links = { "tail1", "tail2", "tail3", "tail4", "tail5", "tail6" };

	static void Tail(Sculptor s, in Pose p, Ink shell, Ink light, Ink edge, Ink dark, Ink white, Ink gore) {
		const int Links = 6;
		s.Push();
		s.Move(0, 0.3f, -7.4f);
		s.Turn(0, 0, -p.Fall);
		float y = 0, z = 0, x = 0, a = p.Tail;
		for (int i = 0; i < Links; i++) {
			float nx = -2.2f * Sculptor.Sin((i + 1) * 180f / Links), ny = y + Sculptor.Sin(a) * p.Link, nz = z - Sculptor.Cos(a) * p.Link, r = 1.6f - i * 0.07f, k = Math.Max(0, 0.5f - (r + 0.15f) / p.Link);
			s.Move(x, y, z); s.Bone(links[i]); s.Move(-x, -y, -z);
			s.Limb(x, y, z, nx, ny, nz, 1, 1, dark);
			float mx = (x + nx) / 2, my = (y + ny) / 2, mz = (z + nz) / 2, ux = (nx - x) * k, uy = (ny - y) * k, uz = (nz - z) * k;
			s.Limb(mx - ux, my - uy, mz - uz, mx + ux, my + uy, mz + uz, r, r, shell);
			x = nx; y = ny; z = nz; a += p.Curl;
		}
		// the bulb and the sting
		s.Move(x, y, z); s.Bone("bulb");
		s.Turn(0, p.Sting - 180);
		s.Ball(0, 0, 1.4f, 2.1f, 2.1f, 2.6f, (b, c, d) => c > 1 && d > -1 && d < 0.3f && b < 0 && b > -1.2f ? white : c < -0.8f ? shell : light);
		s.Move(0, 0, 3.4f); s.Bone("sting");
		s.Limb(0, 0, 0, 0, -0.5f, 1.6f, 1.1f, 0.8f, edge);
		s.Limb(0, -0.5f, 1.6f, 0, -1.6f, 3.2f, 0.8f, 0.5f, dark);
		s.Move(0, -1.7f, 3.4f); s.Bone("venom", true);
		s.Ball(0, 0, 0.3f, 1, 1, 1.3f, gore);
		s.End(); s.End(); s.End();
		for (int i = 0; i < Links; i++) s.End();
		s.Pop();
	}
}
}
