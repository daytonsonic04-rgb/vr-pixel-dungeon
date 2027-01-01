// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid yogEye = new YogBody();
	static readonly Moves yogMoves = new YogMoves();

	static partial void Villains(string key, int fx, int fy, ref CharLook l) {
		if (key != "yog") return;
		Give(ref l, yogEye);
		l.Scale = 1.15f; l.NoShadow = false; // bigger would touch a player in the next cell
		if (fx / 20 < 7) { l.Moves = yogMoves; l.RestX = 2 * 20; } // the frame that looks straight ahead; 7-9 is dying
	}
}

/// Original (YogSprite, all at the same spot, it has no limbs that strike):
/// Idle, 15 frames at 10 fps = 1.5 s: 0 1 2 2 1 0: the eye, turned up to the ceiling, rolls down until the iris looks straight ahead, stares for 0.2 s and
/// rolls up again; 3 4 4 3: it rolls to its one side (-x), lingers, comes back; 0; 5 6 6 5: the same to the other side (+x). The white with its veins
/// turns along, the bloody roots lie still.
/// Attack, 1 frame (0) at 12 fps = 0.08 s: nothing to see, and the game never even plays it: YogDzewa is rooted and never strikes. All it does itself,
/// close and far alike, is its death gaze: it marks the lines for a turn, then 1 to 3 purple-white rays shoot out of the eye at the hero
/// (Beam.DeathRay, with the sound of a ray). That is what the attack here shows. Calling larvae and fists has no animation either.
sealed class YogMoves : Moves {
	public YogMoves() { Idle = new YogIdle(); Attack = new YogAttack(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Attack || a == Act.Zap ? Attack : a == Act.Run || a == Act.Die ? null : Idle;
}

/// An eyeball as big as a man, held from behind by muscles and a thick nerve, in a nest of bloody roots that creep over the floor.
/// Frames: 0-2 looks up to straight ahead, 3 4 to one side, 5 6 to the other, 7-9 bursts and sinks in. One row.
/// Parts (the lists of names below are for loops in the motions). The triangles are at the limit of 10000: no more parts.
/// eye: everything above the nest, standing in the nest's middle (0, 1.5, 0): bob (at most 0.5 px up), lean, recoil, Squash. In it, and moving along:
///   gaze: cornea and iris, round the middle of the ball, on which they slide: where it looks. yaw > 0 to +x (R), up to 30 either way; pitch NEGATIVE
///     looks up, to -25; down to 12. The original's looks: up 14, straight 2, aside 15 up 9, aside 30 up 4; the rest pose looks straight, 2 up.
///     pupil: wider or narrower: YogBody.Pupil(p, k), k = 0.4..1.25, once per pose; it keeps it on the curved cornea. glint: the light on it.
///     glare (hidden): the pupil white-hot. flash (hidden): a star of light round it. ray (hidden): the first 11 px of the ray, from the pupil; Size z.
///   grip0 grip1 grip2 grip4 grip5: the front halves of the tongues of muscle that hold the ball, clockwise as seen from its face from the top one
///     (1 2 at R, 4 5 at L; the lowest, 3, lies in the nest and is fixed). Each's own y points away from the ball, z along it to the front:
///     pitch < 0 lifts the tip off the ball, Size(1, 1, 1.3) creeps further over it, pitch > 0 presses it into the ball (at most 6).
/// nerve1, nerve2: the upper and the lower half of the nerve behind, each round its own middle: a swelling from 2 to 1 pumps something into the eye.
/// nest: the mound below, round the middle of the floor. rootF in front, rootR1..R4 and rootL1..L4 from the front to the back: the roots, in links:
///   rootR1, rootR1b, rootR1c (the tip); R3 R4 L3 L4 have only two. Each link's own z points outwards: pitch < 0 lifts it off the floor, yaw sweeps
///   it aside. pitch > 0 goes into the floor unless the link before it is up.
sealed class YogBody : Solid {
	const float R = 8, CY = 9;
	public static readonly string[] Grips = { "grip0", "grip1", "grip2", "grip4", "grip5" }, Nerve = { "nerve1", "nerve2" },
		// once round from the front over R, the back and L; null where there is no third link.
		Root = { "rootF", "rootR1", "rootR2", "rootR3", "rootR4", "rootL4", "rootL3", "rootL2", "rootL1" },
		RootB = { "rootFb", "rootR1b", "rootR2b", "rootR3b", "rootR4b", "rootL4b", "rootL3b", "rootL2b", "rootL1b" },
		RootC = { "rootFc", "rootR1c", "rootR2c", null, null, null, null, "rootL2c", "rootL1c" };

	/// Makes the pupil k times as wide.
	public static void Pupil(Poser p, float k) {
		ref var j = ref p["pupil"]; j.Size(k, k, k * k); j.Z += Math.Min(k > 1 ? 0.5f : 0.35f, Math.Abs(k - 1) * 2);
	}

	public override void Build(Sculptor s) {
		int f = s.Column > 9 ? 0 : s.Column, dead = Math.Max(0, f - 6);
		s.BaseY = 0;
		// ---- pose: where it looks, how wide the pupil is, how far it has sunk in
		float yaw = f == 3 ? -15 : f == 4 ? -30 : f == 5 ? 15 : f == 6 ? 30 : 0, up = f == 0 ? 14 : f == 1 ? 7 : f == 3 || f == 5 ? 9 : f == 4 || f == 6 ? 4 : 2;
		float pupil = f == 2 ? 2.5f : f == 0 ? 2 : 2.2f;
		float tall = dead == 1 ? 0.93f : dead == 2 ? 0.84f : dead == 3 ? 0.76f : 1, wide = 1 + dead * 0.04f;

		Ink red = s.At(4, 17), blood = s.At(3, 14), deep = s.At(3, 17), dark = s.At(0, 12), flesh = s.At(4, 14);
		Ink iris = s.At(8, 5), rim = s.At(6, 3), black = s.At(9, 2), shine = s.At(8, 7), pink = s.At(3, 9), rose = s.At(14, 9), gleam = s.At(5, 3);
		if (dead > 0) s.BaseX = s.FrameX; // it turns pinker as it dies
		Ink white = dead == 2 ? s.At(4, 7) : dead == 3 ? s.At(3, 8) : s.At(8, 7), pale = s.At(4, 10), grey = s.At(4, 11), shade = s.At(8, 13);
		s.BaseX = 0;

		// with parts the order does not matter for the shapes, but the first parts are drawn most exactly: then the eye comes first
		if (!s.Rigged) Roots(s, red, blood, deep, dark);

		s.Push();
		s.Move(0, 1.5f, 0); s.Bone("eye"); s.Move(0, -1.5f, 0);
		s.Push();
		s.Move(0, CY * tall, 0);
		s.Size(wide, tall, wide);
		// ---- the ball: under its skin it is red
		bool parts = s.Rigged;
		s.Fill(0, 0, 0, R, R, R, (x, y, z) => {
			if (parts && y < Sunk) return false;
			if (parts && Covered(x, y, z)) { x = Whole(x); y = Whole(y); z = Whole(z); return x * x + y * y + z * z <= 7.8f * 7.8f; } // under a tongue: a little smaller, and of whole px
			return x * x + y * y + z * z <= R * R;
		}, (x, y, z) => parts && Covered(x, y, z) ? y < 0 ? grey : white : x * x + y * y + z * z < (R - 1.2f) * (R - 1.2f) ? deep : y < -6.2f ? flesh : y < -4.7f ? shade : y < -3 ? grey : y < -1.2f ? pale : white);
		Veins(s, pink, rose);
		// ---- iris and pupil on a cornea that bulges out
		s.Push();
		s.Turn(yaw, -up);
		s.Bone("gaze");
		Skin look = (x, y, z) => {
			float r = (float)Math.Sqrt(x * x + y * y);
			if (parts && z < 0.2f) return rim; // its underside
			if (r * r + (z + 1.9f) * (z + 1.9f) < 14) return deep; // only the skin: what is inside stays red
			return r > 3.6f ? rim : y < -1.4f && r > 2.7f ? gleam : iris;
		};
		if (parts) s.Fill(0, 0, 6, 4.5f, 4.5f, 4, (x, y, z) => x * x + y * y <= 4.4f * 4.4f && z > -0.5f && (Cornea(x, y, z + 1.9f) || x * x + y * y + (z + 6) * (z + 6) <= (R + 0.35f) * (R + 0.35f)), look); // a plug that takes its rim along, a little proud of the ball, to slide on it
		else {
			s.Ball(0, 0, 4.1f, 4.9f, 4.9f, 4.9f, (x, y, z) => x * x + y * y + z * z < 14 ? deep : white);
			s.Painting = true;
			s.Box(0, 0, 6, 10, 10, 8, (x, y, z) => x * x + y * y > 4.4f * 4.4f || x * x + y * y + (z + 1.9f) * (z + 1.9f) < 14 ? Ink.None : look(x, y, z));
			s.Painting = false;
		}
		// pupil and glint are pieces of the cornea's skin of their own, so that they can grow and shrink on it
		s.Move(0, 0, 9); s.Bone("pupil"); s.Move(0, 0, -9);
		s.Fill(0, 0, 4.1f, pupil, pupil, 4.9f, (x, y, z) => (parts ? z > 3.3f && Cornea(x, y, z) : Skinny(x, y, z)) && x * x + y * y < pupil * pupil, (x, y, z) => black);
		s.End();
		if (dead == 0) {
			s.Bone("glint"); s.Move(0, 0, -9);
			s.Fill(0, 0, 4.1f, 2.6f, 2.5f, 4.9f, (x, y, z) => (parts ? z > 3.3f && Cornea(x, y, z) : Skinny(x, y, z)) && x > -2.6f && x < -1 && y > 0.9f && y < 2.5f, (x, y, z) => shine);
			s.End();
			s.Bone("glare", true); s.Turn(0, up);
			s.Box(0, 0, -0.4f, 5, 3, 1, shine); s.Box(0, 0, -0.4f, 3, 5, 1, shine); s.Box(0, 0, -0.1f, 3, 3, 1.5f, shine);
			s.End();
			s.Bone("flash", true); s.Turn(0, up);
			for (int i = 0; i < 4; i++) { // long spikes, and sparks between them
				s.Push(); s.Turn(0, 0, i * 90);
				s.Box(0, 2.5f, 0.5f, 1.5f, 5, 1, shine); s.Box(0, 6, 0.5f, 0.5f, 2, 0.5f, gleam); s.Box(2.5f, 2.5f, 0.5f, 1.5f, 1.5f, 1, shine);
				s.Pop();
			}
			s.End();
			s.Bone("ray", true); s.Turn(0, up);
			s.Box(0, 0, 3, 3, 3, 6, shine); s.Box(0, 0, 5.5f, 1.5f, 1.5f, 11, shine);
			s.End();
		}
		s.Move(0, 0, -9);
		s.End();
		s.Pop();
		Muscles(s, red, blood, deep, dark);
		s.Pop();
		s.End();
		s.Move(0, CY * tall - 1.5f, 0);
		s.Size(wide, tall, wide);
		Cord(s, blood, deep);
		if (dead > 0) Burst(s, dead, deep, dark, iris, black);
		s.Pop();
		if (s.Rigged) Roots(s, red, blood, deep, dark);
	}
	static bool Cornea(float x, float y, float z) => x * x + y * y + z * z <= 4.9f * 4.9f;
	/// In the outer skin of the front half of the cornea, from its middle.
	static bool Skinny(float x, float y, float z) { float q = x * x + y * y + z * z; return z > -2 && q >= 14 && q <= 4.9f * 4.9f; }

	/// A point on the ball: round from the front to +x, and up, in degrees.
	static void On(float round, float up, float r, out float x, out float y, out float z) {
		x = r * Sculptor.Cos(up) * Sculptor.Sin(round); y = r * Sculptor.Sin(up); z = r * Sculptor.Cos(up) * Sculptor.Cos(round);
	}
	static void Strand(Sculptor s, Ink ink, float r, float thick, float thin, params float[] path) {
		int n = path.Length / 2 - 1;
		for (int i = 0; i < n; i++) {
			On(path[i * 2], path[i * 2 + 1], r, out float ax, out float ay, out float az);
			On(path[i * 2 + 2], path[i * 2 + 3], r, out float bx, out float by, out float bz);
			s.Limb(ax, ay, az, bx, by, bz, thick + (thin - thick) * i / n, thick + (thin - thick) * (i + 1) / n, ink);
		}
	}

	static void Veins(Sculptor s, Ink pink, Ink rose) {
		s.Painting = true;
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); if (side < 0) s.Mirror();
			Strand(s, pink, R, 0.7f, 0.6f, 42, -42, 46, -24, 38, -12, 44, 2);
			Strand(s, pink, R, 0.6f, 0.6f, 46, -24, 58, -10);
			Strand(s, rose, R, 0.6f, 0.6f, 16, -50, 20, -36, 12, -28);
			Strand(s, pink, R, 0.7f, 0.6f, 85, -40, 78, -18, 86, 0, 76, 18, 80, 34);
			Strand(s, rose, R, 0.6f, 0.6f, 78, -18, 66, 4, 62, 20);
			s.Pop();
		}
		s.Painting = false;
	}

	/// Six tongues of flesh that grip the ball from behind, and the nerve that they run together in, which bends down to the floor.
	static void Muscles(Sculptor s, Ink red, Ink blood, Ink deep, Ink dark) {
		bool parts = s.Rigged;
		Skin skin = (x, y, z) => { float l = Lobe(x, y); return l < 0.25f ? dark : l > 0.55f ? red : blood; };
		s.Fill(0, 0, 0, O, O, O, (x, y, z) => Gripping(x, y, z) && (!parts || y > Sunk && (z < Hinge || Tongue(x, y) == 3)), skin);
		Coarse(s, 0, 0.5f, -R + 1, 0, -2, -R - 2, 3.4f, 2.9f, blood);
		for (int i = 0; i < 6; i++) {
			int k = i; if (k == 3) continue; // the lowest is buried in the nest
			float px = Sculptor.Sin(i * 60) * 8, py = Sculptor.Cos(i * 60) * 8;
			s.Push();
			s.Move(px, py, Hinge); s.Turn(0, 0, i * 60); s.Bone("grip" + i); s.Turn(0, 0, -i * 60); s.Move(-px, -py, -Hinge);
			if (parts) s.Fill(0, 0, 0, O, O, O, (x, y, z) => z > Hinge - 0.5f && Tongue(x, y) == k && Gripping(x, y, z) && Shell(x, y, z), (x, y, z) => Inside(x, y, z) ? dark : skin(x, y, z));
			s.End();
			s.Pop();
		}
	}
	const float O = R + 0.9f, Hinge = -3, Sunk = -7.5f; // where the tongues bend; what is below lies inside the nest
	static bool Covered(float x, float y, float z) => z > Hinge && z < -5.5f + 5.5f * Lobe(x, y);
	static bool Shell(float x, float y, float z) { x = Whole(x); y = Whole(y); z = Whole(z); return x * x + y * y + z * z > 7.6f * 7.6f; }
	static bool Inside(float x, float y, float z) => x * x + y * y + z * z < 8.1f * 8.1f;
	static bool Gripping(float x, float y, float z) { float l = Lobe(x, y), o = O - 0.9f * (1 - l) * (1 - l); return x * x + y * y + z * z <= o * o && z < -5 + 5.5f * l; }
	/// Which of the six, clockwise from the top.
	static int Tongue(float x, float y) => ((int)Math.Floor(Math.Atan2(x, y) * 3 / Math.PI + 0.5) + 6) % 6;

	/// The nerve from behind the ball down to the floor. It does not belong to the eye: that can bob without pulling it out of the floor.
	static void Cord(Sculptor s, Ink blood, Ink deep) {
		for (int n = 0; n < 2; n++) {
			float y = -3.5f * n - 3.5f, z = -R - 2;
			s.Move(0, y, z); s.Bone(Nerve[n]); s.Move(0, -y, -z);
			for (int i = n * 2; i < n * 2 + 2; i++) Coarse(s, 0, -1.8f * i - 2, -R - 2, 0, -1.8f * i - 3, -R - 2.2f, 2.8f + i * 0.2f, 2.8f + i * 0.2f, i % 2 == 0 ? deep : blood);
			s.End();
			s.Move(0, -y, -z);
		}
	}
	static float Whole(float v) => (float)Math.Floor(v) + 0.5f;
	/// 1 along the middle of a tongue, 0 between two.
	static float Lobe(float x, float y) { double a = Math.Atan2(x, y) * 3 / Math.PI + 0.5; a -= Math.Floor(a); return 1 - 2 * (float)Math.Abs(a - 0.5); }

	// one root, from the ball outwards: turn, then for each joint out and aside and height in px
	static readonly float[][] roots = {
		new[] { 0, 7, 0, 2.5f, 9, 0.5f, 1.5f, 11, 0, 0.5f, 13, 2, 0.5f }, new[] { 38, 7, 0, 5, 9, -0.5f, 2, 11.5f, 0.5f, 0.5f, 15, -1, 0.5f },
		new[] { 74, 7, 0, 4.5f, 9, 0, 1.5f, 11, 1, 0.5f, 13.5f, 0, 0.5f }, new[] { 110, 7, 0, 5, 9, 0, 1.5f, 12, -1, 0.5f, 15, 1, 0.5f },
		new[] { 146, 7, 0, 4.5f, 9, 0, 1.5f, 11, 0, 0.5f, 13, -1.5f, 0.5f }, new[] { 214, 7, 0, 5, 9, 0.5f, 1.5f, 11.5f, 0, 0.5f, 14, 1.5f, 0.5f },
		new[] { 250, 7, 0, 4.5f, 9, 0, 1.5f, 11.5f, 1, 0.5f, 15, 0, 0.5f }, new[] { 286, 7, 0, 5, 9, 0, 2, 11.5f, -1, 0.5f, 13.5f, 0, 0.5f },
		new[] { 322, 7, 0, 4.5f, 9, 0, 1.5f, 12, 0.5f, 0.5f, 15, -1, 0.5f },
	};

	static void Roots(Sculptor s, Ink red, Ink blood, Ink deep, Ink dark) {
		s.Bone("nest");
		Coarse(s, 0, 1, 0, 0, 1, 0.01f, 8.3f, 8.3f, red, 2);
		s.End();
		for (int n = 0; n < roots.Length; n++) {
			var q = roots[n]; int open = 0;
			for (int i = 1; i + 5 < q.Length; i += 3) {
				Place(q[0], q[i], q[i + 1], out float ax, out float az); Place(q[0], q[i + 3], q[i + 4], out float bx, out float bz);
				float a = i == 1 ? 1.3f : i == 4 ? 1.5f : 0.95f, b = i == 1 ? 1.5f : i == 4 ? 0.95f : 0.7f;
				bool link = s.Rigged && (i < 7 || n < 3 || n > 6); // those behind have two links
				if (link) { // the links lie in one another: each opens its part, and all end together
					s.Push(); s.Move(ax, q[i + 2], az); s.Turn(q[0]);
					s.Bone((i == 1 ? Root : i == 4 ? RootB : RootC)[n]); s.Turn(-q[0]);
					s.Move(-ax, -q[i + 2], -az); open++;
				}
				Coarse(s, ax, q[i + 2], az, bx, q[i + 5], bz, a, b, i == 7 ? deep : i == 4 ? blood : red);
				if (i == 4 && s.Rigged) Shoot(s, q, dark);
			}
			if (!s.Rigged) Shoot(s, q, dark);
			for (; open > 0; open--) { s.End(); s.Pop(); }
		}
	}
	/// A side shoot of a root.
	static void Shoot(Sculptor s, float[] q, Ink dark) {
		Place(q[0], 10, 0, out float cx, out float cz); Place(q[0], 11.5f, q[11] > 0 ? -2.5f : 2.5f, out float dx, out float dz);
		Coarse(s, cx, 0.5f, cz, dx, 0.5f, dz, 0.9f, 0.7f, dark);
	}
	static void Place(float turn, float ahead, float aside, out float x, out float z) {
		x = Sculptor.Sin(turn) * ahead + Sculptor.Cos(turn) * aside; z = Sculptor.Cos(turn) * ahead - Sculptor.Sin(turn) * aside;
	}
	/// A limb of whole px, like the original's; far fewer faces than a fine one. Only for places that are not turned.
	static void Coarse(Sculptor s, float ax, float ay, float az, float bx, float by, float bz, float ra, float rb, Ink ink, float top = 99) {
		float r = Math.Max(ra, rb) + 1, dx = bx - ax, dy = by - ay, dz = bz - az, l = dx * dx + dy * dy + dz * dz;
		float mx = (float)Math.Floor((ax + bx) / 2), my = (float)Math.Floor((ay + by) / 2), mz = (float)Math.Floor((az + bz) / 2);
		s.Fill(mx, my, mz, Math.Abs(dx) / 2 + r, Math.Abs(dy) / 2 + r, Math.Abs(dz) / 2 + r, (x, y, z) => {
			x = Whole(x) + mx; y = Whole(y) + my; z = Whole(z) + mz;
			if (y > top) return false;
			float t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy + (z - az) * dz) / l)), k = ra + (rb - ra) * t;
			x -= ax + dx * t; y -= ay + dy * t; z -= az + dz * t;
			return x * x + y * y + z * z <= k * k + (s.Rigged ? 1e-4f : 0);
		}, (x, y, z) => ink);
	}

	static void Burst(Sculptor s, int dead, Ink deep, Ink dark, Ink iris, Ink black) {
		s.Carving = true;
		if (dead == 1) { // a tear from the top down through the iris
			s.Fill(0.4f, 4, 4, 6, 6, 9, (x, y, z) => Math.Abs(x + (((int)Math.Floor(y / 1.5f + 50) & 1) == 0 ? 0.4f : -0.4f)) < (y + 5.5f) * 0.45f, default(Skin));
		} else { // the top is gone, with a ragged edge
			float cut = dead == 2 ? 3.2f : 0.5f, rag = dead == 2 ? 1.6f : 1.4f;
			s.Fill(0, 0, 0, R + 4, R + 3, R + 4, (x, y, z) => y > cut + rag * (float)Math.Sin(Math.Atan2(z, x) * 5) + z * 0.12f || z > 4 && Math.Abs(x + 0.5f) < (y + 3) * 0.7f, default(Skin));
			s.Ball(0, cut + 2, 0, 6.6f, dead == 2 ? 4.5f : 4, 6.6f, default(Ink));
		}
		s.Carving = false;
		if (dead == 1) return;
		// what is left inside wells up
		float h = dead == 2 ? 0.5f : 0;
		s.Ball(1, h - 2, -0.5f, 4.5f, 3.5f, 4.5f, deep);
		s.Ball(-2.6f, h - 1.6f, 1.5f, 2.6f, 2.6f, 2.6f, dark);
		s.Ball(2, h + 0.6f, 0.5f, 2, 2, 2, deep);
		if (dead == 3) { // shreds of the iris
			s.Box(-5, -0.5f, 5.6f, 2.5f, 2, 1.5f, iris, 0.5f); s.Box(5, 0, 5, 2.5f, 2, 1.5f, iris, 0.5f); s.Box(-4.6f, 0, 6, 1, 1, 1.5f, black);
		}
	}
}
}
