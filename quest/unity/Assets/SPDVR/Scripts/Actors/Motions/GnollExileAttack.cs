// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Thrusts the spear; the same at one and at two cells.
/// 0-0.12 s: sinks onto the back foot, the left shoulder and paw go back beside the ribs, the spear swoops down from upright until it aims at the target, slanting
/// a little upwards; the right paw reaches out in front as guard. 0.12-0.25 s: steps in with the left foot, the right one follows, hips, torso, shoulder and arm drive forwards one after
/// the other, the shaft slides on through the fist; the spear ends exactly level, the right arm swings back. The jaw snaps open, tassels stream back and whip forwards on the stop.
/// Short shiver of the shaft, then a jerk pulls it back, the spear swings up past upright and the butt is set down with a dip of the knees; tail and skirt settle last.
sealed class GnollExileAttack : Motion {
	public GnollExileAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }
	static readonly Curve ahead = new Curve(0, 0, 0.11f, -1.5f, 0.245f, 3.4f, 0.29f, 3.3f, 0.42f, 1.7f, 0.66f, -0.3f, 0.82f, 0.1f, 0.95f, 0),
		sink = new Curve(0, 0, 0.11f, -0.6f, 0.17f, -0.1f, 0.25f, -0.5f, 0.3f, -0.5f, 0.56f, 0.2f, 0.71f, -0.6f, 0.85f, 0.08f, 0.95f, 0),
		twist = new Curve(0, 0, 0.115f, -34, 0.245f, 31, 0.29f, 30.5f, 0.42f, 9, 0.6f, -9, 0.8f, 2, 0.95f, 0),
		bow = new Curve(0, 0, 0.11f, -11, 0.25f, 13, 0.29f, 13, 0.43f, 0, 0.58f, -6, 0.73f, 5, 0.86f, -0.8f, 0.95f, 0),
		// the left arm: shoulder forwards, to the middle, inwards, elbow
		raise = new Curve(0, 0, 0.12f, -74, 0.25f, 92, 0.29f, 91, 0.39f, 20, 0.6f, -8, 0.76f, 4, 0.95f, 0), yaw = new Curve(0, 0, 0.12f, 0, 0.25f, -24, 0.29f, -24, 0.42f, 0, 0.95f, 0),
		inwards = new Curve(0, 0, 0.12f, 4, 0.25f, 10, 0.3f, 10, 0.5f, 0, 0.95f, 0), bend = new Curve(0, 0, 0.12f, 64, 0.25f, -54, 0.29f, -52, 0.39f, 16, 0.6f, 10, 0.76f, -5, 0.95f, 0),
		// the spear in the room: 0 upright, 90 level; its point to +x; its slide through the fist
		aim = new Curve(0, 0, 0.03f, 3, 0.12f, 66, 0.25f, 90, 0.3f, 90, 0.4f, 74, 0.61f, -10, 0.74f, 3, 0.86f, -0.7f, 0.95f, 0), side = new Curve(0, 0, 0.12f, -9, 0.25f, 9, 0.3f, 9, 0.5f, 0, 0.95f, 0),
		slide = new Curve(0, 0, 0.12f, -1, 0.25f, 2.2f, 0.3f, 2.1f, 0.44f, 0.5f, 0.6f, 1.1f, 0.71f, 0, 0.95f, 0),
		guard = new Curve(0, 0, 0.12f, 58, 0.17f, 48, 0.27f, -62, 0.32f, -60, 0.56f, 14, 0.77f, -6, 0.95f, 0), guardBend = new Curve(0, 0, 0.12f, -24, 0.27f, 8, 0.44f, 16, 0.95f, 0),
		guardOut = new Curve(0, 0, 0.12f, 6, 0.27f, -12, 0.5f, -4, 0.95f, 0),
		// the left foot steps in, the right one is pulled along on its toes; then both go back
		step = new Curve(0, 0, 0.1f, 0, 0.235f, 4, 0.44f, 4, 0.63f, 0, 0.95f, 0), lift = new Curve(0, 0, 0.1f, 0, 0.17f, 1.2f, 0.235f, 0, 0.44f, 0, 0.53f, 1, 0.63f, 0, 0.95f, 0),
		drag = new Curve(0, 0, 0.14f, 0, 0.26f, 1.8f, 0.34f, 1.8f, 0.48f, 0, 0.95f, 0),
		look = new Curve(0, 0, 0.11f, -6, 0.25f, 5, 0.31f, 6, 0.45f, -4, 0.62f, -5, 0.77f, 3, 0.95f, 0),
		jaw = new Curve(0, 0, 0.12f, 6, 0.24f, 30, 0.34f, 27, 0.5f, 3, 0.56f, 0, 0.95f, 0), fangs = new Curve(0, 0, 0.13f, 0, 0.2f, 1, 0.4f, 1, 0.48f, 0, 0.95f, 0),
		stream = new Curve(0, 0, 0.1f, 15, 0.2f, 55, 0.25f, 30, 0.31f, -75, 0.38f, 40, 0.5f, -25, 0.64f, 30, 0.76f, -16, 0.86f, 6, 0.95f, 0),
		late = new Curve(0, 0, 0.14f, 10, 0.28f, -18, 0.38f, 14, 0.53f, -11, 0.68f, 9, 0.81f, -5, 0.95f, 0),
		ears = new Curve(0, 0, 0.1f, 6, 0.24f, -32, 0.34f, 14, 0.5f, -8, 0.7f, 8, 0.82f, -3, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		int spear = p.Rig.Find("spear"), head = p.Rig.Find("head");
		Affine spearBefore = Turned(p, spear), headBefore = Turned(p, head); // where the idle alone points them

		float tw = twist.At(t), b = bow.At(t), l = late.At(t), g = guard.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(tw, b);
		p["armL"].Turn(yaw.At(t), -raise.At(t), inwards.At(t)); p["foreL"].Pitch -= bend.At(t);
		p["armR"].Turn(0, -g, guardOut.At(t)); p["foreR"].Pitch -= guardBend.At(t);
		p["clawsR"].Pitch -= g * 0.4f;
		p.Plant("legL", "shinL", "footL", 0, lift.At(t), step.At(t)); p.Plant("legR", "shinR", "footR", 0, 0, drag.At(t));

		// the spear and the face point where they should, whatever arm and torso do
		float shiver = t > Hit && t < 0.4f ? (0.4f - t) / 0.15f * 2.2f * (float)Math.Sin((t - Hit) * 150) : 0;
		Face(p, spear, Affine.Turn(side.At(t), aim.At(t) + shiver, 0) * spearBefore);
		Face(p, head, Affine.Turn(tw * 0.08f, look.At(t), tw * -0.1f) * headBefore);
		ref var s = ref p.Joints[spear]; var turned = Affine.Turn(s.Yaw, s.Pitch, s.Roll); float y = slide.At(t); // along the shaft, as it lies now
		s.Move(turned.B * y, turned.E * y, turned.H * y);
		p["head"].Z += Math.Max(0, b) * 0.05f;
		float w = stream.At(t);
		p["tasselR"].Turn(0, w * 0.5f, -w * 0.35f); p["tasselL"].Turn(0, w * 0.4f, w * 0.45f);

		p["jaw"].Pitch += jaw.At(t); p["fangs"].Show = fangs.At(t);
		p["skirt"].Turn(-tw * 0.25f, l * 0.5f);
		p["tail1"].Turn(-l * 1.2f - tw * 0.3f, l); p["tail2"].Turn(-l * 1.5f, l * 1.3f);
		float e = ears.At(t); p["earR"].Pitch += e; p["earL"].Pitch += e * 0.8f;
		p["mane1"].Pitch += e * 0.3f; p["mane2"].Pitch += e * 0.35f; p["mane3"].Pitch += l * 0.6f; p["mane4"].Pitch += l * 0.7f; p["mane5"].Pitch += l * 0.6f;
	}

	/// Turns a part so that in the room it is turned as given.
	static void Face(Poser p, int bone, in Affine to) {
		ref var j = ref p.Joints[bone]; j.Yaw = j.Pitch = j.Roll = 0;
		var m = Turned(p, bone).Inverse() * to;
		j.Pitch = Degrees(Math.Asin(Math.Max(-1, Math.Min(1, -m.F)))); j.Yaw = Degrees(Math.Atan2(m.C, m.I)); j.Roll = Degrees(Math.Atan2(-m.D, m.E));
	}
	static float Degrees(double radians) => (float)(radians * 180 / Math.PI);
	/// How a part is turned in the room by all that was posed so far.
	static Affine Turned(Poser p, int bone) {
		var m = Affine.One;
		for (int i = bone; i > 0; i = p.Rig.Bones[i].Parent) { ref var j = ref p.Joints[i]; m = p.Rig.Bones[i].FromParent * (Affine.Turn(j.Yaw, j.Pitch, j.Roll) * m); }
		ref var o = ref p.Joints[0]; m = Affine.Turn(o.Yaw, o.Pitch, o.Roll) * m; m.X = m.Y = m.Z = 0; return m;
	}
}
}
