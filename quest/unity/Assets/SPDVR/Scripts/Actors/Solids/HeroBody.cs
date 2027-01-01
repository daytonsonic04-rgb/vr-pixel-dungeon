// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public enum HeroAct : byte { Idle, Run, Die, Attack, Operate, Fly, Read }

/// How the armour over the chest is made.
public enum HeroCut : byte { Bare, Cloth, Leather, Mail, Scale, Plate }

/// One set of clothes, as data. What stays at its default is not worn: there is skin.
public sealed class HeroWear {
	public HeroCut Cut;
	/// The chest, from the lightest to the darkest.
	public Ink Light, Main, Mid, Shade, Dark;
	public Ink Collar, Belt, Buckle;
	/// How much of the arm the sleeve covers, 0 to 1 (0.5 = to the elbow), and the last px of it.
	public float Sleeve;
	public Ink SleeveInk, SleeveShade, Cuff, Glove;
	/// Trousers.
	public Ink Legs, LegShade;
	/// px below the hips.
	public float Skirt;
	public Ink SkirtInk, SkirtShade;
	/// BootTop: how far the boots reach up, in px from the sole.
	public Ink Boot, BootShade;
	public float BootTop = 1.6f;
	/// Radius of the shoulder plates.
	public float Pauldron;
	public Ink PauldronInk, PauldronEdge;
	/// A cape down the back, px below the hips (0 with an Ink: to the hips).
	public Ink Cape, CapeShade;
	public float CapeLength = 2;
}

/// Everything one frame is built with.
public sealed class HeroFrame {
	public Sculptor S;
	public HeroAct Act;
	/// Frame within the act, and the armour (row of a hero's sheet).
	public int Step, Tier;
	public HeroWear Wear;
	public Ink SkinLight, Skin, SkinShade, SkinDeep, SkinDark;
	public readonly Figure Body = new Figure();
}

/// Original (HeroSprite; MirrorSprite uses the same frames), alike in all six sheets and in all armours (rows 0 to 6):
/// Idle 0 0 0 1 0 0 1 1 at 1 fps (8 s): stands with the arms a little out and looks to one side; in frame 1 head and body are turned to the
/// other side: he looks over there for a second, back for two, and once more for two. Nothing else moves.
/// Attack 13 14 15 0 at 15 fps, the blow lands at the end (0.267 s): 13 steps into a wide stance, both arms out; 14 the far arm (at -x: armL,
/// the figure's own right) goes up, the fist beside the head, the other stays out; 15 the whole body swings round and the fist comes across
/// in front of the chest, the other arm is hidden behind; 0 stands again. No weapon is ever shown. Spears and whips reach further than one
/// cell with the same animation, so `far` is no spell here.
/// Zap: the same frames as the attack, for wands, thrown weapons and the bow; but the shot leaves at once, at the beginning.
/// Operate 16 17 16 17 at 8 fps (0.5 s; picks up, opens, drinks, eats, puts on): faces us, both hands before the belly, which shift against each other.
/// Read 19 20*8 19 at 20 fps (0.5 s): 19 a small rolled scroll in both hands before the belly; 20 it is open and held up before the chin, one
/// hand above and one below; then rolled up again.
/// Fly 18 (one frame: jumping and levitating) stays as it is; so do running (2 to 7) and dying (8 to 12).
sealed class HeroMoves : Moves {
	static readonly Motion zap = new HeroZap(), operate = new HeroOperate(), read = new HeroRead();
	public HeroMoves(Motion idle, Motion attack) { Idle = idle; Attack = attack; Zap = zap; Operate = operate; }
	public override Motion For(Act a, int column, bool far) => a == Act.Attack ? Attack : a == Act.Other ? column >= 19 ? read : null : base.For(a, column, far);
	public override System.Collections.Generic.IEnumerable<(string name, Motion m)> All() { foreach (var m in base.All()) yield return m; yield return ("read", read); }
	/// To be called after Give; fx: left edge of the frame on the sheet.
	public void To(ref CharLook l, int fx) { int column = fx / 12; if (column >= 8 && column < 13) return; l.Moves = this; l.RestX = 0; }
}

/// The human body of all heroes: proportions, poses and the five common armours. A hero derives from it and at least draws its
/// Hair; sizes are fields to set in the constructor, class armour comes from Wear. All parts can be overridden.
/// Moving parts of all six heroes, in all armours (one that an armour has not is empty). R is at +x, L at -x: the striking arm is L.
///   body: what is in no other part: only the inside of the hips. Move it to sink or step, with Plant for the feet.
///   legR shinR footR, legL shinL footL: hip, knee, ankle
///   torso: all above the hips, turns at the hips; in it
///     skirtF skirtB: front and back half of skirt, tunic, mail or robe, hanging from the belt: NEGATIVE pitch lifts the front one, positive the
///       back one: open them for a stride or a bent knee, and let them swing late. If the torso turns more than 25 degrees, turn both back by
///       half of that (Yaw) or widen them a little (Size 1.15, 1, 1.2), or the thighs show through
///     padR padL: shoulder plates: lift and turn them a part of the way with the arm (empty in armours without)
///     armR foreR handR, armL foreL handL: shoulder, elbow, fist
///     head: with face and the hair that does not move; in it lids (hidden): both eyelids; Show = 1 for about 0.1 s is a blink
///   scroll (hidden): an open parchment, 6 px tall, at the chest before the body, in the body's space (not the torso's), so that hands can Reach for it;
///     its own y goes up along the paper. In it, hidden too, show all four together: scrollSheet: the paper (Size y; its middle is the pivot),
///     scrollHigh scrollLow: the rollers, at y = 3 and -3 from the middle: to roll it up move them together and shrink the sheet by as much.
/// The parts of hair, beard, hood, cape and braids are listed above each hero's own class.
public abstract class HeroBody : Solid {
	// ---- sizes in px
	protected float Legs = 4.5f, Torso = 4.8f, Arms = 4.7f;
	/// Half widths and half depth of the chest, the waist and the hips.
	protected float Chest = 3.4f, Waist = 2.8f, Hips = 3, Deep = 2.1f;
	protected float ArmThick = 1.2f, LegThick = 1.35f;
	/// Half sizes of the head and the height of its middle above the neck.
	protected float HeadX = 3.3f, HeadY = 3.2f, HeadZ = 3.1f, HeadUp = 3.1f;
	/// A woman: a bust, and a band round it where nothing else is worn.
	protected bool Woman;
	/// Has the parts listed above, as the heroes have; otherwise only those of Figure.
	protected bool Jointed;

	// ------------------------------------------------------------------ which frame

	protected virtual int Tier(Sculptor s) => Math.Min(s.Row, 6);

	protected virtual void Choose(Sculptor s, out HeroAct act, out int step) {
		int c = s.Column;
		if (c < 2) { act = HeroAct.Idle; step = c; }
		else if (c < 8) { act = HeroAct.Run; step = c - 2; }
		else if (c < 13) { act = HeroAct.Die; step = c - 8; }
		else if (c < 16) { act = HeroAct.Attack; step = c - 13; }
		else if (c < 18) { act = HeroAct.Operate; step = c - 16; }
		else if (c == 18) { act = HeroAct.Fly; step = 0; }
		else { act = HeroAct.Read; step = Math.Min(1, c - 19); }
	}

	// ------------------------------------------------------------------ poses. The striking hand is at -x, the figure's own right

	static readonly float[] Stride = { 20, 38, 12, -20, -38, -12 }, Knee = { 20, 5, 10, 25, 55, 70 }, Bounce = { 0.3f, 0.6f, 0, 0.3f, 0.6f, 0 };

	protected virtual void Pose(HeroFrame h) {
		var f = h.Body; int i = h.Step;
		f.LeftArm = f.RightArm = new Figure.Arm(4, 10, 22);
		f.LeftLeg = f.RightLeg = new Figure.Leg(0, 3);
		switch (h.Act) {
			case HeroAct.Idle:
				if (i == 1) { f.LeftArm = f.RightArm = new Figure.Arm(8, 15, 30); f.HeadTurn = 10; f.Lean = 1.5f; }
				break;
			case HeroAct.Run:
				int o = (i + 3) % 6;
				f.LeftLeg = new Figure.Leg(Stride[i], 0, Knee[i]); f.RightLeg = new Figure.Leg(Stride[o], 0, Knee[o]);
				f.LeftArm = new Figure.Arm(-Stride[i] * 1.3f, 12, 65); f.RightArm = new Figure.Arm(-Stride[o] * 1.3f, 12, 65);
				f.Bow = 10; f.HeadBow = -8; f.Twist = Stride[i] * 0.3f; f.HeadTurn = -f.Twist; f.Lift = Bounce[i];
				break;
			case HeroAct.Attack:
				f.LeftLeg = new Figure.Leg(-18, 4, 5); f.RightLeg = new Figure.Leg(18, 4, 8);
				if (i == 0) { f.LeftArm = new Figure.Arm(-45, 22, 70); f.RightArm = new Figure.Arm(45, 10, 40); f.Twist = -25; }
				else if (i == 1) { f.LeftArm = new Figure.Arm(150, 20, 35); f.RightArm = new Figure.Arm(30, 15, 50); f.Twist = -18; f.Bow = -6; }
				else { f.LeftArm = new Figure.Arm(95, -12, 0); f.RightArm = new Figure.Arm(-40, 20, 50); f.Twist = 30; f.Bow = 14; f.HeadBow = -8; }
				f.HeadTurn = -f.Twist * 0.8f;
				break;
			case HeroAct.Operate:
				f.LeftArm = new Figure.Arm(i == 0 ? 42 : 60, -22, 45); f.RightArm = new Figure.Arm(i == 0 ? 60 : 42, -22, 45);
				f.Bow = 8; f.HeadBow = 10;
				break;
			case HeroAct.Fly:
				f.LeftArm = f.RightArm = new Figure.Arm(10, 55, 25);
				f.LeftLeg = new Figure.Leg(18, 6, 50); f.RightLeg = new Figure.Leg(-8, 6, 30); f.Lift = 0.8f; f.Bow = 6; f.HeadBow = -6;
				break;
			case HeroAct.Read:
				f.LeftArm = f.RightArm = i == 0 ? new Figure.Arm(38, -14, 50) : new Figure.Arm(52, -10, 48);
				f.HeadBow = i == 0 ? 12 : 6;
				break;
		}
	}

	// ------------------------------------------------------------------ putting it together

	public override void Build(Sculptor s) {
		var h = new HeroFrame { S = s };
		Choose(s, out h.Act, out h.Step);
		if (h.Act == HeroAct.Die) { Die(h); return; }
		h.Tier = Tier(s);
		Colours(h);
		h.Wear = Wear(h);
		var f = h.Body;
		f.LegLength = Legs; f.TorsoHeight = Torso; f.ArmLength = Arms; f.HipGap = Hips * 0.52f; f.ShoulderWidth = Chest + ArmThick * 0.55f;
		f.Torso = _ => { DrawTorso(h); Dress(h); };
		f.Head = _ => { DrawHead(h); Face(h); if (Jointed) Part(s, "lids", 0, HeadUp + 0.4f, HeadZ - 0.4f, () => Lids(h), true); Hair(h); };
		f.UpperArm = (_, side, l) => DrawArm(h, side, l, true);
		f.Forearm = (_, side, l) => DrawArm(h, side, l, false);
		f.Hand = (_, side) => DrawHand(h, side);
		f.Thigh = (_, side, l) => DrawLeg(h, side, l, true);
		f.Shin = (_, side, l) => DrawLeg(h, side, l, false);
		f.Foot = (_, side) => DrawFoot(h, side);
		Pose(h);
		if (Jointed && h.Act == HeroAct.Idle) s.Ball(0, Legs + 0.8f, 0, Hips - 0.6f, 0.9f, Deep - 0.5f, h.Wear.Legs.Kind != 0 ? h.Wear.LegShade : h.SkinShade); // inside, so that nothing gapes when he bends
		f.Build(s);
		if (h.Act == HeroAct.Read) Scroll(h); else if (Jointed) OpenScroll(h);
	}

	/// One moving part; what draw makes stays where it would be without, the part turns round (x, y, z).
	protected static void Part(Sculptor s, string name, float x, float y, float z, Action draw, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Bone(name, hidden); s.Move(-x, -y, -z); draw(); s.End(); s.Pop();
	}

	/// The colours of the skin: the bare chest of row 0.
	protected virtual void Colours(HeroFrame h) {
		h.SkinLight = new Ink(4, 8); h.Skin = new Ink(5, 10); h.SkinShade = new Ink(4, 10); h.SkinDeep = new Ink(2, 8); h.SkinDark = new Ink(10, 10);
	}

	/// The clothes of h.Tier. Override for 6 (class armour), and call Common for the rest.
	protected virtual HeroWear Wear(HeroFrame h) => Common(h.S, h.Tier);

	/// Rows 0 to 5 are dressed alike in all sheets; the colours are those of the pixels of the current row.
	protected static HeroWear Common(Sculptor s, int tier) {
		switch (tier) {
			case 0: // drawers
				return new HeroWear { Light = s.At(5, 11), Main = s.At(5, 11), Mid = s.At(4, 11), Shade = s.At(3, 11), Skirt = 1.3f, SkirtInk = s.At(5, 11), SkirtShade = s.At(4, 11), Boot = s.At(3, 14) };
			case 1: // white linen with blue collar and cuffs
				return new HeroWear { Cut = HeroCut.Cloth, Light = s.At(4, 8), Main = s.At(5, 9), Mid = s.At(4, 9), Shade = s.At(4, 9), Dark = s.At(10, 8), Collar = s.At(2, 9),
					Belt = s.At(2, 9), Sleeve = 0.8f, SleeveInk = s.At(2, 9), SleeveShade = s.At(1, 9), Cuff = s.At(1, 10), Skirt = 1.2f, SkirtInk = s.At(5, 9), SkirtShade = s.At(4, 9),
					Legs = s.At(4, 9), LegShade = s.At(2, 8), Boot = s.At(3, 14) };
			case 2: // leather jerkin with a golden buckle
				return new HeroWear { Cut = HeroCut.Leather, Light = s.At(4, 8), Main = s.At(4, 8), Mid = s.At(3, 8), Shade = s.At(6, 8), Dark = s.At(2, 8), Collar = s.At(6, 8), Belt = s.At(2, 8),
					Buckle = s.At(7, 10), Sleeve = 0.85f, SleeveInk = s.At(3, 8), SleeveShade = s.At(6, 8), Cuff = s.At(2, 8), Skirt = 1.5f, SkirtInk = s.At(3, 8), SkirtShade = s.At(6, 8),
					Legs = s.At(1, 9), LegShade = s.At(2, 8), Boot = s.At(3, 14), BootTop = 2.4f };
			case 3: // rings of steel over purple
				return new HeroWear { Cut = HeroCut.Mail, Light = s.At(5, 8), Main = s.At(4, 8), Mid = s.At(3, 8), Shade = s.At(7, 8), Dark = s.At(2, 8), Collar = s.At(8, 8), Belt = s.At(2, 8),
					Sleeve = 0.9f, SleeveInk = s.At(3, 8), SleeveShade = s.At(7, 8), Cuff = s.At(2, 8), Skirt = 1.8f, SkirtInk = s.At(3, 8), SkirtShade = s.At(7, 8),
					Legs = s.At(3, 13), LegShade = s.At(3, 14), Boot = s.At(3, 13), BootShade = s.At(3, 14), BootTop = 2.4f };
			case 4: // bronze scales over a red tunic, bare legs
				return new HeroWear { Cut = HeroCut.Scale, Light = s.At(3, 8), Main = s.At(5, 8), Mid = s.At(9, 8), Shade = s.At(4, 9), Dark = s.At(4, 9), Collar = s.At(7, 8), Belt = s.At(10, 9),
					Buckle = s.At(3, 8), Sleeve = 0.7f, SleeveInk = s.At(1, 9), SleeveShade = s.At(8, 8), Cuff = s.At(10, 9), Skirt = 2.4f, SkirtInk = s.At(5, 12), SkirtShade = s.At(3, 12),
					Pauldron = 1.7f, PauldronInk = s.At(3, 8), PauldronEdge = s.At(9, 8), Boot = s.At(3, 14), BootTop = 2.2f };
			default: // pale plate with lilac shoulders and gauntlets
				return new HeroWear { Cut = HeroCut.Plate, Light = s.At(5, 8), Main = s.At(5, 8), Mid = s.At(9, 8), Shade = s.At(6, 8), Dark = s.At(7, 8), Collar = s.At(6, 8), Belt = s.At(7, 8),
					Sleeve = 1, SleeveInk = s.At(9, 8), SleeveShade = s.At(6, 8), Cuff = s.At(2, 8), Glove = s.At(3, 8), Skirt = 1.7f, SkirtInk = s.At(9, 8), SkirtShade = s.At(7, 8),
					Pauldron = 2.1f, PauldronInk = s.At(3, 8), PauldronEdge = s.At(2, 8), Legs = s.At(9, 8), LegShade = s.At(6, 8), Boot = s.At(6, 8), BootShade = s.At(3, 14), BootTop = 2.6f };
		}
	}

	// ------------------------------------------------------------------ body. Origin: see the parts of Figure

	/// Which of n fields round the body the point is in, and (fraction) where in it: 0 to 1.
	protected static int Round(float x, float z, int n, out float part) {
		double a = (Math.Atan2(x, z) / (2 * Math.PI) + 1) * n + 0.5; int i = (int)Math.Floor(a); part = (float)(a - i); return i % n;
	}

	/// The pattern of the armour at a height y and round the middle axis.
	protected static Ink Pattern(HeroWear w, float x, float y, float z, int around) {
		if (w.Cut == HeroCut.Mail) {
			int a = Round(x, z, around, out _), b = (int)Math.Floor(y + 40);
			return (a + b & 1) == 0 ? (b & 1) == 0 ? w.Light : w.Main : (b & 1) == 0 ? w.Mid : w.Shade;
		}
		if (w.Cut == HeroCut.Scale) {
			int b = (int)Math.Floor(y / 1.5f + 40); float up = y / 1.5f + 40 - b;
			if ((b & 1) == 0) { float c = Cos8(around); float nx = x * c + z * (float)Math.Sqrt(1 - c * c); z = z * c - x * (float)Math.Sqrt(1 - c * c); x = nx; }
			Round(x, z, around / 2, out float p);
			return up < 0.34f || p < 0.2f ? w.Mid : up > 0.67f && p > 0.35f && p < 0.85f ? w.Light : w.Main;
		}
		return w.Main;
	}
	static float Cos8(int around) => Sculptor.Cos(360f / around);

	protected virtual void DrawTorso(HeroFrame h) {
		var s = h.S; var w = h.Wear; float t = Torso, r = Math.Max(Chest, Hips) + 0.5f;
		float fat = w.Cut >= HeroCut.Mail ? 0.3f : w.Cut == HeroCut.Bare ? 0 : 0.15f;
		s.Fill(0, t / 2, 0, r, t / 2 + 0.2f, Deep + 1.2f, (x, y, z) => {
			float u = y / t + 0.5f, a, d = Deep + fat;
			a = u < 0.35f ? Hips + (Waist - Hips) * (u / 0.35f) : Waist + (Chest - Waist) * Math.Min(1, (u - 0.35f) / 0.3f);
			if (u > 0.85f) { a -= (u - 0.85f) * 4; d -= (u - 0.85f) * 4; }
			a += fat;
			if (z > 0 && u > 0.5f && u < 0.9f) d += Woman ? 0.7f * Sculptor.Sin((u - 0.5f) * 450) : 0.3f;
			x = Math.Abs(x) / a; z = Math.Abs(z) / d;
			return x * x * x + z * z * z <= 1;
		}, (x, y, z) => TorsoInk(h, x, y + t / 2, z));
		s.Limb(0, t - 0.4f, 0, 0, t + 0.6f, 0, 1.6f, 1.5f, h.SkinShade); // neck
	}

	/// The colour of the torso at (x, y, z) from the middle of the hips.
	protected virtual Ink TorsoInk(HeroFrame h, float x, float y, float z) {
		var w = h.Wear; float t = Torso, ax = Math.Abs(x); bool front = z > 0.4f;
		if (w.Cut == HeroCut.Bare) {
			if (y < 0.9f) return w.Main;
			if (Woman && y > t * 0.52f && y < t * 0.82f) return y < t * 0.6f ? w.Mid : w.Main;
			if (front) {
				if (!Woman && Math.Abs(y - t * 0.52f) < 0.25f && ax > 0.4f && ax < 2.6f) return h.SkinShade;     // under the breast
				if (ax < 0.3f && y > 1.5f && y < t * 0.75f) return h.SkinShade;
				return y > t * 0.52f ? h.SkinLight : h.Skin;
			}
			return ax < 0.3f && y > 1.4f && y < t - 1 || z < -0.4f && Math.Abs(y - t * 0.55f) < 0.25f && ax > 1 && ax < 2.5f ? h.SkinDeep : h.Skin;
		}
		if (w.Belt.Kind != 0 && y > 0.5f && y < 1.5f) return w.Belt;
		if (w.Collar.Kind != 0) {
			if (front && w.Cut == HeroCut.Cloth) { // a deep neckline with a sailor's collar
				float v = (t - y) + ax * 0.2f, k = 2.4f - ax;
				if (ax < 0.9f && t - y < 1.3f - ax) return h.Skin;
				if (ax < 2.2f && v < k + 0.3f) return w.Collar;
			} else if (y > t - (front ? 0.8f : w.Cut == HeroCut.Cloth ? 1.6f : 0.8f) && ax < 2.2f) return w.Collar;
		}
		switch (w.Cut) {
			case HeroCut.Cloth: return y < 0.5f || ax > Waist ? w.Mid : front ? y > t * 0.5f ? w.Light : w.Main : ax < 0.3f ? w.Mid : w.Main;
			case HeroCut.Leather:
				if (front && ax < 0.3f) return w.Dark;                                                              // laced in front
				if (front && ax < 1 && ((int)Math.Floor(y * 2) & 1) == 0 && y > 1.8f) return w.Shade;
				if (!front && z < 0 && ax < 0.3f) return w.Shade;
				return ax > Waist - 0.1f || y < 2 ? w.Mid : w.Main;
			case HeroCut.Plate:
				if (Math.Abs(y - t * 0.5f) < 0.25f) return w.Shade;                                                    // breastplate over a belly plate
				if (ax < 0.3f) return front ? w.Mid : w.Shade;
				return y < t * 0.5f || z < 0 ? w.Mid : w.Main;
			default: return Pattern(w, x, y, z, w.Cut == HeroCut.Mail ? 20 : 16);
		}
	}

	/// What is worn over the torso: skirt, buckle, shoulder plates, cape.
	protected virtual void Dress(HeroFrame h) {
		var s = h.S; var w = h.Wear; float t = Torso;
		if (Jointed) { // both halves overlap at the sides
			Part(s, "skirtF", 0, 0.4f, Deep * 0.6f, () => Skirt(h, z => z > -0.8f));
			Part(s, "skirtB", 0, 0.4f, -Deep * 0.6f, () => Skirt(h, z => z < 0.8f));
		} else Skirt(h, z => true);
		if (w.Buckle.Kind != 0) s.Box(0, 1, Deep + 0.3f, 1.5f, 1.5f, 0.9f, w.Buckle);
		if (w.Cape.Kind != 0) Cape(h);
		for (int side = -1; side <= 1; side += 2) {
			int k = side; if (!Jointed && w.Pauldron <= 0) continue;
			s.Push(); s.Move(side * (h.Body.ShoulderWidth + 0.5f), t - 0.6f, 0);
			if (Jointed) Part(s, side > 0 ? "padR" : "padL", 0, 0, 0, () => Pad(h, k)); else Shoulder(h, side);
			s.Pop();
		}
	}

	/// What lies on a shoulder, if anything. Origin: the middle of the shoulder.
	protected virtual void Pad(HeroFrame h, int side) { if (h.Wear.Pauldron > 0) Shoulder(h, side); }

	/// What hangs from the belt, where `half` says so of its z.
	protected virtual void Skirt(HeroFrame h, Func<float, bool> half) {
		var s = h.S; var w = h.Wear;
		if (w.Skirt > 0) {
			float flare = h.Act == HeroAct.Run || h.Act == HeroAct.Attack ? 0.9f : 0.35f, top = Hips + 0.2f;
			s.Drum(0, 0.5f - (w.Skirt + 0.5f) / 2, 0, w.Skirt + 0.5f, top + flare, top, (x, y, z) => {
				if (!half(z)) return Ink.None;
				if (w.Cut == HeroCut.Mail || w.Cut == HeroCut.Bare) return w.Cut == HeroCut.Mail ? Pattern(w, x, y, z, 20) : y < -0.6f ? w.SkirtShade : w.SkirtInk;
				Round(x, z, w.Cut == HeroCut.Plate ? 8 : 12, out float p);
				return p < (w.Cut == HeroCut.Cloth ? 0.15f : 0.22f) ? w.SkirtShade : w.SkirtInk;
			}, (Deep + 0.5f) / top);
		}
	}

	/// The plate over a shoulder; it stays with the body when the arm moves. Origin: the middle of the shoulder.
	protected virtual void Shoulder(HeroFrame h, int side) {
		var w = h.Wear; float p = Math.Max(w.Pauldron, ArmThick + 0.75f); // always larger than the arm
		h.S.Turn(0, 0, side * 12);
		h.S.Fill(0, 0, 0, p, p, p, (x, y, z) => y > -p * 0.55f && x * x + y * y + z * z <= p * p, (x, y, z) => y < -p * 0.55f + 0.6f ? w.PauldronEdge : w.PauldronInk);
	}

	protected virtual void Cape(HeroFrame h) {
		var w = h.Wear; float top = Torso - 0.2f, low = -w.CapeLength, tall = top - low, blow = h.Act == HeroAct.Run || h.Act == HeroAct.Fly ? 3.5f : h.Act == HeroAct.Attack ? 2 : 0.9f, back = Deep + 0.7f;
		h.S.Fill(0, (top + low) / 2, -back - blow / 2, Chest + 2, tall / 2, blow / 2 + 1.5f, (x, y, z) => {
			float u = 0.5f - y / tall, wide = Chest + 0.2f + 1.3f * u, fold = 0.25f * Sculptor.Cos(x * 120) * u;
			float middle = blow / 2 - blow * u * u + fold + x * x * 0.05f;
			return Math.Abs(x) <= wide && Math.Abs(z - middle) <= 0.55f;
		}, (x, y, z) => y < -tall / 2 + 0.7f || Sculptor.Cos(x * 120) < -0.5f ? w.CapeShade : w.Cape);
	}

	protected virtual void DrawArm(HeroFrame h, int side, float l, bool upper) {
		var s = h.S; var w = h.Wear; float r = ArmThick * (upper ? 1 : 0.9f), from = upper ? 0 : 0.5f, end = Math.Min(w.Sleeve, 1);
		float fat = end > from ? 0.15f : 0;
		s.Limb(0, 0, 0, 0, -l, 0, r + fat, (upper ? r * 0.95f : r * 0.85f) + fat, (x, y, z) => {
			float at = from + Math.Max(0, z) / l * 0.5f;
			if (at >= end) return upper || Math.Abs(x) < 0.7f ? h.Skin : h.SkinShade;
			if (w.Cuff.Kind != 0 && at > end - 0.13f) return w.Cuff;
			if (w.Cut == HeroCut.Mail) return Pattern(w, x, z, y, 8);
			return side * x > 0.5f ? w.SleeveInk : x * side < -0.4f ? w.SleeveShade : w.SleeveInk;
		});
	}

	/// A fist. y goes up to the elbow, z forwards.
	protected virtual void DrawHand(HeroFrame h, int side) {
		Ink main = h.Wear.Glove.Kind != 0 ? h.Wear.Glove : h.SkinLight, dark = h.Wear.Glove.Kind != 0 ? h.Wear.Cuff : h.SkinShade;
		float r = ArmThick * 0.98f;
		h.S.Box(0, -0.4f, 0.1f, r * 1.9f, r * 2, r * 2.1f, (x, y, z) => y < -0.3f && Math.Abs(z) < 0.3f ? dark : main, 0.8f);
		h.S.Ball(-side * 0.9f, 0, 0.8f, 0.7f, main); // thumb
	}

	protected virtual void DrawLeg(HeroFrame h, int side, float l, bool upper) {
		var s = h.S; var w = h.Wear; float r = LegThick * (upper ? 1 : 0.88f);
		Ink a = w.Legs.Kind != 0 ? w.Legs : h.Skin, b = w.Legs.Kind != 0 ? w.LegShade : h.SkinShade, boot = w.BootShade.Kind != 0 ? w.BootShade : w.Boot;
		float top = upper ? 99 : l - w.BootTop;
		s.Limb(0, 0, 0, 0, -l, 0, r, r * (upper ? 0.95f : 0.9f), (x, y, z) => !upper && z > top ? w.Boot : x * side < -0.5f ? b : a);
		if (!upper && w.Cut == HeroCut.Plate) s.Ball(0, 0, 0.7f, 1.1f, 1.1f, 1, w.Light); // knee
		if (!upper && w.BootTop > 1.6f) s.Drum(0, -top, 0, 0.8f, r + 0.25f, r + 0.25f, boot);
	}

	/// At the sole, toes along z.
	protected virtual void DrawFoot(HeroFrame h, int side) {
		var w = h.Wear; Ink sole = w.BootShade.Kind != 0 ? w.BootShade : w.Boot;
		h.S.Box(side * 0.15f, 0.85f, 0.55f, LegThick * 1.9f, 1.7f, 3.8f, (x, y, z) => y < -0.4f ? sole : w.Boot, 0.7f);
	}

	// ------------------------------------------------------------------ head. Origin: the top of the neck; the middle of the head is at HeadUp

	/// 1 on the surface of the head, less inside; (x, y, z) from the middle of the head.
	protected float HeadSize(float x, float y, float z, float more = 0) {
		x = Math.Abs(x) / (HeadX + more); y = Math.Abs(y) / (HeadY + more); z = Math.Abs(z) / (HeadZ + more);
		return (float)Math.Sqrt(Math.Sqrt(x * x * x * x * 0.6f + y * y * y * y * 0.6f + z * z * z * z * 0.6f + 0.4f * (x * x + y * y + z * z) * (x * x + y * y + z * z)));
	}

	protected virtual void DrawHead(HeroFrame h) {
		h.S.Fill(0, HeadUp, 0, HeadX, HeadY, HeadZ, (x, y, z) => HeadSize(x, y, z) <= 1,
			(x, y, z) => y < -HeadY + 1 ? h.SkinShade : z > 0.5f && y > 1 ? h.SkinLight : h.Skin);
		for (int side = -1; side <= 1; side += 2) h.S.Ball(side * (HeadX + 0.1f), HeadUp - 0.3f, -0.1f, 0.8f, 1.1f, 0.8f, (x, y, z) => Math.Abs(y) < 0.4f && z > 0 ? h.SkinDeep : h.SkinShade);
	}

	/// Eyes, nose and mouth.
	protected virtual void Face(HeroFrame h) => DrawFace(h, h.SkinShade, true);

	protected void DrawFace(HeroFrame h, Ink brow, bool mouth) {
		var s = h.S; float y = HeadUp;
		s.Name('e', Eye(h)); s.Name('b', brow); s.Name('m', h.SkinDeep); s.Name('s', h.SkinShade);
		s.Draw(SPDVR.Actors.Face.Front, "bbb....bbb/........../.ee....ee./.ee....ee./.ee....ee.", -2.5f, y + 1.6f, 0.5f);
		s.Ball(0, y - 0.7f, HeadZ, 0.6f, 0.8f, 0.8f, h.SkinShade);
		if (mouth) s.Draw(SPDVR.Actors.Face.Front, "mmmm", -1, y - 1.9f, 0.5f);
	}

	/// Closed eyelids, a little before the eyes.
	protected virtual void Lids(HeroFrame h) { for (int side = -1; side <= 1; side += 2) h.S.Box(side * 1.5f, HeadUp - 0.1f, HeadZ - 0.1f, 1.5f, 2, 1, (x, y, z) => y < -0.5f ? h.SkinDeep : h.Skin); }

	/// The black of the eyes.
	protected virtual Ink Eye(HeroFrame h) => h.S.At(6, 4);

	/// Hair, beard, hat, hood: drawn over the head.
	protected abstract void Hair(HeroFrame h);

	/// A layer on the head, from a little inside of its surface to `thick` px outside, wherever `where` says so: hair, a hood, a helmet.
	protected void Shell(HeroFrame h, float thick, Func<float, float, float, bool> where, Skin skin) =>
		h.S.Fill(0, HeadUp, 0, HeadX + thick, HeadY + thick, HeadZ + thick, (x, y, z) => HeadSize(x, y, z) > 0.8f && HeadSize(x, y, z, thick) <= 1 && where(x, y, z), skin);

	// ------------------------------------------------------------------ what is not body

	/// The scroll in both hands, with the colours of frame 20 of row 0.
	protected virtual void Scroll(HeroFrame h) {
		var s = h.S; Ink paper = new Ink(246, 8), dark = new Ink(245, 7);
		float y = Legs + Torso - (h.Step == 0 ? 1.9f : 0.5f), z = Deep + 4.2f, tall = h.Step == 0 ? 2 : 6;
		s.Push(); s.Move(0, y, z); s.Turn(0, h.Step == 0 ? -40 : -12);
		s.Box(0, 0, 0, 4.4f, tall, 0.7f, (x, v, d) => d < 0 && Math.Abs(x) < 1.6f && ((int)Math.Floor(v + 20) & 1) == 0 ? dark : paper);
		for (int k = -1; k <= 1; k += 2) {
			s.Limb(-2.2f, k * tall / 2, 0, 2.2f, k * tall / 2, 0, 0.8f, 0.8f, paper);
			s.Limb(-2.9f, k * tall / 2, 0, -2.6f, k * tall / 2, 0, 0.6f, 0.6f, dark); s.Limb(2.6f, k * tall / 2, 0, 2.9f, k * tall / 2, 0, 0.6f, 0.6f, dark);
		}
		s.Pop();
	}

	/// The same scroll as in frame 20, in parts, hidden until he reads.
	void OpenScroll(HeroFrame h) {
		var s = h.S; Ink paper = new Ink(246, 8), dark = new Ink(245, 7);
		s.Push(); s.Move(0, Legs + Torso - 0.5f, Deep + 4.2f); s.Turn(0, -12);
		s.Bone("scroll", true);
		s.Bone("scrollSheet", true); s.Box(0, 0, 0, 4.4f, 6, 0.7f, (x, v, d) => d < 0 && Math.Abs(x) < 1.6f && ((int)Math.Floor(v + 20) & 1) == 0 ? dark : paper); s.End();
		for (int k = -1; k <= 1; k += 2) {
			s.Push(); s.Move(0, k * 3, 0); s.Bone(k > 0 ? "scrollHigh" : "scrollLow", true);
			s.Limb(-2.2f, 0, 0, 2.2f, 0, 0, 0.8f, 0.8f, paper);
			s.Limb(-2.9f, 0, 0, -2.6f, 0, 0, 0.6f, 0.6f, dark); s.Limb(2.6f, 0, 0, 2.9f, 0, 0, 0.6f, 0.6f, dark);
			s.End(); s.Pop();
		}
		s.End(); s.Pop();
	}

	static readonly float[] SkullHigh = { 7, 6, 4, 0, 1 }, SkullTip = { 0, -10, -20, 0, 8 };

	/// As in the original only a skull is left: it falls, hits the floor, and bounces once.
	protected virtual void Die(HeroFrame h) {
		var s = h.S; Ink white = new Ink(101, 2), edge = new Ink(101, 1), grey = new Ink(101, 3), shade = new Ink(99, 3), hole = new Ink(102, 4);
		s.Move(0, SkullHigh[h.Step], 0); s.Turn(0, SkullTip[h.Step]);
		s.Ball(0, 4.3f, -0.4f, 3.5f, 2.9f, 3.5f, (x, y, z) => y > 1.9f ? edge : y < -1.2f ? grey : white);
		s.Box(0, 2, 1, 4.6f, 2.6f, 3.6f, white, 0.9f);
		s.Box(0, 0.8f, 1, 3.8f, 1.6f, 3.4f, (x, y, z) => z > 1 && y > 0.3f || z > 1 && ((int)Math.Floor(x * 2 + 20) & 1) == 0 && y > -0.2f ? shade : grey, 0.6f);
		s.Carving = true;
		for (int k = -1; k <= 1; k += 2) s.Ball(k * 1.45f, 3.5f, 2.9f, 1, 1, 1.2f, hole);
		s.Carving = false;
		for (int k = -1; k <= 1; k += 2) { s.Ball(k * 1.45f, 3.5f, 1.6f, 1.1f, 1.1f, 0.7f, hole); s.Ball(k * 2.6f, 2.7f, 1.6f, 0.9f, 0.7f, 1.2f, grey); }
		s.Name('#', hole); s.Draw(SPDVR.Actors.Face.Front, ".#./###", -0.75f, 2.9f, 0.5f);
	}
}
}
