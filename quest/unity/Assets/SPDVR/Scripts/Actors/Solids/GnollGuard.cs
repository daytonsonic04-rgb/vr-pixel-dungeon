// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid gnollGuard = new GnollGuardBody(GnollGuardBody.Wear.Clay), gnollGuardBare = new GnollGuardBody(GnollGuardBody.Wear.Fur), gnollGuardClay = new GnollGuardBody(GnollGuardBody.Wear.Shards);
	static readonly Moves gnollGuardMoves = new GnollGuardMoves();

	static partial void Sheet_gnoll_guard(string key, int fx, int fy, ref CharLook l) {
		if (key != "gnoll_guard") return;
		Give(ref l, gnollGuard);
		l.Bare = gnollGuardBare; l.Shards = gnollGuardClay;
		if (fx / 12 < 8) { l.Moves = gnollGuardMoves; l.RestX = 0; } // from 8 on it dies: frame by frame
	}
}

/// Original (GnollGuardSprite): idle 0 0 0 1 0 0 1 1 at 2 fps (4 s): it stands at its post like a sentry, spear upright beside it, shield before its
/// other side; in frame 1 only the face moves: muzzle and eyes go up by a pixel, it lifts its nose and sniffs: half a second, then, a second later, a whole one.
/// Attack 2 3 0 at 12 fps, the blow lands at the end (0.25 s): 2 the spear paw goes back and up beside the shoulder, the spear leans back, its point
/// behind the head; 3 the spear is levelled and thrust forwards across the chest and over the rim of the shield, point just below the muzzle, its
/// butt sticking out behind; the feet stay and the shield is held still. 0: spear upright again.
/// The same frames serve for both distances, but GnollGuard (actor) reaches 2 cells with its spear, and hits far harder there (16-22) than close by
/// (6-12, no room to swing). So: Attack = a short, cramped jab from behind the shield at a neighbour, Lunge = the full thrust with a step at two cells.
/// There is no zap. The clay armour given by the sapper is only dust in the original; when that ends, the clay falls off him (see FallingClay), he himself
/// does nothing about it, as in the original.
sealed class GnollGuardMoves : Moves {
	readonly Motion lunge = new GnollGuardLunge();
	public GnollGuardMoves() { Idle = new GnollGuardIdle(); Attack = new GnollGuardAttack(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Attack && far ? lunge : base.For(a, column, far);
	public override IEnumerable<(string name, Motion m)> All() { foreach (var c in base.All()) yield return c; yield return ("lunge", lunge); }
}

/// A burly, hunched hyena man with a long snout, a mane down its back and a tail: a tasselled spear in one paw (at -x), a curved
/// iron shield on the other arm, and, for as long as his sapper lives, an armour of baked clay on chest, shoulders, forearms and shins. Frames: 0 1 idle, 2 drawing the spear back, 3 thrusting it forwards, 4-7 running, 8-10 dying.
/// Parts, besides legs, torso and head of Figure (L is the SPEAR side at -x, R the SHIELD side at +x; at rest the torso is bowed by 16 degrees,
/// the head back by 14, the arms raised 22 and 26 with elbows bent 62):
///   armL foreL       the spear arm with pauldron; the forearm with bracer AND fist
///   handL            the SPEAR, held in the fist: pivot in the grip
///   armR foreR       the shield arm, the same way;  handR: the SHIELD, pivot in the fist
///                    Turn these two with GnollGuardBody.Hold(p, "handL", yaw, pitch, roll, slide): it turns them as if their axes were the body's at rest (the
///                    joint's own hang on the forearm): pitch 90 levels the upright spear forwards, yaw turns the front to +x, slide pushes the shaft
///                    through the fist towards its point, in px. Torso and arm carry them along: the pitch of torso, arm, fore and hand adds up.
///   tail1 tail2      root and black tip; yaw wags, pitch > 0 lifts
///   earL earR        in head, y to the tip: pitch < 0 lays them back, yaw turns them
///   jaw              in head, pitch > 0 opens it;  lidL lidR (hidden): closed eyelids, Show = 1 blinks
/// Not more parts on purpose: each is pushed out by a hair more than the one before it, and after some 18 the edges differ visibly from the approved body;
/// so big and outer parts come first, and mane, clay plates and tassels stay with what carries them. The clay that comes off is a body of its own for the same reason.
sealed class GnollGuardBody : Solid {
	/// In the clay armour, as the user approved him; the same in his fur, without it; only the clay, in pieces of its own that lie where he wears them at rest,
	/// to fall off him: clay1, clay2... hang on the part of him that wears them.
	public enum Wear { Clay, Fur, Shards }
	readonly Wear wear;
	public GnollGuardBody(Wear wear) { this.wear = wear; }

	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift, Jaw, Tail;
		public Figure.Arm SpearArm, ShieldArm;
		public Figure.Leg SpearLeg, ShieldLeg;
		/// The spear: 0 upright, 90 pointing forwards; and how far it slides through the paw. The shield: how far it faces outwards.
		public float Spear, Slide, Shield;
		/// Spear and shield lie on the floor.
		public bool Dropped;
	}

	/// For the motions: turns what a hand holds about the grip, as if it had been built along the body's axes; slide: px along its own upright axis.
	public static void Hold(Poser p, string hand, float yaw, float pitch, float roll = 0, float slide = 0) {
		int i = p.Rig.Find(hand); if (i < 0) return;
		var r = p.Rig.Bones[i].Rest; r.X = r.Y = r.Z = 0;
		var t = r.Inverse() * Affine.Turn(yaw, pitch, roll);
		float mx = t.B * slide, my = t.E * slide, mz = t.H * slide;
		t *= r;
		const float Deg = (float)(180 / Math.PI);
		ref var j = ref p.Joints[i];
		j.Move(mx, my, mz);
		j.Turn((float)Math.Atan2(t.C, t.I) * Deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -t.F))) * Deg, (float)Math.Atan2(-t.D, t.E) * Deg);
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 16, HeadBow = -14, SpearArm = new Figure.Arm(22, 20, 62), ShieldArm = new Figure.Arm(26, 14, 62),
			SpearLeg = new Figure.Leg(-5, 6), ShieldLeg = new Figure.Leg(5, 6), Slide = 1.5f, Shield = 22
		};
		switch (frame) {
			case 1: p.Bow = 13; p.HeadBow = -19; p.ShieldArm.Raise += 4; p.SpearArm.Raise += 2; p.Tail = 12; break;
			case 2: // draws back behind the shield
				p.Bow = 6; p.Twist = -28; p.HeadTurn = 26; p.HeadBow = -6; p.Jaw = 14; p.Spear = 84; p.Slide = -1.5f; p.Shield = 20;
				p.SpearArm = new Figure.Arm(-40, 24, 100); p.ShieldArm = new Figure.Arm(44, 22, 50);
				p.SpearLeg = new Figure.Leg(-20, 5, 8); p.ShieldLeg = new Figure.Leg(18, 5, 4); p.Crouch = 0.3f;
				break;
			case 3: // thrusts
				p.Bow = 26; p.Twist = 32; p.HeadTurn = -28; p.HeadBow = -24; p.Jaw = 26; p.Spear = 90; p.Slide = 3; p.Shield = 50; p.Tail = 20;
				p.SpearArm = new Figure.Arm(92, 2, 4); p.ShieldArm = new Figure.Arm(-6, 22, 70);
				p.SpearLeg = new Figure.Leg(32, 4, 6); p.ShieldLeg = new Figure.Leg(-30, 4, 6); p.Crouch = 0.5f;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.6f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.6f); break;
			case 8: // knees give way
				p.Crouch = 1; p.Bow = 34; p.HeadBow = -8; p.Jaw = 12; p.Spear = 62; p.Shield = 40;
				p.SpearLeg = new Figure.Leg(35, 10, 60); p.ShieldLeg = new Figure.Leg(20, 10, 60);
				p.SpearArm = new Figure.Arm(40, 20, 15); p.ShieldArm = new Figure.Arm(40, 15, 25);
				break;
			case 9:
				p.Crouch = 2; p.Bow = 60; p.HeadBow = -34; p.Jaw = 16; p.Spear = 88; p.Shield = 50;
				p.SpearLeg = new Figure.Leg(50, 14, 100); p.ShieldLeg = new Figure.Leg(40, 14, 100);
				p.SpearArm = new Figure.Arm(92, 24, 10); p.ShieldArm = new Figure.Arm(92, 24, 15);
				break;
			case 10: // flat on its belly
				p.Fall = 84; p.Lift = 3; p.Bow = 4; p.HeadBow = -76; p.Jaw = 6; p.Dropped = true;
				p.SpearLeg = new Figure.Leg(0, 16); p.ShieldLeg = new Figure.Leg(0, 20);
				p.SpearArm = new Figure.Arm(140, 34, 10); p.ShieldArm = new Figure.Arm(125, 50, 10);
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 26; p.HeadBow = -23; p.Spear = 24; p.Tail = 20;
		p.ShieldLeg = new Figure.Leg(swing * 1.2f, 3, swing < 0 ? 35 : 10); p.SpearLeg = new Figure.Leg(-swing * 1.2f, 3, swing > 0 ? 35 : 10);
		p.SpearArm.Raise += swing * 0.6f; p.ShieldArm.Raise -= swing * 0.4f;
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink black = s.At(4, 0), dark = s.At(3, 4), rust = s.At(6, 1), coat = s.At(5, 2), shade = s.At(7, 4), eye = s.At(6, 4), face = s.At(7, 5), fold = s.At(6, 5),
			lip = s.At(8, 7), shine = s.At(4, 8), belly = s.At(6, 8), fringe = s.At(7, 12), strap = s.At(5, 5);

		var f = new Figure {
			LegLength = 3.4f, HipGap = 2.2f, TorsoHeight = 5, ShoulderWidth = 4.1f, ArmLength = 5, NeckHeight = -0.8f,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			LeftArm = p.SpearArm, RightArm = p.ShieldArm, LeftLeg = p.SpearLeg, RightLeg = p.ShieldLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.3f, 1.8f, 1.3f, coat);
		f.Shin = (t, side, l) => t.Limb(0, 0, 0.3f, 0, -l + 0.6f, 0, 1.2f, 1, dark);
		if (wear == Wear.Clay) f.Shin += (t, side, l) => Greave(t, side, l);
		f.Foot = (t, side) => t.Box(0, 0.65f, 0.9f, 2.4f, 1.3f, 3.6f, black, 0.5f);
		f.Torso = t => {
			t.Ball(0, 2.5f, 0, 4.2f, 4, 3.5f, (x, y, z) => z > 0.8f && Math.Abs(x) < 2.8f ? y < -2.2f ? fringe : belly
				: z < -1 && Math.Abs(x) < 2 || y < -2.3f ? rust : coat);
			// the spots of a hyena
			t.Painting = true;
			for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3.7f, 1.4f, -1.5f, 0.9f, shade); t.Ball(side * 2.6f, 3.6f, -2.8f, 0.9f, shade); t.Ball(side * 2.4f, 0.8f, -2.9f, 0.8f, shade); }
			t.Painting = false;
			if (wear == Wear.Clay) for (int slab = 0; slab < 2; slab++) Breastplate(t, slab == 1);
			t.Push(); t.Move(0, 0.6f, -2.8f); t.Turn(0, p.Tail);
			t.Bone("tail1"); t.Limb(0, 0, 0, 0, -0.5f, -2, 1, 0.9f, rust);
			t.Move(0, -0.5f, -2); t.Bone("tail2"); t.Limb(0, 0, 0, 0, -1.2f, -1.2f, 1.1f, 0.6f, black);
			t.End(); t.End();
			t.Pop();
			Tuft(t, 4.9f, -2.7f, 2.1f, dark); Tuft(t, 3, -3.1f, 1.8f, dark);
		};
		f.UpperArm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.7f, 1.3f, (x, y, z) => z < 0.1f ? shine : coat);
		if (wear == Wear.Clay) f.UpperArm += (t, side, l) => Pauldron(t, side);
		f.Forearm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.3f, 1.2f, (x, y, z) => z > l * 0.4f ? dark : coat);
		f.Forearm += (t, side, l) => { if (wear == Wear.Clay) Bracer(t, side, l); t.Ball(0, -l - 0.3f, 0, 1.4f, black); }; // with the fist, so that what it holds can slide and turn in it
		f.Hand = (t, side) => {
			if (p.Dropped) { for (int i = -1; i <= 1; i++) t.Limb(i * 0.9f, -1, 0.3f, i * 1.1f, -2, 0.7f, 0.6f, 0.5f, belly); return; }
			var a = side < 0 ? p.SpearArm : p.ShieldArm; // upright again, whatever the arm does
			t.Turn(0, a.Bend); t.Turn(0, 0, side * a.Out); t.Turn(0, a.Raise - p.Bow); t.Turn(-p.Twist);
			if (side < 0) { t.Turn(0, p.Spear); t.Move(0, p.Slide, 0); Spear(t); }
			else { t.Turn(p.Shield); t.Move(-0.8f, 1.5f, 1.9f); Shield(t, strap); }
		};
		f.Head = t => {
			t.Move(0, 0, 1.2f);
			t.Box(0, 3.3f, 0, 8.6f, 6.4f, 6.8f, (x, y, z) => z > 1.8f && y < -0.4f && Math.Abs(x) < 3.1f ? face : z < -1.8f ? rust
				: Math.Abs(x) > 3.6f && y < 1 ? rust : coat, 2);
			// snout, nose and jaw
			t.Box(0, 1.9f, 4.9f, 4, 2.3f, 5.4f, (x, y, z) => y > 0.6f && Math.Abs(x) < 1 ? fold : face, 0.8f);
			t.Box(0, 2.6f, 7.4f, 2.6f, 1.5f, 1.4f, black, 0.4f);
			// eyes wide apart above the snout, under slanting brows
			t.Name('e', eye); t.Name('b', dark); t.Name('j', shade);
			t.Draw(Face.Front, "bb..........bb/.bbb......bbb./.eeb......bee./.ee.jjjjjj.ee./.ee.jjjjjj.ee.", -3.5f, 5.9f, 0.5f, 5);
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.8f, 6.2f, -0.6f); t.Turn(side * 15, 0, side * 14);
				t.Bone(side < 0 ? "earL" : "earR");
				t.Size(1, 1, 0.75f); t.Limb(0, 0, 0, 0, 2.1f, 0, 1.5f, 0.7f, black);
				t.Painting = true; t.Ball(0, 0.9f, 1.3f, 0.8f, 1.5f, 0.8f, shade); t.Painting = false;
				t.End();
				t.Pop();
			}
			t.Push(); t.Move(0, 0.8f, 2.5f); t.Turn(0, p.Jaw); t.Bone("jaw");
			t.Box(0, -0.1f, 2, 3.2f, 1.2f, 4.2f, lip, 0.5f);
			t.End();
			t.Pop();
			Tuft(t, 6.2f, 0.4f, 1.3f, dark); Tuft(t, 5.6f, -1.8f, 1.8f, dark); Tuft(t, 3.8f, -3.1f, 2, dark); Tuft(t, 1.7f, -3.3f, 2, dark);
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.5f, 4.2f, 3.3f); t.Bone(side < 0 ? "lidL" : "lidR", true); t.Box(0, 0, 0, 1.5f, 2, 0.9f, coat, 0.2f); t.End(); t.Pop();
			}
		};
		if (wear == Wear.Shards) Break(f);
		f.Build(s);
		if (p.Dropped && wear != Wear.Shards) {
			s.Push(); s.Move(-7.5f, 0.8f, 5); s.Turn(-6, 90); Spear(s); s.Pop();
			s.Push(); s.Move(9.5f, 0.8f, -2.5f); s.Turn(20, -90); Shield(s, strap); s.Pop();
		}
	}

	// ---- the clay armour: thick plates pressed on by hand, so no surface is even; one colour of baked clay, a dark gap below
	// every plate and a few long cracks (more colours than that look like camouflage)

	/// Dents and bumps of the clay, -1 to 1.
	static float Lump(float x, float y, float z) => (float)(Math.Sin(x * 1.5f + y * 0.9f + 1) * Math.Cos(y * 1.3f - z * 1.2f + x * 0.4f));

	/// A crack zigzags from (x, y) downwards over this length, leaning by this much per px.
	static bool Crack(float u, float v, float x, float y, float length, float lean) {
		float d = y - v;
		return d >= 0 && d <= length && Math.Abs(u - x - d * lean - Math.Abs(d % 2 - 1) * 0.8f) < 0.26f;
	}

	/// Leaves of the whole figure only the clay: ten hollow pieces, the breastplate broken down the middle. Each turns about its own middle.
	static void Break(Figure f) {
		int n = 0;
		void Piece(Sculptor t, float x, float y, float z, Action make) {
			t.Push(); t.Move(x, y, z); t.Bone("clay" + ++n); t.Move(-x, -y, -z); make(); t.End(); t.Pop();
		}
		f.Head = null; f.Thigh = null; f.Foot = null; f.Hand = null;
		f.Torso = t => { for (int slab = 1; slab >= 0; slab--) for (int half = -1; half <= 1; half += 2) { bool chest = slab == 1; int k = half; Piece(t, k * 3, chest ? 1.6f : -1.5f, 2.6f, () => Breastplate(t, chest, k)); } };
		f.UpperArm = (t, side, l) => Piece(t, side * 0.3f, 0.4f, 0, () => Pauldron(t, side, true));
		f.Forearm = (t, side, l) => Piece(t, 0, -l / 2, 0, () => Bracer(t, side, l, true));
		f.Shin = (t, side, l) => Piece(t, 0, -0.1f, 0.5f, () => Greave(t, side, l, true));
	}

	/// A thick slab on the chest hangs over a thinner one on the belly, both round the flanks; the back with its mane stays free.
	/// half: only what is on this side of the crack down the middle (-1, 1), and hollow; 0: whole.
	static void Breastplate(Sculptor s, bool chest, int half = 0) {
		Ink clay = s.At(11, 6), gap = s.At(9, 5), crack = gap;
		float low = chest ? 0 : -3.4f, high = chest ? 3.2f : 0.5f, grow = chest ? 1.6f : 0.5f;
		Func<float, float> hem = x => low + 0.4f * (float)Math.Sin(x * 1.1f + 1);
		s.Fill(0, 2.5f, 0, 6, 5.9f, 5.3f, (x, y, z) => {
			if (half != 0 && ((x - 0.7f * (float)Math.Sin(y * 2.1f)) * half < 0 || x * x / 14 + y * y / 13 + z * z / 9.5f < 1)) return false;
			float g = grow + 0.3f * Lump(x, y, z), a = x / (4.2f + Math.Min(g, 1.1f)), b = y / (4 + g), c = z / (3.5f + g);
			return a * a + b * b + c * c <= 1 && y > hem(x) && y < high && z > -1.6f;
		}, (x, y, z) => !chest && y > hem(x) + 2.3f || chest && z > 0 && Math.Abs(Math.Abs(x) - 3.6f) < 0.3f ? gap
			: chest && z > 0 && (Crack(x, y, -1.6f, 2.6f, 2.7f, 0.1f) || Crack(x, y, 1, 0.6f, 3, -0.4f)) ? crack : clay);
	}

	static void Pauldron(Sculptor s, int side, bool hollow = false) {
		Ink clay = s.At(11, 6), gap = s.At(9, 5), crack = gap;
		s.Fill(side * 0.3f, -0.2f, 0, 2.8f, 2.6f, 2.8f, (x, y, z) => {
			float k = 2.4f + 0.3f * Lump(x + side, y, z);
			return x * x + y * y * 1.15f + z * z <= k * k && y > -1.3f && !(hollow && x * x + y * y + z * z < 2.2f);
		}, (x, y, z) => y < -0.9f ? gap : Crack(z, y, -0.6f, 2, 2.4f, 0.1f) ? crack : clay);
	}

	static void Bracer(Sculptor s, int side, float l, bool hollow = false) {
		Ink clay = s.At(11, 6), gap = s.At(9, 5), crack = gap;
		s.Fill(0, -l / 2, 0, 2.3f, l / 2, 2.3f, (x, y, z) => {
			float k = 1.9f + 0.25f * Lump(x * 1.3f, y + side, z);
			return x * x + z * z <= k * k && !(hollow && x * x + z * z < 1);
		}, (x, y, z) => y > l / 2 - 0.4f ? gap : Crack(z, y, -0.3f, 0.8f, 1.5f, 0) ? crack : clay);
	}

	static void Greave(Sculptor s, int side, float l, bool hollow = false) {
		Ink clay = s.At(11, 6), crack = s.At(9, 5);
		s.Fill(0, -0.1f, 0.5f, 1.9f, 1.1f, 2, (x, y, z) => {
			float k = 1.55f + 0.2f * Lump(x + side * 2, y, z);
			return x * x + z * z <= k * k && z > -1 && !(hollow && x * x + z * z < 0.8f);
		}, (x, y, z) => Crack(x, y, side * 0.3f - 0.4f, 0.9f, 1.3f, 0) ? crack : clay);
	}

	/// A lock of the mane, pointing up and back.
	static void Tuft(Sculptor s, float y, float z, float l, Ink ink) => s.Limb(0, y - 0.3f, z + 0.3f, 0, y + l * 0.6f, z - l, 1.3f, 0.6f, ink);

	/// Along y, the point up.
	static void Spear(Sculptor s) {
		Ink wood = s.At(5, 5), steel = s.At(5, 3), red = s.At(4, 5), wine = s.At(4, 6);
		s.Limb(0, -7, 0, 0, 5, 0, 0.6f, 0.6f, wood);
		s.Ball(0, 4.2f, 0, 1.1f, 0.9f, 1.1f, red);
		s.Limb(0.9f, 3.9f, 0, 1.2f, 2.4f, 0, 0.7f, 0.6f, wine); s.Limb(-0.9f, 3.9f, 0, -1.2f, 2.4f, 0, 0.7f, 0.6f, red);
		s.Fill(0, 6.9f, 0, 1.5f, 2.2f, 0.7f, (x, y, z) => Math.Abs(x) <= (y < -0.9f ? (y + 2.3f) * 1.1f : (2.3f - y) * 0.48f), (x, y, z) => steel);
	}

	/// Bent round its bearer, its front to z: a black rim, three bands of iron, the middle one raised; wood and a strap behind.
	static void Shield(Sculptor s, Ink wood) {
		Ink rim = s.At(10, 8), edge = s.At(9, 8), left = s.At(8, 9), mid = s.At(9, 9), right = s.At(10, 9);
		s.Fill(0, 0, 0, 3.4f, 4, 2, (x, y, z) => {
			float a = x / 3.4f, b = y / 4, c = z - 0.7f + x * x * 0.13f;
			return a * a * a * a + b * b * b * b <= 1 && c > -0.7f && c < (Math.Abs(x) < 0.8f ? 1.1f : 0.6f);
		}, (x, y, z) => {
			float a = x / 2.7f, b = y / 3.3f, c = z - 0.7f + x * x * 0.13f;
			if (a * a * a * a + b * b * b * b > 1) return y > 0 && x < 0 ? edge : rim;
			return c < -0.1f ? wood : x < -0.8f ? left : x < 0.8f ? mid : right;
		});
	}
}
}
