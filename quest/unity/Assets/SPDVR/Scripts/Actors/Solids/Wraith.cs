// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid wraith = new WraithBody();
	static readonly Moves wraithMoves = new WraithMoves();

	static partial void Sheet_wraith(string key, int fx, int fy, ref CharLook l) {
		if (key != "wraith") return;
		Give(ref l, wraith);
		if (fx / 14 <= 3) { l.Moves = wraithMoves; l.RestX = 0; } // 4-7: dying, frame by frame
	}
}

/// Original (WraithSprite; TormentedSpiritSprite is the same 9 frames further on, that is on the second row). Both fly, and only ever fight
/// close up with their bare claws: no spell, no shot. They differ in colour (and damage) alone, so they share their motions.
/// Idle 0 1 at 5 fps, over and over: hood, eyes and arms stay where they are, the arms held out level to both sides with the claws hanging down; only the
/// tail of the robe sweeps, hanging down to the left in one frame, lifted and streaming out sideways in the other.
/// Attack 0 2 3 at 10 fps, the blow lands when they are over (0.3 s): the hands fly up on both sides, claws to the sky as high as the eyes; then both strike
/// at once, leaving two curved tracks in the air from above the hood down to the shoulders. The hood lifts by a pixel as they rise, the tail stays swept out.
/// Running is 0 1 at 10 fps; dying 0 4 5 6 7 at 8 fps: the eyes go out and the robe sinks.
sealed class WraithMoves : Moves {
	public WraithMoves() { Idle = new WraithIdle(); Attack = new WraithAttack(); }
}

/// A floating robe with nobody in it: a hood full of darkness with two white eyes, wide sleeves with claws, and torn cloth that
/// trails off behind. The robe is half transparent as in the original. Second row: the tormented spirit, dark red.
/// Frames: 0 1 floating, 2 claws up, 3 slashing, 4-7 the eyes go out and the empty robe sinks to the floor.
///
/// Moving parts (names with R are at +x, each has its twin with L; the left ones are built mirrored, so THE SAME numbers give the mirror image on both sides):
///   spirit                     all of it, turning round the middle of the robe: drifting, leaning, lunging
///   chest                      shoulders and upper robe with the darkness in it, arms and hood; turns at the waist
///   head                       the hood with its darkness, at the neck;  eyes: both eyes (Size y: narrow or wide);  peak: the point of the hood that falls back
///   veilR1 veilR2, veilM1 veilM2, veilL1 veilL2   the three strips of the veil down the back, two links each; pitch > 0 swings them out backwards
///   armR                       upper sleeve, at the shoulder. Its front is where the arm points: pitch NEGATIVE raises it, yaw NEGATIVE brings it from the side to the front
///   foreR                      lower sleeve and the thin forearm, at the elbow: pitch negative bends it up, yaw negative bends it further inwards
///   cuffR                      the torn end of the sleeve that hangs from the forearm; hangs plumb if it turns against the arm
///   handR                      palm with claws, at the wrist: pitch > 0 bends it down
///   clawR1 clawR2 clawR3       the three claws at their roots (1 = the one towards the middle): pitch > 0 curls them, negative stretches them out, yaw spreads
///   skirt                      lower robe below the waist;  tail1 tail2 tail3: its core to the tip, each hanging on the one before; pitch > 0 streams back, roll > 0 swings the tip to -x
///   shredF, shredR shredL, shredBR shredBL   the torn strips round the tail: in front, at the sides, behind
///   trackR1 trackR2 trackR3    HIDDEN: the track of the claws through the air as in frame 3: above the hood, before the forehead, before the chest; show them one after another
/// The original's poses in these parts: claws up (frame 2): armR yaw 13 pitch -60, foreR yaw 15 pitch -22, chest pitch -14, head pitch 4, spirit z -1;
/// the blow (frame 3): armR yaw -40 pitch -16, foreR yaw 25 pitch 12, chest pitch 16, head pitch -16, spirit z 2.
sealed class WraithBody : Solid {
	struct Pose {
		/// The tail: bent sideways and back, in px at its tip. It always floats out behind, never down or forwards between where its legs would be.
		public float Sway, Trail;
		/// Arms: up from level, outwards from straight ahead, bend of the elbow inwards and up, claws bent down.
		public float Raise, Out, In, Lift, Claw;
		/// The body: bows forwards, head on top of that, px forwards, px down.
		public float Bow, HeadBow, Ahead, Sink;
		/// Height of the robe, 1 = full.
		public float Tall;
		public bool Eyes, Slash;
		public int Gone;
	}

	static Pose At(int frame) {
		var p = new Pose { Sway = -0.5f, Trail = 6.5f, Raise = -12, Out = 62, In = 45, Lift = 8, Claw = 35, Bow = 6, HeadBow = 4, Tall = 1, Eyes = true };
		switch (frame) {
			case 1: p.Sway = 0.6f; p.Trail = 7.2f; p.Raise = -4; p.Lift = 2; p.Claw = 48; p.Sink = -0.5f; break;
			case 2: p.Sway = 0.4f; p.Trail = 6; p.Raise = 48; p.Out = 75; p.In = 30; p.Lift = 30; p.Claw = 25; p.Bow = -8; p.HeadBow = 8; p.Ahead = -1; break;
			case 3: p.Sway = 0; p.Trail = 8; p.Raise = 4; p.Out = 22; p.In = 20; p.Lift = -4; p.Claw = 30; p.Bow = 22; p.HeadBow = -12; p.Ahead = 2; p.Slash = true; break;
			case 4: p.Eyes = false; p.Raise = -35; p.Lift = -10; p.Claw = 50; p.HeadBow = 18; p.Gone = 1; p.Sink = 0.5f; break;
			case 5: p.Eyes = false; p.Raise = -55; p.Lift = -15; p.Claw = 30; p.Bow = 14; p.HeadBow = 24; p.Gone = 2; p.Tall = 0.78f; p.Sink = 1; break;
			case 6: p.Eyes = false; p.Raise = -40; p.Out = 75; p.Lift = 10; p.Claw = 10; p.Bow = 20; p.HeadBow = 30; p.Gone = 3; p.Tall = 0.5f; p.Sink = 1.3f; break;
			case 7: p.Eyes = false; p.Gone = 4; p.Tall = 0.25f; p.Sink = 1.5f; p.Bow = 0; p.HeadBow = 40; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		Ink lining = s.At(5, 8), cloth = Sculptor.Glass(lining), dark = s.At(7, 5), eye = s.At(6, 4);

		s.Move(0, 1.5f - p.Sink, p.Ahead);
		Part(s, "spirit", 0, 5 * p.Tall, 0);
		Skirt(s, p, cloth, lining, dark);
		Part(s, "chest", MidX(p, Waist), Waist * p.Tall, MidZ(p, Waist));
		Robe(s, p, cloth, (h, r, k) => h > Waist || h > Waist - 1.3f && r < 0.75f);
		Lining(s, p, lining, dark, 9, Waist - 1.4f);
		s.Push();
		s.Move(0, 7 * p.Tall, 0);
		s.Turn(0, p.Bow);
		if (p.Gone < 4) for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Push(); Arm(s, p, cloth, dark, side > 0 ? "R" : "L"); s.Pop();
			if (p.Slash) { s.Turn(0, -p.Bow); Track(s, Sculptor.Glass(s.At(44, 0)), -10, 100); }
			s.Pop();
		}
		s.Move(0, 0.3f, 0.4f);
		s.Turn(0, p.HeadBow);
		s.Bone("head");
		Hood(s, p, cloth, lining, dark, eye);
		s.End();
		s.Pop();
		End(s);
		if (!p.Slash) for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(0, 7, 2);
			for (int i = 0; i < 3; i++) {
				s.Bone((side > 0 ? "trackR" : "trackL") + (i + 1), true);
				Track(s, Sculptor.Glass(s.At(44, 0)), i == 0 ? 62 : i == 1 ? 26 : -10, i == 0 ? 100 : i == 1 ? 62 : 26);
				s.End();
			}
			s.Pop();
		}
		End(s);
	}

	/// Until End: a moving part that turns round (x, y, z). Its shapes are still placed as before, from the same origin.
	static void Part(Sculptor s, string name, float x, float y, float z) {
		s.Push(); s.Move(x, y, z); s.Bone(name);
		s.Pop(); s.Pop(); s.Push(); s.Push(); // exactly the old place again, without rounding
	}
	static void End(Sculptor s) { s.End(); s.Pop(); }

	/// Heights on the robe, 0 at the tip and 7 at the shoulders, where its parts meet.
	const float Waist = 5.2f, Torn = 3.6f, Knee = 2.3f;
	/// The middle of the robe at a height.
	static float MidX(Pose p, float h) { float low = Math.Max(0, 1 - h / 7.5f); return p.Sway * low * low; }
	static float MidZ(Pose p, float h) { float low = Math.Max(0, 1 - h / 7.5f); return -p.Trail * low * low + Sculptor.Sin(p.Bow) * (h - 7) * 0.5f; }

	/// Below the waist: the lower robe, the core down to the tip, and the strips round it.
	static void Skirt(Sculptor s, Pose p, Ink cloth, Ink lining, Ink dark) {
		Part(s, "skirt", MidX(p, Waist), Waist * p.Tall, MidZ(p, Waist));
		Robe(s, p, cloth, (h, r, k) => h <= Waist && h > Torn);
		Part(s, "tail1", MidX(p, Torn), Torn * p.Tall, MidZ(p, Torn));
		Robe(s, p, cloth, (h, r, k) => k == Core && h <= Torn && h > Knee || h > Torn && h < Torn + 1 && r < 0.45f);
		Part(s, "tail2", MidX(p, Knee), Knee * p.Tall, MidZ(p, Knee));
		Robe(s, p, cloth, (h, r, k) => k == Core && h < Knee + 0.5f && h > Foot);
		Part(s, "tail3", MidX(p, Foot), Foot * p.Tall, MidZ(p, Foot));
		Robe(s, p, cloth, (h, r, k) => h <= Foot || k == Core && h < Foot + 0.5f);
		End(s); End(s); End(s);
		for (int i = -2; i <= 2; i++) {
			int n = i; float turn = i * 72, w = 2.4f;
			Part(s, i == 0 ? "shredF" : i == 1 ? "shredR" : i == -1 ? "shredL" : i == 2 ? "shredBR" : "shredBL", MidX(p, Torn) + w * Sculptor.Sin(turn), (Torn + 0.3f) * p.Tall, MidZ(p, Torn) + w * Sculptor.Cos(turn) / 1.4f);
			Robe(s, p, cloth, (h, r, k) => k == n && (h <= Torn && h > Foot || h > Torn && h < Torn + 0.9f && r > 0.4f && r < 0.8f));
			End(s);
		}
		Lining(s, p, lining, dark, Waist, -9);
		End(s);
	}
	const int Core = 9;
	/// Where the tip begins; below this the strips have grown together with the core.
	const float Foot = 1.1f;

	/// From the shoulders down to the point of the tail, in folds, torn to strips below. mine: which of it, by height, distance from the
	/// middle (1 = its surface) and strip (-2..2 from behind on the left round the front, or Core).
	static void Robe(Sculptor s, Pose p, Ink cloth, Func<float, float, int, bool> mine) {
		float bow = Sculptor.Sin(p.Bow);
		s.Fill(0, 4 * p.Tall, -1, 9, 4.6f * p.Tall + 0.5f, 10, (x, y, z) => {
			float h = y / p.Tall + 4, low = Math.Max(0, 1 - h / 7.5f); // 0 at the shoulders, 1 at the tip
			x -= p.Sway * low * low; z += -1 + p.Trail * low * low - bow * (h - 7) * 0.5f;
			float w = h > 7 ? 4.6f - (h - 7) * (h - 7) * 1.1f : 1 + 3.6f * (float)Math.Pow(Math.Max(0, h) / 7, 0.9);
			if (p.Gone >= 3) w += (1 - h / 8) * 2.5f;
			double turn = Math.Atan2(x, z * 1.4f);
			float fold = 1 + 0.1f * (float)Math.Cos(turn * 7);
			float r = (float)Math.Sqrt(x * x + z * z * 2);
			if (r > w * fold) return false;
			if (!(h > 3.6f || r < 1.1f || Math.Cos(turn * 5) > 0.9f - h * 0.38f)) return false; // strips
			return mine(h, r / (w * fold), h <= Torn && r < 1.1f ? Core : (int)Math.Round(turn * 180 / Math.PI / 72) is int k && k > 2 ? -2 : k < -2 ? 2 : k);
		}, (x, y, z) => cloth);
	}

	/// The darkness inside, from this height down to that one.
	static void Lining(Sculptor s, Pose p, Ink lining, Ink dark, float from, float to) {
		if (p.Gone >= 3) return;
		float l = (float)Math.Sqrt(3.2f * p.Tall * 3.2f * p.Tall + 0.81f), perPx = 3.2f / l;
		s.Limb(0, 7 * p.Tall, 0.3f, 0, 3.8f * p.Tall, -0.6f, 1.9f, 0.7f, (x, y, z) => {
			float h = 7 - z * perPx;
			return h > from || h < to ? Ink.None : y > 0.2f ? lining : dark;
		});
	}

	/// The hood: a cowl with a deep opening, a point that falls back, and a torn veil that hangs from it down the back.
	static void Hood(Sculptor s, Pose p, Ink cloth, Ink lining, Ink dark, Ink eye) {
		s.Ball(0, 2.4f, -0.3f, 3.9f, 3.3f, 3.6f, cloth);
		Part(s, "peak", 0, 3.9f, -1.8f);
		s.Limb(0, 3.9f, -1.8f, 0, 3.4f, -5, 1.9f, 0.7f, cloth);
		End(s);
		// the veil hangs down by its own weight, however far the head bows
		s.Push();
		s.Move(0, 3, -3);
		s.Turn(0, -(p.Bow + p.HeadBow) * 0.8f);
		float flat = p.Gone >= 3 ? 0.35f : 1;
		for (int i = -1; i <= 1; i++) {
			float end = (i == 0 ? -9.5f : i < 0 ? -7.5f : -6) * flat, back = -2 - p.Trail * 0.7f - (i == 0 ? 1 : 0);
			string name = i == 0 ? "veilM" : i < 0 ? "veilL" : "veilR";
			Part(s, name + "1", i * 1.7f, 0.3f, -0.3f);
			s.Limb(i * 1.7f, 0.3f, -0.3f, i * 1.9f, end * 0.55f, -1.9f, 1, 0.9f, cloth);
			Part(s, name + "2", i * 1.9f, end * 0.55f, -1.9f);
			s.Limb(i * 1.9f, end * 0.55f, -1.9f, i * 2.3f + p.Sway * 0.5f, end, back, 0.9f, 0.5f, cloth);
			End(s);
			End(s);
		}
		s.Pop();
		// the opening, and the dark in it
		s.Carving = true; s.Ball(0, 2.1f, 3.8f, 2.8f, 2.7f, 2.6f, dark); s.Carving = false;
		s.Ball(0, 2.1f, 0, 2.8f, 2.7f, 2.2f, (x, y, z) => z < -0.2f ? lining : dark);
		if (p.Eyes) {
			Part(s, "eyes", 0, 2.5f, 1.6f);
			for (int side = -1; side <= 1; side += 2) s.Box(side * 1.5f, 2.5f, 1.6f, 1, 1, 1.2f, eye);
			End(s);
		}
	}

	/// The arm at +x: a wide torn sleeve, and a thin hand with three long claws. Each joint stands in the axes of its yaw alone,
	/// so that the numbers of a motion add to those of the pose.
	static void Arm(Sculptor s, Pose p, Ink cloth, Ink dark, string side) {
		s.Move(3, -0.2f, 0);
		s.Turn(p.Out); s.Bone("arm" + side); s.Turn(0, -p.Raise);
		s.Limb(0, 0, 0, 0, 0, 2.4f, 1.6f, 1.2f, cloth);
		s.Move(0, 0, 2.4f);
		s.Turn(-p.In); s.Bone("fore" + side); s.Turn(0, -p.Lift);
		s.Limb(0, 0, 0, 0, -0.3f, 2, 1.2f, 1.6f, cloth);
		Part(s, "cuff" + side, 0, -1, 1.5f);
		s.Limb(0, -1, 1.5f, 0, -3.6f, 0.8f, 0.9f, 0.5f, cloth); // the torn end of the sleeve hangs down
		End(s);
		s.Limb(0, 0, 1.5f, 0, 0, 3.6f, 0.6f, 0.6f, dark);
		s.Move(0, 0, 3.8f);
		s.Bone("hand" + side);
		s.Ball(0, 0, 0, 1.3f, 0.8f, 0.9f, dark);
		for (int i = -1; i <= 1; i++) {
			s.Push();
			s.Move(i * 1.2f, 0, 0.2f);
			s.Turn(i * 18, p.Claw * 0.4f);
			s.Bone("claw" + side + (i + 2));
			s.Limb(0, 0, 0, 0, 0, 1.5f, 0.55f, 0.55f, dark);
			s.Move(0, 0, 1.5f);
			s.Turn(0, p.Claw);
			s.Limb(0, 0, 0, 0, 0, 1.5f, 0.55f, 0.4f, dark);
			s.End();
			s.Pop();
		}
		s.End(); s.End(); s.End();
	}

	/// The track of the claws through the air, from above the shoulder down to the front; from, to: degrees up from level.
	static void Track(Sculptor s, Ink air, float from, float to) {
		s.Fill(4.6f, 0, 1, 1.5f, 9, 9, (x, y, z) => {
			double up = Math.Atan2(y, z) * 180 / Math.PI;
			if (up < from || up > to) return false;
			float r = (float)Math.Sqrt(y * y + z * z), thick = 1.3f * (1 - (float)(up + 10) / 120);
			return Math.Abs(r - 7.8f) < thick && Math.Abs(Math.Abs(x) - 0.9f) < 0.4f;
		}, (x, y, z) => air);
	}
}
}
