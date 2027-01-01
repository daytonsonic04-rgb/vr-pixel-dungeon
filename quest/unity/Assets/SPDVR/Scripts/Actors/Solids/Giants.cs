// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid golem = new GolemBody();
	static readonly Moves golemMoves = new GolemMoves();

	static partial void Giants(string key, int fx, int fy, ref CharLook l) {
		if (key == "golem") { Give(ref l, golem); l.Moves = golemMoves; l.RestX = 0; }
	}
}

/// Original (GolemSprite; the vault's golem uses it too, both look the same):
/// Idle 0 1 at 4 fps: arms held out level in front, legs like pillars, never moving; only the trunk sinks, and the yellow signs on the chest change places.
/// Attack 6 7 8 at 10 fps, the blow lands at the end, 0.3 s: it opens both arms wide, so that the strip of signs is seen from top to bottom; draws itself up
/// by a pixel, the near beam raised, the other 2 px lower; then the near arm comes round in front and covers the chest. Both feet stay on the ground.
/// Zap: the same three frames, but from afar and for something quite different: a green bolt, which leaves at the very beginning, fetches the enemy to its side.
/// (When it teleports itself it just stands there in green sparks: the idle.)
sealed class GolemMoves : Moves {
	public GolemMoves() { Idle = new GolemIdle(); Attack = new GolemAttack(); Zap = new GolemZap(); }
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() { yield return ("idle", Idle); yield return ("attack", Attack); yield return ("zap", Zap); }
}

/// A very plain thing of dark stone, as in the original: a smooth hood without a face, one trunk with a small strip of yellow signs,
/// two beams held out in front as arms and two pillars as legs. Seven forms, one colour to a side, nothing drawn on them but the strip.
/// Faces that look forwards are light, the rest dark.
/// Frames: 0 1 idle, 2-5 walking, 6-8 striking (also casting), 9-13 the signs go out, the arms drop and it sinks into a heap.
///
/// Parts (all axes straight, not mirrored: an arm swings outwards with yaw > 0 on the R and yaw < 0 on the L; the arms point FORWARDS at rest, so pitch < 0 lifts them
/// and pitch > 0 lowers them; a beam straight up is pitch -90):
///   footR > shinR > legR (L): a pillar, from the FLOOR up, standing by itself: the foot (turns on the floor; move it to lift or step: the whole pillar goes along), the
///   middle (turns at 1.5 px), the top (at 4.5 px). Nothing holds them to the hips: the trunk slides up and down between them, as in the original, so no Plant is needed.
///   Turn shin and leg a few degrees each (at most about 8) to lean with the body; Size(1, 0.9, 1) on the shin to give under weight. Keep hips and pillars within 3 px of each other.
///   hips: all above the legs; turns at 7 px; holds the lower trunk.
///   torso (in hips): upper trunk with both shoulders and the head; turns at the waist. Moved alone it sinks between the legs as in the original's idle.
///   head: the hood; turns on a neck hidden inside.
///   shoulderR (in torso) > armR > foreR > handR (L): shoulder: a ball at the side of the trunk, for shrugging and pushing a whole arm forward (Z); arm: the near half
///   of the beam, turns at the shoulder; fore: the far half, elbow in its middle; hand: the light end, the fist.
///   Hidden, shown by a motion:
///   amber1..7, gold1..7, out1..7: each of the seven signs of the strip (1 = top) in another state, over the drawn one. At rest they are a g - a - g -  (1 amber, 2 gold, 3 out...);
///   the second idle frame has - g - g - a -. Show = 1 switches one on, keep only one of the three per sign. 1-4 are on the torso, 5-7 on the hips.
///   face1..5: signs that light up on the hood above the strip (1 = lowest), as when it opens its arms.
///   glow (in torso): a ball of gathered light in front of the chest, between the fists. palmR palmL (in hands): a light patch of gold on the end of each fist.
sealed class GolemBody : Solid {
	/// The arms slide to and fro rather than swing, so that their faces stay smooth. Raise: an arm upwards from level, Out: outwards, in degrees. In px: Up, Ahead: everything above the legs; Reach: an arm forwards;
	/// legs lifted or moved forwards; Drop: the arms have come off and hang this much lower; Apart: the legs slide outwards.
	struct Pose {
		public float Up, Ahead, Drop, Apart;
		public float RaiseR, OutR, ReachR, OutL, ReachL;
		public float LiftR, StepR, LiftL, StepL;
	}

	static Pose PoseOf(int f) {
		var p = new Pose();
		switch (f) {
			case 1: p.Up = -0.5f; break;
			case 2: p.Up = 0.5f; p.LiftR = 2; p.StepR = 1.5f; p.StepL = -1; p.ReachR = -1; p.ReachL = 1; break;
			case 3: p.StepR = 3; p.StepL = -3; p.ReachR = -2; p.ReachL = 2; break;
			case 4: p.Up = 0.5f; p.LiftL = 2; p.StepL = 1.5f; p.StepR = -1; p.ReachL = -1; p.ReachR = 1; break;
			case 5: p.StepL = 3; p.StepR = -3; p.ReachL = -2; p.ReachR = 2; break;
			// opens its arms, lifts one of them, brings it down in front
			case 6: p.Ahead = -0.5f; p.OutR = p.OutL = 90; break;
			case 7: p.Ahead = -1; p.RaiseR = 90; p.StepL = 1; p.StepR = -1; break;
			case 8: p.Ahead = 2; p.ReachR = 4; p.ReachL = -3; p.StepR = 3; p.StepL = -2; break;
			case 9: p.Drop = 1; break;
			case 10: p.Drop = 4; break;
			case 11: p.Up = -2; p.Drop = 7; p.Apart = 0.5f; break;
			case 12: p.Up = -4.5f; p.Drop = 7.5f; p.Apart = 1; break;
			case 13: p.Up = -7; p.Drop = 5; p.Apart = 1.5f; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		int f = s.Column;
		var p = PoseOf(f);
		Ink dark = s.At(5, 3), front = s.At(7, 8), light = s.At(5, 13);
		s.Name('a', s.At(8, 7)); s.Name('g', s.At(8, 8)); s.Name('-', s.At(8, 9));
		string signs = f > 8 ? "-/-/-/-/-/-/-" : (f & 1) == 0 ? "a/g/-/a/-/g/-" : "-/g/-/g/-/a/-";

		// ---- legs: pillars; they sink with the body once that falls
		for (int side = -1; side <= 1; side += 2) {
			bool right = side > 0;
			string k = right ? "R" : "L";
			s.Push();
			s.Move(side * (4 + p.Apart), (right ? p.LiftR : p.LiftL) + (f > 10 ? p.Up * 0.6f : 0), right ? p.StepR : p.StepL);
			s.Bone("foot" + k);
			Piece(s, 0, 4, 0, 5.5f, 8, 7, dark, light, 1, -9, -2.5f);
			s.Move(0, 1.5f, 0); s.Bone("shin" + k); s.Move(0, -1.5f, 0);
			Piece(s, 0, 4, 0, 5.5f, 8, 7, dark, light, 1, -2.5f, 0.5f);
			if (f == 0) s.Ball(0, 1.5f, 0, 2.3f, 1.4f, 3, dark);
			s.Move(0, 4.5f, 0); s.Bone("leg" + k); s.Move(0, -4.5f, 0);
			Piece(s, 0, 4, 0, 5.5f, 8, 7, dark, light, 1, 0.5f, 9);
			if (f == 0) s.Ball(0, 4.5f, 0, 2.3f, 2.5f, 3, dark);
			s.End(); s.End(); s.End();
			s.Pop();
		}

		// ---- the upper trunk with arms and hood
		s.Move(0, 7, 0); s.Bone("hips"); s.Move(0, -7, 0);
		s.Push();
		s.Move(0, 7.5f, 0); s.Bone("torso"); s.Move(0, -7.5f, 0);
		for (int side = -1; side <= 1; side += 2) {
			bool right = side > 0;
			string k = right ? "R" : "L";
			s.Push();
			// an arm: a beam, level with the head, its end light
			s.Move(side * (6.75f + p.Apart), 14.5f + p.Up - p.Drop, p.Ahead + (right ? p.ReachR : p.ReachL));
			s.Move(-side * 2.5f, 0, 0); s.Bone("shoulder" + k);
			if (f == 0) s.Ball(0, 0, 0, 2.2f, dark);
			s.Move(side * 2.5f, 0, 0);
			s.Turn(right ? p.OutR : -p.OutL, right ? -p.RaiseR : 0);
			s.Bone("arm" + k);
			Piece(s, 0, 0, 3.5f, 5, 5, 12, dark, light, 2, -9, 0);
			s.Move(0, 0, 3.25f); s.Bone("fore" + k); s.Move(0, 0, -3.25f);
			if (f == 0) s.Ball(0, 0, 3.25f, 2.4f, dark);
			Piece(s, 0, 0, 3.5f, 5, 5, 12, dark, light, 2, -0.5f, 4);
			s.Move(0, 0, 7.25f); s.Bone("hand" + k); s.Move(0, 0, -7.25f);
			if (f == 0) s.Ball(0, 0, 7.25f, 2.2f, dark);
			Piece(s, 0, 0, 3.5f, 5, 5, 12, dark, light, 2, 3.5f, 9);
			s.Move(0, 0, 9.5f); s.Bone("palm" + k, true); s.Box(0, 0, 0.25f, 3, 3, 0.5f, s['g']); s.End();
			s.End(); s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Push();
		s.Move(0, p.Up, p.Ahead);
		Piece(s, 0, 8.5f, 0, 7.5f, 8, 6, dark, front, 1, -1, 9);
		if (f == 0) { s.Ball(0, 7.5f, 0, 3.6f, 3, 2.8f, (x, y, z) => z > 1 ? front : dark); s.Ball(0, 12, 0, 3.4f, 3, 2.8f, dark); }
		s.Draw(Face.Front, signs.Substring(0, 7), -0.5f, 11.5f, 1, 3);
		for (int i = 1; i <= 4; i++) States(s, i);
		s.Push();
		s.Move(0, 12, 0); s.Bone("head"); s.Move(0, -12, 0);
		s.Box(0, 14.75f, 0, 8.5f, 6.5f, 8.5f, dark, 2);
		for (int i = 1; i <= 5; i++) { s.Push(); s.Move(0, 11.5f + i, 4.25f); s.Bone("face" + i, true); s.Box(0, 0, 0, 1, 1, 1, s[(i & 1) == 0 ? 'a' : 'g']); s.End(); s.Pop(); }
		s.End();
		s.Pop();
		s.Move(0, 12, 9); s.Bone("glow", true); s.Ball(0, 0, 0, 2.5f, 2.5f, 2.5f, (x, y, z) => ((int)Math.Floor(x + 20) + (int)Math.Floor(y + 20) + (int)Math.Floor(z + 20)) % 3 == 0 ? s['a'] : s['g']); s.End();
		s.Pop();
		s.End();
		s.Pop();

		// ---- the lower trunk
		s.Move(0, p.Up, p.Ahead);
		Piece(s, 0, 8.5f, 0, 7.5f, 8, 6, dark, front, 1, -9, -1);
		s.Draw(Face.Front, signs.Substring(8), -0.5f, 7.5f, 1, 3);
		for (int i = 5; i <= 7; i++) States(s, i);
		s.End();
	}

	/// The three states of one sign of the strip, hidden, a little in front of it.
	static void States(Sculptor s, int i) {
		State("amber", 'a'); State("gold", 'g'); State("out", '-');
		void State(string name, char ink) { s.Push(); s.Move(0, 12 - i, 3); s.Bone(name + i, true); s.Box(0, 0, 0.25f, 1, 1, 0.5f, s[ink]); s.End(); s.Pop(); }
	}

	/// A slice of a smooth block of one colour, its front of another: only what lies between from and to along an axis (1: y, 2: z), from its middle.
	static void Piece(Sculptor s, float x, float y, float z, float w, float h, float d, Ink sides, Ink front, int axis, float from, float to) {
		const float round = 0.5f;
		float a = w / 2 - round, b = h / 2 - round, c = d / 2 - round;
		s.Fill(x, y, z, w / 2, h / 2, d / 2, (p, q, r) => {
			float k = axis == 1 ? q : r, less = 0;
			if (k < from - 1.5f || k > to + 1.5f) return false;
			if (k < from || k > to) less = 0.5f; // a tongue in the neighbour: fills the joint and keeps the shading smooth across the cut
			p = Math.Max(0, Math.Abs(p) + less - a); q = Math.Max(0, Math.Abs(q) + (axis == 1 ? 0 : less) - b); r = Math.Max(0, Math.Abs(r) + (axis == 2 ? 0 : less) - c);
			return p * p + q * q + r * r <= round * round;
		}, (p, q, r) => r > d / 2 - (axis == 1 && (q < from || q > to) ? 1 : 0.5f) ? front : sides);
	}
}
}
