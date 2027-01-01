// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid succubus = new SuccubusBody();
	static readonly Moves succubusMoves = new Moves { Idle = new SuccubusIdle(), Attack = new SuccubusAttack() };

	// What the original does (SuccubusSprite; sheet of 12 x 15 px frames):
	// Idle, 8 fps, 20 frames, 2.5 s: frame 0 for 1.75 s: she stands still, head up, fists at her sides. Then 1 for an eighth of a second (the arms
	//   come away from the body), 2 for half a second (chest, head and hair shift a pixel to the side, over the front leg, one arm swings out, the other comes
	//   in), 1 again, and back. So: a long, controlled stillness, then one sway of the hips from one leg to the other and back.
	// Attack, 12 fps, 3 frames, the blow lands at 0.25 s: 9 both arms spread low and wide; 10 the near arm goes up, its fist beside her
	//   head while the other stays out; 11 she throws herself forwards, the head a pixel lower and ahead, the raised arm comes down across the chest, the
	//   rear leg is stretched out behind and the small red mouth opens to bared white teeth. The sprite looks to the right, the film to the left, so its near
	//   arm is armR here, as in the still bodies of frames 9-11; raise it well outwards (roll -45), or the fist goes into the hair.
	// Nothing else has frames: the charm is a chance of every blow (the game adds its own hearts), and she blinks to a far enemy by plain teleport, then
	//   fights close. There is no spell or shot, so Moves is used as it is.
	static partial void Sheet_succubus(string key, int fx, int fy, ref CharLook l) {
		if (key != "succubus") return;
		Give(ref l, succubus);
		int f = fx / 12;
		if (f <= 2 || f >= 9 && f <= 11) { l.Moves = succubusMoves; l.RestX = 0; } // not while running (3-8) and dying (12)
	}
}

/// A demon warrior, with no horns or wings in the original either: a big bob of blue hair, white eyes and a small red mouth, in a closed suit
/// of black and grey armour with bone coloured shoulder plates over brown leather.
/// Frames: 0-2 idle (1 breathes in, 2 leans over), 3-8 running, 9-11 slashing with the fists (back, up, forward).
/// Dying has an empty frame in the original: it is gone in a puff.
/// Moving parts (R is +x, on the viewer's right):
///   legR shinR footR, legL shinL footL: hip, knee, ankle (4 px long in all, so Plant shortens them rather than bending the knees)
///   torso: all above the hips, with belt and neck. In it:
///     chest: the breastplate alone, for breathing (Size, small Move); arms and head do not follow it
///     skirtF skirtB: the plates below the belt, front and back half, hinged at the belt; negative pitch swings them forwards, positive back: out of
///       the way of a leg, or lagging behind the hips
///     armR foreR handR, armL foreL handL: shoulder (with its bone plate), elbow, fist
///     head: with face and the crown of the hair. In it:
///       hairR hairL: the locks beside the cheeks; hairB: the hair behind, tipB: its lower half. All hang from ear height and lag behind the head;
///         roll swings the side ones outwards (hairR negative, hairL positive), pitch lifts the back (positive)
///       lidR lidL (hidden): closed eyelids, for a blink; snarl (hidden): the mouth of the last attack frame, open with bared white teeth
sealed class SuccubusBody : Solid {
	public override void Build(Sculptor s) {
		int f = s.Column;
		if (f > 11) return;

		// ---- pose
		var g = new Figure { LegLength = 4, HipGap = 1.6f, TorsoHeight = 4, ShoulderWidth = 3.3f, ArmLength = 4.4f, NeckHeight = -0.4f };
		g.RightArm = new Figure.Arm(8, 16, 22); g.LeftArm = new Figure.Arm(8, 16, 22);
		g.RightLeg = new Figure.Leg(0, 7); g.LeftLeg = new Figure.Leg(0, 7);
		if (f == 1) g.RightArm.Out = g.LeftArm.Out = 24;
		else if (f == 2) { g.Lean = 5; g.HeadLean = 2; g.RightArm.Out = 30; g.LeftArm.Out = 14; }
		else if (f >= 3 && f <= 8) {
			float t = (f - 3) * 60, a = Sculptor.Sin(t + 30), b = Sculptor.Cos(t + 30);
			g.RightLeg = new Figure.Leg(a * 36, 2, 12 + Math.Max(0, b) * 45); g.LeftLeg = new Figure.Leg(-a * 36, 2, 12 + Math.Max(0, -b) * 45);
			g.RightArm = new Figure.Arm(-a * 38, 14, 45); g.LeftArm = new Figure.Arm(a * 38, 14, 45);
			g.Bow = 10; g.HeadBow = -8; g.Twist = -a * 7; g.HeadTurn = a * 7; g.Lift = Math.Abs(b) * 0.5f;
		}
		else if (f == 9) { g.Twist = -20; g.HeadTurn = 20; g.RightArm = new Figure.Arm(-35, 25, 50); g.LeftArm = new Figure.Arm(40, 15, 40); g.Bow = 3; }
		else if (f == 10) { g.Twist = -10; g.HeadTurn = 10; g.RightArm = new Figure.Arm(150, 30, 20); g.LeftArm = new Figure.Arm(25, 20, 40); g.Bow = -5; }
		else if (f == 11) {
			g.Twist = 24; g.HeadTurn = -22; g.Bow = 17; g.HeadBow = -12; g.RightArm = new Figure.Arm(92, -8, 4); g.LeftArm = new Figure.Arm(-35, 22, 30);
			g.RightLeg = new Figure.Leg(32, 3, 22); g.LeftLeg = new Figure.Leg(-28, 3, 10); g.Crouch = 0.5f;
		}

		// ---- colours
		Ink steel = s.At(6, 9), plate = s.At(5, 9), black = s.At(4, 9), boot = s.At(2, 14), leather = s.At(3, 7), strap = s.At(1, 10), bone = s.At(4, 8),
			skin = s.At(5, 7), shade = s.At(4, 7), blue = s.At(3, 3), navy = s.At(10, 4), deep = s.At(1, 2);

		g.Thigh = (q, side, l) => q.Limb(0, 0, 0, 0, -l, 0, 1.5f, 1.2f, (x, y, z) => leather);
		g.Shin = (q, side, l) => {
			q.Limb(0, 0, 0, 0, -l + 0.4f, 0, 1.25f, 1.2f, (x, y, z) => z < 0.5f ? leather : boot);
			q.Ball(0, 0, 0.7f, 1, 1, 0.9f, steel); // the knee plate
			q.Limb(0, -1.2f, 0, 0, -l + 0.4f, 0, 1.4f, 1.3f, boot);
		};
		g.Foot = (q, side) => q.Box(0, 0.7f, 0.6f, 2.5f, 1.5f, 3.6f, (x, y, z) => z > 1.3f ? plate : boot, 0.6f);
		g.Torso = q => {
			// the skirt of plates, the belt, and a breastplate that closes at the neck
			Skin skirt = (x, y, z) => Math.Abs(x) < 0.5f && Math.Abs(z) > 1 ? black : y < -0.6f ? steel : plate;
			q.Drum(0, -0.3f, 0, 2.2f, 2.3f, 2.2f, skirt, 0.85f); // what is behind the plates when they swing
			for (int k = 1; k >= -1; k -= 2) {
				int front = k;
				q.Push(); q.Move(0, 0.8f, front * 1.6f); q.Bone(front > 0 ? "skirtF" : "skirtB"); q.Move(0, -0.8f, -front * 1.6f);
				q.Drum(0, -0.3f, 0, 2.2f, 3.2f, 2.6f, (x, y, z) => y < 0.9f && z * front > 0 ? skirt(x, y, z) : Ink.None, 0.85f);
				q.End(); q.Pop();
			}
			q.Drum(0, 1.1f, 0, 1, 2.65f, 2.65f, strap, 0.85f);
			q.Box(0, 1.1f, 2.2f, 1.5f, 1, 0.8f, steel);
			q.Push(); q.Move(0, 2.7f, 0); q.Bone("chest"); q.Move(0, -2.7f, 0);
			q.Box(0, 2.7f, 0, 5.6f, 3.2f, 4.4f, (x, y, z) => y > 0.9f ? bone : z > 0 && Math.Abs(x) < 2.3f && y > -0.9f ? steel : plate, 1.3f);
			q.Name('#', black);
			q.Draw(Face.Back, "##/##/##/##", -0.5f, 3.8f, 0.5f);
			q.End(); q.Pop();
			q.Drum(0, 4.1f, 0, 0.8f, 1.9f, 1.7f, plate);
		};
		g.UpperArm = (q, side, l) => {
			q.Limb(0, 0, 0, 0, -l, 0, 1.1f, 1, leather);
			q.Ball(side * 0.3f, 0.2f, 0, 1.7f, 1.4f, 1.8f, (x, y, z) => y < -0.3f ? strap : bone); // the shoulder plate
		};
		g.Forearm = (q, side, l) => q.Limb(0, -0.2f, 0, 0, -l + 0.3f, 0, 1.1f, 1.15f, (x, y, z) => z < 1 ? steel : plate);
		g.Hand = (q, side) => q.Ball(0, -0.2f, 0, 1.1f, skin);
		g.Head = q => SuccubusHead(q, skin, shade, blue, navy, deep, f == 11);
		g.Build(s);
	}

	static void SuccubusHead(Sculptor s, Ink skin, Ink shade, Ink blue, Ink navy, Ink deep, bool teeth) {
		Ink light = s.At(5, 1);
		// a bob to the shoulders, open round the face, with a straight fringe
		// the crown, and a core behind the locks, stay with the head; the locks are parts of their own, cut from the same shape
		Hair((x, y, z) => y > 0 || Math.Abs(x) < 3.9f && z > -3.3f);
		for (int side = -1; side <= 1; side += 2) {
			int k = side;
			Lock(side > 0 ? "hairR" : "hairL", null, side * 4, 0, (x, z) => x * k > 2.8f);
		}
		Lock("hairB", "tipB", 0, -3.4f, (x, z) => Math.Abs(x) < 3.3f && z < -2.2f);

		void Lock(string name, string tip, float px, float pz, Func<float, float, bool> zone) {
			s.Push(); s.Move(px, 4.4f, pz); s.Bone(name); s.Move(-px, -4.4f, -pz);
			Hair((x, y, z) => y < 0.6f && (tip == null || y > -1.6f) && zone(x, z));
			if (tip != null) {
				s.Move(px, 2.5f, pz); s.Bone(tip); s.Move(-px, -2.5f, -pz);
				Hair((x, y, z) => y < -1.1f && zone(x, z));
				s.End();
			}
			s.End(); s.Pop();
		}
		void Hair(Func<float, float, float, bool> part) => s.Fill(0, 3.9f, -0.1f, 5, 3.6f, 4.4f, (x, y, z) => {
			if (!part(x, y, z)) return false;
			float h = Math.Min(y, 0); // below its middle the hair falls straight
			float k = y > 0 ? y * y / 13.5f : 0, w = 5 - (h < -2.6f ? 0.3f : 0);
			float a = Math.Abs(x) / w, c = Math.Abs(z) / 4.4f;
			if (a * a * (1 + a) / 2 + c * c * (1 + c) / 2 + k > 1) return false;
			if (y < 0.4f && z > 2) return false; // the locks end behind the cheeks
			return !(z > 1.2f && Math.Abs(x) < 3.3f && y < 0.6f);
		}, (x, y, z) => {
			if (y < -2.6f) return navy;
			// strands: a sheen on the crown and darker ends, both with a ragged edge
			int strand = (int)Math.Floor((Math.Abs(x) > Math.Abs(z) ? z : Math.Abs(x)) + 20) % 3;
			if (z > 2.5f) strand = 1;
			float top = 2 + strand * 0.5f;
			if (y > top - 0.5f) return light;
			return y < -2 + strand * 0.7f ? deep : blue;
		});
		s.Box(0, 3.1f, 0.4f, 6.5f, 5.6f, 5.8f, (x, y, z) => y < -2 ? shade : skin, 1.5f);
		s.Name('w', s.At(5, 4)); s.Name('e', s.At(4, 4)); s.Name('n', shade); s.Name('r', teeth ? s.At(5, 4) : s.At(6, 6));
		s.Draw(Face.Front, "eewweeeewwee/eewweeeewwee/..nn....nn../............/.....rr...../.....rr.....", -3, 4.5f, 0.5f);
		// not there until a motion shows them: closed lids, and the mouth with bared teeth
		Ink white = s.At(5, 4), red = s.At(6, 6);
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 1.5f, 4, 3.5f); s.Bone(side > 0 ? "lidR" : "lidL", true);
			s.Box(0, 0, 0.25f, 1.5f, 1, 0.5f, shade);
			s.End(); s.Pop();
		}
		s.Push(); s.Move(0, 2, 3.5f); s.Bone("snarl", true);
		s.Box(0, -0.25f, 0.25f, 2, 1.5f, 0.5f, (x, y, z) => y < -0.25f ? red : white);
		s.End(); s.Pop();
	}
}
}
