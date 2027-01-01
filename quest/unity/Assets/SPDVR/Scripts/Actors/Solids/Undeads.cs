// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid dwarfUndead = new DwarfUndeadBody();
	static readonly Moves dwarfUndeadMoves = new DwarfUndeadMoves();

	static partial void Sheet_undead(string key, int fx, int fy, ref CharLook l) {
		if (key != "undead") return;
		Give(ref l, dwarfUndead);
		int column = fx / 12;
		if (column < 4 || column >= 14 && column <= 16) { l.Moves = dwarfUndeadMoves; l.RestX = 0; } // not while it runs or falls apart
	}
}

/// Original (UndeadSprite), one row, one kind, no spell, shot or other special act:
/// Idle 0 x13, 1 2 3 at 12 fps (1.33 s): for 1.1 s it stands stock-still, slightly stooped, arms hanging off its sides; then the skull comes off the neck by a pixel and
/// rolls once round its own middle like a wheel, a quarter turn per frame, in 0.25 s: the beard goes from below to the viewer's right, up on top, to the viewer's left
/// and below again. Body, arms and legs do not move at all.
/// Attack 14 15 16 at 15 fps, the blow lands at the end (0.2 s): legs in a wide stride all the time. 14: the arm on the viewer's left (L) swings out behind it, 15: its fist
/// comes up behind the ear, elbow bent, 16: it punches straight across in front of the chest. The other arm is held off the body and goes back. The skull stays level.
sealed class DwarfUndeadMoves : Moves {
	public DwarfUndeadMoves() { Idle = new UndeadIdle(); Attack = new UndeadAttack(); }
}

/// The skeleton of a dwarf that the king of dwarves calls: a huge skull that kept its brown beard, on a small body of bare bones.
/// Frames: 0 idle, 1-3 the skull turns head over heels on its neck, 4-9 running, 10-13 falling apart, 14-16 striking.
/// Moving parts: named and placed as those of Figure (legR shinR footR, torso, armR foreR handR and L, head), and
///   hips       in torso: the pelvis, turns at the small of the back (against the torso)
///   ribs       in torso: ribs, breastbone, collarbones, shoulder blades, round the middle of the chest: breathing, rattling. The arms do not go along.
///   fingersR/L in handR/L: the claws, turn at the knuckles: negative pitch opens them forwards, positive closes them
///   neck       in head: two vertebrae that stand inside the beard; seen when the skull lifts
///   skull      in head: all of the skull with jaw and beard; turns round its own MIDDLE: roll it for the original's wheel (beard to +x = NEGATIVE roll), lift it with Y
///   jaw        in skull: lower jaw with the beard, hinged below the ears: positive pitch opens the mouth
///   beardTip   in jaw: the lower half of the beard, hangs and swings
/// To nod or look round turn "head" (at the neck), to tumble "skull".
sealed class DwarfUndeadBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn;
		/// The skull rolls round its own middle, and floats this far above the neck.
		public float Spin, SkullUp;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
		/// 0 it stands; 1 to 4 how far it has fallen apart, 4 is a heap on the floor.
		public int Ruin;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 6, HeadBow = -6, Right = new Figure.Arm(4, 20, 38), Left = new Figure.Arm(4, 20, 38),
			RightLeg = new Figure.Leg(5, 10), LeftLeg = new Figure.Leg(-5, 10)
		};
		switch (frame) {
			case 1: p.Spin = -90; p.SkullUp = 0.8f; break;
			case 2: p.Spin = 180; p.SkullUp = 0.8f; break;
			case 3: p.Spin = 90; p.SkullUp = 0.8f; break;
			case 4: Run(ref p, 20, 0); break;
			case 5: Run(ref p, 38, 0.3f); break;
			case 6: Run(ref p, 12, 0.7f); break;
			case 7: Run(ref p, -20, 0); break;
			case 8: Run(ref p, -38, 0.3f); break;
			case 9: Run(ref p, -12, 0.7f); break;
			case 10: p.Ruin = 1; p.Spin = -90; break;
			case 11: p.Ruin = 2; p.Spin = 180; break;
			case 12: p.Ruin = 3; p.Spin = 90; break;
			case 13: p.Ruin = 4; break;
			case 14: // draws the arm back
				p.Bow = -4; p.HeadBow = 2; p.Twist = -18; p.HeadTurn = 16; p.Left = new Figure.Arm(-45, 30, 60); p.Right = new Figure.Arm(40, 25, 40);
				p.RightLeg.Swing = 18; p.LeftLeg.Swing = -18;
				break;
			case 15: // the fist is up behind the ear
				p.Bow = -2; p.HeadBow = 0; p.Twist = -30; p.HeadTurn = 26; p.Left = new Figure.Arm(65, 70, 115); p.Right = new Figure.Arm(45, 25, 40);
				p.RightLeg.Swing = 18; p.LeftLeg.Swing = -20;
				break;
			case 16: // punches
				p.Bow = 20; p.HeadBow = -18; p.Twist = 52; p.HeadTurn = -46; p.Left = new Figure.Arm(100, 48, 0); p.Right = new Figure.Arm(-35, 30, 40);
				p.RightLeg.Swing = -26; p.LeftLeg.Swing = 30; p.Crouch = 0.3f;
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 14; p.HeadBow = -12; p.Twist = swing * 0.35f; p.HeadTurn = -p.Twist;
		p.RightLeg = new Figure.Leg(swing, 6, swing < 0 ? 40 : 8); p.LeftLeg = new Figure.Leg(-swing, 6, swing > 0 ? 40 : 8);
		p.Right = new Figure.Arm(-swing * 1.6f, 32, 40); p.Left = new Figure.Arm(swing * 1.6f, 32, 40);
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		if (p.Ruin > 0) { Ruin(s, p); return; }
		Ink bone = s.At(4, 3), pale = s.At(4, 2), shade = s.At(3, 4);
		const float LegLength = 3.6f, HipGap = 1.7f, TorsoHeight = 4.8f, ShoulderWidth = 3.5f, ArmLength = 5, NeckHeight = -0.3f;
		// The same skeleton as Figure builds. With moving parts the head comes first: each further part is made a hair larger, which would show on the face.
		// Without, the order is that of Figure: what comes later covers what is there.
		s.Move(0, LegLength - p.Crouch, 0);
		if (!s.Rigged) Legs();
		s.Push();
		s.Turn(p.Twist, p.Bow);
		s.Bone("torso");
		if (s.Rigged) Head();
		s.Bone("hips"); Pelvis(s, pale, shade); s.End();
		Chest(s, pale, bone, shade, s.At(10, 4));
		Arms();
		if (!s.Rigged) Head();
		s.End();
		s.Pop();
		if (s.Rigged) Legs();

		void Head() {
			s.Push(); s.Move(0, TorsoHeight + NeckHeight, 0); s.Turn(p.HeadTurn, p.HeadBow);
			s.Bone("head");
			s.Push(); s.Move(0, p.SkullUp, 0.5f); Skull(s, p.Spin); s.Pop();
			if (s.Rigged) { // hidden in the beard until the skull lifts
				s.Bone("neck");
				s.Limb(0, -0.3f, 0, 0, 1.6f, 0.2f, 0.65f, 0.6f, pale); s.Ball(0, 0.9f, 0.3f, 0.9f, 0.45f, 0.9f, bone);
				s.End();
			}
			s.End(); s.Pop();
		}
		void Arms() {
			for (int side = -1; side <= 1; side += 2) {
				var a = side > 0 ? p.Right : p.Left; string k = side > 0 ? "R" : "L";
				s.Push();
				s.Move(side * ShoulderWidth, TorsoHeight - 0.8f, 0); s.Turn(0, -a.Raise, -side * a.Out);
				s.Bone("arm" + k);
				s.Ball(0, 0, 0, 1.1f, pale); Bone(s, 0, 0, 0, 0, -ArmLength / 2, 0, bone, shade);
				s.Move(0, -ArmLength / 2, 0); s.Turn(0, -a.Bend);
				s.Bone("fore" + k);
				s.Limb(0, 0, 0, 0, -ArmLength / 2 + 0.3f, 0, 0.6f, 0.7f, bone);
				s.Move(0, -ArmLength / 2, 0);
				s.Bone("hand" + k);
				Hand(s, bone, shade, side);
				s.End(); s.End(); s.End();
				s.Pop();
			}
		}
		void Legs() {
			for (int side = -1; side <= 1; side += 2) {
				var l = side > 0 ? p.RightLeg : p.LeftLeg; string k = side > 0 ? "R" : "L";
				s.Push();
				s.Move(side * HipGap, 0, 0); s.Turn(0, -l.Swing, -side * l.Out);
				s.Bone("leg" + k);
				Bone(s, 0, 0, 0, 0, -LegLength / 2, 0, bone, shade);
				s.Move(0, -LegLength / 2, 0); s.Turn(0, l.Bend);
				s.Bone("shin" + k);
				s.Limb(0, 0, 0, 0, -LegLength / 2 + 0.4f, 0, 0.7f, 0.6f, pale);
				s.Move(0, -LegLength / 2, 0); s.Turn(0, l.Swing - l.Bend); // feet stay level
				s.Bone("foot" + k);
				Foot(s, pale, shade);
				s.End(); s.End(); s.End();
				s.Pop();
			}
		}
	}

	// ------------------------------------------------------------------ bones

	/// A shaft with a knob at its far end.
	static void Bone(Sculptor s, float ax, float ay, float az, float bx, float by, float bz, Ink shaft, Ink knob) {
		s.Limb(ax, ay, az, bx, by, bz, 0.6f, 0.6f, shaft);
		s.Ball(bx, by, bz, 0.9f, knob);
	}

	static void Foot(Sculptor s, Ink bone, Ink toe) {
		s.Box(0, 0.5f, 0.6f, 2, 1, 3, (x, y, z) => z > 0.4f ? toe : bone, 0.4f);
		for (int i = -1; i <= 1; i += 2) s.Limb(i * 0.8f, 0.5f, 1.4f, i * 1.1f, 0.4f, 2.5f, 0.6f, 0.5f, toe);
	}

	static void Hand(Sculptor s, Ink bone, Ink claw, int side) {
		s.Ball(0, 0, 0, 1.2f, 1.1f, 1.1f, bone);
		s.Push(); s.Move(0, -0.5f, 0.2f); s.Bone(side > 0 ? "fingersR" : "fingersL");
		for (int i = -1; i <= 1; i++) s.Limb(i * 0.9f, -0.2f, 0, i * 1.1f, -1.4f, 0.5f, 0.5f, 0.5f, claw);
		s.End(); s.Pop();
	}

	static void Pelvis(Sculptor s, Ink bone, Ink shade) {
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 1.5f, 0.3f, 0, 1.5f, 1.1f, 1.3f, (x, y, z) => y < -0.4f ? shade : bone);
		s.Box(0, 0.2f, -0.4f, 2, 1.2f, 1.6f, shade, 0.4f);
	}

	/// Spine, three pairs of ribs round a dark hollow, breastbone, collarbones and shoulder blades.
	static void Chest(Sculptor s, Ink bone, Ink light, Ink shade, Ink dark) {
		s.Box(0, 2.4f, -1.3f, 1.5f, 5.4f, 1.3f, (x, y, z) => ((int)Math.Floor(y + 20) & 1) == 0 ? shade : bone, 0.3f);
		s.Push(); s.Move(0, 3, 0); s.Bone("ribs"); s.Move(0, -3, 0);
		s.Ball(0, 3, 0, 1.9f, 1.8f, 1.2f, dark);
		Rib(s, 1.75f, 2.1f, 1.7f, bone); Rib(s, 2.75f, 2.6f, 2, bone); Rib(s, 3.75f, 2.9f, 2.1f, bone);
		s.Box(0, 3, 1.75f, 1, 2.6f, 0.9f, light);
		s.Limb(-3.3f, 4.5f, 0.2f, 3.3f, 4.5f, 0.2f, 0.7f, 0.7f, light);
		for (int side = -1; side <= 1; side += 2) s.Fill(side * 2, 3.6f, -2, 1.1f, 1.3f, 0.5f, (x, y, z) => Math.Abs(x) < 0.5f + (y + 1.3f) * 0.25f, (x, y, z) => light); // shoulder blades
		s.End(); s.Pop();
	}

	static void Rib(Sculptor s, float y, float rx, float rz, Ink bone) => s.Fill(0, y, 0, rx, 0.25f, rz, (a, b, c) => {
		float ix = rx - 1, iz = rz - 1;
		return a * a / (rx * rx) + c * c / (rz * rz) <= 1 && a * a / (ix * ix) + c * c / (iz * iz) >= 1;
	}, (a, b, c) => bone);

	/// The beard, from its own middle: from ear to ear round the jaw, in locks of different length that end in a point in the middle.
	static bool InBeard(float x, float y, float z) {
		float t = (y + 2.6f) / 5.2f; if (t < 0 || t > 1) return false;
		float rx = 2.3f + 1.6f * (float)Math.Sqrt(t), rz = 2.9f + 0.9f * (float)Math.Sqrt(t);
		return z > -2.2f && y > BeardEnd(x, z) && x * x / (rx * rx) + z * z / (rz * rz) <= 1 && (y < 1.1f || Math.Abs(x) > 2.6f || z < 1);
	}
	static float BeardEnd(float x, float z) { float a = Math.Abs(x); return -2.6f + a * 0.45f + (((int)Math.Floor(a + 0.5f) & 1) == 0 ? 0 : 0.6f) + (z < 0 ? -z * 0.5f : 0); }
	/// Well inside it, where nothing shows.
	static bool DeepInBeard(float x, float y, float z) {
		float t = Math.Max(0, (y + 2.6f) / 5.2f), rx = 1.6f + 1.6f * (float)Math.Sqrt(t), rz = 2.2f + 0.9f * (float)Math.Sqrt(t);
		return z > -1.5f && x * x / (rx * rx) + z * z / (rz * rz) <= 1;
	}

	/// Stands on its beard at y = 0; spin: rolled round its middle.
	static void Skull(Sculptor s, float spin) {
		Ink bone = s.At(4, 3), pale = s.At(4, 2), brow = s.At(5, 4), shade = s.At(3, 4), dark = s.At(10, 4), black = s.At(6, 5),
			hair = s.At(5, 7), brown = s.At(6, 8), deep = s.At(4, 7), red = s.At(10, 6);
		s.Push();
		s.Move(0, 3.8f, 0); s.Turn(0, 0, spin); s.Bone("skull"); s.Move(0, -3.8f, 0);
		// brain case and face
		s.Fill(0, 5, -0.3f, 4.1f, 3.1f, 4.1f, (x, y, z) => {
			x = Math.Abs(x) / 4.1f; y = y > 0 ? y / 3.1f : y / 2.7f; z = Math.Abs(z) / 4.1f;
			return x * x * x + Math.Abs(y * y * y) + z * z * z <= 1;
		}, (x, y, z) => y > 1.7f ? pale : y < -1.4f && z < 1 ? shade : bone);
		s.Box(0, 3, 1.2f, 6.4f, 3, 5, bone, 0.8f);
		// brow ridge all across, cheekbones
		s.Box(0, 5.5f, 3.2f, 7.2f, 1, 1.6f, brow, 0.4f);
		for (int side = -1; side <= 1; side += 2) {
			s.Limb(side * 2.8f, 3.1f, 3.1f, side * 3.6f, 3.5f, 0.4f, 0.8f, 0.6f, bone);
			s.Painting = true; s.Ball(side * 4, 4.9f, 1.2f, 0.8f, 1, 1.2f, brow); s.Painting = false; // temple
		}
		// room for the beard, which is a part of its own
		s.Carving = true; s.Fill(0, 0.6f, 0.9f, 3.9f, 2.6f, 4, (x, y, z) => InBeard(x, y, z) && !DeepInBeard(x, y, z), (x, y, z) => black); s.Carving = false;
		Func<float, float, float, Ink> beard = (x, y, z) => {
			float end = BeardEnd(x, z);
			if (y < end + 1 || z < -1.2f) return deep;
			if (y > 1.6f) return red;
			return y < end + 2.1f || z < 0.4f && y < 0.6f ? brown : hair;
		};
		const float Split = -0.6f;
		s.Push(); s.Move(0, 2.4f, -0.6f); s.Bone("jaw"); s.Move(0, -2.4f, 0.6f);
		s.Fill(0, 0.6f, 0.9f, 3.9f, 2.6f, 4, (x, y, z) => y >= Split && InBeard(x, y, z), (x, y, z) => y > 0.7f && z > -1 && DeepInBeard(x, y, z) ? black : beard(x, y, z));
		s.Carving = true; s.Box(0, 1.9f, 3.7f, 5, 0.9f, 1, black); s.Carving = false; // the upper teeth stand in front of it
		s.Push(); s.Move(0, 0.4f, 1.4f); s.Bone("beardTip"); s.Move(0, -0.4f, -1.4f);
		s.Fill(0, 0.6f, 0.9f, 3.9f, 2.6f, 4, (x, y, z) => InBeard(x, y, z) && (y < Split || y < 0.3f && DeepInBeard(x, y, z)), (x, y, z) => beard(x, y, z));
		s.End(); s.Pop();
		s.End(); s.Pop();
		// teeth above the beard, with gaps
		s.Box(0, 1.9f, 3.7f, 5, 0.9f, 1, (x, y, z) => { float a = Math.Abs(x); return a > 0.5f && a < 1 || a > 2 ? dark : pale; });
		// eye holes and nose
		s.Carving = true;
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, 4.25f, 4, 1.5f, 1.5f, 2.5f, black);
		s.Carving = false;
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, 4.25f, 2.5f, 1.5f, 1.5f, 0.5f, black);
		s.Name('n', dark); s.Name('#', dark);
		s.Draw(Face.Front, ".nn./nnnn", -1, 4, 0.5f);
		// a crack at the back
		s.Draw(Face.Back, "..#.../..#.../.##.../.#..../.###../...#../...#..", 0, 7, 0.5f);
		s.End();
		s.Pop();
	}

	// ------------------------------------------------------------------ falling apart

	/// The bones drop first and the skull tumbles after them, until it sits on top of the heap.
	static void Ruin(Sculptor s, in Pose p) {
		Ink bone = s.At(4, 3), pale = s.At(4, 2), shade = s.At(3, 4), dark = s.At(10, 4);
		float k = (p.Ruin - 1) / 3f, high = 1 - k; // k: 0 just let go, 1 on the floor
		float skull = p.Ruin == 1 ? 7.6f : p.Ruin == 2 ? 6 : p.Ruin == 3 ? 2.6f : 1.2f;
		// chest and hips tip over backwards
		s.Push(); s.Move(0, 2.3f * high + 2 * k, -1 - 2.4f * k); s.Turn(20 * k, -80 * k); Chest(s, pale, bone, shade, dark); s.Pop();
		s.Push(); s.Move(0, 1.9f * high + 1.1f, -2 * k); s.Turn(-30 * k); Pelvis(s, pale, shade); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			// upper arm, forearm with its hand, thigh, shin and foot: each for itself
			s.Push(); s.Move(side * (4 + 2 * k), 5 * high + 1, -1); s.Turn(side * (30 + 30 * k) + 35 * k, 0, side * 60 * high); Bone(s, 0, 0, -1.4f, 0, 0, 1.4f, pale, bone); s.Pop();
			s.Push(); s.Move(side * (4.6f + 2 * k), 3 * high + 1.1f, 1 + 2 * k); s.Turn(side * (20 - 60 * k) - 40 * k, -90 * k); s.Limb(0, 2, 0, 0, 0, 0, 0.7f, 0.7f, pale); Hand(s, bone, shade, side); s.Pop();
			s.Push(); s.Move(side * (1.8f + 2 * k), 1.6f * high + 1, 1.5f + 2.5f * k); s.Turn(side * (25 + 40 * k) + 30 * k); Bone(s, 0, 0, -1.4f, 0, 0, 1.4f, pale, bone); s.Pop();
			s.Push(); s.Move(side * (1.8f + 1.4f * k), 0, 0.5f + (4.5f + side) * k); s.Turn(side * 35 * k); Foot(s, pale, shade); s.Pop();
		}
		s.Move(0, skull, 0.5f + k); s.Turn(-12 * k);
		Skull(s, p.Spin);
	}
}
}
