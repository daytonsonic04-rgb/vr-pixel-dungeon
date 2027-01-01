// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid crystalGuardian = new CrystalGuardianBody();
	static readonly Moves crystalGuardianMoves = new CrystalGuardianMoves();

	static partial void Sheet_crystal_guardian(string key, int fx, int fy, ref CharLook l) {
		if (key != "crystal_guardian") return;
		Give(ref l, crystalGuardian);
		if (fx / 12 <= 10) { l.Moves = crystalGuardianMoves; l.RestX = 0; } // from 11 on he crumbles: frame by frame
	}
}

/// Original (CrystalGuardianSprite): idle 0 0 0 0 0 1 1 at 2 fps, 3.5 s: he stands like a statue, fists low beside him; for the last second his eyes
/// light up white in the visor and go out again. Nothing else moves. Attack 8 9 10 at 12 fps, always from close by: with burning eyes he spreads
/// both arms, lifts one fist up beside the helm, and swings it down across his body in a wide step, the far arm pulled back; the blow
/// lands when the last frame is over, 0.25 s. No shot and no spell. Run 2-7 at 15 fps. Crumple (= die) 11-15 at 5 fps: beaten, he turns dull and
/// crumbles from the helm down, standing, and stays like that while he recovers; that is Act.Other or Die and stays frame by frame.
sealed class CrystalGuardianMoves : Moves {
	public CrystalGuardianMoves() { Idle = new CrystalGuardianIdle(); Attack = new CrystalGuardianAttack(); }
	public override Motion For(Act a, int column, bool far) => column % 21 >= 11 ? null : base.For(a, column, far);
}

/// A stocky warrior of cut crystal: a great helm with a bright brow, a deep visor and a long chin guard, a keeled breastplate, gems for
/// shoulders and heavy fists; dark crystals grow from his back. Every part is a cut stone whose facets differ in brightness.
/// Rows: blue, green, red. Frames: 0 idle, 1 idle with burning eyes, 2-7 run, 8-10 a blow with the fist, 11-15 he goes dull and, still
/// standing, loses the top of his helm (he stays like that while he recovers), 16 a spare.
/// Moving parts, R at +x:
///   legR shinR footR (L): stubby legs, they stretch when planted (a stride of more than about 2 px tips them into the floor); the hips stay with "torso"
///   torso: all from the hips up, hinged at the hips: breastplate, stone of the belt, arms and head go with it. To breathe: lift, bow and Size it by a
///   trifle, and let the arms follow a little late. In it the crystals of the back, each hinged at its root, with the axes of the body
///   (pitch > 0 lifts the points upwards and forwards, < 0 lowers them backwards; Size makes them grow):
///   spikeR spikeL: a long and a short one each, slanting out; spikeM: the big one in the middle
///   armR foreR handR (L): shoulder with its stone and its crystal, elbow with the gauntlet, fist (turns round its own middle)
///   head: the helm with visor, brow, dark eyes, crest and the long chin guard, all one stone
///   burnR burnL (hidden): the eyes alight, white; Show = 1 all through an attack, and for the last second of the idle
/// (Parts get a hair thicker with their number, so more than these would change the look at rest: that is why there are no more.)
sealed class CrystalGuardianBody : Solid {
	// running: swing of the right leg, bend of the knees, how deep the hips sink
	static readonly float[] Stride = { -8, 18, 38, 8, -18, -38 }, KneeR = { 60, 40, 0, 0, 10, 30 }, KneeL = { 0, 10, 30, 60, 40, 0 }, Sink = { 0, 0.2f, 0.6f, 0, 0.2f, 0.6f };

	/// The eight shades of the crystal from dark to bright.
	sealed class Shades {
		public readonly Ink[] Of = new Ink[8];
		public Ink Eye, Burn;
	}

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 16);
		// while he crumbles the drawings get duller; from the fourth on the colours stay
		s.BaseX = f < 11 ? 0 : Math.Min(f, 13) * s.FrameW;
		var c = new Shades();
		c.Of[0] = s.At(6, 0); c.Of[1] = s.At(10, 7); c.Of[2] = s.At(5, 1); c.Of[3] = s.At(4, 2);
		c.Of[4] = s.At(7, 4); c.Of[5] = s.At(5, 2); c.Of[6] = s.At(7, 7); c.Of[7] = s.At(7, 3);
		bool burning = f == 1 || f >= 8 && f <= 10;
		c.Burn = s.At((f < 11 ? s.FrameW : 0) + 6, 4); c.Eye = burning ? c.Burn : c.Of[0];

		var p = new Figure {
			LegLength = 3.8f, HipGap = 2.1f, TorsoHeight = 4.6f, ShoulderWidth = 4.6f, ArmLength = 4.6f, NeckHeight = -0.6f,
			RightArm = new Figure.Arm(8, 8, 42), LeftArm = new Figure.Arm(8, 8, 42),
			RightLeg = new Figure.Leg(0, 4), LeftLeg = new Figure.Leg(0, 4),
		};
		if (f == 1) { p.RightArm.Raise = p.LeftArm.Raise = 12; p.HeadBow = -2; }
		else if (f >= 2 && f <= 7) {
			int i = f - 2; float w = Stride[i];
			p.RightLeg = new Figure.Leg(w, 2, KneeR[i]); p.LeftLeg = new Figure.Leg(-w, 2, KneeL[i]); p.Crouch = Sink[i];
			p.RightArm = new Figure.Arm(-w * 1.1f, 16, 55); p.LeftArm = new Figure.Arm(w * 1.1f, 16, 55);
			p.Bow = 10; p.HeadBow = -7; p.Twist = -w * 0.25f; p.HeadTurn = w * 0.25f;
		} else if (f == 8) { // opens his arms and leans back
			p.RightArm = new Figure.Arm(-30, 45, 60); p.LeftArm = new Figure.Arm(30, 40, 40);
			p.RightLeg = new Figure.Leg(-16, 4, 5); p.LeftLeg = new Figure.Leg(14, 4, 5); p.Twist = 22; p.HeadTurn = -18; p.Bow = -5;
		} else if (f == 9) { // the fist beside the helm
			p.RightArm = new Figure.Arm(110, 42, 75); p.LeftArm = new Figure.Arm(45, 20, 40);
			p.RightLeg = new Figure.Leg(-10, 4, 5); p.LeftLeg = new Figure.Leg(20, 4, 12); p.Twist = 26; p.HeadTurn = -22; p.Bow = -3; p.Crouch = 0.2f;
		} else if (f == 10) { // and out with it
			p.RightArm = new Figure.Arm(84, -8, 2); p.LeftArm = new Figure.Arm(-35, 24, 60);
			p.RightLeg = new Figure.Leg(-32, 4, 4); p.LeftLeg = new Figure.Leg(34, 4, 26); p.Twist = -30; p.HeadTurn = 26; p.Bow = 16; p.HeadBow = -12; p.Crouch = 0.6f;
		} // and from 11 on he stands as at rest
		p.Torso = t => Torso(t, c);
		p.Head = t => { Helm(t, c); if (f >= 14) Bite(t, f - 14, 8); };
		p.UpperArm = (t, side, l) => { Cut(t, c, 0, -l / 2, 0, 1.3f, l / 2 + 0.6f, 1.3f, 6, 0, 0, 0, 0, "333222", "333222", "333222"); if (side < 0) t.Mirror(); Shoulder(t, c); };
		p.Forearm = (t, side, l) => { if (side < 0) t.Mirror(); Gauntlet(t, c, l); };
		p.Hand = (t, side) => { if (side < 0) t.Mirror(); Fist(t, c); };
		p.Thigh = (t, side, l) => { if (side < 0) t.Mirror(); Cut(t, c, 0, -l / 2, 0, 1.6f, l / 2 + 0.6f, 1.7f, 6, 0, 0, 0, 0, "433224", "433224", "433224"); };
		p.Shin = (t, side, l) => { if (side < 0) t.Mirror(); Greave(t, c, l); };
		p.Foot = (t, side) => { if (side < 0) t.Mirror(); Boot(t, c); };
		p.Build(s);
	}

	// ---- the cut stones

	/// A stone with n sides round the y axis, the first towards +z, the next ones round over +x. Half sizes rx, ry, rz; over the last
	/// top (bottom) px it narrows to the share topTo (bottomTo). The digits are the shades of its facets: of the upper bevel, the sides, the lower bevel.
	static void Cut(Sculptor s, Shades c, float x, float y, float z, float rx, float ry, float rz, int n, float top, float topTo, float bottom, float bottomTo,
		string above, string sides, string below, float phase = 0) {
		var cos = new float[n]; var sin = new float[n];
		for (int i = 0; i < n; i++) { float a = phase + i * 360f / n; cos[i] = Sculptor.Cos(a); sin[i] = Sculptor.Sin(a); }
		float Out(float px, float pz, out int facet) {
			float best = -9; facet = 0;
			for (int i = 0; i < n; i++) { float d = px / rx * sin[i] + pz / rz * cos[i]; if (d > best + 1e-4f) { best = d; facet = i; } }
			return best;
		}
		float wide = n == 4 ? 1.3f : 1 / Sculptor.Cos(180f / n) * 0.97f; // the corners are further out than the sides; their tips are cut
		s.Fill(x, y, z, rx * wide, ry, rz * wide, (px, py, pz) => {
			float k = 1, u = py - (ry - top), d = -ry + bottom - py;
			if (top > 0 && u > 0) k = 1 + (topTo - 1) * u / top;
			if (bottom > 0 && d > 0) k = Math.Min(k, 1 + (bottomTo - 1) * d / bottom);
			return Out(px, pz, out _) <= k;
		}, (px, py, pz) => {
			Out(px, pz, out int i);
			return c.Of[(top > 0 && py > ry - top ? above : bottom > 0 && py < -ry + bottom ? below : sides)[i] - '0'];
		});
	}

	/// A long crystal that grows out of (0, 0, 0) along y and ends in a point.
	static void Shard(Sculptor s, Shades c, float r, float length, string tip, string sides) =>
		Cut(s, c, 0, length / 2, 0, r, length / 2, r, 6, r * 2, 0.1f, 0, 0, tip, sides, sides);

	// ---- the warrior

	/// Hips at y = 0, shoulders at 4.6.
	static void Torso(Sculptor s, Shades c) {
		Cut(s, c, 0, 0.3f, 0, 3.3f, 1.3f, 2.5f, 8, 0, 0, 0.9f, 0.75f, "32212123", "32212123", "21101012");  // hips
		// the breastplate: an edge down the middle, wide at the top, narrow at the waist
		Cut(s, c, 0, 2.9f, 0.1f, 4.2f, 2.4f, 2.9f, 6, 1, 0.75f, 2.4f, 0.72f, "763257", "753236", "643135", 30);
		Cut(s, c, 0, 0.6f, 2.2f, 1.1f, 1.1f, 0.9f, 4, 1.1f, 0.1f, 1.1f, 0.1f, "7557", "7557", "4334", 45);  // the stone of the belt
		// crystals that grow from his back
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 1.9f, 2.2f, -1.9f); s.Bone(side > 0 ? "spikeR" : "spikeL"); s.Move(-side * 1.9f, -2.2f, 1.9f);
			s.Push(); s.Move(side * 1.9f, 2.2f, -1.9f); s.Turn(0, -38, side * 24); Shard(s, c, 1.2f, 6, "673547", "451325"); s.Pop();
			s.Push(); s.Move(side * 1.6f, 0.8f, -1.7f); s.Turn(0, -72, side * 22); Shard(s, c, 1, 3.6f, "673547", "451325"); s.Pop();
			s.End(); s.Pop();
		}
		s.Push(); s.Move(0, 2, -2); s.Bone("spikeM"); s.Turn(0, -55); Shard(s, c, 1.5f, 6.4f, "763567", "541345"); s.End(); s.Pop();
	}

	/// From the neck at y = 0 to the crest at 8; 8 wide and deep.
	static void Helm(Sculptor s, Shades c) {
		Cut(s, c, 0, 3.6f, 0, 4, 3.6f, 4, 8, 2.1f, 0.5f, 0.8f, 0.88f, "55421245", "33212123", "22101012");
		// the visor: a deep opening under the brow, and the face in it
		s.Carving = true; s.Box(0, 2.1f, 4, 5, 4.2f, 2.6f, c.Of[0]); s.Carving = false;
		s.Box(0, 2.2f, 2.45f, 5, 4, 0.5f, (x, y, z) => c.Of[y > 0.3f ? 4 : 2]);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.5f, 3.25f, 2.5f, 1, 1, 0.9f, c.Eye);
		// the long chin guard, edged in the middle
		s.Push(); s.Move(0, 0.9f, 2.9f); s.Turn(0, -6);
		Cut(s, c, 0, 0, 0, 0.9f, 2.7f, 1.1f, 4, 1.2f, 0.4f, 1.8f, 0.15f, "7336", "7335", "7335", 45);
		s.Pop();
		for (int side = -1; side <= 1; side += 2) { s.Push(); s.Move(side * 1.5f, 3.25f, 2.75f); s.Bone(side > 0 ? "burnR" : "burnL", true); s.Box(0, 0, 0, 1, 1, 1, c.Burn); s.End(); s.Pop(); }
		// the brow
		s.Fill(0, 4.5f, 2.9f, 4, 0.9f, 1.8f, (x, y, z) => { float a = Math.Abs(x); return z <= 1.6f && z + a <= 3.5f && Math.Abs(y - a * 0.12f) <= 0.6f; }, (x, y, z) => c.Of[Math.Abs(x) > 2 ? 6 : 7]);
		// the crest: a dark ridge cut from one stone, from the forehead to the neck
		s.Fill(0, 0, 0, 0.5f, 8.5f, 5.5f, (x, y, z) => y > (z > 0 ? 5.6f : 4.5f) && y <= 8 && y + 0.9f * z <= 9.6f && y - 0.45f * z <= 8.1f && y - 1.6f * z <= 12,
			(x, y, z) => c.Of[y + 0.9f * z > 8.8f || y > 7.5f || y - 0.45f * z > 7.5f ? 1 : 0]);
	}

	static void Shoulder(Sculptor s, Shades c) {
		s.Push(); s.Move(0.3f, 0.2f, 0); s.Turn(0, 0, 18);
		Cut(s, c, 0, 0, 0, 1.9f, 1.9f, 2.1f, 6, 1.5f, 0.35f, 1, 0.6f, "767567", "643235", "321012", 30);
		s.Pop();
		s.Push(); s.Move(0.5f, 0.6f, -0.5f); s.Turn(0, -16, 26); Shard(s, c, 1.1f, 4.4f, "735637", "624526"); s.Pop();
	}

	static void Gauntlet(Sculptor s, Shades c, float l) =>
		Cut(s, c, 0, -l / 2, 0, 1.7f, l / 2 + 0.5f, 1.7f, 6, 0.6f, 0.75f, 0, 0, "543234", "432123", "432123", 30);

	static void Fist(Sculptor s, Shades c) {
		Cut(s, c, 0, -0.4f, 0.1f, 1.75f, 2, 1.75f, 4, 0.8f, 0.7f, 1.6f, 0.3f, "6434", "7536", "5647");
	}

	static void Greave(Sculptor s, Shades c, float l) {
		Cut(s, c, 0, -l / 2, 0, 1.6f, l / 2 + 0.3f, 1.6f, 6, 0, 0, 0, 0, "643345", "643345", "643345", 30);
		Cut(s, c, 0, 0, 1.2f, 0.9f, 1, 0.8f, 4, 1, 0.2f, 1, 0.2f, "7557", "7557", "5335", 45); // the knee
	}

	/// The sole is at y = 0.
	static void Boot(Sculptor s, Shades c) {
		Cut(s, c, 0, 0.8f, 0.6f, 1.8f, 0.8f, 2.4f, 6, 0.9f, 0.65f, 0, 0, "221122", "110011", "110011", 30);
	}

	// ---- it crumbles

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
