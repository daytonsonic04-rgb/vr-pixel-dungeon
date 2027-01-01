// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid guardian = new GuardianBody();
	static readonly Moves guardianMoves = new GuardianMoves();

	static partial void Sheet_guardian(string key, int fx, int fy, ref CharLook l) {
		if (key == "guardian") { Give(ref l, guardian); l.Moves = guardianMoves; l.RestX = 0; }
	}
}

/// Original (EarthGuardianSprite; the ally that the wand of living earth calls up. It only ever fights close by, with its fists):
/// Idle 0 0 0 0 0 1 1 at 2 fps, a round of 3.5 s: 2.5 s it stands like a statue with dim yellow eyes, then its eyes blaze up for 1 s; no limb moves.
/// Attack 8 9 10 at 12 fps, the blow lands at the end, after 0.25 s; the eyes blaze all through it. 8: both arms come off the body, the fist on the
/// viewer's left (armL) goes up a little; 9: that fist is raised beside the head, the other arm stays out as a balance; 10: the body has turned
/// and the fist is driven forwards across the chest, the other arm is hidden behind, the legs are in a stride.
/// It has no shot and no spell.
sealed class GuardianMoves : Moves {
	public GuardianMoves() { Idle = new GuardianIdle(); Attack = new GuardianAttack(); }
	/// The same punch for whatever else the game may ask for; running and dying stay the original's frames.
	public override Motion For(Act a, int column, bool far) => a == Act.Zap || a == Act.Operate ? Attack : base.For(a, column, far);
}

/// The earth guardian: fitted rocks round a dark core. A tall stone helm with brow, nose and two yellow eyes, boulders for shoulders
/// and fists, stubby legs. Frames: 0 1 idle (1: the eyes light up), 2-7 run, 8-10 attack (wind up, fist raised, punch), 11-16 it
/// goes out and, still standing, loses the top of its helm.
/// Moving parts: those of Figure: legR shinR footR, legL shinL footL (very stubby: use Plant); torso (from the hips up; itself the dark core with the stones of hips, belly and back);
/// armR foreR handR, armL foreL handL (hand: the big fist; armL is the punching one, on the viewer's left); head (the helm). Besides:
/// chestR, chestL: the two front slabs, they can part and heave over the dark core. shoulderR, shoulderL: the boulders on the shoulders (in arm; they can lift and settle late). brow: the stone over the eyes (in head; down: a frown). eyeR, eyeL: HIDDEN, the blazing eyes in front of
/// the dim ones: Show from 0 to 1 lights them up. The attack must show them all the time.
/// No more parts than these: the kit draws each part a hair larger than the one before, and the head must not come later than number 18 to pass as the approved one.
sealed class GuardianBody : Solid {
	enum Eyes { Dim, Bright, Out }

	public override void Build(Sculptor s) {
		int f = s.Column;
		var c = new Colours(s, f >= 11 ? Eyes.Out : f == 1 || f >= 8 ? Eyes.Bright : Eyes.Dim);

		// ---- the pose
		var g = new Figure { LegLength = 4, HipGap = 2.1f, TorsoHeight = 5, ShoulderWidth = 5.25f, ArmLength = 5.2f, NeckHeight = -0.6f,
			RightArm = new Figure.Arm(0, 0, 0), LeftArm = new Figure.Arm(0, 0, 0) };
		if (f == 1) { g.TorsoHeight += 0.5f; g.NeckHeight += 0.1f; } // draws itself up
		else if (f >= 2 && f <= 7) {
			float phase = (f - 4) * 60, swing = 34 * Sculptor.Cos(phase), lift = Sculptor.Sin(phase);
			g.LeftLeg = new Figure.Leg(swing, 0, 45 * Math.Max(0, -lift)); g.RightLeg = new Figure.Leg(-swing, 0, 45 * Math.Max(0, lift));
			g.LeftArm = new Figure.Arm(-swing, 12, 35); g.RightArm = new Figure.Arm(swing, 12, 35);
			g.Crouch = g.LegLength * (1 - Sculptor.Cos(swing));
			g.Bow = 8; g.HeadBow = -6; g.Twist = -swing * 0.25f; g.HeadTurn = swing * 0.25f; g.Lean = lift * 3;
		} else if (f == 8) {
			g.LeftArm = new Figure.Arm(-45, 20, 50); g.RightArm = new Figure.Arm(35, 18, 30); g.Twist = -22; g.HeadTurn = 18;
		} else if (f == 9) {
			g.LeftArm = new Figure.Arm(95, 25, 75); g.RightArm = new Figure.Arm(-15, 22, 30); g.Twist = -14; g.HeadTurn = 12; g.Bow = -6;
		} else if (f == 10) {
			g.LeftArm = new Figure.Arm(98, -6, 0); g.RightArm = new Figure.Arm(-35, 22, 40); g.Twist = 32; g.HeadTurn = -28; g.Bow = 16; g.HeadBow = -12;
			g.LeftLeg = new Figure.Leg(28); g.RightLeg = new Figure.Leg(-28); g.Crouch = 0.45f;
		} // and from 11 on it stands as at rest

		// ---- the parts
		g.Torso = t => Torso(t, c);
		g.Head = t => { Head(t, c); if (f >= 14) Bite(t, Math.Min(f - 14, 2), 7.5f); };
		g.UpperArm = (t, side, l) => {
			t.Bone(side > 0 ? "shoulderR" : "shoulderL"); Rock(t, side * 0.25f, 0.3f, 0, 3.5f, 3.4f, 4, 1, c.Lit, c.Warm, c.Mid); t.End();
			t.Limb(0, -1, 0, 0, -l, 0, 1.2f, 1.2f, c.Gap);
		};
		g.Forearm = (t, side, l) => { Rock(t, 0, -l / 2 + 0.6f, 0, 3, 2, 3, 0.6f, c.Mid, c.Brown, c.Deep); };
		g.Hand = (t, side) => Fist(t, c);
		g.Thigh = (t, side, l) => t.Limb(0, 0.3f, 0, 0, -l, 0, 1.4f, 1.3f, c.Gap);
		g.Shin = (t, side, l) => Rock(t, 0, -l / 2 + 0.5f, 0, 3, 2.4f, 3, 0.6f, c.Brown, c.Brown, c.Deep);
		g.Foot = (t, side) => Foot(t, c);
		g.Build(s);
	}

	readonly struct Colours {
		public readonly Ink Lit, Warm, Mid, Brown, Helm, Side, Deep, Gap, Dark, Eye, Blaze;
		public Colours(Sculptor s, Eyes eyes) {
			Lit = s.At(6, 3); Warm = s.At(7, 10); Mid = s.At(5, 3); Brown = s.At(4, 11); Helm = s.At(6, 1); Side = s.At(4, 3);
			Deep = s.At(10, 8); Gap = s.At(3, 12); Dark = s.At(6, 0);
			Blaze = s.At(s.FrameW + 6, 4);
			Eye = eyes == Eyes.Dim ? s.At(6, 4) : eyes == Eyes.Bright ? s.At(s.FrameW + 6, 4) : Dark;
		}
	}

	/// A rock with cut edges: lit from above, dark below.
	static void Rock(Sculptor s, float x, float y, float z, float w, float h, float d, float cut, Ink top, Ink mid, Ink low) {
		float a = w / 2, b = h / 2, e = d / 2;
		s.Fill(x, y, z, a, b, e, (p, q, r) => {
			p = Math.Abs(p); q = Math.Abs(q); r = Math.Abs(r);
			return p + q <= a + b - cut && q + r <= b + e - cut && p + r <= a + e - cut;
		}, (p, q, r) => q > b - 0.9f ? top : q < -b + 0.6f ? low : mid);
	}

	static void Torso(Sculptor s, Colours c) {
		s.Box(0, 2.4f, 0, 6.4f, 4.8f, 4.4f, c.Gap, 0.8f);
		Rock(s, 0, 0.3f, 0, 5.6f, 1.8f, 5, 0.6f, c.Brown, c.Brown, c.Deep);          // hips
		// chest: two slabs of unequal size
		s.Push(); s.Move(-2.25f, 3.75f, 1.5f); s.Bone("chestL"); Rock(s, 0, 0, 0, 4, 3, 4, 0.9f, c.Lit, c.Warm, c.Brown); s.End(); s.Pop();
		s.Push(); s.Move(2.25f, 4, 1.4f); s.Bone("chestR"); Rock(s, 0, 0, 0, 4, 2.5f, 3.7f, 0.9f, c.Lit, c.Warm, c.Brown);
		s.Carving = true; s.Box(-2, 0, 2.1f, 0.4f, 3.5f, 1.4f, c.Gap); s.Carving = false; // the joint between them
		s.Painting = true; s.Box(-2, 0, 1, 0.4f, 3.5f, 1, c.Deep); s.Painting = false;
		s.End(); s.Pop();
		Rock(s, 0, 1.5f, 1.7f, 3, 1.6f, 2.6f, 0.5f, c.Warm, c.Mid, c.Brown);         // belly
		Rock(s, 2.7f, 1.6f, 0.9f, 2, 1.6f, 3.4f, 0.5f, c.Mid, c.Brown, c.Deep);
		Rock(s, -2.7f, 1.6f, 0.9f, 2, 1.6f, 3.4f, 0.5f, c.Mid, c.Brown, c.Deep);
		Rock(s, 0, 4, -2, 7.4f, 2.6f, 3.6f, 0.9f, c.Lit, c.Mid, c.Brown);         // back: a big slab on two
		s.Painting = true; s.Box(-1.25f, 4, -3.5f, 0.5f, 3, 1.5f, c.Deep); s.Painting = false;
		Rock(s, -1.7f, 1.6f, -1.6f, 3, 1.8f, 2.8f, 0.5f, c.Mid, c.Brown, c.Deep);
		Rock(s, 1.7f, 1.6f, -1.6f, 3, 1.8f, 2.8f, 0.5f, c.Mid, c.Brown, c.Deep);
	}

	/// The helm: y from 0 to 7.
	static void Head(Sculptor s, Colours c) {
		Rock(s, 0, 2.6f, 0, 7.4f, 5.2f, 7.4f, 1.4f, c.Side, c.Side, c.Deep);
		Rock(s, 0, 5.2f, -0.1f, 6.6f, 3, 6.8f, 1.7f, c.Helm, c.Helm, c.Helm);
		Rock(s, 0, 4.25f, -0.35f, 1.5f, 6.5f, 7.7f, 1.5f, c.Mid, c.Mid, c.Brown);         // the crest from the brow over to the neck
		// the face lies deeper, under a brow and on both sides of a nose
		s.Carving = true; s.Box(0, 2.3f, 3.6f, 5.4f, 4, 1.8f, c.Gap); s.Carving = false;
		s.Painting = true; s.Box(0, 2.3f, 2.5f, 5.4f, 4, 1, c.Gap); s.Painting = false;
		s.Push(); s.Move(0, 4.9f, 3.3f); s.Bone("brow"); Rock(s, 0, 0, 0, 6.4f, 1.4f, 1.8f, 0.5f, c.Lit, c.Lit, c.Mid);
		if (s.Rigged) { s.Carving = true; s.Box(0, -0.7f, 0, 1.6f, 0.8f, 2, c.Gap); s.Carving = false; } // room for the top of the nose, which stays with the helm
		s.End(); s.Pop();
		Rock(s, 0, 2.6f, 3.3f, 1.6f, 4, 1.8f, 0.4f, c.Lit, c.Mid, c.Brown);
		for (int side = -1; side <= 1; side += 2) {
			s.Box(side * 1.75f, 3.5f, 2.75f, 1.5f, 1, 0.5f, c.Eye);
			s.Push(); s.Move(side * 1.75f, 3.5f, 2.75f); s.Bone(side > 0 ? "eyeR" : "eyeL", true); s.Box(0, 0, 0.25f, 1.5f, 1, 1, c.Blaze); s.End(); s.Pop();
			s.Painting = true;
			s.Box(side * 3.7f, 3, -0.6f, 1, 0.5f, 6, c.Deep);                        // joints between the stones of the helm
			s.Box(side * 3.7f, 1.5f, -1.5f, 1, 3, 0.5f, c.Deep);
			s.Box(side * 3.7f, 4.25f, 0.5f, 1, 2, 0.5f, c.Deep);
			s.Box(side * 2.2f, 3, -3.5f, 3, 0.5f, 1, c.Deep);
			s.Painting = false;
		}
	}

	static void Fist(Sculptor s, Colours c) {
		Rock(s, 0, 0.1f, 0.25f, 4, 3.5f, 4, 0.9f, c.Warm, c.Lit, c.Mid);
		s.Painting = true;
		for (int i = -1; i <= 1; i++) s.Box(i, -0.75f, 2, 0.4f, 1.9f, 1.4f, c.Brown); // fingers
		s.Painting = false;
	}

	static void Foot(Sculptor s, Colours c) => Rock(s, 0, 0.9f, 0.6f, 3.4f, 1.8f, 4.4f, 0.6f, c.Brown, c.Deep, c.Gap);

	/// What has broken off the helm: first its top at -x, then also at +x (i: 0 and 1; 2 a spare frame, still lower).
	static void Bite(Sculptor s, int i, float top) {
		s.Carving = true;
		s.Fill(0, top, 0, 6, 7, 6, (x, y, z) => {
			float rough = ((int)Math.Floor(z / 1.5f) & 1) * 0.7f;
			return y > -(x < 0.3f ? 2.4f + rough : i == 0 ? 0 : x < 2 ? 1 : 3.4f + rough) - (i == 2 ? 3 : 0);
		}, null);
		s.Carving = false;
	}
}
}
