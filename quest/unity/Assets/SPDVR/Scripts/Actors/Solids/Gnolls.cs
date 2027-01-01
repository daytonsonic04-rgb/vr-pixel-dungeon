// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid gnoll = new GnollBody();
	static readonly Moves gnollScoutMoves = new Moves { Idle = new GnollScoutIdle(), Attack = new GnollScoutAttack() },
		gnollExileMoves = new Moves { Idle = new GnollExileIdle(), Attack = new GnollExileAttack() }, gnollTricksterMoves = new GnollTricksterMoves();

	static partial void Gnolls(string key, int fx, int fy, ref CharLook l) {
		if (key != "gnoll") return;
		Give(ref l, gnoll);
		if (fx / 12 > 7) return; // dying
		int row = fy / 15;
		l.Moves = row == 1 ? gnollExileMoves : row == 2 ? gnollTricksterMoves : gnollScoutMoves; l.RestX = 0;
	}
}

/// The originals (GnollSprite, GnollExileSprite, GnollTricksterSprite) have the same animations.
/// Idle, 0 0 0 1 0 0 1 1 at 2 fps, 4 s: stands hunched and now and then lifts its head and snout by a pixel, sniffs and looks, at 1.5 s for half a
/// second and at 3 s for a whole one. Arms, legs and weapon stay where they are.
/// Attack, 2 3 0 at 12 fps, the blow lands at 0.25 s. Frame 2: draws the near arm (the left one, -x) back behind the body, chest open, the other paw
/// out in front. Frame 3: the near arm shoots straight forwards across the chest, the other is gone behind the body. Then it stands again.
/// The scout claws with the bare paw. The exile does the same with its spear: aims it slanting upwards, then thrusts it level, point past the snout;
/// it reaches two cells, and the thrust is the same near and far. The trickster never fights in the next cell (canAttack): it backs off and throws
/// paralytic darts with that arm. Its "cast" is a copy of the attack and the dart leaves the moment it begins. The game calls that animation Other.
sealed class GnollTricksterMoves : Moves {
	public GnollTricksterMoves() { Idle = new GnollTricksterIdle(); Attack = new GnollTricksterAttack(); }
	public override Motion For(Act a, int column, bool far) => a == Act.Other ? column == 2 || column == 3 ? Attack : Idle : base.For(a, column, far);
}

/// A hunched hyena man with a long snout, a bristling mane down to a short tail, a pale belly and dark paws with claws.
/// Rows: 0 the scout with bare claws, 1 the exile, the same brown fur in grey iron plate, with a tasselled spear, 2 the red trickster with a strap,
/// a pouch and a dart in its paw.
/// Frames: 0 1 idle, 2 3 striking, 4-7 running, 8-10 dying.
/// Moving parts, besides those of Figure (legR shinR footR, torso, armR foreR handR, the same with L, head). L is the near arm of the original, the one that strikes:
/// chest: what one sees of the torso without arms and head: swell it (Size) to breathe; in it
///   tail1, tail2: the stub of a tail and its dark tip; mane5 (between the shoulders; all), mane6 (below it; not the exile): locks on the back;
///   skirt (exile): the strips of iron under the belt; pouch (trickster): hangs from the strap.
/// clawsR, clawsL: the three claws of a paw, pivot at the knuckles: pitch > 0 curls them. The exile has no clawsL; those of the trickster are hidden, show them when the dart has gone.
/// spear (exile), in handL: turns round the fist, Y slides the shaft through it, pitch 90 more than at rest points forwards; in it tasselR, tasselL.
/// dart (trickster), in handL: the same; Show = 0 when it is thrown.
/// Both keep their direction to the paw, so what arm and forearm pitch, the weapon must pitch the other way to go on pointing where it does.
/// In head: jaw (pitch > 0 opens), fangs (hidden; in the jaw), nose, earR, earL, lids (hidden; Show = 1 closes the eyes), mane1 to mane4: the crest from the brow to the nape.
sealed class GnollBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift, Jaw;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
		/// The eyes are closed.
		public bool Asleep;
		/// Of the spear, which its left paw (at -x) holds: 0 upright, 90 pointing forwards; and how far it slides through the paw.
		public float Spear, Slide;
		/// Of the dart: how far its tip leans outwards.
		public float Splay;
	}

	static Pose Of(int frame, bool spear, bool trickster) {
		var p = new Pose {
			Bow = 14, HeadBow = -12, Right = new Figure.Arm(8, 20, 40), Left = new Figure.Arm(8, 20, 40),
			RightLeg = new Figure.Leg(4, 5), LeftLeg = new Figure.Leg(-4, 5), Slide = 1.5f
		};
		if (spear) p.Left = new Figure.Arm(20, 22, 60);
		if (trickster) p.Left = new Figure.Arm(22, 24, 65);
		p.Asleep = frame >= 8 && frame <= 10;
		switch (frame) {
			case 1: p.HeadBow = -20; p.Bow = 12; p.Right.Raise = p.Right.Raise + 4; break;
			case 2: // winds up
				p.Bow = 2; p.Twist = -24; p.HeadTurn = 20; p.Jaw = 14; p.HeadBow = -4;
				p.Left = spear ? new Figure.Arm(-60, 20, 140) : new Figure.Arm(125, 25, 35); p.Right = new Figure.Arm(35, 25, 50);
				p.RightLeg.Swing = 15; p.LeftLeg.Swing = -18; p.Spear = 82; p.Slide = 0;
				break;
			case 3: // strikes
				p.Bow = 26; p.Twist = 30; p.HeadTurn = -24; p.Jaw = 24; p.HeadBow = -24;
				p.Left = new Figure.Arm(spear ? 78 : 88, 0, 5); p.Right = new Figure.Arm(-30, 25, 35);
				p.RightLeg.Swing = -28; p.LeftLeg.Swing = 32; p.Crouch = 0.4f; p.Spear = 90; p.Slide = 2.5f;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.6f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.6f); break;
			case 8:
				p.Crouch = 1; p.Bow = 34; p.HeadBow = -8; p.Jaw = 10; p.Spear = 65;
				p.RightLeg = new Figure.Leg(35, 10, 60); p.LeftLeg = new Figure.Leg(20, 10, 60); p.Right = new Figure.Arm(50, 15, 15); p.Left = new Figure.Arm(60, 15, 15);
				break;
			case 9:
				p.Crouch = 2; p.Bow = 62; p.HeadBow = -32; p.Jaw = 16; p.Spear = 88;
				p.RightLeg = new Figure.Leg(50, 14, 100); p.LeftLeg = new Figure.Leg(40, 14, 100); p.Right = new Figure.Arm(125, 25, 10); p.Left = new Figure.Arm(130, 25, 10);
				break;
			case 10: // flat on its belly
				p.Fall = 84; p.Lift = 2.6f; p.Bow = 4; p.HeadBow = -72; p.HeadTurn = 0; p.Jaw = 8; p.Spear = 90;
				p.RightLeg = new Figure.Leg(0, 20); p.LeftLeg = new Figure.Leg(0, 14); p.Right = new Figure.Arm(150, 40, 10); p.Left = new Figure.Arm(135, 45, 10);
				break;
		}
		if (trickster) { // the dart: tip up and forwards, level for the throw
			p.Splay = frame == 2 || frame >= 8 ? 0 : 38; p.Slide = 1.2f;
			p.Spear = frame == 2 ? 78 : frame >= 8 ? p.Spear : 42;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 24; p.HeadBow = -20;
		p.RightLeg = new Figure.Leg(swing * 1.7f, 3, swing < 0 ? 35 : 10); p.LeftLeg = new Figure.Leg(-swing * 1.7f, 3, swing > 0 ? 35 : 10);
		p.Right = new Figure.Arm(-swing * 1.3f, 16, 50);
		p.Left.Raise += swing * 0.6f; p.Spear = 22;
	}

	public override void Build(Sculptor s) {
		bool exile = s.Row == 1, trickster = s.Row == 2;
		var p = Of(s.Column, exile, trickster);
		// the exile wears the fur of the scout, row 0; the greys of its own row are its iron
		int fur = exile ? -s.Row * s.FrameH : 0;
		Ink lit = s.At(4, 8), iron = s.At(5, 2), dim = s.At(6, 1), low = s.At(3, 4), gap = s.At(5, 1);
		// dark, deep and trim go from the darkest fur to the rim of the back; coat, light are its front
		Ink dark = s.At(4, 0 + fur), deep = s.At(3, 2 + fur), rim = s.At(6, 1 + fur), coat = s.At(5, 2 + fur), shade = s.At(7, 4 + fur), eye = s.At(6, 4 + fur), face = s.At(7, 5 + fur), bone = s.At(6, 8 + fur),
			nose = s.At(10, 5 + fur), lip = s.At(7, 7 + fur), shine = s.At(4, 8 + fur), belly = bone, strap = s.At(7, 9 + fur), pouch = s.At(8, 8 + fur);

		var f = new Figure {
			LegLength = 3.2f, HipGap = 2, TorsoHeight = 4.8f, ShoulderWidth = 3.7f, ArmLength = 5, NeckHeight = -0.6f,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.3f, 1.6f, 1.2f, coat);
		f.Shin = (t, side, l) => {
			t.Limb(0, 0, 0.3f, 0, -l + 0.6f, 0, 1.1f, 0.9f, deep);
			if (exile) t.Box(0, -0.1f, 0.5f, 3, 1.9f, 3.2f, (x, y, z) => y > 0.4f ? lit : y < -0.4f ? low : Math.Abs(x) < 0.5f ? lit : iron, 0.6f); // greave
		};
		f.Foot = (t, side) => {
			t.Box(0, 0.6f, 0.9f, 2.2f, 1.3f, 3.4f, dark, 0.5f);
		};
		f.Torso = t => {
			t.Move(0, 2.3f, 0); t.Bone("chest"); t.Move(0, -2.3f, 0);
			t.Ball(0, 2.3f, 0, 3.9f, 3.7f, 3.3f, (x, y, z) => z > 0.8f && Math.Abs(x) < 2.7f ? y < -2.2f ? face : belly : z < -1 && Math.Abs(x) < 2 ? rim : y < -2.3f ? rim : coat);
			// the spots of a hyena on its flanks
			t.Painting = true;
			for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3.4f, 1.2f, -1.6f, 0.8f, deep); t.Ball(side * 2.4f, 3.2f, -2.8f, 0.8f, deep); t.Ball(side * 2.2f, 0.6f, -2.8f, 0.7f, deep); }
			t.Painting = false;
			// tail
			Part(t, "tail1", 0, 0.6f, -2.8f, () => {
				t.Limb(0, 0.6f, -2.8f, 0, 0.2f, -4.6f, 0.9f, 0.8f, rim);
				Part(t, "tail2", 0, 0.2f, -4.6f, () => t.Limb(0, 0.2f, -4.6f, 0, -0.9f, -5.6f, 1, 0.6f, dark));
			});
			// mane on the back
			if (exile) Cuirass(t, lit, iron, dim, low, gap);
			Tuft(t, "mane5", 4.6f, -2.6f, 2, deep); if (!exile) Tuft(t, "mane6", 2.8f, -2.9f, 1.6f, deep);
			if (trickster) {
				t.Push(); t.Move(0, 2.3f, 0); t.Turn(0, 0, -42);
				t.Fill(0, 0, 0, 4.3f, 0.8f, 3.7f, (x, y, z) => x * x / 18 + z * z / 13 <= 1, (x, y, z) => strap);
				t.Pop();
				Part(t, "pouch", -2.2f, 1.6f, 2.9f, () => t.Box(-2.2f, 0.6f, 3.1f, 2, 2, 1.4f, pouch, 0.3f));
			}
			t.End();
		};
		f.UpperArm = (t, side, l) => {
			t.Limb(0, 0, 0, 0, -l, 0, 1.5f, 1.2f, (x, y, z) => z < -0.5f ? shine : coat);
			if (!exile) return;
			// pauldron: a small plate under a big dome with a turned up rim
			t.Fill(side * 0.2f, -0.9f, 0, 2, 1.5f, 2.1f, (x, y, z) => x * x / 4 + z * z / 4.4f <= 1 && y < 0.5f, (x, y, z) => y < -0.9f ? low : dim);
			t.Ball(side * 0.3f, -0.1f, 0, 2.4f, 2.1f, 2.5f, (x, y, z) => y < -0.9f ? Ink.None : y < -0.4f ? low : y > 0.9f ? lit : iron);
		};
		f.Forearm = (t, side, l) => {
			t.Limb(0, 0, 0, 0, -l, 0, 1.2f, 1.1f, (x, y, z) => z > l * 0.55f ? deep : rim);
			if (exile) t.Drum(0, -l * 0.62f, 0, 2.4f, 1.5f, 1.8f, (x, y, z) => y > 0.6f ? lit : y < -0.6f ? low : iron); // bracer
		};
		f.Hand = (t, side) => {
			t.Ball(0, -0.3f, 0, 1.3f, dark);
			if (side < 0 && (exile || trickster && s.Column != 3)) { // the dart has left the paw at the end of the throw
				t.Push();
				var a = p.Left; // upright again, whatever the arm does
				t.Turn(0, a.Bend); t.Turn(0, 0, side * a.Out); t.Turn(0, a.Raise - p.Bow); t.Turn(-p.Twist, 0); t.Turn(0, p.Spear - p.Fall, side * p.Splay);
				t.Bone(exile ? "spear" : "dart");
				t.Move(0, p.Slide, 0);
				if (exile) GnollSpear(t, s.At(5, 5), s.At(5, 3), s.At(4, 5), s.At(4, 6));
				else Dart(t, s.At(5, 5 - s.FrameH), s.At(5, 3 - s.FrameH), s.At(4, 8 - s.FrameH), s.At(4, 5 - s.FrameH)); // wood, steel and red of the spear
				t.End();
				t.Pop();
				if (trickster) Claws(t, side, bone, true);
			} else Claws(t, side, bone, false);
		};
		f.Head = t => {
			t.Move(0, 0, 1);
			// skull with the pale mask round the snout
			t.Box(0, 3.1f, 0, 8, 6.2f, 6.6f, (x, y, z) => z > 1.8f && y < 0.2f && Math.Abs(x) < 3.1f ? face : z > 1.8f && y < 1.3f ? shade
				: y > 2.2f || Math.Abs(x) > 3.3f ? rim : z < -2 ? rim : coat, 2);
			// snout and jaw
			t.Box(0, 2, 3.6f, 4.4f, 2.7f, 3.4f, face, 0.9f);
			t.Box(0, 1.8f, 5.4f, 3.1f, 2, 4.6f, face, 0.7f);
			Part(t, "nose", 0, 2.5f, 6.9f, () => t.Box(0, 2.5f, 7.4f, 2.2f, 1.5f, 1.4f, nose, 0.4f));
			t.Push(); t.Move(0, 0.9f, 2.5f); t.Turn(0, p.Jaw);
			t.Bone("jaw");
			t.Box(0, -0.1f, 1.9f, 3, 1, 4, lip);
			Part(t, "fangs", 0, 0.3f, 3.2f, () => { for (int side = -1; side <= 1; side += 2) t.Limb(side * 0.95f, 0.2f, 3.3f, side * 0.95f, 1, 3.3f, 0.5f, 0.3f, bone); }, true);
			t.End();
			t.Pop();
			for (int side = -1; side <= 1; side += 2) {
				if (p.Asleep) t.Box(side * 2.25f, 3.75f, 3, 1.5f, 0.5f, 1, deep);
				else { t.Box(side * 2.25f, 4, 3, 1.5f, 1.5f, 1, eye); t.Box(side * 1.75f, 4.5f, 3, 0.5f, 0.5f, 1, bone); }
			}
			Part(t, "lids", 0, 4.9f, 3.1f, () => { for (int side = -1; side <= 1; side += 2) t.Box(side * 2.25f, 4, 3.3f, 1.9f, 1.9f, 1.1f, (x, y, z) => y < -0.5f ? deep : shade); }, true);
			// bushy cheeks and ears
			for (int side = -1; side <= 1; side += 2) t.Limb(side * 3.5f, 2.5f, 1, side * 3.8f, 1.2f, -0.6f, 1, 0.7f, shade);
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.6f, 6, -0.6f); t.Turn(side * 15, 0, side * 14);
				t.Bone(side > 0 ? "earR" : "earL");
				t.Ball(0, 0.5f, 0, 1.3f, 1.7f, 0.9f, dark);
				t.Painting = true; t.Ball(0, 0.4f, 0.9f, 0.8f, 1.1f, 0.5f, shade); t.Painting = false;
				t.End();
				t.Pop();
			}
			if (exile) // an open iron cap with a thick brim, the ears and the mane come through
				t.Box(0, 3.3f, -0.1f, 8.8f, 6.8f, 7.4f, (x, y, z) => y < 1.5f ? Ink.None : y < 2.3f ? low : y < 2.8f ? lit : Math.Abs(x) < 1 ? dim : iron, 2);
			Tuft(t, "mane1", 6, 0.4f, 1.3f, deep); Tuft(t, "mane2", 5.4f, -1.8f, 1.7f, deep); Tuft(t, "mane3", 3.6f, -3, 1.9f, deep); Tuft(t, "mane4", 1.6f, -3.2f, 1.9f, deep);
		};
		f.Build(s);
	}

	/// A moving part that turns round (x, y, z); its shapes are placed as if it were none.
	static void Part(Sculptor s, string name, float x, float y, float z, Action shapes, bool hidden = false) {
		s.Push(); s.Move(x, y, z); s.Bone(name, hidden); s.Move(-x, -y, -z); shapes(); s.End(); s.Pop();
	}

	static void Claws(Sculptor s, int side, Ink bone, bool hidden) =>
		Part(s, side > 0 ? "clawsR" : "clawsL", 0, -0.9f, 0.6f, () => { for (int i = -1; i <= 1; i++) s.Box(i * 1.1f, -1.4f, 0.7f, 0.55f, 1.3f, 0.55f, bone); }, hidden);

	/// A lock of the mane, pointing up and back.
	static void Tuft(Sculptor s, string name, float y, float z, float l, Ink ink) =>
		Part(s, name, 0, y - 0.3f, z + 0.3f, () => s.Limb(0, y - 0.3f, z + 0.3f, 0, y + l * 0.6f, z - l, 1.5f, 0.5f, ink));

	/// Breastplate and back plate with a ridge, a collar, a belt and a skirt of iron strips.
	static void Cuirass(Sculptor s, Ink lit, Ink iron, Ink dim, Ink low, Ink gap) {
		Part(s, "skirt", 0, 1, 0, () => s.Drum(0, 0.3f, 0, 2, 4.3f, 3.9f, (x, y, z) => y < -0.5f ? low : Math.Abs(x) % 2.2f < 0.5f ? gap : y > 0.5f ? iron : dim, 0.88f));
		s.Ball(0, 2.5f, 0, 4.3f, 3.7f, 4, (x, y, z) => y < -1.3f ? Ink.None : y < -0.8f ? low
			: z > 0 && Math.Abs(x) < 0.5f ? lit : y > 1.3f ? lit : z > 0 && y < 0.2f ? dim : iron);
		s.Drum(0, 1, 0, 0.9f, 4.3f, 4.3f, (x, y, z) => z > 0 && Math.Abs(x) < 0.9f ? lit : gap, 0.92f);
	}

	/// A throwing dart, its tip along y.
	static void Dart(Sculptor s, Ink wood, Ink steel, Ink grey, Ink red) {
		s.Limb(0, -3, 0, 0, 3.4f, 0, 0.5f, 0.5f, wood);
		s.Drum(0, 3.5f, 0, 0.9f, 1, 1, grey);
		s.Drum(0, 5, 0, 2.2f, 0.95f, 0.3f, steel);
		// four feathers, cut slanting
		s.Fill(0, -2.9f, 0, 1.3f, 1.3f, 1.3f, (x, y, z) => (Math.Abs(x) < 0.4f || Math.Abs(z) < 0.4f) && Math.Max(Math.Abs(x), Math.Abs(z)) < 1.3f - Math.Max(0, y) * 0.8f, (x, y, z) => red);
	}

	static void GnollSpear(Sculptor s, Ink wood, Ink steel, Ink red, Ink wine) {
		s.Limb(0, -7, 0, 0, 5, 0, 0.6f, 0.6f, wood);
		s.Ball(0, 4.2f, 0, 1.1f, 0.9f, 1.1f, red);
		Part(s, "tasselR", 0.9f, 3.9f, 0, () => s.Limb(0.9f, 3.9f, 0, 1.2f, 2.4f, 0, 0.7f, 0.6f, wine));
		Part(s, "tasselL", -0.9f, 3.9f, 0, () => s.Limb(-0.9f, 3.9f, 0, -1.2f, 2.4f, 0, 0.7f, 0.6f, red));
		s.Fill(0, 6.6f, 0, 1.3f, 2, 0.6f, (x, y, z) => Math.Abs(x) <= (y < -0.8f ? (y + 2) * 1.1f : (2 - y) * 0.47f), (x, y, z) => steel);
	}
}
}
