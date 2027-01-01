// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid sheep = new SheepBody();
	static readonly Moves sheepMoves = new SheepMoves();

	static partial void Sheet_sheep(string key, int fx, int fy, ref CharLook l) { if (key == "sheep") { Give(ref l, sheep); l.Moves = sheepMoves; l.RestX = 0; } }
}

/// Original (SheepSprite): idle 0 x12, 1 2 3, 0 at 8 fps: it stands stock-still and stares for a second and a half, then chews the cud once: the
/// jaw drops and goes round from one side over the middle to the other, with a bit of pink under the nose (3/8 s), and shuts. Nothing else moves.
/// It never fights (an NPC that only says "Baa!" when touched and vanishes after a while), so there is no attack; the sprite's run and attack are
/// copies of the idle that the game never plays for it. Dying is the standing frame, fading.
sealed class SheepMoves : Moves {
	public SheepMoves() { Idle = new SheepIdle(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Other ? Idle : base.For(a, column, far);
}

/// A big round fleece of thick curls on four short legs, with a long white face, hanging pink ears and a stub of a tail. The original
/// is half turned to the left. Frames: 0 standing (also running and dying), 1-3 chewing: the jaw goes round from the left to the right.
/// Parts (F front, B hind; R at +x; on the L ear the same numbers give the mirror image):
///   trunk: everything, legs too, turns round the middle of the belly; with p.Plant("legFR", "shinFR", "footFR") and so on the hooves stay put
///   fleece: only the wool of the body, for breathing and wobbling (Squash), head, legs and tail do not stretch with it
///   legFR shinFR footFR, legFL.., legBR.., legBL..: the four short legs, hip, knee and hoof
///   neck: turns deep in the chest and takes the head along (lowering to graze, looking up); head: turns behind the face
///   jaw: turns at its hinge below the ears; Move it sideways to chew; tongue: pink, lies hidden in the mouth on the jaw, move it forwards (+z) to show it
///   earR earTipR, earL earTipL: pitch flaps them forwards, roll lifts (-) or drops (+) them; tuft: the wool on the forehead
///   lidR lidL: hidden eyelids, Show = 1 shuts the eye (Size in y from 0 to 1 lets them come down from above)
///   tail tailTip: the stub, hanging down; roll wags it, positive pitch lifts it backwards
sealed class SheepBody : Solid {
	// the fleece: curls sit on an egg with these half sizes round (0, MidY, MidZ)
	const float MidY = 8.7f, MidZ = -1.5f, EggX = 5.2f, EggY = 4.1f, EggZ = 5.9f, Curl = 2.7f;
	static readonly float[][] curls = Curls();

	// where the locks are drawn: from the right side (-z, y; the same on the left), from behind (x, y), from above (x, -z)
	static readonly float[] onSide = { -3.5f, 11, 0, 12.5f, 3.5f, 11.5f, 6.5f, 10.5f, -2, 9, 1.5f, 10, 5, 8.5f, -4, 7, 0, 7, 3, 7, 7, 7 },
		onEnds = { -2.5f, 12, 2.5f, 12, -5, 10, 5, 10, -3, 8.5f, 3, 8.5f, -5, 6.5f, 5, 6.5f, -1.5f, 6, 1.5f, 6 },
		onTop = { -2, 7, 2, 7, 0, 4.5f, -3, 3, 3, 3, -1.5f, 0, 1.5f, 0, -3.5f, -2, 3.5f, -2 };

	/// Rings of curls from the rump to the chest, every other ring shifted by half a curl; left and right are alike.
	static float[][] Curls() {
		var all = new List<float[]>();
		float[] along = { -1, -0.76f, -0.26f, 0.26f, 0.76f, 1 };
		int[] count = { 1, 6, 8, 8, 6, 1 };
		for (int r = 0; r < along.Length; r++) {
			float wide = (float)Math.Pow(1 - Math.Pow(Math.Abs(along[r]), 2.6), 1 / 2.6); // fuller than an egg
			for (int i = 0; i < count[r]; i++) {
				float a = 360f / count[r] * (i + (r & 1) * 0.5f);
				all.Add(new[] { Sculptor.Sin(a) * wide * EggX, Sculptor.Cos(a) * wide * EggY, along[r] * EggZ });
			}
		}
		return all.ToArray();
	}

	public override void Build(Sculptor s) {
		// ---- pose
		int f = s.Column;
		float jawSide = f == 1 ? -0.9f : f == 3 ? 0.9f : 0, jawDown = f == 1 || f == 3 ? 0.8f : f == 2 ? 1.1f : 0, nod = f == 0 ? 0 : 2;

		Ink wool = s.At(5, 2), crease = s.At(8, 1), shadow = s.At(4, 12), rim = s.At(5, 0), white = s.At(3, 7), grey = s.At(1, 7), pink = s.At(0, 5),
			black = s.At(2, 6), dark = s.At(3, 9), leg = s.At(2, 12), foot = s.At(2, 14);

		s.Name('d', shadow); s.Name('c', crease); s.Name('n', dark);
		s.Move(0, 5, MidZ); s.Bone("trunk"); s.Move(0, -5, -MidZ);

		// ---- fleece
		s.Move(0, MidY, MidZ); s.Bone("fleece"); s.Move(0, -MidY, -MidZ);
		s.Fill(0, MidY, MidZ, EggX + Curl, EggY + Curl, EggZ + Curl, InFleece, (x, y, z) => y < -4.8f ? shadow : y < -3.6f ? crease : wool);
		// locks of wool all over it, where the original has its darker dots
		const string Lock = "c..c/.cc.";
		for (int i = 0; i < onSide.Length; i += 2) {
			s.Draw(Face.Right, Lock, onSide[i] - 1, onSide[i + 1], 0.5f);
			s.Draw(Face.Left, Lock, -onSide[i] - 1, onSide[i + 1], 0.5f);
		}
		for (int i = 0; i < onEnds.Length; i += 2) {
			s.Draw(Face.Back, Lock, onEnds[i] - 1, onEnds[i + 1], 0.5f);
		}
		for (int i = 0; i < onTop.Length; i += 2) s.Draw(Face.Top, Lock, onTop[i] - 1, onTop[i + 1], 0.5f);
		s.End();
		s.Move(0, -MidY, -MidZ);
		// ---- head (early: the later a part, the more it is puffed up by the kit, by a hair)
		s.Push();
		s.Move(0, 8.8f, 2); s.Bone("neck");
		s.Limb(0, 0, 0, 0, 0.6f, 2.4f, 3, 2.6f, wool);                                                        // inside the chest until the head moves away
		s.Move(0, 0.8f, 4.4f);
		s.Turn(0, nod);
		s.Bone("head");
		s.Ball(0, 0.2f, -0.4f, 4, 4, 2.2f, grey);                                                             // the wool round the face lies in the shade
		s.Limb(0, 0.3f, 1, 0, -3, 3.2f, 2.7f, 2.2f, white);                                                   // the long face
		s.Painting = true; if (jawDown == 0) s.Box(0, -5, 2.9f, 2.5f, 1.2f, 2.3f, pink); s.Painting = false;                    // the palate, covered by the jaw
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(2.2f, 1.4f, 0.8f); s.Bone(side > 0 ? "earR" : "earL");
			s.Limb(0, 0, 0, 3.7f, -0.9f, 0.4f, 0.8f, 1.1f, (x, y, z) => z < 2.6f ? pink : Ink.None);
			s.Move(1.85f, -0.45f, 0.2f); s.Bone(side > 0 ? "earTipR" : "earTipL");
			s.Limb(-1.85f, 0.45f, -0.2f, 1.85f, -0.45f, 0.2f, 0.8f, 1.1f, (x, y, z) => z > 1.2f ? pink : Ink.None);
			s.End();
			s.End();
			s.Pop();
			s.Box(side * 2, 0.25f, 3.1f, 1, 1.5f, 1.4f, black);
			s.Push();
			s.Move(side * 2, 1.25f, 3.1f); s.Bone(side > 0 ? "lidR" : "lidL", true);
			s.Box(0, -1, 0.1f, 1.6f, 2, 1.9f, grey);
			s.End();
			s.Pop();
		}
		s.Draw(Face.Front, "nnnn/.nn.", -1, -2.4f, 0.5f);
		// the lower jaw
		s.Push();
		s.Move(0, -3.8f, 0.8f); s.Bone("jaw"); s.Move(0, 3.8f, -0.8f);
		s.Box(jawSide, -4.9f - jawDown, 2.9f, 3, 1.6f, 3, grey, 0.7f);
		if (jawDown > 0) s.Box(jawSide, -4.9f, 3.3f, 2.4f, 1.1f, 3, pink, 0.4f);
		s.Move(0, -4.2f, 2); s.Bone("tongue");
		if (jawDown == 0) s.Box(0, 0, 1, 2.2f, 0.9f, 2.2f, pink, 0.4f);
		s.End();
		s.End();
		s.Pop();
		// the tuft on the forehead, with its shadow on the face
		s.Push();
		s.Move(0, 2.3f, 0.4f); s.Bone("tuft"); s.Move(0, -2.3f, -0.4f);
		s.Ball(0, 2.3f, 1.2f, 2.5f, 0.8f, 2.1f, shadow);
		s.Ball(0, 3.3f, 0.6f, 2.1f, 1.6f, 2.5f, wool);
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 2.2f, 2.9f, 0.1f, 1.7f, 1.4f, 2.1f, wool);
		s.End();
		s.Pop();
		s.End();
		s.End();
		s.Pop();

		// the tail, in two links
		s.Move(0, 10.4f, MidZ - 7.8f); s.Bone("tail");
		s.Limb(0, 0, 0, 0, -3.4f, -1.2f, 1, 1.4f, (x, y, z) => z < 2.6f ? wool : Ink.None);
		s.Move(0, -1.7f, -0.6f); s.Bone("tailTip");
		s.Limb(0, 1.7f, 0.6f, 0, -1.7f, -0.6f, 1, 1.4f, (x, y, z) => z > 3.6f ? crease : z > 1 ? wool : Ink.None);
		s.End();
		s.Move(0, 1.7f, 0.6f);
		s.End();
		s.Move(0, -10.4f, 7.8f - MidZ);

		// ---- legs
		for (int side = -1; side <= 1; side += 2) foreach (float z in new[] { 3.2f, -5.8f }) {
			string which = (z > 0 ? "F" : "B") + (side > 0 ? "R" : "L");
			float x = side * 3.4f;
			s.Move(x, 4.9f, z); s.Bone("leg" + which);
			s.Limb(-side, 1.4f, z > 0 ? -1 : 1.2f, 0, -0.4f, 0, 0.9f, 0.9f, leg);                                           // the root, inside the wool
			s.Limb(0, -0.4f, 0, 0, -3.7f, 0, 1.2f, 1, (a, b, c) => c < 2.3f ? leg : Ink.None);
			s.Move(0, -2.05f, 0); s.Bone("shin" + which);
			s.Limb(0, 1.65f, 0, 0, -1.65f, 0, 1.2f, 1, (a, b, c) => c > 0.2f ? leg : Ink.None);                 // up into the wool, so that no seam shows
			s.Move(0, -1.65f, 0); s.Bone("foot" + which);
			s.Box(0, -0.45f, 0.25f, 2.5f, 1.5f, 2.5f, foot, 0.5f);
			s.Move(-x, -1.2f, -z);
			foreach (float cleft in new[] { -3.5f, 3 }) s.Draw(z > 0 ? Face.Front : Face.Back, "d/d", cleft, 1, 0.5f); // the clefts of the hooves
			s.End();
			s.Move(0, 1.65f, 0);
			s.End();
			s.Move(0, 2.05f, 0);
			s.End();
			s.Move(-x, -4.9f, -z);
		}
		s.End();
	}

	static float Square(float x, float y, float z) => x * x + y * y + z * z;

	static bool InFleece(float x, float y, float z) {
		if (Square(x / (EggX + 1.2f), y / (EggY + 1.2f), z / (EggZ + 1.2f)) <= 1) return true;
		foreach (var c in curls) if (Square(x - c[0], y - c[1], z - c[2]) <= Curl * Curl) return true;
		return false;
	}
}
}
