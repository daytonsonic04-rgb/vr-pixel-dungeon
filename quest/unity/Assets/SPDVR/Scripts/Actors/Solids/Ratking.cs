// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid ratking = new RatkingBody();
	static readonly Moves ratkingMoves = new RatkingMoves();

	static partial void Sheet_ratking(string key, int fx, int fy, ref CharLook l) {
		if (key == "ratking") { Give(ref l, ratking); l.Moves = ratkingMoves; l.RestX = 0; /* all four outfits: one row each, sitting at ease in column 0 */ }
	}
}

/// Original (RatKingSprite; the same for all four outfits): idle 0 0 0 1 at 2 fps, a loop of 2 s: for a second and a half he sits quite still on his haunches, paws
/// folded on the belly, and looks ahead; then for half a second only the head, with crown and ears, snaps round to look over the other shoulder, and back again.
/// Attack 0 at 15 fps: one single frame, the sitting one, so nothing moves; the blow would land after 1/15 s. He is an NPC who never picks an enemy, so the game does not
/// play it by itself; the motion is there for completeness. No spell, no other action. Run (2-6, 10 fps, hopping) and dying (0) stay as they are.
sealed class RatkingMoves : Moves {
	public RatkingMoves() { Idle = new RatkingIdle(); Attack = new RatkingAttack(); }
}

/// The Rat King: a very fat rat that sits on its haunches like on a throne, paws on the belly, a golden bracelet on one wrist.
/// Rows: old crown with a broken point, polished crown (Ratmogrify), tall green crown (April fools), red winter cap.
/// Frames: 0 1 idle (looks round), 2-6 hopping; 0 is also the attack and the death.
/// Parts (R = +x, L = -x with the bracelet; L is the mirror image, so the same numbers on both sides are symmetric):
///   hips            all of him; pivot on the floor under him: rock, lean, rear up, hop (and Plant the legs, or let them hang)
///     rump          only the fat seat: Size/Squash it when he settles; carries nothing
///     legR/L        haunch; shinR/L inside it (only seen when it stretches); footR/L at the heel; toesR/L in front of it: pitch < 0 lifts them, to tap. Plant("legR", "shinR", "footR")
///     torso         bows and twists from the waist; carries head and arms
///       belly, chest   only these shapes: Size them to breathe and wobble; they carry nothing
///       armR/L (shoulder), foreR/L (elbow), handR/L (wrist, the pink paw), bracelet (on foreL, loose round the wrist). Reach("armL", "foreL", "handL", ...)
///       neck        a joint without a shape, low in the chest: lowers, stretches (Y up to 2.5 px) or leans the head
///       head        on it; pivot in the middle of the skull, eyes included: where he looks
///         earR/L    at the root; nose: sniffing; lids (hidden: both eyes shut, SY 0.05..1 lowers them from above); teeth (hidden: two incisors under the nose)
///         jaw       hinge under the eyes, pitch > 0 opens it; the tongue lies in it
///         crown     crown or winter cap, pivot at its rim: slips and bounces; only row 3 has bag and, in it, bobble: ask p.Has("bag")
///     tail1 .. tail5  links from the root to the tip, each with its own axes: yaw swings it over the floor, pitch > 0 lifts the rest of it
sealed class RatkingBody : Solid {
	struct Pose {
		/// px off the floor
		public float Hop;
		/// degrees: body bows forwards, nose down, head to +x
		public float Bow, Nod, Look;
		/// 0..1: legs hanging down, tail raised, paws off the belly
		public float Dangle, Tail, Grab;
		/// height of the fat body (1 = sitting at ease); it gets wider as it gets flatter
		public float Squash;
	}

	static Pose At(int frame) {
		var p = new Pose { Squash = 1 };
		switch (frame) {
			case 1: p.Look = -40; break;
			case 2: p.Bow = 12; p.Nod = 8; p.Squash = 0.92f; break;
			case 3: p.Hop = 2; p.Bow = 14; p.Nod = 4; p.Dangle = 1; p.Grab = 0.5f; p.Squash = 1.05f; break;
			case 4: p.Hop = 3; p.Bow = 10; p.Nod = -6; p.Dangle = 0.8f; p.Grab = 1; p.Tail = 0.3f; p.Squash = 1.05f; break;
			case 5: p.Hop = 2; p.Bow = 5; p.Nod = -6; p.Dangle = 0.5f; p.Grab = 0.6f; p.Tail = 1; break;
			case 6: p.Bow = 6; p.Nod = 2; p.Tail = 0.5f; p.Squash = 0.88f; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		// two outfits are 16 px high, two 17, so a grid of either height also has cells in between: they take the outfit that is nearest
		int row = s.FrameY < 16 ? 0 : s.FrameY < 32 ? 1 : s.FrameY < 48 ? 2 : 3, o = row >= 2 ? 1 : 0; // the lower two are drawn one pixel lower
		s.BaseY = row == 0 ? 0 : row == 1 ? 16 : row == 2 ? 34 : 51;
		Ink rim = s.At(5, 5 + o), ear = s.At(6, 5 + o), light = s.At(8, 5 + o), fur = s.At(7, 6 + o), eye = s.At(9, 6 + o), dim = s.At(9, 9 + o),
			black = s.At(10, 9 + o), nose = s.At(13, 9 + o), gold = s.At(8, 11 + o), paw = s.At(9, 11 + o), tail = s.At(1, 15 + o), root = s.At(3, 15 + o);
		Ink ivory = row == 3 ? s.At(8, 5) : row == 0 ? s.At(8, 3) : s.At(7, 3); // teeth: the palest gold, or the white of the cap
		float wide = 1 + (1 - p.Squash) * 0.6f;

		s.Push();
		s.Move(0, p.Hop, -0.5f);
		s.Bone("hips");
		Seat(); Legs();
		s.Push();
		s.Move(0, 4.2f * p.Squash, -0.6f);
		s.Turn(0, p.Bow);
		s.Bone("torso");
		Trunk(); Arms(); Top();
		s.End();
		s.Pop();
		Tail();
		s.End();
		s.Pop();

		// ---- the seat: haunches, thighs and feet
		void Seat() {
			s.Push();
			s.Size(wide, p.Squash, wide);
			s.Bone("rump");
			s.Ball(0, 4.1f, -0.6f, 5.1f, 4.3f, 4.8f, (x, y, z) => y < -3.2f ? dim : z < -1 && Math.Abs(x) < 0.4f + y * 0.2f ? rim : fur);
			s.End();
			s.Pop();
		}
		void Legs() {
			s.Push();
			s.Size(wide, p.Squash, wide);
			for (int side = -1; side <= 1; side += 2) {
				bool right = side > 0;
				s.Push();
				if (side < 0) s.Mirror();
				Part(s, right ? "legR" : "legL", 3.4f, 4.2f, -0.3f);
				s.Ball(4, 2.9f, 1, 2.2f, 3, 3.3f, (x, y, z) => { float r = y * y + z * z; return y < -1.9f ? dim : r > 6 && y > -1 && x > 0.2f ? rim : fur; });
				Part(s, right ? "shinR" : "shinL", 4.2f, 3.5f, 2.3f);
				s.Limb(4.1f, 3.5f, 2.2f, 3.6f, 1.5f, 2.3f, 1, 0.8f, fur); // inside the haunch
				s.Push();
				s.Move(3.3f, 0.9f, 2.6f);
				s.Turn(14, p.Dangle * 55);
				s.Bone(right ? "footR" : "footL");
				s.Limb(0, 0, 0, 0, -0.1f, 2.6f, 0.9f, 1, root);
				Part(s, right ? "toesR" : "toesL", 0, -0.2f, 2.4f);
				for (int toe = -1; toe <= 1; toe++) s.Limb(toe * 0.8f, -0.2f, 2.6f, toe * 1.1f, -0.2f, 3.6f, 0.65f, 0.6f, root);
				Done(s);
				s.End();
				s.Pop();
				Done(s);
				Done(s);
				s.Pop();
			}
			s.Pop();
		}

		// ---- belly, arms and head bow over the seat
		void Trunk() {
			Part(s, "belly", 0, 0.3f, 0.6f);
			s.Ball(0, 0.3f, 1.6f, 3.9f * wide, 3.9f, 4, (x, y, z) => z > 1 && Math.Abs(x) < 2.9f ? light : fur);
			Done(s);
			Part(s, "chest", 0, 2.6f, 0); // and back
			s.Ball(0, 3, 0.2f, 4.1f, 3.4f, 3.6f, (x, y, z) => z < -0.8f && Math.Abs(x) < 1.1f + y * 0.2f ? rim : z > 2 && Math.Abs(x) < 2 ? light : fur);
			Done(s);
		}
		void Arms() {
			for (int side = -1; side <= 1; side += 2) {
				bool right = side > 0;
				s.Push();
				if (side < 0) s.Mirror();
				float ex = 4.5f, ey = 1.3f + p.Grab, ez = 2.9f, gx = 1.7f + p.Grab, gy = 1.2f + p.Grab * 1.5f, gz = 5.6f + p.Grab * 0.8f;
				Part(s, right ? "armR" : "armL", 3.4f, 3.7f, 0.6f);
				s.Limb(3.4f, 3.7f, 0.6f, ex, ey, ez, 1.7f, 1.3f, light);
				Part(s, right ? "foreR" : "foreL", ex, ey, ez);
				s.Limb(ex, ey, ez, gx, gy, gz, 1.3f, 0.9f, (x, y, z) => z < -0.3f ? fur : rim);
				if (side < 0) { // the bracelet, round the wrist
					float dx = gx - ex, dy = gy - ey, dz = gz - ez;
					s.Push();
					s.Move(ex + dx * 0.7f, ey + dy * 0.7f, ez + dz * 0.7f);
					s.Turn((float)(Math.Atan2(dx, dz) * 180 / Math.PI), (float)(Math.Atan2(-dy, Math.Sqrt(dx * dx + dz * dz)) * 180 / Math.PI));
					s.Bone("bracelet");
					s.Fill(0, 0, 0, 1.5f, 1.5f, 0.5f, (x, y, z) => x * x + y * y < 2.1f, (x, y, z) => gold);
					s.End();
					s.Pop();
				}
				Part(s, right ? "handR" : "handL", gx, gy, gz - 0.4f);
				s.Ball(gx, gy, gz + 0.3f, 1.1f, 1, 1, paw);
				Done(s);
				Done(s);
				Done(s);
				s.Pop();
			}
		}
		void Top() {
			Part(s, "neck", 0, 3.4f, 0.2f); // only a joint: skull and chest overlap by 3 px there
			s.Push();
			s.Move(0, 5.7f, 1);
			s.Turn(p.Look, p.Nod);
			s.Bone("head");
			Head(s, rim, ear, light, fur, eye, dim, nose, ivory);
			if (row == 3) Cap(s); else Crown(s, row);
			s.End();
			s.Pop();
			Done(s);
		}

		// ---- the tail: a curl on the floor behind, its end lifts in a jump
		void Tail() {
			float[] tx = { 0, 0.6f, 2, 3.6f, 4.6f, 4.4f }, tz = { -5, -6.8f, -8.2f, -8.8f, -10, -11.6f };
			s.Push();
			s.Move(0, -p.Hop, 0.5f); // back to the middle of the floor
			for (int i = 0; i < 5; i++) {
				float a = p.Hop * 0.6f + p.Tail * i * i * 0.15f, b = p.Hop * 0.6f + p.Tail * (i + 1) * (i + 1) * 0.15f;
				// each link's axes: its front towards the body, its back along the link
				float yaw = (float)(Math.Atan2(tx[i] - tx[i + 1], tz[i] - tz[i + 1]) * 180 / Math.PI);
				s.Move(tx[i], 1.1f + a, tz[i]); s.Turn(yaw); s.Bone(Links[i]); s.Turn(-yaw); s.Move(-tx[i], -1.1f - a, -tz[i]);
				s.Limb(tx[i], 1.1f + a, tz[i], tx[i + 1], 1 + b, tz[i + 1], 1.15f - i * 0.09f, 1.06f - i * 0.09f, i == 0 ? root : tail);
			}
			for (int i = 0; i < 5; i++) s.End();
			s.Pop();
		}
	}
	static readonly string[] Links = { "tail1", "tail2", "tail3", "tail4", "tail5" };

	/// Begins a part that turns round this place; its shapes keep the coordinates they have outside.
	static void Part(Sculptor s, string part, float x, float y, float z, bool hidden = false) { s.Push(); s.Move(x, y, z); s.Bone(part, hidden); s.Move(-x, -y, -z); }
	static void Done(Sculptor s) { s.End(); s.Pop(); }

	/// Round the middle of the skull; its top is at y = 2.9.
	static void Head(Sculptor s, Ink rim, Ink ear, Ink light, Ink fur, Ink eye, Ink dim, Ink nose, Ink ivory) {
		s.Ball(0, 0, 0, 3.6f, 2.9f, 3.3f, (x, y, z) => z < -1.8f && Math.Abs(x) < 1.7f ? rim : y > 0.9f && z > 0 ? light : fur);
		for (int side = -1; side <= 1; side += 2) {
			s.Ball(side * 2.3f, -1.2f, 1.2f, 1.9f, 1.7f, 2, fur); // fat cheeks
			s.Push();
			s.Move(side * 3.1f, 2, -0.7f);
			s.Turn(side * 20, 0, side * 30);
			Part(s, side > 0 ? "earR" : "earL", 0, -1, 0);
			s.Ball(0, 0, 0, 1.35f, 1.4f, 0.8f, rim);
			s.Painting = true; s.Ball(0, -0.1f, 0.8f, 0.8f, 0.85f, 0.8f, ear); s.Painting = false;
			Done(s);
			s.Pop();
		}
		s.Limb(0, -0.4f, 1.8f, 0, -0.7f, 5, 2.2f, 1.3f, (x, y, z) => y > 0.6f ? light : fur);
		Part(s, "jaw", 0, -1.5f, 1.2f);
		s.Limb(0, -1.7f, 1.5f, 0, -1.7f, 4.4f, 1.5f, 0.8f, (x, y, z) => y < -0.4f ? dim : fur); // the chin: fur, a little darker underneath
		if (s.Rigged) s.Limb(0, -1.2f, 2, 0, -1.2f, 4, 0.7f, 0.5f, nose); // the tongue, inside the snout until the jaw drops
		Done(s);
		Part(s, "teeth", 0, -1, 4.9f, true);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 0.5f, -2.25f, 4.9f, 0.9f, 1.5f, 0.6f, ivory);
		Done(s);
		Part(s, "nose", 0, -0.3f, 5.6f);
		s.Ball(0, -0.3f, 6.1f, 1, 0.9f, 0.9f, nose);
		Done(s);
		for (int side = -1; side <= 1; side += 2) {
			s.Box(side * 1.75f, 0.7f, 2.6f, 1.5f, 1.5f, 1.3f, eye);
		}
		Part(s, "lids", 0, 1.6f, 2, true);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, 0.75f, 2.7f, 2, 2, 1.7f, light);
		Done(s);
	}

	/// A hoop with six points, open at the top.
	static void Crown(Sculptor s, int row) {
		Ink tip = row == 0 ? s.At(8, 3) : s.At(7, 3), band = s.At(8, 4), dark = row == 0 ? s.At(10, 4) : s.At(11, 3);
		float high = row == 2 ? 2.4f : 1.5f, r = 2.6f;
		s.Push();
		s.Move(0, 2.3f, -0.3f);
		s.Turn(0, -4, row == 0 ? 7 : 0); // the old one sits askew
		s.Bone("crown");
		if (s.Rigged) s.Drum(0, -0.5f, 0, 1, 1.9f, 1.9f, dark); // its foot, inside the skull
		s.Drum(0, high / 2, 0, high, r, r + 0.3f, (x, y, z) => x * x + z * z < (r - 0.8f) * (r - 0.8f) ? Ink.None : z < -1.2f ? dark : band);
		for (int i = 0; i < 6; i++) {
			if (row == 0 && i == 1) continue; // broken off
			s.Push();
			s.Turn(i * 60);
			Ink c = i == 3 ? dark : tip, foot = i == 3 ? dark : band;
			s.Fill(0, high + 0.8f, r - 0.1f, 1.1f, 1, 0.5f, (x, y, z) => Math.Abs(x) <= 0.85f - y * 0.35f, (x, y, z) => y < -0.4f ? foot : c);
			s.Pop();
		}
		s.End();
		s.Pop();
	}

	/// The winter cap: a white fur rim, a red bag that hangs over to one side, and a bobble.
	static void Cap(Sculptor s) {
		Ink red = s.At(9, 3), dark = s.At(11, 3), white = s.At(8, 5), shade = s.At(11, 5), bobble = s.At(12, 3);
		s.Push();
		s.Move(0, 2.2f, -0.3f);
		s.Turn(0, -6);
		s.Bone("crown");
		Part(s, "bag", 0, 0.8f, 0);
		s.Limb(0, 0.8f, 0, 1, 2.9f, -0.3f, 2.6f, 1.7f, red);
		s.Limb(1.4f, 2.9f, -0.3f, 3.6f, 2.6f, -0.8f, 1.5f, 0.9f, dark);
		Part(s, "bobble", 3.8f, 2.6f, -0.8f);
		s.Ball(4.4f, 1.8f, -0.9f, 1.2f, bobble);
		Done(s);
		Done(s);
		s.Drum(0, 0.6f, 0, 1.5f, 3.3f, 3.3f, (x, y, z) => z < -1.2f ? shade : white);
		s.End();
		s.Pop();
	}
}
}
