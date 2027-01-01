// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The shot from afar (attack and zap of the original are the same: 0 3 4 at 15 fps; only the tail acts, claws and face stay turned to the target).
/// Aim, 0 to 0.09 s: the body draws back and crouches on its planted legs, the tail coils back from the root, the bulb tips up until the sting looks
/// level at the target, and a green drop swells at its tip. The claws lift and open, the right one first.
/// Whip, to 0.2 s: trunk, abdomen and the links of the tail go forward one after the other, until the tail lies stretched long over the head and the
/// sting thrusts level at the target. There the drop is gone: the game draws the spear that leaves at Hit.
/// Recoil, to 0.5 s: the tail springs back and up past its rest, the links trailing, the trunk rocks back and the knees give. Then it swings out with
/// one small overshoot, the bulb last, and the claws close and settle one after the other. The head keeps looking at the target.
sealed class ScorpioAttack : Motion {
	public ScorpioAttack() { Length = 0.95f; Hit = 0.2f; Frames = new[] { 0, 3, 4 }; Fps = 15; }

	static readonly Curve ahead = new Curve(0, 0, 0.085f, -1.6f, 0.18f, 2.8f, 0.235f, 2.8f, 0.4f, -1.1f, 0.62f, 0.35f, 0.95f, 0),
		up = new Curve(0, 0, 0.09f, -0.9f, 0.18f, 0.3f, 0.23f, 0.1f, 0.36f, -1, 0.58f, 0.15f, 0.95f, 0),
		bow = new Curve(0, 0, 0.085f, -5, 0.18f, 6, 0.23f, 5, 0.38f, -5, 0.62f, 1.5f, 0.95f, 0),
		hind = new Curve(0, 0, 0.09f, -5, 0.185f, 9, 0.235f, 8.5f, 0.4f, -5, 0.65f, 1, 0.95f, 0),
		tail1 = new Curve(0, 0, 0.08f, -13, 0.19f, 80, 0.235f, 80, 0.39f, -16, 0.63f, 4, 0.95f, 0),
		tail2 = new Curve(0, 0, 0.085f, -6, 0.193f, -14, 0.235f, -14, 0.41f, -9, 0.66f, 2, 0.95f, 0),
		tail3 = new Curve(0, 0, 0.09f, -2, 0.196f, -24, 0.235f, -24, 0.43f, -7, 0.69f, -2, 0.95f, 0),
		tail4 = new Curve(0, 0, 0.095f, 2, 0.2f, -27, 0.24f, -27, 0.45f, -5, 0.72f, -2, 0.95f, 0),
		tail5 = new Curve(0, 0, 0.1f, 5, 0.2f, -22, 0.245f, -23, 0.48f, -3, 0.75f, -3, 0.95f, 0),
		tail6 = new Curve(0, 0, 0.105f, 6, 0.2f, -16, 0.25f, -18, 0.51f, 1, 0.78f, -4, 0.95f, 0),
		bulb = new Curve(0, 0, 0.075f, -60, 0.11f, -66, 0.2f, -70, 0.245f, -68, 0.55f, 5, 0.79f, -9, 0.95f, 0),
		thrust = new Curve(0, 1, 0.1f, 0.9f, 0.2f, 1.35f, 0.235f, 1.3f, 0.4f, 0.95f, 0.6f, 1),
		drop = new Curve(0, 0, 0.02f, 0, 0.09f, 1, 0.185f, 0.9f, 0.2f, 0),
		lean = new Curve(0, 0, 0.09f, 6, 0.2f, 0, 0.4f, -7, 0.68f, 4, 0.95f, 0),
		liftR = new Curve(0, 0, 0.075f, -11, 0.2f, -12, 0.34f, -10, 0.6f, -3, 0.72f, 0), liftL = new Curve(0, 0, 0.11f, -7, 0.2f, -14, 0.4f, -9, 0.72f, -3, 0.88f, 0),
		openR = new Curve(0, 0, 0.08f, -24, 0.23f, -20, 0.5f, -12, 0.66f, 5, 0.8f, 0), openL = new Curve(0, 0, 0.12f, -20, 0.27f, -24, 0.6f, -14, 0.78f, 5, 0.93f, 0);

	public override void Pose(Poser p, float t) {
		float y = up.At(t), b = bow.At(t);
		p["trunk"].Move(0, y, ahead.At(t)); p["trunk"].Pitch += b;
		p["head"].Pitch -= b * 0.9f; p["head"].Y -= y * 0.5f;
		p["abdomen"].Pitch += hind.At(t);
		p["tail1"].Turn(0, tail1.At(t), lean.At(t)); p["tail2"].Pitch += tail2.At(t); p["tail3"].Pitch += tail3.At(t);
		p["tail4"].Pitch += tail4.At(t); p["tail5"].Pitch += tail5.At(t); p["tail6"].Pitch += tail6.At(t);
		p["bulb"].Pitch += bulb.At(t);
		p["sting"].SZ *= thrust.At(t);
		p["venom"].Show = drop.At(t);
		// the claws do not sink with the body, and go apart as they open, so that the face stays free
		p["armR"].Y -= y * 0.7f; p["armL"].Y -= y * 0.7f;
		p["armR"].Turn(openR.At(t) * -0.7f, liftR.At(t) - b); p["armL"].Turn(openL.At(t) * -0.7f, liftL.At(t) - b);
		p["fingerR"].Yaw += openR.At(t); p["fingerL"].Yaw += openL.At(t);
		p["fangR"].Yaw -= openR.At(t) * 0.5f; p["fangL"].Yaw -= openL.At(t) * 0.5f;
		if (t <= 0 || t >= Length) return; // at rest the idle plants the legs (Plant alone moves the knees by 0.8 px)
		p.Plant("leg1R", "shin1R", "foot1R"); p.Plant("leg2R", "shin2R", "foot2R"); p.Plant("leg3R", "shin3R", "foot3R"); p.Plant("leg4R", "shin4R", "foot4R");
		p.Plant("leg1L", "shin1L", "foot1L"); p.Plant("leg2L", "shin2L", "foot2L"); p.Plant("leg3L", "shin3L", "foot3L"); p.Plant("leg4L", "shin4L", "foot4L");
	}
}
}
