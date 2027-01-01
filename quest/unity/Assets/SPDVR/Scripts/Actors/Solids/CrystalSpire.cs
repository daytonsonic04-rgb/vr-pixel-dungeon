// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid crystalSpire = new CrystalSpireBody();

	static partial void Sheet_crystal_spire(string key, int fx, int fy, ref CharLook l) {
		if (key != "crystal_spire") return;
		Give(ref l, crystalSpire);
		l.Stance = Stance.Fixed;
		// every stage of damage stands still in a frame of its own; the fifth is the shattered one
	}
}

/// Original (CrystalSpireSprite): idle is one single still frame (1 fps); which one depends on its health: whole above 90 %, cracked at the foot above 67 %,
/// half way up above 33 %, to the tip below. Attack and zap are copies of that still frame, and the game never plays them: the crystal has no limbs, never turns,
/// never walks. Struck with the pickaxe it only flashes and loses splinters. Dying: the spire has broken off.
/// Its attack (actors/mobs/CrystalSpire) happens in the floor, at any distance, every 15 turns after the third pickaxe hit: cells round the hero, or a line of
/// seven towards him, are marked for a turn; then crystals burst out of them with white splashes, a shattering sound and a shaking screen, for 6-15 damage,
/// and push him away. Hurt, it does so two or three times, a turn apart, each time wider. 
/// By the user's wish (1 January 2027) it has NO animation of its own: it is a rock and stands still.
/// A cluster of six-sided crystals grown from one root: the tall spire, a big one leaning right, a small one leaning left, one in front and
/// one at the right as in the original, and more of them behind. Light from the left: pale left facets, clear blue fronts, dark right ones.
/// Parts: each crystal turns round the middle of its foot on the floor; its y axis runs along the crystal, so Y pushes it out of the ground or back
/// in, SY makes it grow, Yaw spins it. spire (foot of the tall one) > spireMid > spireTip: its three pieces, cut level at 13 and 26 px; lift them apart (Y)
/// to let the light out, turn them only a little. right (big, leans right), left, front, rightFront, leftFront, back, backLeft, backRight.
/// Hidden: core (in spire: a white crystal inside the tall one, seen where its pieces part; set Show = 1 at once, smaller it leaves a hole), ring (in spire: a white band
/// round its shaft, pivot at 3 px; Y 0..28 climbs up to the shoulder, above it must get smaller), spike1-5 (crystals that burst out of the floor in front:
/// 1 middle, 2 right, 3 left,
/// 4 5 small ones further out; built upright: lean them in the motion, for example Turn(0, pitch, roll) = 1: 14, 0; 2: 12, 20; 3: 12, -24; 4: 20, 8; 5: 20, -12;
/// push them up out of the floor with SY or Show), shard1-4 (splinters round the upper spire, clockwise from the front right, that fly off).
/// Columns: 0 whole, 1 cracked at the foot, 2 cracked half way up, 3 cracked to the tip, 4 shattered. Rows: blue, green, red.
sealed class CrystalSpireBody : Solid {
	/// Where a crystal stands, how it leans (degrees to +x and forwards), and its size. Breaks: length left when shattered, 0 = stays whole.
	struct Shape { public float X, Y, Z, Yaw, Roll, Pitch, Length, Half, Tip, Breaks; public int Cracks; public bool Lies; public string Name; public float From, To; }

	static readonly Shape[] Cluster = {
		new Shape { Name = "back", X = 0, Z = -3.5f, Pitch = -21, Length = 21, Half = 3.5f, Tip = 7, Breaks = 11, Cracks = 1 },
		new Shape { Name = "backLeft", X = -4.5f, Z = -3.5f, Roll = -14, Pitch = -28, Length = 12, Half = 2.7f, Tip = 5, Cracks = 2 },
		new Shape { Name = "backRight", X = 6, Z = -3.5f, Roll = 27, Pitch = -25, Length = 11, Half = 2.5f, Tip = 5, Cracks = 0 },
		new Shape { Name = "spire", X = -1, Z = 0, Length = 41, Half = 4.7f, Tip = 10, Breaks = 17, Cracks = 3 },
		new Shape { Name = "right", X = 3.5f, Z = 1, Roll = 19, Length = 24, Half = 3.7f, Tip = 8, Breaks = 14, Cracks = 1 },
		new Shape { Name = "left", X = -5.5f, Z = 1.5f, Roll = -33, Length = 14, Half = 2.8f, Tip = 6, Cracks = 2 },
		new Shape { Name = "rightFront", X = 8.5f, Z = 3, Roll = 20, Pitch = 14, Length = 10, Half = 2.4f, Tip = 5, Cracks = 0 },
		new Shape { Name = "front", X = -1.5f, Z = 5, Pitch = 15, Length = 12, Half = 3, Tip = 5, Cracks = 2 },
		new Shape { Name = "leftFront", X = -6, Z = 5.5f, Roll = -20, Pitch = 24, Length = 7, Half = 2.2f, Tip = 4, Cracks = 0 },
	};

	/// Built upright, which takes few triangles: the motion leans them outwards.
	static readonly Shape[] Spikes = {
		new Shape { Name = "spike1", X = -1.5f, Z = 13, Length = 13, Half = 2.4f, Tip = 5 },
		new Shape { Name = "spike2", X = 5.5f, Z = 13, Length = 10, Half = 2.1f, Tip = 4 },
		new Shape { Name = "spike3", X = -8.5f, Z = 11.5f, Length = 10, Half = 2.1f, Tip = 4 },
		new Shape { Name = "spike4", X = 2.5f, Z = 17.5f, Length = 7, Half = 1.7f, Tip = 4 },
		new Shape { Name = "spike5", X = -5, Z = 17, Length = 6, Half = 1.6f, Tip = 3.5f },
	};
	static readonly Shape[] Shards = {
		new Shape { Name = "shard1", X = 5, Y = 27, Z = 5, Length = 5, Half = 1.2f },
		new Shape { Name = "shard2", X = 5, Y = 21, Z = -5, Length = 4, Half = 1.1f },
		new Shape { Name = "shard3", X = -7, Y = 25, Z = -4, Length = 5, Half = 1.2f },
		new Shape { Name = "shard4", X = -7, Y = 20, Z = 5, Length = 4, Half = 1.1f },
	};
	/// Where the spire comes apart.
	const float Low = 13, High = 26;

	/// Begins the part of a crystal: at its foot (or at this height), along its axis. What is built in it still uses the axes from before.
	static void Part(Sculptor s, Shape c, string name, float height = 0, bool hidden = false) {
		s.Push(); s.Move(c.X, c.Y + height, c.Z); s.Turn(0, c.Pitch, c.Roll);
		s.Bone(name, hidden);
		s.Pop(); s.Pop(); s.Push(); // the frame from before, exactly: the shapes are cut to the voxel
	}

	public override void Build(Sculptor s) {
		int stage = Math.Min(s.Column, 4);
		foreach (var c in Cluster) {
			Part(s, c, c.Name);
			if (c.Name == "spire") Spire(s, c, stage); else Crystal(s, c, stage);
			s.End();
		}
		if (stage < 4) {
			foreach (var c in Spikes) { Part(s, c, c.Name, 0, true); Crystal(s, c, 0); s.End(); }
			foreach (var c in Shards) {
				Part(s, c, c.Name, c.Length / 2, true);
				Prism(s, c.X, c.Y, c.Z, c.Length, c.Half * 0.6f, s.At(13, 4)); Prism(s, c.X, c.Y + 1, c.Z, c.Length - 2, c.Half, s.At(13, 7));
				s.End();
			}
		}
		if (stage < 4) return;
		// what has come down: the tip of the spire and a splinter
		Shard(s, 9.5f, 1.6f, 8, 90, 9, 2.3f);
		Shard(s, -9, 1.2f, 7.5f, 0, 6, 1.7f);
	}

	static void Spire(Sculptor s, Shape c, int stage) {
		Ink white = s.At(130, 17);
		c.To = Low; Crystal(s, c, stage);
		Part(s, c, "core", 0, true); Prism(s, c.X, 2, c.Z, 31, 3.4f, white); s.End();
		Part(s, c, "ring", 3, true); Prism(s, c.X, 2.5f, c.Z, 1, 5.4f, white); s.End();
		Part(s, c, "spireMid", Low);
		c.From = Low; c.To = High; Crystal(s, c, stage);
		Part(s, c, "spireTip", High);
		c.From = High; c.To = 99; Crystal(s, c, stage);
		s.End();
		s.End();
	}

	/// Six-sided and upright, in one colour, from y up.
	static void Prism(Sculptor s, float x, float y, float z, float height, float half, Ink ink) =>
		s.Fill(x, y + height / 2, z, half, height / 2, half, (a, b, c) => Math.Abs(c) <= half * 0.866f && Math.Abs(a) * 0.866f + Math.Abs(c) * 0.5f <= half * 0.866f, (a, b, c) => ink);

	/// Lies on the floor with its middle at (x, y, z).
	static void Shard(Sculptor s, float x, float y, float z, float yaw, float length, float half) {
		Crystal(s, new Shape { X = x - Sculptor.Sin(yaw) * length / 2, Y = y, Z = z - Sculptor.Cos(yaw) * length / 2, Yaw = yaw, Lies = true, Length = length, Half = half, Tip = length * 0.6f }, 0);
	}

	/// Height of the slices of a leaning crystal.
	const float Slice = 1;

	/// Saw-tooth between -1 and 1.
	static float Zig(float v) { v -= (float)Math.Floor(v); return Math.Abs(v * 4 - 2) - 1; }

	static void Crystal(Sculptor s, Shape c, int stage) {
		Ink white = s.At(130, 17), pale = s.At(13, 0), light = s.At(13, 4), clear = s.At(13, 7), blue = s.At(12, 11), deep = s.At(19, 22), foot = s.At(12, 29),
			dark = s.At(14, 0), edge = s.At(17, 5), core = s.At(128, 17);
		float apothem = c.Half * 0.866f, shoulder = c.Length - c.Tip, breaks = stage == 4 ? c.Breaks : 0;

		// how far the facet k (0 front, then towards +x in steps of 60 degrees) is from the axis at this height
		float Out(int k, float h) {
			if (h <= shoulder) return apothem;
			float u = (h - shoulder) / c.Tip * (c.Length > 30 ? 1 : 0.7f);
			return apothem * (1 - (k % 3 == 0 ? 0.55f : 1) * u); // front and back end in a point below the tip, where the sides meet
		}
		// the outermost facet at a point, and the runner-up; over: how far outside
		int Facet(float x, float h, float z, out int next, out float over, out float gap) {
			int best = 0; next = 0; over = -99; float second = -99;
			for (int k = 0; k < 6; k++) {
				float v = x * Sines[k] + z * Cosines[k] - Out(k, h);
				if (v > over) { second = over; next = best; over = v; best = k; } else if (v > second) { second = v; next = k; }
			}
			gap = over - second;
			return best;
		}
		// above 0: broken off here. The break rises to the back left, so that the dark core shows in front
		float Broken(float x, float h, float z) {
			return h - breaks + z * 0.75f + x * 0.45f - 1.6f * Zig(x * 0.19f + z * 0.07f + 0.3f) - 1.1f * Zig(z * 0.23f - x * 0.05f);
		}

		// Leaning crystals are stacks of level slices, each pushed a little further: cheap, and the edges stay clean.
		float sy = Sculptor.Sin(c.Yaw), cy = Sculptor.Cos(c.Yaw), sx = Sculptor.Sin(c.Roll) / Sculptor.Cos(c.Roll), sz = Sculptor.Sin(c.Pitch) / Sculptor.Cos(c.Pitch);
		bool leans = c.Roll != 0 || c.Pitch != 0;
		float tx = c.Lies ? c.Length / 2 * sy : sx * c.Length / 2, ty = c.Lies ? 0 : c.Length / 2, tz = c.Lies ? c.Length / 2 * cy : sz * c.Length / 2, // half way to the tip
			mx = c.X + tx, my = c.Y + ty, mz = c.Z + tz, margin = c.Half * 1.2f;
		void Local(ref float x, ref float y, ref float z) {
			x += tx; y += ty; z += tz;
			if (c.Lies) { // along the floor
				float along = x * sy + z * cy, across = x * cy - z * sy;
				x = across; z = y; y = (float)Math.Floor(along) + 0.5f;
				return;
			}
			if (!leans) { if (y > shoulder) { y = (float)Math.Floor(y) + 0.5f; z = (float)Math.Floor(z) + 0.5f; } return; }
			y = ((float)Math.Floor(y / Slice) + 0.5f) * Slice;
			x -= (float)Math.Round(y * sx * 2) / 2; z -= (float)Math.Round(y * sz * 2) / 2;
			x = (float)Math.Floor(x - c.X % 0.5f) + 0.5f; // facets in whole pixels: half the triangles
			float a = cy * x - sy * z; z = sy * x + cy * z; x = a;
		}

		s.Fill(mx, my, mz, Math.Abs(tx) + margin, Math.Abs(ty) + margin, Math.Abs(tz) + margin, (x, h, z) => {
			Local(ref x, ref h, ref z);
			if (h < 0 || h > c.Length || c.To > 0 && (h < c.From || h >= c.To)) return false;
			Facet(x, h, z, out _, out float over, out _);
			return over <= 0 && (breaks <= 0 || Broken(x, h, z) <= 0);
		}, (x, h, z) => {
			Local(ref x, ref h, ref z);
			float t = h / c.Length;
			int k = Facet(x, h, z, out int next, out float over, out float gap);
			if (breaks > 0 && over < -0.7f && Broken(x, h, z) > -0.9f) return core;
			if (Cracked(x, h, z, c, stage)) return k == 5 ? white : pale;
			if (gap < 0.45f && !leans) { // the ridges
				int r = k + next;
				if (r == 9 && k != 3 && next != 3) return pale;     // far left
				if (r == 3 && k != 0 && next != 0) return edge;     // far right
				if (r == 5 && (k == 3 || next == 3)) return pale;   // behind
			}
			if (leans || c.Lies) t = 0.4f; // only the spire is shaded from top to foot
			switch (k) {
				case 5: return t > 0.29f ? light : t > 0.12f ? clear : deep;
				case 0: return t > 0.55f ? clear : t > 0.28f ? blue : t > 0.12f ? deep : foot;
				case 1: return t > 0.25f ? dark : edge;
				case 2: return t > 0.5f ? blue : t > 0.15f ? deep : foot;
				case 3: return t > 0.29f ? dark : edge;
				default: return t > 0.5f ? clear : t > 0.2f ? blue : foot;
			}
		});
	}

	static readonly float[] Sines = { 0, 0.866f, 0.866f, 0, -0.866f, -0.866f }, Cosines = { 1, 0.5f, -0.5f, -1, -0.5f, 0.5f };

	/// Cracks are jagged planes through the crystal, so they run on round its edges. Each has a stretch of height and climbs with the damage.
	static bool Cracked(float x, float h, float z, Shape c, int stage) {
		if (stage == 0 || c.Cracks == 0) return false;
		float top = (stage == 1 ? 0.33f : stage == 2 ? 0.6f : 0.93f) * c.Length, q = c.Half;
		if (h > top) return false;
		// one that winds up the spire
		if (c.Length > 30 && Math.Abs(x * 0.8f + z * 0.6f - q * 0.45f * Zig(h / (q * 3.2f) + 0.1f)) < 0.36f) return true;
		// and branches across
		for (int i = 0; i <= c.Cracks; i++) {
			float at = c.Length * (0.12f + i * (c.Length > 30 ? 0.2f : 0.3f)), side = (i & 1) == 0 ? 1 : -1;
			if (at > top) break;
			if (side * (x * 0.6f - z * 0.8f) > -q * 0.4f && Math.Abs(h - at - side * (x - z) * 0.7f - 0.6f * Zig((x + z) * 0.3f)) < (c.Length > 30 ? 0.42f : 0.55f)) return true;
		}
		return false;
	}
}
}
