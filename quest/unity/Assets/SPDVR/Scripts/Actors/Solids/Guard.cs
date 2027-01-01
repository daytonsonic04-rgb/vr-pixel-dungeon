// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid guard = new GuardBody();
	static readonly Moves guardMoves = new GuardMoves();

	static partial void Sheet_guard(string key, int fx, int fy, ref CharLook l) {
		if (key == "guard") { Give(ref l, guard); l.Moves = guardMoves; l.RestX = 0; }
	}
}

/// Original (GuardSprite, Guard), always with bare steel fists:
/// Idle 0 0 0 1 0 0 1 1 at 2 fps (4 s): he stands like a post and turns only his helmet: a short look to his other side after 1.5 s, back after half a
/// second, and a long one from 3 s on.
/// Attack 8 9 10 at 12 fps, the blow lands at 0.25 s, only at one who stands next to him: he steps wide with both fists out to the sides, cocks the near
/// fist (his L, left in the picture) up beside the helmet, and drives it across in front of his chest, leaning into it over a long back leg.
/// Chain, once in his life, at one who is 2 to 4 cells away: the original has no frames for it (he stands in frame 0 or 1) and calls his line while a chain flies
/// out of him at once, needs 0.2 s + 0.05 s a cell, and then jerks the victim to him. The game draws that long chain itself; ours is the piece at the fist.
/// The game gives no sign on the sprite for it: whoever sees the chain fly has to ask for Act.Zap.
sealed class GuardMoves : Moves {
	public GuardMoves() { Idle = new GuardIdle(); Attack = new GuardAttack(); Zap = new GuardChain(); }
	/// He only ever strikes at who is next to him, so a strike is never the chain.
	public override Motion For(Act a, int column, bool far) => base.For(a, column, far && a != Act.Attack);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() { yield return ("idle", Idle); yield return ("attack", Attack); yield return ("zap", Zap); }
}

/// The prison guard: a big steel helmet with a dark comb and a window for the eyes, steel plates, brass shoulders and gauntlets. The original shows him half
/// turned: the dark strip left of the face is the side of the helmet. He fights with his fists there, so he has no weapon; the chain he throws is
/// wound round his belt and hangs in a loop behind, which the original leaves out.
/// Parts: those of Figure (legR shinR footR, torso, armR foreR handR, the same with L, head); L is the fist that strikes. And:
///   flapR flapL    in the torso: the two halves of the plate skirt, hinged at the belt: negative pitch lifts them forwards, when a thigh comes up or they swing late
///   loop           in the torso: the chain that hangs behind from the belt: positive pitch swings it back and up, roll rocks it. Show = 0 while it is thrown
///   eyes           in the head: the pupils; X up to 0.5 px either way is a glance, Size(1, 0.15f, 1) a blink
///   cast           hidden, in handL: the thrown chain, 12 px, with an iron shackle at its end. Show = 1 to have it, Size along z pays it out of the fist or takes
///                  it in. At rest it lies forwards, level; pitch 62 makes it go straight on from the forearm.
/// Each part makes all later ones a little larger (Push in Sculptor.SolidQuad), and the film then says that the big helmet looks different: so as few as
/// possible come before the head, and flaps and loop after it.
/// Frames: 0 1 idle, 2-7 running, 8-10 striking, 11-14 dying: the face goes grey, drips out of the helmet and leaves it empty; he stays on his feet.
sealed class GuardBody : Solid {
	// ---- poses
	static Figure Pose(int f) {
		var p = new Figure { LegLength = 3.8f, HipGap = 1.8f, TorsoHeight = 5, ShoulderWidth = 4, ArmLength = 5, NeckHeight = -0.3f };
		p.RightArm = p.LeftArm = new Figure.Arm(2, 9, 26);
		p.RightLeg = p.LeftLeg = new Figure.Leg(0, 5);
		if (f == 1) { p.HeadTurn = -9; p.HeadBow = 2; p.RightArm.Raise = p.LeftArm.Raise = 2; }
		else if (f >= 2 && f <= 7) {
			float a = (f - 2) * 60, swing = Sculptor.Sin(a), pass = Sculptor.Cos(a); // the right leg is in front at 90, and comes forward round 0
			p.RightLeg = new Figure.Leg(swing * 42, 2, 8 + Math.Max(0, pass) * 55);
			p.LeftLeg = new Figure.Leg(-swing * 42, 2, 8 + Math.Max(0, -pass) * 55);
			p.RightArm = new Figure.Arm(-swing * 42, 12, 55); p.LeftArm = new Figure.Arm(swing * 42, 12, 55);
			p.Bow = 9; p.HeadBow = -9; p.Twist = -swing * 9; p.HeadTurn = swing * 9;
			p.Crouch = Math.Abs(swing) * 0.7f;
		} else if (f == 8) { // both fists out, drawing back
			p.LeftArm = new Figure.Arm(-35, 38, 75); p.RightArm = new Figure.Arm(35, 30, 60);
			p.LeftLeg = new Figure.Leg(-14, 8); p.RightLeg = new Figure.Leg(14, 8, 6); p.Twist = -18; p.HeadTurn = 18;
		} else if (f == 9) { // the fist beside the helmet
			p.LeftArm = new Figure.Arm(112, 34, 75); p.RightArm = new Figure.Arm(45, 24, 60);
			p.LeftLeg = new Figure.Leg(-18, 8); p.RightLeg = new Figure.Leg(18, 8, 8); p.Twist = -24; p.HeadTurn = 22; p.Bow = -5;
		} else if (f == 10) { // and the blow
			p.LeftArm = new Figure.Arm(108, -4, 2); p.RightArm = new Figure.Arm(-30, 22, 70);
			p.LeftLeg = new Figure.Leg(-32, 6); p.RightLeg = new Figure.Leg(32, 6, 22); p.Twist = 30; p.HeadTurn = -26; p.Bow = 16; p.HeadBow = -10; p.Crouch = 0.6f;
		} else if (f >= 13) p.LegLength = 2.9f; // he stands to the end, a pixel lower
		return p;
	}

	public override void Build(Sculptor s) {
		int f = s.Column; if (f > 14) f = 0;
		Ink light = s.At(5, 3), steel = s.At(5, 4), mid = s.At(1, 10), low = s.At(6, 9), dark = s.At(4, 2), black = s.At(3, 3), comb = s.At(6, 1),
			brass = s.At(2, 9), shine = s.At(3, 9), glint = s.At(4, 9), bronze = s.At(10, 9);
		bool dying = f >= 11, empty = f >= 13;
		Ink skin = s.At(5, 5), pale = s.At(5, 6), eye = s.At(6, 5), ash = s.At(11 * 12 + 5, 5), bone = s.At(11 * 12 + 5, 6), hollow = s.At(11 * 12 + 6, 5);
		if (dying) { skin = ash; pale = bone; eye = hollow; }

		var p = Pose(f);
		bool still = f > 0; // only frame 0 is ever moved part by part
		p.Torso = b => {
			if (still) b.Drum(0, 0.3f, 0, 2.2f, 3.7f, 3.2f, (x, y, z) => Math.Abs(x) < 0.5f ? black : y < -0.6f ? low : mid, 0.8f); // skirt of plates, see Skirt
			b.Ball(0, 3.1f, 0, 4, 2.9f, 3, (x, y, z) => y < -1 ? steel : z > 0 && y > 0.6f || y > 1.6f ? light : steel);    // breastplate and back
			b.Drum(0, 1.5f, 0, 2, 3.7f, 3.7f, black, 0.84f);                                                          // belt
			for (int i = 0; i < 12; i++) { // the chain round it
				float a = (i + 0.5f) * 360 / 12;
				b.Box(Sculptor.Sin(a) * 3.8f, 1.5f, Sculptor.Cos(a) * 3.2f, 1, 1, 1, light);
			}
			if (still) Loop(b, light, dark);
			b.Box(0, 1.5f, 3.4f, 2, 2, 1.4f, (x, y, z) => y > 0 ? shine : brass);
			b.Drum(0, 5, 0, 1.2f, 2.9f, 2.6f, low, 0.9f);                                                             // collar
			b.Name('l', low); b.Name('d', dark); b.Name('s', light);
			b.Draw(Face.Front, "l/l/l/l", -0.25f, 4.2f, 0.5f);                                                          // the ridge of the breastplate
			b.Draw(Face.Back, "l.......l/.l.....l./..lllll../....l..../....l....", -2.25f, 4.6f, 0.5f);
		};
		p.UpperArm = (b, side, n) => {
			b.Limb(0, 0, 0, 0, -n, 0, 1.3f, 1.2f, mid);
			b.Ball(side * 0.2f, 0.2f, 0, 1.9f, 1.6f, 2.1f, (x, y, z) => y > 1 ? glint : y > 0.1f ? shine : y > -0.8f ? brass : bronze);
		};
		p.Forearm = (b, side, n) => {
			b.Ball(0, 0, 0, 1.3f, dark);
			b.Limb(0, 0, 0, 0, -n + 1, 0, 1.3f, 1.3f, steel);
			b.Box(0, -n + 0.7f, 0, 2.9f, 1, 2.9f, bronze, 0.5f);
		};
		p.Hand = (b, side) => {
			b.Box(0, -0.6f, 0.1f, 2.1f, 2.2f, 2.5f, (x, y, z) => y < -0.4f ? brass : shine, 0.6f);
			b.Box(-side * 0.8f, -0.4f, 1, 1, 1, 1.2f, bronze);                                               // thumb
			if (side < 0) Cast(b, light, dark, steel);
		};
		p.Thigh = (b, side, n) => b.Limb(0, 0, 0, 0, -n, 0, 1.6f, 1.4f, mid);
		p.Shin = (b, side, n) => {
			b.Limb(0, 0, 0, 0, -n + 1.5f, 0, 1.4f, 1.4f, low);
			b.Ball(0, 0, 0.8f, 1.1f, 1, 1, steel);                                                                       // knee
		};
		p.Foot = (b, side) => {
			b.Box(0, 0.9f, 0.6f, 2.8f, 1.8f, 4.2f, (x, y, z) => z > 0.9f && y > 0.3f ? dark : black, 0.7f);
		};
		p.Head = b => {
			Helmet(b, light, steel, low, dark, black, comb, brass, skin, pale, eye, bone, empty, f == 12 ? 2 : f >= 13 ? 3 : 0);
			if (still) return;
			// Ends the head here, to add to the torso what should come after it (see above); Figure ends the last one, a flap.
			b.End(); b.Move(0, -p.TorsoHeight - p.NeckHeight, 0);
			Loop(b, light, dark);
			Skirt(b, mid, low, black);
		};
		p.Build(s);
	}

	static void Helmet(Sculptor s, Ink light, Ink steel, Ink low, Ink dark, Ink black, Ink comb, Ink brass, Ink skin, Ink pale, Ink eye, Ink bone, bool empty, int drip) {
		s.Box(0, 3.6f, 0, 7.6f, 7.2f, 7.6f, (x, y, z) => {
			if (y > 2.8f) return steel;
			if (y > 1.1f) return z < -2.6f ? steel : light;             // the brow band, all round
			if (y < -3) return dark;
			if (z < 2.2f && Math.Abs(y + 1.2f) < 0.3f) return low;       // where skull and neck plate meet
			return z > 0 && y < -1.1f && y > -2.2f ? light : steel;        // upper edge of the chin plate
		}, 1.8f);
		// the window: a dark frame, the face lies behind it
		s.Painting = true; s.Box(0, 3.5f, 3.5f, 6.2f, 3, 2, dark); s.Painting = false;
		s.Carving = true; s.Box(0, 3.5f, 4, 5, 2, 2, dark); s.Carving = false;
		s.Box(0, 3.5f, 2.5f, 5, 2, 1, (x, y, z) => empty ? black : y > 0 ? skin : pale);
		if (!empty) {
			s.Push(); s.Move(0, 3.75f, 2.75f); s.Bone("eyes");
			for (int side = -1; side <= 1; side += 2) s.Box(side * 1.5f, 0, 0, 1, 1.5f, 1, eye);
			s.End(); s.Pop();
		}
		// hinges of the visor
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 3.7f, 3.5f, 0.5f, 0.7f, 1, 1, brass);
		// the comb from the brow over the top to the back
		s.Fill(0, 3.6f, -0.2f, 0.75f, 4.6f, 4.5f, (x, y, z) => y > -0.5f && z < 2.6f && y * y / 21 + z * z / 20 <= 1, (x, y, z) => comb);
		// what is left of him runs out over the chin plate
		if (drip > 0) {
			s.Limb(0.5f, 3, 3.6f, 0.6f, 4 - drip, 4, 0.9f, 0.7f, bone);
			if (drip > 2) s.Limb(1.2f, 2.6f, 3.7f, 1.3f, 0.2f, 4, 0.7f, 0.6f, bone);
		}
	}

	/// The skirt of plates, split in the middle; each half hangs from the belt. Leaves out what the breastplate and the belt cover, and leaves its last part open.
	static void Skirt(Sculptor s, Ink mid, Ink low, Ink black) {
		for (int side = -1; side <= 1; side += 2) {
			int k = side;
			s.Push(); s.Move(k * 1.75f, 1.25f, 0); s.Bone(k > 0 ? "flapR" : "flapL"); s.Move(-k * 1.75f, -1.25f, 0);
			s.Drum(0, 0.3f, 0, 2.2f, 3.7f, 3.2f, (x, y, z) => {
				float b = (y - 2.8f) / 2.9f, d = z / 0.84f;
				if (x * k < 0 || x * x / 16 + b * b + z * z / 9 <= 1 || y >= 0.2f && x * x + d * d <= 3.7f * 3.7f) return Ink.None;
				return Math.Abs(x) < 0.5f ? black : y < -0.6f ? low : mid;
			}, 0.8f);
			if (k < 0) { s.End(); s.Pop(); }
		}
	}

	/// The loop of chain behind: bright links, joined by thin dark ones.
	static void Loop(Sculptor s, Ink light, Ink dark) {
		s.Push(); s.Move(0, 0.875f, -2.5f); s.Bone("loop"); s.Move(0, -0.875f, 2.5f);
		float lx = 0, ly = 0, lz = 0;
		for (int i = 0; i < 5; i++) {
			float t = (i - 2) / 2f, x = t * 3.3f, y = -1.5f + t * t * 2.4f, z = -3.8f + t * t * 1.3f;
			if (i > 0) s.Limb(lx, ly, lz, x, y, z, 0.5f, 0.5f, dark);
			lx = x; ly = y; lz = z;
		}
		for (int i = 0; i < 5; i++) {
			float t = (i - 2) / 2f;
			s.Box(t * 3.3f, -1.5f + t * t * 2.4f, -3.9f + t * t * 1.3f, 1, 1, 1.2f, light);
		}
		s.End(); s.Pop();
	}

	/// The piece of chain at the throwing fist, hidden until he throws: flat and upright links in turn, and a shackle.
	static void Cast(Sculptor s, Ink light, Ink dark, Ink steel) {
		s.Push();
		s.Move(0, -0.6f, 0.2f); s.Turn(0, 28); // level, whatever the forearm does at rest: so the links are straight, and above the floor
		s.Bone("cast", true);
		for (int i = 0; i < 6; i++) {
			s.Limb(0, 0, -0.2f, 0, 0, 2.2f, 0.5f, 0.5f, dark);
			bool flat = (i & 1) != 0;
			s.Box(0, 0, 1, flat ? 1.5f : 1, flat ? 1 : 1.5f, 1.5f, light);
			s.Move(0, 0, 2);
		}
		s.Box(0, 0, 0.8f, 2.5f, 1.5f, 1.5f, (x, y, z) => z < 0 ? dark : steel); // the shackle
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1, 0, 2, 1, 1, 1.5f, light);
		s.End();
		s.Pop();
	}
}
}
