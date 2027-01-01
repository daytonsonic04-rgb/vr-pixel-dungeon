// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid spawner = new SpawnerBody();
	static readonly Moves spawnerMoves = new SpawnerMoves();

	static partial void Sheet_spawner(string key, int fx, int fy, ref CharLook l) {
		if (key == "spawner") { Give(ref l, spawner); l.Moves = spawnerMoves; l.RestX = 0; }
	}
}

/// Original (SpawnerSprite): one loop of 16 frames at 8 fps (2 s) for idle, run, attack and die alike. Nothing has limbs: the dark spot wanders once
/// round the middle of the red ball, a pixel or two off it, while it shrinks and grows; the flesh shimmers from frame to frame and the stray pixels
/// round the rim come and go like hairs or drops. Besides, the whole sprite floats up and down by a third of a pixel, once in 6.3 s (the game's Y does that).
/// The original has NO attack: DemonSpawner is PASSIVE and immovable and never strikes. What it does to the hero is to give birth: every 40 to 60 turns,
/// sooner when it is hurt, a ripper demon is pushed out of it to a free neighbouring cell, hunting at once. The attack here shows just that.
sealed class SpawnerMoves : Moves {
	public SpawnerMoves() { Idle = new SpawnerIdle(); Attack = new SpawnerAttack(); }
}

/// The demon spawner: a floating ball of swollen flesh. The dark spot that wanders over the original is the opening the ripper demons
/// come out of: a deep gullet with thick lips in front. On the sides and behind unborn ones show dark through the skin of their sacs.
/// The original has one endless loop of 16 frames for everything: a heartbeat here, while the opening gapes and wanders a little.
///
/// Parts (44). "out" = the part's own z points straight out of the ball and its pivot lies 5.2 px from the middle, just under the surface:
/// Size(w, w, h) swells it out of its root (to about 1.25 and 1.5; best), Move(0, 0, z) pushes it out (to 0.5), Turn leans it (to 8).
/// Tried: beyond this the blocky seams gape.
///   ball      everything; pivot in its middle, 8 px up. Move, turn and squash the whole creature with it. Its own flesh is the dark core under the lumps.
///   maw       the opening with gullet, lips and unborn: move it by up to 0.8 px in x and y and it wanders as in the original; turn it by up to 8 to aim.
///   gullet    the wall of the throat: Size(f, f, 1) widens it, 0.85 to 1.3.
///   lip0..6   thick lips round it, from the right (+x) over the top to the left and below; y points away from the opening, z forwards, hinged behind:
///             NEGATIVE pitch opens (folds outwards, to -50), positive shuts (to 25); Move(0, 1, 0) pulls it outwards, (0, 0, 1) purses it. Names in Lip[].
///   unborn    the dark lump at the bottom of the gullet: every beat pushes it forwards (z, up to 3).
///   sacR sacL sacBackL sacBack sacTop   the big sacs with something dark in them, out. Names in Sac[].
///   lump0..9  lumps of flesh, out. Names in Lump[]. In front round the lips: 0 upper right, 1 upper left, 2 lower right, 3 lower left, 8 left, 9 above;
///             4 below, 5 behind above, 6 behind below (wide), 7 on top.
///   hair0..7  short hairs of flesh, turning at their root, out. Names in Hair[]; they drag behind what the ball does.
///   drip0 1   slime hanging from below, from its upper end: Size(1, f, 1) makes it longer (0.8 to 2), Turn swings it. Names in Drip[].
/// Hidden (Show = 1), for the birth; they belong to the ball, not to the maw, and lie ready in the throat, to be moved out along z by up to 9:
///   kid       a ripper demon with its neck: a bright skull with hollow eyes; in it kidJaw (positive pitch opens), kidArmR, kidArmL (at the shoulder; they point
///             forwards under the head) and in these kidClawR, kidClawL (at the elbow: forearm and three hooks). yaw > 0 spreads R, < 0 spreads L;
///             negative pitch raises an arm. Move unborn back or make it small (Show) meanwhile.
///   gush      a ring of slime drops in the mouth of the gullet: Size(f, f, 1) scatters it (to 2.5; the drops grow with it), Move z throws it forwards, Show makes it vanish.
sealed class SpawnerBody : Solid {
	const float Middle = 8, Deep = -0.5f; // what is deeper in the flesh than this shows only when the parts move
	const int Lips = 7;
	public static readonly string[] Lip = { "lip0", "lip1", "lip2", "lip3", "lip4", "lip5", "lip6" }, Sac = { "sacR", "sacL", "sacBackL", "sacBack", "sacTop" },
		Lump = { "lump0", "lump1", "lump2", "lump3", "lump4", "lump5", "lump6", "lump7", "lump8", "lump9" },
		Hair = { "hair0", "hair1", "hair2", "hair3", "hair4", "hair5", "hair6", "hair7" }, Drip = { "drip0", "drip1" };

	// the sacs: direction (yaw from the front to +x, pitch up), distance of their middle, radius
	static readonly float[,] sacs = { { 98, 6, 3.7f, 3.9f }, { -84, -12, 3.9f, 3.6f }, { -128, 30, 4, 3.3f }, { 172, -2, 3.5f, 4.1f }, { 40, 66, 3.9f, 3.2f } };
	// which lumps move as one (the others are always in the same order), and where that part points to
	static readonly int[] group = { 0, 1, 2, 3, 4, 5, 6, 6, 7, 8, 9, 5, 6, 4 };
	static readonly float[,] points = { { 48, 30 }, { -42, 36 }, { 50, -24 }, { -40, -38 }, { 40, -66 }, { 155, 50 }, { 180, -48 }, { -60, 74 }, { -52, 2 }, { 0, 58 } };
	// plain lumps of flesh between them
	static readonly float[,] lumps = {
		{ 48, 30, 4.4f, 2.7f }, { -42, 36, 4.3f, 2.9f }, { 50, -24, 4.3f, 2.9f }, { -40, -38, 4.3f, 2.8f }, { 8, -62, 4.2f, 3 }, { 134, 44, 4.4f, 2.7f },
		{ 134, -36, 4.4f, 2.9f }, { -134, -42, 4.3f, 3 }, { -60, 74, 4.6f, 2.4f }, { -52, 2, 4.6f, 2.3f }, { 0, 58, 4.3f, 2.6f }, { 176, 52, 4.5f, 2.5f },
		{ 180, -58, 4.4f, 2.5f }, { 90, -52, 4.5f, 2.3f } };
	// short hairs of flesh, the stray pixels round the original: direction, length
	static readonly float[,] threads = { { -24, 66, 0.9f }, { 70, 34, 0.5f }, { -96, 24, 0.7f }, { 132, 10, 0.7f }, { -150, -12, 0.6f }, { 140, 62, 0.8f }, { 62, -36, 0.4f }, { -70, -44, 0.7f } };
	// what drips from below: x, z, length
	static readonly float[,] drips = { { 0.8f, 0.5f, 1.2f }, { -2.4f, -2.2f, 0.4f } };

	public override void Build(Sculptor s) {
		// ---- pose: two quick beats, then rest
		float t = (s.Column & 15) * 22.5f;
		float beat = Math.Max(0, Sculptor.Sin(t * 2)) * (t < 180 ? 1 : 0.55f);
		float gape = 2.5f + 0.7f * beat, aimX = 0.9f * Sculptor.Cos(t), aimY = 0.8f * Sculptor.Sin(t);

		Ink[] tone = { s.At(8, 7), s.At(6, 6), s.At(7, 6), s.At(8, 6), s.At(9, 5), s.At(10, 3), s.At(9, 3) }; // dark to bright
		int ns = sacs.GetLength(0), nl = lumps.GetLength(0), n = ns + nl + Lips;
		var b = new float[n, 4];
		for (int i = 0; i < ns + nl; i++) {
			var from = i < ns ? sacs : lumps; int k = i < ns ? i : i - ns;
			float swell = 0.35f * Sculptor.Sin(t + i * 137) + 0.35f * beat;
			Place(b, i, from[k, 0], from[k, 1], from[k, 2] + swell * 0.5f, from[k, 3] + swell * 0.5f);
		}
		for (int i = 0; i < Lips; i++) {
			float a = i * 360f / Lips + 12;
			int at = ns + nl + i;
			b[at, 0] = aimX + Sculptor.Cos(a) * (gape + 1.3f); b[at, 1] = aimY + Sculptor.Sin(a) * (gape + 1.3f);
			b[at, 2] = 5.1f + 0.3f * Sculptor.Sin(t + i * 100); b[at, 3] = 1.7f + 0.2f * (i & 1);
		}

		s.Move(0, Middle, 0);
		s.Bone("ball");
		// The surface is that of all balls and the core together.
		int near = 0; float first = 0, crease = 0, hole = 0;
		void Look(float x, float y, float z) {
			first = 99; float second = 99;
			for (int i = 0; i < n; i++) {
				float p = x - b[i, 0], q = y - b[i, 1], r = z - b[i, 2], d = (float)Math.Sqrt(p * p + q * q + r * r) - b[i, 3];
				if (d < first) { second = first; first = d; near = i; } else if (d < second) second = d;
			}
			crease = second - first;
			// the gullet: widest behind the lips
			float h = x - aimX, v = y - aimY, wide = z > 4.5f ? gape : z > 1 ? gape + 0.7f : gape - 0.6f;
			hole = z < -1 ? 9 : (float)Math.Sqrt(h * h + v * v) - wide;
		}
		Ink Flesh(float x, float y, float z) {
			if (z < -0.9f && z > -2 && Math.Abs(x - aimX) < 4 && Math.Abs(y - aimY) < 4) return tone[0];
			if (hole < (z < 4 ? 2 : 1) && z > -1) return tone[z < 1.5f ? 0 : z < 3.2f ? 1 : z < 5 ? 2 : 3]; // darker the deeper
			if (s.Rigged && first < Deep) return tone[3]; // where parts overlap: only seen when they move apart
			if (near >= ns + nl) return tone[crease < 0.5f ? 3 : hole < 1.7f ? 4 : 5];
			if (crease < 0.55f) return tone[3];
			if (near >= ns) return tone[near % 3 == 0 ? 4 : near % 3 == 1 ? 5 : 6];
			// a sac: bright round its edge, and something dark inside
			float bx = b[near, 0], by = b[near, 1], bz = b[near, 2], l = (float)Math.Sqrt(bx * bx + by * by + bz * bz), e = b[near, 3];
			float c = ((x - bx) * bx + (y - by) * by + (z - bz) * bz) / l / e;
			return tone[c > 0.93f ? 1 : c > 0.84f ? 2 : c > 0.7f ? 4 : 6];
		}
		// What is made late stands out by a hair (see SolidQuad), so the outline comes first.
		for (int i = 0; i < threads.GetLength(0); i++) {
			float yaw = threads[i, 0], pitch = threads[i, 1], sway = 14 * Sculptor.Sin(t + i * 90), l = threads[i, 2];
			Dir(yaw, pitch, out float x, out float y, out float z); Dir(yaw + sway, pitch * 0.9f, out float u, out float v, out float w);
			Out(s, Hair[i], x * 6, y * 6, z * 6, yaw, pitch);
			s.Limb(x * 6, y * 6, z * 6, u * (7.2f + l), v * (7.2f + l), w * (7.2f + l), 0.8f, 0.6f, tone[i % 3 == 0 ? 4 : 6]);
			Close(s);
		}
		for (int i = 0; i < drips.GetLength(0); i++) {
			float x = drips[i, 0], z = drips[i, 1], l = drips[i, 2] + 0.5f * Sculptor.Sin(t + i * 150);
			s.Push(); s.Move(x, -5.5f, z); s.Bone(Drip[i]); s.Move(-x, 5.5f, -z);
			s.Limb(x, -5.5f, z, x + 0.3f * Sculptor.Sin(t), -6.6f - l * 0.6f, z, 1.8f, 0.6f, tone[5]);
			if (s.Rigged) { s.Carving = true; s.Box(x, -4, z, 5, 3, 5, tone[5]); s.Carving = false; }
			s.End(); s.Pop();
		}
		if (!s.Rigged) { // in one piece, for the frames that are shown as they are
			s.Fill(0, 0, 0, 9, 9, 9, (x, y, z) => { Look(x, y, z); return (first <= 0 || x * x + y * y + z * z <= 40) && hole > 0; }, Flesh);
			Unborn();
			return;
		}
		void Unborn() {
			s.Push(); s.Move(aimX + 0.3f, aimY - 0.5f, 0.2f + 1.5f * beat); s.Bone("unborn");
			s.Ball(0, 0, 0, 2, 1.8f, 1.8f, (x, y, z) => tone[y > 0.6f && x < 0.4f ? 3 : y > -0.5f ? 2 : 1]);
			s.End(); s.Pop();
		}

		// The flesh is shared out among the parts in blocks, not voxel by voxel: smooth seams would cost thousands of triangles that nobody sees at rest.
		const float Block = 2, Root = 5.2f, Wall = 1; // the lumps begin this far from the middle, within the core; so thick is the wall that goes with the gullet
		float Mid(float v) => ((float)Math.Floor(v / Block) + 0.5f) * Block;
		bool Filled(float x, float y, float z) { // the flesh without the lips
			if (x * x + y * y + z * z <= 40) return true;
			for (int i = 0; i < ns + nl; i++) { float p = x - b[i, 0], q = y - b[i, 1], r = z - b[i, 2]; if (p * p + q * q + r * r <= b[i, 3] * b[i, 3]) return true; }
			return false;
		}
		// whose block: a sac or lump, -1 the core, -2 the gullet
		int Owner(float x, float y, float z) {
			x = Mid(x); y = Mid(y); z = Mid(z); Look(x, y, z);
			if (hole < Wall + 0.8f && z < 7) return -2;
			if (x * x + y * y + z * z < Root * Root) return -1;
			int best = 0; float least = 99;
			for (int i = 0; i < ns + nl; i++) { float p = x - b[i, 0], q = y - b[i, 1], r = z - b[i, 2], d = (float)Math.Sqrt(p * p + q * q + r * r) - b[i, 3]; if (d < least) { least = d; best = i; } }
			return best < ns ? best : ns + group[best - ns];
		}
		void Share(int i, float x, float y, float z, float r) => s.Fill(x, y, z, r, r, r,
			(u, v, w) => { u += x; v += y; w += z; if (!Filled(u, v, w) || Owner(u, v, w) != i) return false; Look(u, v, w); return hole > 0; },
			(u, v, w) => first < Deep && hole > 0.9f ? tone[3] : Flesh(u + x, v + y, w + z));
		// the core, which shows through the gaps when the lumps move; the bottom of the gullet belongs to it
		s.Fill(0, 0, 0, 7, 7, 7, (x, y, z) => {
			if (!Filled(x, y, z) || Owner(x, y, z) == -2) return false;
			Look(x, y, z); if (hole <= 0) return false; x = Mid(x); y = Mid(y); z = Mid(z); return x * x + y * y + z * z < 34;
		}, (x, y, z) => hole < 2 || z > -2 && z < -0.9f && first < -2 ? Flesh(x, y, z) : tone[3]);
		for (int j = 0; j < ns + Lump.Length; j++) { // the lumps before the sacs
			int i = (j + ns) % (ns + Lump.Length), k = i < ns ? i : i - ns;
			var to = i < ns ? sacs : points;
			Dir(to[k, 0], to[k, 1], out float x, out float y, out float z);
			Out(s, i < ns ? Sac[k] : Lump[k], x * Root, y * Root, z * Root, to[k, 0], to[k, 1]);
			Share(i, x * 5.5f, y * 5.5f, z * 5.5f, i < ns ? 6.5f : 7.5f);
			Close(s);
		}
		s.Push(); s.Move(aimX, aimY, 1); s.Bone("maw");
		s.Bone("gullet"); s.Move(-aimX, -aimY, -1);
		Share(-2, aimX, aimY, 3, 6);
		s.End();
		for (int i = 0; i < Lips; i++) {
			float a = i * 360f / Lips + 12, px = aimX + Sculptor.Cos(a) * (gape + 2.3f), py = aimY + Sculptor.Sin(a) * (gape + 2.3f);
			s.Push(); s.Move(px - aimX, py - aimY, 2.6f); s.Turn(0, 0, 90 - a); s.Bone(Lip[i]); s.Turn(0, 0, a - 90); s.Move(-px, -py, -3.6f);
			float cx = b[ns + nl + i, 0], cy = b[ns + nl + i, 1], cz = b[ns + nl + i, 2], e = b[ns + nl + i, 3];
			s.Fill(cx, cy, cz, e, e, e, (x, y, z) => { if (x * x + y * y + z * z > e * e) return false; Look(x + cx, y + cy, z + cz); return hole > 0; }, (x, y, z) => Flesh(x + cx, y + cy, z + cz));
			s.End(); s.Pop();
		}
		// the next one, curled up at the bottom of the gullet; every beat pushes it forwards
		s.Move(-aimX, -aimY, -1); Unborn();
		s.End(); s.Pop();
		s.Move(aimX, aimY, 1); Newborn(s, tone);
		s.End();
	}

	/// What the birth shows. Seen from the opening: 0, 0 is its middle and z = 1 that of the ball.
	static void Newborn(Sculptor s, Ink[] tone) {
		s.Push(); s.Move(0, 0, -1); s.Bone("kid", true);
		s.Box(0, -0.5f, -2.5f, 2, 2, 6, tone[4]);                                                    // neck
		s.Box(0, -0.5f, -1.5f, 4.5f, 2, 2, tone[5], 0.5f);                                           // shoulders
		s.Box(0, 0.75f, 2, 4, 3.5f, 4, tone[6], 1.2f);                                                // skull
		s.Box(0, -0.4f, 3.2f, 2.6f, 1.2f, 2, tone[6], 0.4f);                                         // upper jaw
		for (int side = -1; side <= 1; side += 2) { s.Ball(side * 0.95f, 0.8f, 3.7f, 0.75f, 0.7f, 0.9f, tone[0]); s.Box(side * 0.75f, -1.2f, 3.75f, 0.5f, 0.6f, 0.5f, tone[6]); }
		s.Push(); s.Move(0, -0.9f, 1.3f); s.Bone("kidJaw");
		s.Box(0, -0.5f, 1.1f, 2.1f, 0.8f, 2.6f, (x, y, z) => tone[y > 0.1f ? 1 : 5], 0.3f);
		s.End(); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 1.7f, -0.8f, -1); s.Bone(side > 0 ? "kidArmR" : "kidArmL");
			s.Box(0, -0.1f, 1.7f, 1.7f, 1.7f, 4.4f, tone[5]);
			s.Move(0, -0.3f, 3.4f); s.Bone(side > 0 ? "kidClawR" : "kidClawL");
			s.Box(0, 0, 1, 2, 1.5f, 2.8f, tone[4]);
			for (int i = -1; i <= 1; i++) { s.Limb(i * 0.6f, 0, 2, i, 0.3f, 3.4f, 0.5f, 0.45f, tone[6]); s.Limb(i, 0.3f, 3.4f, i * 0.9f, -0.5f, 4.6f, 0.45f, 0.3f, tone[6]); }
			s.End(); s.End(); s.Pop();
		}
		s.End(); s.Pop();
		s.Push(); s.Move(0, 0, 3.5f); s.Bone("gush", true);
		for (int i = 0; i < 9; i++) {
			float a = i * 137.5f, far = 0.9f + 0.17f * i, r = i % 3 == 0 ? 1 : 0.5f;
			s.Box(Sculptor.Cos(a) * far, Sculptor.Sin(a) * far, -0.5f + 0.5f * (i % 4), r, r, r, tone[i % 2 == 0 ? 5 : 6]);
		}
		s.End(); s.Pop();
	}

	/// Begins a part that turns round (x, y, z) and whose z points this way, out of the ball; what follows is given as before. Ends with Close.
	static void Out(Sculptor s, string name, float x, float y, float z, float yaw, float pitch) {
		s.Push(); s.Move(x, y, z); s.Turn(yaw, -pitch); s.Bone(name); s.Turn(0, pitch); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
	static void Close(Sculptor s) { s.End(); s.Pop(); }

	static void Dir(float yaw, float pitch, out float x, out float y, out float z) {
		x = Sculptor.Sin(yaw) * Sculptor.Cos(pitch); y = Sculptor.Sin(pitch); z = Sculptor.Cos(yaw) * Sculptor.Cos(pitch);
	}
	static void Place(float[,] b, int i, float yaw, float pitch, float away, float radius) {
		Dir(yaw, pitch, out float x, out float y, out float z);
		b[i, 0] = x * away; b[i, 1] = y * away; b[i, 2] = z * away; b[i, 3] = radius;
	}
}
}
