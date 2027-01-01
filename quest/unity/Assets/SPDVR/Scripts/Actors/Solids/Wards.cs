// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid wardSigil = new WardSigil(), wardSentry = new WardSentry();

	static partial void Sheet_wards(string key, int fx, int fy, ref CharLook l) {
		if (key != "wards") return;
		if (fx < 38) { Give(ref l, wardSigil); l.Stance = Stance.Fixed; }
		else Give(ref l, wardSentry); // the user wants no motion of their own for any of them: crystals that shoot a beam of light
	}
}

/// Original (WardSprite): every tier has one picture for everything.
/// Wards (tier 1 to 3) lie on the floor quite still; with every shot they get darker, and after the last one they go out.
/// Sentries (tier 4 to 6) hang in the air and glide up and down by one pixel each way, one swing in 6.3 s, while their shadow shrinks and grows.
/// Zap, the only attack, near or far: in one instant the picture flashes white (0.05 s), two violet sparks rise from it and shrink (0.6 s), and a
/// ray of death stands between its middle and the victim for 0.5 s. The damage falls at once. There is no blow up close.
/// The ray itself is drawn by the game's effects, and so is all that moves here.

/// Wards of tier 1 to 3: four-pointed stars of light that lie on the floor, drawn with glowing ridges on a dark violet foot (the dark
/// pixels under every line of the original are its lower edge). 1: a diamond with four spikes, 2: a hollow star round a spark,
/// 3: a great star of four hollow petals that meet in the middle.
/// It lies square to the grid and does not turn to its victim: show a shot upwards and to all sides, never to the front.
/// Parts, the same in every tier (F front, R at +x, B back, L at -x):
///  foot                     the dark outline on the floor; stays there when the light rises, can swell
///  star                     all the light, round its middle: lift it off the foot, turn it with yaw
///   core                    its middle. 1: the diamond, 2: the spark, 3: the cross of veins
///   petalF R B L            the four points; hinged where they meet the middle, z points outwards: NEGATIVE pitch folds them up like a flower
///    tipF R B L             their outer ends, hinged in the same way: curl them further, or later (without a shape in tier 1, whose spikes are too short)
///  hidden: orb              a ball of light 3.5 px above the middle, where the shot gathers
///          shaft            a slender flame of light from the middle up, 17 px high: built twice as large as it is meant to be seen, for a fine point:
///                           Size(0.5f, y, 0.5f), y from 0 to 0.5
///          halo             a thin ring of light round the middle, 1.7 times as wide as the star: a wave that runs outwards with Size(f, 1, f), f from 0.3 to 1
///          mote1 2 3 4      sparks that rise (Move y) and shrink (Show), as the original's particles; they start between the points
sealed class WardSigil : Solid {
	// one side of a point from its tip to where it meets the next point, x and z in px; the tip part ends at the point number Tip
	static readonly float[] Side1 = { 0, 4, 0, 2.5f }, Side2 = { 0, 5, 1.1f, 3.8f, 1.1f, 2.6f, 1.8f, 1.8f }, Side3 = { 0, 7, 1.1f, 5.6f, 1.2f, 4.6f, 2, 3.5f, 2, 2 };
	static readonly float[] Ring = { 0, 2.5f, 2.5f, 0 };
	static readonly float[] Vein = { 2, 2, 0, 0 };
	static readonly string[] Petals = { "petalF", "petalR", "petalB", "petalL" }, Tips = { "tipF", "tipR", "tipB", "tipL" }, Motes = { "mote1", "mote2", "mote3", "mote4" };
	const float Height = 0.75f;

	public override void Build(Sculptor s) {
		s.BaseX = s.FrameX;
		int tier = s.FrameX < 10 ? 1 : s.FrameX < 22 ? 2 : 3, mid = s.FrameW / 2;
		Ink light = s.At(mid, 0), dark = s.At(mid, s.FrameH - 1);
		var side = tier == 1 ? Side1 : tier == 2 ? Side2 : Side3;
		int last = side.Length / 2 - 1, tip = tier - 1;

		// the kit draws every further part a hair larger, which shows on a body as flat as this: the foot first, then the points at the sides
		s.Bone("foot");
		Core(s, tier, true, dark);
		for (int q = 0; q < 4; q++) { s.Push(); s.Turn(q * 90); Sides(s, side, 0, last, true, dark); s.Pop(); }
		s.End();

		s.Push();
		s.Move(0, Height, 0);
		s.Bone("star");
		for (int n = 0; n < 4; n++) {
			int q = n == 0 ? 1 : n == 1 ? 3 : n == 2 ? 0 : 2;
			float root = side[last * 2 + 1], joint = side[tip * 2 + 1];
			s.Push();
			s.Turn(q * 90);
			s.Move(0, 0, root);
			s.Bone(Petals[q]);
			s.Push(); s.Move(0, -Height, -root); Sides(s, side, tip, last, false, light); s.Pop();
			if (tip > 0) {
				s.Move(0, 0, joint - root);
				s.Bone(Tips[q]);
				s.Move(0, -Height, -joint);
				Sides(s, side, 0, tip, false, light);
				s.End();
			}
			s.End();
			s.Pop();
		}
		if (tip == 0) foreach (var n in Tips) { s.Bone(n); s.End(); } // the spikes of tier 1 are too short to curl
		s.Bone("core");
		s.Move(0, -Height, 0);
		Core(s, tier, false, light);
		s.End();
		s.End();
		s.Pop();

		// ---- only there when a motion shows them
		float size = side[1];
		s.Push(); s.Move(0, 3.5f, 0); s.Bone("orb", true); s.Ball(0, 0, 0, 1.6f, light); s.End(); s.Pop();
		s.Push(); s.Move(0, 0.5f, 0); s.Bone("shaft", true); s.Drum(0, 8.5f, 0, 17, 1.9f, 0.3f, light); s.End(); s.Pop();
		s.Push(); s.Move(0, Height, 0); s.Bone("halo", true);
		float wave = size * 1.7f;
		s.Fill(0, 0, 0, wave + 0.4f, 0.3f, wave + 0.4f, (x, y, z) => Math.Abs((float)Math.Sqrt(x * x + z * z) - wave) <= 0.4f, (x, y, z) => light); s.End(); s.Pop();
		for (int q = 0; q < 4; q++) {
			float r = size * (0.3f + 0.05f * q);
			s.Push(); s.Move(Sculptor.Sin(40 + q * 90) * r, 1, Sculptor.Cos(40 + q * 90) * r); s.Bone(Motes[q], true); s.Ball(0, 0, 0, 0.75f, light); s.End(); s.Pop();
		}
	}

	static void Core(Sculptor s, int tier, bool foot, Ink ink) {
		if (tier == 2) { s.Ball(0, foot ? 0.2f : 0.7f, 0, foot ? 1.3f : 0.9f, foot ? 0.6f : 1, foot ? 1.3f : 0.9f, ink); return; }
		var p = tier == 1 ? Ring : Vein;
		for (int q = 0; q < 4; q++) { s.Push(); s.Turn(q * 90); Line(s, p[0], p[1], p[2], p[3], foot, ink); s.Pop(); }
	}

	/// Both sides of a point, between two places of its outline.
	static void Sides(Sculptor s, float[] p, int from, int to, bool foot, Ink ink) {
		for (int i = from * 2; i < to * 2; i += 2) for (int k = -1; k <= 1; k += 2) Line(s, k * p[i + 2], p[i + 3], k * p[i], p[i + 1], foot, ink);
	}

	static void Line(Sculptor s, float ax, float az, float bx, float bz, bool foot, Ink ink) {
		if (foot) { s.Push(); s.Size(1, 0.5f, 1); s.Limb(ax, 0, az, bx, 0, bz, 1.05f, 1.05f, ink); s.Pop(); }
		else s.Limb(ax, Height, az, bx, Height, bz, 0.6f, 0.6f, ink);
	}
}

public static partial class Solids {
	/// A level ring, 1 px thick, for the waves of light of wards and sentries.
	internal static void Halo(Sculptor s, float r, Ink ink) =>
		s.Fill(0, 0, 0, r + 0.5f, 0.5f, r + 0.5f, (x, y, z) => Math.Abs((float)Math.Sqrt(x * x + z * z) - r) <= 0.5f, (x, y, z) => ink);
}

/// Sentries of tier 4 to 6: "It resembles the gem at the tip of your wand of warding", a hanging crystal with four facets above its girdle
/// and four below. An edge points forwards, so every side shows a light and a dark facet as the original does.
/// It hangs in the air and turns to whom it shoots at. Parts, the same in every tier:
///  gem                          the whole crystal, round the middle of its girdle (8 px up): bob, spin (yaw; 180 looks the same again), tip, swell
///   top                         everything above the girdle: lift it off and the crystal parts in two
///    topFR BR BL FL            its four facets (front right, back right, back left, front left), solid wedges, bright inside; hinged at the
///                               girdle, z points outwards: POSITIVE pitch opens them like a bud, Move z pushes them straight out
///   low                         the same below the girdle
///    lowFR BR BL FL            NEGATIVE pitch opens these
///   thornF R B L                the corners that stick out at the girdle, z points outwards: Move z drives them out (up to about 2 px without a gap)
///   hidden: heart               a small bright crystal within; seen when the facets part or when it swells
///  hidden: halo                 a level ring of light round the girdle, a little wider than it: Size(f, 0.5f, f) makes it a wave
///          mote1 2 3 4          sparks beside the crystal that rise (Move y) and shrink (Show), as the original's particles
sealed class WardSentry : Solid {
	// height and half width of the outline from the upper tip down; at the girdle the corners stick out like thorns
	static readonly float[] Lesser = { 13, 0.5f, 9.2f, 2.4f, 8.5f, 3.8f, 7.8f, 2.4f, 4, 0.55f };
	static readonly float[] Normal = { 15, 0.5f, 12, 1.6f, 9.2f, 2.5f, 8.5f, 3.8f, 7.8f, 2.5f, 5.5f, 1.9f, 2, 0.55f };
	static readonly float[] Great = { 15, 0.5f, 9.2f, 3.4f, 8.5f, 4.8f, 7.8f, 3.4f, 2, 0.55f };
	static readonly string[] Upper = { "topFR", "topBR", "topBL", "topFL" }, Lower = { "lowFR", "lowBR", "lowBL", "lowFL" }, Thorns = { "thornF", "thornR", "thornB", "thornL" },
		Motes = { "mote1", "mote2", "mote3", "mote4" };
	const float Girdle = 8;

	public override void Build(Sculptor s) {
		s.BaseX = s.FrameX;
		int mid = s.FrameW / 2;
		Ink light = s.At(mid - 1, 0), middle = s.At(mid, 0), dark = s.At(mid, s.FrameH - 6);
		var p = s.FrameX < 45 ? Lesser : s.FrameX < 52 ? Normal : Great;
		float wide = 0;
		for (int i = 1; i < p.Length; i += 2) wide = Math.Max(wide, p[i]);
		float waist = wide - 1.4f; // without the thorns

		// the colour of the whole crystal at a point of the body; its inside, which shows when the facets part, is light
		Ink Skin(float x, float y, float z) {
			if (Math.Abs(x) + Math.Abs(z) < Math.Min(Width(p, y - 0.6f), Width(p, y + 0.6f)) - 0.8f) return light;
			bool lit = x < 0 == z > 0; // the facets take turns
			if (y > Girdle) return lit ? light : middle;
			// a small bright facet under the girdle, next to every edge
			if (y > Girdle - 1.3f && Math.Min(Math.Abs(x), Math.Abs(z)) < (y - Girdle + 1.3f) * 1.4f) return lit ? light : middle;
			return lit ? middle : dark;
		}
		// what is in the crystal and in this part of it; current: the middle of the floor, unturned
		void Cut(float from, float to, Func<float, float, bool> part) {
			float half = (to - from) / 2, y0 = from + half;
			s.Fill(0, y0, 0, wide, half, wide, (x, y, z) => Math.Abs(x) + Math.Abs(z) <= Width(p, y + y0) + 1e-3f && part(x, z), (x, y, z) => Skin(x, y + y0, z));
		}

		s.Push();
		s.Move(0, Girdle, 0);
		s.Bone("gem");
		for (int half = 0; half < 2; half++) {
			bool up = half == 0;
			s.Bone(up ? "top" : "low");
			for (int q = 0; q < 4; q++) {
				int sx = q < 2 ? 1 : -1, sz = q == 0 || q == 3 ? 1 : -1;
				float yaw = 45 + q * 90, hinge = waist * 0.7071f;
				s.Push();
				s.Turn(yaw); s.Move(0, 0, hinge);
				s.Bone(up ? Upper[q] : Lower[q]);
				s.Move(0, -Girdle, -hinge); s.Turn(-yaw);
				Cut(up ? Girdle : p[p.Length - 2], up ? p[0] : Girdle, (x, z) => x * sx > 0 && z * sz > 0);
				s.End();
				s.Pop();
			}
			s.End();
		}
		for (int q = 0; q < 4; q++) {
			int k = q;
			s.Push();
			s.Turn(q * 90); s.Move(0, 0.5f, waist - 1);
			s.Bone(Thorns[q]);
			s.Move(0, -Girdle - 0.5f, 1 - waist); s.Turn(-q * 90);
			Cut(Girdle - 0.5f, Girdle + 1.5f, (x, z) => (k == 0 ? z : k == 1 ? x : k == 2 ? -z : -x) is float o && o > waist - 1.5f && Math.Min(Math.Abs(x), Math.Abs(z)) < 1.1f);
			s.End();
			s.Pop();
		}
		s.Bone("heart", true);
		s.Fill(0, 0, 0, 1.6f, 2.8f, 1.6f, (x, y, z) => (Math.Abs(x) + Math.Abs(z)) / 1.6f + Math.Abs(y) / 2.8f <= 1, (x, y, z) => light);
		s.End();
		s.End();

		s.Bone("halo", true); Solids.Halo(s, wide + 1, light); s.End();
		for (int q = 0; q < 4; q++) {
			float r = waist + 0.8f;
			s.Push(); s.Move(Sculptor.Sin(40 + q * 90) * r, q % 2 * 1.5f - 1, Sculptor.Cos(40 + q * 90) * r); s.Bone(Motes[q], true); s.Ball(0, 0, 0, 0.75f, light); s.End(); s.Pop();
		}
		s.Pop();
	}

	static float Width(float[] p, float y) {
		for (int i = 0; i + 3 < p.Length; i += 2)
			if (y >= p[i + 2]) return p[i + 1] + (p[i + 3] - p[i + 1]) * (p[i] - y) / (p[i] - p[i + 2]);
		return p[p.Length - 1];
	}
}
}
