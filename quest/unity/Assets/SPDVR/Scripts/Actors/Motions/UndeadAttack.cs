// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: in a wide stride it swings the left arm (L, at -x) out behind it, brings the fist up behind the ear, and punches straight across in front of its chest;
/// the blow lands after the third frame. The other arm stays off the body and goes back; the skull stays level.
/// Here: hips, then chest turn away while the left arm sweeps low out behind and up, until the fist is cocked beside the ear, elbow sharp, claws closed, jaw dropping open,
/// the right arm forward as a counterweight. The left foot steps into the stride; hips, chest, shoulder and elbow unwind one after the other and the fist shoots
/// forward and across to the middle, well in front of the beard (0.2 s), while the right arm is thrown back. A short hold. Then there is too much swing for so few bones: the fist
/// runs on down to the other side, the skull lurches off after it a moment late and the jaw claps shut, beard, ribs and claws rattle on, and it steps back and settles.
/// Calm must stay 0: part of a rolling skull's turn would leave it askew and make it jump.
sealed class UndeadAttack : Motion {
	public UndeadAttack() { Length = 0.9f; Hit = 0.2f; Calm = 0; Frames = new[] { 14, 15, 16 }; Fps = 15; }

	static readonly Curve
		// the pelvis: turn, and where it goes
		hipYaw = new Curve(0, 0, 0.075f, -20, 0.17f, 26, 0.24f, 28, 0.54f, -4, 0.72f, 1.5f, 0.9f, 0),
		hipX = new Curve(0, 0, 0.08f, 0.6f, 0.19f, -0.3f, 0.3f, 0.4f, 0.6f, -0.15f, 0.9f, 0),
		hipY = new Curve(0, 0, 0.08f, -0.5f, 0.13f, -0.2f, 0.2f, -0.8f, 0.3f, -1, 0.5f, 0.05f, 0.64f, -0.25f, 0.78f, 0.05f, 0.9f, 0),
		hipZ = new Curve(0, 0, 0.08f, -1.3f, 0.195f, 2.8f, 0.24f, 2.7f, 0.57f, -0.5f, 0.75f, 0.15f, 0.9f, 0),
		// the chest, a little later
		yaw = new Curve(0, 0, 0.09f, -34, 0.195f, 52, 0.235f, 52.5f, 0.31f, 63, 0.58f, -10, 0.76f, 3, 0.9f, 0),
		bow = new Curve(0, 0, 0.085f, -13, 0.2f, 14, 0.235f, 15, 0.3f, 23, 0.56f, -6, 0.74f, 2, 0.9f, 0),
		lean = new Curve(0, 0, 0.09f, 9, 0.2f, -2, 0.32f, 8, 0.58f, -3, 0.76f, 1, 0.9f, 0),
		// the left fist, px from where it hangs at rest
		fistX = new Curve(0, 0, 0.045f, -3, 0.09f, -0.4f, 0.135f, -1.4f, 0.165f, 1.1f, 0.2f, 6.5f, 0.235f, 7.1f, 0.32f, 11.6f, 0.44f, 6.5f, 0.6f, -1.5f, 0.76f, 0.4f, 0.9f, 0),
		fistY = new Curve(0, 0, 0.045f, 2.4f, 0.09f, 8.6f, 0.135f, 9, 0.165f, 7, 0.2f, 4, 0.235f, 3.8f, 0.31f, -0.2f, 0.44f, -0.3f, 0.6f, 0.9f, 0.9f, 0),
		fistZ = new Curve(0, 0, 0.045f, -4.5f, 0.09f, -3, 0.135f, 0.6f, 0.165f, 4.9f, 0.2f, 13, 0.235f, 12.6f, 0.32f, 7.5f, 0.44f, 3.5f, 0.6f, -1.8f, 0.76f, 0.4f, 0.9f, 0),
		elbowUp = new Curve(0, 0, 0.09f, 70, 0.14f, 75, 0.2f, 45, 0.3f, 30, 0.55f, 0, 0.9f, 0),
		shrug = new Curve(0, 0, 0.09f, 1, 0.14f, 1, 0.2f, -0.8f, 0.3f, -0.8f, 0.5f, 0, 0.9f, 0),
		thrust = new Curve(0, 0, 0.15f, 0, 0.2f, 1, 0.235f, 0.95f, 0.38f, 0, 0.9f, 0),
		closed = new Curve(0, 0, 0.02f, 15, 0.085f, -112, 0.3f, -112, 0.43f, 25, 0.64f, -12, 0.9f, 0),
		// the right arm
		otherPitch = new Curve(0, 0, 0.09f, -36, 0.205f, 52, 0.29f, 64, 0.59f, -18, 0.77f, 6, 0.9f, 0),
		otherOut = new Curve(0, 0, 0.09f, 26, 0.15f, 22, 0.21f, 26, 0.31f, 28, 0.62f, -3, 0.9f, 0),
		otherBend = new Curve(0, 0, 0.1f, -22, 0.24f, 15, 0.36f, -30, 0.64f, 8, 0.9f, 0),
		// skull and jaw
		lurch = new Curve(0, 0, 0.12f, -0.5f, 0.21f, 0, 0.295f, 1.9f, 0.48f, -0.6f, 0.64f, 0.2f, 0.9f, 0),
		jaw = new Curve(0, 0, 0.1f, 22, 0.14f, 25, 0.2f, 15, 0.26f, 17, 0.3f, -2, 0.345f, 9, 0.39f, 0, 0.44f, 4, 0.49f, 0, 0.54f, 2, 0.6f, 0, 0.9f, 0),
		aside = new Curve(0, 0, 0.1f, 0.9f, 0.15f, 0.9f, 0.2f, 0, 0.9f, 0), skullUp = new Curve(0, 0, 0.13f, 0, 0.2f, 0.7f, 0.29f, 0.9f, 0.4f, 0, 0.9f, 0),
		// the feet: left forward, right back; the left one returns first
		stepL = new Curve(0, 0, 0.08f, -0.3f, 0.165f, 3.6f, 0.36f, 3.6f, 0.5f, 0, 0.9f, 0), liftL = new Curve(0, 0, 0.08f, 0.3f, 0.125f, 1.2f, 0.165f, 0, 0.36f, 0, 0.43f, 0.9f, 0.5f, 0, 0.9f, 0),
		stepR = new Curve(0, 0, 0.03f, 0, 0.085f, -1.5f, 0.52f, -1.5f, 0.66f, 0, 0.9f, 0), liftR = new Curve(0, 0, 0.03f, 0.1f, 0.06f, 0.6f, 0.085f, 0, 0.52f, 0, 0.59f, 0.8f, 0.66f, 0, 0.9f, 0),
		heelR = new Curve(0, 0, 0.13f, 0, 0.2f, 28, 0.29f, 32, 0.44f, 0, 0.9f, 0);

	/// Loose bones after a blow at this moment.
	static float Rattle(float t, float from, float perSecond, float fade) {
		float a = t - from; if (a <= 0) return 0;
		float end = 1 - t / 0.9f; return (float)(Math.Sin(a * perSecond * 2 * Math.PI) * Math.Exp(-a * fade)) * Math.Min(1, end * 3);
	}

	public override void Pose(Poser p, float t) {
		float hy = hipYaw.At(t), hx = hipX.At(t), h = hipY.At(t), hz = hipZ.At(t), y = yaw.At(t), b = bow.At(t), l = lean.At(t);
		p["torso"].Move(hx, h, hz); p["torso"].Turn(y, b, l);
		p["hips"].Turn(hy - y, -b * 0.7f, -l);
		float s = Sculptor.Sin(hy) * 1.7f;
		p["legL"].Move(hx, h, hz + s); p["legR"].Move(hx, h, hz - s);
		float heel = heelR.At(t);
		p["footR"].Turn(0, heel); p.Plant("legR", "shinR", "footR", 0.2f * stepR.At(t) * -1, liftR.At(t) + Sculptor.Sin(heel) * 2.2f, stepR.At(t));
		p.Plant("legL", "shinL", "footL", 0, liftL.At(t), stepL.At(t));

		// the blow
		float up = shrug.At(t), far = thrust.At(t); p["armL"].Move(-0.5f * Math.Max(0, up), up, 0.9f * far); p["armL"].SY *= 1 + 0.1f * far; p["armL"].Turn(0, 0, elbowUp.At(t));
		var r = p.Rig.Bones[p.Rig.Find("handL")].Rest;
		p.Reach("armL", "foreL", "handL", r.X + fistX.At(t), r.Y + fistY.At(t), r.Z + fistZ.At(t));
		p["fingersL"].Turn(0, closed.At(t) + 16 * Rattle(t, 0.4f, 9, 6));
		// the counterweight
		p["armR"].Turn(0, otherPitch.At(t), -otherOut.At(t)); p["foreR"].Turn(0, otherBend.At(t));
		p["fingersR"].Turn(0, -0.35f * otherPitch.At(t) + 20 * Rattle(t, 0.22f, 8, 5));

		// looks at its victim all the time; the skull is heavy and comes late
		p["head"].X += aside.At(t); p["head"].Turn(-y * 0.92f, -b * 0.85f, -l * 0.8f);
		float u = lurch.At(t);
		p["skull"].Move(0, skullUp.At(t), u); p["skull"].Turn(3 * Rattle(t, 0.25f, 5, 5), 7 * u, 7 * Rattle(t, 0.24f, 4, 5));
		p["jaw"].Pitch += jaw.At(t);
		p["beardTip"].Turn(6 * Rattle(t, 0.22f, 3.5f, 4), -0.35f * jaw.At(t) - 16 * Rattle(t, 0.2f, 4, 4.5f), 9 * Rattle(t, 0.24f, 3, 4));
		p["ribs"].Turn(5 * Rattle(t, 0.2f, 9, 6), 3 * Rattle(t, 0.22f, 11, 6)); p["ribs"].Y += 0.25f * Rattle(t, 0.2f, 12, 6);
	}
}
}
