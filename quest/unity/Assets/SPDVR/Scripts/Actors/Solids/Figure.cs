// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The skeleton of everything that walks on two legs: set sizes, angles and what each part looks like, then Build. Every part is
/// drawn by an action in a place of its own, so clothes, weapons and heads can be anything. Make a new one for every frame.
/// Its moving parts (see Rig): hips stay with "body"; legR shinR footR and L at hip, knee, ankle; torso at the hips, in it armR foreR handR and L
/// at shoulder, elbow, fist, and head at the neck.
/// Angles in degrees. Right is the creature's side at +x (on the right of someone who faces it).
public sealed class Figure {
	public struct Arm {
		/// Raised forwards (90 = straight ahead, 180 = up; negative: back), outwards, and the bend of the elbow (forwards).
		public float Raise, Out, Bend;
		public Arm(float raise, float outwards = 8, float bend = 15) { Raise = raise; Out = outwards; Bend = bend; }
	}
	public struct Leg {
		/// Swung forwards (negative: back), outwards, and the bend of the knee (backwards).
		public float Swing, Out, Bend;
		public Leg(float swing, float outwards = 0, float bend = 0) { Swing = swing; Out = outwards; Bend = bend; }
	}

	// ---- sizes in px, for a figure of 15 px with a big head as most of the originals have
	public float LegLength = 4.5f, HipGap = 1.6f, TorsoHeight = 5, ShoulderWidth = 3.4f, ArmLength = 5, NeckHeight = 0;

	// ---- pose
	public Arm RightArm = new Arm(5), LeftArm = new Arm(5);
	public Leg RightLeg, LeftLeg;
	/// The body above the hips: bows forwards, leans to +x, turns to +x. Head: the same, on top of that.
	public float Bow, Lean, Twist, HeadBow, HeadLean, HeadTurn;
	/// Lower hips; the feet go down with them, so bend the knees too. Lift: the whole figure off the floor.
	public float Crouch, Lift;
	/// The whole figure tips over its feet: 90 lies on its face, -90 on its back. Turned: yaw of the whole.
	public float Fall, Turned;

	// ---- parts. Each is called in its own place, x right, y up, z forwards:
	/// at the middle of the hips, the torso goes up from y = 0 to TorsoHeight
	public Action<Sculptor> Torso;
	/// at the top of the neck, the head goes up from y = 0
	public Action<Sculptor> Head;
	/// side is 1 (at +x) or -1. At the shoulder, hanging down to y = -length. Upper and lower half are given half the length each.
	public Action<Sculptor, int, float> UpperArm, Forearm, Thigh, Shin;
	/// In the middle of the fist, y up along the forearm towards the elbow, z forwards when the arm hangs: a sword goes along z.
	public Action<Sculptor, int> Hand;
	/// At the ankle, at the sole when the leg hangs straight, toes along z.
	public Action<Sculptor, int> Foot;

	public void Build(Sculptor s) {
		s.Push();
		s.Move(0, Lift, 0);
		s.Turn(Turned, Fall);
		s.Move(0, LegLength - Crouch, 0);
		foreach (int side in new[] { -1, 1 }) {
			var l = side > 0 ? RightLeg : LeftLeg;
			string k = side > 0 ? "R" : "L";
			s.Push();
			s.Move(side * HipGap, 0, 0);
			s.Turn(0, -l.Swing, -side * l.Out);
			s.Bone("leg" + k);
			Thigh?.Invoke(s, side, LegLength / 2);
			s.Move(0, -LegLength / 2, 0);
			s.Turn(0, l.Bend);
			s.Bone("shin" + k);
			Shin?.Invoke(s, side, LegLength / 2);
			s.Move(0, -LegLength / 2, 0);
			s.Turn(0, l.Swing - l.Bend); // feet stay level
			s.Bone("foot" + k);
			Foot?.Invoke(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Turn(Twist, Bow, Lean);
		s.Bone("torso");
		s.Push(); Torso?.Invoke(s); s.Pop();
		s.Move(0, TorsoHeight, 0);
		foreach (int side in new[] { -1, 1 }) {
			var a = side > 0 ? RightArm : LeftArm;
			string k = side > 0 ? "R" : "L";
			s.Push();
			s.Move(side * ShoulderWidth, -0.8f, 0);
			s.Turn(0, -a.Raise, -side * a.Out);
			s.Bone("arm" + k);
			UpperArm?.Invoke(s, side, ArmLength / 2);
			s.Move(0, -ArmLength / 2, 0);
			s.Turn(0, -a.Bend);
			s.Bone("fore" + k);
			Forearm?.Invoke(s, side, ArmLength / 2);
			s.Move(0, -ArmLength / 2, 0);
			s.Bone("hand" + k);
			Hand?.Invoke(s, side);
			s.End(); s.End(); s.End();
			s.Pop();
		}
		s.Move(0, NeckHeight, 0);
		s.Turn(HeadTurn, HeadBow, HeadLean);
		s.Bone("head");
		Head?.Invoke(s);
		s.End(); s.End();
		s.Pop();
	}
}
}
