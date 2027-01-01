// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid blacksmith = new BlacksmithBody();
	static readonly Moves blacksmithMoves = new BlacksmithMoves();

	static partial void People(string key, int fx, int fy, ref CharLook l) {
		if (key == "blacksmith") { Give(ref l, blacksmith); l.Moves = blacksmithMoves; l.RestX = 0; }
	}
}

/// The original (BlacksmithSprite): one endless forging stroke at 15 frames a second, 12 frames, 0.8 s: 0 0 0 0 0 0 0 1 2 2 2 3. For 0.47 s the hammer
/// rests on the glowing iron; in one frame (0.07 s) the near arm lifts it to the belly, its head tipping up; for 0.2 s it is held up before the chest;
/// then it drops, and in the last frame the iron flares up yellow. As that frame ends, every 0.8 s, the game throws 3 sparks with a clink. Only the near
/// arm with the hammer and the colour of the iron change; head, body, legs and the far arm with the tongs stand still.
/// He never attacks, casts or walks and cannot be hurt (running and dying show frame 0), so there is an idle only.
sealed class BlacksmithMoves : Moves {
	public BlacksmithMoves() { Idle = new BlacksmithIdle(); }
}

/// The troll smith behind his anvil: grey, hunched, with arms like tree trunks, a green crest of hair and a green brow over tiny eyes. The original
/// shows him half turned; the dark strip behind his head is the mane, the dark far arm a glove that holds the glowing iron with tongs.
/// Frames: 0 the hammer rests on the iron, 1 lifting it, 2 raised, 3 the blow (the iron flares up).
/// Parts (L at -x, the arm with the HAMMER, on the left of someone who looks at his face; R at +x, the one with the TONGS):
///   body: only the anvil, which stands still; iron: the glowing piece on it, pivot in its middle; flare (hidden, round the iron, same pivot: move both alike): the iron as it
///   flares up under the blow; spark1..spark5 (hidden): glowing crumbs in the middle of the iron's top, to be thrown out with Move;
///   hips: seat of the trousers, carries everything but the anvil; in it legR shinR footR, legL shinL footL (short: use Plant);
///   belly: with belt and buckle; chest in belly; head in chest, pivot at the neck;
///   in head: jaw (opens with pitch > 0, dark mouth behind it), brow (Move: 0.5 up for surprise, 0.5 down for a frown; further down the eyes show above it), earR earL,
///   mane and maneTip (the strand down the back, two links), crest1..crest3 (tufts of green hair from front to back);
///   armL foreL handL, armR foreR handR: along the body's axes; at rest handL is at (-3.8, 6.6, 4.8), handR at (4.9, 5.8, 5.2), for Reach;
///   handL is fist and hammer in one: its own z runs along the handle to the hammer's head (at rest level, 42 degrees inwards): pitch < 0 tips the head up;
///   handR is glove and tongs in one: turn it so that the tips stay on the iron, at (2.2, 4.3, 8.5).
sealed class BlacksmithBody : Solid {
	public override void Build(Sculptor s) {
		// ---- pose
		int f = s.Column & 3;
		float bow = f == 3 ? 9 : f == 1 ? 3 : f == 2 ? -3 : 6, nod = f == 2 ? 4 : 8;
		// the fist with the hammer, its elbow, and how far the hammer's head is tipped up (0 = the handle is level)
		float hx = f == 2 ? -7 : f == 1 ? -4.6f : -3.8f, hy = f == 2 ? 11.2f : f == 1 ? 7.2f : 6.6f, hz = f == 2 ? 2.8f : f == 1 ? 5.4f : 4.8f;
		float ex = f == 2 ? -7.2f : -6.4f, ey = f == 2 ? 7 : 5.8f, ez = f == 2 ? 1.8f : 0;
		float tip = f == 2 ? 97 : f == 1 ? 24 : 0, aim = f == 2 ? 0 : 42;

		Ink light = s.At(5, 2), skin = s.At(4, 1), mid = s.At(2, 7), shade = s.At(4, 3), dark = s.At(9, 1), deep = s.At(2, 3), mane = s.At(3, 1),
			hair = s.At(5, 0), root = s.At(4, 0), lime = s.At(7, 1), moss = s.At(8, 1), olive = s.At(4, 6), black = s.At(6, 4), iron = s.At(6, 9), wood = s.At(4, 10);

		// ---- anvil with the glowing iron on it. (The order of the parts matters: each is a hair thicker than the one before, so those with long edges come first.)
		s.Move(0, 0, 8.5f);
		s.Box(0, 0.75f, 0, 6, 1.5f, 4.5f, (x, y, z) => y > 0.25f ? iron : black);
		s.Box(0, 1.75f, 0, 3, 1.5f, 2.5f, black);
		s.Box(-0.5f, 3, 0, 7, 1.5f, 3.5f, (x, y, z) => y > 0.25f ? iron : black);
		s.Limb(2.5f, 3, 0, 5.8f, 3.2f, 0, 1.2f, 0.6f, (x, y, z) => y > 0.3f ? iron : black);
		Ink h0 = s.Here(5, 12), h1 = s.Here(6, 12), h2 = s.Here(7, 12), h3 = s.Here(8, 12), h4 = s.Here(9, 12), ember = s.Here(6, 13);
		s.Push(); s.Move(0, 3.75f, 0); s.Bone("iron"); s.Move(0, -3.75f, 0);
		s.Box(0, 3.5f, 0, 6, 0.5f, 2.5f, ember);
		s.Box(0, 4.25f, 0, 5, 1, 1.5f, (x, y, z) => x < -1.5f ? h0 : x < -0.5f ? h1 : x < 0.5f ? h2 : x < 1.5f ? h3 : h4);
		s.End(); s.Pop();
		s.Move(0, 0, -8.5f);

		// ---- everything but the anvil
		s.Push();
		s.Move(0, 4, -0.5f); s.Bone("hips"); s.Move(0, -4, 0.5f);

		// ---- above the hips
		s.Push();
		s.Move(0, 4, -0.5f);
		s.Turn(0, bow);
		s.Ball(0, 0.8f, 0, 4, 2.1f, 3.3f, (x, y, z) => z > 1 ? lime : moss);
		s.Name('p', olive); s.Draw(Face.Back, "pppp/pppp/pppp", 0.5f, 1, 0.5f); // a patch on the seat of the trousers

		s.Name('s', shade); s.Name('d', dark);
		s.Move(0, 1.5f, 0); s.Bone("belly"); s.Move(0, -1.5f, 0);
		s.Ball(0, 2.5f, 0.2f, 4, 2.6f, 3.3f, (x, y, z) => z > 0 ? skin : mid);
		s.Drum(0, 1.75f, 0.1f, 0.8f, 4.2f, 4.2f, mane, 0.84f);
		s.Box(0, 1.75f, 3.5f, 1.5f, 1.5f, 0.8f, wood);
		s.Draw(Face.Back, "d/d/d/d/d/d/d", -0.25f, 5.5f, 0.5f);
		s.Draw(Face.Back, "ss....ss/.ss..ss.", -2, 4.5f, 0.5f);

		s.Move(0, 3.5f, 0); s.Bone("chest"); s.Move(0, -3.5f, 0);
		s.Ball(0, 5, 0, 4.4f, 2.9f, 3.5f, (x, y, z) => z < -2 ? mid : z > 0 && y < -1.2f ? shade : y > -0.3f && z > -1 ? light : skin);
		// the chest in two, the furrow down the back (on the belly's part too)
		s.Draw(Face.Front, "s/s/s", -0.25f, 6, 0.5f);
		s.Draw(Face.Back, "d/d/d/d/d/d/d", -0.25f, 5.5f, 0.5f);
		s.Draw(Face.Back, "ss....ss/.ss..ss.", -2, 4.5f, 0.5f);

		// ---- arms: they belong to the chest, but stand along the body's axes
		float sy = 9.3f - bow * 0.03f, sz = -0.2f + bow * 0.06f;
		s.Push();
		s.Turn(0, -bow); s.Move(0, -4, 0.5f);
		// the one with the hammer
		BlacksmithArm(s, "armL", "foreL", "handL", -4.3f, sy, sz, ex, ey, ez, hx, hy, hz, light, skin, mid, skin, aim, -tip);
		s.Limb(0, 0, -1, 0, 0, 5, 0.7f, 0.7f, wood);
		s.Box(0, 0, 5.2f, 2.5f, 4, 2.5f, (x, y, z) => y > 1 ? iron : black);
		BlacksmithArmEnd(s);
		s.Pop();

		// ---- head
		s.Push();
		s.Move(0, 7, 1);
		s.Turn(0, nod - bow);
		s.Bone("head");
		s.Size(1.12f);
		s.Box(0, 2.9f, 0, 6, 6.2f, 5.5f, (x, y, z) => y > 1 ? z > 0 ? light : skin : z < 0 ? shade : skin, 1.5f);
		s.Box(0, 1, 1.2f, 5.2f, 2.5f, 4.6f, (x, y, z) => y < -0.1f ? Ink.None : skin, 1);                  // the upper lip
		s.Box(0, 0.8f, 1.3f, 3.6f, 0.9f, 3.4f, black);                                              // the mouth, seen when the jaw drops
		s.Ball(0, 2, 3, 0.9f, 1, 1.4f, (x, y, z) => y > 0 ? light : skin);                          // the nose
		s.Name('#', black);
		for (int side = -1; side <= 1; side += 2) s.Draw(Face.Front, "##/##", side * 1.6f - 0.5f, 3.35f, 0.5f);
		s.Push(); s.Move(0, 1, -0.6f); s.Bone("jaw"); s.Move(0, -1, 0.6f);
		s.Box(0, 1, 1.2f, 5.2f, 2.5f, 4.6f, (x, y, z) => y >= -0.1f ? Ink.None : y < -0.6f ? olive : skin, 1);
		s.Draw(Face.Front, "dddddd", -1.5f, 0.95f, 0.5f);
		s.End(); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 2.8f, 2.9f, -0.2f); s.Bone(side > 0 ? "earR" : "earL");
			s.Limb(0, 0, 0, side * 2.2f, 0.9f, -0.8f, 1.1f, 0.6f, (x, y, z) => z > 1.6f ? deep : dark);
			s.End(); s.Pop();
		}
		// the mane from the crown to between the shoulders, the brow, and the crest
		s.Box(0, 2.8f, -2.5f, 5, 5.2f, 1.8f, mane, 0.8f);
		s.Push(); s.Move(0, 1.5f, -2.9f); s.Bone("mane");
		s.Limb(0, 0, 0, 0, -1.95f, -0.6f, 1.9f, 1.35f, mane);
		s.Move(0, -1.95f, -0.6f); s.Bone("maneTip");
		s.Limb(0, 0, 0, 0, -1.95f, -0.6f, 1.35f, 0.8f, mane);
		s.End(); s.End(); s.Pop();
		s.Push(); s.Move(0, 4.05f, 2.7f); s.Bone("brow");
		s.Box(0, 0, 0, 5.8f, 0.95f, 1.1f, (x, y, z) => y > 0 ? lime : moss, 0.3f); // one level brow right across
		s.End(); s.Pop();
		for (int i = 0; i < 4; i++) { // the last tuft goes with the third
			if (i < 3) { s.Push(); s.Move(0, 5 - i * i * 0.18f, 1.7f - i * 1.5f); s.Bone(Crest[i]); s.Move(0, i * i * 0.18f - 5, i * 1.5f - 1.7f); }
			s.Box(0, 6 - i * i * 0.18f, 1.7f - i * 1.5f, i == 0 ? 2 : 2.5f, 2.2f, 1.5f, (x, y, z) => y < -0.4f || Math.Abs(x) > 1 ? root : hair, 0.3f);
			if (i != 2) { s.End(); s.Pop(); }
		}
		s.End();
		s.Pop();

		// ---- the arm with the tongs
		s.Turn(0, -bow); s.Move(0, -4, 0.5f);
		BlacksmithArm(s, "armR", "foreR", "handR", 4.3f, sy, sz, 6.4f, 5.8f, 0.8f, 4.9f, 5.8f, 5.2f, light, skin, deep, deep);
		s.Move(-4.9f, -5.8f, -5.2f);
		s.Limb(6, 6.6f, 3.6f, 2.2f, 4.3f, 8.2f, 0.6f, 0.6f, iron);
		s.Limb(4.7f, 6.6f, 3.6f, 2.2f, 4.3f, 8.9f, 0.6f, 0.6f, iron);
		BlacksmithArmEnd(s);
		s.End(); s.End(); // chest, belly
		s.Pop();

		// ---- legs: short, in green trousers, bare feet
		for (int side = -1; side <= 1; side += 2) {
			bool r = side > 0;
			s.Push();
			s.Move(side * 2, 4.5f, -0.5f); s.Bone(r ? "legR" : "legL");
			s.Limb(0, 0, 0, side * 0.35f, -1.35f, 0.1f, 2.1f, 1.85f, moss);
			s.Push(); s.Move(side * -2, -0.5f, 0); s.Turn(0, bow); s.Draw(Face.Back, "pppp/pppp/pppp", 0.5f, 1, 0.5f); s.Pop(); // the patch on the seat
			s.Move(side * 0.35f, -1.35f, 0.1f); s.Bone(r ? "shinR" : "shinL");
			s.Limb(0, 0, 0, side * 0.35f, -1.35f, 0.1f, 1.85f, 1.6f, (x, y, z) => z > 1 ? olive : moss);
			s.Move(side * 0.35f, -1.35f, 0.1f); s.Bone(r ? "footR" : "footL"); s.Move(side * -2.7f, -1.8f, 0.3f);
			s.Box(side * 2.8f, 0.75f, 0.6f, 3, 1.5f, 4.5f, (x, y, z) => z > 1.25f ? mid : shade, 0.7f);
			s.Name('n', deep); s.Draw(Face.Front, "n.n", side * 2.8f - 0.75f, 0.5f, 0.5f, 4, 2);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.End(); // hips
		s.Pop();

		// ---- what the blow shows, in the colours of its frame
		s.Move(0, 0, 8.5f);
		Ink f0 = s.At(44, 12), f1 = s.At(45, 12), f2 = s.At(46, 12), f3 = s.At(47, 12), f4 = s.At(48, 12);
		s.Push(); s.Move(0, 3.75f, 0); s.Bone("flare", true);
		s.Box(0, 0.25f, 0, 7, 1, 3.5f, f4, 0.4f);
		s.Box(0, 0.5f, 0, 6, 2, 2.5f, (x, y, z) => x < -1.5f ? f0 : x < -0.5f ? f1 : x < 0.5f ? f2 : x < 1.5f ? f3 : f4, 0.4f);
		s.End(); s.Pop();
		for (int i = 0; i < 5; i++) { s.Push(); s.Move(0, 4.75f, 0); s.Bone(Sparks[i], true); s.Box(0, 0, 0, 1, 1, 1, (i & 1) == 0 ? f2 : f1); s.End(); s.Pop(); }
	}

	static readonly string[] Sparks = { "spark1", "spark2", "spark3", "spark4", "spark5" }, Crest = { "crest1", "crest2", "crest3" };

	/// Ends at the hand, along whose axes the tool is built; its part is still open.
	static void BlacksmithArm(Sculptor s, string arm, string foreArm, string hand, float sx, float sy, float sz, float ex, float ey, float ez, float hx, float hy, float hz, Ink light, Ink skin, Ink fore, Ink fist, float yaw = 0, float pitch = 0) {
		s.Push();
		s.Move(sx, sy - 0.5f, sz); s.Bone(arm);
		float ux = ex - sx, uy = ey - sy + 0.5f, uz = ez - sz, length = (float)Math.Sqrt(ux * ux + uy * uy + uz * uz);
		s.Limb(0, 0, 0, ux, uy, uz, 1.8f, 1.5f, (x, y, z) => z > length ? Ink.None : skin); // the elbow's ball belongs to the forearm alone
		s.Ball(0, 0.2f, 0, 2.1f, light);
		s.Move(ex - sx, ey - sy + 0.5f, ez - sz); s.Bone(foreArm);
		s.Limb(0, 0, 0, hx - ex, hy - ey, hz - ez, 1.5f, 1.3f, fore);
		s.Move(hx - ex, hy - ey, hz - ez); s.Turn(yaw, pitch); s.Bone(hand);
		s.Ball(0, 0, 0, 1.5f, fist);
	}
	static void BlacksmithArmEnd(Sculptor s) { s.End(); s.End(); s.End(); s.Pop(); }
}
}
