// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid imp = new ImpBody();
	static readonly Moves impMoves = new ImpMoves();

	static partial void Sheet_imp(string key, int fx, int fy, ref CharLook l) {
		if (key == "imp") { Give(ref l, imp); l.Moves = impMoves; l.RestX = 0; /* every frame is a moment of the one idle */ }
	}
}

/// Original (ImpSprite; the quest giver and the imp who keeps the shop): one long idle of 5.4 s at 10 fps, and nothing else. Running and dying are
/// frame 0; neither of the two ever fights: nothing can hurt them, and the quest giver goes up in a puff of wool when he leaves.
/// Impatient tapping, 0.4 s a beat (0 1 2 3): in 1 the hoof at +x comes off the floor, in 2 it swings out to the side, in 3 it lands there, in 0 he draws
/// it back in. With it the dark tail at his side, in the original a line of few pixels, goes from straight out to hanging at its end. The other leg, the
/// loose arm and the head stay quite still.
/// Then he stands still for 0.3 s and looks (4): the head is suddenly turned another way, both ears short and level, the grin in the middle, and stays so for a second.
/// The order: tap tap, pause, look 1.0 s; tap tap and a hasty half tap, pause, look 0.8 s, back for 0.3 s, look again 0.8 s.
sealed class ImpMoves : Moves {
	public ImpMoves() { Idle = new ImpIdle(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Run || a == Act.Die ? null : Idle;
}

/// The ambitious imp: a big bald head with horns, pointed ears, green eyes and a wide grin on a small body with hooves. The dark line that
/// waves at his side in the original is his tail; the small folded wings are on his back, where the original does not show them.
/// Frames: 0-3 waiting: he taps a hoof and waves the tail, 4 he perks up (the original looks aside before that, but this one always faces you).
/// Moving parts (R is at +x; the axes are the body's, except for tail and wings):
///   hips: all of him, round the middle of the pelvis: sink, sway and turn with it, and Plant the feet
///   legR shinR footR (and L): hip to knee, knee to heel, and from the heel down the hoof. R taps: footR pitch lowers (+) or lifts (-) its toe
///   torso: round the waist, with arms, wings and head. armR foreR (and L): from the shoulder, and from the elbow with the fist; armR goes outwards with roll -, armL with roll +
///   head: round the neck, with horns, eyes, nose and grin. earR earL: round their roots; yaw swings them back or forwards, roll lifts or lowers them
///   lids: hidden eyelids, both eyes, that hang from the upper edge of the eyes: Show = 1, and SY 0.05 (open) to 1 (shut); 0.4 is a sly look
///   tail1 tail2 tail3 spade: from the back round to +x, each link along its own z: yaw - swings it round to the front, pitch - lifts it
///   wingR wingL: at the shoulder blade, folded; yaw - spreads them on both sides, pitch - raises them. tipR tipL: their outer halves with the long fingers and the thorn, yaw at the
///   wrist folds or opens them, the same way on both sides
sealed class ImpBody : Solid {
	public override void Build(Sculptor s) {
		// ---- the pose
		int f = s.Column;
		bool looks = f == 4;
		float perk = looks ? 0.5f : 0;                                         // the head comes up when he notices you
		float tap = f == 1 ? 1.2f : f == 2 ? 0.8f : 0;                         // the hoof at +x comes off the floor
		float step = f == 2 || f == 3 ? 0.8f : 0;                              // and lands further out
		float wave = f == 1 ? -1.6f : f == 2 ? 1.6f : looks ? 0.6f : 0, curl = f == 2 ? -1 : f == 1 ? 0.6f : 1; // height of the tail, and of its tip
		float spread = f == 2 ? 36 : f == 1 || f == 3 ? 32 : 28;               // wings: 0 straight back, 90 sideways

		Ink horn = s.At(5, 0), bright = s.At(6, 2), skin = s.At(4, 3), red = s.At(6, 1), deep = s.At(3, 1), dark = s.At(2, 2), band = s.At(3, 4), eye = s.At(5, 4),
			black = s.At(6, 7);

		s.Push(); s.Move(0, 4.4f, 0); s.Bone("hips"); s.Move(0, -4.4f, 0);

		// ---- body. The order of the parts: the kit makes each a hair larger than the one before, so face and body come first, and there are no more than needed
		s.Ball(0, 4.4f, 0, 2.3f, 1.4f, 1.8f, dark);

		Part(s, "torso", 0, 4.4f, 0);
		s.Ball(0, 6, 0, 2.5f, 2.1f, 1.9f, (x, y, z) => z < -0.9f ? deep : Math.Abs(x) > 1.9f ? red : z > 0.9f && y < 0.4f && Math.Abs(x) < 1.3f ? bright : skin);

		// ---- head
		Part(s, "head", 0, 7.4f + perk, 0);
		s.Move(0, 10 + perk, 0.5f);
		s.Fill(0, 0, 0, 4, 3.4f, 3.7f, (x, y, z) => {
			float w = y < 0 ? 4 + y * 0.25f : 4; // narrower at the chin
			x = Math.Abs(x) / w; y = Math.Abs(y) / 3.4f; z = Math.Abs(z) / 3.7f;
			return Math.Pow(x, 2.5) + Math.Pow(y, 2.5) + Math.Pow(z, 2.5) <= 1;
		}, (x, y, z) => z < -1.6f ? y > 1.6f ? red : deep : y > 2.6f ? red : y > 0.6f ? bright : y < -2.6f ? dark : skin);
		for (int side = -1; side <= 1; side += 2) {
			s.Limb(side * 1.6f, 2.5f, 0.6f, side * 2, 4, 0.6f, 0.95f, 0.75f, horn);
			s.Limb(side * 2, 4, 0.6f, side * 1.8f, 5, 1, 0.7f, 0.5f, horn);
			Part(s, side > 0 ? "earR" : "earL", side * 3.4f, 0.1f, -0.2f);
			s.Limb(side * 3.4f, 0.1f, -0.2f, side * 6, 1.2f, -0.8f, 1.3f, 0.5f, (x, y, z) => z > 1.9f ? dark : deep);
			Done(s, 1);
		}
		s.Name('g', band); s.Name('h', eye); s.Name('#', black); s.Name('d', dark);
		s.Draw(Face.Front, "gggggggggggggg/gghhhgggghhhgg/gghhhgggghhhgg/gggggggggggggg", -3.5f, 1, 0.5f);
		s.Draw(Face.Front, "#..........#/##........##/.##########./..########..", -3, -1, 0.5f);
		s.Painting = true; // the corners of the mouth, seen from the side
		for (int side = -1; side <= 1; side += 2) s.Box(side * 2.75f, -1.75f, 2.5f, 1.5f, 0.5f, 1.5f, black);
		s.Painting = false;
		s.Limb(0, -0.5f, 3.2f, 0, -0.75f, 3.9f, 0.6f, 0.6f, skin); // the nose
		s.Push(); s.Move(0, 0.5f, 3.5f); s.Bone("lids", true); // not there at rest
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, -0.5f, 0, 2, 1, 1, bright);
		s.End(); s.Pop();
		Done(s, 1); // head

		// ---- wings: an arm of bone with three fingers and skin between them
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Move(0.9f, 6.3f, -1.5f);
			s.Turn(180 - spread);
			s.Bone(side > 0 ? "wingR" : "wingL");
			Skinned(s, -1, 2.75f, deep);
			s.Limb(0, -0.5f, 0, 0, 3.4f, 2.5f, 0.75f, 0.65f, dark);
			Part(s, side > 0 ? "tipR" : "tipL", 0, 3.4f, 2.5f);
			Skinned(s, 2.25f, 6.3f, deep);
			s.Limb(0, 3.4f, 2.5f, 0, 2.3f, 6.3f, 0.65f, 0.6f, dark);
			s.Limb(0, 3.4f, 2.5f, 0, -1, 4.4f, 0.6f, 0.6f, dark);
			s.Limb(0, 3.4f, 2.5f, 0, 4.9f, 2.4f, 0.6f, 0.4f, horn);
			Done(s, 1);
			s.End();
			s.Pop();
		}

		// ---- arms: one loosely held away, the other close to the hip
		Arm(s, -1, 4.5f, 5.6f, -0.3f, 5.2f, 3.9f, 1, deep, deep);
		Arm(s, 1, 4, 5.3f, -0.4f, 3.7f, 4.2f + (f == 3 ? -0.3f : 0), 1.6f, deep, red);
		Done(s, 1); // torso

		// ---- tail: from behind round to +x, with a spade at its end
		float ty = 4.6f + wave * 0.4f;
		float my = (3.8f + ty) / 2, sy = ty + wave * 0.5f + curl, ey = sy + curl;
		Link(s, "tail1", 0, 4.2f, -1.5f, 1.8f, 3.8f, -3.2f); s.Limb(0, 4.2f, -1.5f, 1.8f, 3.8f, -3.2f, 0.8f, 0.7f, dark);
		Link(s, "tail2", 1.8f, 3.8f, -3.2f, 3.2f, my, -3.2f); s.Limb(1.8f, 3.8f, -3.2f, 3.2f, my, -3.2f, 0.7f, 0.675f, dark);
		Link(s, "tail3", 3.2f, my, -3.2f, 4.6f, ty, -3.2f); s.Limb(3.2f, my, -3.2f, 4.6f, ty, -3.2f, 0.675f, 0.65f, dark); s.Limb(4.6f, ty, -3.2f, 6.4f, sy, -2.4f, 0.65f, 0.6f, dark);
		Link(s, "spade", 6.2f, sy, -2.4f, 7.8f, ey, -1.8f); s.Limb(6.2f, sy, -2.4f, 7.8f, ey, -1.8f, 1.3f, 0.3f, deep);
		Done(s, 4);

		// ---- legs: knees forwards, heels backwards, on hooves
		for (int side = 1; side >= -1; side -= 2) {
			float up = side > 0 ? tap : 0, x = side * 2.1f + (side > 0 ? step : 0), z = 0.3f + up * 0.7f;
			string k = side > 0 ? "R" : "L";
			Part(s, "leg" + k, side * 1.3f, 4.3f, 0);
			s.Limb(side * 1.3f, 4.3f, 0, x - side * 0.2f, 3 + up * 0.5f, 1 + up * 0.5f, 1.2f, 0.95f, dark);
			Part(s, "shin" + k, x - side * 0.2f, 3 + up * 0.5f, 1 + up * 0.5f);
			s.Limb(x - side * 0.2f, 3 + up * 0.5f, 1 + up * 0.5f, x, 1.6f + up, z - 0.7f, 0.9f, 0.75f, dark);
			Part(s, "foot" + k, x, 1.6f + up, z - 0.7f);
			s.Limb(x, 1.6f + up, z - 0.7f, x, 1.1f + up, z, 0.8f, 0.9f, deep);
			s.Box(x, 0.5f + up, z + 0.4f, 2, 1, 2.2f, horn, 0.4f);
			s.Carving = true; s.Box(x, 0.5f + up, z + 1.5f, 0.5f, 1.2f, 1, horn); s.Carving = false; // cloven
			Done(s, 3);
		}
		s.End(); s.Pop(); // hips
	}

	/// Begins a part that turns round (x, y, z); what is drawn in it is still given in the places outside it. Done ends the last n of them.
	static void Part(Sculptor s, string name, float x, float y, float z) { s.Push(); s.Move(x, y, z); s.Bone(name); s.Move(-x, -y, -z); }
	static void Done(Sculptor s, int n) { for (; n > 0; n--) { s.End(); s.Pop(); } }
	/// The same for a link from a to b, whose own z runs along it.
	static void Link(Sculptor s, string name, float ax, float ay, float az, float bx, float by, float bz) {
		float dx = bx - ax, dy = by - ay, dz = bz - az;
		float yaw = (float)(Math.Atan2(dx, dz) * 180 / Math.PI), pitch = (float)(Math.Atan2(-dy, Math.Sqrt(dx * dx + dz * dz)) * 180 / Math.PI);
		s.Push(); s.Move(ax, ay, az); s.Turn(yaw, pitch); s.Bone(name); s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-ax, -ay, -az);
	}
	/// The skin of a wing, from and to so far along it.
	static void Skinned(Sculptor s, float from, float to, Ink ink) =>
		s.Fill(0, 1, 3, 0.45f, 5, 3.6f, (x, y, z) => {
			float a = z + 3; // along the wing
			float top = a < 2.5f ? a * 1.5f - 0.5f : 3.25f - (a - 2.5f) * 0.25f, low = -2.6f + a * 0.35f + 0.9f * (float)Math.Abs(Math.Sin(a * 1.45f));
			return a >= 0 && a < 6.3f && a >= from && a < to && y + 1 < top + 0.5f && y + 1 > low;
		}, (x, y, z) => ink);

	static void Arm(Sculptor s, int side, float ex, float ey, float ez, float hx, float hy, float hz, Ink ink, Ink hand) {
		string k = side > 0 ? "R" : "L";
		Part(s, "arm" + k, side * 2.2f, 7, 0);
		s.Limb(side * 2.2f, 7, 0, side * ex, ey, ez, 0.85f, 0.75f, ink);
		Part(s, "fore" + k, side * ex, ey, ez);
		s.Limb(side * ex, ey, ez, side * hx, hy, hz, 0.75f, 0.7f, ink);
		s.Ball(side * hx, hy, hz, 0.95f, hand);
		Done(s, 2);
	}
}
}
