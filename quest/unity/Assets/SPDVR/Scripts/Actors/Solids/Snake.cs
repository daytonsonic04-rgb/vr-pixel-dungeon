// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid snake = new SnakeBody();
	static readonly Moves snakeMoves = new SnakeMoves();

	static partial void Sheet_snake(string key, int fx, int fy, ref CharLook l) {
		if (key != "snake") return;
		Give(ref l, snake);
		l.Scale = 0.75f / SnakeBody.Finer;
		l.Moves = snakeMoves; l.RestX = 0;
	}
}

/// Original (SnakeSprite), one row, one kind; it only bites, and only what is next to it.
/// Idle, 30 frames at 10 fps = 3 s: 1.5 s sunk down (frame 0), then the head and neck rise by a pixel while the coils and the tail lie still (frame 1, 1 s), then the
/// forked red tongue flicks out downwards, curls back under the chin and is gone (2 3 2, a tenth of a second each), 0.2 s more up, and down again. Slow body, quick tongue.
/// Attack 8 9 10 9 0 at 15 fps = 0.33 s, the blow lands when it is over: the neck folds back over the coils, comes forwards, the head shoots out far in front with the
/// neck stretched and the red mouth open, comes back the same way and is coiled again. The coils stay where they are as the anchor, the tail does not move.
sealed class SnakeMoves : Moves {
	public SnakeMoves() { Idle = new SnakeIdle(); Attack = new SnakeAttack(); }
}

/// A sewer snake: two coils on the floor, the thin tail sticking up beside them, the neck reared in an S and the head looking forwards.
/// Green above with darker saddles, a banded yellow belly that shows at the throat and along the outside of the coils.
/// Frames: 0 1 idle (down, up), 2 3 tongue, 4-7 slithering, 8 drawn back, 9 half way, 10 the bite, 11-13 dying.
///
/// Moving parts. 1 of Move is 1 px of this drawing (see Finer): a neck link is about 1.5 long and 2.4 thick, the head 4 wide and 5 long.
///   "body" has no shape of its own: turn or Move it to sway the whole snake.
///   "low1" > "low2": the lower loop, its back right and its front right half; "top": from where it climbs at the left the whole upper loop. All pivot on the floor in the middle: yaw lets the body glide
///     along its own ring (up to about 12 degrees against its neighbour), Size makes it breathe or tighten; the neck does not follow.
///   "tail1" > "tail2" > "tail3" > "tail4" (the tip, sticks up on the left), in low2. y runs to the tip: pitch > 0 bends it outwards, roll > 0 bends it up and back over, yaw twists.
///   "neck0": the last quarter of the upper loop, out of which the neck rises at the back; pivot in the middle of the upper loop: pitch > 0 lifts its rear and throws the neck forwards.
///     > "neck1" > ... > "neck6": the S of the neck, from the coils to the skull. y runs up along the link: pitch > 0 bows forwards, < 0 back, roll sideways, yaw twists.
///     It gets longer with Move along y, at most 1 per link (each has a core inside the one below): 1-3 rise up out of the coils, 4-5 bend back at the nape, 6 comes forwards to the head.
///     Do not Size these, the head would be stretched as well.
///       "throat", in neck4: a leaf hidden inside the pale front at rest; Size it 1.4 to 2 to swallow or breathe.
///       "head", in neck6: skull, eyes, brows, nostrils, red palate; pivot where the neck ends. Counter the pitch of the neck here so that it keeps looking ahead.
///         "jaw": pitch > 0 opens the mouth (36 is wide, with the head thrown back by 19), red inside. Hinge at the back of the skull.
///           "tongue" (hidden) > "tip", the fork: Show = 1; Move along z slides it out and in, pitch > 0 lets it hang, < 0 flicks up.
///         "fangs" (hidden): two long teeth of the upper jaw; Show = 1 only while the mouth is open, pitch < 0 folds them forwards.
/// A tried strike, head level and far in front: neck0 pitch 12, neck2-6 pitch 10 20 50 35 -5, all six links Y 0.9, head pitch -140, jaw 36, fangs shown.
sealed class SnakeBody : Solid {
	/// Built this much bigger than the original, and shown that much smaller: room for a face.
	public const float Finer = 1.5f;

	/// A point of the spine: place, thickness, and where the belly looks.
	struct Knot { public float X, Y, Z, R, U, V, W; }

	struct Pose {
		/// The middle of the head, and how it is turned and bowed.
		public float X, Y, Z, Yaw, Bow;
		/// The front bulge of the neck, and the bend above it.
		public float ChestY, ChestZ, NapeY, NapeZ;
		/// Degrees the jaws are open; length of the tongue and how far its tip hangs.
		public float Mouth, Tongue, Droop;
		/// 0 coiled up, 1 the coils have slid flat on the floor.
		public float Flat;
		/// Slithering: the place in the wave, 0 to 1; below 0: coiled.
		public float Wave;
		public bool Shut;
	}

	static Pose At(int frame) {
		var p = new Pose { Y = 9.2f, Z = 1.2f, ChestY = 5.4f, ChestZ = 0.9f, NapeY = 7.3f, NapeZ = -0.9f, Wave = -1 };
		switch (frame) {
			case 1: case 2: case 3:
				p.Y = 10.2f; p.ChestY = 5.8f; p.NapeY = 8.1f;
				if (frame == 2) { p.Tongue = 3; p.Droop = 0.3f; p.Mouth = 8; }
				if (frame == 3) { p.Tongue = 2.4f; p.Droop = 1.3f; p.Mouth = 8; }
				break;
			case 4: case 5: case 6: case 7:
				p.Wave = (frame - 4) / 4f; p.Y = 7.6f + (frame & 1) * 0.4f; p.Z = 5.6f; p.ChestY = 2.9f; p.ChestZ = 4.6f; p.NapeY = 5.6f; p.NapeZ = 3.7f;
				break;
			case 8: p.Y = 9; p.Z = -1; p.ChestY = 5.2f; p.ChestZ = 0.4f; p.NapeY = 7; p.NapeZ = -2.9f; p.Bow = -8; break;
			case 9: p.Y = 9; p.Z = 3; p.ChestY = 5.3f; p.ChestZ = 1.2f; p.NapeY = 7.6f; p.NapeZ = 0.4f; p.Mouth = 28; break;
			case 10: p.Y = 7.6f; p.Z = 8; p.ChestY = 5.2f; p.ChestZ = 1; p.NapeY = 6.9f; p.NapeZ = 4; p.Bow = 4; p.Mouth = 55; break;
			case 11: p.Y = 8; p.Z = 1.4f; p.ChestY = 5; p.NapeY = 6.5f; p.Bow = 14; p.Shut = true; break;
			case 12: p.X = 1.2f; p.Y = 4.9f; p.Z = 5.4f; p.ChestY = 4.4f; p.ChestZ = 0.2f; p.NapeY = 5.6f; p.NapeZ = 1.8f; p.Yaw = 12; p.Bow = 32; p.Flat = 0.5f; p.Shut = true; break;
			case 13: p.X = 2.2f; p.Y = 1.4f; p.Z = 7.6f; p.ChestY = 3.3f; p.ChestZ = 0.2f; p.NapeY = 3.7f; p.NapeZ = 3.2f; p.Yaw = 28; p.Flat = 1; p.Shut = true; break;
		}
		return p;
	}

	public override void Build(Sculptor s) {
		var p = At(s.Column);
		s.Size(Finer);
		if (s.Rigged && p.Wave < 0) Parts(s, p); else { Skin(s, Spine(p), 0, 99, false); Head(s, p); }
	}

	// ------------------------------------------------------------------ the body

	static List<Knot> Spine(Pose p) {
		var k = new List<Knot>();
		if (p.Wave < 0) {
			// from the tip of the tail round and round to the back of the coils
			for (int i = 0; i <= 21; i++) {
				float a = -95 + i * 30, t = i / 21f, upper = Smooth((a - 200) / 160);
				float thick = 0.45f + 0.8f * Smooth(t * 2), ring = 4.3f - 2.05f * upper, y = thick + (1.15f - 1.1f * p.Flat) * upper, tip = Math.Max(0, 1 - i / 3f);
				ring += tip * 0.8f;
				y += tip * tip * 3.6f * (1 - p.Flat);
				float u = Sculptor.Sin(a), w = Sculptor.Cos(a), side = 0.9f * (1 - Smooth((a - 420) / 90));
				k.Add(new Knot { X = ring * u, Y = y, Z = ring * w, R = thick, U = u * side, V = -0.7f, W = w * side });
			}
		} else {
			for (int i = 0; i <= 12; i++) {
				float t = i / 12f, sway = 2.9f * Math.Min(1, 0.5f + t * 2) * (1 - Smooth((t - 0.75f) * 4));
				k.Add(new Knot { X = sway * Sculptor.Sin((t * 1.3f - p.Wave) * 360), Y = 0.5f + 0.7f * Smooth(t * 2), Z = -10.5f + 13.5f * t, R = 0.45f + 0.8f * Smooth(t * 2), V = -1 });
			}
		}
		k.Add(new Knot { X = p.X * 0.2f, Y = p.ChestY, Z = p.ChestZ, R = 1.3f, V = -0.3f, W = 1 });
		k.Add(new Knot { X = p.X * 0.6f, Y = p.NapeY, Z = p.NapeZ, R = 1.15f, V = -0.3f, W = 1 });
		float back = 1.2f * Sculptor.Cos(p.Bow);
		k.Add(new Knot { X = p.X - back * Sculptor.Sin(p.Yaw), Y = p.Y - 0.1f + 1.2f * Sculptor.Sin(p.Bow), Z = p.Z - back * Sculptor.Cos(p.Yaw), R = 1.15f, V = -1, W = 0.3f });

		return k;
	}

	/// The knot where each part begins, from the middle of the body outwards.
	static readonly float[] tail = { 3, 2.25f, 1.5f, 0.75f, -1 }, neck = { 21, 21.34f, 21.68f, 22, 22.5f, 23, 99 };
	static readonly string[] tails = { "tail1", "tail2", "tail3", "tail4" }, necks = { "neck1", "neck2", "neck3", "neck4", "neck5", "neck6" };

	/// The same body, cut into its moving parts.
	static void Parts(Sculptor s, Pose p) {
		var k = Spine(p);
		// the order matters: the later a part, the further the kit puffs it up against flicker
		s.Bone("top"); Skin(s, k, 10, 18, true); s.End();
		s.Bone("low1"); Skin(s, k, 6.5f, 10, true);
		s.Bone("low2"); Skin(s, k, 3, 6.5f, true);
		for (int i = 0; i < 4; i++) { Joint(s, k, tails[i], tail[i], true); Skin(s, k, tail[i + 1], tail[i], true); }
		for (int i = 0; i < 4; i++) Part(s);
		s.End(); s.End();
		s.Push(); s.Move(0, 2.4f, 0); s.Bone("neck0"); s.Move(0, -2.4f, 0); Skin(s, k, 18, 21, true);
		for (int i = 0; i < 6; i++) { Joint(s, k, necks[i], neck[i], false); Skin(s, k, neck[i], neck[i + 1], true); }
		Head(s, p);
		Part(s); Part(s);
		// in neck4, hidden in the pale front
		Spot(k, 22.4f, out float x, out float y, out float z, out _, out _, out _);
		s.Push(); s.Move(x, y + 0.25f, z + 0.5f); s.Bone("throat"); s.Ball(0, 0, 0, 0.55f, 0.6f, 0.5f, s.At(6, 4)); Part(s);
		for (int i = 0; i < 4; i++) Part(s);
		Part(s);
	}

	/// Opens a part that turns round the spine at this knot, y along the spine (down: towards the tail), z to the front or, at the tail, away from the middle. What follows is still placed as in the body.
	static void Joint(Sculptor s, List<Knot> k, string name, float at, bool down) {
		Spot(k, at, out float x, out float y, out float z, out float tx, out float ty, out float tz);
		if (down) { tx = -tx; ty = -ty; tz = -tz; }
		float u = down ? x : 0, w = down ? z : 1, o = u * tx + w * tz, v = -o * ty; u -= o * tx; w -= o * tz;
		float m = Length(u, v, w); u /= m; v /= m; w /= m;
		float sp = -v, cp = (float)Math.Sqrt(Math.Max(1e-6f, 1 - v * v)), sy = u / cp, cy = w / cp;
		float yaw = Degrees(sy, cy), pitch = Degrees(sp, cp), roll = Degrees(tx * cy - tz * sy, tx * sy * sp + ty * cp + tz * cy * sp);
		s.Push(); s.Move(x, y, z); s.Turn(yaw, pitch, roll);
		s.Bone(name);
		s.Turn(0, 0, -roll); s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
	static void Part(Sculptor s) { s.End(); s.Pop(); }
	static float Degrees(float sin, float cos) => (float)(Math.Atan2(sin, cos) * 180 / Math.PI);

	/// The place and the direction of the spine at a knot, or between two.
	static void Spot(List<Knot> k, float at, out float x, out float y, out float z, out float tx, out float ty, out float tz) {
		int i = Math.Max(0, Math.Min(k.Count - 2, (int)at)); float t = at - i;
		Knot a = k[Math.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Math.Min(k.Count - 1, i + 2)];
		x = Curve(a.X, b.X, c.X, d.X, t); y = Curve(a.Y, b.Y, c.Y, d.Y, t); z = Curve(a.Z, b.Z, c.Z, d.Z, t);
		float q = t + 0.05f; tx = Curve(a.X, b.X, c.X, d.X, q) - x; ty = Curve(a.Y, b.Y, c.Y, d.Y, q) - y; tz = Curve(a.Z, b.Z, c.Z, d.Z, q) - z;
		float m = Math.Max(1e-4f, Length(tx, ty, tz)); tx /= m; ty /= m; tz /= m;
	}

	/// The body between two knots. core: goes on a little thinner inside its neighbours, so that a turned joint does not gape.
	static void Skin(Sculptor s, List<Knot> k, float from, float to, bool core) {
		Ink green = s.At(6, 3), dark = s.At(5, 3), pale = s.At(6, 4), band = s.At(7, 5);
		Spot(k, Math.Max(0, from), out float ax, out float ay, out float az, out float au, out float av, out float aw);
		Spot(k, Math.Min(k.Count - 1, to), out float zx, out float zy, out float zz, out float zu, out float zv, out float zw);
		// twice: the first time the whole body, the second time only thin slices, so that the bands stay sharp in the bends
		for (int pass = 0; pass < 2; pass++) {
			float along = 0, slice = pass == 0 ? 9 : 0.4f;
			s.Painting = pass == 1;
			for (int i = 0; i + 1 < k.Count; i++) {
				Knot b = k[i], c = k[i + 1];
				float wide = i + 4 > k.Count ? 0.6f : 0.95f; // the bands of the belly, narrow at the throat
				float l = Length(c.X - b.X, c.Y - b.Y, c.Z - b.Z), more = !core ? 0 : (i < 17 ? 0.7f : 1.2f) / l;
				int n = Math.Max(1, (int)Math.Ceiling(l / 0.45f));
				for (int j = 0; j < n; j++) {
					float t = (float)j / n, r = b.R + (c.R - b.R) * t;
					bool inner = i + t < from - 1e-3f || i + t > to + 1e-3f;
					if (inner) { if (pass == 1 || i + t < from - more || i + t > to + more) continue; r *= 0.8f; }
					Spot(k, i + t, out float x, out float y, out float z, out float tx, out float ty, out float tz);
					float u = b.U + (c.U - b.U) * t, v = b.V + (c.V - b.V) * t, w = b.W + (c.W - b.W) * t, o = u * tx + v * ty + w * tz;
					u -= o * tx; v -= o * ty; w -= o * tz;
					float m = Math.Max(1e-4f, Length(u, v, w)); u /= m; v /= m; w /= m;
					float here = along + l * t;
					float high = Math.Max(r * 0.95f, y);
					s.Ball(x, high, z, r, r, r, (e, f, g) => {
						// beyond its ends a part is only core, the skin there belongs to the neighbour
						if (core && !inner && e * e + f * f + g * g > 0.64f * r * r && ((x + e - ax) * au + (high + f - ay) * av + (z + g - az) * aw < -0.17f && i + t - from < 1 && from > 0
							|| (x + e - zx) * zu + (high + f - zy) * zv + (z + g - zz) * zw > 0.17f && to - i - t < 1)) return Ink.None;
						float belly = (e * u + f * v + g * w) / r, off = e * tx + f * ty + g * tz, at = here + off;
						if (Math.Abs(off) > slice) return Ink.None;
						if (inner) return belly > 0.5f ? pale : green;
						if (belly > 0.5f) return Odd(at / wide) ? band : pale;
						return belly < -0.45f && Odd(at / 1.5f) ? dark : green;
					});
				}
				along += l;
			}
		}
		s.Painting = false;
	}

	// ------------------------------------------------------------------ the head

	static void Head(Sculptor s, Pose p) {
		Ink green = s.At(6, 3), dark = s.At(5, 3), pale = s.At(6, 4), black = s.At(6, 2), lid = s.At(138, 2), red = s.At(32, 3);
		s.Push();
		s.Move(p.X, p.Y, p.Z);
		s.Turn(p.Yaw, p.Bow);
		s.Move(0, 0, -1.2f); s.Bone("head"); s.Move(0, 0, 1.2f);
		bool open = p.Mouth > 10, shut = s.Rigged && !open;

		// the lower jaw hangs from the back of the skull
		s.Push();
		s.Move(0, -0.3f, -0.8f);
		s.Turn(0, p.Mouth * 0.65f);
		s.Bone("jaw");
		s.Ball(0, -0.35f, 1.4f, 1.55f, 0.85f, 2.3f, (x, y, z) => (open && y > 0.1f || shut && y > 0.45f) && Math.Abs(x) < 1.1f && z < 1.6f ? red : pale); // shut: red only where the skull covers it
		{
			bool hidden = p.Tongue <= 0;
			float droop = hidden ? 0.5f : p.Droop, l = 3.4f + (hidden ? 3 : p.Tongue), mid = l - 1.1f, y = 0.35f - droop * 0.4f;
			s.Push(); s.Move(0, 0.35f, 1.5f); s.Bone("tongue", hidden); s.Move(0, -0.35f, -1.5f);
			s.Limb(0, 0.35f, 1.5f, 0, y, mid, 0.4f, 0.4f, red);
			s.Push(); s.Move(0, y, mid); s.Bone("tip"); s.Move(0, -y, -mid);
			for (int side = -1; side <= 1; side += 2) s.Limb(0, y, mid, side * 0.9f, 0.35f - droop, l, 0.4f, 0.35f, red);
			s.End(); s.Pop();
			s.End(); s.Pop();
		}
		s.End();
		s.Pop();

		// the skull: broad behind, a blunt snout
		s.Push();
		s.Move(0, -0.3f, -0.8f);
		s.Turn(0, -p.Mouth * 0.35f);
		s.Move(0, 0.3f, 0.8f);
		Skin scales = (x, y, z) => y < -0.3f && (open && Math.Abs(x) < 1.3f && z < 2.1f || shut && x * x / 1.4f + (z - 0.6f) * (z - 0.6f) / 3.2f < 1) ? red : green;
		s.Fill(0, 0.35f, 0, 2.05f, 1.3f, 2.9f, (x, y, z) => {
			if (y < -0.65f) return false;
			float w = z > -0.6f ? 2.05f - 0.2f * (z + 0.6f) : 2.05f, h = z > 0 ? 1.3f - 0.13f * z : 1.3f, e = z > 0 ? z / 2.9f : z / 2.2f;
			return x * x / (w * w) + y * y / (h * h) + e * e * e * e <= 1;
		}, scales);
		for (int side = -1; side <= 1; side += 2) {
			s.Ball(side * 1.3f, 0.62f, 1.25f, 0.8f, 0.7f, 0.85f, p.Shut ? lid : black);
			s.Limb(side * 1.4f, 1.25f, -0.2f, side * 0.95f, 1.15f, 1.7f, 0.5f, 0.4f, dark); // brows
		}
		s.Push(); s.Move(0, -0.3f, 2); s.Bone("fangs", p.Mouth <= 40);
		for (int side = -1; side <= 1; side += 2) s.Limb(side * 0.85f, 0, 0, side * 0.85f, -0.9f, -0.2f, 0.42f, 0.35f, pale);
		s.End(); s.Pop();
		s.Name('n', lid);
		s.Draw(Face.Front, "n..n", -0.667f, 0.55f, 0.333f, 9, 1.5f);
		s.Name('d', dark);
		s.Draw(Face.Top, ".d./ddd/ddd/.d.", -1.05f, 1.6f, 0.7f); // the mark on the crown
		s.Pop();
		s.End();
		s.Pop();
	}

	static bool Odd(float x) => ((int)Math.Floor(x) & 1) != 0;
	static float Length(float x, float y, float z) => (float)Math.Sqrt(x * x + y * y + z * z);
	static float Smooth(float t) { t = Math.Max(0, Math.Min(1, t)); return t * t * (3 - 2 * t); }
	static float Curve(float a, float b, float c, float d, float t) =>
		0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
}
}
