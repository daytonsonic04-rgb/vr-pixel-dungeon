// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid thief = new ThiefBody();
	static readonly Moves thiefMoves = new ThiefMoves();

	static partial void Sheet_thief(string key, int fx, int fy, ref CharLook l) {
		if (key != "thief") return;
		Give(ref l, thief);
		int column = fx / 12;
		if (column < 5 || column > 9) { l.Moves = thiefMoves; l.RestX = 0; } // all but dying
	}
}

/// Original (ThiefSprite, BanditSprite; the same pictures in green and in purple): idle 0 0 0 1 0 0 0 0 1 at 1 fps: he stands stooping, the
/// dagger level before his belly, and every four or five seconds he lifts his head and turns it a pixel aside, his mouth a small open "o": did
/// someone hear him? Attack 10 11 12 (the thief: and 0 again) at 12 fps, mouth open: the dagger hand is drawn back to his side, comes forwards
/// across the belly, and then the arm is stretched out and the blade is thrust out in front. He fights only from close by, twice as fast as others
/// (half a turn), and stealing is the same stab: so there is no other motion. The blow lands after the last frame: 0.25 s (thief: 0.33 s).
sealed class ThiefMoves : Moves {
	public ThiefMoves() { Idle = new ThiefIdle(); Attack = new ThiefAttack(); }
}

/// The crazy thief (row 0, green) and the bandit (row 1, purple): a stooping little robber in a big pointed hood and a cloak that
/// is open in front, with a dagger in one hand. The original shows him from the corner, looking to the right.
/// Frames: 0 1 idle, 2-4 running, 5-9 dying: nobody is in the cloak any more, it sinks straight down; 10-12 stabbing.
/// Parts (R is at +x; the DAGGER is in the L hand, the R hand is the free, greedy one). All axes are the body's own unless told:
///   hips         at y 2.6: everything; move it to sink, sway and lunge. Lean with the torso instead: tilted hips push the hem into the floor.
///     skirt      the lower body under the cloak. hemR hemL hemBR hemBL: the cloak below the waist, right, left, behind right, behind left, each
///                hinged at the waist with z outwards: NEGATIVE pitch swings it out (to -25), positive drives it into the skirt (to 4).
///     legR shinR footR (L): short legs under the cloak, only the shoes show. Use Plant; a step of more than 2 px needs the hips to come along.
///     torso      at the waist: bows, twists. chest: only its surface, to breathe with Size/Squash without stretching head and arms.
///       head     at the neck: hood and face. tip1 tip2: the point of the hood that hangs down behind, two links.
///                mouth (hidden): the mouth open as in frames 1 and 10-12; Size y to open it more. lids (hidden): eyes shut, to blink.
///       armR foreR handR (L): shoulder, elbow, middle of the hand. At rest handL is at (-3, 4.2, 5.2), handR at (4.1, 4.6, 4.6): for Reach.
///         knife   in handL, along its own axes: z is the blade, so Roll spins it and pitch > 0 lowers the point.
///         finger1 finger2 finger3 of handR, 1 the innermost; positive pitch curls them down.
/// Limits: hips down by 0.9 px at most (then the hem is in the floor; bend the torso to get lower). The arms are short: a hand reaches 5 px from its
/// shoulder, so a thrust needs the torso's twist and bow, the hips forwards, and up to 1 px of handL.Z and some armL/foreL Size along z.
sealed class ThiefBody : Solid {
	struct Pose {
		/// How far the shoulders are ahead of the feet, height of the body (1 = upright), spread of the hem.
		public float Lean, Tall, Wide;
		/// The head: bows forwards, turns to +x, up from where the shoulders carry it, height (1 = round).
		public float Nod, Look, HeadUp, HeadTall;
		/// The feet: forwards, +x and -x; how high the rear one is.
		public float StepR, StepL;
		/// The hands: of the dagger (at -x) and the free one (at +x), and where the dagger points: up, and to +x.
		public float Kx, Ky, Kz, Hx, Hy, Hz, Up, Aside;
		public bool Shout, Empty;
	}

	static Pose PoseOf(int frame) {
		var p = new Pose { Lean = 1.6f, Tall = 1, Wide = 1, Nod = 4, HeadTall = 1, Kx = -3, Ky = 4.2f, Kz = 5.2f, Hx = 4.1f, Hy = 4.6f, Hz = 4.6f, Up = 14, Aside = 14 };
		switch (frame) {
			case 1: p.Nod = -7; p.Look = 14; p.HeadUp = 0.5f; p.Ky += 0.5f; p.Hy += 0.5f; break;
			case 2: p.Lean = 2.6f; p.Tall = 0.94f; p.StepR = 2.5f; p.StepL = -2.5f; p.Kz = 3.6f; p.Hz = 5.8f; break;
			case 3: p.Lean = 2.6f; p.HeadUp = 0.2f; p.StepR = 0.5f; p.StepL = 0; p.Kz = 4.6f; p.Hz = 5; break;
			case 4: p.Lean = 2.6f; p.Tall = 0.94f; p.StepR = -2.5f; p.StepL = 2.5f; p.Kz = 6; p.Hz = 3.6f; break;
			case 5: break;
			case 6: p.Tall = 0.85f; p.Wide = 1.04f; p.HeadTall = 0.98f; break;
			case 7: p.Tall = 0.35f; p.Wide = 1.12f; p.HeadTall = 0.95f; break;
			case 8: p.Tall = 0.22f; p.Wide = 1.2f; p.HeadTall = 0.68f; break;
			case 9: p.Tall = 0.17f; p.Wide = 1.26f; p.HeadTall = 0.33f; break;
			case 10: p.Lean = 0.6f; p.Nod = -2; p.Look = 8; p.Kx = -5.4f; p.Ky = 6.2f; p.Kz = 0.8f; p.Up = 30; p.Aside = 10; p.Hz = 5.4f; p.Shout = true; break;
			case 11: p.Lean = 2.2f; p.StepL = 1.5f; p.Kx = -3.6f; p.Ky = 5.4f; p.Kz = 5.6f; p.Up = 6; p.Aside = 14; p.Hz = 3; p.Shout = true; break;
			case 12: p.Lean = 3.4f; p.Tall = 0.95f; p.StepL = 3; p.StepR = -1.5f; p.Kx = -1.6f; p.Ky = 5.2f; p.Kz = 10.2f; p.Up = 0; p.Aside = 4; p.Hx = 5; p.Hy = 4; p.Hz = 0; p.Shout = true; break;
		}
		p.Empty = frame >= 5 && frame <= 9;
		return p;
	}

	const float Shoulder = 6.7f;

	public override void Build(Sculptor s) {
		var p = PoseOf(s.Column);
		Ink rim = s.At(4, 0), dark = s.At(6, 1), light = s.At(4, 1), cloth = s.At(5, 1), black = s.At(6, 7), fold = s.At(7, 8),
			skin = s.At(5, 5), shade = s.At(4, 5), white = s.At(6, 3);

		float high = Shoulder * p.Tall, wide = p.Wide, lean = p.Lean;

		Part(s, "hips", 0, 2.6f * p.Tall, 0);
		// ---- shoes, the tips stick out from under the hem; the legs are hidden in the cloak
		if (!p.Empty) for (int side = -1; side <= 1; side += 2) {
			float step = side > 0 ? p.StepR : p.StepL;
			string k = side > 0 ? "R" : "L";
			Part(s, "leg" + k, side * 1.7f, 4.6f, 0.3f);
			s.Limb(side * 1.7f, 4.4f, 0.3f, side * 1.9f, 2.9f, 0.8f, 0.9f, 1, black);
			Part(s, "shin" + k, side * 1.9f, 2.9f, 0.8f);
			s.Limb(side * 1.9f, 2.9f, 0.8f, side * 2.1f, 1.2f, 1.4f, 1, 1, black);
			Part(s, "foot" + k, side * 2.1f, 1.2f, 1.5f + step);
			s.Limb(side * 2.1f, 0.9f, 1.5f + step, side * 2.4f, 0.8f, 4.9f + step, 1.1f, 0.95f, black);
			Done(s); Done(s); Done(s);
		}

		// ---- cloak and, in its opening, the tunic. Skirt and hem go up under the chest, which covers their seams
		s.Bone("skirt");
		s.Fill(0, high / 2, 0, 7, high / 2, 7.5f, (x, y, z) => y / high < 0.22f && Cloak(x, y, z, 0.9f) != 0, CloakInk);
		s.End();
		for (int i = 0; i < 4; i++) {
			int side = (i & 1) == 0 ? 1 : -1; bool rear = i >= 2;
			float turn = side * (rear ? 148 : 72), sin = Sculptor.Sin(turn), cos = Sculptor.Cos(turn);
			s.Push();
			s.Move(3.3f * wide * sin, 0.62f * high, 3.1f * wide * cos + lean * 0.62f); s.Turn(turn);
			s.Bone((rear ? "hemB" : "hem") + (side > 0 ? "R" : "L"));
			s.Turn(-turn); s.Move(-3.3f * wide * sin, -0.62f * high, -3.1f * wide * cos - lean * 0.62f);
			s.Fill(0, high / 2, 0, 7, high / 2, 7.5f, (x, y, z) => {
				if (y / high > 0.2f || Cloak(x, y, z) < 2 || Cloak(x, y, z, 1.6f) != 0) return false;
				double a = Math.Atan2(x, z - lean * (y / high + 0.5f)) * 180 / Math.PI * side;
				return rear ? a > 108 || a < -174 : a > 0 && a < 120;
			}, CloakInk);
			s.End();
			s.Pop();
		}

		Part(s, "torso", 0, 0.5f * high, lean * 0.5f);
		s.Bone("chest");
		s.Fill(0, high / 2, 0, 7, high / 2, 7.5f, (x, y, z) => y / high > 0 && Cloak(x, y, z) != 0, CloakInk);
		s.End();
		Ink CloakInk(float x, float y, float z) {
			float t = y / high + 0.5f;
			int part = Cloak(x, y, z);
			if (part == 1) return t > 0.42f && t < 0.52f ? black : t < 0.42f && Math.Abs(x) < 0.5f ? dark : t > 0.7f ? fold : cloth;
			if (part == 3) return dark;
			if (t < 0.12f) return dark;
			double a = Math.Atan2(x, z - lean * t) * 180 / Math.PI;
			double f = Math.Abs(a) % 45;
			if (t < 0.62f && f > 18 && f < 29) return rim;
			return t > 0.86f ? light : cloth;
		}
		// 0 outside, 1 tunic, 2 cloak, 3 the cloak's edge along the opening; less: this much further in
		int Cloak(float x, float y, float z, float less = 0) {
			float t = y / high + 0.5f, r = (5.1f - 1.9f * t) * wide;
			z -= lean * t;
			float d = (float)Math.Sqrt(x * x + z * z * 1.15f);
			if (d > r - less) return 0;
			float open = 2.9f - 1.9f * t;
			if (z > 0 && Math.Abs(x) < open) return d < r - 0.9f ? 1 : 0;
			return z > 0 && Math.Abs(x) < open + 0.9f ? 3 : 2;
		}

		// ---- hood and face (before the hands, so that the face is not drawn on them)
		s.Push();
		s.Move(0, high - 0.6f + p.HeadUp, lean + 0.3f);
		if (p.HeadTall < 1) s.Size(1, p.HeadTall, 1);
		s.Turn(p.Look, p.Nod);
		s.Bone("head");
		Head(s, p.Shout, p.Empty, rim, dark, light, cloth, black, skin, shade, white);
		s.End();
		s.Pop();

		// ---- arms in wide sleeves
		for (int side = -1; side <= 1 && !p.Empty; side += 2) {
			string name = side > 0 ? "R" : "L";
			float hx = side < 0 ? p.Kx : p.Hx, hy = side < 0 ? p.Ky : p.Hy, hz = side < 0 ? p.Kz : p.Hz;
			float sx = side * 3.1f, sy = Math.Max(1.2f, high - 1.3f), sz = lean * 0.85f;
			float ex = (sx + hx) / 2 + side * 1.1f, ey = Math.Max(1.2f, (sy + hy) / 2 - 0.9f), ez = (sz + hz) / 2 - 0.8f;
			Part(s, "arm" + name, sx, sy, sz);
			s.Limb(sx, sy, sz, ex, ey, ez, 1.5f, 1.5f, (x, y, z) => y > 0.6f ? light : cloth);
			float dx = hx - ex, dy = hy - ey, dz = hz - ez, n = Math.Max(0.1f, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz)), k = Math.Max(0, 1 - 1.3f / n);
			Part(s, "fore" + name, ex, ey, ez);
			s.Limb(ex, ey, ez, ex + dx * k, ey + dy * k, ez + dz * k, 1.5f, 1.75f, (x, y, z) => z > n * k - 0.3f ? dark : cloth);
			Part(s, "hand" + name, hx, hy, hz);
			if (side < 0) {
				s.Push();
				s.Move(hx, hy, hz); s.Turn(p.Aside, -p.Up);
				s.Bone("knife");
				s.Limb(0, 0, -1.2f, 0, 0, 1.2f, 0.6f, 0.6f, black);
				s.Box(0, 0, 1.5f, 1.2f, 3, 0.75f, black);
				s.Fill(0, 0, 4, 0.5f, 0.7f, 2.4f, (x, y, z) => Math.Abs(y) < Math.Min(0.7f, (2.4f - z) * 0.5f), (x, y, z) => white);
				s.End();
				s.Pop();
				s.Ball(hx, hy, hz, 1.15f, skin);
			} else {
				s.Ball(hx, hy, hz, 1.1f, skin);
				for (int i = -1; i <= 1; i++) { // greedy fingers
					Part(s, "finger" + (i + 2), hx + i * 0.8f, hy, hz + 0.6f);
					s.Limb(hx + i * 0.8f, hy, hz + 0.6f, hx + i * 1.0f, hy + 0.6f, hz + 1.7f, 0.5f, 0.45f, i == 0 ? skin : shade);
					Done(s);
				}
			}
			Done(s); Done(s); Done(s);
		}
		Done(s); Done(s);
	}

	/// A moving part that turns round (x, y, z); its shapes are still placed as if there were no part. Done ends it.
	static void Part(Sculptor s, string name, float x, float y, float z) { s.Push(); s.Move(x, y, z); s.Bone(name); s.Move(-x, -y, -z); }
	static void Done(Sculptor s) { s.End(); s.Pop(); }

	/// Stands on y = 0, 7 px high, the middle of the face at z = 3.
	static void Head(Sculptor s, bool shout, bool empty, Ink rim, Ink dark, Ink light, Ink cloth, Ink black, Ink skin, Ink shade, Ink white) {
		// the hood runs out in a point that hangs down behind
		Part(s, "tip1", 0, 4.9f, -2.4f);
		s.Limb(0, 4.9f, -2.4f, 0, 4.4f, -5.6f, 2.6f, 1.3f, cloth);
		Part(s, "tip2", 0, 4.4f, -5.6f);
		s.Limb(0, 4.4f, -5.6f, 0, 2.7f, -7, 1.3f, 0.7f, rim);
		Done(s); Done(s);
		s.Ball(0, 3.6f, 0.2f, 5, 4.1f, 4.9f, (x, y, z) => {
			if (z > 2.4f) return dark;
			if (Math.Abs(x) < 0.5f && z < -1 && y < 2) return dark; // the seam
			return y > 2.4f ? light : y < -2.2f ? rim : cloth;
		});
		// the opening goes deep into it, and the face looks out from inside
		s.Carving = true;
		s.Fill(0, 3, 4, 3.7f, 3.3f, 3.5f, (x, y, z) => x * x / 13.7f + y * y / 10.9f <= 1, (x, y, z) => black);
		s.Carving = false;
		if (empty) { // only the lining, darker towards the top
			Ink top = s.At(66, 3), high = s.At(66, 4), low = s.At(66, 5), end = s.At(66, 6);
			s.Ball(0, 3, 0.4f, 3.8f, 3.4f, 1, (x, y, z) => y > 1.5f ? top : y > 0 ? high : y > -1.5f ? low : end);
			return;
		}
		s.Ball(0, 3, 0.4f, 3.8f, 3.4f, 1, black);
		// it lies in the shadow of the hood: darker towards the top
		Ink brow = s.At(6, 2), temple = s.At(5, 3), cheek = s.At(5, 4);
		s.Ball(0, 2.8f, 0.9f, 3.3f, 3, 2.5f, (x, y, z) => y > 1.7f ? brow : y > 0.7f ? temple : y > -0.5f ? cheek : y < -2 ? shade : skin);
		s.Name('W', white); s.Name('#', black); s.Name('r', s.At(126, 6));
		s.Draw(Face.Front, "rr......rr/.rrr..rrr./.WW#..#WW./.WW#..#WW.", -2.5f, 5, 0.5f, 3.6f, 1);
		s.Ball(0, 2.6f, 3.3f, 0.7f, 0.7f, 0.8f, shade);
		s.Draw(Face.Front, shout ? "....../..##../..##.." : "....../.rrrr.", -1.5f, 1.7f, 0.5f, 3.6f, 1); // a hard straight line: he must never seem to smile

		// ---- half a px before the face: the open mouth, and the eyelids
		s.Push(); s.Move(0, 1.1f, 2); s.Bone("mouth", true); s.Move(0, -1.1f, -2);
		Patch(-1.5f, 1.5f, 0.2f, 1.7f, shade);
		s.Draw(Face.Front, "....../..##../..##..", -1.5f, 1.7f, 0.5f, 4.1f, 1);
		s.End(); s.Pop();
		s.Push(); s.Move(0, 3.5f, 2); s.Bone("lids", true); s.Move(0, -3.5f, -2);
		Patch(0.3f, 2.4f, 2.4f, 4, temple); Patch(-2.4f, -0.3f, 2.4f, 4, temple);
		s.Draw(Face.Front, "rrr..rrr", -2, 3.2f, 0.5f, 4.1f, 1);
		s.End(); s.Pop();
		void Patch(float x0, float x1, float y0, float y1, Ink ink) => s.Fill(0, 2.8f, 0.9f, 3.3f, 3, 3, (x, y, z) =>
			x > x0 && x < x1 && y + 2.8f > y0 && y + 2.8f < y1 && z > 0.6f && x * x / 10.9f + y * y / 9 + z * z / 9 <= 1, (x, y, z) => ink);
	}
}
}
