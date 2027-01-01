// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid crystalWisp = new CrystalWispBody();
	static readonly Moves[] crystalWispMoves = { new CrystalWispMoves(0), new CrystalWispMoves(1), new CrystalWispMoves(2) };

	static partial void Sheet_crystal_wisp(string key, int fx, int fy, ref CharLook l) {
		if (key != "crystal_wisp") return;
		Give(ref l, crystalWisp);
		int f = CrystalWispBody.FrameOf(fx / 12, out int colour);
		if (f >= 9) l.Lift *= Math.Max(0, 11 - f) / 3f; // dead: down to the floor
		if (f < 6) { l.Moves = crystalWispMoves[colour]; l.RestX = colour * 13 * 12; }
	}
}

/// Original (CrystalWispSprite; the three colours do the same). It never turns round and has no limbs: a gem that carries a light.
/// Idle: one frame; the gem sinks by a pixel and rises again along |sin|, once in 3.14 s: it rolls softly through the bottom and turns
/// quickly at the top. A faint coloured halo (30 %) is always round it.
/// Attack 2 3 4 5 at 16 fps (0.25 s): a dim block of its own colour closes round the gem, then white light bursts out in a small disc,
/// in a large one, and begins to shrink; the gem itself stays where it is. The halo swells to full strength within 0.2 s and drops back at once.
/// From close by this burst is the blow, which lands at the end of the frames, 0.25 s. From afar (zap) it has the same frames, but
/// after 0.2 s a ray of light in its colour shoots from its middle to the enemy: another action, so another motion.
sealed class CrystalWispMoves : Moves {
	/// colour: 0 blue, 1 green, 2 red; only the original's frames beside the film depend on it.
	public CrystalWispMoves(int colour) { Idle = new CrystalWispIdle(colour); Attack = new CrystalWispAttack(colour); Zap = new CrystalWispZap(colour); }
}

/// A floating cut gem with eight facets, light and dark by turns, so that it shows the lit and the shaded half of the original from every side.
/// All colours are in one row, 13 frames each: blue, green, red. Frames: 0 idle, 1 dips while it flies, 2-5 flares up and shoots its light
/// forwards, 6 7 dying, 8-12 burnt out, falls to the floor and bounces once.
///
/// Moving parts (of frame 0, which is the one that moves). Everything turns and grows round the middle of the gem, 7.5 px up, unless said otherwise.
///   wisp            all of it: bobbing, lunging, recoil.
///   gem             the crystal without its light: spin (yaw), tumble, lean.
///   topRF topLF topRB topLB lowRF lowLF lowRB lowLB   its eight facets (upper/lower, right/left = +x/-x, front/back). Each has its own axes:
///                   z points straight out of the facet, so Move(0, 0, d) opens the gem like a flower and all eight together burst it.
///   glint1-4        hidden, a little star on the facet topLF topRF topRB topLB: a twinkle. Roll spins it. It goes with its facet.
///   core            the white light inside, unseen while the gem is closed, seen between the facets when they open; Size makes it swell.
///   aura            hidden, a see-through ball of its own deep colour round the gem (frame 2, the faint halo): the breathing glow, the gathering of light.
///   flare           the group of the burst, behind the gem, which stands half out of it (frames 3-5); it does not tumble with the gem.
///     halo          hidden, its see-through rim.   blaze  hidden, the white disc.
///     rayU rayR rayD rayL   hidden, its four spikes; own y runs along the spike: Size(1, k, 1) makes it longer. Roll of flare spins them.
///   beam            hidden, the ray of light, from the middle 11 px forwards; Size(1, 1, k) makes it shorter or longer, Size(k, k, 1) thicker.
///   flash           hidden, a white star 5 px in front of the middle, round its own middle: the close blow, or the muzzle of the beam.
///   spark1-6        hidden, motes of light, each 6-7.5 px from the middle on an orbit of its own tilt: yaw runs it round;
///                   Show below 1 draws it in towards the gem, so Show from 1 to 0 with yaw is light being sucked in, 0 to 1 is scattering.
sealed class CrystalWispBody : Solid {
	struct Pose {
		/// Height of the middle, px; forwards; lean to +x and forwards, degrees.
		public float Y, Z, Roll, Pitch;
		/// The light that gathers behind the gem: radius of the halo and of the white core, length of its four rays; how far the
		/// beam in front reaches from the middle of the gem. Px; 0: none.
		public float Halo, Core, Rays, Beam;
		public bool Dead;
	}

	static Pose PoseOf(int f) {
		var p = new Pose { Y = 7.5f };
		switch (f) {
			case 1: p.Y = 6.5f; p.Pitch = 12; break;
			case 2: p.Z = -1.5f; p.Pitch = -14; p.Halo = 4; break;
			case 3: p.Z = -0.5f; p.Pitch = -6; p.Halo = 4.9f; p.Core = 3.9f; p.Rays = 6; break;
			case 4: p.Z = 3; p.Pitch = 10; p.Halo = 5.7f; p.Core = 4.8f; p.Rays = 8; p.Beam = 11; break;
			case 5: p.Z = 1.5f; p.Pitch = 4; p.Halo = 5.7f; p.Core = 4.5f; p.Rays = 7.2f; p.Beam = 7; break;
			case 7: p.Roll = 8; break;
			case 8: p.Roll = 14; p.Dead = true; break;
			case 9: p.Y = 6.5f; p.Roll = 24; p.Dead = true; break;
			case 10: p.Y = 4.5f; p.Roll = 38; p.Dead = true; break;
			case 11: p.Y = 2.1f; p.Roll = 50; p.Dead = true; break; // lies on a facet
			case 12: p.Y = 3; p.Roll = 44; p.Dead = true; break;
		}
		return p;
	}

	/// The frame within its colour, and the colour (0-2). Cells behind the last frame count as idle.
	public static int FrameOf(int column, out int colour) {
		colour = Math.Min(2, column / 13);
		int f = column - colour * 13;
		return f > 12 ? 0 : f;
	}

	public override void Build(Sculptor s) {
		int f = FrameOf(s.Column, out int colour);
		var p = PoseOf(f);
		s.BaseX = colour * 13 * 12;
		int o = p.Dead ? 8 * 12 : 0;
		Ink light = s.At(o + 4, 5), mid = s.At(o + 6, 5), dark = s.At(o + 7, 7), white = s.At(3 * 12 + 4, 4), pale = s.At(3 * 12 + 4, 3),
			halo = Sculptor.Glass(p.Core > 0 ? s.At(3 * 12 + 3, 2) : s.At(2 * 12 + 3, 3));

		if (f == 0) { Parts(s, light, mid, dark, white, pale); return; }
		s.Move(0, p.Y, p.Z);
		// the light is behind the gem, which stands half out of it: a bright disc round the gem from the front, a comet from the side
		float back = p.Core > 0 ? 0.3f - p.Core * 0.7f : -2.5f;
		if (p.Halo > 0) s.Ball(0, 0, p.Core > 0 ? back - 1.8f : back, p.Halo, p.Halo, p.Halo * 0.7f, halo);
		if (p.Beam > 0) s.Limb(0, 0, 2, 0, 0, p.Beam - 1, 1.7f, 1, halo);
		if (p.Core > 0) {
			s.Ball(0, 0, back, p.Core, p.Core, p.Core * 0.7f, (x, y, z) => x * x + y * y > p.Core * p.Core * 0.75f ? pale : white);
			for (int a = 0; a < 4; a++)
				s.Limb(0, 0, back, Sculptor.Sin(90 * a) * p.Rays, Sculptor.Cos(90 * a) * p.Rays, back, 2.9f, 0.6f, (x, y, z) => z > p.Core * 0.9f ? pale : white);
		}
		if (p.Beam > 0) s.Limb(0, 0, 0, 0, 0, p.Beam, 1, 0.6f, (x, y, z) => z > p.Beam - 1.5f ? pale : white);
		s.Turn(0, p.Pitch, p.Roll);

		s.Fill(0, 0, 0, R, H, R, Inside, (x, y, z) => Facet(x, y, z, light, mid, dark));
	}

	const float R = 3.3f, H = 2.9f;
	static bool Inside(float x, float y, float z) => (Math.Abs(x) + Math.Abs(z)) / R + Math.Abs(y) / H <= 1.12f;
	static Ink Facet(float x, float y, float z, Ink light, Ink mid, Ink dark) {
		bool lit = x < 0 == z > 0;
		return y > -0.3f ? lit ? light : mid : lit ? mid : dark;
	}

	static readonly string[] facets = { "topLF", "topRF", "topRB", "topLB", "lowLF", "lowRF", "lowRB", "lowLB" }, glints = { "glint1", "glint2", "glint3", "glint4" },
		rays = { "rayU", "rayR", "rayD", "rayL" }, sparks = { "spark1", "spark2", "spark3", "spark4", "spark5", "spark6" };

	/// Frame 0 in parts, with the light of the other frames hidden in it.
	static void Parts(Sculptor s, Ink light, Ink mid, Ink dark, Ink white, Ink pale) {
		Ink rim = Sculptor.Glass(s.At(3 * 12 + 3, 2)), deep = Sculptor.Glass(s.At(2 * 12 + 3, 3));
		s.Move(0, 7.5f, 0);
		s.Bone("wisp");

		s.Bone("gem");
		for (int i = 0; i < 8; i++) {
			bool top = i < 4; int k = i & 3, sx = k == 1 || k == 2 ? 1 : -1, sz = k < 2 ? 1 : -1;
			float yaw = sx * (sz > 0 ? 45 : 135), pitch = top ? -38.8f : 38.8f, px = sx * 0.9f, py = top ? 0.8f : -0.8f, pz = sz * 0.9f;
			s.Push(); s.Move(px, py, pz); s.Turn(yaw, pitch);
			s.Bone(facets[i]);
			s.Push(); s.Turn(0, -pitch); s.Turn(-yaw); s.Move(-px, -py, -pz); // back to the axes of the gem
			s.Fill(0, 0, 0, R, H, R, (x, y, z) => x * sx > 0 && z * sz > 0 && y > -0.3f == top && Inside(x, y, z), (x, y, z) => Facet(x, y, z, light, mid, dark));
			s.Pop();
			if (top) {
				s.Move(0, 0, 1); s.Bone(glints[k], true);
				s.Limb(-1.3f, 0, 0, 1.3f, 0, 0, 0.35f, 0.35f, white); s.Limb(0, -1.3f, 0, 0, 1.3f, 0, 0.35f, 0.35f, white);
				s.End();
			}
			s.End(); s.Pop();
		}
		s.End();

		s.Bone("core"); s.Ball(0, 0, 0, 1.4f, white); s.End();
		s.Bone("aura", true); s.Ball(0, 0, 0, 4.9f, deep); s.End();

		const float c = 4.8f; // as in frame 4
		s.Push(); s.Move(0, 0, 0.3f - c * 0.7f);
		s.Bone("flare");
		s.Bone("halo", true); s.Ball(0, 0, -1.8f, 5.7f, 5.7f, 4, rim); s.End();
		s.Bone("blaze", true); s.Ball(0, 0, 0, c, c, c * 0.7f, (x, y, z) => x * x + y * y > c * c * 0.75f ? pale : white); s.End();
		for (int a = 0; a < 4; a++) {
			s.Push(); s.Turn(0, 0, 90 * a);
			s.Bone(rays[a], true); s.Limb(0, 3, 0, 0, 8, 0, 2, 0.6f, (x, y, z) => z > c * 0.9f - 3 ? pale : white); s.End();
			s.Pop();
		}
		s.End(); s.Pop();

		s.Bone("beam", true);
		s.Limb(0, 0, 2, 0, 0, 10, 1.7f, 1, rim); s.Limb(0, 0, 0, 0, 0, 11, 1, 0.6f, (x, y, z) => z > 9.5f ? pale : white);
		s.End();
		s.Push(); s.Move(0, 0, 5);
		s.Bone("flash", true);
		s.Ball(0, 0, 0, 1.8f, white);
		for (int a = 0; a < 4; a++) s.Limb(0, 0, 0, Sculptor.Sin(90 * a + 45) * 4, Sculptor.Cos(90 * a + 45) * 4, 0, 1.2f, 0.4f, (x, y, z) => z > 2.2f ? pale : white);
		s.End(); s.Pop();

		for (int i = 0; i < 6; i++) {
			s.Push(); s.Turn(i * 60, (i * 37 % 5 - 2) * 14, (i * 23 % 7 - 3) * 12);
			s.Bone(sparks[i], true); s.Ball(0, 0, 6 + i % 4 * 0.5f, i % 2 == 0 ? 0.9f : 0.7f, i % 3 == 0 ? white : pale); s.End();
			s.Pop();
		}
		s.End();
	}
}
}
