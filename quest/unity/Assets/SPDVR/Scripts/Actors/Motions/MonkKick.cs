// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original's 5 6 5 at 10 fps: the right knee (+x) is drawn up with the shin hanging, the leg shoots out level at belt height, sole first, one fist flies up
/// beside the head, the knee comes back. He stands on the left leg. The blow counts at the end of the third frame (3 / 10 s).
/// Here: the weight goes onto the left foot, which slips in under him, and the knee snaps up (0.14 s); the hips drive forward, the trunk leans away and the leg
/// is rammed out (0.3 s), the left fist beside the head, the right arm swept back, the eyes on the target. The knee whips back to the drawn-up position and waits
/// there on one leg (0.45 s), the foot swings down in an arc behind him (0.66 s), the left one steps out again, he gives in the knees and springs back into the guard.
sealed class MonkKick : Motion {
	public MonkKick() { Length = 1; Hit = 0.3f; Frames = new[] { 5, 6, 5 }; Fps = 10; Calm = 0.1f; }

	const float Down = 0.66f; // the kicking foot is back on its spot, with the leg as long as at rest

	// hips and standing leg
	static readonly Curve hipX = new Curve(0, 0, 0.12f, -1.5f, 0.3f, -1.3f, 0.5f, -1.5f, 0.72f, 0.3f, 0.86f, 0, 1, 0), hipY = new Curve(0, 0, 0.05f, -0.5f, 0.15f, 0.8f, 0.3f, 1, 0.47f, 0.8f, 0.58f, 0.45f, 0.66f, 0.25f, 0.765f, -1.25f, 0.89f, 0.35f, 1, 0),
		hipZ = new Curve(0, 0, 0.15f, -0.6f, 0.3f, 2.1f, 0.34f, 2.1f, 0.47f, 0, 0.72f, -0.5f, 0.9f, 0.1f, 1, 0), hipYaw = new Curve(0, 0, 0.14f, 6, 0.29f, -18, 0.34f, -18, 0.48f, -2, 0.7f, 5, 0.88f, -1, 1, 0),
		stepX = new Curve(0, 0, 0.02f, 0, 0.12f, 1.3f, 0.66f, 1.3f, 0.8f, 0, 1, 0), stepY = new Curve(0, 0, 0.02f, 0, 0.07f, 0.5f, 0.12f, 0, 0.66f, 0, 0.73f, 0.6f, 0.8f, 0, 1, 0), stepZ = new Curve(0, 0, 0.02f, 0, 0.12f, -1.3f, 0.66f, -1.3f, 0.8f, 0, 1, 0);
	// the heel of the standing foot turns in as the hip drives through
	static readonly Curve pivot = new Curve(0, 0, 0.15f, 0, 0.3f, -24, 0.36f, -24, 0.52f, 0, 1, 0);
	// kicking leg: where the ankle is
	static readonly Curve footX = new Curve(0, 0, 0.14f, -3, 0.3f, -3.6f, 0.34f, -3.6f, 0.45f, -3, 0.66f, 0, 1, 0), footY = new Curve(0, 0, 0.14f, 3.3f, 0.19f, 3.7f, 0.27f, 5.1f, 0.3f, 5.3f, 0.34f, 5.3f, 0.43f, 3.7f, 0.49f, 3.3f, 0.6f, 1.3f, 0.66f, 0, 1, 0),
		footZ = new Curve(0, 0, 0.14f, 4.4f, 0.19f, 4.3f, 0.3f, 13, 0.34f, 13, 0.43f, 4.6f, 0.49f, 4.2f, 0.6f, -0.6f, 0.66f, 0, 1, 0), slide = new Curve(0, 0, 0.19f, 0, 0.3f, 1.2f, 0.34f, 1.2f, 0.43f, 0, 1, 0),
		thigh = new Curve(0, 0, 0.14f, 1, 0.47f, 1, 0.66f, 0, 1, 0), toes = new Curve(0, 0, 0.14f, 18, 0.2f, 10, 0.28f, -2, 0.34f, -2, 0.44f, 18, 0.56f, 20, 0.66f, 0, 1, 0);
	// trunk and head
	static readonly Curve bow = new Curve(0, 0, 0.14f, 7, 0.3f, -18, 0.34f, -18, 0.47f, -2, 0.75f, 8, 0.9f, -1.5f, 1, 0), twist = new Curve(0, 0, 0.14f, -8, 0.3f, 12, 0.35f, 11, 0.5f, -2, 0.74f, -4, 1, 0),
		side = new Curve(0, 0, 0.14f, -5, 0.3f, -3, 0.48f, -5, 0.7f, 2, 0.88f, 0, 1, 0), nod = new Curve(0, 0, 0.15f, -4, 0.31f, 15, 0.36f, 15, 0.5f, 1, 0.77f, -5, 0.92f, 1, 1, 0);
	// fists: where they are; fling: how far the arms have opened
	static readonly Curve flingL = new Curve(0, 0, 0.18f, 0, 0.3f, 1, 0.37f, 1.03f, 0.54f, 0.1f, 1, 0), flingR = new Curve(0, 0, 0.19f, 0, 0.32f, 1, 0.38f, 1.04f, 0.58f, 0.1f, 1, 0),
		lx = new Curve(0, 0, 0.13f, -1.2f, 0.3f, -3.3f, 0.37f, -3.4f, 0.54f, -1.5f, 0.76f, 0.2f, 1, 0), ly = new Curve(0, 0, 0.06f, -0.4f, 0.15f, 0.7f, 0.3f, 3.9f, 0.37f, 4.1f, 0.56f, 0.5f, 0.77f, -1.3f, 0.91f, 0.4f, 1, 0), lz = new Curve(0, 0, 0.14f, -0.9f, 0.3f, -3, 0.37f, -3.2f, 0.56f, -0.5f, 0.76f, 0.3f, 1, 0),
		rx = new Curve(0, 0, 0.13f, -1.2f, 0.32f, 2.2f, 0.38f, 2.3f, 0.56f, -1, 0.78f, 0.3f, 1, 0), ry = new Curve(0, 0, 0.07f, -0.4f, 0.16f, 1, 0.32f, -2.8f, 0.38f, -2.9f, 0.58f, 0.3f, 0.79f, -1.2f, 0.93f, 0.3f, 1, 0), rz = new Curve(0, 0, 0.15f, 0.2f, 0.32f, -7, 0.38f, -7.2f, 0.58f, -0.3f, 0.79f, 0.3f, 1, 0);
	// what comes late
	static readonly Curve ends = new Curve(0, 0, 0.09f, 14, 0.2f, -30, 0.35f, -62, 0.46f, 18, 0.58f, -16, 0.72f, 12, 0.82f, -18, 0.92f, 6, 1, 0), chin = new Curve(0, 0, 0.17f, 7, 0.33f, -13, 0.45f, 9, 0.6f, -4, 0.78f, 8, 0.9f, -4, 1, 0);

	public override void Pose(Poser p, float t) {
		float old = p.Row == 0 ? 0 : 1; // the senior kicks a little higher and lands softer
		float yaw = hipYaw.At(t), up = hipY.At(t), k = thigh.At(t), s = slide.At(t);
		p["hips"].Move(hipX.At(t), up < 0 ? up * (1 - 0.25f * old) : up, hipZ.At(t)); p["hips"].Turn(yaw, 0);
		p["legL"].Pitch += 15 * k; p["shinL"].Turn(0, -32 * k, 18 * k); // it stands nearly straight
		p["footL"].Yaw += pivot.At(t);
		p.Plant("legL", "shinL", "footL", stepX.At(t), stepY.At(t), stepZ.At(t));

		p["legR"].Turn(-yaw * k, -125 * k); p["shinR"].Y -= s; p["footR"].Y -= s; p["footR"].Pitch += toes.At(t);
		if (t < Down) Lead(p, "legR", "shinR", "footR", footX.At(t), footY.At(t) * (1 + 0.1f * old), footZ.At(t), k);
		else p.Plant("legR", "shinR", "footR");
		float bend = 24 * Math.Max(0, -up); // the knees give when he sinks
		p["legL"].Pitch -= bend / 2; p["shinL"].Pitch += bend;
		if (t >= Down) { p["legR"].Pitch -= bend / 2; p["shinR"].Pitch += bend; }

		float b = bow.At(t), w = twist.At(t), r = side.At(t);
		p["torso"].Turn(w * 0.4f, b * 0.6f, r); p["chest"].Turn(w * 0.6f, b * 0.4f);
		p["head"].Turn(-w - yaw, nod.At(t), -r); p["beard"].Pitch += chin.At(t);

		float l = flingL.At(t), g = flingR.At(t);
		p["armL"].Turn(0, -30 * l, 45 * l); p["armR"].Turn(0, 40 * g, -20 * g);
		Lead(p, "armL", "foreL", "handL", lx.At(t), ly.At(t), lz.At(t), 0);
		Lead(p, "armR", "foreR", "handR", rx.At(t), ry.At(t), rz.At(t), 0);
		float e = ends.At(t); p["sashR"].Turn(0, e, e * 0.15f); p["sashL"].Turn(0, ends.At(t - 0.025f) * 0.85f, 0);
	}

	/// Brings the end of a limb so far from where it is at rest.
	static void Lead(Poser p, string up, string mid, string end, float x, float y, float z, float bend) {
		ref readonly var r = ref p.Rig.Bones[p.Rig.Find(end)].Rest;
		p.Reach(up, mid, end, r.X + x, r.Y + y, r.Z + z, bend);
	}
}
}
