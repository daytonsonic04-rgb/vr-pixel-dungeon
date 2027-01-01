// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid lotus = new LotusBody();
	// The original (LotusSprite) has one frame for everything, so nothing in it moves: a golden flower lies wide open and still on the floor, its
	// bright bud upright in the middle. What lives is the magic round it: leaves rise slowly from every cell in its reach, one about every half second.
	// It is a neutral thing of the wand of regrowth that loses one point of life a turn: it cannot walk, turn, be hurt, strike or cast, and the game
	// never plays an attack of it. The user wants it quite still, as in the original: no motion.

	static partial void Sheet_lotus(string key, int fx, int fy, ref CharLook l) {
		if (key != "lotus") return;
		Give(ref l, lotus);
		l.Stance = Stance.Fixed; // a flower has no front
	}
}

/// The golden lotus of the wand of regrowth: a wide ring of petals low over the floor, a ring of cupped ones whose tips curl outwards,
/// and a bright bud of pointed petals round a shining heart. The original shows it from the front; here the rings go all the way round.
/// It has a single frame.
///
/// Parts (25). Petals are numbered clockwise as seen from above; their names are in the arrays below (joining strings in a Pose would allocate).
/// ALL petals hinge at their root: pitch > 0 folds outwards and down (opens), pitch &lt; 0 folds up to the middle (closes); roll twists one along its length.
///   body               the foot and the dark ball under the petals; stays on the floor
///   blossom            all that grows from it: turn it a little to sway the whole flower; pivot just over the floor
///   outer0-5           the wide low ring; 0 points to yaw 30 (front, a little to +x), then every 60. Good for -25 to +8 degrees: lower they touch the floor.
///   inner0-5           the cupped ring; 0 points to the front, then every 60. Good for -12 to +25 degrees.
///   bud                the whole bud, for swelling (Squash, Size) and nodding; pivot at its bottom
///   bud0-3             its four petals, 0 in front, then +x, back, -x; hinged at the bottom. Only &gt; 0, to about 30 degrees.
///   heart              the pale core inside the closed bud, seen only when its petals part
///   glow (hidden)      a bright core round the heart, 4 px wide; show it only while the bud is at least 10 degrees open
///   mote0-3 (hidden)   grains of golden pollen that start inside the bud, in the space of the body (not of the blossom)
/// A petal is one stiff part: each joint in the middle of one shows as a dark seam at rest and the twelve of them cost too many triangles.
/// Let them seem to bend by running waves round and from ring to ring, and by Size along z (their length).
sealed class LotusBody : Solid {
	public static readonly string[] Outer = Names("outer", 6), Inner = Names("inner", 6), BudPetal = Names("bud", 4), Mote = Names("mote", 4);
	static string[] Names(string name, int n) { var r = new string[n]; for (int i = 0; i < n; i++) r[i] = name + i; return r; }

	public override void Build(Sculptor s) {
		Ink bright = s.At(9, 1), gold = s.At(9, 5), light = s.At(2, 8), warm = s.At(3, 4), plain = s.At(3, 5), dull = s.At(8, 12), dark = s.At(4, 8),
			deep = s.At(5, 3), tip = s.At(4, 2);

		s.Drum(0, 0.75f, 0, 1.5f, 2.2f, 3.4f, dull); // the foot it stands on
		s.Ball(0, 2.5f, 0, 3.4f, 2, 3.4f, dark);

		s.Push(); s.Move(0, 1.5f, 0); s.Bone("blossom"); s.Move(0, -1.5f, 0);
		for (int i = 0; i < 6; i++) Petal(s, Outer[i], i, low, light, plain, dark, plain, light);
		for (int i = 0; i < 6; i++) Petal(s, Inner[i], i, cups, warm, plain, dark, deep, tip);

		// the bud: four petals folded round each other to a point, with bright rims where they meet
		s.Push(); s.Move(0, 2.5f, 0); s.Bone("bud");
		s.Bone("heart");
		s.Box(0, 3, 0, 3, 6, 3, light); s.Box(0, 6.5f, 0, 2, 1, 2, bright);
		s.End();
		s.Bone("glow", true); s.Box(0, 4.5f, 0, 4, 6, 4, bright, 1); s.End();
		for (int i = 0; i < 4; i++) {
			float yaw = i * 90;
			s.Push(); s.Turn(yaw); s.Move(0, 0.5f, 1.6f); s.Bone(BudPetal[i]);
			s.Move(0, -0.5f, -1.6f);
			// a shell round the heart, closed at the top
			s.Fill(0, Tall / 2, 0, 3.2f, Tall / 2, 3.2f, (x, y, z) => z > 0 && Math.Abs(x) <= z + 0.01f && InBud(x, y, z) &&
				(y / Tall > 0.2f || Math.Sqrt(x * x + z * z) >= Hollow(x, y, z)), (x, y, z) => {
				float h = y / Tall + 0.5f, c = Seam(x, z);
				if (h < 0.9f && InBud(x + 0.5f, y, z) && InBud(x - 0.5f, y, z) && InBud(x, y + 0.5f, z) && InBud(x, y - 0.5f, z) && InBud(x, y, z + 0.5f)) return light; // its inside
				return h > 0.9f ? bright : c < 0.6f ? bright : h < 0.3f ? dull : gold;
			});
			s.End(); s.Pop();
		}
		s.End(); s.Pop();
		s.End(); s.Pop();

		for (int i = 0; i < 4; i++) { s.Push(); s.Move(0, 7, 0); s.Bone(Mote[i], true); s.Ball(0, 0, 0, 0.6f, bright); s.End(); s.Pop(); }
	}

	const float Tall = 9.5f;
	/// Whether a point, in px from the middle of the bud, is in it.
	static bool InBud(float x, float y, float z) {
		if (Math.Abs(y) > Tall / 2) return false;
		float r = Bud(y / Tall + 0.5f) * (0.72f + 0.28f * Seam(x, z));
		return x * x + z * z <= r * r;
	}
	/// How far from the middle its petals begin.
	static float Hollow(float x, float y, float z) => Bud(y / Tall + 0.5f) * (0.72f + 0.28f * Seam(x, z)) - 1.3f;

	/// The radius of the bud at a height from 0 to 1.
	static float Bud(float h) => h < 0.45f ? 2.2f + 0.9f * Sculptor.Sin(h * 200) : 3.1f * (float)Math.Pow(Math.Max(0, 1 - (h - 0.45f) / 0.55f), 0.7) + 0.35f;

	/// 1 in the middle of a petal of the bud, 0 where two meet. One petal looks to the front.
	static float Seam(float x, float z) => Math.Abs(Sculptor.Cos((float)(Math.Atan2(x, z) * 180 / Math.PI) * 2));

	/// A ring of six petals, each growing from (radius, height): yaw of the first, length along its curve, half its width, how steep it starts
	/// and ends (0 level, 90 upright), how much its sides bend inwards.
	sealed class Ring {
		public readonly float Yaw, Radius, Height, Half, Start, Bend, Cup, Step;
		readonly float[] r = new float[Parts], h = new float[Parts], sin = new float[Parts], cos = new float[Parts];
		public const int Parts = 10;
		const float Thick = 0.55f;
		public Ring(float yaw, float radius, float height, float length, float half, float start, float end, float cup) {
			Yaw = yaw; Radius = radius; Height = height; Half = half; Start = start; Cup = cup; Step = length / Parts; Bend = (end - start) / (Parts - 1);
			for (int i = 0; i < Parts; i++) {
				r[i] = radius; h[i] = height; sin[i] = Sculptor.Sin(start + i * Bend); cos[i] = Sculptor.Cos(start + i * Bend);
				radius += Step * cos[i]; height += Step * sin[i];
			}
		}
		/// How far along the petal a point of a piece is, 0..1.
		public float Along(int part, float z) => (part + 0.5f + z / Step) / Parts;
		public float Width(int part, float z) {
			float t = Math.Max(0, Math.Min(1, Along(part, z)));
			return Half * (t < 0.5f ? 0.55f + 0.45f * Sculptor.Sin(t * 180) : (float)Math.Pow(Math.Max(0, Sculptor.Cos((t - 0.5f) * 180)), 0.75));
		}
		public bool In(int part, float x, float y, float z) => Math.Abs(x) <= Width(part, z) + 0.15f && Math.Abs(y - Cup * x * x) <= Thick;
		/// From a point of a piece to the height and the distance from the middle, the petal pointing ahead.
		public void Out(int part, float y, float z, out float up, out float ahead) {
			z += Step / 2; up = h[part] + z * sin[part] + y * cos[part]; ahead = r[part] + z * cos[part] - y * sin[part];
		}
		/// Whether a point is in the petal that points ahead.
		public bool Has(float x, float up, float ahead) {
			if (Math.Abs(x) > Half) return false;
			for (int i = 0; i < Parts; i++) {
				float a = ahead - r[i], b = up - h[i], z = a * cos[i] + b * sin[i] - Step / 2, y = b * cos[i] - a * sin[i];
				if (Math.Abs(z) <= Step / 2 + 0.3f && Math.Abs(y) <= 2 && In(i, x, y, z)) return true;
			}
			return false;
		}
	}
	static readonly Ring low = new Ring(30, 1.5f, 1.6f, 8, 2.7f, 2, 42, 0.07f), cups = new Ring(0, 2.2f, 1.6f, 10, 2.5f, 68, 42, 0.1f);

	/// Whether another shape covers this point of a petal (x, up, ahead: see Ring.Out) for good, so that it need not be there: saves triangles.
	static bool Buried(Ring ring, int number, float x, float up, float ahead) {
		float d2 = x * x + ahead * ahead, v = (up - 2.5f) / 1.6f;
		if (d2 / 9 + v * v <= 1) return true;
		float yaw = ring.Yaw + number * 60, sin = Sculptor.Sin(yaw), cos = Sculptor.Cos(yaw), bx = x * cos + ahead * sin, bz = ahead * cos - x * sin;
		if (ring == cups && InBud(bx * 1.15f, up - 2.5f - Tall / 2, bz * 1.15f)) return true;
		for (int i = number + 1; i < 6; i++) if (Turned(ring, i)) return true;
		if (ring == low) for (int i = 0; i < 6; i++) if (Turned(cups, i)) return true;
		return false;
		bool Turned(Ring o, int i) {
			float w = o.Yaw + i * 60, s = Sculptor.Sin(w), c = Sculptor.Cos(w);
			return o.Has(bx * c - bz * s, up, bx * s + bz * c);
		}
	}

	/// One petal of a ring. Colours: rim, outside, outside near the root, inside, the last px.
	static void Petal(Sculptor s, string name, int number, Ring g, Ink rim, Ink back, Ink root, Ink inside, Ink point) {
		s.Push();
		s.Turn(g.Yaw + number * 60);
		s.Move(0, g.Height, g.Radius);
		s.Turn(0, -g.Start);
		s.Bone(name);
		for (int i = 0; i < Ring.Parts; i++) {
			Piece(i);
			s.Move(0, 0, g.Step);
			s.Turn(0, -g.Bend);
		}
		s.End(); s.Pop();

		void Piece(int part) {
			s.Fill(0, 0, g.Step / 2, g.Half, 2, g.Step / 2 + 0.3f, (x, y, z) => {
				if (!g.In(part, x, y, z)) return false;
				g.Out(part, y, z, out float up, out float ahead);
				return !Buried(g, number, x, up, ahead);
			}, (x, y, z) => {
				float t = g.Along(part, z);
				if (t > 0.86f) return point;
				if (t > 0.3f && Math.Abs(x) > g.Width(part, z) - 0.7f) return rim;
				if (y - g.Cup * x * x > 0.1f) return inside;
				return t < 0.35f ? root : back;
			});
		}
	}
}
}
