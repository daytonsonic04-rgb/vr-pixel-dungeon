// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid pylon = new PylonBody();
	static readonly Moves pylonMoves = new PylonMoves(true), pylonOffMoves = new PylonMoves(false);

	static partial void Sheet_pylon(string key, int fx, int fy, ref CharLook l) {
		if (key != "pylon") return;
		Give(ref l, pylon);
		l.Stance = Stance.Fixed;
		if (fx < 20) { l.Moves = fx < 10 ? pylonOffMoves : pylonMoves; l.RestX = fx < 10 ? 0 : 10; } // blown up: lies still
	}
}

/// Original (PylonSprite): three still pictures and no movement at all. Frame 0, idle while DM-300 has not switched it on: a dark rod, nothing happens, it
/// cannot even be hurt. Frame 1, idle once it is on: the rod shines yellow from the foot up through the insulator. Frame 2: blown up.
/// What it does is all effects: once every turn (Pylon.act) the whole sprite flashes white for a twentieth of a second, and in the same moment two
/// lightnings leap from its middle to two neighbouring cells on opposite sides of it (three cells in the harder game), with sparks where they land. Each
/// turn the pair goes an eighth of a circle further round, so the pylon is like the hub of a slowly turning wheel. It does so whether or not anyone stands there.
/// It has no other attack, near or far. The sprite's own "attack" is a copy of the dark picture and is never played by the game.
sealed class PylonMoves : Moves {
	public PylonMoves(bool on) { if (on) { Idle = new PylonIdle(); Attack = new PylonAttack(); } else Idle = new PylonOff(); }
}

/// An electric pylon: an eight-sided iron foot, a collar that holds a thick glass rod, and a ceramic insulator of stacked plates on
/// top, through which the tip of the rod comes out. Frames: 0 off (dark rod), 1 active (shining rod), 2 blown up (a jagged stump).
/// Parts (frames 0 and 1; "body" is the iron foot, which never moves):
///   collar          the iron ring that holds the rod, pivot in its middle on top of the foot
///   strutFR BR BL FL   < collar: the four sloping struts, pivot at their upper end; negative pitch lifts the lower end off the foot, outwards
///   boltF R B L     the four bolts round the foot; +z is outwards for each
///   rod             the glass rod, pivot where it leaves the collar; all that follows moves with it. It goes on inside collar and crown
///   crown           < rod: the insulator's core, pivot at its lower edge
///   plateLow plateMid plateTop   < crown: its three plates, pivot in the middle of each: they can lift apart, wobble (pitch and roll), swell
///   tip             < crown: the end of the rod on top; 2 px more of it are inside, so it can rise by 2
/// Hidden, always in the colours of the shining rod, all with their pivot on the axis, so that yaw takes them round it:
///   glow            < rod: a sleeve of light round the rod, pivot at its foot: Size y for how far up it reaches
///   ring1 2 3       < rod: rings of light round the rod, just above the collar; move them up by 0..4.5 to climb to the crown
///   spark1 2        < rod: small zigzags that cling to the rod, low (in front) and high (behind)
///   spark3          < crown: one that leaps along the edges of the plates
///   spark4          one that creeps over the foot, collar to bolt
///   flare           < crown: a star of rays on the tip
///   arcR arcL arcF arcB   < crown: lightnings from the edge of the middle plate outwards, pivot at that edge, built along +z; negative pitch lifts them
///   arcR2 L2 F2 B2  < the arc of that side: its outer half, forked, 17 px from the axis at its end. Use opposite ones together
sealed class PylonBody : Solid {
	public override void Build(Sculptor s) {
		bool active = s.Column == 1, broken = s.Column >= 2;
		// the rod's colours are those of its own frame, 10 px further right for each
		int rod = active ? 10 : broken ? 20 : 0;
		Ink lit = s.At(rod + 3, 12), dim = s.At(rod + 5, 12);
		Ink iron = s.At(2, 15), dark = s.At(6, 15), black = s.At(9, 17), shine = s.At(3, 13), sheen = s.At(5, 13), neck = s.At(3, 14), neckDark = s.At(5, 14);

		// ---- foot: wide in the middle, drawn in below, sloping up to the collar
		Eight(s, 0, 1, 3.7f, 4.5f, (x, y, z) => black);
		Eight(s, 1, 3.5f, 5.2f, 5.2f, (x, y, z) => y < -0.7f ? Side(x, z) ? dark : black : Side(x, z) ? iron : dark);
		Eight(s, 3.5f, 5, 4.9f, 3.6f, (x, y, z) => Side(x, z) ? iron : dark);
		// ---- collar with a bright rim, four struts that slope down from it over the corners of the foot, and bolts between them
		s.Push(); s.Move(0, 5, 0); s.Bone("collar"); s.Move(0, -5, 0);
		Eight(s, 4, 5, 3, 3, (x, y, z) => neckDark); // within the foot
		Eight(s, 5, 7.5f, 3, 3, (x, y, z) => y > 0.7f ? Side(x, z) ? shine : sheen : Side(x, z) ? neck : neckDark);
		for (int i = 0; i < 4; i++) {
			s.Push();
			s.Turn(i * 90 + 45);
			s.Move(0, 6.3f, 2.9f); s.Bone(Struts[i]);
			s.Limb(0, 0, 0, 0, -3.5f, 1.9f, 0.8f, 0.9f, (x, y, z) => z < 1 ? shine : neck);
			s.End();
			s.Pop();
		}
		s.End(); s.Pop();
		for (int i = 0; i < 4; i++) {
			s.Push();
			s.Turn(i * 90);
			s.Move(0, 2.25f, 5); s.Bone(Bolts[i]);
			s.Box(0, 0, 0, 1, 1, 1, shine);
			s.Box(0, 0, -1.25f, 1, 1, 1.5f, sheen); // its shank, within the foot
			s.End();
			s.Pop();
		}

		// ---- rod
		Skin glass = (x, y, z) => x * z < 0 ? lit : dim;
		if (broken) {
			s.Fill(0, 9, 0, 2.1f, 2.5f, 2.1f, (x, y, z) => x * x + z * z <= 4.4f &&
				y + 9 < (x < -1 ? z > -0.5f ? 11 : 9 : x < 0 ? z > 0 ? 10 : 8.5f : x < 1 ? z > 0 ? 8.5f : 9.5f : z > 0 ? 10 : 8), glass);
			return;
		}
		Ink white = s.At(1, 2), grey = s.At(2, 3), light = s.At(13, 12), amber = s.At(15, 12);
		s.Push(); s.Move(0, 7.5f, 0); s.Bone("rod"); s.Move(0, -7.5f, 0);
		s.Drum(0, 11.25f, 0, 11.5f, 2.1f, 2.1f, glass); // visible from 7.5 to 14

		// light on the rod
		s.Push(); s.Move(0, 7.5f, 0); s.Bone("glow", true);
		s.Drum(0, 3.25f, 0, 6.5f, 2.6f, 2.6f, light);
		s.End(); s.Pop();
		for (int i = 0; i < 3; i++) {
			s.Push(); s.Move(0, 8.5f, 0); s.Bone(Rings[i], true);
			s.Drum(0, 0, 0, 1, 3.3f, 3.3f, (x, y, z) => x * x + z * z < 3 ? Ink.None : y > 0 ? white : light);
			s.End(); s.Pop();
		}
		s.Push(); s.Move(0, 9.5f, 0); s.Bone("spark1", true);
		Zigzag(s, 0.45f, white, light, -1.6f, -1.5f, 2.2f, -0.3f, 0.3f, 3.2f, 0.3f, -0.7f, 3, 1.8f, 1.4f, 2.2f);
		s.End(); s.Pop();
		s.Push(); s.Move(0, 12, 0); s.Turn(180); s.Bone("spark2", true);
		Zigzag(s, 0.45f, white, light, 1.5f, -1.8f, 2.2f, 0.2f, -0.2f, 3.3f, 0.6f, 0.4f, 3, -1.4f, 1.8f, 2.3f);
		s.End(); s.Pop();

		// ---- insulator: three plates on a narrower core
		s.Push(); s.Move(0, 14, 0); s.Bone("crown"); s.Move(0, -14, 0);
		s.Drum(0, 16.75f, 0, 4.5f, 3.1f, 3.1f, grey);
		Plate(s, "plateLow", 14.5f, 1, 4.1f, (x, y, z) => white);
		Plate(s, "plateMid", 16.5f, 1.5f, 5.1f, (x, y, z) => Math.Abs(y) < 0.3f && x * x + z * z > 16 ? grey : white);
		Plate(s, "plateTop", 18.75f, 1.5f, 4.1f, (x, y, z) => x * x + z * z < 7.5f ? grey : white);
		s.Push(); s.Move(0, 19.5f, 0); s.Bone("tip");
		s.Drum(0, -0.75f, 0, 2.5f, 1.6f, 1.6f, (x, y, z) => x * x + z * z < 1.3f ? lit : dim); // visible from 19.5 to 20
		s.End(); s.Pop();

		// light on the insulator
		s.Push(); s.Move(0, 16.5f, 0); s.Bone("spark3", true);
		Zigzag(s, 0.5f, white, light, -2.2f, 2.4f, 3.6f, -1.2f, 0.9f, 5.2f, 0.6f, 1.2f, 5.5f, 0.9f, -1.6f, 5.3f, 2, -2.2f, 3.6f);
		s.End(); s.Pop();
		s.Push(); s.Move(0, 20, 0); s.Bone("flare", true);
		s.Ball(0, 0.3f, 0, 1.7f, white);
		for (int i = 0; i < 6; i++) { float o = i * 60 + 15, up = i % 2 == 0 ? 2.8f : 1; s.Limb(0, 0.3f, 0, Sculptor.Sin(o) * 4.2f, 0.3f + up, Sculptor.Cos(o) * 4.2f, 0.9f, 0.3f, i % 2 == 0 ? light : amber); }
		s.Limb(0, 0.3f, 0, 0, 5, 0, 1, 0.3f, light);
		s.End(); s.Pop();
		for (int i = 0; i < 4; i++) {
			s.Push(); s.Turn(i * 90); s.Move(0, 16.5f, 4.8f); s.Bone(Arcs[i], true);
			Zigzag(s, 0.7f, white, light, 0, 0, 0, 1.3f, 1.4f, 2, -1.1f, -0.9f, 3.6f, 0.4f, 0.2f, 6);
			s.Move(0.4f, 0.2f, 6); s.Bone(Arcs2[i]);
			Zigzag(s, 0.6f, white, light, 0, 0, 0, -1.5f, -1.8f, 1.6f, 1, -2.6f, 3.2f, -0.4f, -5.6f, 6.2f);
			Zigzag(s, 0.45f, light, amber, -1.5f, -1.8f, 1.6f, -2.8f, -1.2f, 3.2f, -2.2f, -2.8f, 5);
			s.End(); s.End(); s.Pop();
		}
		s.End(); s.Pop();
		s.End(); s.Pop();

		s.Push(); s.Bone("spark4", true);
		Zigzag(s, 0.45f, white, light, 0.4f, 6.8f, 3, -1.2f, 5.6f, 4, 0.9f, 4.4f, 4.7f, -0.9f, 3.4f, 5.7f, 0, 2.3f, 5.6f);
		s.End(); s.Pop();
	}
	static readonly string[] Struts = { "strutFR", "strutBR", "strutBL", "strutFL" }, Bolts = { "boltF", "boltR", "boltB", "boltL" }, Rings = { "ring1", "ring2", "ring3" },
		Arcs = { "arcF", "arcR", "arcB", "arcL" }, Arcs2 = { "arcF2", "arcR2", "arcB2", "arcL2" };

	static void Plate(Sculptor s, string name, float y, float high, float r, Skin skin) {
		s.Push(); s.Move(0, y, 0); s.Bone(name); s.Drum(0, 0, 0, high, r, r, skin); s.End(); s.Pop();
	}

	/// A little lightning through these points (x, y, z, x, y, z...), its stretches in turn of one colour and the other.
	static void Zigzag(Sculptor s, float thick, Ink one, Ink other, params float[] p) {
		for (int i = 0; i + 5 < p.Length; i += 3) s.Limb(p[i], p[i + 1], p[i + 2], p[i + 3], p[i + 4], p[i + 5], thick, thick, i / 3 % 2 == 0 ? one : other);
	}

	/// An upright eight-sided block from y0 to y1, its flat sides this far out at the bottom and at the top.
	static void Eight(Sculptor s, float y0, float y1, float bottom, float top, Skin skin) {
		float h = y1 - y0, r = Math.Max(bottom, top);
		s.Fill(0, (y0 + y1) / 2, 0, r, h / 2, r, (x, y, z) => {
			float k = bottom + (top - bottom) * (y / h + 0.5f);
			x = Math.Abs(x); z = Math.Abs(z);
			return x <= k && z <= k && (x + z) * 0.7071f <= k;
		}, skin);
	}

	/// The light side of the iron, which is the left one from the front as well as from behind.
	static bool Side(float x, float z) => x * z < 0;
}
}
