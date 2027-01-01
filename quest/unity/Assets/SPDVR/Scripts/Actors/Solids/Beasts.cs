// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid rat = new RatBody();
	static readonly Moves ratMoves = new RatMoves();

	static partial void Beasts(string key, int fx, int fy, ref CharLook l) {
		if (key != "rat") return;
		Give(ref l, rat);
		if (fx / 16 <= 10) { l.Moves = ratMoves; l.RestX = 0; } // from 11 on it dies
	}
}

/// What the original does (RatSprite, AlbinoSprite, FetidRatSprite; the three rows have the same pictures in other colours):
/// Idle, 2 fps, frames 0 0 0 1: sits up on its haunches, paws at the chest, and after a second and a half jerks its head round to the other side for
/// half a second. The body, the paws and the tail keep still. By the user's wish it does just that here: it sits and looks around, no hopping.
/// Attack, 15 fps, frames 2 3 4 5 (0): ducks by a px with the nose ahead; lunges, back bowed, neck long, the jaws wide open and red; the mouth is shut
/// again with the head still far ahead; draws back; sits. The paws stay at the chest and the hind feet where they are: it is a bite and nothing else.
/// The damage falls when the frames are through: after 4 of them (0.27 s) with the albino, 5 (0.33 s, the last is the sitting rat) with the others.
/// It only ever fights close. What its bite does besides (the albino's makes one bleed, the fetid one's leaves ooze) and the fetid one's stench clouds
/// are effects of the game, not other movements, so all three share both motions; p.Row tells them apart (0 rat, 1 albino, 2 fetid).
sealed class RatMoves : Moves {
	public RatMoves() { Idle = new RatIdle(); Attack = new RatAttack(); }
	// operating and whatever else has no pictures of its own here: it goes on sitting
	public override Motion For(Act a, int column, bool far) => a == Act.Attack || a == Act.Zap ? Attack : a == Act.Run || a == Act.Die ? null : Idle;
}

/// A fat rat that sits up on its haunches, paws at the chest, snout forwards, the naked tail on the floor behind it.
/// Rows: sewer rat, albino, fetid rat. Frames: 0 1 idle (looks round), 2-5 biting, 6-10 hopping, 11-14 dying: it falls on its back.
/// Parts (R is +x; the left ones are mirrored, so the same numbers give the mirror image: yaw > 0 and x > 0 are OUTWARDS on both sides):
///   hips         everything hangs on it: move it up for a hop, turn it to lean; has no shape of its own. Pivot in the middle of the haunches
///     rump       the ball of the haunches alone, pivot on the floor: Squash it for breathing and landing, nothing else is stretched with it
///     legR/L     thigh, pivot at the hip, high and behind;  shinR/L  from the knee in front down to the heel, hidden in the thigh until the leg stretches
///       footR/L  pivot at the heel. Plant("legR", "shinR", "footR") works: about 2 px up before the leg is straight;
///              in the air Turn the foot by pitch 60 to let it hang, as in the original's frames 7-9
///     tail1-tail4  links from the root to the tip, each pivot at its front end, lying on the floor behind (-z): pitch > 0 lifts the tip, yaw > 0 swings it to -x
///     torso      pivot in the haunches: pitch > 0 bows forwards (original: 14 ducking, 36 biting)
///       chest    the ball of the ribs alone: Size it for breathing
///       armR/L, foreR/L, handR/L  shoulder, elbow, paw in front of the chest
///       head   pivot at the back of the skull: yaw looks round (original: 38), pitch < 0 lifts the nose (original: -44 with the torso bowed 36);
///            Move it along z to stretch the neck (original 2.2; up to about 3 before one sees the gap)
///         jaw  pitch > 0 opens (original 38): red inside and at the roof of the mouth
///         nose the tip: twitch it with small Move and Size;  earR/L  pivot at the root: yaw and roll to prick, pitch < 0 lays them back
///         teeth (hidden) two incisors, for the open mouth;  lids (hidden)  both eyelids, closed: Show = 1 for a blink
sealed class RatBody : Solid {
	struct Pose {
		/// px: off the floor, forwards, head further out of the body
		public float Hop, Ahead, Reach;
		/// degrees: body bows forwards, nose down, head to +x, whole rat tips backwards
		public float Bow, Nod, Look, Fall;
		/// 0..1: mouth open, paws stretched forwards, legs hanging down, tail raised
		public float Bite, Grab, Dangle, Tail;
		/// haunches pressed flat (1 = not)
		public float Squash;
		public bool Blind;
	}

	static readonly string[] TailLinks = { "tail1", "tail2", "tail3", "tail4" };

	static Pose At(int frame) {
		var p = new Pose { Squash = 1 };
		switch (frame) {
			case 1: p.Look = -38; break;
			case 2: p.Bow = 14; p.Squash = 0.92f; p.Ahead = -0.5f; p.Nod = -8; break;
			case 3: p.Bow = 36; p.Reach = 2.2f; p.Ahead = 2.5f; p.Nod = -44; p.Bite = 1; p.Grab = 1; p.Squash = 0.92f; break;
			case 4: p.Bow = 30; p.Reach = 1.5f; p.Ahead = 2; p.Nod = -32; p.Grab = 0.6f; p.Squash = 0.92f; break;
			case 5: p.Bow = 16; p.Ahead = 0.5f; p.Nod = -10; p.Squash = 0.95f; break;
			case 6: p.Bow = 8; p.Nod = -28; break;
			case 7: p.Hop = 2; p.Bow = 10; p.Nod = -26; p.Dangle = 1; p.Grab = 0.3f; break;
			case 8: p.Hop = 3; p.Bow = 12; p.Nod = -8; p.Dangle = 1; p.Grab = 0.5f; p.Tail = 0.3f; break;
			case 9: p.Hop = 2; p.Bow = 14; p.Dangle = 0.7f; p.Grab = 0.3f; p.Tail = 1; break;
			case 10: p.Bow = 14; p.Nod = -4; p.Squash = 0.88f; p.Tail = 0.5f; break;
			case 11: p.Hop = 2; p.Bow = -6; p.Dangle = 1; p.Grab = 0.3f; p.Blind = true; break;
			case 12: p.Hop = 1; p.Fall = 40; p.Dangle = 0.5f; p.Grab = 0.5f; p.Nod = 8; p.Blind = true; break;
			case 13: p.Hop = 0.5f; p.Fall = 72; p.Dangle = 0.3f; p.Grab = 0.6f; p.Nod = 6; p.Blind = true; break;
			case 14: p.Fall = 90; p.Dangle = 0.3f; p.Grab = 0.3f; p.Nod = 0; p.Blind = true; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		Ink rim = s.At(5, 3), ear = s.At(6, 4), light = s.At(8, 4), fur = s.At(7, 5), eye = s.At(9, 5), dim = s.At(9, 8), black = s.At(10, 8),
			nose = s.At(13, 8), paw = s.At(9, 10), deep = s.At(4, 11), tail = s.At(1, 14), root = s.At(3, 14), throat = s.At(60, 9);
		float back = p.Fall / 90;

		// The order of the parts matters a little: the kit makes each part a hair thicker than the one before, which from the 21st on shows as an
		// outline; so the small ones come last.
		s.Move(0, 3, -0.8f); s.Bone("hips"); s.Move(0, -3, 0.8f);
		// ---- the tail stays on the floor
		float ty = p.Hop * 0.6f, tz = p.Ahead - 4.2f;
		if (back > 0) { tz = 4; ty = (1 - back) * 1.5f; }
		float[] tx = { 0, 0.8f, 1.6f, 1.2f, -0.2f, -1.2f };
		s.Push(); // End goes back to the pivot, not to before it
		for (int i = 0; i < 5; i++) {
			float dir = back > 0.5f ? 1 : -1, a = p.Tail * i * i * 0.22f, b = p.Tail * (i + 1) * (i + 1) * 0.22f;
			float y = 1 + ty + a, z = tz + dir * i * 1.6f;
			if (i < 4) { s.Move(tx[i], y, z); s.Bone(TailLinks[i]); s.Move(-tx[i], -y, -z); }
			s.Limb(tx[i], y, z, tx[i + 1], 1 + ty + b, tz + dir * (i + 1) * 1.6f, 1 - i * 0.07f, 0.93f - i * 0.07f, i == 0 ? ear : i == 1 ? root : tail);
		}
		for (int i = 0; i < 4; i++) s.End();
		s.Pop();

		s.Push();
		s.Move(0, p.Hop + back * 4.9f, p.Ahead + back * 5);
		s.Turn(0, -p.Fall);

		// ---- haunches, thighs and feet
		s.Push();
		s.Size(1, p.Squash, 1);
		s.Push();
		s.Move(0, 0, -0.8f); s.Bone("rump"); s.Move(0, 0, 0.8f);
		s.Ball(0, 4, -0.8f, 4.3f, 4, 4.2f, (x, y, z) => y < -2.8f ? (back > 0 ? dim : deep) : z > 1.5f && Math.Abs(x) < 2.3f ? light : z < -1 && Math.Abs(x) < 1.5f ? rim : fur);
		s.End();
		s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(3, 5.6f, -1.6f); s.Bone(side > 0 ? "legR" : "legL"); s.Move(-3, -5.6f, 1.6f);
			s.Ball(3.4f, 3, 0.8f, 1.9f, 3, 3, (x, y, z) => { float r = y * y + z * z; return y < -1.9f ? deep : r > 5.3f && y > -1 && x > 0.3f ? rim : fur; });
			s.Move(3.3f, 3.2f, 2.6f); s.Bone(side > 0 ? "shinR" : "shinL"); s.Move(-3.3f, -3.2f, -2.6f);
			s.Limb(3.3f, 3.1f, 2, 2.9f, 1, 1.5f, 0.9f, 0.75f, (x, y, z) => z > 1.6f ? nose : fur); // all inside the thigh at rest
			s.Move(2.9f, 0.8f, 1.5f);
			s.Turn(8, p.Dangle * 60);
			s.Bone(side > 0 ? "footR" : "footL");
			s.Limb(0, 0, 0, 0, -0.1f, 3.4f, 0.8f, 0.9f, nose);
			s.End();
			s.End();
			s.End();
			s.Pop();
		}
		s.Pop();

		// ---- chest, arms and head bow over the haunches
		s.Move(0, 4.5f * p.Squash, -0.8f);
		s.Turn(0, p.Bow);
		s.Bone("torso");
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			float gx = 1.4f, gy = 1 + p.Grab * 1.6f, gz = 4.2f + p.Grab * 2.6f;
			s.Move(2.9f, 2.9f, 1.2f); s.Bone(side > 0 ? "armR" : "armL"); s.Move(-2.9f, -2.9f, -1.2f);
			s.Limb(2.9f, 2.9f, 1.2f, 3, 1.1f, 2.7f, 1.3f, 1, fur);
			s.Move(3, 1.1f, 2.7f); s.Bone(side > 0 ? "foreR" : "foreL"); s.Move(-3, -1.1f, -2.7f);
			s.Limb(3, 1.1f, 2.7f, gx, gy, gz, 1, 0.8f, rim);
			s.Move(gx, gy, gz); s.Bone(side > 0 ? "handR" : "handL");
			s.Ball(0, 0, 0.4f, 0.9f, paw);
			s.End();
			s.End();
			s.End();
			s.Pop();
		}
		s.Push();
		s.Move(0, 5.3f, 1 + p.Reach);
		s.Turn(p.Look, p.Nod);
		s.Size(1.1f);
		s.Move(0, -0.8f, -1.2f); s.Bone("head"); s.Move(0, 0.8f, 1.2f);
		Head(s, p, rim, ear, light, fur, eye, dim, nose, throat, new Ink(8, s.FrameH + 4));
		s.End();
		s.Pop();
		s.Move(0, 2.4f, 0.4f); s.Bone("chest"); s.Move(0, -2.4f, -0.4f);
		s.Ball(0, 2.4f, 0.4f, 3.5f, 3.6f, 3.2f, (x, y, z) => z > 1.2f && Math.Abs(x) < 2 ? light : z < -0.8f && Math.Abs(x) < 1.5f ? rim : fur);
		s.End();
		s.End();
		s.Pop();
		s.End();
	}

	/// Round the middle of the skull.
	static void Head(Sculptor s, in Pose p, Ink rim, Ink ear, Ink light, Ink fur, Ink eye, Ink dim, Ink nose, Ink throat, Ink white) {
		s.Ball(0, 0, 0, 3.3f, 2.8f, 3.2f, (x, y, z) => y > 2.1f || z < -1.8f ? rim : y > 0.9f && z > 0 ? light : fur);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			s.Move(side * 2.4f, 2.2f, -0.6f);
			s.Turn(side * 20, 0, side * 20);
			s.Painting = true; s.Ball(0, -0.1f, 0.8f, 0.8f, 0.8f, 0.8f, ear); s.Painting = false; // and a little on the skull below
			s.Move(0, -1, 0); s.Bone(side > 0 ? "earR" : "earL"); s.Move(0, 1, 0);
			s.Ball(0, 0, 0, 1.35f, 1.35f, 0.8f, rim);
			s.Painting = true; s.Ball(0, -0.1f, 0.8f, 0.8f, 0.8f, 0.8f, ear); s.Painting = false;
			s.End();
			s.Pop();
		}
		// snout and lower jaw; the chin is fur, a little darker underneath: drawn black as in the sprite it looks like a beard
		s.Limb(0, -0.3f, 1.8f, 0, -0.7f, 5, 2.2f, 1.1f, (x, y, z) => y > 0.5f ? light : fur);
		bool open = p.Bite > 0;
		// what of the jaw is within the snout while it is shut: red, seen only when it opens
		static bool Inside(float x, float y, float z) { float t = (z - 0.3f) / 3.2f, r = 1.6f - 1.1f * t, h = y - 1.4f + 0.4f * t; return r > 0 && x * x + h * h < r * r; }
		s.Push();
		s.Move(0, -1.5f, 1.5f);
		// the roof of the mouth: red only where the closed jaw covers it
		s.Painting = true; s.Limb(0, -0.2f, 0.3f, 0, -0.1f, 2.6f, 1.1f, 0.45f, throat); s.Painting = false;
		s.Turn(0, p.Bite * 38);
		s.Bone("jaw");
		s.Limb(0, -0.2f, 0, 0, -0.1f, 2.8f, 1.5f, 0.8f, (x, y, z) => y > 0 && (open || Inside(x, y, z)) ? throat : y < -0.4f ? dim : fur);
		s.End();
		s.Pop();
		s.Move(0, -0.5f, 5); s.Bone("nose"); s.Move(0, 0.5f, -5);
		s.Ball(0, -0.3f, 5.9f, 0.75f, nose);
		s.End();
		s.Move(0, 0.5f, -5);
		for (int side = -1; side <= 1; side += 2) {
			if (p.Blind) s.Ball(side * 1.9f, 0.8f, 2.4f, 0.9f, 0.5f, 0.7f, dim);
			else s.Ball(side * 1.9f, 0.8f, 2.3f, 0.85f, 0.85f, 0.9f, eye);
		}
		s.Move(0, 0.8f, 1.5f); s.Bone("lids", true);
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 1.8f, 0, 0.8f, 1.15f, 1.1f, 1.25f, (x, y, z) => y < -0.3f ? dim : fur);
		s.End();
		s.Move(0, -0.8f, -1.5f);
		// two incisors under the tip of the snout, in the white of the albino's fur
		s.Push();
		s.Move(0, -1.3f, 4.5f);
		s.Bone("teeth", true);
		s.Box(-0.35f, -0.3f, -0.2f, 0.5f, 1.2f, 0.5f, white); s.Box(0.35f, -0.3f, -0.2f, 0.5f, 1.2f, 0.5f, white);
		s.End();
		s.Pop();
	}
}
}
