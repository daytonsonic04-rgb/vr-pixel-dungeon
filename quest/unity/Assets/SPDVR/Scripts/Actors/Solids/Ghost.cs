// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid ghost = new GhostBody();
	static readonly Moves ghostMoves = new GhostMoves();

	static partial void Sheet_ghost(string key, int fx, int fy, ref CharLook l) {
		if (key != "ghost") return;
		Give(ref l, ghost);
		l.Glow = 0.25f; // it is all one white: the light has to show the folds
		if (fx < 4 * 14) { l.Moves = ghostMoves; l.RestX = 0; } // from column 4 on it fades away
	}
}

/// Original (GhostSprite, 14 x 15 px; drawn by adding light):
/// Idle 0 1 at 5 fps (0.4 s): it hovers on the spot. Head, face and hands stay where they are, only the wisp of its tail waves: first it hangs down with the
/// tip curled under, then it flicks up and out behind. The arms are held out to the sides and the hands hang limp from the wrists.
/// Attack 0 2 3 at 10 fps (the blow lands when the last one ends, 0.3 s): 0 hands limp; 2 both hands whip up beside the head, fingers to the ceiling, the tail
/// flicks out; 3 the whole ghost rises a pixel, the arms arch high over the head and the claws come down on both sides, like a "boo!". No weapon is seen.
/// Run 0 1 at 10 fps: as the idle. Die 0 4 5 6 7 at 8 fps: mouth and eyes vanish, it shrinks and fades in shafts of light. Both stay frame by frame.
/// Who it is: the sad ghost of the quest (Ghost: drifts about slowly, never attacks) and the ally from the dried rose (GhostHero: strikes what is next to it; with
/// a spear or whip in the rose also two cells and more away, with these same frames and no shot, so that is the same motion).
sealed class GhostMoves : Moves {
	public GhostMoves() { Idle = new GhostIdle(); Attack = new GhostAttack(); }
}

/// The sad ghost: a see-through shroud with a hood, a bright face in its opening, arms held out with limp hands, and a tail that
/// floats out BEHIND it, never down or forwards between where its legs would be.
/// Frames: 0 1 idle and floating along, 2 3 raising its arms and swooping down, 4-7 fading away.
/// Parts (px; R is at +x; what is inside another part moves with it):
///   chest            everything; turns round its middle, 7 px above the floor: bob, sway, lean, lunge
///   tail1 > tail2 > tail3 > tail4   in chest: the shroud from the hips to the tip of the wisp, which floats out behind. pitch > 0 swings the tip BACK, < 0
///                    forwards; roll > 0 swings it to -x, < 0 to +x. Each can also move about 1 px along y to stretch the wisp
///   head             in chest, turns at the neck: hood, face, eyes, small mouth. When the chest bows, turn it back by about 0.7 of that, else the chin sinks into the chest
///   hood1 > hood2    in head: the drooping point of the hood behind; pitch > 0 lifts it, < 0 lets it sink, yaw swings it sideways
///   wail             hidden, in head: the wide open howling mouth over the small one. Show 0..1, Size y for longer
///   lidR lidL        hidden, in head: the closed eyes of the mourner. Show = 1 for a blink
///   armR > foreR > handR > fingerR1 R2 R3, and L.  The arms point sideways at rest, and their axes lie ALONG them (left mirrored: the same numbers give the mirror image):
///                    pitch < 0 RAISES, > 0 lowers; yaw < 0 swings FORWARDS, > 0 back; roll twists; Z stretches the arm out of the shoulder (to about 2), the
///                    forearm out of the sleeve (to about 1.2) and the hand (to about 0.6). The arms are only 4 px long: a far reach needs these. Reach() works too.
///                    Raised arms need Z (and a little yaw > 0), else the hands go into the hood: arm (10, -20) Z 1.5, fore (0, -35) Z 1, hand (0, -75)
///                    The hand hangs at rest (55 degrees down): pitch -130 points the fingers up, -55 straight ahead. Fingers: pitch > 0 curls, < 0 spreads open;
///                    1 is the one nearest the body, 3 the outer one (yaw > 0 is outwards)
///   sleeveR sleeveL  in the arm, at the elbow: the cloth that hangs down; pitch and roll make it swing, always late
sealed class GhostBody : Solid {
	struct Pose {
		/// Up, Ahead: where it floats. Bow: leans forwards. Size: of the whole, round the chest. Sway, Trail, End: how far the tip of the tail is
		/// to the side and behind, and its height.
		public float Up, Ahead, Bow, Size, Sway, Trail, End;
		/// The wrist, from the middle of the body, on the right side; Droop: pitch of the hand, 90 hangs, -90 points up. Arms: 0 none, 1 whole.
		public float HandX, HandY, HandZ, Droop, Arms;
		/// Eyes: 0 closed for ever. Mouth: 0 none, 1 small, 2 wailing.
		public int Eyes, Mouth;
	}

	static Pose At(int frame) {
		var p = new Pose { Size = 1, Sway = -0.6f, Trail = -8, End = 2.8f, HandX = 5.4f, HandY = 8, HandZ = 1.3f, Droop = 55, Arms = 1, Eyes = 1, Mouth = 1 };
		switch (frame) {
			case 1: p.Sway = -1.2f; p.Trail = -8.5f; p.End = 4; p.HandY = 7.6f; p.Up = 0.5f; break;
			case 2: p.Sway = -0.8f; p.Trail = -7; p.End = 3; p.Bow = -8; p.HandX = 6.2f; p.HandY = 10; p.HandZ = 0.5f; p.Droop = -75; break;
			case 3: p.Sway = -0.5f; p.Trail = -9; p.End = 4; p.Bow = 16; p.Up = 1; p.Ahead = 3.5f; p.HandX = 5.6f; p.HandY = 11; p.HandZ = 5; p.Droop = 0; p.Mouth = 2; break;
			case 4: p.Mouth = 0; p.HandY = 7; break;
			case 5: p.Mouth = 0; p.Eyes = 0; p.Size = 0.9f; p.HandX = 5; p.HandY = 6.2f; p.End = 2.8f; p.Sway = -0.6f; p.Bow = 8; break;
			case 6: p.Mouth = 0; p.Eyes = 0; p.Size = 0.78f; p.HandX = 4; p.HandY = 5.6f; p.Arms = 0.8f; p.End = 2.8f; p.Sway = -0.6f; p.Bow = 10; break;
			case 7: p.Mouth = 0; p.Eyes = 0; p.Size = 0.62f; p.Arms = 0; p.End = 2.4f; p.Sway = -0.6f; p.Bow = 12; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		Ink veil = Sculptor.Glass(s.At(4, 2)), face = s.At(7, 3), black = s.At(6, 4);
		s.Move(0, 7 + p.Up, p.Ahead);
		s.Turn(0, p.Bow);
		s.Size(p.Size);
		s.Bone("chest");
		s.Move(0, -7, 0);

		if (s.Rigged) Head(s, p, veil, face, black); // first: the faces of later parts are a little larger, which would eat at the eyes
		Link(s, p, veil, 0);
		if (p.Arms > 0) for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			Arm(s, p, veil, side > 0 ? "R" : "L");
			s.Pop();
		}
		if (!s.Rigged) Head(s, p, veil, face, black);
		s.End();
	}

	/// The shroud from the shoulders down to the tip of the tail, in soft folds. t: 0 at the shoulders, 1 at the tip; it is cut into links at these.
	static readonly float[] Cuts = { -9, 0.33f, 0.53f, 0.71f, 0.86f, 9 };

	/// Chest and, inside one another, the links of the tail. They overlap in round ends, so that no joint gapes.
	static void Link(Sculptor s, Pose p, Ink veil, int i) {
		const float Top = 8.6f;
		float end = p.End, h = Top - end, from = Cuts[i], to = Cuts[i + 1];
		if (i > 0) {
			float x = p.Sway * from * from * from, y = Top - from * h, z = p.Trail * from * from;
			s.Move(x, y, z); s.Bone("tail" + i); s.Move(-x, -y, -z);
		}
		s.Fill(0, end + h / 2, 0, 8, h / 2, 9, (x, y, z) => {
			float t = Math.Max(0, Math.Min(1, 0.5f - y / h)), back = t * t;
			float cx = x - p.Sway * back * t, cz = z - p.Trail * back;
			float r = t < 0.3f ? 3.1f + 0.5f * Sculptor.Sin(t * 300) : 0.85f + 2.75f * (float)Math.Pow((1 - t) / 0.7f, 1.9f);
			float fold = Math.Min(1, t * 2.5f) * Math.Min(1, (1 - t) * 2);
			r *= 1 + 0.13f * fold * (float)Math.Cos(6 * Math.Atan2(cz, cx));
			float over = Math.Max(from - t, t - to) * h; // px beyond its own piece
			if (over > 0) { float k = over / Math.Max(0.8f, Math.Min(2.2f, r)); if (k >= 1) return false; r *= (float)Math.Sqrt(1 - k * k); }
			return cx * cx + cz * cz * 1.3f <= r * r;
		}, (x, y, z) => veil);
		if (i == 0) { s.Carving = true; s.Ball(0, 10.1f, 4.1f, 2.9f, 2.9f, 2.4f, veil); s.Carving = false; } // room for the chin, as the head carves it in one piece
		if (i < 4) { s.Push(); Link(s, p, veil, i + 1); s.Pop(); }
		if (i > 0) s.End();
	}

	/// Begins a part that turns at a, with its z axis towards b; the places stay as they were.
	static void Along(Sculptor s, string name, float ax, float ay, float az, float bx, float by, float bz) {
		float dx = bx - ax, dy = by - ay, dz = bz - az;
		float yaw = (float)(Math.Atan2(dx, dz) * 180 / Math.PI), pitch = (float)(Math.Atan2(-dy, Math.Sqrt(dx * dx + dz * dz)) * 180 / Math.PI);
		s.Move(ax, ay, az); s.Turn(yaw, pitch);
		s.Bone(name);
		s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-ax, -ay, -az);
	}

	static void Arm(Sculptor s, Pose p, Ink veil, string side) {
		float x = p.HandX, y = p.HandY, z = p.HandZ, a = p.Arms;
		float mx = 2.2f + (x - 2.2f) * 0.5f, my = 7.2f + (y - 7.2f) * 0.4f, mz = z * 0.4f;
		s.Push();
		Along(s, "arm" + side, 2, 7.2f, 0, mx, my, mz);
		s.Limb(0.6f, 7.1f, 0, 2, 7.2f, 0, 1.1f * a, 1.2f * a, veil); // in the chest: comes out when the arm stretches
		s.Limb(2, 7.2f, 0, mx, my, mz, 1.3f * a, 1 * a, veil);

		s.Push();
		Along(s, "fore" + side, mx, my, mz, x, y, z);
		s.Limb(mx - (x - mx) * 0.6f, my - (y - my) * 0.6f, mz - (z - mz) * 0.6f, mx, my, mz, 0.9f * a, 0.95f * a, veil);
		s.Limb(mx, my, mz, x, y, z, 1 * a, 1.1f * a, veil);
		s.Push();
		s.Move(x, y, z);
		s.Turn(p.Droop > 0 ? 15 : 0, p.Droop);
		s.Size(a);
		s.Bone("hand" + side);
		s.Ball(0, 0, 0, 1, veil);
		for (int i = -1; i <= 1; i++) {
			s.Push();
			s.Move(i * 0.6f, 0, 0.3f); s.Bone("finger" + side + (i + 2)); s.Move(-i * 0.6f, 0, -0.3f);
			s.Limb(i * 0.6f, 0, 0.3f, i * 1.5f, -0.3f, i == 0 ? 3.1f : 2.6f, 0.75f, 0.5f, veil);
			s.End();
			s.Pop();
		}
		s.End();
		s.Pop();
		s.End();
		s.Pop();

		s.Push();
		s.Move(mx, my, mz); s.Bone("sleeve" + side); s.Move(-mx, -my, -mz);
		s.Limb(mx, my - 0.3f, mz, mx + 0.4f, my - 2.4f, mz - 0.5f, 1.1f * a, 0.5f, veil); // the sleeve hangs down in a tip
		s.End();
		s.Pop();
		s.End();
		s.Pop();
	}

	static void Head(Sculptor s, Pose p, Ink veil, Ink face, Ink black) {
		s.Push();
		s.Move(0, 8.2f, 0);
		s.Bone("head");
		s.Move(0, 2.2f, 0.2f);
		s.Turn(0, -p.Bow * 0.7f); // looks where it goes
		s.Ball(0, 0, -0.3f, 3.9f, 3.6f, 3.9f, veil);
		// the point of the hood droops behind: one rod in two links, each with a round end inside the other
		const float Half = 1.71f;
		bool Round(float x, float y, float z) => x * x + y * y + (z - Half) * (z - Half) <= 2.3f;
		s.Push();
		s.Move(0, 1.4f, -1.8f); s.Bone("hood1"); s.Move(0, -1.4f, 1.8f);
		s.Limb(0, 1.4f, -1.8f, 0, 0.2f, -5, 2.2f, 0.8f, (x, y, z) => z <= Half || Round(x, y, z) ? veil : Ink.None);
		s.Push();
		s.Move(0, 0.8f, -3.4f); s.Bone("hood2"); s.Move(0, -0.8f, 3.4f);
		s.Limb(0, 1.4f, -1.8f, 0, 0.2f, -5, 2.2f, 0.8f, (x, y, z) => z >= Half || Round(x, y, z) ? veil : Ink.None);
		s.End(); s.Pop();
		s.End(); s.Pop();
		s.Carving = true;
		s.Ball(0, -0.3f, 3.9f, 2.9f, 2.9f, 2.4f, veil);
		s.Carving = false;
		// the face, narrow at the chin: a thin mask. Its inside is black, which adds no light, so that it does not shine through the hood
		s.Fill(0, -0.3f, 1.5f, 2.8f, 2.8f, 2, (x, y, z) => {
			float w = y > -0.6f ? 2.8f : 2.8f + (y + 0.6f) * 0.55f, k = x * x / (w * w) + y * y / 7.84f;
			return k <= 1 && z <= 1.7f * (float)Math.Sqrt(1 - k * 0.8f) && z > 1.7f * (float)Math.Sqrt(1 - k * 0.8f) - 1.6f;
		}, (x, y, z) => z > 1.7f * (float)Math.Sqrt(1 - Math.Min(1, x * x / 7.84f + y * y / 7.84f) * 0.8f) - 1.1f ? face : black);
		s.Name('#', black);
		if (p.Eyes > 0) s.Draw(Face.Front, ".#....#./##....##/##....##", -2, 1.1f, 0.5f);
		if (p.Mouth == 1) s.Draw(Face.Front, "##/##", -0.5f, -1.3f, 0.5f);
		if (p.Mouth == 2) s.Draw(Face.Front, ".##./####/####/.##.", -1, -0.7f, 0.5f);
		s.Push(); s.Move(0, -1.7f, 2.7f); s.Bone("wail", true);
		s.Ball(0, 0, 0, 1.1f, 1.2f, 0.8f, black);
		s.End(); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 1.5f, 0.35f, 2.7f); s.Bone(side > 0 ? "lidR" : "lidL", true);
			s.Move(-side * 1.5f, -0.35f, -2.7f);
			s.Fill(side * 1.5f, 0.35f, 2.7f, 0.8f, 1.05f, 1.5f, (x, y, z) => { // a skin over the eye, as round as the face
				float a = x + side * 1.5f, b = y + 0.65f, out1 = z + 1.2f - 1.7f * (float)Math.Sqrt(Math.Max(0, 1 - (a * a + b * b) / 7.84f * 0.8f));
				return out1 > -0.4f && out1 <= 0.4f;
			}, (x, y, z) => face);
			s.End(); s.Pop();
		}
		s.End();
		s.Pop();
	}
}
}
