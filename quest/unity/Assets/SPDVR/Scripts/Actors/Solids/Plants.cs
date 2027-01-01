// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid rotHeart = new RotHeartBody();
	static readonly Moves rotHeartMoves = new RotHeartMoves();

	static partial void Plants(string key, int fx, int fy, ref CharLook l) {
		if (key == "rot_heart") {
			Give(ref l, rotHeart); l.Stance = Stance.Fixed;
			if (fx == 0) { l.Moves = rotHeartMoves; l.RestX = 0; } // the other frames are its death
		}
	}
}

/// Original (RotHeartSprite, RotHeart): one single frame for idle, run and attack (frame 0 at 1 fps), so nothing in the picture moves: a glossy red
/// ball sits in its roots. What moves is the gas: a puff of green toxic gas rises from it every 0.7 s, for as long as it lives. It never turns,
/// walks or strikes (PASSIVE, damage 0, skill 0). Its only answer: whenever somebody strikes it, a cloud of toxic gas bursts out of it at that very
/// moment (defenseProc: 5 + 3 for each open cell around it). That burst is its "attack", the same for near and far. Frames 1-7: it dies.
sealed class RotHeartMoves : Moves {
	public RotHeartMoves() { Idle = new RotHeartIdle(); Attack = new RotHeartAttack(); }
}

/// A fat red heart, glossy like a fruit, in a nest of olive roots that hold it from all sides.
/// Frames: 0 alive, 1-7 dying: it loses its colour, from 4 on it cracks; it keeps its shape. Each frame has its own colours.
/// Parts (30; "body" itself is empty):
///   heart           the whole ball with its veins and wet spot; the pivot is its middle. Size or Squash it to beat; Move it at most 1 up, else its foot shows.
///   grip0..4        < heart: olive roots that hold the heart (at 35, 110, 165, 232, 318 degrees; 0 = front, 90 = +x), turning low on the heart, just above
///                   the nest. gripTip0..4 < grip: the upper half. Pitch > 0 opens outwards, < 0 presses into the heart (a few degrees); roll sways along the surface.
///   nest            the two thick roots wound round each other, with the stock on the floor, which does not move unless this does. Pivot: the middle of the
///                   floor. Size in x and z tightens it, yaw wrings it (a few degrees).
///   root0..7        roots over the floor (at 12, 58, 102, 150, 201, 246, 290, 334 degrees), turning where they leave the nest. Pitch < 0 lifts, > 0 would push
///                   them into the floor; yaw sweeps. curl1 curl3 curl5 curl7 < root: the tips of the odd ones, which stand up; pitch > 0 bends them outwards.
///   pore            hidden, < heart: a dark hole with a red lip, high on the front, out of which the gas bursts. Show opens it, Size x and y widen it.
///   puff0..3        hidden: lumpy clouds of olive gas that wait in the middle of the heart. Their z is the way out through the pore (forwards, upwards, each a
///                   little different): Move z 7 is just outside, 17 the furthest; their x and y are rolled, so stay with z. Show and Size let them grow and shrink away.
/// The triangles are at the limit (10000): no more parts.
sealed class RotHeartBody : Solid {
	const float Wide = 6.2f, Deep = 5.8f, High = 6.1f;
	static readonly float[] RootAngle = { 12, 58, 102, 150, 201, 246, 290, 334 }, RootReach = { 8.6f, 9.4f, 8.4f, 9.2f, 8.5f, 9.3f, 8.7f, 9.2f };
	static readonly float[] GripAngle = { 35, 110, 165, 232, 318 }, GripTop = { -0.05f, 0.12f, -0.1f, 0.15f, 0 };
	static readonly float[] VeinAngle = { 66, 138, 205, 284 }, VeinTop = { 0.5f, 0.3f, 0.45f, 0.35f };
	static readonly float[] CrackAngle = { 24, 200, 105, 290 };
	const float PorePitch = -24;
	static readonly string[] Grips = { "grip0", "grip1", "grip2", "grip3", "grip4" },
		GripTips = { "gripTip0", "gripTip1", "gripTip2", "gripTip3", "gripTip4" }, Puffs = { "puff0", "puff1", "puff2", "puff3" },
		Roots = { "root0", "root1", "root2", "root3", "root4", "root5", "root6", "root7" }, Curls = { "curl1", "curl3", "curl5", "curl7" };

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 7);
		float dry = f / 7f; // how far the veins have gone
		int cracks = Math.Max(0, f - 3); // 0..4

		s.BaseX = f * s.FrameW;
		Ink red = s.At(6, 2), rim = s.At(5, 1), low = s.At(5, 11), dark = s.At(11, 2), shine = s.At(5, 4), vine = s.At(2, 11), root = s.At(1, 10),
			crack = new Ink(4 * s.FrameW + 13, s.BaseY + 5); // the darkest grey of the sheet
		const float middle = 2.8f + 0.9f + (High - 0.9f);

		// ---- the heart
		s.Push();
		s.Move(0, middle, 0);
		s.Bone("heart");
		s.Fill(0, 0, 0, Wide * 1.1f, High * 1.1f, Deep * 1.1f, (x, y, z) => {
			float l = Length(x, y, z), r = Radius(x / l, y / l, z / l);
			return l <= r;
		}, (x, y, z) => {
			float l = Length(x, y, z), up = y / l;
			return up > -0.32f ? red : up > -0.56f ? low : dark;
		});
		for (int i = 0; i < VeinAngle.Length; i++) Creep(s, VeinAngle[i], -0.75f, VeinTop[i] - dry, 14, i, 0.7f, 0.6f, -0.3f, rim); // they run dry
		for (int i = 0; i < GripAngle.Length; i++) Creep(s, GripAngle[i], -0.8f, GripTop[i], -20, i + 2, 1.15f, 0.65f, 0.2f, i % 2 == 0 ? vine : root, Grips[i], GripTips[i]);
		// the wet spot, high on the left as in the picture, and one on the back
		s.Name('*', shine);
		s.Draw(Face.Front, ".*./***/.*.", -4.2f, 4.9f);
		s.Draw(Face.Back, ".*./***/.*.", -4.2f, 4.9f);
		// cracks that open from above and grow with every frame, the front one first
		s.Painting = true;
		for (int i = 0; i < cracks; i++) Creep(s, CrackAngle[i], 0.93f, Math.Max(-0.3f, 0.35f - 0.22f * (cracks - i)), 24, i, 0.8f, 0.75f, 0, crack);
		s.Painting = false;
		// where the gas comes out
		s.Push(); s.Turn(0, PorePitch); s.Move(0, 0, 5.5f); s.Bone("pore", true);
		s.Fill(0, 0, 0, 2.2f, 1.7f, 1, (x, y, z) => x * x / 4.84f + y * y / 2.89f + z * z <= 1, (x, y, z) => x * x / 2.25f + y * y / 1.1f <= 1 ? crack : dark);
		s.End(); s.Pop();
		s.End();
		s.Pop();

		// ---- clouds of gas that wait inside
		for (int i = 0; i < Puffs.Length; i++) {
			s.Push(); s.Move(0, middle, 0); s.Turn((i % 3 - 1) * 7, PorePitch + (i % 2 == 0 ? 5 : -6), i * 60); s.Bone(Puffs[i], true);
			Ink a = i % 2 == 0 ? vine : root;
			s.Ball(0, 0, 0, 1.5f, a); s.Ball(1.2f, 0.5f, 0, 1.1f, a); s.Ball(-1, -0.4f, 0.3f, 1.2f, a);
			s.End(); s.Pop();
		}

		// ---- the nest: two thick roots wound round each other
		s.Bone("nest");
		for (int strand = 0; strand < 2; strand++) {
			float px = 0, py = 0, pz = 0;
			for (int i = 0; i <= 24; i++) {
				float a = i * 15, w = a * 3 + strand * 180, r = 5.3f + 0.9f * Sculptor.Cos(w), y = 2.6f + 0.9f * Sculptor.Sin(w);
				float x = r * Sculptor.Sin(a), z = r * Sculptor.Cos(a);
				if (i > 0) s.Limb(px, py, pz, x, y, z, 1.2f, 1.2f, strand == 0 ? vine : root);
				px = x; py = y; pz = z;
			}
		}
		s.Drum(0, 1.25f, 0, 2.5f, 4.5f, 5, root);
		for (int i = 0; i < RootAngle.Length; i++) { s.Push(); s.Turn(RootAngle[i]); Foot(s, i, i % 2 == 0 ? root : vine, false); s.Pop(); }
		s.End();

		// ---- roots that creep over the floor, every second one with its tip curled up
		for (int i = 0; i < RootAngle.Length; i++) {
			s.Push();
			s.Turn(RootAngle[i]);
			float end = RootReach[i], bend = i % 3 - 1;
			Ink ink = i % 2 == 0 ? root : vine;
			s.Move(0, 2.6f, 5.2f); s.Bone(Roots[i]); s.Move(0, -2.6f, -5.2f);
			Foot(s, i, ink, true);
			if (i % 2 == 1) {
				const float lift = 4.6f;
				s.Limb(bend * 0.5f, 1.1f, 7.6f, bend, 1.1f + lift * 0.35f, end, 1.1f, 0.9f, ink);
				s.Move(bend, 1.1f + lift * 0.35f, end); s.Bone(Curls[i / 2]); s.Move(-bend, -1.1f - lift * 0.35f, -end);
				s.Limb(bend, 1.1f + lift * 0.35f, end, bend * 1.3f, 1 + lift, end + 0.2f, 0.9f, 0.6f, ink);
				s.End();
			} else s.Limb(bend * 0.5f, 1.1f, 7.6f, bend * 2, 0.6f, end + 0.6f, 1.1f, 0.65f, ink);
			s.End();
			s.Pop();
		}
	}

	/// The beginning of a floor root: the buried piece belongs to the nest, the rest to the root.
	static void Foot(Sculptor s, int i, Ink ink, bool outer) => s.Limb(0, 2.6f, 5.2f, (i % 3 - 1) * 0.5f, 1.1f, 7.6f, 1.4f, 1.1f, (x, y, z) => z > 1 == outer ? ink : Ink.None);

	static float Length(float x, float y, float z) => Math.Max(0.01f, (float)Math.Sqrt(x * x + y * y + z * z));

	/// How far the surface is from the middle of the heart in a direction: two soft lobes above, narrower below.
	static float Radius(float x, float y, float z) {
		float r = 1 / (float)Math.Sqrt(x * x / (Wide * Wide) + y * y / (High * High) + z * z / (Deep * Deep));
		float up = Math.Max(0, y), cleft = x / 0.26f;
		return r * (1 + 0.07f * up * (1 - up) * 4 * Math.Abs(x) - 0.2f * up * up * up * (float)Math.Exp(-cleft * cleft) - 0.06f * Math.Max(0, -y));
	}

	/// A root, vein or crack that runs over the surface of the heart; from, to: sine of the latitude.
	/// part, tip: names if it moves: it turns at its beginning, and in the middle.
	static void Creep(Sculptor s, float angle, float from, float to, float sway, int phase, float thick, float thin, float above, Ink ink, string part = null, string tip = null) {
		const int Parts = 7;
		float px = 0, py = 0, pz = 0;
		for (int i = 0; i <= Parts; i++) {
			float t = i / (float)Parts, y = from + (to - from) * t, a = angle + sway * Sculptor.Sin(t * 300 + phase * 70), flat = (float)Math.Sqrt(1 - y * y);
			float x = flat * Sculptor.Sin(a), z = flat * Sculptor.Cos(a), r = Radius(x, y, z) + above;
			x *= r; y *= r; z *= r;
			if (i > 0) s.Limb(px, py, pz, x, y, z, thick + (thin - thick) * (t - 1f / Parts), thick + (thin - thick) * t, ink);
			if (part != null && (i == 2 || i == 4)) { s.Push(); s.Move(x, y, z); s.Turn(angle); s.Bone(i == 2 ? part : tip); s.Turn(-angle); s.Move(-x, -y, -z); }
			px = x; py = y; pz = z;
		}
		if (part != null) for (int i = 0; i < 2; i++) { s.End(); s.Pop(); }
	}
}
}
