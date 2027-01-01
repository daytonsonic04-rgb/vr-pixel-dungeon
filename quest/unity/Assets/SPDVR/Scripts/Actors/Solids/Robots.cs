// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid dm300 = new Dm300();
	static readonly Moves dm300Moves = new Dm300Moves();

	static partial void Robots(string key, int fx, int fy, ref CharLook l) {
		if (key == "dm300") { Give(ref l, dm300); l.Scale = 1.35f; l.Front = 12; /* the boss towers over DM-200 */ l.Moves = dm300Moves; l.RestX = 0; }
	}
}

/// Original (DM300Sprite): idle 0 1 at 10 fps: the whole box rattles up and down by a pixel. Attack 3 4 5 at 15 fps (slam too): the near arm punches, then the other.
/// Zap 6 7 7 6 at 10 fps: it shakes and vents gas from the grille. Charge 0 10 at 4 fps: flashes red, like the idle.
sealed class Dm300Moves : Moves {
	public Dm300Moves() { Idle = new Dm300Idle(); Attack = new Dm300Attack(); Zap = new Dm300Zap(); }
	/// He strikes only who is next to him, and always with his arms, however far away that one looks.
	public override Motion For(Act a, int column, bool far) => a == Act.Attack ? Attack : a == Act.Other ? column % 10 >= 3 && column % 10 <= 5 ? Attack : Idle : base.For(a, column, far);
}

/// A boxy robot with rounded edges on two tracks, two eyes and a radiator grille in front and a drill arm on either side. The original shows it
/// from the corner: the light left part is a side with the arm, the grey right part the front.
/// Frames: 0 1 idle, 2 rolling, 3-5 punching, 6 7 spitting gas. The second row is the enraged one with red eyes.
sealed class Dm300 : Solid {
	public override void Build(Sculptor s) {
		int f = s.Column;
		float up = f == 1 ? 0.5f : 0;
		Ink grey = s.At(14, 2), dark = s.At(18, 2), light = s.At(5, 3), plate = s.At(8, 2), rust = s.At(4, 4), edge = s.At(6, 1), black = s.At(13, 16),
			tread = s.At(15, 17), rib = s.At(15, 18), hub = s.At(4, 18), steel = s.At(3, 9), shade = s.At(3, 11), bore = s.At(12, 10), groove = s.At(13, 10), cuff = s.At(1, 9);

		// ---- tracks
		for (int side = -1; side <= 1; side += 2) {
			int k = side, roll = f == 2 ? 1 : 0;
			s.Box(side * 5.5f, 2.75f, 0, 5, 5.5f, 17, (x, y, z) => {
				if (Math.Abs(x) > 2) { // the wheels
					float n = z - (float)Math.Round(z / 5) * 5, r = n * n + y * y;
					return Math.Abs(z) < 7.5f && r < 3.5f ? r < 0.6f ? dark : hub : Math.Abs(y) > 1.9f || Math.Abs(z) > 7.4f ? dark : black;
				}
				float along = Math.Abs(y) > 2 ? z : y;
				return ((int)Math.Floor(along / 1.5f + 40) + roll & 1) == 0 ? rib : tread;
			}, 2.5f);
		}
		s.Box(0, 3.5f, 0, 7, 4, 13, black);

		// ---- body
		s.Move(0, up, 0);
		s.Bone("hull");
		s.Box(0, 12.5f, 0, 16, 14, 15, (x, y, z) => {
			if (z > 5.5f) return y > 5.5f ? light : grey;
			if (y > 6) return Math.Max(Math.Abs(x), Math.Abs(z)) is float q && q > 2.5f && q < 3.5f ? dark : q < 3 ? grey : plate;
			if (y < -6) return dark;
			if (Math.Abs(y + 1) < 0.5f) return shade;                                                 // a seam all round
			if (z < -5.5f && Math.Abs(x) < 4 && y > 0.5f && y < 4.5f) return ((int)(y * 2) & 1) == 0 ? dark : steel; // vents behind
			int patch = (int)Math.Floor(z / 2 + 20) * 7 + (int)Math.Floor(y / 2 + 20) * 5 + (x > 0 ? 3 : 0);
			return patch % 11 == 0 ? rust : patch % 5 == 0 ? light : plate;
		}, 3.5f);
		s.Name('l', s.At(14, 6)); s.Name('d', dark); s.Name('g', grey); s.Name('A', tread); s.Name('#', black); s.Name('r', s.At(14, 11)); s.Name('k', rust);
		s.Draw(Face.Front, "dddddd..dddddd/dlllld..dlllld/dlllld..dlllld/.dddd....dddd.", -7, 16.5f);
		// a radiator grille let into the front: a frame and level slats, never a mouth (upright bars look like teeth); while it spits gas it is dark between the bars
		s.Carving = true; s.Box(0, 9.5f, 7.5f, 8, 4, 2, black); s.Carving = false;
		s.Box(0, 9.5f, 6.25f, 8, 4, 0.5f, f >= 6 ? black : dark);
		for (int i = 0; i < 4; i++) s.Box(0, 8.25f + i, 7, 8, 0.5f, 1, tread);
		s.Box(0, 11.75f, 7.25f, 9.5f, 0.5f, 1, dark); s.Box(0, 7.25f, 7.25f, 9.5f, 0.5f, 1, dark);
		s.Box(-4.5f, 9.5f, 7.25f, 0.5f, 4, 1, dark); s.Box(4.5f, 9.5f, 7.25f, 0.5f, 4, 1, dark);
		s.Draw(Face.Front, "d.d.d.d.d.d.d", -6.5f, 6.5f);
		// bolts
		for (int side = -1; side <= 1; side += 2) { s.Ball(side * 6.3f, 10.5f, 6.6f, 0.8f, dark); s.Ball(side * 5, 19, 3, 0.9f, dark); s.Ball(side * 5, 19, -3, 0.9f, dark); }

		// ---- arms: the right one (+x) strikes first, then the other
		for (int side = -1; side <= 1; side += 2) {
			float reach = f == 3 ? -2.5f : f == 4 ? side > 0 ? 8 : -3 : f == 5 ? side > 0 ? 1 : 8 : 0, inward = Math.Max(0, reach) * 0.6f;
			int spin = f + (reach > 0 ? 1 : 0);
			s.Push();
			if (side < 0) s.Mirror();
			float hx = 10.5f - inward, hy = 10 + Math.Max(0, reach) * 0.2f, hz = 7 + reach;
			s.Move(8.8f, 14, 0); s.Bone(side > 0 ? "armR" : "armL"); s.Move(-8.8f, -14, 0);
			s.Ball(8.8f, 14, 0, 3, steel);
			s.Ball(10.9f, 14, 0, 1.3f, cuff);
			s.Limb(9.5f, 13.5f, 0, 10.5f - inward * 0.3f, 10.5f, hz * 0.45f, 2.1f, 1.9f, shade);
			s.Limb(10.5f - inward * 0.3f, 10.5f, hz * 0.45f, hx, hy, hz, 2, 2.6f, steel);
			s.Limb(hx, hy, hz - 0.5f, hx, hy, hz + 0.5f, 3, 3, cuff);
			s.Push();
			s.Move(hx, hy, hz + 1);
			s.Bone(side > 0 ? "drillR" : "drillL");
			s.Limb(0, 0, 0, 0, 0, 6.5f, 3, 0.4f, (x, y, z) => {
				double turn = Math.Atan2(y, x) / (2 * Math.PI) + z * 0.22 + spin * 0.5;
				return turn - Math.Floor(turn) < 0.5 ? bore : groove;
			});
			s.End();
			s.Pop();
			s.End();
			s.Pop();
		}
		s.End();
	}
}
}
