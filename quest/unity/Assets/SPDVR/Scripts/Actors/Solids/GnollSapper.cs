// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid gnollSapper = new GnollSapperBody();
	static readonly Moves gnollSapperMoves = new GnollSapperMoves();

	static partial void Sheet_gnoll_sapper(string key, int fx, int fy, ref CharLook l) {
		if (key != "gnoll_sapper") return;
		Give(ref l, gnollSapper);
		if (fx / 12 < 8) { l.Moves = gnollSapperMoves; l.RestX = 0; }
	}
}

/// Original (GnollSapperSprite, GnollSapper, GnollGeomancer.doRockThrowAttack and prepRockFallAttack), 12 x 15 px:
/// Idle 0 0 0 1 0 0 1 1 at 2 fps (4 s): it stands stooped, arms hanging, and lifts its snout by a pixel with the mouth a little open: once briefly
/// (at 1.5 s) and once for a whole second (at 3 s). It sniffs the air or yaps. Body, arms and legs keep still.
/// Attack 2 3 0 at 12 fps (0.25 s, the blow lands at its end): first the far fist (R) goes out in front while the near one (L) is drawn back at the hip;
/// then the near arm (L) sweeps across in front of the belly to the other side while the far one is pulled back. Two heavy low punches. Snout level.
/// From afar it does not come closer. It makes a boulder that lies somewhere in the cave fly at the hero, or lets rocks fall from the ceiling round him;
/// the original plays the attack frames for both, but here it is a motion of its own: a command to the stones. The boulder leaves as the frames begin.
/// Nothing leaves its own hands, and the satchel stays shut. The frames of zap are the same too; the game never plays them.
sealed class GnollSapperMoves : Moves {
	public GnollSapperMoves() { Idle = new GnollSapperIdle(); Attack = new GnollSapperAttack(); Zap = new GnollSapperZap(); }
	// Moves.For does what is needed: an attack that is meant for something further than one cell away is the command to the stones
}

/// A stooping grey-brown hyena man with the big shoulders and paws of a miner: long snout, a mane down to the tail, and a broad
/// leather strap from one shoulder to a satchel of stones on the other hip.
/// Frames: 0 1 idle, 2 3 striking or throwing overarm, 4-7 running, 8-10 dying.
/// Moving parts (R at +x; L, at -x, is the near arm of the original and strikes hardest). Nothing is in "body" itself.
///   legR shinR footR, legL shinL footL: stubby, hold them with Plant.
///   torso (pivot at the hips): trunk, hump and strap. In it all the rest:
///   armR foreR handR, armL foreL handL (shoulder, elbow, fist). Outwards is roll > 0 for L, < 0 for R; overhead they need about 25 of that to pass the head.
///   fingersR fingersL, in the hands: three claws. pitch > 0 curls them to a fist, < 0 spreads them.
///   head (pivot at the neck): skull, upper snout, eyes. In it:
///     jaw (pitch > 0 opens it, 32 is wide; dark inside), earR earL (pitch < 0 lays them back),
///     crest1 crest2 crest3: locks from the brow to the nape (pitch > 0 raises them, < 0 flattens them),
///     lids: hidden; closed eyelids, Show = 1 for a blink.
///   tail1, in it tail2, the dark tip: pitch > 0 lifts, yaw wags.
///   mane1 mane2 mane3: locks down the back from the shoulders (pitch < 0: they stand straight out, bristling; > 0: they lie up against the back).
///   satchel: hangs by its upper edge in front of the hip at -x (pitch < 0 swings it out forwards, roll sideways). In it stone1 (the big one, at the
///     outer side) and stone2, which look out of it and can hop up (Move y).
sealed class GnollSapperBody : Solid {
	struct Pose {
		public float Crouch, Bow, Twist, HeadBow, HeadTurn, Fall, Lift, Jaw;
		public Figure.Arm Right, Left;
		public Figure.Leg RightLeg, LeftLeg;
	}

	static Pose Of(int frame) {
		var p = new Pose {
			Bow = 24, HeadBow = -22, Right = new Figure.Arm(26, 16, 30), Left = new Figure.Arm(26, 16, 30),
			RightLeg = new Figure.Leg(8, 6, 8), LeftLeg = new Figure.Leg(-6, 6, 8)
		};
		switch (frame) {
			case 1: p.HeadBow = -32; p.Bow = 21; p.Right.Raise = p.Left.Raise = 30; break; // sniffs the air
			case 2: // winds up
				p.Bow = 4; p.Twist = -26; p.HeadTurn = 22; p.HeadBow = -4; p.Jaw = 14;
				p.Left = new Figure.Arm(150, 22, 45); p.Right = new Figure.Arm(55, 20, 30);
				p.RightLeg.Swing = 18; p.LeftLeg.Swing = -20;
				break;
			case 3: // strikes
				p.Bow = 34; p.Twist = 30; p.HeadTurn = -26; p.HeadBow = -32; p.Jaw = 24; p.Crouch = 0.4f;
				p.Left = new Figure.Arm(92, 0, 5); p.Right = new Figure.Arm(-25, 25, 35);
				p.RightLeg.Swing = -28; p.LeftLeg.Swing = 32;
				break;
			case 4: Run(ref p, 30, 0); break;
			case 5: Run(ref p, 10, 0.6f); break;
			case 6: Run(ref p, -30, 0); break;
			case 7: Run(ref p, -10, 0.6f); break;
			case 8:
				p.Crouch = 1; p.Bow = 42; p.HeadBow = -16; p.Jaw = 10;
				p.RightLeg = new Figure.Leg(35, 10, 60); p.LeftLeg = new Figure.Leg(20, 10, 60);
				p.Right = new Figure.Arm(35, 15, 15); p.Left = new Figure.Arm(30, 15, 15);
				break;
			case 9:
				p.Crouch = 2; p.Bow = 66; p.HeadBow = -40; p.Jaw = 14;
				p.RightLeg = new Figure.Leg(50, 14, 100); p.LeftLeg = new Figure.Leg(40, 14, 100);
				p.Right = new Figure.Arm(65, 25, 10); p.Left = new Figure.Arm(55, 25, 10);
				break;
			case 10: // flat on its belly
				p.Fall = 84; p.Lift = 2.6f; p.Bow = 4; p.HeadBow = -80; p.Jaw = 6;
				p.RightLeg = new Figure.Leg(0, 20); p.LeftLeg = new Figure.Leg(0, 14);
				p.Right = new Figure.Arm(150, 45, 10); p.Left = new Figure.Arm(130, 50, 10);
				break;
		}
		return p;
	}

	static void Run(ref Pose p, float swing, float crouch) {
		p.Crouch = crouch; p.Bow = 32; p.HeadBow = -30;
		p.RightLeg = new Figure.Leg(swing * 1.2f, 3, swing < 0 ? 35 : 10); p.LeftLeg = new Figure.Leg(-swing * 1.2f, 3, swing > 0 ? 35 : 10);
		p.Right = new Figure.Arm(20 - swing * 1.3f, 14, 40); p.Left = new Figure.Arm(20 + swing * 1.3f, 14, 40);
	}

	public override void Build(Sculptor s) {
		var p = Of(s.Column);
		// the fur, from the darkest to the lightest
		Ink dark = s.At(4, 0), deep = s.At(3, 4), rim = s.At(6, 1), shade = s.At(4, 2), coat = s.At(5, 2), shine = s.At(4, 8);
		Ink eye = s.At(6, 4), face = s.At(7, 5), fold = s.At(6, 5), nose = s.At(10, 5), lip = s.At(7, 7), belly = s.At(6, 8);
		Ink strap = s.At(7, 9), leather = s.At(5, 11), stone = fold, pebble = face;

		var f = new Figure {
			LegLength = 3.4f, HipGap = 2, TorsoHeight = 5.4f, ShoulderWidth = 3.9f, ArmLength = 5.4f, NeckHeight = -1,
			Crouch = p.Crouch, Bow = p.Bow, Twist = p.Twist, HeadBow = p.HeadBow, HeadTurn = p.HeadTurn, Fall = p.Fall, Lift = p.Lift,
			RightArm = p.Right, LeftArm = p.Left, RightLeg = p.RightLeg, LeftLeg = p.LeftLeg
		};
		f.Thigh = (t, side, l) => t.Limb(0, 0.4f, 0, 0, -l, 0.3f, 1.7f, 1.3f, coat);
		f.Shin = (t, side, l) => t.Limb(0, 0, 0.3f, 0, -l + 0.6f, 0, 1.2f, 1, deep);
		f.Foot = (t, side) => t.Box(0, 0.65f, 0.8f, 2.4f, 1.3f, 3.4f, dark, 0.5f);
		// what hangs on the trunk
		Action<Sculptor> hoop = t => {
			// the strap lies round the body like a hoop, from the shoulder at +x to the hip at -x
			const float GX = 4.6f, GY = 4.3f, GZ = 4;
			t.Fill(0, 2.3f, 0, GX, GY, GZ, (x, y, z) => x * x / (GX * GX) + y * y / (GY * GY) + z * z / (GZ * GZ) <= 1 && Math.Abs(y * 0.77f - x * 0.64f) < 1, (x, y, z) => strap);
		}, bag = t => {
			// the satchel, with stones looking out of it
			t.Move(-3, 1.3f, 3); t.Turn(-32, -20);
			t.Move(0, 1, -0.8f); t.Bone("satchel"); t.Move(0, -1, 0.8f);
			t.Move(-0.8f, 1.7f, 0.2f); t.Bone("stone1"); t.Ball(0, 0, 0, 1.2f, stone); t.Move(0.8f, -1.7f, -0.2f); Inside(t); t.End();
			t.Move(1.7f, -0.1f, 0); t.Bone("stone2"); t.Ball(0, 0, 0, 1, pebble); t.Move(-0.9f, -1.6f, -0.2f); Inside(t); t.End();
			t.Move(-0.9f, -1.6f, -0.2f);
			t.Box(0, 0, 0, 3.4f, 2.4f, 2, (x, y, z) => y > 0.2f ? strap : leather, 0.5f);
			t.Box(0, 0.2f, 1, 1, 1, 0.8f, shine); // its buckle
			t.End();
		}, tail = t => {
			t.Move(0, 0.6f, -2.8f); t.Bone("tail1");
			t.Limb(0, 0, 0, 0, -0.8f, -1.8f, 0.9f, 0.9f, rim);
			if (s.Rigged) { t.Push(); t.Move(0, -0.6f, 2.8f); t.Painting = true; hoop(t); t.Painting = false; t.Pop(); } // where the strap runs over it
			t.Move(0, -0.8f, -1.8f); t.Bone("tail2");
			t.Limb(0, 0, 0, 0, -1.4f, -0.7f, 1.1f, 0.6f, dark);
			t.End(); t.Move(0, 0.8f, 1.8f); t.End(); t.Move(0, -0.6f, 2.8f);
			Tuft(t, "mane1", 5.2f, -3, 1.8f, deep, hoop); Tuft(t, "mane2", 3.2f, -3.1f, 1.6f, deep, hoop); Tuft(t, "mane3", 1.5f, -2.9f, 1.3f, deep, hoop);
		};
		f.Torso = t => {
			const float RX = 3.9f, RY = 3.8f, RZ = 3.3f;
			t.Ball(0, 2.3f, 0, RX, RY, RZ, (x, y, z) => y < -2.4f ? deep : z > 0.8f && Math.Abs(x) < 2.8f ? y < -1.4f ? face : belly : z < -1.5f && Math.Abs(x) < 2 ? rim : coat);
			t.Ball(0, 4, -0.9f, 3.6f, 2.2f, 2.7f, (x, y, z) => z > 1 ? coat : rim); // the hump of its shoulders
			// spots on its flanks
			t.Painting = true;
			for (int side = -1; side <= 1; side += 2) { t.Ball(side * 3.4f, 1.6f, -1.6f, 0.8f, shade); t.Ball(side * 2.4f, 0.9f, -2.7f, 0.8f, shade); }
			t.Painting = false;
			if (!s.Rigged) { t.Push(); tail(t); t.Pop(); }
			hoop(t);
			if (!s.Rigged) bag(t);
		};
		f.UpperArm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.8f, 1.4f, (x, y, z) => z < 0.2f ? shine : coat);
		f.Forearm = (t, side, l) => t.Limb(0, 0, 0, 0, -l, 0, 1.4f, 1.4f, (x, y, z) => z > l * 0.6f ? deep : rim);
		f.Hand = (t, side) => {
			t.Ball(0, -0.3f, 0, 1.6f, dark);
			t.Move(0, -1, 0.3f); t.Bone(side > 0 ? "fingersR" : "fingersL"); t.Move(0, 1, -0.3f);
			for (int i = -1; i <= 1; i++) t.Limb(i, -1.2f, 0.5f, i * 1.1f, -1.9f, 1, 0.6f, 0.5f, fold);
			t.End();
		};
		f.Head = t => {
			t.Move(0, 0, 1.8f);
			// skull, pale round the snout
			t.Box(0, 3.2f, 0, 8, 6.4f, 6.4f, (x, y, z) => z > 1.4f && y < 0 && Math.Abs(x) < 3.1f ? face : z < -1.4f || y > 2.6f && z < 1 ? rim : y < -1.6f ? shade : coat, 2);
			// snout
			t.Box(0, 1.8f, 4.6f, 3.6f, 2, 5.2f, (x, y, z) => y > 0.5f && Math.Abs(x) < 1 ? fold : face, 0.8f);
			t.Box(0, 2.4f, 6.8f, 2, 1.5f, 1.6f, nose, 0.5f);
			t.Name('e', eye); t.Name('h', shade);
			// the dying close their eyes, as in the original
			t.Draw(Face.Front, s.Column >= 8 ? "///..hhh....hhh.." : ".hhhh....hhhh./..eee....eee../..eee....eee../..eee....eee..", -3.5f, 5.25f, 0.5f, 99, 1);
			// ears
			for (int side = -1; side <= 1; side += 2) {
				t.Push(); t.Move(side * 2.6f, 6, -0.4f); t.Turn(side * 15, 0, side * 14);
				t.Bone(side > 0 ? "earR" : "earL");
				t.Ball(0, 0.7f, 0, 1.3f, 1.9f, 0.9f, dark);
				t.Painting = true; t.Ball(0, 0.6f, 0.9f, 0.8f, 1.2f, 0.5f, shade); t.Painting = false;
				t.End();
				t.Pop();
			}
			Tuft(t, "crest1", 6.2f, 0.6f, 1.3f, deep); Tuft(t, "crest2", 5.6f, -1.6f, 1.7f, deep); Tuft(t, "crest3", 3.8f, -2.8f, 1.8f, deep);
			t.Push(); t.Move(0, 0.8f, 2.5f); t.Turn(0, p.Jaw);
			t.Bone("jaw");
			t.Box(0, -0.1f, 1.8f, 3, 1.2f, 3.8f, (x, y, z) => s.Column < 8 && y > 0.1f && Math.Abs(x) < 1.1f && z < 1.4f ? dark : lip, 0.5f);
			t.End();
			t.Pop();
			t.Move(0, 4, 2.9f); t.Bone("lids", true);
			for (int side = -1; side <= 1; side += 2) t.Box(side * 1.75f, 0, 0.25f, 1.8f, 1.8f, 1, shade);
			t.End(); t.Move(0, -4, -2.9f);
		};
		Assemble(s, f, bag, tail);
	}

	/// As Figure.Build, in another order: a part's surface is pushed out a hair more the later it comes (Sculptor.SolidQuad), and with this many parts
	/// the head and arms would visibly grow. So the big ones come first, and the legs, which stand under the rest, last.
	static void Assemble(Sculptor s, Figure f, Action<Sculptor> bag, Action<Sculptor> tail) {
		s.Push();
		s.Move(0, f.Lift, 0); s.Turn(f.Turned, f.Fall); s.Move(0, f.LegLength - f.Crouch, 0);
		if (!s.Rigged) Legs(s, f);
		s.Push();
		s.Turn(f.Twist, f.Bow, f.Lean);
		s.Bone("torso");
		s.Push(); f.Torso(s); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			var a = side > 0 ? f.RightArm : f.LeftArm; string k = side > 0 ? "R" : "L"; float l = f.ArmLength / 2;
			s.Push();
			s.Move(side * f.ShoulderWidth, f.TorsoHeight - 0.8f, 0); s.Turn(0, -a.Raise, -side * a.Out);
			s.Bone("arm" + k); f.UpperArm(s, side, l);
			s.Move(0, -l, 0); s.Turn(0, -a.Bend);
			s.Bone("fore" + k); f.Forearm(s, side, l);
			s.Move(0, -l, 0);
			s.Bone("hand" + k); f.Hand(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Push();
		s.Move(0, f.TorsoHeight + f.NeckHeight, 0); s.Turn(f.HeadTurn, f.HeadBow, f.HeadLean);
		s.Bone("head"); f.Head(s); s.End();
		s.Pop();
		if (s.Rigged) { s.Push(); tail(s); s.Pop(); s.Push(); bag(s); s.Pop(); } // the still body has them from the torso
		s.End();
		s.Pop();
		if (s.Rigged) Legs(s, f);
		s.Pop();
	}

	static void Legs(Sculptor s, Figure f) {
		for (int side = -1; side <= 1; side += 2) {
			var g = side > 0 ? f.RightLeg : f.LeftLeg; string k = side > 0 ? "R" : "L"; float l = f.LegLength / 2;
			s.Push();
			s.Move(side * f.HipGap, 0, 0); s.Turn(0, -g.Swing, -side * g.Out);
			s.Bone("leg" + k); f.Thigh(s, side, l);
			s.Move(0, -l, 0); s.Turn(0, g.Bend);
			s.Bone("shin" + k); f.Shin(s, side, l);
			s.Move(0, -l, 0); s.Turn(0, g.Swing - g.Bend); // feet stay level
			s.Bone("foot" + k); f.Foot(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
	}

	/// What of a stone is inside the satchel is not there, or it would shine through.
	static void Inside(Sculptor s) { if (!s.Rigged) return; s.Carving = true; s.Box(0, 0, 0, 3.4f, 2.4f, 2, default(Ink), 0.5f); s.Carving = false; }

	/// A lock of the mane, pointing up and back: a moving part that turns round its root.
	static void Tuft(Sculptor s, string name, float y, float z, float l, Ink ink, Action<Sculptor> over = null) {
		s.Move(0, y - 0.3f, z + 0.3f); s.Bone(name);
		s.Limb(0, 0, 0, 0, l * 0.6f + 0.3f, -l - 0.3f, 1.3f, 0.7f, ink);
		if (over != null && s.Rigged) { s.Push(); s.Move(0, 0.3f - y, -z - 0.3f); s.Painting = true; over(s); s.Painting = false; s.Pop(); }
		s.End(); s.Move(0, 0.3f - y, -z - 0.3f);
	}
}
}
