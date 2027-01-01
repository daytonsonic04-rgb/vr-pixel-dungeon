// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid brute = new BruteBody();
	static readonly Moves bruteMoves = new BruteMoves(false), armouredBruteMoves = new BruteMoves(true);

	static partial void Sheet_brute(string key, int fx, int fy, ref CharLook l) {
		if (key != "brute") return;
		Give(ref l, brute);
		l.Scale = 0.9f; // the tall helmet makes him higher than his picture
		if (fx / 12 < 4) { l.Moves = fy == 0 ? bruteMoves : armouredBruteMoves; l.RestX = 0; } // not running, not dying
	}
}

/// Original (BruteSprite, ShieldedSprite; the same poses in both rows):
/// Idle 0 0 0 1 0 0 1 1 at 2 fps, 4 s: he stands still, and in frame 1 his eyes and snout come up by a pixel while the helmet, the arms and the
/// legs stay where they are: he lifts his muzzle under the heavy pot, sniffs, lowers it, and then does it again for longer.
/// Attack 2 3 0 at 12 fps, the blow counts after 0.25 s; the armoured one only 2 3, after 0.17 s. Frame 2: the far fist (R, +x) comes out in front as a
/// guard and the near fist (L, -x) is cocked, elbow out behind him. Frame 3: the near forearm is swung level across the chest to the front, a
/// heavy hook, while the far arm is drawn in. Feet, hips and helmet do not move.
/// He only fights close, always with that punch; his rage at 0 HP has the same pictures. So: one idle and one attack for both rows.
sealed class BruteMoves : Moves {
	static readonly Motion idle = new BruteIdle();
	public BruteMoves(bool armoured) { Idle = idle; Attack = new BruteAttack(armoured); }
}

/// The biggest of the gnolls: a hunched hyena man, all shoulders and arms, under a tall steel helmet, with a mane down his back.
/// Rows: 0 the brute, 1 the armoured one in a breastplate, pauldrons and a red tunic.
/// Frames: 0 1 idle, 2 3 striking, 4-7 running, 8-10 dying.
/// Good to know: torso turned more than about 35 degrees against the head pushes maneTop through the back of the cheek; the legs are so short that the hips
/// should sink no more than about 1 px; the armoured body is at the limit of 10000 triangles.
/// Parts (all are there in both rows, so a motion may name any; "empty": nothing to see in that row). R is at +x, L at -x; the fist that strikes is L.
///   legR shinR footR, legL shinL footL: short thick legs (stubby: Plant makes them shorter or longer). The hips are "body": move that and Plant the feet.
///   torso: belly, belt and all above it, turns at the hips. In it:
///     chest: barrel chest (or breastplate), for breathing with Size; arms and head do not move along, lift them a little too.
///       maneTop maneBack (in chest): the locks of the mane on the hump and down the back, roots at the spine; positive pitch: bristles up.
///     clothF clothB: front and back flap of the loincloth, or front and back of the red skirt; clothR clothL: its sides (empty in row 0). Hung at the belt:
///       negative pitch swings the lower edge forwards, positive roll swings it to -x.
///     tail1 tail2: root and tuft of the tail (positive pitch lifts it).
///     armR foreR handR, armL foreL handL: shoulder, elbow, fist. padR padL (in the arms): the pauldrons (empty in row 0), to lag or stay level.
///     head: face, eyes and snout. In it: helmet (the steel pot with its neck guard, can tip and slide), jaw (positive pitch opens it), nose (the tip,
///       for sniffing), lids (hidden: closed eyes; Show = 1 for a blink).
sealed class BruteBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift, Jaw;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 12, HeadBow = -10, Right = new Figure.Arm(6, 20, 38), Left = new Figure.Arm(6, 20, 38),
			RightLeg = new Figure.Leg(3, 7), LeftLeg = new Figure.Leg(-3, 7)
		};
		switch (frame) {
			case 1: p.HeadBow = -18; p.Bow = 10; p.Right.Out += 3; p.Left.Out += 3; break;
			case 2: // draws the fist back
				p.Bow = -2; p.Twist = -24; p.HeadTurn = 20; p.Jaw = 12; p.HeadBow = 0;
				p.Left = new Figure.Arm(-35, 22, 105); p.Right = new Figure.Arm(45, 12, 60);
				p.RightLeg.Swing = 18; p.LeftLeg.Swing = -18;
				break;
			case 3: // and punches straight ahead
				p.Bow = 24; p.Twist = 46; p.HeadTurn = -42; p.Jaw = 24; p.HeadBow = -24;
				p.Left = new Figure.Arm(108, 38, 0); p.Right = new Figure.Arm(-30, 26, 40);
				p.RightLeg.Swing = -26; p.LeftLeg.Swing = 30; p.Crouch = 0.4f;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.5f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.5f); break;
			case 8: // his knees give way
				p.Crouch = 1; p.Bow = 30; p.HeadBow = -4; p.Jaw = 10;
				p.RightLeg = new Figure.Leg(35, 10, 60); p.LeftLeg = new Figure.Leg(20, 10, 60); p.Right = new Figure.Arm(25, 20, 15); p.Left = new Figure.Arm(30, 24, 15);
				break;
			case 9:
				p.Crouch = 1.8f; p.Bow = 58; p.HeadBow = -32; p.Jaw = 16;
				p.RightLeg = new Figure.Leg(50, 14, 100); p.LeftLeg = new Figure.Leg(40, 14, 100); p.Right = new Figure.Arm(60, 24, 10); p.Left = new Figure.Arm(50, 28, 10);
				break;
			case 10: // flat on his belly
				p.Fall = 84; p.Lift = 3; p.Bow = 4; p.HeadBow = -76; p.Jaw = 6;
				p.RightLeg = new Figure.Leg(0, 20); p.LeftLeg = new Figure.Leg(0, 14); p.Right = new Figure.Arm(140, 45, 10); p.Left = new Figure.Arm(120, 50, 10);
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 22; p.HeadBow = -18;
		p.RightLeg = new Figure.Leg(swing * 1.2f, 4, swing < 0 ? 35 : 10); p.LeftLeg = new Figure.Leg(-swing * 1.2f, 4, swing > 0 ? 35 : 10);
		p.Right = new Figure.Arm(-swing * 1.2f, 18, 55);
		p.Left = new Figure.Arm(swing * 1.2f, 18, 55);
	}

	public override void Build(Sculptor s) {
		bool armour = s.Row == 1;
		int bare = -16 * s.Row; // colours of skin that the armour hides come from the first row
		var p = Of(s.Column);
		Ink cream = s.At(6, 9 + bare), tan = s.At(5, 6), shade = s.At(6, 5), lip = s.At(7, 7), glow = s.At(4, 8 + bare), coat = s.At(3, 8 + bare), red = s.At(1, 9 + bare),
			brown = s.At(4, 6), brow = s.At(5, 4), deep = s.At(3, 7), dark = s.At(10, 4), nose = s.At(10, 5), eye = s.At(6, 4);
		Ink steel = s.At(5, 1), plate = s.At(4, 1), dim = s.At(9, 1), iron = s.At(8, 0), rim = s.At(3, 1), crown = s.At(4, 0);
		Ink cloth = s.At(4, 12), bright = s.At(5, 13), wine = s.At(3, 12), tab = s.At(7, 8);

		var f = new Figure {
			LegLength = 4, HipGap = 2.2f, TorsoHeight = 6.8f, ShoulderWidth = 5, ArmLength = 5.8f, NeckHeight = -1.3f,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.3f, 2, 1.8f, coat);
		f.Shin = (t, side, l) => t.Limb(0, 0, 0.3f, 0, -l + 0.6f, 0, 1.3f, 1.2f, deep);
		f.Foot = (t, side) => {
			t.Box(0, 0.7f, 0.8f, 2.8f, 1.5f, 3.8f, dark, 0.5f);
			for (int i = -1; i <= 1; i++) t.Box(i, 0.5f, 2.9f, 0.6f, 0.8f, 0.8f, nose);
		};
		// painted on the belly and on the chest, two parts that each need their share
		void Muscles(Sculptor t) {
			// the chest muscles and the navel
			t.Painting = true;
			t.Box(0, 3.4f, 3.4f, 5.5f, 0.5f, 3, tan); t.Box(0, 4.4f, 3.6f, 0.5f, 2, 3, tan); t.Box(0, 1, 3.4f, 0.6f, 0.9f, 2, shade);
			// the spots of a hyena
			for (int side = -1; side <= 1; side += 2) {
				t.Ball(side * 3.4f, 4.8f, -3, 1, deep); t.Ball(side * 2.3f, 2.7f, -3.2f, 0.9f, deep); t.Ball(side * 3.9f, 1.5f, -1, 0.9f, deep);
			}
			t.Painting = false;
		}
		f.Torso = t => {
			// a thick waist and above it a chest as broad as a barrel
			t.Ball(0, 1.9f, 0, 4.1f, 3.4f, 3.5f, (x, y, z) => y < -1.8f ? Ink.None : armour ? dim : z > 0.8f && Math.Abs(x) < 3 ? Math.Abs(x) < 2.3f ? cream : tan : z < -1.5f ? brown : coat);
			if (!armour) Muscles(t);
			t.Push(); t.Move(0, 4.5f, 0); t.Bone("chest"); t.Move(0, -4.5f, 0);
			t.Ball(0, 5, -0.2f, 5.6f, 3.3f, 4, (x, y, z) => z > 1 && Math.Abs(x) < 3.9f && y < 2 ? Math.Abs(x) < 3.1f ? cream : tan : z < -1 ? brown : y > 1 ? glow : coat);
			if (!armour) Muscles(t);
			else {
				// breastplate, front and back, with a ridge and a seam
				t.Ball(0, 4.8f, 0, 5.5f, 3.6f, 4.5f, (x, y, z) => y < -2.6f ? dim : Math.Abs(x) < 0.6f && z > 0 ? steel : z < 0 ? Math.Abs(x) < 0.5f ? iron : dim : Math.Abs(x) > 3.5f ? dim : plate);
				// red tabs at the collar
				for (int side = -1; side <= 1; side += 2) t.Box(side * 2.1f, 5.6f, 3.7f, 1.4f, 1.8f, 1.6f, side < 0 ? tab : cloth, 0.3f);
			}
			// mane from the neck over the hump to the middle of the back
			Part(t, "maneTop", 0, 6.6f, -1.9f, () => { for (int side = -1; side <= 1; side += 2) Tuft(t, side * 1.5f, 6.6f, -2.2f, 1.9f, deep); Tuft(t, 0, 7, -2.6f, 2.2f, dark); });
			Part(t, "maneBack", 0, 4.6f, -3.1f, () => { for (int side = -1; side <= 1; side += 2) Tuft(t, side * 1.3f, 4.9f, -3.4f, 1.7f, deep); Tuft(t, 0, 5.3f, -3.6f, 2, dark); Tuft(t, 0, 3.5f, -3.7f, 1.7f, dark); });
			t.End(); t.Pop();
			if (!armour) {
				// belt and loincloth of dark hide
				t.Drum(0, 0, 0, 1.3f, 4.1f, 4.2f, deep, 0.86f);
				Part(t, "clothF", 0, 0, 3.1f, () => t.Box(0, -1, 3.1f, 3, 2, 0.9f, deep, 0.3f));
				Part(t, "clothB", 0, 0, -3.1f, () => t.Box(0, -1, -3.1f, 3.4f, 2, 0.9f, deep, 0.3f));
				t.Box(0, 0, 3.6f, 1.6f, 1.4f, 0.8f, brown, 0.2f);
			} else {
				t.Drum(0, 1.4f, 0, 1.6f, 4.4f, 4.5f, (x, y, z) => crown, 0.9f);
				for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3, 1.5f, 3.1f, 0.7f, steel); t.Ball(side * 3, 1.5f, -3.1f, 0.7f, steel); }
				// the skirt of the tunic in folds, in four quarters
				Skin folds = (x, y, z) => {
					if (y < -0.9f) return bright;
					if (x * x + z * z / 0.77f < 13) return cloth; // never seen
					double turn = Math.Atan2(z, x) / Math.PI * 7 + 0.5;
					return turn - Math.Floor(turn) < 0.3 ? wine : cloth;
				};
				void Quarter(Func<float, float, bool> mine) => t.Drum(0, -0.5f, 0, 2.8f, 5, 4.3f, (x, y, z) => mine(x, z) ? folds(x, y, z) : Ink.None, 0.88f);
				Part(t, "clothF", 0, 0.7f, 3, () => Quarter((x, z) => z >= Math.Abs(x) * 0.88f));
				Part(t, "clothB", 0, 0.7f, -3, () => Quarter((x, z) => -z >= Math.Abs(x) * 0.88f));
				Part(t, "clothR", 3.4f, 0.7f, 0, () => Quarter((x, z) => x > 0 && Math.Abs(z) < x * 0.88f));
				Part(t, "clothL", -3.4f, 0.7f, 0, () => Quarter((x, z) => x < 0 && Math.Abs(z) < -x * 0.88f));
			}
			// tail
			Part(t, "tail1", 0, 0.4f, -3.2f, () => {
				t.Limb(0, 0.4f, -3.2f, 0, -0.2f, -5, 0.9f, 0.8f, brown);
				Part(t, "tail2", 0, -0.2f, -5, () => t.Limb(0, -0.2f, -5, 0, -1.4f, -5.8f, 1.1f, 0.6f, dark));
			});
		};
		f.UpperArm = (t, side, l) => {
			t.Ball(0, -0.2f, 0, 2.5f, 2.3f, 2.5f, armour ? cloth : glow);
			t.Limb(0, -0.5f, 0, 0, -l, 0, 2, 1.6f, armour ? cloth : coat);
			if (!armour) return;
			t.Bone(side > 0 ? "padR" : "padL");
			t.Ball(side * 0.4f, 0.5f, 0, 2.9f, 2.1f, 2.9f, (x, y, z) => y < -0.9f ? iron : y > 0.9f ? steel : plate); // pauldron
			t.Ball(side * 1.2f, 2.3f, 0, 0.8f, steel);
			t.End();
		};
		f.Forearm = (t, side, l) => {
			t.Limb(0, 0, 0, 0, -l, 0, 1.6f, 1.5f, armour ? (Skin)((x, y, z) => z < 0.9f ? bright : red) : (x, y, z) => z < 0.9f ? coat : red);
			t.Ball(0, -l * 0.4f, 0, 1.9f, 1.5f, 1.9f, armour ? wine : red);
		};
		f.Hand = (t, side) => {
			t.Box(0, -0.4f, 0, 2.8f, 2.6f, 2.8f, brow, 1);
			for (int i = -1; i <= 1; i++) t.Box(i * 0.95f, -1.2f, 0.8f, 0.7f, 1.4f, 1.6f, dark); // knuckles
		};
		f.Head = t => {
			t.Move(0, 0, 2);
			// the face, framed by the fur of the cheeks
			t.Box(0, 2.6f, 0, 7.6f, 5, 6.6f, (x, y, z) => z > 1.2f && Math.Abs(x) < 3 ? y > 1 ? brow : tan : brown, 1.6f);
			for (int side = -1; side <= 1; side += 2) {
				t.Limb(side * 3.2f, 2.4f, 0.8f, side * 4, 0.4f, -0.4f, 1.3f, 0.6f, brown);
				t.Limb(side * 2.9f, 1.4f, -1.2f, side * 3.5f, -0.6f, -2.2f, 1.4f, 0.6f, deep);
			}
			t.Name('e', eye); t.Name('b', brow);
			t.Draw(Face.Front, "bbbbbbbbbbbb/beebbbbbbeeb/beebbbbbbeeb/.bb......bb.", -3, 4.5f, 0.5f);
			// snout and jaw with two fangs
			t.Limb(0, 1.7f, 2.5f, 0, 1.5f, 5.9f, 1.9f, 1.4f, (x, y, z) => y > 0.7f && Math.Abs(x) < 0.6f ? shade : tan);
			// the helmet: a tall steel pot with a dark rim and a guard down the neck
			t.Push(); t.Move(0, 5, -0.3f); t.Bone("helmet"); t.Move(0, -5, 0.3f);
			t.Box(0, 7.7f, -0.3f, 8, 7.2f, 8, (x, y, z) => {
				if (y > 3.1f) return crown;
				float w = Math.Abs(x);
				if (z < -2.6f) return w < 0.6f ? rim : w < 2.6f ? iron : dim;
				return w < 1.3f ? steel : w < 3.2f ? plate : dim;
			}, 2.8f);
			t.Box(0, 5.2f, -0.3f, 8, 2, 8, (x, y, z) => y < -0.4f ? iron : z < -2.6f ? Math.Abs(x) < 2.6f ? iron : dim : Math.Abs(x) < 1.3f ? steel : Math.Abs(x) < 3.2f ? plate : dim, 1);
			t.Box(0, 3, -3.6f, 7.6f, 3.6f, 1.4f, (x, y, z) => y < -1.2f ? rim : dim, 0.5f);
			t.End(); t.Pop();
			t.Push(); t.Move(0, 0.4f, 2.5f); t.Turn(0, p.Jaw); t.Bone("jaw");
			t.Box(0, -0.2f, 1.7f, 2.8f, 1.2f, 3.8f, lip, 0.5f);
			for (int side = -1; side <= 1; side += 2) t.Box(side * 1.2f, 0.6f, 2.9f, 0.6f, 1.3f, 0.7f, cream);
			t.End(); t.Pop();
			Part(t, "nose", 0, 2.1f, 6, () => t.Box(0, 2.3f, 6.7f, 2, 1.2f, 1.6f, nose, 0.3f));
			t.Push(); t.Move(0, 3.5f, 3.3f); t.Bone("lids", true); t.Box(-2, 0, 0.1f, 1.2f, 1.1f, 0.9f, brow); t.Box(2, 0, 0.1f, 1.2f, 1.1f, 0.9f, brow); t.End(); t.Pop();
			if (!armour) foreach (var none in new[] { "padR", "padL", "clothR", "clothL" }) { t.Bone(none); t.End(); } // empty, so that motions may name them in both rows
		};
		f.Build(s);
	}

	/// A moving part that turns round (x, y, z); what is drawn in it is placed as if it were none.
	static void Part(Sculptor s, string name, float x, float y, float z, Action draw) {
		s.Push(); s.Move(x, y, z); s.Bone(name); s.Move(-x, -y, -z); draw(); s.End(); s.Pop();
	}

	/// A lock of the mane, pointing up and back.
	static void Tuft(Sculptor s, float x, float y, float z, float l, Ink ink) => s.Limb(x, y - 0.3f, z + 0.3f, x * 1.2f, y + l * 0.3f, z - l, 1.2f, 0.5f, ink);
}
}
