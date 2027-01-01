// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid ninjaLog = new NinjaLogBody();
	static readonly Moves ninjaLogMoves = new NinjaLogMoves();

	static partial void Sheet_ninja_log(string key, int fx, int fy, ref CharLook l) {
		if (key != "ninja_log") return;
		Give(ref l, ninjaLog);
		l.Stance = Stance.Fixed; // a piece of wood does not look round
		if (fx == 0) { l.Moves = ninjaLogMoves; l.RestX = 0; } // from frame 1 on it is falling over
	}
}

/// Original (NinjaLogSprite in SmokeBomb.java): idle is one still frame, 0, which never changes; run, attack and zap are copies of it. Only when it is destroyed does
/// it move, 1 2 3 4 at 12 fps: a pixel off the ground, tipping over to -x (the left of who looks at it), level in the air, on the floor.
/// It never fights: an NPC that stays PASSIVE (no beckoning, rage or amok reaches it) and only stands there to be hit. So it has an idle and no attack.
sealed class NinjaLogMoves : Moves {
	public NinjaLogMoves() { Idle = new NinjaLogIdle(); }
	/// Whatever the game plays with the standing frame, it just goes on standing.
	public override Motion For(Act a, int column, bool far) => a != Act.Die && column == 0 ? Idle : null;
}

/// The decoy a rogue leaves behind: a sawn log, dressed up in the rogue's red scarf and grey tunic with belt, buckle and empty sleeves.
/// Frames (11 x 12 px): 0 standing, 1 knocked off the ground, 2 tipping over, 3 level in the air, 4 lying on the floor.
///
/// Parts (R is at +x):
/// log: all of it, turning round the middle of its foot. To rock on its rim instead of sinking into the floor, lift it by 3.6 * sin(angle) px.
/// branch: the snapped twig behind, near the top (springs).
/// tunic: the grey cloth above the belt; in it skirt (its hem below the belt), belt, and on the belt buckle and pouch (pouch hangs from its upper edge).
///   The cloth is tight: tunic at most 1.5 degrees unless widened with Size, belt at most 3, or the wood shows through; skirt by Size, up to 1.1.
/// sleeveR cuffR, sleeveL cuffL: the empty sleeves in two halves, from the shoulder. The left one is mirrored: for both, NEGATIVE roll swings it outwards, away from the log;
///   negative pitch forwards.
/// collar, wrap: the upper (bright) and lower (dark) turn of the scarf round the log. At most 4 degrees.
/// knot: behind; on it the two ends of the scarf: tailR1..tailR4 (longer, red) and tailL1..tailL3 (bright), from the knot down. POSITIVE pitch lifts them backwards, away from the log.
sealed class NinjaLogBody : Solid {
	const float Height = 13, Radius = 3.6f;
	// ---- poses by frame: how far it has tipped over sideways, the height of its middle, how far tails and sleeves fly up (degrees)
	static readonly float[] Tip = { 0, 0, -48, -90, -90 }, Middle = { 6.5f, 7.5f, 7, 5, 3.75f }, Fly = { 0, 25, 40, 30, 0 };

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 4);
		float fly = Fly[f];
		s.Move(0, Middle[f], 0);
		s.Turn(0, 0, Tip[f]);
		s.Move(0, -Height / 2, 0);
		s.Bone("log");
		Wood(s);
		Tunic(s, fly);
		Scarf(s, fly);
		s.End();
	}

	static void Wood(Sculptor s) {
		Ink furrow = s.At(3, 1), brown = s.At(4, 2), pale = s.At(6, 10), heart = s.At(3, 2);
		Ink[] bark = { s.At(5, 1), brown, s.At(4, 1), s.At(5, 2) };
		// the sawn ends with their year rings, a little off the middle
		s.Drum(0, Height / 2, 0, Height, Radius - 0.5f, Radius - 0.5f, (x, y, z) => {
			if (Math.Abs(y) < Height / 2 - 0.5f) return furrow; // seen between the ridges
			float r = (float)Math.Sqrt((x - 0.25f) * (x - 0.25f) + (z + 0.25f) * (z + 0.25f));
			return r < 0.6f || r > 1.3f && r < 1.85f ? heart : pale;
		});
		// the bark: eight rough upright ridges, each broken off at another height, with furrows between them
		s.Fill(0, Height / 2, 0, Radius + 0.2f, Height / 2, Radius + 0.2f, (x, y, z) => {
			int i = Ridge(x, z, out float part);
			float r = Radius + (i % 3 == 0 ? 0.2f : 0), top = Height / 2 - (i % 2 == 0 ? 0 : 0.5f), crack = i * 5 % 9 - 4.25f;
			float q = x * x + z * z;
			return part > 0.3f && q <= r * r && q > 7.8f && y < top && Math.Abs(y - crack * 1.3f) > 0.26f;
		}, (x, y, z) => bark[(Ridge(x, z, out _) * 3 + (y > 0 ? 1 : 0)) % 4]);
		// a snapped branch behind
		s.Move(1.6f, 10.6f, -2.4f);
		s.Bone("branch");
		s.Limb(0, 0, 0, 1.4f, 1.2f, -2.2f, 1, 0.8f, (x, y, z) => z > 2.7f ? pale : bark[0]);
		s.End();
		s.Move(-1.6f, -10.6f, 2.4f);
	}

	static int Ridge(float x, float z, out float part) {
		float turn = (float)(Math.Atan2(x, z) / (2 * Math.PI) * 8 + 8.65);
		int i = (int)Math.Floor(turn);
		part = turn - i;
		return i % 8;
	}

	static void Tunic(Sculptor s, float fly) {
		Ink light = s.At(3, 6), fold = s.At(2, 6), belt = s.At(5, 6), buckle = s.At(5, 8), sleeve = s.At(1, 7), cuff = s.At(1, 6), hole = s.At(2, 8);
		Skin cloth = (x, y, z) => z > 0 && Math.Abs(x) < 0.5f && y > -0.2f ? belt : y < -1.7f ? fold : light;
		s.Move(0, 5.25f, 0);
		s.Bone("tunic");
		s.Drum(0, 0, 0, 4.5f, 4.3f, 4, (x, y, z) => y < -0.75f ? Ink.None : cloth(x, y, z));
		s.Move(0, -0.75f, 0);
		s.Bone("skirt");
		s.Drum(0, 0.75f, 0, 4.5f, 4.3f, 4, (x, y, z) => y > -0.75f ? Ink.None : cloth(x, y, z));
		s.End();
		s.Bone("belt");
		s.Drum(0, 0, 0, 1, 4.5f, 4.5f, belt);
		s.Move(0, 0, 4.5f);
		s.Bone("buckle");
		s.Box(0, 0, 0, 2, 1, 1, buckle);
		s.End();
		s.Move(-2.9f, 0.1f, -1.1f);
		s.Bone("pouch");
		s.Box(0, -0.7f, 0, 1.5f, 1.5f, 1.5f, cuff, 0.3f);
		s.End();
		s.End();
		s.Move(0, -4.5f, 0);
		for (int side = -1; side <= 1; side += 2) { // nobody's arms in the sleeves: open tubes that hang down flat
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(3.9f, 7, 0);
			s.Turn(0, 0, -12 - fly);
			s.Bone(side > 0 ? "sleeveR" : "sleeveL");
			s.Ball(0.3f, -0.4f, 0, 0.7f, 0.7f, 1, sleeve);
			s.Drum(0.4f, -1.8f, 0, 3.6f, 1.1f, 0.8f, (x, y, z) => y < 0 ? Ink.None : sleeve, 1.5f);
			s.Ball(0.4f, -1.8f, 0, 0.8f, 0.8f, 1.2f, sleeve);
			s.Move(0.4f, -1.8f, 0);
			s.Bone(side > 0 ? "cuffR" : "cuffL");
			s.Move(-0.4f, 1.8f, 0);
			s.Ball(0.4f, -1.8f, 0, 0.8f, 0.8f, 1.2f, sleeve);
			s.Drum(0.4f, -1.8f, 0, 3.6f, 1.1f, 0.8f, (x, y, z) => y > 0 ? Ink.None : y < -1.2f ? cuff : sleeve, 1.5f);
			s.Carving = true; s.Drum(0.4f, -3.4f, 0, 1, 0.6f, 0.6f, hole, 1.7f); s.Carving = false;
			s.Painting = true; s.Drum(0.4f, -2.7f, 0, 0.7f, 0.6f, 0.6f, hole, 1.7f); s.Painting = false;
			s.End();
			s.End();
			s.Pop();
		}
		s.End();
		s.Move(0, -5.25f, 0);
	}

	static readonly string[] tailR = { "tailR1", "tailR2", "tailR3", "tailR4" }, tailL = { "tailL1", "tailL2", "tailL3" };

	static void Scarf(Sculptor s, float fly) {
		Ink bright = s.At(5, 4), rose = s.At(5, 3), red = s.At(6, 5), plum = s.At(3, 4), deep = s.At(2, 4);
		// two turns round the log, crossing each other
		Coil(s, "wrap", 7.9f, 4, 4.5f, 0.8f, red, deep);
		Coil(s, "collar", 9.25f, -3, 4.4f, 0.8f, bright, bright);
		// knotted behind, with two ends hanging down
		s.Move(0, 8.5f, -4.7f);
		s.Bone("knot");
		s.Ball(0, 0, 0, 1.3f, 1.1f, 1, rose);
		for (int side = -1; side <= 1; side += 2) {
			bool longer = side > 0;
			float l = longer ? 5.5f : 4;
			s.Push();
			s.Move(side * 0.6f, -0.3f, -0.2f);
			s.Turn(0, 8 + fly, -side * 14);
			s.Move(side * 0.4f, 0, 0);
			var names = longer ? tailR : tailL;
			float link = l / names.Length;
			for (int i = 0; i < names.Length; i++) { // each link reaches half a px up into the one above
				float upper = i == 0 ? 0 : 0.5f, below = l - i * link;
				s.Bone(names[i]);
				s.Box(0, (upper - link) / 2, 0, 1.7f, link + upper, 1, (x, y, z) => y + (upper - link) / 2 < -below + 0.8f ? plum : longer ? red : bright);
				s.Move(0, -link, 0);
			}
			for (int i = 0; i < names.Length; i++) s.End();
			s.Pop();
		}
		s.End();
	}

	/// A rolled cloth round the log at this height, higher on one side.
	static void Coil(Sculptor s, string part, float y, float lean, float outer, float half, Ink ink, Ink under) {
		s.Push();
		s.Move(0, y, 0);
		s.Turn(0, 0, lean);
		s.Bone(part);
		float middle = outer - half;
		s.Fill(0, 0, 0, outer, half, outer, (a, b, c) => {
			float r = (float)Math.Sqrt(a * a + c * c) - middle;
			return r < 0 ? r > -1.2f : r * r + b * b <= half * half;
		}, (a, b, c) => b < -half + 0.5f ? under : ink);
		s.End();
		s.Pop();
	}
}
}
