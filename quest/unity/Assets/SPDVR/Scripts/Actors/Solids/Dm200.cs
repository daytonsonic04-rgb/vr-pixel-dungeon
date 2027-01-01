// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid dm200 = new Dm200Body();
	static readonly Moves dm200Moves = new Dm200Moves(), dm201Moves = new Dm201Moves();

	static partial void Sheet_dm200(string key, int fx, int fy, ref CharLook l) {
		if (key != "dm200") return;
		Give(ref l, dm200);
		if (fx / 21 < 9) { l.Moves = fy / 18 == 1 ? dm201Moves : dm200Moves; l.RestX = 0; } // 9-11: breaking down, frame by frame
	}
}

/// DM-200 and the one of the vault (rows 0 and 2). Original (DM200Sprite):
/// Idle 0 1 at 10 fps: hull and arm together jump up and down by one pixel, ten times a second: an engine that rattles; tracks and eyes are still.
/// Attack 4 5 6 at 15 fps, the blow lands after 0.2 s: the near arm (from 45 degrees, as in the film: armR) is rammed straight forwards, 2, 5 and 8 pixels, past the front;
/// nothing is swung, the hull stays. One blow, one arm. Only in the next cell.
/// Zap 7 8 8 7 at 15 fps, 0.27 s, the gas leaves at once: the arm is pulled back by a pixel, the slot below the eyes turns black, then the hull rises by a pixel and the slot
/// gapes two pixels high, and it closes again. Only from afar: a trail of green toxic gas all the way to the enemy.
sealed class Dm200Moves : Moves {
	public Dm200Moves() { Idle = new Dm200Idle(); Attack = new Dm200Attack(); Zap = new Dm200Zap(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Attack ? Attack : base.For(a, column, far); // it vents only with zap
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() { yield return ("idle", Idle); yield return ("attack", Attack); yield return ("zap", Zap); }
}

/// DM-201 (row 1), which is bolted down and never rolls. Original (DM201Sprite):
/// Idle 12 13 at only 2 fps: hull and arm heave up by one pixel for half a second and sink for half a second: slow, heavy breathing. "Run" is the same.
/// Attack 16 17 18 at 15 fps, the blow lands after 0.2 s: the same ram with the near arm as DM-200, from a base that does not give.
/// Zap 19 20 20 19 at 15 fps: the same arm back, slot open, hull up; but it is ONE shot of rust-coloured corrosive gas that bursts at the enemy, fired when it is hurt from afar.
sealed class Dm201Moves : Moves {
	public Dm201Moves() { Idle = new Dm201Idle(); Attack = new Dm201Attack(); Zap = new Dm201Zap(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Run ? Idle : a == Act.Attack ? Attack : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() { yield return ("idle", Idle); yield return ("attack", Attack); yield return ("zap", Zap); }
}

/// The smaller sibling of DM-300: a domed square body, light plates all round and a grey front with two eyes, a louvred
/// vent low in front, and a thick piston with a blunt ram on either side. The original shows it from the corner, like DM-300.
/// Rows: 0 DM-200 on tracks, 1 DM-201, darker and bolted down on a steel plinth, 2 the one of the vault with green eyes.
/// Frames: 0 1 idle, 2 3 rolling, 4-6 ramming, 7 8 venting gas, 9-11 breaking down.
///
/// Parts. R is at +x. The L parts are built mirrored: the same numbers give the mirrored movement (yaw > 0 turns either arm's front outwards, X > 0 moves either outwards).
/// body            the whole machine; also what stands still: the chassis between the tracks or DM-201's plinth, and a turret ring on which the hull sits (seen when it lifts or leans)
/// trackR trackL   only rows 0 and 2: the tracks; pivot in the middle of each, 2.5 px above the floor
/// bolt0 .. bolt3  only row 1: the bolts in the corners of the plinth (0 1 behind, 2 3 in front; 0 2 left, 1 3 right); they have a shank and can jump up to 1 px
/// hull            the domed body with front and eyes, and all that follows; pivot low in the middle, where it sits on the ring
///   hatch         the grey square lid on the roof, hinged behind: NEGATIVE pitch opens it, over a black shaft
///   tank          the gas tank across the back: may swell (Size) and tremble
///   slat0 .. slat3 the louvres of the vent, from below: Size(1, 0.3, 0.5) makes them thin: the vent stands open, black between hairlines; pitch only rattles them (tipped far they CLOSE it)
///   lidR lidL     hidden: shutters over the eyes, hanging from the upper edge: Show = 1 and Size(1, 0.05 .. 1, 1) closes them
///   browR browL   only row 1: the heavy brows; roll > 0 pulls the inner end up, < 0 down (angrier)
///   steam0 steam1 hidden: clouds of steam in the shaft below the hatch
///   armR armL     the shoulder joint and all of the arm; pivot in the side of the hull. Pitch swings the whole piston up (-) and down (+)
///     pistonR ..L   the thick cylinder; Z slides it on the joint, from -2 to 4
///       puffR ..L     hidden: exhaust behind the cylinder
///       sleeveR ..L   inside the cylinder; Z 0 to 4 lets it come out
///         ramR ..L      rod and blunt ram; Z 0 to 4.5 drives it out of the sleeve, -0.25 is its stop. So an arm can reach 12 px further than at rest
/// gas0 .. gas5    hidden, in "body": clouds in the mouth of the vent, fly with Move, grow with Size; green on rows 0 and 2, rust and grey on row 1
sealed class Dm200Body : Solid {
	//                                0  1     2     3  4     5     6   7   8      9     10    11
	static readonly float[] Rise =  { 0, 0.5f, 0.5f, 0, 0,    0,    0,  0,  0.5f, -1,    -2,   -3 };
	static readonly float[] Bow =   { 0, 0,    0,    0, 2,    3,    4, -2, -4,     3,     6,   10 };
	static readonly float[] Right = { 0, 0,    0,    0, 2,    4.5f, 7, -1, -1.5f,  0,     0,    0 }; // how far the pistons are out
	static readonly float[] Left =  { 0, 0,    0,    0, -1,  -1.5f, -2, -1, -1.5f, 0,     0,    0 };
	static readonly float[] Droop = { 0, 0,    0,    0, 0,    0,    0,  0, -4,     6,    14,   20 };

	const float Bottom = 4.5f, Top = 17, Shoulder = 10.5f;
	/// Half the width of the body at a height: upright below, a dome above.
	static float Half(float y) {
		float t = Math.Max(0, (y - Shoulder) / (Top - Shoulder));
		return 3.6f + 3.1f * (float)Math.Sqrt(Math.Max(0, 1 - t * t));
	}

	public override void Build(Sculptor s) {
		int f = Math.Min(s.Column, 11);
		bool fixedDown = s.Row == 1;
		Ink grey = s.At(13, 3), dark = s.At(17, 4), black = s.At(12, 7), band = s.At(15, 9), steel = s.At(3, 9);

		if (fixedDown) Plinth(s, dark); else Tracks(s, f == 2 ? 1 : 0, grey, dark);
		s.Drum(0, 5.5f, 0, 2, 5, 5, black); // the turret ring, inside the hull at rest

		s.Push();
		s.Move(0, Rise[f] + Bottom, 0); s.Turn(0, Bow[f]);
		s.Bone("hull"); s.Move(0, -Bottom, 0);
		Body(s, grey, dark, steel);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			Piston(s, side > 0 ? "R" : "L", side > 0 ? Right[f] : Left[f], Droop[f], dark, black, steel);
			s.Pop();
		}
		Hatch(s, grey, dark, black);
		Front(s, f, grey, dark, black, band);
		// hidden ones last: every part is drawn a hair larger than those before it
		for (int i = 0; i < 2; i++) {
			s.Push(); s.Move(i == 0 ? -0.6f : 0.7f, 15.75f, i == 0 ? 0.4f : -0.5f); s.Bone("steam" + i, true);
			Cloud(s, i + 6, 1.25f, s.At(5, 3), s.At(3, 8));
			s.End(); s.Pop();
		}
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); if (side < 0) s.Mirror();
			s.Move(2.9f, 13, 6.75f); s.Bone(side > 0 ? "lidR" : "lidL", true); s.Box(0, -0.95f, 0, 3.5f, 1.9f, 1, grey); s.End(); s.Pop();
		}
		s.End();
		s.Pop();
		Gas(s);
	}

	/// The lid on the roof, a shaft under it.
	static void Hatch(Sculptor s, Ink grey, Ink dark, Ink black) {
		s.Box(0, 15.5f, 0, 5, 3, 5, black); // never seen with the lid down
		s.Carving = true; s.Box(0, 16, 0, 4, 2, 4, black); s.Carving = false;
		s.Push(); s.Move(0, 17, -2.5f); s.Bone("hatch"); s.Move(0, -17, 2.5f);
		s.Box(0, 16.75f, 0, 5, 0.5f, 5, (x, y, z) => Math.Max(Math.Abs(x), Math.Abs(z)) < 2 ? grey : dark);
		s.Box(0, 16.25f, 0, 4, 0.5f, 4, dark);
		s.End(); s.Pop();
	}

	/// What comes out of the vent.
	static void Gas(Sculptor s) {
		// the sheet has no gas: toxic takes the green of a dimmed eye of the vault's one and pale paint, corrosive light steel and sand
		Ink a = s.Row == 1 ? s.At(3, 8) : new Ink(222, 43), b = s.Row == 1 ? s.At(4, 4) : s.At(5, 3);
		for (int i = 0; i < 6; i++) {
			s.Push(); s.Move(i % 3 * 1.5f - 1.5f, 7.25f + i % 2, 5.5f); s.Bone("gas" + i, true);
			Cloud(s, i, 1.5f + i % 3 * 0.25f, a, b);
			s.End(); s.Pop();
		}
	}

	/// A lumpy cloud round the current place, each a little different.
	static void Cloud(Sculptor s, int which, float r, Ink a, Ink b) {
		s.Ball(0, 0, 0, r, r, r, a);
		for (int i = 0; i < 2; i++) {
			float turn = which * 67 + i * 150, k = r * (0.55f + 0.1f * i);
			s.Ball(Sculptor.Cos(turn) * r * 0.8f, (i - 0.5f) * r, Sculptor.Sin(turn) * r * 0.8f, k, k, k, i == 0 ? b : a);
		}
	}

	static void Tracks(Sculptor s, int roll, Ink grey, Ink dark) {
		Ink tread = s.At(12, 14), rib = s.At(13, 15), hole = s.At(2, 15), hub = s.At(5, 16), tan = s.At(1, 16);
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 5, 2.5f, 0); s.Bone(side > 0 ? "trackR" : "trackL");
			s.Box(0, 0, 0, 4.5f, 5, 15, (x, y, z) => {
				if (Math.Abs(x) > 1.7f) { // the side: a plate with two wheels, as in the original
					float n = Math.Abs(z) - 4.25f, r = n * n + y * y;
					if (Math.Abs(y) > 1.7f || Math.Abs(z) > 6.5f) return dark;
					return r < 0.5f ? hub : r < 2.3f ? hole : y < -1 && Math.Abs(z) > 5 ? tan : Math.Abs(z) < 1.5f && Math.Abs(y) < 0.6f ? hub : grey;
				}
				float along = Math.Abs(y) > 2 ? z : y;
				return ((int)Math.Floor(along / 1.5f + 40) + roll & 1) == 0 ? rib : tread;
			}, 2);
			s.End(); s.Pop();
		}
		s.Box(0, 3.25f, 0, 6, 3.5f, 11, dark);
	}

	static void Plinth(Sculptor s, Ink dark) {
		Ink side = s.At(1, 14), light = s.At(0, 14), tan = s.At(1, 13), hole = s.At(2, 15), rust = s.At(1, 17), front = s.At(12, 13), deep = s.At(13, 13);
		s.Box(0, 0.75f, 0, 18, 1.5f, 18, (x, y, z) => z > 8 ? deep : Math.Abs(x + z * 0.5f) % 6 < 2 ? rust : side, 0.7f);
		s.Box(0, 2.75f, 0, 16, 3.5f, 16, (x, y, z) => {
			if (y > 1.2f) return Math.Abs(x) > 7 || Math.Abs(z) > 7 ? z > 7 ? front : x * z > 20 ? tan : light : side;
			float along = Math.Abs(x) > Math.Abs(z) ? z : x, n = along - (float)Math.Round(along / 2.5f) * 2.5f;
			if (Math.Abs(n) < 0.55f && Math.Abs(y) < 0.55f && Math.Abs(along) < 6) return z > 7 ? rust : hole;
			return z > 7 ? front : y < -1.2f && along > 2 ? tan : side;
		}, 0.7f);
		for (int i = 0; i < 4; i++) { // the bolts that hold it down
			s.Push(); s.Move((i & 1) * 14 - 7, 4.75f, (i >> 1) * 14 - 7); s.Bone("bolt" + i);
			s.Drum(0, 0, 0, 1, 1, 1, dark); s.Drum(0, -1, 0, 1.5f, 0.6f, 0.6f, hole);
			s.End(); s.Pop();
		}
	}

	static void Body(Sculptor s, Ink grey, Ink dark, Ink steel) {
		Ink white = s.At(6, 2), pale = s.At(5, 3), edge = s.At(6, 1), sand = s.At(4, 4), rust = s.At(10, 1), worn = s.At(11, 2), shade = s.At(3, 6);
		const float Middle = (Bottom + Top) / 2, Tall = (Top - Bottom) / 2, Round = 2.2f;
		s.Fill(0, Middle, 0, 6.75f, Tall, 6.75f, (x, y, z) => {
			float h = Half(y + Middle) - Round, a = Math.Max(0, Math.Abs(x) - h), b = Math.Max(0, Math.Abs(z) - h);
			return a * a + b * b <= Round * Round;
		}, (x, y, z) => {
			y += Middle;
			float h = Half(y), n = Math.Max(Math.Abs(x), Math.Abs(z));
			if (z > h - 1.2f && y < 16.4f) return y > 15.4f ? x < -1 ? rust : worn : grey;
			if (y > 16.4f) return n < 2 ? grey : n < 2.6f ? dark : edge;
			if (y < 5.1f) return dark;
			if (Math.Abs(y - 10.75f) < 0.3f) return shade; // a seam all round
			if (y > 14.4f) return pale;
			float along = Math.Abs(x) > Math.Abs(z) ? z * Math.Sign(x) : x; // worn patches, placed by hand
			if (y > 12.4f && y < 13.5f && along > -4 && along < 0.1f || y > 11.4f && y < 12.5f && along > -4 && along < -1.9f) return sand;
			if (y < 7 && along > 2.9f) return sand;
			return white;
		});
		// behind: the gas tank lies across, over a hatch with slits
		s.Push(); s.Move(0, 12, -6.4f); s.Bone("tank");
		s.Limb(-3, 0, 0, 3, 0, 0, 1.9f, 1.9f, (x, y, z) => z < 0 || z > 6 ? rust : Math.Abs(z - 3) < 0.5f ? dark : steel);
		s.End(); s.Pop();
		s.Box(0, 7.5f, -6.75f, 8, 4, 1, dark);
		for (int i = 0; i < 3; i++) s.Box(0, 6.25f + i, -7.25f, 7, 0.5f, 0.5f, steel);
		for (int side = -1; side <= 1; side += 2) s.Limb(side * 4.7f, 11.5f, -6.3f, side * 4.7f, 7.5f, -6.5f, 0.8f, 0.8f, worn);
	}

	static void Front(Sculptor s, int f, Ink grey, Ink dark, Ink black, Ink band) {
		Ink eye = f < 9 ? s.At(12, 5) : s.Here(12, f == 9 ? 6 : 7), worn = s.At(11, 2);
		for (int side = -1; side <= 1; side += 2) {
			s.Push();
			if (side < 0) s.Mirror();
			s.Box(2.9f, 12.25f, 5.75f, 4.5f, 2.5f, 2, dark);
			s.Box(2.9f, 12.1f, 6.5f, 3, 1.5f, 1, eye);
			if (s.Row == 1) { s.Move(3, 13.6f, 6.2f); s.Turn(0, 0, -10); s.Bone(side > 0 ? "browR" : "browL"); s.Box(0, 0, 0, 5, 1, 2.5f, band); s.End(); } // only DM-201 has brows
			s.Pop();
		}
		// the vent: slats across in a square frame; while it blows gas it is dark between and on the slats, never an open mouth
		s.Box(0, 7.75f, 6.75f, 7, 5, 1, dark);
		s.Box(0, 7.75f, 7.25f, 6, 4, 0.5f, black);
		for (int i = 0; i < 4; i++) { s.Push(); s.Move(0, 6.25f + i, 7.5f); s.Bone("slat" + i); s.Box(0, 0, 0, 6, 0.5f, 1, f == 7 ? band : f == 8 ? dark : grey); s.End(); s.Pop(); }
		for (int side = -1; side <= 1; side += 2) { s.Box(side * 4.9f, 9.5f, 6.75f, 1, 1, 1, dark); s.Box(side * 4.9f, 6.25f, 6.75f, 1, 1, 1, worn); }
	}

	/// The one at +x. out: how far it is driven forwards, half by the cylinder, half by the ram in it.
	static void Piston(Sculptor s, string side, float reach, float droop, Ink dark, Ink black, Ink steel) {
		Ink light = s.At(3, 8), rust = s.At(1, 8), brown = s.At(4, 11), head = s.At(10, 9), rim = s.At(11, 9), spot = s.At(5, 10);
		float ram = Math.Max(0, reach) * 0.5f, slide = reach - ram;
		s.Move(6, 9.5f, 0); s.Bone("arm" + side); s.Move(-6, -9.5f, 0);
		s.Limb(6, 9.5f, 0, 7.5f, 9.5f, 0, 2.2f, 2.2f, dark); // the joint
		s.Push();
		s.Move(9, 9, 0); s.Turn(0, droop); s.Move(0, 0, slide); s.Bone("piston" + side);
		const float R = 2.9f;
		s.Limb(0, 0, -3.2f, 0, 0, 2.5f, R, R, (x, y, z) => z > 5.7f ? Ink.None : z < -1.7f ? rust : z > 4.6f ? brown : z > 1 && z < 2 && y < -0.5f ? spot : y > 1.4f ? light : steel);
		s.Push(); s.Move(0, 0.5f, -4); s.Bone("puff" + side, true); Cloud(s, 8, 1.25f, s.At(5, 3), light); s.End(); s.Pop();
		s.Bone("sleeve" + side);
		s.Limb(0, 0, -2, 0, 0, 2, 2.1f, 2.1f, (x, y, z) => z > 4.25f ? Ink.None : z > 3.2f ? brown : steel); // inside the cylinder until it is driven out
		s.Bone("ram" + side);
		s.Limb(0, 0, -2.5f, 0, 0, 3.5f + ram, 1.5f, 1.5f, light);
		s.Push();
		s.Move(0, 0, 4.5f + ram); s.Turn(0, 90); // the ram: a blunt drum, its axis forwards
		s.Drum(0, 0, 0, 3.5f, 2.9f, 2.9f, (x, y, z) => y > 1.2f ? x * x + z * z < 2.2f ? black : x * x + z * z < 5.2f ? head : rim : y < -1.2f ? dark : head);
		s.Drum(0, 2, 0, 0.5f, 2.3f, 2.1f, (x, y, z) => x * x + z * z < 2.2f ? black : head);
		s.Pop();
		s.End(); s.End(); s.End();
		s.Pop();
		s.End();
	}
}
}
