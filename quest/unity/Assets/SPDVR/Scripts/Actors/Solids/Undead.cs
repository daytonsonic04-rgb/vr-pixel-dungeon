// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid skeleton = new SkeletonBody();
	static readonly Moves skeletonMoves = new SkeletonMoves();

	static partial void Undead(string key, int fx, int fy, ref CharLook l) {
		if (key == "skeleton") { Give(ref l, skeleton); l.Scale = 0.94f; l.Moves = skeletonMoves; l.RestX = 0; } // a little taller than drawn, to make room for the ribs
	}
}

/// Original (SkeletonSprite, 12 x 15 px, the bearded Vault one 12 x 16; same frames and speeds):
/// Idle 0 x13, 1, 2, 3 at 12 fps, 1.33 s: it stands dead still for a second, feet wide, arms hanging; then the skull alone whirls once all the way round
/// on the neck like a wheel, in the plane of the picture, counter-clockwise for who looks at its face (chin to the right, up, to the left, down; 0.33 s).
/// The chin and the top of the skull stick out while it turns; nothing else moves, the bones do not care.
/// Attack 14 15 16 at 15 fps, the blow lands after the third: 0.2 s. 14: both arms fly apart, the striking one wide out and back, forearm hanging;
/// 15: its hand goes up beside the skull; 16: body and skull lurch a pixel forwards and the arm claws down and across in front of the ribs.
/// The feet never leave their place. It only ever fights close by, with bare hands; no spell, no weapon (the actor has no other action).
sealed class SkeletonMoves : Moves {
	public SkeletonMoves() { Idle = new SkeletonIdle(); Attack = new SkeletonAttack(); }
}

/// Bare bones: a big skull on a hollow rib cage, a spine, a pelvis and thin limbs with knobbly joints.
/// Frames: 0 idle, 1-3 the skull spins round on the neck, 4-9 run, 10-13 the bones fall apart and the skull tumbles to the floor,
/// 14-16 a blow with the right hand. The second row (16 px high) is the bearded dwarf of the vault; he falls and fights alike.
///
/// Moving parts (their order matters, see Rigged). As in every Figure: torso (at the hips: spine, neck, collar bones, shoulder blades, and all above),
/// armR foreR handR (shoulder, elbow, wrist; L too), head (at the neck; only holds the skull), legR shinR footR (hip, knee, ankle; L too).
/// Besides, in the torso: pelvis (round the hips: turn it against the torso to keep it with the legs), ribHi (upper ring with the breast bone) and ribLo (lower
/// ring), both hinged on the spine behind, for breathing and rattling. In the head: skull, which turns round its own MIDDLE: roll it to whirl it as the
/// original does (negative = counter-clockwise for who looks at its face, as drawn) and lift it 1-2 px meanwhile, so that its corners clear the collar bones;
/// two vertebrae come to light below it. In the skull: jaw, hinged below the ears (pitch > 0 opens). In each hand: fingersR, fingersL (the three
/// claws, from the knuckles: negative pitch lifts and spreads them forwards). Only the bearded one (p.Has("beard")): beard with moustache in the jaw, from the
/// lip, and beardTip, its lower end. The legs hang on the body, not on the torso: to sink or sway, move torso, legR and legL alike, and Plant the feet.
sealed class SkeletonBody : Solid {
	struct Inks { public Ink White, Bone, Dull, Grey, Dark, Black, Hair, HairMid, HairDark; public bool Beard; }

	/// How far the skull is rolled, clockwise seen from the front, as the four drawings show it.
	static readonly float[] Spin = { 0, -90, 180, 90 };
	// running: the right leg's swing, the knees, how deep the hips sink
	static readonly float[] Stride = { -14, 10, 36, 14, -10, -36 }, KneeR = { 55, 45, 5, 5, 5, 30 }, KneeL = { 5, 5, 30, 55, 45, 5 }, Sink = { 0, 0, 0.7f, 0, 0, 0.7f };
	// falling apart: height of the middle of the skull, and how far the other bones are on their way down (1 = on the floor)
	static readonly float[] SkullY = { 10.5f, 8.5f, 6, 4.25f }, Down = { 0.3f, 0.65f, 1, 1 };

	public override void Build(Sculptor s) {
		int f = s.Column;
		// the film of the normal one is 15 px high, that of the bearded one 16, with everything one px lower
		bool beard = s.FrameY >= 15;
		s.BaseX = 0; s.BaseY = beard ? 17 : 0;
		var c = new Inks { Beard = beard, White = s.At(4, 2), Bone = s.At(4, 1), Dull = s.At(5, 3), Grey = s.At(3, 3), Dark = s.At(10, 3), Black = s.At(6, 4) };
		if (beard) { c.Hair = s.At(5, 6); c.HairMid = s.At(6, 7); c.HairDark = s.At(4, 6); }

		if (f >= 10 && f <= 13) { Fallen(s, c, f - 10); return; }

		var p = new Figure {
			LegLength = 4, HipGap = 1.75f, TorsoHeight = 5.5f, ShoulderWidth = 3.75f, ArmLength = 6,
			RightArm = new Figure.Arm(2, 15, 24), LeftArm = new Figure.Arm(2, 15, 24),
			RightLeg = new Figure.Leg(0, 11), LeftLeg = new Figure.Leg(0, 11), // feet wide apart, as drawn
		};
		float roll = 0, jaw = 0;
		if (f < 4) roll = Spin[f];
		else if (f < 10) {
			int i = f - 4; float w = Stride[i];
			p.RightLeg = new Figure.Leg(w, 0, KneeR[i]); p.LeftLeg = new Figure.Leg(-w, 0, KneeL[i]);
			p.RightArm = new Figure.Arm(-w * 1.3f, 14, 45); p.LeftArm = new Figure.Arm(w * 1.3f, 14, 45);
			p.Crouch = Sink[i]; p.Bow = 9; p.HeadBow = -5; p.Twist = -w * 0.3f; p.HeadTurn = w * 0.3f;
			p.HeadLean = w * 0.047f; // turning to and back on a bowed neck tilts the skull, and its square eyes would become steps
		} else if (f == 14) { // draws back
			p.RightArm = new Figure.Arm(-50, 30, 70); p.LeftArm = new Figure.Arm(45, 20, 30);
			p.RightLeg = new Figure.Leg(-16, 9, 5); p.LeftLeg = new Figure.Leg(14, 9, 5); p.Twist = 28; p.HeadTurn = -24; p.Bow = -4;
		} else if (f == 15) { // swings it over the head
			p.RightArm = new Figure.Arm(165, 24, 25); p.LeftArm = new Figure.Arm(20, 26, 40);
			p.RightLeg = new Figure.Leg(-6, 9, 5); p.LeftLeg = new Figure.Leg(20, 9, 10); p.Twist = 10; p.HeadTurn = -8; jaw = 0.5f;
		} else if (f == 16) { // and claws forwards
			p.RightArm = new Figure.Arm(128, 26, 0); p.LeftArm = new Figure.Arm(-35, 22, 35);
			p.RightLeg = new Figure.Leg(-30, 9, 4); p.LeftLeg = new Figure.Leg(32, 9, 20); p.Crouch = 0.6f; p.Bow = 20; p.HeadBow = -14; p.Twist = -24; p.HeadTurn = 20; jaw = 1;
		}

		p.Torso = t => {
			t.Bone("pelvis"); Pelvis(t, c); t.End();
			Spine(t, c); Ribs(t, c);
		};
		p.Head = t => { t.Move(0, 3.25f, 0.4f); t.Turn(0, 0, roll); t.Bone("skull"); Skull(t, c, jaw); t.End(); };
		p.UpperArm = (t, side, l) => { t.Ball(0, 0, 0, 0.85f, c.Dull); Bone(t, l, c.Bone); };
		p.Forearm = (t, side, l) => { t.Ball(0, 0, 0, 0.9f, c.Grey); Bone(t, l, c.Bone); };
		p.Hand = (t, side) => {
			t.Ball(0, 0, 0, 0.9f, c.Grey);
			t.Bone(side > 0 ? "fingersR" : "fingersL");
			for (int i = -1; i <= 1; i++) t.Limb(0, 0, i * 0.9f, 0, -1.6f, i, 0.45f, 0.45f, (x, y, z) => z > 1 ? c.Dark : c.Grey);
			t.End();
		};
		p.Thigh = (t, side, l) => { t.Ball(0, 0, 0, 1, c.Bone); Bone(t, l, c.Bone); };
		p.Shin = (t, side, l) => { t.Ball(0, 0, 0.1f, 1, c.Grey); Bone(t, l, c.Bone); };
		p.Foot = (t, side) => {
			t.Limb(0, 0.6f, -0.5f, side * 0.5f, 0.5f, 1.7f, 0.7f, 0.6f, c.Grey);
			t.Limb(0, 0.6f, 0, -side * 0.5f, 0.5f, 1.5f, 0.6f, 0.6f, c.Grey);
		};
		if (s.Rigged) Rigged(s, p, c); else p.Build(s);
	}

	/// As Figure.Build for the standing pose, with the same parts, but the skull first: each part is drawn a hair larger than the one before it
	/// (SolidQuad), and as number 27 of 30 the big skull would grow by a visible row of pixels.
	static void Rigged(Sculptor s, Figure p, in Inks c) {
		s.Push();
		s.Move(0, p.LegLength, 0);
		s.Bone("torso");
		s.Push(); s.Move(0, p.TorsoHeight, 0); s.Bone("head"); p.Head(s); s.End(); s.Pop();
		s.Push(); p.Torso(s); s.Pop();
		for (int side = -1; side <= 1; side += 2) {
			var a = side > 0 ? p.RightArm : p.LeftArm;
			Limb(s, side, "arm", "fore", "hand", side * p.ShoulderWidth, p.TorsoHeight - 0.8f, -a.Raise, a.Out, -a.Bend, 0, p.ArmLength / 2, p.UpperArm, p.Forearm, p.Hand);
		}
		for (int i = 0; i < 2; i++) s.Box(0, 7.75f + i, -1.4f, 1.5f, 1, 1.5f, i == 0 ? c.Dull : c.Dark); // the neck, inside the skull until that is lifted
		s.End();
		for (int side = -1; side <= 1; side += 2) {
			var l = side > 0 ? p.RightLeg : p.LeftLeg;
			Limb(s, side, "leg", "shin", "foot", side * p.HipGap, 0, -l.Swing, l.Out, l.Bend, l.Swing - l.Bend, p.LegLength / 2, p.Thigh, p.Shin, p.Foot);
		}
		s.Pop();
	}

	static void Limb(Sculptor s, int side, string up, string mid, string end, float x, float y, float pitch, float outwards, float bend, float last, float half,
		Action<Sculptor, int, float> upper, Action<Sculptor, int, float> lower, Action<Sculptor, int> tip) {
		string k = side > 0 ? "R" : "L";
		s.Push(); s.Move(x, y, 0); s.Turn(0, pitch, -side * outwards);
		s.Bone(up + k); upper(s, side, half);
		s.Move(0, -half, 0); s.Turn(0, bend); s.Bone(mid + k); lower(s, side, half);
		s.Move(0, -half, 0); s.Turn(0, last); s.Bone(end + k); tip(s, side);
		s.End(); s.End(); s.End(); s.Pop();
	}

	static void Bone(Sculptor s, float length, Ink ink) => s.Limb(0, 0, 0, 0, -length, 0, 0.62f, 0.62f, ink);

	/// Round its own middle, looking along z; about 8 wide and 7 high with the jaw.
	static void Skull(Sculptor s, in Inks k, float jaw) {
		var c = k;
		// brain case, wide and deep, and the narrower face below
		s.Box(0, 0.9f, -0.3f, 8, 5.2f, 8, (x, y, z) => y > 2 ? c.Bone : c.White, 2.4f);
		s.Box(0, -0.75f, 0.9f, 7, 3.5f, 5.5f, c.White, 1.1f);
		s.Painting = true; s.Box(0, 1.25f, 3, 9, 1, 4, c.Dull); s.Painting = false; // the brow
		for (int side = -1; side <= 1; side += 2) { // the hollow of the temple, and the cheek bone below it
			s.Carving = true; s.Ball(side * 4.3f, -0.2f, 0.7f, 1, 1.3f, 1.7f, c.Grey); s.Carving = false;
			s.Painting = true; s.Ball(side * 3.6f, -0.2f, 0.7f, 1, 1.3f, 1.7f, c.Grey); s.Painting = false;
			s.Limb(side * 3.2f, -1.6f, -0.6f, side * 3.1f, -1.4f, 2.8f, 0.6f, 0.6f, c.Bone);
		}
		// deep sockets and the hole of the nose
		for (int side = -1; side <= 1; side += 2) {
			s.Carving = true; s.Box(side * 2, -0.25f, 3.75f, 2, 2, 1.5f, c.Black); s.Carving = false;
			s.Box(side * 2, -0.25f, 2.5f, 2, 2, 1, c.Black);
		}
		s.Name('#', c.Black); s.Name('g', c.Grey); s.Name('d', c.Dark);
		s.Draw(Face.Front, "#", -0.5f, -1.25f);
		s.Draw(Face.Back, "..g../.g.../..g../...g.", -2, 3);
		// upper teeth, a gap, the jaw with its own teeth
		s.Box(0, -2.75f, 2.1f, 4.5f, 1, 3, (x, y, z) => ((int)Math.Floor(x * 2 + 20) & 1) == 0 ? c.Dark : c.Bone);
		s.Push();
		s.Move(0, -3.7f - jaw, 0);
		s.Turn(0, jaw * 12);
		s.Move(0, 1.2f, -0.2f); s.Bone("jaw"); s.Move(0, -1.2f, 0.2f); // hinged below the ears
		if (!c.Beard) {
			s.Box(0, 0, 2.9f, 4.5f, 1, 1.4f, c.Bone, 0.3f);
			for (int side = -1; side <= 1; side += 2) s.Limb(side * 2, 0, 2.8f, side * 2.5f, 1.2f, -0.2f, 0.6f, 0.7f, c.Grey);
		} else {
			// a full beard round the jaw that ends in a blunt point on the chest, and a moustache
			Skin hair = (x, y, z) => y < -1.3f || Math.Abs(x) > 2.5f || z < 0 ? c.HairDark : y < -0.3f ? c.HairMid : c.Hair;
			s.Move(0, 1, 1.5f); s.Bone("beard"); s.Move(0, -1, -1.5f);
			s.Fill(0, -0.6f, 1.6f, 3.6f, 2.3f, 2.9f, (x, y, z) => y > -1 && InBeard(x, y, z, 0), hair);
			for (int side = -1; side <= 1; side += 2) {
				s.Box(side * 3.2f, 1.6f, 1.4f, 0.9f, 2, 2.5f, c.HairDark); // whiskers up the cheeks
				s.Limb(side * 0.5f, 1, 4, side * 2.75f, 0.5f, 3.4f, 0.7f, 0.7f, c.HairDark);
			}
			s.Move(0, -1.3f, 1.5f); s.Bone("beardTip"); s.Move(0, 1.3f, -1.5f);
			s.Fill(0, -0.6f, 1.6f, 3.6f, 2.3f, 2.9f, (x, y, z) => y <= -1 ? InBeard(x, y, z, 0) : y < 0.5f && InBeard(x, y, z, 0.8f), hair); // with a root inside the beard
			s.End(); s.Move(0, 1.3f, -1.5f); s.End(); s.Move(0, -1, -1.5f);
		}
		s.End();
		s.Pop();
	}

	static bool InBeard(float x, float y, float z, float less) {
		float w = (y > 0 ? 3.5f : 3.5f + y * 0.7f) - less, d = (y > 0 ? 2.8f : 2.8f + y * 0.45f) - less;
		return x * x / (w * w) + z * z / (d * d) <= 1;
	}

	static void Ribs(Sculptor s, in Inks k) {
		var c = k;
		for (int i = 0; i < 2; i++) {
			float rx = i == 0 ? 2.5f : 3, rz = i == 0 ? 2 : 2.5f, hinge = 2 + i * 2;
			s.Move(0, hinge, -1.4f); s.Bone(i == 0 ? "ribLo" : "ribHi"); s.Move(0, -hinge, 1.4f);
			s.Fill(0, 2 + i * 2, 0, rx, 0.5f, rz, (x, v, z) => {
				float a = rx - 1, b = rz - 1;
				return x * x / (rx * rx) + z * z / (rz * rz) <= 1 && x * x / (a * a) + z * z / (b * b) > 1;
			}, (x, v, z) => { // the inside of the cage is in the shade
				float a = rx - 0.5f, b = rz - 0.5f;
				return x * x / (a * a) + z * z / (b * b) < 1 ? c.Dark : c.Bone;
			});
			if (i == 1) s.Box(0, 3.25f, 2, 1, 3.5f, 0.9f, c.Grey);                   // breast bone
			s.End(); s.Move(0, -hinge, 1.4f);
		}
		s.Limb(-3.2f, 5.25f, 0.3f, 3.2f, 5.25f, 0.3f, 0.6f, 0.6f, c.White);                    // collar bones
		for (int side = -1; side <= 1; side += 2) s.Box(side * 1.75f, 4, -2, 1.5f, 2, 1, c.Dull, 0.3f); // shoulder blades
	}

	static void Spine(Sculptor s, in Inks k) {
		for (int i = 0; i < 6; i++) s.Box(0, 0.75f + i, -1.4f, 1.5f, 1, 1.5f, (i & 1) == 0 ? k.Dull : k.Dark);
	}

	static void Pelvis(Sculptor s, in Inks k) {
		var c = k;
		s.Box(0, 0, -0.5f, 5, 1, 2, c.Bone, 0.3f);
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 1.8f, 0.2f, -0.4f, 1.2f, 0.9f, 1.4f, c.White);
		s.Box(0, -0.25f, 0.4f, 1, 0.9f, 0.5f, c.Dark);
	}

	/// Each bone falls from about where it was to its place on the heap.
	static void Fallen(Sculptor s, in Inks c, int i) {
		float d = Down[i], e = 1 - d;
		void At(float x, float y, float z, float yaw, float pitch, float rollEnd) { s.Move(x, y * e + 0.7f * d, z * d); s.Turn(yaw * d, pitch * d, rollEnd * d); }
		// legs and arms: lying crosswise
		Loose(s, c, () => At(-4.2f, 2.5f, -1, -60, 90, 0));
		Loose(s, c, () => At(4.4f, 2.5f, -2, 50, 90, 0));
		Loose(s, c, () => At(-3, 6, 4.3f, 65, 90, 0));
		Loose(s, c, () => At(3.4f, 6, 4, -35, 90, 0));
		s.Push(); At(0.5f, 3.5f, -4.5f, 20, 0, 0); Pelvis(s, c); s.Pop();
		// the rib cage tips on its back behind the skull
		s.Push(); s.Move(0, 4 * e + 2.2f * d, -2.5f * d); s.Turn(0, -80 * d); Ribs(s, c); Spine(s, c); s.Pop();
		s.Push();
		s.Move(0, SkullY[i], 0.5f + 1.5f * d); s.Turn(0, 0, Spin[(i + 1) & 3]);
		Skull(s, c, 0);
		s.Pop();
	}

	static void Loose(Sculptor s, in Inks c, Action place) {
		s.Push(); place();
		s.Limb(0, -1.6f, 0, 0, 1.6f, 0, 0.62f, 0.62f, c.Bone); s.Ball(0, -1.8f, 0, 0.95f, c.Grey); s.Ball(0, 1.8f, 0, 0.95f, c.Grey);
		s.Pop();
	}
}
}
