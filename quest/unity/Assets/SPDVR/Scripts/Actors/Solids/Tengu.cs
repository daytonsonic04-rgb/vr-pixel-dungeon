// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid tengu = new TenguBody();
	static readonly Moves tenguMoves = new TenguMoves();

	static partial void Sheet_tengu(string key, int fx, int fy, ref CharLook l) {
		if (key != "tengu") return;
		Give(ref l, tengu);
		int f = fx / 14;
		if (f < 2 || f == 6 || f == 7) { l.Moves = tenguMoves; l.RestX = 0; } // not in the smoke (2-5), nor dying (8-10)
	}
}

/// Original (TenguSprite):
/// Idle 0 0 0 1 at 2 fps (a loop of 2 s): a wide, low fighting stance, one hand before the chest, the other held out low. For a second and a half he is
/// perfectly still, then head, chest and both hands sink by one pixel for half a second while the feet stay: one slow breath into the knees.
/// Attack and zap 6 7 7 0 at 15 fps (0.27 s), the same frames for both: the hand before the chest is drawn back to the shoulder (6), then the arm shoots out
/// dead straight at shoulder height while the other hand drops to the hip (7, 7), and he is back in his stance. Legs and head do not move.
/// Close by (adjacent) this is a blow with the bare hand, which lands when the frames are over. From afar he throws: a shuriken, or in the second
/// phase a bomb, a shock device or a wave of fire; the thing is on its way at once, when the frames begin.
/// Here the blow is struck with the left hand, the one that waits before the chest; the throw comes from the right, over the shoulder, as in the approved bodies 6 and 7.
/// Run 2-5 (gone and back in a cloud of smoke) and dying 8-10 stay still frames.
sealed class TenguMoves : Moves {
	public TenguMoves() { Idle = new TenguIdle(); Attack = new TenguAttack(); Zap = new TenguZap(); }
	// For: an attack at more than one cell is Zap already, and so is every ability
}

/// The masked assassin: hood, white mask with a black T, which is the eye slit and the long nose, grey tunic with a sash and two aprons,
/// wrapped forearms and shins. He stands wide, one hand before the chest, the other low and ready.
/// Frames: 0 1 idle, 2-5 appearing out of a cloud of smoke, 6 winding up, 7 throwing or striking, 8-10 sinking to his knees.
/// Moving parts: those of Figure: legR shinR footR (and L), torso, armR foreR handR (right, the throwing hand, low at rest) and armL foreL handL (left, before the
/// chest at rest; its elbow bends inwards, across the body), head (hood, mask, nose). To sink, move "body" down and Plant both feet. In addition
/// in torso: chest (the tunic alone: swell it with Size to breathe, arms and head do not grow along);
///   apronF, apronB: the aprons before and behind, hung from the sash (negative pitch swings them forwards, positive back);
///   knot: the knot of the sash behind, with its two ends of two links each: sashR sashR2, sashL sashL2 (positive pitch lifts them to the back);
/// in head: hoodTip, the blunt tip of the hood behind (positive pitch lifts it, yaw swings it);
/// in handR: star, hidden: the throwing star between his fingers; roll does not spin it, pitch does. Show it while he winds up, hide it at Hit: then the game's own missile flies.
/// For the animator: an arm goes outwards with roll < 0 on the right and roll > 0 on the left. The legs are short (6.6 px), so Plant shortens them instead of bending
/// the knees: sink the body by 2 px at most, or bend legR/shinR by hand.
sealed class TenguBody : Solid {
	public override void Build(Sculptor s) {
		int f = s.Column;

		// ---- the pose
		var g = new Figure {
			LegLength = 6.6f, HipGap = 1.5f, TorsoHeight = 4.8f, ShoulderWidth = 3.3f, ArmLength = 5.6f, NeckHeight = 0.2f,
			RightLeg = new Figure.Leg(20, 30, 22), LeftLeg = new Figure.Leg(-5, 30, 12), Bow = 5, HeadBow = -5,
			RightArm = new Figure.Arm(-12, 30, 45), LeftArm = new Figure.Arm(38, 12, 85),
		};
		float inward = 50; // how far the left forearm is turned before the chest
		bool star = false, kneel = false;
		int smoke = 0;
		switch (f) {
			case 1: g.Bow = 9; g.HeadBow = -7; g.RightLeg.Swing = 30; g.RightLeg.Bend = 42; g.LeftLeg.Bend = 30; g.LeftLeg.Swing = 4; break;
			case 2: smoke = 4; break;
			case 3: smoke = 3; g.Bow = 24; g.HeadBow = 8; g.RightLeg = new Figure.Leg(60, 20, 95); g.LeftLeg = new Figure.Leg(35, 20, 95); break;
			case 4: smoke = 2; g.Bow = 14; g.RightLeg.Swing = 40; g.RightLeg.Bend = 50; g.LeftLeg.Swing = -25; g.LeftLeg.Bend = 30; break;
			case 5: smoke = 1; break;
			case 6: // the right arm far back over the shoulder, the left one aims
				star = true; inward = 0; g.Twist = 30; g.HeadTurn = -30; g.Bow = -4; g.HeadBow = 4;
				g.RightArm = new Figure.Arm(120, 50, 55); g.LeftArm = new Figure.Arm(80, 25, 5);
				g.RightLeg = new Figure.Leg(-22, 20, 12); g.LeftLeg = new Figure.Leg(28, 18, 25);
				break;
			case 7: // thrown: the whole side goes forwards
				inward = 0; g.Twist = -36; g.HeadTurn = 36; g.Bow = 14; g.HeadBow = -12;
				g.RightArm = new Figure.Arm(100, 28, 0); g.LeftArm = new Figure.Arm(-40, 22, 30);
				g.RightLeg = new Figure.Leg(42, 14, 45); g.LeftLeg = new Figure.Leg(-32, 18, 8);
				break;
			case 8:
				g.Bow = 16; g.HeadBow = 2; g.RightLeg = new Figure.Leg(48, 24, 70); g.LeftLeg = new Figure.Leg(20, 24, 60);
				g.RightArm = new Figure.Arm(10, 22, 30); break;
			case 9:
				kneel = true; g.Bow = 18; g.HeadBow = 12; g.RightArm = new Figure.Arm(12, 14, 20); g.LeftArm = new Figure.Arm(30, 8, 80); break;
			case 10:
				kneel = true; g.Bow = 28; g.HeadBow = -8; inward = 0; g.RightArm = new Figure.Arm(28, 16, 5); g.LeftArm = new Figure.Arm(28, 16, 5); break;
		}
		if (kneel) { g.RightLeg = new Figure.Leg(28, 22, 116); g.LeftLeg = new Figure.Leg(18, 22, 106); g.Crouch = g.LegLength / 2 - 0.9f; }
		else g.Crouch = g.LegLength - Math.Max(Reach(g.RightLeg), Reach(g.LeftLeg)) * g.LegLength / 2;

		// ---- the colours
		Ink line = s.At(4, 0), hood = s.At(4, 1), fold = s.At(4, 3), deep = s.At(3, 8), black = s.At(6, 2), white = s.At(7, 1), pale = s.At(5, 1), shade = s.At(9, 1),
			grey = s.At(5, 9), dim = s.At(8, 9), sash = s.At(4, 10), skin = s.At(7, 7), tan = s.At(7, 8);

		// ---- the parts
		g.Torso = _ => {
			s.Name('#', fold); s.Name('d', dim); s.Name('s', sash);
			s.Ball(0, 0, 0, 2.9f, 1.7f, 2.2f, fold);                                                        // hips
			Front(); Back();
			s.Push(); s.Move(0, 0.4f, 0); s.Bone("chest"); s.Move(0, -0.4f, 0);
			s.Box(0, 2.7f, 0, 6, 5, 4.2f, (x, y, z) => Math.Abs(x) > 2.4f ? dim : grey, 1.6f);
			Front(); Back(); Sash(true);
			s.End(); s.Pop();
			void Front() => s.Draw(Face.Front, "######/.####./..##d./..dd../.dd.../.d....", -3, 5.6f, 1, 99, 0); // the tunic is closed across the chest
			void Back() => s.Draw(Face.Back, "..dd../..dd../..dd..", -3, 4, 1, 99, 0);
			// two aprons, before and behind, over the trousers
			for (int k = -1; k <= 1; k += 2) {
				s.Push(); s.Move(0, 0.6f, k * 1.9f); s.Turn(0, -k * 10);
				s.Bone(k > 0 ? "apronF" : "apronB");
				s.Box(0, -1.7f, 0, 3.2f, 3.4f, 1.2f, (x, y, z) => Math.Abs(x) > 1 || y < -1.2f ? dim : grey, 0.4f);
				s.Turn(0, k * 10); s.Move(0, -0.6f, -k * 1.9f); Sash(true);
				s.End();
				s.Pop();
			}
			Sash(false);
			void Sash(bool paint) { s.Painting = paint; s.Drum(0, 0.7f, 0, 1.3f, 3.2f, 3.1f, sash, 0.78f); s.Painting = false; } // also where the parts lie in it
		};
		g.Head = _ => {
			s.Drum(0, 0, 0, 1.6f, 2.9f, 2.5f, fold, 0.85f);                                                  // the cowl round the neck
			s.Ball(0, 3.2f, -0.3f, 3.7f, 3.5f, 3.6f, (x, y, z) => Math.Abs(x) < 0.5f || z > 1.3f ? line : y < -1 ? fold : hood);
			s.Push(); s.Move(0, 4.2f, -1.8f); s.Bone("hoodTip");
			s.Limb(0, 0, 0, 0, -0.6f, -2.8f, 2.1f, 0.8f, (x, y, z) => Math.Abs(x) < 0.5f ? line : hood);          // the hood ends in a blunt tip behind
			s.End(); s.Pop();
			// the mask: a curved shell, narrower at the chin
			s.Fill(0, 3, 1.1f, 3, 3, 3.1f, (x, y, z) => {
				float w = y < -0.5f ? 2.9f + (y + 0.5f) * 0.5f : 2.9f;
				return z > 0.4f && Math.Abs(x) <= w && x * x / 11 + y * y / 9.5f + z * z / 9.6f <= 1;
			}, (x, y, z) => z < 1.1f ? shade : y < -1.9f || Math.Abs(x) > 2.3f ? pale : white);
			s.Name('#', black); s.Name('o', shade);
			s.Draw(Face.Front, "##......##/##########/#oo####oo#/.##o##o##./...####...", -2.5f, 5, 0.5f, 99, 1);            // the slit with the eyes, slanting inwards
			s.Limb(0, 3.5f, 3.9f, 0, 2.6f, 6.3f, 0.75f, 0.6f, black);                                         // the nose
			s.Draw(Face.Front, "##/##/##/##", -0.5f, 2.8f, 0.5f, 4.6f, 1);
			// Every part is made a hair larger than the one before it, which shows first on the face; so the head comes early, and here, after it, the last part
			// of the torso: the knot of the sash behind and its two ends. Figure ends the knot as if it were the head.
			s.End();
			s.Turn(0, -g.HeadBow); s.Turn(-g.HeadTurn); s.Move(0, -g.NeckHeight - g.TorsoHeight, 0);
			s.Move(0, 0.8f, -2.4f); s.Bone("knot");
			s.Ball(0, 0, -0.4f, 1.1f, 0.9f, 0.9f, sash);
			Tie("sashR", 0.3f, 1.3f, -3, -0.9f); Tie("sashL", -0.3f, -1, -2.2f, -1.1f);
			void Tie(string name, float x, float dx, float dy, float dz) { // from the knot down, in two links
				dx /= 2; dy /= 2; dz /= 2;
				s.Push(); s.Move(x, -0.2f, -0.6f); s.Bone(name);
				s.Limb(0, 0, 0, dx, dy, dz, 0.7f, 0.65f, sash);
				s.Move(dx, dy, dz); s.Bone(name + "2");
				s.Limb(0, 0, 0, dx, dy, dz, 0.65f, 0.6f, sash);
				s.End(); s.End(); s.Pop();
			}
		};
		g.UpperArm = (_, side, n) => {
			s.Limb(0, 0, 0, 0, -n, 0, 1.3f, 1.2f, (x, y, z) => x * x + y * y + (z - n) * (z - n) <= 1.56f ? deep : hood); // inside the elbow as dark as the forearm
			s.Ball(side * 0.1f, 0.1f, 0, 1.7f, 1.5f, 1.8f, (x, y, z) => y < -0.6f ? dim : grey);               // shoulder cap
			if (side < 0) s.Turn(inward); // also turns what follows: the elbow bends inwards
		};
		g.Forearm = (_, side, n) => {
			s.Limb(0, 0, 0, 0, -n, 0, 1.25f, 1, (x, y, z) => z < 1 ? deep : ((int)(z * 2) & 1) == 0 ? white : shade);
		};
		g.Hand = (_, side) => {
			s.Ball(0, -0.5f, 0, 0.95f, 1.2f, 1.1f, (x, y, z) => y < -0.5f ? tan : skin);
			if (side > 0) { s.Move(0, -2.4f, 0); s.Turn(50); s.Bone("star", !star); Star(s, white, shade, black); s.End(); }
		};
		g.Thigh = (_, side, n) => s.Limb(0, 0, 0, 0, -n + 0.7f, 0, 1.7f, 1.6f, (x, y, z) => z > n - 0.6f ? fold : hood);
		g.Shin = (_, side, n) => s.Limb(0, 0, 0, 0, -n + 1.4f, 0, 1.3f, 1.2f, (x, y, z) => ((int)(z * 2) & 1) == 0 ? white : pale);
		g.Foot = (_, side) => {
			s.Turn(0, 0, side * (side > 0 ? g.RightLeg : g.LeftLeg).Out); s.Turn(side * 15);
			s.Box(-side * 0.3f, 0.75f, 0.7f, 2.5f, 1.5f, 4, line, 0.6f);
		};
		if (smoke < 4) g.Build(s);
		if (smoke > 0) Smoke(s, smoke);
	}

	/// How far down a leg reaches, in halves of its length.
	static float Reach(Figure.Leg l) {
		float o = Sculptor.Cos(l.Out), c = Sculptor.Cos(l.Swing);
		return o * c + o * c * Sculptor.Cos(l.Bend) + Sculptor.Sin(l.Swing) * Sculptor.Sin(l.Bend);
	}

	/// A throwing star with four points, upright, flying edge first.
	static void Star(Sculptor s, Ink white, Ink shade, Ink black) {
		s.Fill(0, 0, 0, 0.6f, 3, 3, (x, y, z) => {
			y = Math.Abs(y); z = Math.Abs(z);
			return Math.Min(y, z) * 2 + Math.Max(y, z) <= 3;
		}, (x, y, z) => y * y + z * z < 0.5f ? black : Math.Abs(y) + Math.Abs(z) > 1.5f ? white : shade);
	}

	// x, y, z, radius of the puffs, and the thinnest cloud (1-4) that still has it
	static readonly float[] puffs = {
		0, 5, 0, 5.2f, 4,    0, 10.5f, 0, 4.6f, 4,   0, 13.6f, 0.5f, 2.6f, 4,   3, 7.5f, 3.2f, 3, 4,   -3, 9, 3, 3, 4,
		-4.6f, 11.5f, -2, 2.7f, 2,   4.7f, 11.8f, -1.5f, 2.5f, 1,   5.2f, 6.5f, -1, 2.7f, 3,   -5.2f, 6.2f, -1, 2.9f, 3,
		4.3f, 2.6f, 2.6f, 2.6f, 1,   -4.4f, 2.5f, 2.4f, 2.5f, 2,   0, 2.2f, -4.6f, 2.8f, 1,   0.5f, 9, -4.8f, 3, 2,   -5.6f, 13.2f, 1, 1.7f, 1,
	};
	static void Smoke(Sculptor s, int thick) {
		Ink a = s.At(36, 2), m = s.At(33, 2), b = s.At(32, 2);
		float grow = thick == 4 ? 1 : thick == 3 ? 1 : thick == 2 ? 0.9f : 0.75f, away = thick == 4 ? 1 : thick == 3 ? 1.1f : 1.25f;
		for (int i = 0; i < puffs.Length; i += 5) {
			if (puffs[i + 4] > thick) continue;
			float r = puffs[i + 3] * grow;
			s.Ball(puffs[i] * away, Math.Max(r * 0.8f, puffs[i + 1]), puffs[i + 2] * away, r, r, r, (x, y, z) => y + x * 0.5f < -r * 0.6f ? b : y + x * 0.5f < 0 ? m : a);
		}
	}
}
}
