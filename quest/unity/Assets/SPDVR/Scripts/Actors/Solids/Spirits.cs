// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid elemental = new ElementalBody();
	static readonly Moves[] elementalMoves = {
		new ElementalMoves(new ElementalFireIdle(), new ElementalFireAttack(), new ElementalFireZap()),
		new ElementalMoves(new ElementalNewbornIdle(), new ElementalFireAttack(14), new ElementalNewbornZap()),
		new ElementalMoves(new ElementalFrostIdle(), new ElementalFrostAttack(), new ElementalFrostZap()),
		new ElementalMoves(new ElementalShockIdle(), new ElementalShockAttack(), new ElementalShockZap()),
		new ElementalMoves(new ElementalChaosIdle(), new ElementalChaosAttack(), new ElementalChaosZap())
	};

	static partial void Spirits(string key, int fx, int fy, ref CharLook l) {
		if (key == "elemental") {
			Give(ref l, elemental);
			int f = fx / 12 % 14;
			if (f >= 9) l.Lift *= Math.Max(0, 11 - f) / 3f; // the cinder drops to the floor
			if (f <= 6) { int k = fx / 168; l.Moves = elementalMoves[Math.Min(4, fy / 14 * 3 + k)]; l.RestX = k * 168; }
		}
	}
}

/// Original (ElementalSprite), the same for all five kinds, 14 columns further each:
/// Idle 0 1 2 at 10 fps (0.3 s round): the ball with its sleepy slits of eyes hangs in the air and does not move itself; only the ring of glow round it
/// licks: fire and newborn: two or three single pixels jump about above it; frost: drips form below and fall; shock: pixels stick out left and right and
/// change sides; chaos: all of these at once, on all sides. Particles pour out all the time: flames, green flames, blue magic, static sparks, a rainbow.
/// Attack 4 5 6 at 15 fps (0.2 s; the blow lands when it is over): it turns white-hot and small, swells, then is at its largest with its mouth wide open.
/// Zap: the same three frames, but the shot leaves at once, at the first of them: a bolt of fire, green fire, frost; shock a ray of light that is there
/// at once; chaos the effect of a cursed wand. Close it always strikes, from afar it shoots every 3 to 5 turns (the newborn a fireball of 3 x 3 cells,
/// which it announces a turn before). So: blow and shot are two motions, and every kind does them with what it is made of; fire and newborn strike alike.
sealed class ElementalMoves : Moves {
	public ElementalMoves(Motion idle, Motion attack, Motion zap) { Idle = idle; Attack = attack; Zap = zap; }
}

/// A floating ball of an element with two eyes and a mouth. Five kinds lie behind one another on the sheet, 14 frames each: fire, newborn
/// fire, frost (first row), shock, chaos (second row). The glow round the drawn ball tells them apart and becomes what each is made of:
/// flames that rise, ice splinters and icicles, lightning to the sides, and for chaos all three.
/// Frames: 0-2 idle, 0 1 3 moving, 4-6 striking (the ball swells white-hot), 7 8 shrinking, 9-13 a falling cinder.
///
/// PARTS. Of all kinds, in the ball's middle (8.25 px up; x right of the viewer, y up, z ahead):
///   ball      everything but the embers, flakes and sparks: move, turn, squash the whole creature with it
///   hot*      the white-hot face with glowing eyes, a little larger: lies inside unseen until Show is about 0.9, covers the face at 1 (frames 4-6)
///   maw*      the wide open mouth, fits on "hot"; Size(1, 0.3..1.2, 1) opens it; without "hot" move it back by 0.4
///   lids*     closes both eyes of the cool ball (a blink)
///   orb*      what it spits: gathers before the mouth; Move z lets it fly
/// (* = hidden, a motion shows it.)
/// Flames (fire, newborn, chaos): y runs along the tongue to its tip: Size y stretches it, pitch > 0 leans it away from the ball, < 0 upwards and
/// inwards, roll sways it sideways. Each further link (b, c) hangs on the one before.
///   flame1..9 + b      the collar, from its right (1, +x) round the back (5) to its left (9); chaos only 4 and 6, and these with c
///   crown1..5 + b, c   upright round the top: 1 right in front, 2 right behind, 3 behind, 4 left behind, 5 left in front
///   top, topb, topc    the highest, in the middle (not chaos)
///   jet*               a tongue of fire out of the mouth, z ahead (not chaos)
///   ember1..4*         (chaos 1 2) crumbs of fire, resting in the ball's middle: Move puts them anywhere; do not hang on the ball
/// Ice (frost, chaos):
///   splinters > splinter1..9   the ring of spikes (frost); z runs to the tip: Move z drives it out, Size z lengthens; "splinters" turns them all. 1 right, 5 behind, 9 left
///   icicles > icicle1..7       hang below, tip at -y, Size y lengthens, pitch and roll swing; 7 the long one in the middle (chaos: without "icicles")
///   shard1..4*                 (chaos 1..3) spikes that start in the ball's middle, z to the tip: yaw and pitch aim them, Show or Move z shoots them
///   lance*                     one great spike straight ahead out of the face (frost)
///   flake1..6*                 snow, as ember (frost)
///   drip1..4*                  drops that fall from the icicles, as ember (frost)
/// Lightning (shock, chaos): z runs along the bolt; roll 180 flips the zigzag as the original's frames do; Show 0..1 makes it strike.
///   bolts > bolt1..6 + b, c    1 upper right, 2 upper left, 3 lower right, 4 lower left, 5 6 over the back; chaos only 1 2, without "bolts"
///   arc1..8*                   (chaos 1..3) more bolts, start in the ball's middle: yaw and pitch aim them, a new place each time
///   fork*, forkb*, forkc*      a long bolt straight ahead in three links, each needs its Show (shock)
///   spark1..4*                 as ember (shock)
/// The hidden ember, shard, arc and orb of chaos have the real colours of fire, ice and lightning, like its rainbow in the original.
sealed class ElementalBody : Solid {
	const int Kinds = 14 * 12;

	struct Pose {
		public float Y, Z, R, Bow, Mouth, Stream; public int Flicker; public bool Hot;
	}

	static Pose At(int f) {
		// eyes and mouth stay crisp while Y is an odd multiple of a quarter. Centre, lunge, radius, bow, open mouth (0..1), how far what surrounds the ball is swept forwards or (negative) back
		var p = new Pose { Y = 8.25f, R = 4.4f, Flicker = f };
		switch (f) {
			case 1: p.Y = 8.75f; break;
			case 2: p.Y = 7.75f; break;
			case 3: p.Y = 7.75f; p.Z = 1; p.Bow = 7; p.Stream = -0.5f; break;
			case 4: p.Z = -1.5f; p.R = 4.2f; p.Bow = -10; p.Stream = -0.7f; p.Hot = true; break;
			case 5: p.Z = 3; p.R = 4.8f; p.Bow = 5; p.Mouth = 0.7f; p.Stream = 0.7f; p.Hot = true; break;
			case 6: p.Y = 7.75f; p.Z = 5; p.R = 5; p.Bow = 5; p.Mouth = 1; p.Stream = 1.2f; p.Hot = true; break;
		}
		return p;
	}

	// colours of one kind
	sealed class Inks {
		public Ink Core, Mid, Rim, Eye, Eye2, Lip, White, Coal; public bool Flames, Ice, Bolts;
		public void Heat() { Eye2 = Eye; Eye = Rim; Rim = Mid; Mid = Core; Core = White; }
		public Inks Hot() { var i = (Inks)MemberwiseClone(); i.Heat(); return i; }
	}
	/// The colours of this kind, wherever on the sheet: for the hidden parts of chaos.
	static Inks Of(int kind) { int x = kind % 3 * Kinds, y = kind / 3 * 14; return new Inks { Core = new Ink(x + 4, y + 4), Mid = new Ink(x + 5, y + 2), Rim = new Ink(x + 88, y + 2) }; }

	// ---- parts

	/// Begins a part that turns round (x, y, z), its axes turned like this; what is drawn in it keeps the axes from before.
	static void Part(Sculptor s, string name, float x, float y, float z, float yaw = 0, float pitch = 0, bool hidden = false, float roll = 0) {
		s.Push(); s.Move(x, y, z); s.Turn(yaw, pitch, roll); s.Bone(name, hidden); s.Turn(0, 0, -roll); s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-x, -y, -z);
	}
	static void Done(Sculptor s) { s.End(); s.Pop(); }

	/// Where a part sticks in the ball it gets the ball's colours: the ball was drawn over it when all was one body, and the colours would fight where
	/// surfaces coincide. Deep inside it is cut off: unseen, as it is still 2 px thick there when it turns, and it saves many surfaces.
	static void Root(Sculptor s, Inks i, Pose p) {
		if (!s.Rigged) return;
		s.Painting = true; s.Turn(0, p.Bow); Ball(s, i, p); Face(s, i, p); s.Turn(0, -p.Bow);
		s.Painting = false; s.Carving = true; s.Box(0, 0, 0, 5, 5, 5, i.Core); s.Carving = false;
	}


	public override void Build(Sculptor s) {
		int column = s.Column, kind = Math.Min(4, s.Row * 3 + column / 14), f = column % 14;
		s.BaseX = (s.Row > 0 ? kind - 3 : kind) * Kinds;
		var i = new Inks {
			Core = s.At(4, 4), Mid = s.At(5, 2), Rim = s.At(7 * 12 + 4, 2), Eye = s.At(4, 5), Lip = s.At(5, 7), White = s.At(5 * 12 + 5, 3), Coal = s.At(9 * 12 + 5, 4),
			Flames = kind != 2 && kind != 3, Ice = kind == 2 || kind == 4, Bolts = kind >= 3
		};
		if (f >= 9) { Cinder(s, i, f); return; }
		if (f >= 7) { Shrinking(s, i, f); return; }

		var p = At(f);
		var hot = i.Hot();
		if (p.Hot) i.Heat();
		s.Move(0, p.Y, p.Z);
		s.Push();
		s.Bone("ball");
		if (i.Flames) Flames(s, i, p, kind == 4);
		if (i.Ice) Ice(s, i, p, kind == 4);
		if (i.Bolts) Bolts(s, i, p, kind == 4);
		s.Turn(0, p.Bow);
		Ball(s, i, p);
		Face(s, i, p);
		Hidden(s, hot, i, kind);
		s.End();
		s.Pop();
		Crumbs(s, i, kind); // last: the more parts come before one, the thicker the kit makes it
	}

	// ---- what only motions show

	static void Crumbs(Sculptor s, Inks i, int kind) { // rest in the middle of the ball, hang on the body
		Inks fire = kind == 4 ? Of(0) : i;
		if (i.Flames) for (int k = 1; k <= (kind == 4 ? 2 : 4); k++) { s.Bone("ember" + k, true); s.Box(0, 0, 0, 1.5f, 1.5f, 1.5f, k % 2 == 0 ? fire.Mid : fire.Rim); s.End(); }
		if (kind == 2) for (int k = 1; k <= 6; k++) {
			s.Bone("flake" + k, true); Ink c = k % 2 == 0 ? i.Core : i.Mid;
			s.Box(0, 0, 0, 2.5f, 0.5f, 0.5f, c); s.Box(0, 0, 0, 0.5f, 2.5f, 0.5f, c); s.Box(0, 0, 0, 0.5f, 0.5f, 2.5f, c); s.End();
		}
		if (kind == 2) for (int k = 1; k <= 4; k++) { s.Bone("drip" + k, true); s.Box(0, -0.25f, 0, 1, 1, 1, i.Core); s.Box(0, 0.5f, 0, 0.5f, 0.5f, 0.5f, i.Mid); s.End(); }
		if (kind == 3) for (int k = 1; k <= 4; k++) { s.Bone("spark" + k, true); s.Box(0, 0, 0, 0.75f, 0.75f, 2, k % 2 == 0 ? i.Core : i.Rim); s.End(); }
	}

	static void Hidden(Sculptor s, Inks hot, Inks i, int kind) {
		var p = new Pose { R = 4.85f, Hot = true };
		s.Bone("hot", true); s.Fill(0, 0, 1.75f, p.R, p.R, 3.25f, (x, y, z) => Length(x, y, z + 1.75f) <= p.R && z > -0.5f && x * x + y * y < 15.5f, (x, y, z) => x * x + y * y < 12 ? hot.Core : hot.Mid); Face(s, hot, p); s.End();
		Part(s, "maw", 0, -2, 0, 0, 0, true);
		s.Fill(0, -2, 3.5f, 2, 1.3f, 2, (x, y, z) => { float d = Length(x, y - 2, z + 3.5f); return d > 3.8f && d < 5.35f && x * x / 4 + y * y / 1.7f < 1.15f; }, (x, y, z) => Math.Abs(x) < 1.25f && Math.Abs(y) < 0.75f ? hot.Eye2 : hot.Eye);
		Done(s);
		s.Bone("lids", true);
		for (int side = -1; side <= 1; side += 2) s.Box(side * 2, 0.75f, 3.75f, 2.5f, 1.5f, 1, i.Core);
		s.End();

		Inks fire = kind == 4 ? Of(0) : i, ice = kind == 4 ? Of(2) : i, spark = kind == 4 ? Of(3) : i;
		Part(s, "orb", 0, -1.5f, 6.5f, 0, 0, true);
		s.Push(); s.Move(0, -1.5f, 6.5f);
		if (kind == 2) { s.Turn(0, 90); Gem(s, 5, 1.8f, i); s.Turn(90); Gem(s, 3.5f, 2.3f, i); }
		else {
			s.Box(0, 0, 0, 3.5f, 3.5f, 3.5f, (x, y, z) => z > 0.5f ? i.White : kind == 4 ? x > 0.5f ? fire.Rim : x < -0.5f ? ice.Rim : spark.Rim : z > -0.5f ? i.Core : i.Mid, 1);
			if (kind == 4 || i.Flames) for (int k = -1; k <= 1; k++) s.Box(k * 1.25f, k == 0 ? 1 : -0.5f, -3, 1, 1, k == 0 ? 5 : 3.5f, kind != 4 ? k == 0 ? fire.Mid : fire.Rim : k == 0 ? spark.Mid : k > 0 ? fire.Mid : ice.Mid);
			if (kind == 3) for (int k = 0; k < 4; k++) { float a = k * 90 + 45; s.Limb(Sculptor.Cos(a) * 1.5f, Sculptor.Sin(a) * 1.5f, 0, Sculptor.Cos(a) * 3.6f, Sculptor.Sin(a) * 3.6f, k % 2 * 2 - 1, 0.7f, 0.4f, i.Rim); }
		}
		s.Pop(); Done(s);

		if (i.Flames && kind != 4) {
			Part(s, "jet", 0, -1.5f, 3.5f, 0, 0, true);
			s.Limb(0, -1.5f, 3.5f, 0, -1.5f, 12, 1.6f, 0.5f, (x, y, z) => z < 4.5f ? i.Mid : i.Rim);
			Done(s);
		}
		if (i.Ice) for (int k = 1; k <= (kind == 4 ? 3 : 4); k++) { s.Bone("shard" + k, true); Spike(s, 2.5f, 6, 1.5f, ice); s.End(); }
		if (kind == 2) { Part(s, "lance", 0, -0.5f, 3, 0, 0, true); s.Push(); s.Move(0, -0.5f, 0); Spike(s, 3, 8, 2.4f, i); s.Pop(); Done(s); }
		if (i.Bolts) for (int k = 1; k <= (kind == 4 ? 3 : 8); k++) {
			float f = k % 2 == 0 ? 1.2f : -1.2f;
			s.Bone("arc" + k, true);
			s.Limb(0, 0, 3.5f, 0, f, 5.5f, 0.9f, 0.7f, spark.Rim); s.Limb(0, f, 5.5f, f * 0.4f, -f, 6.5f, 0.7f, 0.6f, spark.Mid); s.Limb(f * 0.4f, -f, 6.5f, 0, f * 0.6f, 9, 0.6f, 0.35f, spark.Rim);
			s.End();
		}
		if (kind == 3) {
			Part(s, "fork", 0, -0.5f, 3.5f, 0, 0, true); s.Limb(0, -0.5f, 3.5f, 1.2f, 0.8f, 7, 1.2f, 1, i.Rim);
			Part(s, "forkb", 1.2f, 0.8f, 7, 0, 0, true); s.Limb(1.2f, 0.8f, 7, -1, -1.2f, 9, 1, 0.9f, i.Mid);
			Part(s, "forkc", -1, -1.2f, 9, 0, 0, true); s.Limb(-1, -1.2f, 9, 0.4f, 0, 13, 0.9f, 0.4f, i.Rim); s.Limb(-0.6f, -0.9f, 10, -2.4f, -2, 12.5f, 0.6f, 0.35f, i.Rim);
			Done(s); Done(s); Done(s);
		}
	}
	static float Length(float x, float y, float z) => (float)Math.Sqrt(x * x + y * y + z * z);
	/// A four-sided spike along z that starts at from.
	static void Spike(Sculptor s, float from, float length, float thick, Inks i) =>
		s.Fill(0, 0, from + length / 2, thick, thick, length / 2, (x, y, z) => Math.Abs(x) + Math.Abs(y) <= thick * (0.5f - z / length) + 0.25f, (x, y, z) => x > 0 == y > 0 ? i.Mid : x > 0 ? i.Core : i.Rim);
	/// Two spikes end to end along y.
	static void Gem(Sculptor s, float half, float thick, Inks i) =>
		s.Fill(0, 0, 0, thick, half, thick, (x, y, z) => Math.Abs(x) + Math.Abs(z) <= thick * (1 - Math.Abs(y) / half) + 0.25f, (x, y, z) => x > 0 == z > 0 ? i.Mid : x > 0 ? i.Core : i.Rim);

	// ---- the ball: the pale face in front, round it and behind what it is made of

	static void Ball(Sculptor s, Inks i, Pose p) {
		float r = p.R;
		Ink face = i.Core, ring = i.Mid, far = i.Rim;
		s.Ball(0, 0, 0, r, r, r, (x, y, z) => {
			float d = (float)Math.Sqrt(x * x + y * y) / r;
			if (z > 0 && d < 0.8f) return face;
			if (z > 0 && d < 0.93f) return ring;
			if (i.Flames) { // tongues that lick up the back: hot in the middle, dark round it
				float a = (float)(Math.Atan2(x, -z) * 180 / Math.PI) + p.Flicker * 20, h = y / r;
				return h < -0.8f + Zigzag(a, 60) * 0.5f ? far : h < -0.1f + Zigzag(a + 30, 60) * 0.7f ? ring : far;
			}
			if (i.Ice) { // broken into facets
				int k = (int)Math.Floor(x / 2.2f + y / 3.5f + 20) + 2 * (int)Math.Floor(y / 2.4f - x / 5 + 20);
				return k % 3 == 0 ? face : k % 3 == 1 ? ring : far;
			}
			// a spark that runs across the back
			float w = Math.Abs(y - (Zigzag(x * 60 + p.Flicker * 90, 180) - 0.5f) * 3);
			return w < 0.8f ? face : w < 1.8f ? ring : far;
		});
	}

	/// 0..1..0 over this period.
	static float Zigzag(float a, float period) { a /= period; a -= (float)Math.Floor(a); return 1 - Math.Abs(2 * a - 1); }

	static void Face(Sculptor s, Inks i, Pose p) {
		float r = p.R;
		for (int side = -1; side <= 1; side += 2) Hole(s, side * 2, p.Hot ? 1 : 0.75f, r, 2, p.Hot ? 1.5f : 1, 1, i.Eye);
		if (p.Mouth == 0) {
			Hole(s, 0, -1.25f, r, 4, 1, 0.5f, i.Lip);
			Hole(s, 0, -1.25f, r, 2, 1, 1, i.Eye);
		} else {
			float h = 1 + p.Mouth * 1.5f, w = 3 + p.Mouth;
			Hole(s, 0, -0.75f - h / 2, r, w, h, 1.5f, i.Eye);
			if (p.Mouth == 1) { s.Painting = true; s.Box(0, -1.25f - h / 2, r, w - 1.5f, h - 1, r * 2, i.Eye2); s.Painting = false; } // the throat
		}
	}

	/// Lets a hole into the front of the ball and paints its inside.
	static void Hole(Sculptor s, float x, float y, float r, float w, float h, float deep, Ink ink) {
		float z = (float)Math.Sqrt(Math.Max(0, r * r - x * x - y * y));
		s.Carving = true; s.Box(x, y, z + 2 - deep, w, h, 4, ink); s.Carving = false;
		s.Painting = true; s.Box(x, y, z + 1.75f - deep, w, h, 4.5f, ink); s.Painting = false;
	}

	// ---- flames: tongues that leave the ball sideways and bend upwards

	static void Flames(Sculptor s, Inks i, Pose p, bool few) {
		for (int k = few ? 3 : 0; k < (few ? 6 : 9); k += few ? 2 : 1) // the collar that wraps the ball, open in front; chaos: only behind
			Tongue(s, i, p, "flame" + (k + 1), few, 64 + k * 29, k % 2 * 35 - 40, 6.4f + Wave(k, p.Flicker) * 1.1f, 1.9f);
		for (int k = 0; k < 5; k++) Tongue(s, i, p, "crown" + (k + 1), true, k * 72 + 36, 50, 3.6f + Wave(k * 2 + 1, p.Flicker) * 1.3f, 1.7f);
		if (!few) Tongue(s, i, p, "top", true, 180, 80, 4.2f + Wave(3, p.Flicker), 1.9f);
	}

	static float Wave(int k, int flicker) => Sculptor.Sin(k * 100 + flicker * 120);

	static void Tongue(Sculptor s, Inks i, Pose p, string name, bool three, float turn, float rise, float length, float thick) {
		float r = p.R * 0.75f, c = Sculptor.Cos(rise), ox = Sculptor.Sin(turn) * c, oy = Sculptor.Sin(rise), oz = Sculptor.Cos(turn) * c;
		float x = ox * r, y = oy * r, z = oz * r, step = length / 3;
		int parts = 0;
		for (int k = 0; k < 3; k++) {
			float up = k * 0.75f, dx = ox * (1 - k * 0.35f), dy = oy + up, dz = oz * (1 - k * 0.35f) + p.Stream * (0.5f + k * 0.5f), l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
			float nx = x + dx / l * step, ny = y + dy / l * step, nz = z + dz / l * step, a = thick * (1 - k * 0.27f), b = thick * (0.73f - k * 0.2f);
			if (k < 2 || three) { Part(s, k == 0 ? name : name + (k == 1 ? 'b' : 'c'), x, y, z, turn, (float)(Math.Atan2(Math.Sqrt(dx * dx + dz * dz), dy) * 180 / Math.PI), false); parts++; }
			s.Limb(x, y, z, nx, ny, nz, a, b, k == 0 ? i.Mid : k == 1 ? i.Rim : Sculptor.Glass(i.Rim));
			Root(s, i, p);
			x = nx; y = ny; z = nz;
		}
		for (; parts > 0; parts--) Done(s);
	}

	// ---- ice: splinters all round and icicles below

	static void Ice(Sculptor s, Inks i, Pose p, bool few) {
		if (!few) { Part(s, "splinters", 0, 0, 0); for (int k = 0; k < 9; k++) Splinter(s, i, p, "splinter" + (k + 1), 60 + k * 30, k % 3 * 28 - 12, 3 + k % 2 * 1.2f, 1.5f); Done(s); }
		// icicles: a cluster that is longest in the middle
		if (!few) Part(s, "icicles", 0, 0, 0);
		for (int k = 0; k < 7; k++) {
			float a = k * 60 + 30, off = k == 6 ? 0 : 2.3f, l = k == 6 ? 4 : 2.2f + (k * 2 + p.Flicker) % 3 * 0.8f;
			float x = Sculptor.Sin(a) * off, y = k == 6 ? -p.R : -p.R * 0.8f, z = Sculptor.Cos(a) * off;
			Part(s, "icicle" + (k + 1), x, y, z);
			s.Drum(x, y + 0.5f - l / 2, z, l, 0.35f, k == 6 ? 1.5f : 1.2f, k % 2 == 0 ? i.Mid : i.Rim);
			Root(s, i, p);
			Done(s);
		}
		if (!few) Done(s);
	}

	static void Splinter(Sculptor s, Inks i, Pose p, string name, float turn, float rise, float length, float thick) {
		float from = p.R * 0.8f, half = (length + 1) / 2, flat = Sculptor.Cos(rise) * from;
		Part(s, name, Sculptor.Sin(turn) * flat, Sculptor.Sin(rise) * from, Sculptor.Cos(turn) * flat, turn, -rise);
		s.Push();
		s.Turn(turn, -rise);
		s.Fill(0, 0, from + half, thick, thick, half, (x, y, z) => Math.Abs(x) + Math.Abs(y) <= thick * Math.Min(1, (half - z) / half * 0.9f), (x, y, z) => x > 0 == turn < 180 ? i.Mid : i.Rim);
		s.Pop();
		Root(s, i, p);
		Done(s);
	}

	// ---- lightning

	static void Bolts(Sculptor s, Inks i, Pose p, bool few) {
		if (!few) Part(s, "bolts", 0, 0, 0);
		for (int k = 0; k < (few ? 2 : 6); k++) { // two to either side, two over the back
			int side = k % 2 == 0 ? 1 : -1;
			float flip = (p.Flicker + k & 1) == 0 ? 1 : -1, rise = (k < 2 ? 34 : -16) - (p.Flicker + k & 1) * 18, z = p.R * 0.85f, l = k < 4 ? 1 + Math.Abs(p.Stream) * 0.3f : 0.9f;
			float yaw = k < 4 ? side * (90 - p.Stream * 32) : side * 145, pitch = k < 4 ? few ? 0 : -rise : -15, roll = k < 4 ? k * 35 : 0;
			var axes = Affine.Turn(yaw, pitch, roll);
			void Link(string part, float pivot, float ay, float az, float by, float bz, float ra, float rb, Ink ink) { // in the axes of the bolt: z outwards
				Part(s, part, axes.B * pivot + axes.C * az, axes.E * pivot + axes.F * az, axes.H * pivot + axes.I * az, yaw, pitch, false, roll);
				s.Push(); s.Turn(yaw, pitch, roll); s.Limb(0, ay, az, 0, by, bz, ra, rb, ink); s.Pop();
				Root(s, i, p);
			}
			string name = "bolt" + (k + 1);
			Link(name, 0, -1.2f * flip, z, 1.2f * flip, z + 2 * l, 0.9f, 0.7f, i.Rim);
			Link(name + "b", 1.2f * flip, 1.2f * flip, z + 2 * l, -1.2f * flip, z + 2.4f * l, 0.7f, 0.7f, i.Mid);
			Link(name + "c", -1.2f * flip, -1.2f * flip, z + 2.4f * l, 1 * flip, z + 4.6f * l, 0.7f, 0.5f, i.Rim);
			Done(s); Done(s); Done(s);
		}
		if (!few) Done(s);
	}

	// ---- the end

	static void Shrinking(Sculptor s, Inks i, int f) {
		float r = f == 7 ? 3.9f : 2.9f;
		s.Move(0, 8, 0);
		Ink hot = f == 7 ? i.Core : i.Mid, warm = f == 7 ? i.Mid : i.Rim, cold = f == 7 ? i.Rim : i.Eye;
		s.Ball(0, 0, 0, r, r, r, (x, y, z) => { // goes out from below
			float a = (float)(Math.Atan2(x, z) * 180 / Math.PI), h = y / r;
			return h < -0.6f + Zigzag(a, 72) * 0.6f + (f - 7) * 0.2f ? cold : h < 0.4f + Zigzag(a, 72) * 0.5f ? warm : hot;
		});
	}

	static void Cinder(Sculptor s, Inks i, int f) {
		float y = f == 9 ? 7.5f : f == 10 ? 6.5f : f == 11 ? 4.5f : f == 12 ? 1.8f : 2.8f;
		s.Move(0, y, 0);
		s.Turn(f * 50);
		s.Box(0, 0, 0, 3.5f, 3.5f, 3.5f, i.Coal, 1.4f);
		s.Ball(0.7f, -0.6f, 0.8f, 1.5f, i.Coal);
		s.Painting = true; // what still glows
		s.Ball(-0.9f, 0.8f, 1.6f, 1, i.Eye); s.Ball(1.7f, 0.2f, -0.8f, 0.9f, i.Eye); s.Ball(-1, 0, -1.8f, 0.9f, i.Eye);
		s.Painting = false;
	}
}
}
