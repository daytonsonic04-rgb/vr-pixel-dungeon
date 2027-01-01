// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid ghoul = new GhoulBody();

	static readonly Moves ghoulMoves = new GhoulMoves();

	static partial void Sheet_ghoul(string key, int fx, int fy, ref CharLook l) {
		if (key != "ghoul") return;
		Give(ref l, ghoul);
		if (fx < 10 * 12) { l.Moves = ghoulMoves; l.RestX = 0; } // crumpling and the heap keep their own frames
	}
}

/// Original (GhoulSprite, 12 x 14 px):
/// Idle 0 0 0 1 at 2 fps, 2 s: it stands hunched in a wide crouch, legs and head quite still, 1.5 s long. Then for half a second the back swells and
/// the shoulders draw back by a pixel, and the far arm (R) comes up off the knee, hand a pixel higher and further ahead: one slow, heavy breath.
/// Attack 0 8 9 at 12 fps, the blow lands at the end, 0.25 s: 0 the crouch; 8 back and shoulders swell as in the breath, the far arm lifts off the knee;
/// 9 that arm (R) shoots out straight ahead at the height of the chest, a claw at the throat. The near arm (L) stays low at the belt, the feet stay put.
/// It only fights close by: nothing from afar, no spell. Crumple 0 10 11 12 at 15 fps (falls and lies there until its partner raises it; then it
/// is simply idle again) and die 0 10 11 12 13 are shown frame by frame: For gives null for them.
sealed class GhoulMoves : Moves {
	public GhoulMoves() { Idle = new GhoulIdle(); Attack = new GhoulAttack(); }
}

/// An undead dwarf, gaunt and hunched: a big bald skull pushed forwards, long arms with claws, a dark kerchief round the neck
/// that hangs to a point on the bare chest, ribs and a backbone that show, torn brown trousers and grey feet.
/// Frames: 0 1 idle, 2-7 running, 8 9 clawing, 10-12 crumpling (and, backwards, rising again), 13 the heap that stays.
/// Moving parts (R is at +x, the arm that strikes in the original):
///   body: holds nothing itself, but all hangs on it: move it to sink, sway or lunge, and Plant both feet
///   legR shinR footR: thigh, shin with the torn hem, foot; the same with L
///   torso: turns the whole upper body at the hips, and the seat of the trousers, which is round, with it; in it
///     chest: belly, rib cage, hump, backbone, neck and collar, from the middle of the chest: for breathing (Size up to about 1.1, a few degrees);
///       arms and head do not hang on it, so lift them a little with it; in it
///       scarf: the point of the kerchief on the chest, hanging from the collar: negative pitch swings it away from the chest
///     armR foreR handR, in it clawsR (the three fingers with their nails, from the knuckles: negative pitch spreads them up and forwards,
///       positive curls them into the palm); the same with L
///     head (skull, eyes, upper jaw and the dark mouth inside), in it jaw (with the teeth, from its hinge: positive pitch opens, up to about 35)
/// Few parts on purpose: the kit makes every further part a hair larger, and with more the skull no longer looks like the approved one.
sealed class GhoulBody : Solid {
	struct Pose {
		public float Bow, Twist, HeadBow, HeadTurn, HeadLean, Jaw, Lift;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 28, HeadBow = -24, Right = new Figure.Arm(36, 14, 30), Left = new Figure.Arm(30, 14, 34),
			RightLeg = new Figure.Leg(36, 18, 54), LeftLeg = new Figure.Leg(26, 18, 48)
		};
		switch (frame) {
			case 1: p.Bow = 32; p.HeadBow = -26; p.Right = new Figure.Arm(42, 22, 36); p.Left = new Figure.Arm(36, 22, 40); break;
			case 2: Run(ref p, 1, 0); break;
			case 3: Run(ref p, 0.45f, 0.5f); break;
			case 4: Run(ref p, -0.45f, 0); break;
			case 5: Run(ref p, -1, 0); break;
			case 6: Run(ref p, -0.45f, 0.5f); break;
			case 7: Run(ref p, 0.45f, 0); break;
			case 8: // rears up, claws high
				p.Bow = 12; p.HeadBow = -8; p.Twist = 16; p.HeadTurn = -14; p.Jaw = 0.6f;
				p.Right = new Figure.Arm(128, 34, 42); p.Left = new Figure.Arm(62, 34, 62);
				p.RightLeg = new Figure.Leg(-4, 12, 34); p.LeftLeg = new Figure.Leg(42, 12, 46);
				break;
			case 9: // rakes forwards with both
				p.Bow = 36; p.HeadBow = -34; p.Twist = -18; p.HeadTurn = 14; p.Jaw = 1.2f;
				p.Right = new Figure.Arm(124, 4, 8); p.Left = new Figure.Arm(88, 14, 34);
				p.RightLeg = new Figure.Leg(44, 12, 44); p.LeftLeg = new Figure.Leg(-22, 12, 20);
				break;
			case 10: // the knees give way
				p.Bow = 34; p.HeadBow = -18; p.HeadLean = 8; p.Right = new Figure.Arm(36, 14, 10); p.Left = new Figure.Arm(34, 14, 10);
				p.RightLeg = new Figure.Leg(58, 16, 104); p.LeftLeg = new Figure.Leg(50, 16, 100);
				break;
			case 11: // on its knees
				p.Bow = 42; p.HeadBow = -18; p.HeadLean = 10; p.Right = new Figure.Arm(40, 16, 12); p.Left = new Figure.Arm(38, 16, 12);
				p.RightLeg = new Figure.Leg(44, 14, 134); p.LeftLeg = new Figure.Leg(38, 14, 128); p.Lift = 0.7f;
				break;
			case 12: // sunk down on its heels
				p.Bow = 60; p.HeadBow = -20; p.HeadLean = 12; p.Right = new Figure.Arm(78, 26, 10); p.Left = new Figure.Arm(72, 26, 10);
				p.RightLeg = new Figure.Leg(74, 20, 164); p.LeftLeg = new Figure.Leg(70, 20, 160); p.Lift = 0.9f;
				break;
			case 13: // a heap: folded over its knees, the skull on the floor
				p.Bow = 84; p.HeadBow = -12; p.HeadLean = 14; p.Right = new Figure.Arm(104, 24, 40); p.Left = new Figure.Arm(70, 30, 30);
				p.RightLeg = new Figure.Leg(84, 30, 174); p.LeftLeg = new Figure.Leg(80, 30, 170); p.Lift = 1.8f;
				break;
		}
		return p;
	}

	/// step: 1 right leg in front, -1 left leg in front.
	static void Run(ref Pose p, float step, float lift) {
		p.Bow = 28; p.HeadBow = -24; p.Twist = -10 * step; p.HeadTurn = 10 * step; p.HeadLean = 3 * step; p.Lift = lift; p.Jaw = 0.7f;
		p.RightLeg = new Figure.Leg(10 + 34 * step, 6, step > 0 ? 26 : 40); p.LeftLeg = new Figure.Leg(10 - 34 * step, 6, step < 0 ? 26 : 40);
		p.Right = new Figure.Arm(42 - 38 * step, 14, 34); p.Left = new Figure.Arm(42 + 38 * step, 14, 34);
	}

	const float LegLength = 5;
	/// How far the lowest point of a leg is below the hip.
	static float Reach(Figure.Leg l) {
		float knee = LegLength / 2 * Sculptor.Cos(l.Swing);
		return Math.Max(knee, knee + LegLength / 2 * Sculptor.Cos(l.Swing - l.Bend)) * Sculptor.Cos(l.Out);
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink rim = s.At(4, 1), bone = s.At(4, 2), skin = s.At(4, 3), black = s.At(6, 3), pale = s.At(2, 4), cloth = s.At(3, 4), worn = s.At(4, 4), hollow = s.At(5, 4),
			dim = s.At(3, 6), slate = s.At(1, 7), brown = s.At(3, 10), dark = s.At(7, 9), belt = s.At(2, 10), deep = s.At(7, 12), toe = s.At(1, 13);

		new Figure {
			LegLength = LegLength, HipGap = 1.7f, TorsoHeight = 4.6f, ShoulderWidth = 3.2f, ArmLength = 6,
			Crouch = LegLength - Math.Max(Reach(p.RightLeg), Reach(p.LeftLeg)), Lift = p.Lift,
			Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, HeadLean = p.HeadLean,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg,

			Thigh = (g, side, l) => g.Limb(0, 0, 0, 0, -l, 0, 1.5f, 1.35f, (x, y, z) => x * side > 0.7f ? dark : brown),
			Shin = (g, side, l) => {
				g.Limb(0, 0, 0, 0, -l + 0.6f, 0, 0.9f, 0.8f, slate);
				g.Drum(0, -0.4f, 0, 1.8f, 1.5f, 1.3f, (x, y, z) => y < -0.3f && ((int)Math.Floor(Math.Atan2(x, z) * 4 / Math.PI + 8) & 1) == 0 ? Ink.None : y < 0 ? belt : brown); // torn
			},
			Foot = (g, side) => {
				g.Box(0, 0.6f, 0.5f, 1.8f, 1.2f, 2.4f, slate, 0.5f);
				for (int i = -1; i <= 1; i++) g.Limb(i * 0.8f, 0.5f, 1.4f, i * 1.1f, 0.5f, 2.3f, 0.6f, 0.5f, toe);
			},

			Torso = g => {
				// trousers: they stay upright when the back bows
				g.Push(); g.Turn(0, -p.Bow * 0.7f);
				g.Ball(0, 0, 0, 3, 1.9f, 2.1f, (x, y, z) => y > 0.9f ? belt : x * x < 1 && z > 0 ? dark : brown);
				g.Pop();
				// a hollow belly, and a rib cage above it
				g.Push(); g.Move(0, 3.2f, -0.6f); g.Bone("chest"); g.Move(0, -3.2f, 0.6f);
				g.Ball(0, 1.6f, 0, 2.2f, 2, 1.5f, skin);
				g.Ball(0, 3.4f, -0.3f, 3, 2.1f, 2.2f, (x, y, z) => Math.Abs(x) > 1.2f && (y > -1.5f && y < -1 || y > -0.5f && y < 0 || z < 0 && y > 0.5f && y < 1) ? hollow : skin);
				g.Ball(0, 4.2f, -1, 2.5f, 1.5f, 2, skin); // the hump
				for (int i = 0; i < 4; i++) g.Ball(0, 1.3f + i * 1.25f, i == 0 ? -1.8f : i == 2 ? -2.8f : -2.4f, 0.6f, 0.45f, 0.7f, slate); // backbone
				// the kerchief: round the neck, and its point on the chest
				g.Limb(0, 3.8f, 0.4f, 0, 5, 1.2f, 1.4f, 1.3f, dim);
				g.Ball(0, 4.7f, 0.5f, 2.7f, 1.1f, 2.5f, cloth);
				g.Push(); g.Move(0, 4.4f, 1.6f); g.Bone("scarf"); g.Move(0, -4.4f, -1.6f);
				g.Drum(0, 2.9f, 1.3f, 3.6f, 0.5f, 2.6f, (x, y, z) => Math.Abs(x) < 0.7f + y * 0.6f ? worn : cloth, 0.55f);
				g.End(); g.Pop();
				g.End(); g.Pop();
			},

			UpperArm = (g, side, l) => { g.Ball(0, 0, 0, 1.4f, pale); g.Limb(0, 0, 0, 0, -l, 0, 1.05f, 0.8f, skin); },
			Forearm = (g, side, l) => {
				g.Ball(0, 0, -0.2f, 1, dim);
				g.Limb(0, 0, 0, 0, -l, 0, 0.85f, 0.95f, (x, y, z) => z > l * 0.55f ? slate : dim);
			},
			Hand = (g, side) => {
				g.Ball(0, -0.2f, 0, 1.2f, 1, 0.9f, slate);
				g.Push(); g.Move(0, -0.7f, 0.1f); g.Bone(side > 0 ? "clawsR" : "clawsL"); g.Move(0, 0.7f, -0.1f);
				for (int i = -1; i <= 1; i++) {
					g.Limb(i * 0.9f, -0.7f, 0.1f, i * 1.1f, -1.5f, 0.5f, 0.6f, 0.55f, slate);
					g.Limb(i * 1.1f, -1.6f, 0.6f, i * 1.1f, -2, 1.3f, 0.5f, 0.4f, pale);
				}
				g.End(); g.Pop();
			},

			Head = g => {
				g.Move(0, -0.2f, 2);
				// jaw, hanging open by p.Jaw
				g.Name('d', deep);
				g.Push(); g.Move(0, 1.1f - p.Jaw, -0.4f); g.Bone("jaw"); g.Move(0, p.Jaw - 1.1f, 0.4f);
				g.Box(0, 0.5f - p.Jaw, 1, 3.6f, 1.4f, 3.4f, (x, y, z) => p.Jaw <= 0.3f && y > 0.4f ? Ink.None : p.Jaw <= 0.3f && y > 0 && Math.Abs(x) < 1.2f && z < 1 ? black : skin, 0.6f); // cut off under the cheeks, dark inside
				if (p.Jaw <= 0.3f) g.Draw(Face.Front, "d.dd.d", -1.5f, 0.75f, 0.5f); // teeth
				g.End(); g.Pop();
				if (p.Jaw > 0.3f) g.Box(0, 1, 1, 3, 1 + p.Jaw, 3, black, 0.4f);
				g.Ball(0, 3.1f, 0, 3.1f, 2.8f, 3.2f, (x, y, z) => y > 0.9f ? bone : y > 0.1f ? rim : skin);
				g.Box(0, 1.6f, 1.2f, 4.4f, 1.5f, 3.4f, skin, 0.6f); // cheekbones
				if (s.Column == 0) g.Box(0, 0.65f, 0.7f, 2.8f, 0.7f, 2.8f, black); // the mouth, inside the jaw until a motion opens that
				g.Name('#', s.Column >= 10 ? deep : black); // the light goes out of its eyes when it falls
				g.Name('h', hollow);
				g.Draw(Face.Front, ".hh..hh./.##..##./.##..##./.hhddhh.", -2, 3.6f, 0.5f, 99, 0);
			}
		}.Build(s);
	}
}
}
