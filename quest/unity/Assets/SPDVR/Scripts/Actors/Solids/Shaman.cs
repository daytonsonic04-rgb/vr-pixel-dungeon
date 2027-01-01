// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid shaman = new ShamanBody();
	static readonly Moves shamanMoves = new ShamanMoves();

	static partial void Sheet_shaman(string key, int fx, int fy, ref CharLook l) {
		if (key != "shaman") return;
		Give(ref l, shaman);
		if (fx < 8 * 12) { l.Moves = shamanMoves; l.RestX = 0; } // not when dying
	}
}

/// Original (ShamanSprite, all rows alike):
/// Idle 0 0 0 1 0 0 1 1 at 2 fps, 4 s: it stands hunched and quite still; in 1 only the head moves: the mask comes up by a pixel and the neck shows, as
/// if it peered or sniffed over something. First a short look (half a second), a second later a long one (a whole second). Arms, body and legs stay.
/// Attack 2 3 0 at 12 fps, 0.25 s, the blow lands at the end. 2: both elbows lift and both dark paws go out to the sides, away from the chest. 3: the near arm
/// (armL here) sweeps flat across the chest, its paw at the far side, the other arm is behind the body. Head and feet stay. 0: back at rest.
/// Zap: the same three frames (attack.clone), but the bolt in the colour of its mask leaves at once. Used whenever the target is not beside it; beside it, it claws.
sealed class ShamanMoves : Moves {
	public ShamanMoves() { Idle = new ShamanIdle(); Attack = new ShamanAttack(); Zap = new ShamanZap(); }
}

/// A hunched hyena man behind a big carved mask: a gilded brow and muzzle, a painted band round two black eye holes, tied on with a
/// strap behind. Pale chest, tan arms with dark paws, a mane down the back and a tail. It has no staff: it casts with its paws.
/// Rows: the paint of the mask, 0 red, 1 blue, 2 purple, 3 grey (vault).
/// Frames: 0 1 idle, 2 arms spread to gather the spell, 3 throwing it forwards, 4-7 running, 8-10 dying.
/// Parts (R is at +x; the original's near, striking arm is L):
/// torso: all above the hips. In it:
///   head: skull, strap and the carved mask with its eyes and muzzle; on it earR earL, and mane, the four tufts from crown to nape.
///   chest: the whole trunk without arms, for breathing with Size; its pivot is its middle. ruff: the two tufts on the back. tail1 tail2: root and dark tip.
///   armR foreR handR clawsR, armL foreL handL clawsL: shoulder, elbow, wrist, and the three clawed fingers together (Size x spreads them, negative pitch brings them forwards).
/// legR shinR footR, legL shinL footL: short bent legs, feet level (Plant them).
/// Hidden, in the body's space: bolt, the gathered spell before the chest at (0, 8, 11), a ball with spikes in the paint of the mask; sparkR sparkL, small ones
///   at (6, 4, 5) and (-6, 4, 5): bring a paw to a point with Reach and Move its spark by the same way.
/// Not more parts than these, please: each part is drawn a little larger than the one before, and with more of them the body at rest no longer looks as approved.
sealed class ShamanBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
		/// Fingers: 0 hanging relaxed, 1 spread out.
		public float Spread;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 16, HeadBow = -12, Right = new Figure.Arm(14, 20, 40), Left = new Figure.Arm(14, 20, 40),
			RightLeg = new Figure.Leg(4, 5), LeftLeg = new Figure.Leg(-4, 5)
		};
		switch (frame) {
			case 1: p.HeadBow = -23; p.Bow = 14; p.Right.Raise = p.Left.Raise = 20; break;
			case 2: // gathers the spell, arms wide
				p.Bow = 2; p.HeadBow = -10; p.Spread = 1;
				p.Right = new Figure.Arm(40, 78, 45); p.Left = new Figure.Arm(40, 78, 45);
				p.RightLeg.Swing = 12; p.LeftLeg.Swing = -14;
				break;
			case 3: // throws it
				p.Bow = 24; p.Twist = 22; p.HeadTurn = -20; p.HeadBow = -20; p.Spread = 1;
				p.Left = new Figure.Arm(112, 2, 0); p.Right = new Figure.Arm(70, 14, 45);
				p.RightLeg = new Figure.Leg(-28, 3, 10); p.LeftLeg = new Figure.Leg(30, 3, 10); p.Crouch = 0.4f;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.6f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.6f); break;
			case 8: // knees give way
				p.Crouch = 1; p.Bow = 34; p.HeadBow = -14;
				p.RightLeg = new Figure.Leg(35, 10, 60); p.LeftLeg = new Figure.Leg(20, 10, 60); p.Right = new Figure.Arm(30, 15, 15); p.Left = new Figure.Arm(30, 15, 15);
				break;
			case 9:
				p.Crouch = 2; p.Bow = 60; p.HeadBow = -36;
				p.RightLeg = new Figure.Leg(50, 14, 100); p.LeftLeg = new Figure.Leg(40, 14, 100); p.Right = new Figure.Arm(60, 22, 10); p.Left = new Figure.Arm(55, 22, 10);
				break;
			case 10: // flat on its belly, the mask still up
				p.Fall = 84; p.Lift = 2.6f; p.Bow = 4; p.HeadBow = -76; p.Spread = 1;
				p.RightLeg = new Figure.Leg(0, 20); p.LeftLeg = new Figure.Leg(0, 14); p.Right = new Figure.Arm(150, 42, 10); p.Left = new Figure.Arm(135, 48, 10);
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 24; p.HeadBow = -20;
		p.RightLeg = new Figure.Leg(swing * 1.2f, 3, swing < 0 ? 35 : 10); p.LeftLeg = new Figure.Leg(-swing * 1.2f, 3, swing > 0 ? 35 : 10);
		p.Right = new Figure.Arm(-swing * 1.3f, 18, 50); p.Left = new Figure.Arm(swing * 1.3f, 18, 50);
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		Ink black = s.At(4, 0), soot = s.At(5, 1), brown = s.At(3, 4), back = s.At(3, 3), fur = s.At(5, 2), shade = s.At(4, 5), mane = s.At(4, 2),
			grey = s.At(5, 5), chest = s.At(6, 8), cream = s.At(4, 8), claw = s.At(8, 9);

		var f = new Figure {
			LegLength = 3.2f, HipGap = 2, TorsoHeight = 4.6f, ShoulderWidth = 3.7f, ArmLength = 5, NeckHeight = -0.8f,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.3f, 1.6f, 1.2f, brown);
		f.Shin = (t, side, l) => t.Limb(0, 0, 0.3f, 0, -l + 0.6f, 0, 1.1f, 0.9f, brown);
		f.Foot = (t, side) => t.Box(0, 0.6f, 0.9f, 2.2f, 1.3f, 3.4f, black, 0.5f);
		f.Torso = t => {
			t.Push(); t.Move(0, 2.3f, 0); t.Bone("chest"); t.Move(0, -2.3f, 0);
			t.Ball(0, 2.3f, 0, 3.9f, 3.7f, 3.3f, (x, y, z) => y < -2.4f ? brown : z > 0.8f && Math.Abs(x) < 2.8f ? y > 1.4f ? cream : chest
				: z > 0 ? grey : z < -1 && Math.Abs(x) < 2 ? back : fur);
			t.Painting = true; // the spots of a hyena
			for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3.4f, 1.4f, -1.4f, 0.8f, back); t.Ball(side * 2.5f, 3.2f, -2.7f, 0.8f, back); t.Ball(side * 2.5f, 0.4f, -2.5f, 0.7f, back); }
			t.Painting = false;
			t.End(); t.Pop();
		};
		f.UpperArm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.5f, 1.2f, fur);
		f.Forearm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.2f, 1.1f, (x, y, z) => z > l * 0.5f ? mane : shade);
		f.Hand = (t, side) => {
			t.Ball(0, -0.3f, 0, 1.3f, brown);
			float a = 0.9f + p.Spread * 0.2f, b = 1.1f + p.Spread * 0.9f;
			string k = side > 0 ? "R" : "L";
			t.Push(); t.Move(0, -1, 0.3f); t.Bone("claws" + k);
			for (int i = -1; i <= 1; i++) t.Limb(i * a, 0, 0, i * b, -1.2f, 0.6f - p.Spread * 0.5f, 0.6f, 0.5f, soot);
			t.End(); t.Pop();
		};
		f.Head = t => {
			t.Move(0, 0, 0.8f);
			// the head behind the mask, a strap round it
			t.Box(0, 3.3f, -0.6f, 7.4f, 6.2f, 6.4f, (x, y, z) => Math.Abs(y - 0.6f) < 0.6f ? soot : z > 1.6f && y < 0 ? grey : z < -2 && Math.Abs(x) < 2 ? back
				: y > 2.2f ? fur : z < -1.6f ? mane : y < -1.6f ? shade : fur, 2);
			t.Push(); t.Move(0, 0, 2.6f); Mask(t, s); t.Pop();
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.6f, 6.7f, -0.8f); t.Turn(side * 15, 0, side * 14);
				t.Bone(side > 0 ? "earR" : "earL");
				t.Ball(0, 0.8f, 0, 1.3f, 1.9f, 0.9f, black);
				t.Painting = true; t.Ball(0, 0.7f, 0.9f, 0.8f, 1.2f, 0.5f, shade); t.Painting = false;
				t.End();
				t.Pop();
			}
			t.Push(); t.Move(0, 4.5f, -2); t.Bone("mane"); t.Move(0, -4.5f, 2);
			Tuft(t, 6.1f, 0, 1.3f, brown); Tuft(t, 5.5f, -2.2f, 1.7f, brown); Tuft(t, 3.7f, -3.4f, 1.9f, brown); Tuft(t, 1.9f, -3.4f, 1.7f, brown);
			t.End(); t.Pop();
		};
		Assemble(s, f, t => {
			t.Push(); t.Move(0, 0.7f, -2.3f); t.Bone("tail1");
			t.Limb(0, 0, 0, 0, -0.1f, -0.5f, 0.9f, 0.9f, fur); // its root, inside the body
			t.Limb(0, -0.1f, -0.5f, 0, -0.5f, -2.3f, 0.9f, 0.8f, fur);
			t.Move(0, -0.5f, -2.3f); t.Bone("tail2");
			t.Limb(0, 0, 0, 0, -1.1f, -1, 1, 0.6f, soot);
			t.End(); t.End(); t.Pop();
			t.Push(); t.Move(0, 3.4f, -2.4f); t.Bone("ruff"); t.Move(0, -3.4f, 2.4f);
			Tuft(t, 4.6f, -2.6f, 2, brown); Tuft(t, 2.8f, -2.9f, 1.6f, brown);
			t.End(); t.Pop();
		});
		s.Push(); s.Move(0, 8, 11); s.Bone("bolt", true); Star(s, 1.7f, 3.2f, s.At(7, 2), s.At(9, 2)); s.End(); s.Pop();
		for (int side = -1; side <= 1; side += 2) { s.Push(); s.Move(side * 6, 4, 5); s.Bone(side > 0 ? "sparkR" : "sparkL", true); Star(s, 0.9f, 1.9f, s.At(7, 2), s.At(9, 2)); s.End(); s.Pop(); }
	}

	/// The same skeleton as Figure.Build, in another order: every part is drawn a little larger than those before it, so the mask with its fine
	/// lines comes first and the plain legs last; otherwise the body at rest would not look as it did without parts.
	static void Assemble(Sculptor s, Figure f, Action<Sculptor> back) {
		s.Push();
		s.Move(0, f.Lift, 0); s.Turn(f.Turned, f.Fall); s.Move(0, f.LegLength - f.Crouch, 0);
		s.Push();
		s.Turn(f.Twist, f.Bow, f.Lean);
		s.Bone("torso");
		s.Push();
		s.Move(0, f.TorsoHeight + f.NeckHeight, 0); s.Turn(f.HeadTurn, f.HeadBow, f.HeadLean);
		s.Bone("head"); f.Head(s); s.End();
		s.Pop();
		s.Push(); f.Torso(s); s.Pop();
		back(s);
		for (int side = -1; side <= 1; side += 2) {
			var a = side > 0 ? f.RightArm : f.LeftArm; string k = side > 0 ? "R" : "L"; float half = f.ArmLength / 2;
			s.Push();
			s.Move(side * f.ShoulderWidth, f.TorsoHeight - 0.8f, 0); s.Turn(0, -a.Raise, -side * a.Out);
			s.Bone("arm" + k); f.UpperArm(s, side, half);
			s.Move(0, -half, 0); s.Turn(0, -a.Bend);
			s.Bone("fore" + k); f.Forearm(s, side, half);
			s.Move(0, -half, 0);
			s.Bone("hand" + k); f.Hand(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.End();
		s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			var l = side > 0 ? f.RightLeg : f.LeftLeg; string k = side > 0 ? "R" : "L"; float half = f.LegLength / 2;
			s.Push();
			s.Move(side * f.HipGap, 0, 0); s.Turn(0, -l.Swing, -side * l.Out);
			s.Bone("leg" + k); f.Thigh(s, side, half);
			s.Move(0, -half, 0); s.Turn(0, l.Bend);
			s.Bone("shin" + k); f.Shin(s, side, half);
			s.Move(0, -half, 0); s.Turn(0, l.Swing - l.Bend); // feet stay level
			s.Bone("foot" + k); f.Foot(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Pop();
	}

	/// A bent shield, its chin at y = 0 and its brow at 8, with a carved muzzle. The pixels are those of the turned original, mirrored at its ridge.
	static void Mask(Sculptor t, Sculptor s) {
		Ink gold = s.At(7, 1), old = s.At(10, 1), paint = s.At(7, 2), edge = s.At(10, 2), deep = s.At(6, 3), rim = s.At(11, 2), ridge = s.At(9, 2), hole = s.At(7, 3),
			pale = s.At(7, 5), cheek = s.At(10, 5), chin = s.At(11, 6);
		const float H = 4;
		t.Fill(0, H, 0.6f, 4.5f, H, 2.6f, (x, y, z) => {
			float a = Math.Abs(x), wide = y > 3.2f ? 3.9f : y > -0.8f ? 4.4f : 4.4f + (y + 0.8f) * 0.65f, front = 2 - a * a * 0.11f;
			bool eye = Hole(a, y);
			return a <= wide && z <= (eye ? front - 0.5f : front) && z > front - 2;
		}, (x, y, z) => {
			float a = Math.Abs(x);
			if (y > 3) return a > 3 ? old : gold;
			if (Hole(a, y)) return hole;
			if (y > -0.5f) return a < 0.8f ? ridge : a > 3.7f ? rim : y > 2.25f ? a > 3.1f ? deep : paint : y < 0.25f ? edge : a > 3.4f ? deep : paint;
			return y < -2.8f ? old : a > 3.1f ? old : a > 2.3f ? cheek : pale;
		});
		// a brow that stands out over the eyes
		for (int side = -1; side <= 1; side += 2) t.Limb(0, 2 * H - 0.5f, 2.3f, side * 3.6f, 2 * H - 0.3f, 1, 0.7f, 0.6f, gold);
		// muzzle and nose
		t.Limb(0, 2.6f, 2, 0, 2, 3.7f, 1.6f, 1.3f, (x, y, z) => y > 0.8f && Math.Abs(x) < 0.8f ? ridge : y < -0.7f ? chin : pale);
		t.Box(0, 2.6f, 4.7f, 2.5f, 1.2f, 1.2f, hole, 0.3f);
	}
	static bool Hole(float a, float y) => y > 0.75f && y < 2.25f && a > 0.9f && a < 3.4f;

	/// A lock of the mane, pointing up and back.
	static void Tuft(Sculptor s, float y, float z, float l, Ink ink) => s.Limb(0, y - 0.3f, z + 0.3f, 0, y + l * 0.6f, z - l, 1.2f, 0.5f, ink);

	/// The spell: a ball with six spikes.
	static void Star(Sculptor s, float ball, float reach, Ink ink, Ink tip) {
		for (int k = -1; k <= 1; k += 2) {
			s.Limb(0, 0, 0, k * reach, 0, 0, ball * 0.6f, 0.3f, tip); s.Limb(0, 0, 0, 0, k * reach, 0, ball * 0.6f, 0.3f, tip); s.Limb(0, 0, 0, 0, 0, k * reach, ball * 0.6f, 0.3f, tip);
		}
		s.Ball(0, 0, 0, ball, ink);
	}
}
}
