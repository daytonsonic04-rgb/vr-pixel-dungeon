// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid bee = new BeeBody();
	static readonly Moves beeMoves = new BeeMoves();

	static partial void Sheet_bee(string key, int fx, int fy, ref CharLook l) {
		if (key != "bee") return;
		Give(ref l, bee);
		int f = fx / 16;
		if (f >= 7) l.Lift *= Math.Max(0, 10 - f) / 4f; // dead: down to the floor
		else { l.Moves = beeMoves; l.RestX = 0; }
	}
}

/// Original (BeeSprite): idle 0 1 1 0 2 2 at 12 fps, a loop of half a second: it never lands. Body and wings go against each other: wings half up,
/// then flat while the body is a pixel higher, half up again, then steep while the body is a pixel lower. Nothing else moves.
/// Attack 3 4 5 6 at 20 fps, the sting lands at 0.2 s: it jumps up by 2 px, and the abdomen, which hung behind, swings down and forwards under the
/// body until the sting points at the enemy; in the last frame the whole bee drops 3 px onto it. The eyes stay on the enemy all the while.
/// It only stings, and only from the next cell; nothing from afar, no other actions. Flying on (run) uses the idle's frames at 15 fps.
sealed class BeeMoves : Moves {
	public BeeMoves() { Idle = new BeeIdle(); Attack = new BeeAttack(); }
}

/// The golden bee: a dark head that is nearly all eyes, a furry golden chest and a striped abdomen with the sting. The original
/// shows it half from the front, the abdomen hanging behind.
/// Frames: 0-2 hovering, 3-6 stinging (the abdomen swings forward under the body), 7-10 dropping dead on its back.
/// Parts (R is +x; left ones are built mirrored, so the same numbers give the mirror image):
///   chest: the whole bee, turning round the middle of its chest, in level axes: hovering, leaning, rearing up. Everything below is in it.
///   thorax: only the fur of the chest, nothing hangs on it: breathing, by size.
///   tail1..tail6: the rings of the abdomen from the chest to the end, each in the one before and turning round that one's middle. NEGATIVE pitch curls
///     it down and forwards under the body (shared out about 22 24 20 16 10 8 %; the stinging frames have 20 to 80 degrees more than at rest). Sizes pass on to the rings behind.
///   sting: in tail6; -z drives it out (up to 1.8 px), +z draws it in.
///   head: with the eyes, round its own middle, in nearly level axes: give it the opposite of the chest's pitch to keep looking ahead. snout: in it.
///   feelerR/L, feelertipR/L: the antennae in two links.
///   legFR legMR legHR (front, middle, hind) and L, each with a shin: shinFR... NEGATIVE pitch swings a leg forwards, roll < 0 spreads it.
///   wingR/L the front pair, hindR/L the smaller hind pair: roll < 0 up, > 0 down (at rest 32 and 16 degrees up), yaw > 0 lays it back, pitch twists.
///   wingtipR/L, hindtipR/L: their outer halves, in the axes of the blade: roll bends, pitch twists.
sealed class BeeBody : Solid {
	struct Pose {
		/// Middle of the chest: up and forwards.
		public float Y, Z;
		/// The whole bee bows forwards; 180 is on its back.
		public float Bow;
		/// How far the abdomen is bent down and forwards, all its rings together.
		public float Curl;
		/// The wings over the horizontal: front and hind pair; and how far they are laid back.
		public float Wing, Hind, Swept;
		/// The legs swung forwards.
		public float Legs;
		public Pose(float y, float z, float bow, float curl, float wing, float hind, float swept, float legs) {
			Y = y; Z = z; Bow = bow; Curl = curl; Wing = wing; Hind = hind; Swept = swept; Legs = legs;
		}
	}

	static Pose Of(int frame) {
		switch (frame) {
			case 1: return new Pose(9.5f, 0, -8, 40, 2, -12, 12, -4);
			case 2: return new Pose(7.5f, 0, -8, 32, 58, 42, 12, 6);
			case 3: return new Pose(10, -2, -20, 55, 62, 46, 20, 15);
			case 4: return new Pose(11, -2.5f, -45, 70, 30, 14, 25, 35);
			case 5: return new Pose(11, 0.5f, -70, 85, 5, -10, 30, 45);
			case 6: return new Pose(10, 4, -72, 118, 60, 45, 35, 50);
			case 7: return new Pose(9, 0, 120, 50, 45, 30, 10, 20);
			case 8: return new Pose(7.5f, 0, 165, 55, 30, 15, 10, 30);
			case 9: return new Pose(5.5f, 0, 180, 60, 10, 0, 10, 35);
			case 10: return new Pose(3, 0, 180, 45, 0, 0, 10, 40);
			default: return new Pose(8.5f, 0, -8, 36, 32, 16, 12, 0);
		}
	}

	static readonly float[] Girth = { 2.7f, 3.5f, 3.8f, 3.5f, 2.8f, 1.8f };
	/// How the bend of the abdomen is shared out: most of it near the chest, so that the sting reaches far.
	static readonly float[] Bend = { 0.22f, 0.24f, 0.2f, 0.16f, 0.1f, 0.08f };

	static readonly string[] Rings = { "tail1", "tail2", "tail3", "tail4", "tail5", "tail6" },
		Legs = { "legHR", "legHL", "legMR", "legML", "legFR", "legFL" }, Shins = { "shinHR", "shinHL", "shinMR", "shinML", "shinFR", "shinFL" };

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink gold = s.At(5, 8), pale = s.At(5, 7), amber = s.At(4, 8), ochre = s.At(6, 8), brown = s.At(9, 8), edge = s.At(5, 10),
			black = s.At(6, 7), night = s.At(7, 6), soot = s.At(9, 6), shine = s.At(8, 6);
		Ink film = Sculptor.Glass(s.At(3, 5)), vein = Sculptor.Glass(s.At(9, 5));

		s.Move(0, p.Y, p.Z);
		s.Bone("chest");
		s.Turn(0, p.Bow);

		// ---- abdomen: rings, each bent a little further than the one before
		s.Push();
		s.Move(0, -0.2f, -1.6f);
		for (int i = 0; i < Girth.Length; i++) {
			s.Turn(0, -p.Curl * Bend[i]);
			s.Bone(Rings[i]);
			s.Move(0, 0, -1.2f);
			float r = Girth[i];
			bool stripe = (i & 1) == 0;
			Ink top = stripe ? brown : gold, under = stripe ? edge : amber;
			s.Ball(0, 0, 0, r, r * 0.95f, Math.Min(r, 2.2f), (x, y, z) => y < -r * 0.55f ? under : top);
		}
		s.Bone("sting");
		s.Limb(0, 0, 0.6f, 0, 0, -1, 0.7f, 0.9f, black); // its root, within the last ring
		s.Limb(0, 0, -1, 0, -0.2f, -3.8f, 0.9f, 0.5f, black);
		s.End();
		for (int i = 0; i < Girth.Length; i++) s.End();
		s.Pop();

		// ---- chest, with a collar of fur
		s.Bone("thorax");
		s.Ball(0, 0.3f, 0, 2.9f, 2.8f, 2.7f, (x, y, z) => y < -1.6f ? ochre : gold);
		s.Ball(0, 0.5f, 1.5f, 2.7f, 2.5f, 1.2f, (x, y, z) => y < -1.4f ? amber : pale);
		s.End();

		// ---- wings: thin, clear, with a darker rim
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			Wing(s, side > 0 ? "wingR" : "wingL", side > 0 ? "wingtipR" : "wingtipL", 1.1f, 2.5f, 0.7f, p.Swept - 4, p.Wing, 8.5f, 3, film, vein);
			Wing(s, side > 0 ? "hindR" : "hindL", side > 0 ? "hindtipR" : "hindtipL", 1.1f, 2.3f, -1.1f, p.Swept + 26, p.Hind, 6, 2.1f, film, vein);
			s.Pop();
		}

		// ---- head: two big shiny eyes with a golden brow between them
		s.Push();
		s.Move(0, 0.4f, 3.4f);
		s.Turn(0, -p.Bow * (Math.Abs(p.Bow) < 100 ? 0.85f : 0)); // keeps looking ahead
		s.Bone("head");
		s.Ball(0, 0, 0, 3.1f, 2.8f, 2.3f, (x, y, z) => y < -1.3f ? amber : gold);
		s.Push(); s.Move(0, -1.4f, 1); s.Bone("snout");
		s.Ball(0, -0.3f, 0.6f, 1, 0.9f, 1, brown);
		s.End(); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Ball(2.1f, 0.4f, 0.9f, 1.9f, 2.2f, 2.3f, (x, y, z) => y > 0.9f ? soot : y > -0.6f ? night : black);
			s.Move(1, 2.4f, 0.4f); s.Bone(side > 0 ? "feelerR" : "feelerL");
			s.Limb(0, 0, 0, 0.4f, 1.6f, 1, 0.5f, 0.5f, soot);
			s.Move(0.4f, 1.6f, 1); s.Bone(side > 0 ? "feelertipR" : "feelertipL");
			s.Limb(0, 0, 0, 0.9f, 0.4f, 2.3f, 0.5f, 0.45f, black);
			s.End(); s.End();
			s.Pop();
			s.Name('s', shine);
			s.Draw(Face.Front, "s", side * 2 - 0.5f, 1.9f);
		}
		s.End();
		s.Pop();

		// ---- legs, three pairs
		for (int side = -1; side <= 1; side += 2) for (int i = -1; i <= 1; i++) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(1.5f, -1.8f, i * 1.5f);
			s.Turn(0, -p.Legs - i * 16);
			int leg = (i + 1) * 2 + (side > 0 ? 0 : 1);
			s.Bone(Legs[leg]);
			s.Limb(0, 0, 0, 1.2f, -1.1f, 0.2f, 0.5f, 0.5f, soot);
			s.Move(1.2f, -1.1f, 0.2f); s.Bone(Shins[leg]);
			s.Limb(0, 0, 0, -0.3f, -1.4f, -0.5f, 0.5f, 0.4f, night);
			s.End(); s.End();
			s.Pop();
		}

		s.End();
	}

	static void Wing(Sculptor s, string name, string tip, float x, float y, float z, float back, float up, float length, float half, Ink film, Ink vein) {
		s.Push();
		s.Move(x, y, z);
		s.Turn(back, 0, -up);
		s.Bone(name);
		s.Turn(0, -32); // the front edge is the higher one
		Blade(s, length, half, false, film, vein);
		s.Move(length / 2, 0, 0);
		s.Bone(tip);
		s.Move(-length / 2, 0, 0);
		Blade(s, length, half, true, film, vein);
		s.End();
		s.End();
		s.Pop();
	}

	/// The inner or the outer half of a wing.
	static void Blade(Sculptor s, float length, float half, bool outer, Ink film, Ink vein) {
		s.Fill(length / 2, 0, 0, length / 2, 0.45f, half, (a, b, c) => {
			if (a >= 0 != outer) return false;
			float t = a / (length / 2), w = half * (float)Math.Sqrt(Math.Max(0, 1 - t * t)) * (0.75f + 0.25f * t);
			return Math.Abs(c) <= w;
		}, (a, b, c) => {
			float t = a / (length / 2), w = half * (float)Math.Sqrt(Math.Max(0, 1 - t * t)) * (0.75f + 0.25f * t);
			return Math.Abs(c) > w - 0.6f || t > 0.9f ? vein : film;
		});
	}
}
}
