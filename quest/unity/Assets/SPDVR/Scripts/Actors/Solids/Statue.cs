// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid statue = new StatueBody();
	/// One for each armour, see StatueBody.First.
	static readonly Moves[] statueMoves = Array.ConvertAll(StatueBody.First, cell => (Moves)new StatueMoves(cell % StatueBody.Columns));

	static partial void Sheet_statue(string key, int fx, int fy, ref CharLook l) {
		if (key != "statue") return;
		Give(ref l, statue);
		int cell = fy / 15 * StatueBody.Columns + fx / 12, armour = StatueBody.Armour(cell);
		if (StatueBody.Dying(cell)) return;
		l.Moves = statueMoves[armour]; l.RestX = StatueBody.First[armour] % StatueBody.Columns * 12;
	}
}

/// Original (StatueSprite), alike in all six armours; the column numbers are counted from the first frame of the armour:
/// Idle 0 0 0 0 0 1 1 at 2 fps (3.5 s): stands like a stone for 2.5 s, one fist held out a little in front, the other at its side; then for
/// one second nothing but the eyes changes: they flash red. It does not breathe or look round.
/// Attack 8 9 10 at 12 fps, the blow lands after 0.25 s, eyes red all the time: 8 both arms spread wide, 9 the near fist (at -x: armL) goes up
/// beside the helmet while the other stays out, 10 the whole body swings round and a step forward and the fist comes down across the chest.
/// It fights with the blow of its random weapon, which the sprite does not show; with a spear or whip it strikes from two or more cells
/// away, with the same animation. No zap, no special act. The armoured ones only differ in their clothes.
/// Dying (11 to 15) stays frame by frame: it pales, cracks and, still standing, loses the top of its helmet.
sealed class StatueMoves : Moves {
	/// first: the column where the armour's frames begin. The motions are the same, only the frames shown beside the film differ
	/// (an armour that goes on in the next row shows its last frame of this row there).
	public StatueMoves(int first) {
		Idle = new StatueIdle(); Attack = new StatueAttack();
		foreach (var m in new[] { Idle, Attack }) for (int i = 0; i < m.Frames.Length; i++) m.Frames[i] = Math.Min(StatueBody.Columns - 1, first + m.Frames[i]);
	}
}

/// A warrior of pale stone under a smooth helmet, bare or in one of the five common armours. Its eyes flash red when it stirs.
/// The cells are counted through all rows, 21 in each: see StatueSprite.tierFrames.
/// Parts, the same in all armours (R is at +x, L at -x: the striking arm is L):
///   legR shinR footR, legL shinL footL: hip, knee, ankle;
///   torso: all above the hips, turns at the hips; in it
///     skirt: loincloth, tunic or mail below the belt, hangs from the waist: turn it against the torso's bow, or let it swing late;
///     padR padL: the shoulder plates of scale and plate armour (empty in the others): lift and turn them a part of the way with the arm;
///     armR foreR handR, armL foreL handL: shoulder, elbow, fist;
///     head: helmet and face, turns at the neck; in it eyeR eyeL (hidden): the eyes glowing red, Show 0..1 opens them over the grey ones.
sealed class StatueBody : HeroBody {
	internal const int Columns = 21;
	const int DieFirst = 11;
	internal static readonly int[] First = { 0, 21, 32, 43, 54, 65 };

	public StatueBody() {
		Legs = 4.2f; Torso = 4.7f; Arms = 4.6f; Chest = 3.4f; Waist = 2.9f; Hips = 2.9f; Deep = 2.2f; ArmThick = 1.3f; LegThick = 1.4f;
		HeadX = 3.1f; HeadY = 3.3f; HeadZ = 3; HeadUp = 3;
	}

	// ------------------------------------------------------------------ which frame

	static int Cell(Sculptor s) => s.Row * Columns + s.Column;
	internal static int Armour(int cell) { int t = First.Length - 1; while (cell < First[t]) t--; return t; }

	internal static bool Dying(int cell) => cell >= DieFirst && cell < First[1];

	protected override int Tier(Sculptor s) {
		int t = Armour(Cell(s));
		s.BaseX = First[t] % Columns * s.FrameW; s.BaseY = First[t] / Columns * s.FrameH;
		return t;
	}

	protected override void Choose(Sculptor s, out HeroAct act, out int step) {
		int cell = Cell(s), c = cell - First[Armour(cell)];
		act = HeroAct.Idle; step = 0;
		if (c < 2) step = c;
		else if (c < 8) { act = HeroAct.Run; step = c - 2; }
		else if (c < DieFirst) { act = HeroAct.Attack; step = c - 8; }
		else if (Dying(cell)) { act = HeroAct.Die; step = Math.Min(4, cell - DieFirst); } // cell 16 is a spare
	}

	// ------------------------------------------------------------------ stone

	protected override void Colours(HeroFrame h) {
		var s = h.S;
		h.SkinLight = s.At(6, 3); h.Skin = s.At(7, 6); h.SkinShade = s.At(5, 4); h.SkinDeep = s.At(5, 5); h.SkinDark = s.At(10, 4);
	}

	protected override HeroWear Wear(HeroFrame h) {
		var s = h.S; HeroWear w;
		if (h.Tier > 0) {
			w = Common(s, h.Tier);
			w.Belt = h.Tier == 2 ? s.At(4, 10) : h.Tier == 5 ? w.Light : Ink.None; // as in its pictures: no belts, a second bright band on the plate
			if (h.Tier == 4) { w.Buckle = Ink.None; w.Skirt = 1.7f; w.BootTop = 1.4f; }
		}
		else w = new HeroWear { Main = s.At(5, 11), Belt = s.At(5, 10), Buckle = s.At(7, 10), Skirt = 0.8f, SkirtInk = s.At(5, 11), SkirtShade = s.At(4, 11), Boot = s.At(3, 14), BootTop = 1.4f };
		if (w.Legs.Kind == 0) { w.Legs = s.At(8, 13); w.LegShade = s.At(3, 13); } // the legs are in the shade
		return w;
	}

	protected override Ink TorsoInk(HeroFrame h, float x, float y, float z) =>
		h.Wear.Cut == HeroCut.Bare && y > 0.5f && y < 1.5f ? h.Wear.Belt : base.TorsoInk(h, x, y, z);

	/// Grey, and red in the second frame of idle and while it strikes.
	protected override Ink Eye(HeroFrame h) => h.S.At(h.Act == HeroAct.Attack || h.Act == HeroAct.Idle && h.Step == 1 ? 18 : 6, 4);

	protected override void DrawHand(HeroFrame h, int side) {
		var light = h.SkinLight; if (h.Tier > 0) h.SkinLight = h.Skin; // next to cloth the hands are darker
		base.DrawHand(h, side); h.SkinLight = light;
	}

	/// As for the heroes, but skirt and shoulder plates are parts of their own.
	protected override void Dress(HeroFrame h) {
		var s = h.S; var w = h.Wear; Ink buckle = w.Buckle; float pads = w.Pauldron, skirt = w.Skirt;
		w.Buckle = Ink.None; w.Pauldron = 0;
		s.Push(); s.Move(0, 1, 0); s.Bone("skirt"); s.Move(0, -1, 0); base.Dress(h); s.End(); s.Pop();
		w.Buckle = buckle; w.Pauldron = pads; w.Skirt = 0;
		base.Dress(h);
		w.Skirt = skirt;
		if (pads <= 0) for (int side = -1; side <= 1; side += 2) { s.Bone(side > 0 ? "padR" : "padL"); s.End(); } // so that all armours have the same parts
	}

	protected override void Shoulder(HeroFrame h, int side) { h.S.Bone(side > 0 ? "padR" : "padL"); base.Shoulder(h, side); h.S.End(); }

	// ------------------------------------------------------------------ head

	protected override void DrawHead(HeroFrame h) =>
		h.S.Fill(0, HeadUp, 0, HeadX, HeadY, HeadZ, (x, y, z) => HeadSize(x, y, z) <= 1, (x, y, z) => h.Skin);

	/// The helmet's cross-section, the same all the way down: 1 at a wall of these half sizes.
	static bool Within(float x, float z, float wide, float deep) { x /= wide; z /= deep; return x * x * x * x + z * z * z * z <= 1; }

	/// What is seen through the openings of the helmet: the dark, and in it the eyes, half hidden behind the cheek plates. Before
	/// them the low bright brow and the straight nose plate. Nothing here is curved: the face has no expression.
	protected override void Face(HeroFrame h) {
		var s = h.S; float y = HeadUp; Ink dark = s.At(3, 4);
		s.Fill(0, y - 1.6f, 0, 3.5f, 1.8f, 3.3f, (a, b, c) => c > 0 && Within(a, c, 3.5f, 3.3f), (a, b, c) => b > 0.8f ? dark : h.SkinDeep);
		s.Name('e', Eye(h));
		s.Draw(SPDVR.Actors.Face.Front, "ee.....ee", -2.25f, y - 0.4f, 0.5f);
		for (int side = -1; side <= 1; side += 2) {
			s.Push(); s.Move(side * 1.75f, y - 0.5f, HeadZ + 0.1f); s.Bone(side > 0 ? "eyeR" : "eyeL", true);
			s.Box(0, 0, 0, 1.5f, 1, 1, s.At(18, 4)); s.End(); s.Pop();
		}
		s.Box(0, y + 0.85f, HeadZ + 0.3f, 5.9f, 1.5f, 1.8f, h.SkinLight);
		s.Box(0, y - 1.5f, HeadZ + 0.2f, 1.9f, 3.8f, 1.9f, h.Skin);
	}

	/// The helmet: a round dome on straight walls that end level at the jaw, light in front and dark behind, with a small dark knob
	/// on top. In front its cheek plates leave only a slit for the eyes and a narrow gap on both sides of the nose plate.
	protected override void Hair(HeroFrame h) {
		var s = h.S; Ink light = s.At(6, 2), side = s.At(4, 3), back = h.SkinDeep, rim = h.SkinDark, dark = s.At(3, 4);
		Ink Steel(float x, float y, float z) => y < -HeadY + 0.4f && z < -1 || z < -1 && Math.Abs(x) < 0.5f ? dark : z < -2.6f ? rim : z < -1 ? back : y > 1.6f ? light : side;
		Shell(h, 0.9f, (x, y, z) => y > (z < 0.9f || Math.Abs(x) > 2.9f ? 0 : 1.6f), Steel);
		float wide = HeadX + 0.9f, deep = HeadZ + 0.9f, tall = HeadY + 0.3f;
		s.Fill(0, HeadUp - tall / 2 + 0.1f, 0, wide, tall / 2, deep, (x, y, z) => {
			y += 0.1f - tall / 2; x = Math.Abs(x); // from the middle of the head, as in Steel
			if (!Within(x, z, wide, deep) || Within(x, z, wide - 0.9f, deep - 0.9f)) return false;
			return z < 0.9f || x > 3 || x > 1.5f && y < -0.9f;
		}, (x, y, z) => Steel(x, y - tall / 2 + 0.1f, z));
		s.Limb(0, HeadUp + HeadY + 0.9f, 0.3f, 0, HeadUp + HeadY + 0.5f, -1.5f, 0.9f, 0.9f, dark);
	}

	// ------------------------------------------------------------------ it crumbles

	protected override void Die(HeroFrame h) {
		var s = h.S; int i = h.Step;
		s.BaseX = Math.Min(DieFirst + i, DieFirst + 2) * s.FrameW; s.BaseY = 0; // it pales; the last two cells have holes
		Colours(h); h.Wear = Wear(h);
		var f = h.Body;
		f.LegLength = Legs; f.TorsoHeight = Torso; f.ArmLength = Arms; f.HipGap = Hips * 0.52f; f.ShoulderWidth = Chest + ArmThick * 0.55f;
		f.Torso = _ => {
			DrawTorso(h); Dress(h);
			s.Name('#', h.SkinDark);
			s.Draw(SPDVR.Actors.Face.Front, i == 0 ? "...#../..#.../..##../...#.." : "#..#...#/.#.#..#./.##..##./..#.#.../.##..#../#...#.#.", -2, Torso - 0.3f, 0.5f);
			s.Draw(SPDVR.Actors.Face.Back, i == 0 ? "..#.../..##../...#.." : "..#...#./..##.#../...##.../..#..#../.#....#.", -2, Torso - 0.6f, 0.5f);
		};
		f.Head = _ => {
			DrawHead(h); Face(h); Hair(h);
			if (i >= 3) Bite(s, i > 3, HeadUp + HeadY + 1.2f);
		};
		f.UpperArm = (_, side, l) => DrawArm(h, side, l, true);
		f.Forearm = (_, side, l) => DrawArm(h, side, l, false);
		f.Hand = (_, side) => DrawHand(h, side);
		f.Thigh = (_, side, l) => DrawLeg(h, side, l, true);
		f.Shin = (_, side, l) => DrawLeg(h, side, l, false);
		f.Foot = (_, side) => DrawFoot(h, side);
		f.LeftArm = new Figure.Arm(4, 10, 15); f.RightArm = new Figure.Arm(4, 10, 10);
		f.Build(s);
	}

	/// What has broken off the helmet: first its top at -x, then also at +x.
	static void Bite(Sculptor s, bool both, float top) {
		s.Carving = true;
		s.Fill(0, top, 0, 6, 7, 6, (x, y, z) => {
			float rough = ((int)Math.Floor(z / 1.5f) & 1) * 0.7f;
			return y > -(x < 0.3f ? 2.4f + rough : !both ? 0 : x < 2 ? 1 : 3.4f + rough);
		}, null);
		s.Carving = false;
	}
}
}
