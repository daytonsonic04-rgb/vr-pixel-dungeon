// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 0 2 3 at 10 fps, the blow lands at 0.3 s: hands limp, then both hands whip up beside the head with the fingers to the ceiling, then it rises, the arms
/// arch high over the head and the claws come down on both sides: a howling "boo!".
/// Smooth: it shrinks back and sinks a little, both arms whip up beside the head with the fingers spread to the ceiling, the right one first, the tail curls forwards
/// under it (0.14 s). Then it rises and swoops at the target, the chest bowed and the face still on the victim; the hands go over in a high arc and reach out on
/// both sides of the face with bent claws, the mouth howls, the tail streams out behind (0.3 s). The claws rake on down and apart, the mouth closes, it floats
/// back a little too far; sleeves, hood and tail swing on, and the hands fall limp last.
sealed class GhostAttack : Motion {
	public GhostAttack() { Length = 1; Hit = 0.3f; Calm = 0.3f; Frames = new[] { 0, 2, 3 }; Fps = 10; }

	static readonly Curve bow = new Curve(0, 0, 0.13f, -11, 0.29f, 16, 0.34f, 17, 0.62f, -4, 0.82f, 1.2f, 1, 0),
		rise = new Curve(0, 0, 0.12f, -0.8f, 0.28f, 1.3f, 0.36f, 1.1f, 0.58f, -0.4f, 0.8f, 0.2f, 1, 0),
		ahead = new Curve(0, 0, 0.13f, -1.8f, 0.3f, 4.8f, 0.34f, 4.7f, 0.66f, -0.8f, 0.86f, 0.15f, 1, 0),
		tall = new Curve(0, 1, 0.12f, 0.94f, 0.22f, 1.06f, 0.33f, 0.98f, 0.5f, 1.02f, 0.7f, 1),
		twist = new Curve(0, 0, 0.13f, 5, 0.3f, -5, 0.45f, -6, 0.7f, 2, 1, 0),
		look = new Curve(0, 0, 0.14f, 6, 0.3f, -13, 0.36f, -14, 0.52f, 2, 0.7f, 5, 1, 0),
		howl = new Curve(0, 0, 0.15f, 0, 0.27f, 1, 0.4f, 1, 0.55f, 0), gape = new Curve(0.15f, 1, 0.28f, 1.45f, 0.4f, 1.4f, 0.55f, 1),
		tail = new Curve(0, 0, 0.13f, -0.3f, 0.31f, 1.1f, 0.38f, 1, 0.58f, -0.25f, 0.74f, 0.2f, 0.87f, 0),
		hood = new Curve(0, 0, 0.15f, -14, 0.3f, 24, 0.5f, -14, 0.68f, 7, 0.9f, 0),
		sleeve = new Curve(0, 0, 0.14f, 22, 0.28f, -24, 0.33f, -18, 0.48f, 20, 0.66f, -9, 0.88f, 0);

	// The right arm in the space of the chest (left: mirrored): where upper arm and forearm point and how far they come out, and the pitch of the hand:
	// 55 hangs limp, -90 fingers to the ceiling, 0 straight ahead.
	static readonly Curve armX = new Curve(0, 1.6f, 0.14f, 1.3f, 0.22f, 1.5f, 0.3f, 2.1f, 0.34f, 2.1f, 0.48f, 1.8f, 1, 1.6f),
		armY = new Curve(0, 0.32f, 0.14f, 0.8f, 0.22f, 1.7f, 0.3f, 1.6f, 0.34f, 1.4f, 0.5f, -0.6f, 0.72f, 0.45f, 1, 0.32f),
		armZ = new Curve(0, 0.52f, 0.14f, -0.35f, 0.3f, 0.9f, 0.34f, 0.9f, 0.55f, 0.7f, 1, 0.52f),
		armOut = new Curve(0, 0, 0.14f, 1.6f, 0.26f, 2, 0.34f, 2, 0.6f, 0.2f, 1, 0),
		foreX = new Curve(0, 1.6f, 0.14f, 0.3f, 0.3f, 1, 0.34f, 1.1f, 0.5f, 1.3f, 0.72f, 1.6f, 1, 1.6f),
		foreY = new Curve(0, 0.48f, 0.14f, 1.8f, 0.22f, 1.9f, 0.3f, 1.2f, 0.34f, 0.9f, 0.48f, -1.3f, 0.74f, 0.7f, 1, 0.48f),
		foreZ = new Curve(0, 0.78f, 0.14f, -0.2f, 0.3f, 1.8f, 0.34f, 1.8f, 0.5f, 1.1f, 1, 0.78f),
		foreOut = new Curve(0, 0, 0.14f, 0.8f, 0.3f, 1.2f, 0.34f, 1.2f, 0.6f, 0, 1, 0),
		hand = new Curve(0, 55, 0.05f, 62, 0.16f, -92, 0.22f, -85, 0.3f, -22, 0.34f, -6, 0.47f, 78, 0.64f, 20, 0.82f, 64, 1, 55),
		claw = new Curve(0, 0, 0.15f, -20, 0.24f, -12, 0.31f, 26, 0.38f, 34, 0.55f, 8, 0.7f, -6, 0.9f, 0),
		fan = new Curve(0, 0, 0.14f, 14, 0.34f, 12, 0.5f, 3, 0.8f, 0),
		late = new Curve(0, 0.02f, 0.14f, 0.022f, 0.3f, 0.035f, 0.5f, 0.035f, 0.8f, 0.035f, 1, 0); // how far the left hand is behind the right one

	static readonly Affine armRest = Along(1.6f, 0.32f, 0.52f), foreRest = Along(1.6f, 0.48f, 0.78f), handRest = Affine.Turn(15, 55, 0),
		toArm = armRest.Inverse(), armToFore = toArm * foreRest, foreToHand = foreRest.Inverse() * handRest;
	const float Deg = (float)(180 / Math.PI);

	public override void Pose(Poser p, float t) {
		ref var chest = ref p["chest"];
		chest.Turn(twist.At(t), bow.At(t)); chest.Move(0, rise.At(t), ahead.At(t)); chest.Squash(tall.At(t));
		p["head"].Turn(-0.8f * twist.At(t), look.At(t));
		p["wail"].Show = howl.At(t); p["wail"].Size(0.85f, gape.At(t), 1); p["wail"].Y += 0.8f - 0.65f * howl.At(t); // it opens from the small mouth down
		p["hood1"].Pitch += hood.At(t); p["hood2"].Pitch += hood.At(t - 0.05f) * 1.3f;
		Tail(ref p["tail1"], t, 7, 2); Tail(ref p["tail2"], t - 0.025f, 9, -3); Tail(ref p["tail3"], t - 0.055f, 11, -4); Tail(ref p["tail4"], t - 0.09f, 14, -5);

		float l = t - late.At(t);
		Arm(ref p["armR"], ref p["foreR"], ref p["handR"], ref p["sleeveR"], t);
		Arm(ref p["armL"], ref p["foreL"], ref p["handL"], ref p["sleeveL"], l);
		Finger(ref p["fingerR1"], t, -1); Finger(ref p["fingerR2"], t - 0.015f, 0); Finger(ref p["fingerR3"], t - 0.03f, 1);
		Finger(ref p["fingerL1"], l, -1); Finger(ref p["fingerL2"], l - 0.015f, 0); Finger(ref p["fingerL3"], l - 0.03f, 1);
	}

	static void Tail(ref Joint j, float t, float pitch, float roll) { float a = tail.At(t); j.Turn(0, a * pitch, a * roll); }
	static void Finger(ref Joint j, float t, int side) => j.Turn(side * fan.At(t), claw.At(t));

	static void Arm(ref Joint arm, ref Joint fore, ref Joint palm, ref Joint sleeve1, float t) {
		var a = Aim(ref arm, armRest, toArm, armX.At(t), armY.At(t), armZ.At(t), armOut.At(t));
		var f = a * armToFore;
		f = Aim(ref fore, f, f.Inverse(), foreX.At(t), foreY.At(t), foreZ.At(t), foreOut.At(t)) * foreToHand;
		float pitch = hand.At(t);
		var h = f.Inverse() * Affine.Turn(15 + 10 * howl.At(t), pitch, 0);
		palm.Turn((float)Math.Atan2(h.C, h.I) * Deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -h.F))) * Deg, (float)Math.Atan2(-h.D, h.E) * Deg);
		sleeve1.Turn(0, 0, sleeve.At(t - 0.04f)); sleeve1.Pitch += sleeve.At(t - 0.06f) * 0.5f;
	}
	/// Turns a part, which stands at 'from', so that it points to (x, y, z) of the chest, and moves it out that way. Gives back how it stands then.
	static Affine Aim(ref Joint j, in Affine from, in Affine back, float x, float y, float z, float far) {
		float a = back.A * x + back.B * y + back.C * z, b = back.D * x + back.E * y + back.F * z, c = back.G * x + back.H * y + back.I * z, k = far / (float)Math.Sqrt(a * a + b * b + c * c);
		float yaw = (float)Math.Atan2(a, c) * Deg, pitch = (float)Math.Atan2(-b, Math.Sqrt(a * a + c * c)) * Deg;
		j.Turn(yaw, pitch); j.Move(a * k, b * k, c * k);
		return from * Affine.Turn(yaw, pitch, 0);
	}
	static Affine Along(float x, float y, float z) => Affine.Turn((float)Math.Atan2(x, z) * Deg, (float)Math.Atan2(-y, Math.Sqrt(x * x + z * z)) * Deg, 0);
}
}
