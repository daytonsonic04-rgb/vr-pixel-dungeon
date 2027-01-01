// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

public static partial class Solids {
	static readonly Solid dm100 = new Dm100();
	static readonly Moves dm100Moves = new Dm100Moves();

	static partial void Machines(string key, int fx, int fy, ref CharLook l) {
		if (key == "dm100") { Give(ref l, dm100); l.Moves = dm100Moves; l.RestX = 0; }
	}
}

/// Original (DM100Sprite; both rows alike):
/// Idle 0 1 at 1 fps: capsule and elbows stand a second low and a second one px higher, while claws and feet stay on the floor: it pumps itself up and sinks.
/// Attack 2 3 4 0 at 12 fps, only against a neighbour; the blow lands when they are over (0.33 s): one arm (here the right one) is drawn in and back, then the
/// body rises and lunges with a long step and that arm is flung up and out at the enemy on its stretched black upper arm; then it draws back. The other arm stays propped on the floor.
/// Zap 5 5 1 at 8 fps, against all who are further away: the lightning leaves the eye at once, with a white flash of the whole body; for a quarter of a second it
/// stands stretched up by two px on braced straight arms, elbows wide, then sinks back over the higher idle frame.
sealed class Dm100Moves : Moves {
	// far away it never gets Act.Attack but Act.Zap, so the usual For() fits
	public Dm100Moves() { Idle = new Dm100Idle(); Attack = new Dm100Attack(); Zap = new Dm100Zap(); }
}

/// A walking capsule with one big electric eye, on two short legs, with two long arms that hang from high elbows to the floor.
/// Frames: 0 1 idle, 2-4 striking, 5 lightning from the eye, 6-9 running, 10-15 falling apart while the eye goes out.
/// The second row is the one of the vault, with a green eye.
/// Parts (R at +x; the left ones are not mirrored: to lift an arm outwards, roll < 0 on R and > 0 on L; pivots at the joints, axes those of the body):
///   hips            the dark base with the legs, and a dark piston inside the hull: hull may rise 2 px off the hips or tilt without a gap
///   legR shinR footR, legL shinL footL   stubby legs for Plant (they get longer by a quarter at most: raise the hips by 1 px at most, the hull by the rest)
///   hull            the whole capsule with eye, pack and arms; turns on the hips
///   armR            thin black upper arm from the hull out to the high elbow; foreR: long plated forearm, hangs from the elbow; handR: the claw, from the
///                   wrist (Reach brings the WRIST to a place, the tips are 2.5 px further); clawR its front finger, thumbR the rear one (pitch opens and shuts). Same with L.
///                   To keep a claw on the floor while the hull moves: p.Reach("armR", "foreR", "handR", 6.93f, 2.62f, 1.3f, 0), with -6.93f for L. The last 0 matters: with it the arm is exactly at rest when the hull is.
///   eye             the dark ring with the lens; lens: the bright lens alone (Size y 0.1 = blinks, Move x y = looks aside, Z = zooms)
///   pack            cooling pack on the back (Z < 0 = pops out, rattles)
///   (the hidden ones sit on the hull before the eye) glow: a bigger bright ball over the lens; arc1 arc2 arc3: zigzag sparks from the eye up, to +x and to -x; bolt: a zigzag straight ahead out of the eye
sealed class Dm100 : Solid {
	struct P { public float X, Y, Z; public P(float x, float y, float z) { X = x; Y = y; Z = z; } }

	struct Pose {
		/// The capsule: its lower end, and how it is turned (see Sculptor.Turn).
		public float Up, Forward, Yaw, Pitch, Roll;
		/// Elbow, hand, knee and foot of the side at +x (R) and at -x (L), x outwards.
		public P ElbowR, HandR, ElbowL, HandL, KneeR, FootR, KneeL, FootL;
		/// In pieces: the limbs lie loose on the floor.
		public bool Broken;
	}

	static Pose At(int f) {
		var p = new Pose { Up = 4.5f };
		p.ElbowR = p.ElbowL = new P(5.2f, 7.3f, -0.5f); p.HandR = p.HandL = new P(7.6f, 0.8f, 2);
		p.KneeR = p.KneeL = new P(3.1f, 2.8f, 0.9f); p.FootR = p.FootL = new P(2.9f, 0, 0);
		switch (f) {
			case 1: p.Up = 5.25f; p.ElbowR.Y = p.ElbowL.Y = 7.5f; break;
			case 2: // swings back
				p.Up = 5; p.Yaw = 22; p.Pitch = -6; p.Forward = -1;
				p.ElbowR = new P(5.8f, 8.5f, -3.5f); p.HandR = new P(7.5f, 6, -8.5f); p.HandL.Z = 3.5f; break;
			case 3: // strikes
				p.Up = 5.5f; p.Yaw = -20; p.Pitch = 12; p.Forward = 2;
				p.ElbowR = new P(5, 8.5f, 5.5f); p.HandR = new P(3.2f, 7.5f, 13); p.ElbowL.Z = -2.5f; p.HandL.Z = -3;
				p.KneeR.Z = 3; p.FootR.Z = 3.5f; p.FootL.Z = -2.5f; break;
			case 4: // draws back
				p.Up = 5.25f; p.Yaw = -6; p.Pitch = 4; p.ElbowR = new P(5.6f, 7.8f, 2); p.HandR = new P(6.5f, 2.5f, 6.5f); break;
			case 5: // stretches up, arms braced
				p.Up = 6.25f; p.Pitch = 7; p.Forward = 0.5f;
				p.ElbowR = p.ElbowL = new P(6, 8.5f, -2); p.HandR = p.HandL = new P(7.5f, 0.8f, -2.5f); p.KneeR.Y = p.KneeL.Y = 3.3f; break;
			case 6: Step(ref p, 1, 0); break;
			case 7: Step(ref p, 0, 1); break;
			case 8: Step(ref p, -1, 0); break;
			case 9: Step(ref p, 0, -1); break;
			case 10:
				p.Up = 3; p.Roll = 5;
				p.ElbowR = p.ElbowL = new P(6.5f, 4, 0); p.HandR = p.HandL = new P(8.5f, 0.8f, 3);
				p.KneeR = p.KneeL = new P(4.2f, 2, 1.5f); p.FootR = p.FootL = new P(4.2f, 0, 0); break;
		}
		if (f >= 11) {
			p.Broken = true;
			p.Up = f == 11 ? 1.8f : 0.6f; p.Pitch = f == 11 ? -6 : -14; p.Roll = f == 11 ? 7 : 12;
			p.ElbowR = new P(5, 1.2f, -2); p.HandR = new P(8, 0.8f, 4); p.ElbowL = new P(5.5f, 1.2f, 2.5f); p.HandL = new P(8, 0.8f, -3.5f);
			p.KneeR = new P(2.5f, 0.9f, 5); p.FootR = new P(4.5f, 0, 6.5f); p.KneeL = new P(3, 0.9f, -4.5f); p.FootL = new P(5, 0, -6);
		}
		return p;
	}

	/// stride: how far the right leg is in front (-1..1); lift: which leg is in the air on its way (1 right, -1 left). The arms go the other way.
	static void Step(ref Pose p, int stride, int lift) {
		p.Pitch = 8; p.Roll = stride * 3; p.Yaw = -stride * 6; p.Up = lift != 0 ? 5 : 4.5f;
		p.FootR.Z = stride * 3; p.FootL.Z = -stride * 3; p.KneeR.Z += stride * 1.5f; p.KneeL.Z -= stride * 1.5f;
		if (lift > 0) { p.FootR.Y = 1.5f; p.KneeR.Y += 0.8f; p.KneeR.Z += 1; } else if (lift < 0) { p.FootL.Y = 1.5f; p.KneeL.Y += 0.8f; p.KneeL.Z += 1; }
		p.HandR.Z -= stride * 3.5f; p.HandL.Z += stride * 3.5f; p.ElbowR.Z -= stride; p.ElbowL.Z += stride;
		if (lift > 0) p.HandL.Y += 1.2f; else if (lift < 0) p.HandR.Y += 1.2f;
	}

	public override void Build(Sculptor s) {
		int f = s.Column;
		var p = At(f);
		Ink shell = s.At(6, 2), grey = s.At(7, 3), rim = s.At(10, 3), black = s.At(9, 4), light = s.At(3, 7), arm = s.At(3, 8), joint = s.At(4, 8),
			leg = s.At(5, 10), shin = s.At(4, 11), eye = f < 10 ? s.At(8, 5) : s.Here(9, f == 10 ? 6 : f == 11 ? 7 : 9);

		// What is drawn later covers what was there, so the order is: legs, eye and pack, arms, hull, hips. Parts that come later also stand out by a hair, so the hidden ones are last.
		s.Move(0, p.Up, p.Forward); s.Bone("hips"); s.Move(0, -p.Up, -p.Forward);

		// ---- legs
		for (int side = -1; side <= 1; side += 2) {
			bool r = side > 0;
			string k = r ? "R" : "L";
			P knee = r ? p.KneeR : p.KneeL, foot = r ? p.FootR : p.FootL;
			Part(s, "leg" + k, side, new P(1.8f, p.Up, p.Forward));
			if (!p.Broken) Half(s, side, () => s.Limb(1.8f, p.Up, p.Forward, knee.X, knee.Y, knee.Z, 0.9f, 0.8f, leg));
			Part(s, "shin" + k, side, knee);
			Half(s, side, () => s.Limb(knee.X, knee.Y, knee.Z, foot.X, foot.Y + 0.9f, foot.Z, 0.85f, 0.75f, shin));
			Part(s, "foot" + k, side, new P(foot.X, foot.Y + 0.9f, foot.Z));
			Half(s, side, () => s.Box(foot.X, foot.Y + 0.5f, foot.Z + 0.6f, 2, 1, 3, leg, 0.4f));
			Done(s); Done(s); Done(s);
		}

		s.Push(); s.Move(0, p.Up, p.Forward); s.Bone("hull"); s.Move(0, -p.Up, -p.Forward);

		s.Push(); s.Move(0, p.Up, p.Forward); s.Turn(p.Yaw, p.Pitch, p.Roll);
		// the eye: a lens in a dark ring that stands out a little
		s.Push();
		s.Move(0, 5.5f, 3);
		s.Bone("eye");
		s.Fill(0, 0, 0.25f, 2.5f, 2.5f, 0.75f, (x, y, z) => x * x + y * y < 5.8f, (x, y, z) => black);
		s.Bone("lens");
		s.Fill(0, 0, 1, 1.9f, 1.9f, 1, (x, y, z) => x * x + y * y < (z < 0 ? 3.3f : 2), (x, y, z) => eye);
		s.End();
		s.End();
		s.Pop();
		// a cooling pack behind
		s.Push();
		s.Move(0, 4.5f, -3);
		s.Bone("pack");
		s.Box(0, 0, 1.1f, 1.8f, 1.8f, 2.2f, black); // the strut it slides on, inside the hull at rest
		s.Box(0, 0, -0.5f, 4, 4.5f, 1.5f, (x, y, z) => z < -0.4f && Math.Abs(x) < 1.5f && Math.Abs(y) < 1.5f && Math.Abs(Math.Abs(x) - 0.75f) > 0.4f ? black : grey, 0.4f);
		s.End();
		s.Pop();
		s.Pop();

		// ---- arms
		for (int side = -1; side <= 1; side += 2) {
			bool r = side > 0;
			P elbow = r ? p.ElbowR : p.ElbowL, hand = r ? p.HandR : p.HandL;
			Part(s, "arm" + (r ? "R" : "L"), side, new P(2.2f, p.Up + 1, p.Forward - 0.3f));
			if (!p.Broken) Half(s, side, () => s.Limb(2.2f, p.Up + 1, p.Forward - 0.3f, elbow.X, elbow.Y, elbow.Z, 0.9f, 0.9f, joint));
			Forearm(s, side, elbow, hand, light, arm, shin);
			Done(s);
		}

		// ---- the capsule
		s.Move(0, p.Up, p.Forward);
		s.Turn(p.Yaw, p.Pitch, p.Roll);
		s.Box(0, 5, 0, 6, 8, 6.5f, (x, y, z) => Seated(x, y, z) ? Ink.None : z > 1.9f && y < 2.9f ? grey : Math.Abs(y + 2) < 0.3f ? grey : shell, 2.2f);
		for (int side = -1; side <= 1; side += 2) s.Ball(side * 3, 4.75f, 0, 0.7f, 1.2f, 1.2f, rim); // bolts at the sides
		// what an attack shows, before the eye
		s.Push();
		s.Move(0, 5.5f, 4);
		s.Bone("glow", true); s.Ball(0, 0, 0.5f, 2.6f, 2.6f, 1.6f, eye); s.End();
		s.Bone("arc1", true); Spark(s, eye, 0, 2, 0.5f, 1.2f, 3.6f, 0.8f, -0.6f, 4.6f, 0.4f, 0.6f, 6.5f, 0); s.End();
		s.Bone("arc2", true); Spark(s, eye, 2, 0, 0.5f, 3.4f, 1.3f, 0.8f, 4.4f, -0.6f, 0.4f, 6.3f, 0.4f, 0); s.End();
		s.Bone("arc3", true); Spark(s, eye, -2, -0.3f, 0.5f, -3.2f, -1.6f, 0.8f, -4.5f, 0.3f, 0.4f, -6.2f, -0.9f, 0); s.End();
		s.Bone("bolt", true); Spark(s, eye, 0, 0, 0.5f, 1.4f, 0.9f, 3.5f, -1.2f, -0.6f, 6, 0.3f, 0, 9.5f); s.End();
		s.Pop();
		s.End(); s.Pop();

		// ---- the base, which leaves room for the capsule's rounded end, and the piston inside that
		s.Move(0, p.Up, p.Forward);
		s.Turn(p.Yaw, p.Pitch, p.Roll);
		s.Drum(0, 2.75f, 0, 4, 1.5f, 1.5f, rim);
		s.Box(0, 0.5f, 0, 5, 2, 5, (x, y, z) => InCapsule(x, y - 4.5f, z) ? Ink.None : rim, 0.8f);
		s.End();
	}

	/// Where the eye and the pack sit in the capsule.
	static bool Seated(float x, float y, float z) {
		if (z >= 2.5f) return x * x + (y - 0.5f) * (y - 0.5f) < 5.8f;
		if (z > -2.75f) return false;
		x = Math.Max(0, Math.Abs(x) - 1.6f); y = Math.Max(0, Math.Abs(y + 0.5f) - 1.85f); z = Math.Max(0, Math.Abs(z + 3.5f) - 0.35f);
		return x * x + y * y + z * z <= 0.16f;
	}
	static bool InCapsule(float x, float y, float z) {
		x = Math.Max(0, Math.Abs(x) - 0.8f); y = Math.Max(0, Math.Abs(y) - 1.8f); z = Math.Max(0, Math.Abs(z) - 1.05f);
		return x * x + y * y + z * z <= 2.2f * 2.2f;
	}

	/// Begins the part that turns round the place at, given for the right side; until its Done places are still those of the body.
	static void Part(Sculptor s, string name, int side, P at) { s.Push(); s.Move(side * at.X, at.Y, at.Z); s.Bone(name); s.Move(-side * at.X, -at.Y, -at.Z); }
	static void Done(Sculptor s) { s.End(); s.Pop(); }
	/// Shapes given for the right side, mirrored for the left one.
	static void Half(Sculptor s, int side, Action shapes) { s.Push(); if (side < 0) s.Mirror(); shapes(); s.Pop(); }
	/// A zigzag through four points.
	static void Spark(Sculptor s, Ink i, float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, float dx, float dy, float dz) {
		s.Limb(ax, ay, az, bx, by, bz, 0.6f, 0.5f, i); s.Limb(bx, by, bz, cx, cy, cz, 0.5f, 0.45f, i); s.Limb(cx, cy, cz, dx, dy, dz, 0.45f, 0.3f, i);
	}

	/// A long plated forearm from a dark elbow down to a two-fingered claw.
	static void Forearm(Sculptor s, int side, P e, P h, Ink light, Ink arm, Ink joint) {
		string k = side > 0 ? "R" : "L";
		float dx = h.X - e.X, dy = h.Y - e.Y, dz = h.Z - e.Z, l = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
		float mx = e.X + dx * 0.72f, my = e.Y + dy * 0.72f, mz = e.Z + dz * 0.72f;
		Part(s, "fore" + k, side, e);
		Half(s, side, () => {
			s.Limb(e.X, e.Y, e.Z, mx, my, mz, 1.25f, 1, (x, y, z) => z < l * 0.35f ? light : arm);
			s.Ball(e.X + 0.7f, e.Y, e.Z, 0.8f, joint);
		});
		Part(s, "hand" + k, side, new P(mx, my, mz));
		for (int i = -1; i <= 1; i += 2) {
			int n = i;
			Part(s, (i > 0 ? "claw" : "thumb") + k, side, new P(mx, my, mz + i * 0.6f));
			Half(s, side, () => s.Limb(mx, my, mz + n * 0.6f, h.X, h.Y, h.Z + n * 1.1f, 0.8f, 0.6f, light));
			Done(s);
		}
		Done(s); Done(s);
	}
}
}
