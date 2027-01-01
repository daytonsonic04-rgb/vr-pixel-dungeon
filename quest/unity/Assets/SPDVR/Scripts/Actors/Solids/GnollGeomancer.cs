// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid gnollGeomancer = new GnollGeomancerBody();

	static readonly Moves gnollGeomancerMoves = new GnollGeomancerMoves(new GnollGeomancerIdle()), gnollGeomancerRockMoves = new GnollGeomancerMoves(new GnollGeomancerRockIdle());

	static partial void Sheet_gnoll_geomancer(string key, int fx, int fy, ref CharLook l) {
		if (key != "gnoll_geomancer") return;
		Give(ref l, gnollGeomancer);
		if (fx < 8 * 12) { l.Moves = fy < 16 ? gnollGeomancerMoves : gnollGeomancerRockMoves; l.RestX = 0; } // 8-10 are dying
	}
}

/// Original (GnollGeomancerSprite, 12 x 16 px; row 1, encased in rock, is the same pictures in grey):
/// Idle 0 0 0 1 0 0 1 1 at 2 fps (4 s), in rock at 1 fps (8 s): stands with the near paw at its hip; in frame 1 the head alone rises by a pixel, as it draws
/// breath: a short breath, then a longer one. In rock it sleeps like a statue whose slabs move with its breathing.
/// Attack = zap, 2 3 0 at 12 fps (0.25 s): 2 flings both arms out to the sides, 3 sweeps the near arm flat across the belly towards the target, 0 stands again.
/// The game plays it only to hurl a boulder from afar with earth magic; that leaves at once. The original has neither a pickaxe nor a blow up close
/// ("It doesn't have any way to fight in melee combat though"). By the user's wish there is one here: when what it aims at is one cell away, a pick
/// of rock grows in its right paw. Further away it is the magic.
/// Leaping away, and calling down rocks from the ceiling, have no picture of their own.
sealed class GnollGeomancerMoves : Moves {
	public GnollGeomancerMoves(Motion idle) { Idle = idle; Attack = new GnollGeomancerAttack(); Zap = new GnollGeomancerZap(); }
	/// The original calls its spell "attack" too, so the distance decides in both cases.
	public override Motion For(Act a, int column, bool far) => a == Act.Attack || a == Act.Zap ? far ? Zap : Attack : base.For(a, column, far);
}

/// A tall, hunched old hyena man, ash coloured with a pale belly, behind a golden ritual mask: brows, black eye holes and a long muzzle.
/// Rows: 0 in its fur, 1 encased in rock (slabs for a mane, cracks), where only the mask is still gold.
/// Frames: 0 1 idle, 2 3 casting (gathers, then thrusts), 4-7 running, 8-10 dying.
/// Parts (the same names in both rows, so motions need not ask; R is at +x):
///   at rest it is bowed by 20 degrees and its arms hang forward, elbows bent by 38. Arms outwards: negative roll for R, positive for L.
///   those of Figure: legR shinR footR, torso (hips and up), armR foreR handR, and L; head (skull, mask, muzzle; pivot at the neck)
///   clawsR clawsL: the three fingers, in the hand; negative pitch opens them, positive curls them in
///   jaw (positive pitch opens), earR earL, cheekR cheekL (fur beside the mask; empty in rock), crest1-3: mane on the head from brow to neck; all in the head
///   mane1-3: mane down the back from neck to tail, tail1 tail2 (short: two links), slabR slabL (rock slabs on the shoulders; empty in fur); all in the torso
/// Hidden, a motion shows them with Show:
///   pick: a pickaxe of rock in the right hand, the shaft along z of the fist, its point down at z = 7, it grows out of the fist
///   clodR clodL: a lump of earth in each palm; eyes: a glow in the sockets of the mask
///   rock1-5: loose stones on the floor in front of it, pivots at their middles, axes of the body: lift, spin and hurl them
sealed class GnollGeomancerBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift, Jaw;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 20, HeadBow = -18, Right = new Figure.Arm(14, 16, 38), Left = new Figure.Arm(14, 16, 38),
			RightLeg = new Figure.Leg(5, 5), LeftLeg = new Figure.Leg(-5, 5)
		};
		switch (frame) {
			case 1: p.HeadBow = -27; p.Bow = 17; p.Right.Raise = p.Left.Raise = 19; break;
			case 2: // lifts the earth: both paws up and out
				p.Bow = 4; p.HeadBow = -10; p.Jaw = 10;
				p.Right = new Figure.Arm(105, 42, 40); p.Left = new Figure.Arm(105, 42, 40);
				p.RightLeg.Swing = 12; p.LeftLeg.Swing = -14;
				break;
			case 3: // and hurls it
				p.Bow = 30; p.Twist = 18; p.HeadTurn = -16; p.HeadBow = -30; p.Jaw = 20; p.Crouch = 0.4f;
				p.Left = new Figure.Arm(112, -4, 4); p.Right = new Figure.Arm(92, 10, 20);
				p.RightLeg.Swing = -26; p.LeftLeg.Swing = 30;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.6f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.6f); break;
			case 8:
				p.Crouch = 1.2f; p.Bow = 38; p.HeadBow = -14; p.Jaw = 8;
				p.RightLeg = new Figure.Leg(35, 10, 65); p.LeftLeg = new Figure.Leg(20, 10, 60); p.Right = new Figure.Arm(25, 15, 15); p.Left = new Figure.Arm(25, 15, 15);
				break;
			case 9:
				p.Crouch = 2.2f; p.Bow = 62; p.HeadBow = -36; p.Jaw = 12;
				p.RightLeg = new Figure.Leg(50, 14, 105); p.LeftLeg = new Figure.Leg(40, 14, 105); p.Right = new Figure.Arm(62, 22, 10); p.Left = new Figure.Arm(56, 22, 10);
				break;
			case 10: // flat on its belly, the mask on the floor
				p.Fall = 84; p.Lift = 2.8f; p.Bow = 4; p.HeadBow = -78; p.Jaw = 4;
				p.RightLeg = new Figure.Leg(0, 20); p.LeftLeg = new Figure.Leg(0, 14); p.Right = new Figure.Arm(145, 45, 10); p.Left = new Figure.Arm(130, 50, 10);
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 28; p.HeadBow = -25;
		p.RightLeg = new Figure.Leg(swing * 1.2f, 3, swing < 0 ? 35 : 10); p.LeftLeg = new Figure.Leg(-swing * 1.2f, 3, swing > 0 ? 35 : 10);
		p.Right = new Figure.Arm(-swing * 1.3f, 14, 50); p.Left = new Figure.Arm(swing * 1.3f, 14, 50);
	}

	public override void Build(Sculptor s) {
		bool stone = s.Row == 1;
		var p = Of(s.Column);
		// fur or rock, from dark to light
		Ink claw = s.At(4, 0), dark = s.At(3, 4), deep = s.At(3, 3), shade = s.At(5, 4), coat = s.At(5, 2), pale = s.At(5, 5), belly = s.At(6, 8);
		// the mask, which is the same in both rows
		Ink gold = s.At(6, 1), rim = s.At(10, 1), bronze = s.At(6, 2), socket = s.At(6, 3), black = s.At(7, 3), bright = s.At(7, 5), warm = s.At(9, 5), low = s.At(10, 7);
		float round = stone ? 0.5f : 2;
		// loose stone is grey for the one in fur too: from dark to light, of the row in rock
		Ink[] rock = { new Ink(3, 20), new Ink(5, 20), new Ink(5, 18), new Ink(6, 24) };
		void Rock(Sculptor t, float r) => t.Box(0, 0, 0, r * 2, r * 1.7f, r * 1.8f, (x, y, z) => y > r * 0.45f ? rock[3] : y < -r * 0.4f ? rock[0] : x + z > r * 0.5f ? rock[2] : rock[1], r * 0.45f);

		var f = new Figure {
			LegLength = 4.2f, HipGap = 1.9f, TorsoHeight = 6.2f, ShoulderWidth = 3.9f, ArmLength = 6.6f, NeckHeight = -0.9f,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.4f, 1.8f, 1.2f, stone ? shade : coat);
		f.Shin = (t, side, l) => t.Limb(0, 0, 0.4f, 0, -l + 0.6f, 0, 1.2f, 1, dark);
		f.Foot = (t, side) => {
			t.Box(0, 0.7f, 0.9f, 2.5f, 1.4f, 3.6f, claw, 0.5f);
		};
		f.Torso = t => {
			Skin hide = (x, y, z) => z > 0.8f && Math.Abs(x) < 2.8f ? y < -2.4f ? pale : belly : z < -1 && Math.Abs(x) < 2 ? deep : y < -2.4f ? shade : coat;
			if (stone) t.Box(0, 2.9f, 0, 7.4f, 7.8f, 6.2f, hide, 1.3f); else t.Ball(0, 2.8f, 0, 3.9f, 4.4f, 3.4f, hide);
			// the hump of its shoulders
			for (int side = -1; side <= 1; side += 2) { // slabs that do not quite meet
				t.Push(); t.Move(side * 2.1f, 5, -2.2f); t.Turn(side * -14, 12, side * 10); t.Bone(side > 0 ? "slabR" : "slabL");
				if (stone) {
					t.Box(0, 0, 0, 3.8f, 3.8f, 3.8f, (x, y, z) => y > 1.2f ? belly : coat, 0.5f);
					t.Box(side * 0.2f, -3.8f, 0.5f, 3.4f, 3, 3, (x, y, z) => y > 0.8f ? pale : shade, 0.5f);
				}
				t.End(); t.Pop();
			}
			if (!stone) t.Ball(0, 5, -1.5f, 3.9f, 2.6f, 2.8f, (x, y, z) => Math.Abs(x) < 1.6f ? deep : coat);
			if (!stone) { // the spots of a hyena
				t.Painting = true;
				for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3.5f, 1.6f, -1.4f, 0.8f, deep); t.Ball(side * 2.6f, 3.2f, -2.9f, 0.8f, deep); t.Ball(side * 2.3f, 0.4f, -2.7f, 0.7f, deep); }
				t.Painting = false;
			}
			// tail
			t.Push(); t.Move(0, 0.4f, -2.8f); t.Bone("tail1");
			t.Limb(0, 0, 0, 0, -0.6f, -1.8f, 1, 0.9f, deep);
			t.Move(0, -0.6f, -1.8f); t.Bone("tail2");
			t.Limb(0, 0, 0, 0, -1.3f, -0.9f, 1.1f, 0.6f, dark);
			t.End(); t.End(); t.Pop();
			Crest(t, "mane1", stone, 6.6f, -3.3f, 2.4f, deep, dark); Crest(t, "mane2", stone, 4.5f, -3.8f, 2, deep, dark); Crest(t, "mane3", stone, 2.5f, -3.2f, 1.5f, deep, dark);
			if (stone) { // a crack across the chest
				t.Name('x', shade);
				t.Draw(Face.Front, "xx....../.xx...../..x...../..xx..../...xx.../..xx..../..x...../.xx...../.x......", -2.6f, 4.4f, 0.5f);
			}
		};
		f.UpperArm = (t, side, l) => {
			if (stone) t.Box(side * 0.2f, -0.3f, 0, 3.2f, 3.2f, 3.4f, (x, y, z) => y > 0.7f ? belly : coat, 0.6f);
			t.Limb(0, 0, 0, 0, -l, 0, 1.6f, 1.2f, stone ? shade : coat);
		};
		f.Forearm = (t, side, l) => {
			if (stone) t.Box(0, -l * 0.55f, 0, 2.8f, l * 0.8f, 2.8f, deep, 0.5f);
			else t.Limb(0, 0, 0, 0, -l, 0, 1.2f, 1.3f, (x, y, z) => z > l * 0.6f ? dark : deep);
		};
		f.Hand = (t, side) => {
			t.Ball(0, -0.3f, 0, 1.5f, claw);
			t.Push(); t.Move(0, -0.9f, 0.5f); t.Bone(side > 0 ? "clawsR" : "clawsL");
			for (int i = -1; i <= 1; i++) t.Limb(i * 0.9f, 0, 0, i * 1.05f, -1.1f, 0.5f, 0.75f, 0.6f, i == 0 ? pale : stone ? deep : coat);
			t.End(); t.Pop();
			t.Push(); t.Move(0, -0.8f, 1.6f); t.Bone(side > 0 ? "clodR" : "clodL", true);
			t.Turn(25, 20, 30); Rock(t, 1.7f); t.End(); t.Pop();
			if (side < 0) return;
			t.Push(); t.Move(0, -0.3f, 0.3f); t.Bone("pick", true);
			t.Limb(0, 0, -2, 0, 0, 7.4f, 0.65f, 0.65f, (x, y, z) => z < 1 || z > 3.5f && z < 4.3f ? claw : dark);
			t.Box(0, 0, 7, 1.9f, 2.4f, 2.2f, rock[1], 0.4f);
			for (int end = -1; end <= 1; end += 2) { // two points, bent back to the fist
				t.Limb(0, end * 0.6f, 7, 0, end * 2.8f, 6.6f, 1, 0.8f, rock[2]); t.Limb(0, end * 2.8f, 6.6f, 0, end * 4.6f, 5.6f, 0.8f, 0.35f, (x, y, z) => z > 1 ? rock[3] : rock[2]);
			}
			t.End(); t.Pop();
		};
		f.Head = t => {
			t.Move(0, 0, 1.6f);
			// the skull behind the mask
			t.Box(0, 3.3f, -0.6f, 7.6f, 6.6f, 6, (x, y, z) => Math.Abs(x) < 1.6f && (y > 2 || z < -2) ? deep : z < -1.6f || y < -2 ? shade : coat, round);
			// cheek fur sticks out round the mask
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 3.2f, 2.1f, 0.2f); t.Bone(side > 0 ? "cheekR" : "cheekL"); t.Move(side * -3.2f, -2.1f, -0.2f);
				if (!stone) for (int i = 0; i < 3; i++) t.Limb(side * 3.2f, 0.8f + i * 1.3f, 0.2f, side * 4.3f, -0.4f + i * 1.5f, -1.6f, 1.2f, 0.7f, i == 1 ? coat : pale);
				t.Painting = true; t.Box(0, 4.4f, -1.4f, 9, 0.9f, 6, claw); t.Painting = false; // the strap goes over it
				t.End(); t.Pop();
			}

			// ---- the mask: a bent plate with a thick rim, a heavy brow and sunken eyes
			t.Fill(0, 3.3f, 2.6f, 4.4f, 3.9f, 1.8f, (x, y, z) => {
				float bend = x * x * 0.055f, wide = y > -1 ? 4.3f : 4.3f - (-1 - y) * 0.55f;
				return Math.Abs(x) <= wide && z <= 1.4f - bend && z >= -0.8f - bend && y <= (Math.Abs(x) > 3.6f ? 2.8f : 3.3f);
			}, (x, y, z) => Math.Abs(x) > 3.5f || y < -3 ? rim : y > 2.6f ? gold : y > -0.9f ? bronze : gold);
			t.Box(0, 6.1f, 3.6f, 7, 1.2f, 1.4f, gold, 0.3f);           // brow
			t.Box(0, 4.5f, 3.9f, 1.4f, 2.8f, 1.2f, bright, 0.3f);      // bridge of the nose
			t.Carving = true;
			for (int side = -1; side <= 1; side += 2) t.Box(side * 2.05f, 4.5f, 4, 2.4f, 1.4f, 1.4f, black);
			t.Carving = false; t.Painting = true;
			for (int side = -1; side <= 1; side += 2) t.Box(side * 2.05f, 4.5f, 3, 2.4f, 1.4f, 1.6f, black);
			t.Painting = false;
			t.Push(); t.Move(0, 4.5f, 3.2f); t.Bone("eyes", true);
			for (int side = -1; side <= 1; side += 2) t.Box(side * 2.05f, 0, 0.5f, 1.8f, 1, 1, bright);
			t.End(); t.Pop();
			// muzzle and jaw
			t.Box(0, 2.2f, 5.4f, 4, 2.4f, 5, (x, y, z) => y > 0.5f && Math.Abs(x) < 1.1f ? bright : y < -0.7f ? warm : Math.Abs(x) > 1.4f && z < -1 ? gold : bright, 0.7f);
			t.Box(0, 3, 7.7f, 2.4f, 1.3f, 1.2f, black, 0.3f);
			t.Push(); t.Move(0, 0.9f, 3.4f); t.Turn(0, p.Jaw); t.Bone("jaw");
			t.Box(0, 0.1f, 1.9f, 3.2f, 0.6f, 4, black);
			t.Box(0, -0.6f, 1.8f, 3.6f, 1.2f, 4.2f, (x, y, z) => y < -0.2f ? low : gold, 0.4f);
			t.End(); t.Pop();
			// the strap that holds it
			t.Painting = true;
			t.Box(0, 4.4f, -1.4f, 9, 0.9f, 6, claw);
			t.Painting = false;

			// ears
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.6f, 6.4f, -0.8f); t.Turn(side * 15, 0, side * 14); t.Bone(side > 0 ? "earR" : "earL");
				t.Limb(0, 0, 0, 0, 2.3f, 0, 1.3f, 0.6f, claw);
				t.Painting = true; t.Ball(0, 0.7f, 1.1f, 0.7f, 1.2f, 0.6f, shade); t.Painting = false;
				t.End(); t.Pop();
			}
			Crest(t, "crest1", stone, 6.2f, 0.2f, 1.4f, deep, dark); Crest(t, "crest2", stone, 5.6f, -2.2f, 2, deep, dark); Crest(t, "crest3", stone, 3.4f, -3.4f, 2.2f, deep, dark);
		};
		f.Build(s);
		for (int i = 0; i < 5; i++) { // loose stones
			s.Push(); s.Move(Stones[i, 0], Stones[i, 1], Stones[i, 2]); s.Bone("rock" + (i + 1), true);
			s.Turn(i * 50, i * 23, i * 37); Rock(s, Stones[i, 3]);
			s.End(); s.Pop();
		}
	}

	/// Where the loose stones lie: x, y, z, size.
	static readonly float[,] Stones = { { -6, 1.9f, 4.5f, 1.8f }, { 6, 1.7f, 4, 1.6f }, { -3.2f, 1.5f, 8, 1.4f }, { 3.6f, 1.6f, 8, 1.5f }, { 0, 2.2f, 9, 2 } };

	/// A piece of the mane, pointing up and back: a lock, or a slab of rock. A part of its own, which turns at its root.
	static void Crest(Sculptor s, string name, bool stone, float y, float z, float l, Ink ink, Ink tip) {
		s.Push(); s.Move(0, y, z);
		if (!stone) { s.Bone(name); s.Limb(0, -0.3f, 0.3f, 0, l * 0.6f, -l, 1.4f, 0.5f, (a, b, c) => c > l * 0.75f ? tip : ink); }
		else { s.Turn(0, -40); s.Bone(name); s.Box(0, 0.5f, 0, 2.6f, l + 1.8f, 1.5f, (a, b, c) => b > l * 0.5f ? tip : ink, 0.3f); }
		s.End(); s.Pop();
	}
}
}
