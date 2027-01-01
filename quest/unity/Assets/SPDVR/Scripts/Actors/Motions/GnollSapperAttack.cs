// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Up close. Original: frames 2 3 0 at 12 fps, 0.25 s, the blow lands at the end: the far fist (R) goes out in front while the near one (L) is drawn back at
/// the hip; then the near arm (L) sweeps low across the belly to the other side, and the far one is pulled back. A short punch and a heavy hook.
/// Here: it sinks and winds up like a spring, the R fist jabbing out as a feint while the L elbow goes back and outwards, ears flat, eyes on the target.
/// Then hips, trunk and shoulder whip round one after the other, the L foot stamps forward and the L fist swings in a wide flat arc at the height of the belly,
/// furthest forward at the blow, with a snarl. The weight of the paw carries on across to the other side; satchel, mane and tail whip after it, the stones hop.
/// It heaves itself back, swings a little too far, and settles.
sealed class GnollSapperAttack : Motion {
	public GnollSapperAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// hips and trunk; yaw > 0 brings the L shoulder forwards
		hips = new Curve(0, 0, 0.1f, -12, 0.22f, 15, 0.28f, 16, 0.4f, 12, 0.72f, -3, 0.95f, 0),
		sink = new Curve(0, 0, 0.11f, -0.9f, 0.25f, -0.1f, 0.42f, -0.6f, 0.72f, 0.2f, 0.95f, 0),
		ahead = new Curve(0, 0, 0.1f, -1, 0.25f, 1.5f, 0.3f, 1.6f, 0.45f, 1.1f, 0.75f, -0.3f, 0.95f, 0),
		twist = new Curve(0, 0, 0.115f, -28, 0.25f, 30, 0.34f, 38, 0.45f, 30, 0.73f, -10, 0.95f, 0),
		bow = new Curve(0, 0, 0.11f, -7, 0.25f, 8, 0.33f, 11, 0.5f, 6, 0.74f, -6, 0.95f, 0),
		lean = new Curve(0, 0, 0.11f, -6, 0.25f, 4, 0.36f, 8, 0.75f, -1.5f, 0.95f, 0),
		// the heavy arm: lift, swing across (yaw > 0), elbow (pitch < 0 bends it), away from the trunk
		liftL = new Curve(0, 0, 0.12f, 72, 0.18f, 10, 0.25f, -75, 0.29f, -76, 0.4f, -68, 0.77f, 16, 0.95f, 0),
		acrossL = new Curve(0, 0, 0.12f, -10, 0.2f, -48, 0.25f, -32, 0.275f, -24, 0.38f, 40, 0.46f, 42, 0.78f, -3, 0.95f, 0),
		elbowL = new Curve(0, 0, 0.12f, -58, 0.19f, -40, 0.25f, 26, 0.29f, 24, 0.4f, 6, 0.57f, -24, 0.82f, 5, 0.95f, 0),
		outL = new Curve(0, 0, 0.12f, 22, 0.19f, 26, 0.25f, -4, 0.4f, -6, 0.78f, 3, 0.95f, 0),
		push = new Curve(0, 0, 0.11f, -0.5f, 0.25f, 1.8f, 0.3f, 1.8f, 0.45f, 0.8f, 0.75f, -0.1f, 0.95f, 0), // the shoulder goes with it
		// the other one: jabs, then is torn back as the counterweight
		liftR = new Curve(0, 0, 0.1f, -52, 0.14f, -46, 0.26f, 34, 0.36f, 42, 0.52f, 24, 0.8f, -14, 0.95f, 0),
		elbowR = new Curve(0, 0, 0.05f, -25, 0.1f, 8, 0.14f, 4, 0.25f, -60, 0.36f, -66, 0.58f, -25, 0.82f, 4, 0.95f, 0),
		acrossR = new Curve(0, 0, 0.1f, 34, 0.14f, 30, 0.26f, 0, 0.95f, 0),
		outR = new Curve(0, 0, 0.1f, -8, 0.26f, -20, 0.38f, -22, 0.8f, 2, 0.95f, 0),
		fist = new Curve(0, 0, 0.08f, 1, 0.5f, 1, 0.68f, -0.25f, 0.95f, 0),
		jaw = new Curve(0, 0, 0.1f, 5, 0.21f, 26, 0.29f, 22, 0.39f, 32, 0.6f, 8, 0.7f, 0, 0.95f, 0),
		ears = new Curve(0, 0, 0.1f, -38, 0.4f, -46, 0.66f, 8, 0.8f, -3, 0.95f, 0),
		step = new Curve(0, 0, 0.1f, 0, 0.22f, 2.8f, 0.56f, 2.8f, 0.78f, 0, 0.95f, 0),
		foot = new Curve(0, 0, 0.1f, 0, 0.16f, 0.9f, 0.22f, 0, 0.56f, 0, 0.67f, 0.7f, 0.78f, 0, 0.95f, 0),
		// what hangs on it comes late
		drag = new Curve(0, 0, 0.14f, 20, 0.28f, -42, 0.42f, 30, 0.57f, -16, 0.74f, 9, 0.95f, 0),
		flare = new Curve(0, 0, 0.13f, -8, 0.3f, -34, 0.44f, 16, 0.6f, -10, 0.78f, 4, 0.95f, 0),
		hop = new Curve(0, 0, 0.24f, 0, 0.34f, 1.3f, 0.45f, 0, 0.52f, 0.45f, 0.6f, 0, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t), l = lean.At(t);
		p["body"].Turn(h, 0); p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(w, b, l); p["torso"].Z += push.At(t) * 0.6f; p["armL"].Z += push.At(t) * 0.6f;
		// the eyes stay on the target
		p["head"].Turn(-(h + w) * 0.9f, -b * 0.9f, (h + w) * 0.22f - l * 0.8f); p["head"].Z -= push.At(t) * 0.9f;
		p["jaw"].Pitch += jaw.At(t);
		p["earR"].Pitch += ears.At(t); p["earL"].Pitch += ears.At(t - 0.02f);

		p["armL"].Turn(acrossL.At(t), liftL.At(t), outL.At(t)); p["foreL"].Pitch += elbowL.At(t);
		p["armR"].Turn(acrossR.At(t), liftR.At(t), outR.At(t)); p["foreR"].Pitch += elbowR.At(t);
		float f = fist.At(t) * 55; p["fingersL"].Pitch += f; p["fingersR"].Pitch += f;

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL", 0, foot.At(t), step.At(t));

		p["tail1"].Turn(drag.At(t), -flare.At(t) * 0.6f); p["tail2"].Turn(drag.At(t - 0.05f), -flare.At(t - 0.05f) * 0.5f);
		p["mane1"].Turn(drag.At(t) * 0.3f, flare.At(t)); p["mane2"].Turn(drag.At(t - 0.025f) * 0.4f, flare.At(t - 0.025f)); p["mane3"].Turn(drag.At(t - 0.05f) * 0.5f, flare.At(t - 0.05f));
		p["crest1"].Pitch -= flare.At(t) * 0.5f; p["crest2"].Pitch -= flare.At(t - 0.02f) * 0.6f; p["crest3"].Pitch -= flare.At(t - 0.04f) * 0.6f;
		p["satchel"].Turn(0, -System.Math.Abs(drag.At(t - 0.02f)) * 0.4f, -drag.At(t - 0.02f) * 0.45f);
		p["stone1"].Y += hop.At(t); p["stone2"].Y += hop.At(t - 0.04f) * 0.8f;
	}
}
}
