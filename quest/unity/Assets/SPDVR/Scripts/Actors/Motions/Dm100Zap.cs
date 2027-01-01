// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// From afar. Original: at once lightning from the eye and a white flash; it stands stretched up on braced arms, elbows wide, for a quarter of a second, then sinks back.
/// 0-0.08 s: the hull shoots up on its piston and tips back, the elbows jerk out and up over the planted claws, the lens shrinks into its ring while the glow swells before it.
/// 0.08 s: the hull kicks forward, the bolt flashes out of the eye, sparks run round the ring one after the other. Directly after, the recoil: hull, ring and lens are driven back, the pack pops out behind.
/// 0.12-0.35 s: stretched up it trembles with current, which dies down with the glow. Then it sinks in one soft movement, a little too deep, and comes up to rest;
/// the elbows follow late, the lens blinks once like a shutter, the pack slides home.
sealed class Dm100Zap : Motion {
	public Dm100Zap() { Length = 0.9f; Hit = 0.08f; Frames = new[] { 5, 5, 1 }; Fps = 8; }

	static readonly Curve
		hips = new Curve(0, 0, 0.065f, 1, 0.14f, 0.75f, 0.2f, 1, 0.34f, 0.95f, 0.6f, -0.3f, 0.76f, 0.1f, 0.9f, 0),
		lift = new Curve(0, 0, 0.065f, 1.8f, 0.14f, 1.3f, 0.2f, 1.7f, 0.35f, 1.6f, 0.62f, -0.3f, 0.78f, 0.1f, 0.9f, 0),
		bow = new Curve(0, 0, 0.055f, -7, 0.092f, 10, 0.155f, -10, 0.25f, 2, 0.36f, 0, 0.58f, 4.5f, 0.75f, -1.2f, 0.9f, 0),
		ahead = new Curve(0, 0, 0.055f, -0.5f, 0.092f, 1.3f, 0.155f, -1.3f, 0.27f, 0, 0.5f, 0.3f, 0.9f, 0),
		// how far the forearms stand upright, and how far the elbows are pushed out
		prop = new Curve(0, 0, 0.07f, 1, 0.4f, 0.95f, 0.68f, -0.12f, 0.81f, 0.04f, 0.9f, 0),
		wide = new Curve(0, 0, 0.075f, 1, 0.14f, 0.75f, 0.2f, 1, 0.44f, 0.9f, 0.72f, -0.22f, 0.83f, 0.05f, 0.9f, 0),
		ring = new Curve(0, 0, 0.055f, -0.3f, 0.09f, 0.5f, 0.15f, -0.5f, 0.24f, 0.25f, 0.34f, 0, 0.9f, 0),
		lens = new Curve(0, 0, 0.055f, -0.8f, 0.09f, 0.7f, 0.155f, -0.7f, 0.25f, 0.35f, 0.38f, 0, 0.9f, 0),
		iris = new Curve(0, 1, 0.055f, 0.6f, 0.09f, 1.2f, 0.16f, 0.75f, 0.27f, 1.1f, 0.4f, 1, 0.9f, 1),
		shut = new Curve(0, 1, 0.5f, 1, 0.55f, 0.08f, 0.585f, 0.08f, 0.67f, 1, 0.9f, 1),
		pack = new Curve(0, 0, 0.08f, 0.1f, 0.15f, -1.8f, 0.21f, -1.1f, 0.28f, -1.5f, 0.42f, -1.3f, 0.66f, 0.15f, 0.74f, -0.25f, 0.82f, 0, 0.9f, 0),
		glow = new Curve(0, 0, 0.02f, 0.3f, 0.065f, 0.7f, 0.085f, 0.95f, 0.125f, 0.8f, 0.24f, 0.62f, 0.38f, 0, 0.9f, 0),
		// the left elbow sinks a little later than the right one
		late = new Curve(0, 0.008f, 0.35f, 0.008f, 0.55f, 0.045f, 0.9f, 0),
		current = new Curve(0, 0, 0.1f, 0, 0.15f, 1, 0.24f, 0.7f, 0.42f, 0, 0.9f, 0);

	static bool In(float t, float from, float to) => t >= from && t < to;

	public override void Pose(Poser p, float t) {
		float c = current.At(t), at = p.Time + p.Seed * 7;
		p["hips"].Y += hips.At(t); p["hips"].Z += ahead.At(t) * 0.45f; p["hips"].Turn(0, bow.At(t) * 0.25f);
		p["hull"].Move(0.25f * c * Wave.Flicker(at, 13, 1), lift.At(t), ahead.At(t) * 0.55f);
		p["hull"].Turn(2 * c * Wave.Flicker(at, 11, 2), bow.At(t) * 0.75f, 3 * c * Wave.Flicker(at, 12, 3));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		Arm(p, "armR", "foreR", "handR", 1, t, c * Wave.Flicker(at, 12, 4), c * Wave.Flicker(at, 14, 5));
		Arm(p, "armL", "foreL", "handL", -1, t - late.At(t), c * Wave.Flicker(at, 13, 6), c * Wave.Flicker(at, 11, 7));
		float grip = Math.Max(0, prop.At(t)) * 9;
		p["clawR"].Pitch -= grip; p["clawL"].Pitch -= grip; p["thumbR"].Pitch += grip; p["thumbL"].Pitch += grip;

		p["eye"].Z += ring.At(t);
		p["lens"].Z += lens.At(t); p["lens"].Size(iris.At(t), iris.At(t) * shut.At(t), 1);
		p["pack"].Z += pack.At(t); p["pack"].Turn(0, pack.At(t) * 3, 5 * c * Wave.Flicker(at, 10, 8));

		p["glow"].Show = Math.Max(0, glow.At(t) * (1 + 0.3f * Wave.Flicker(at, 14, 9) * (t > 0.1f ? 1 : 0)));
		if (In(t, 0.079f, 0.16f)) { // each step of it another zigzag
			int n = (int)((t - 0.079f) / 0.027f);
			p["bolt"].Show = 1; p["bolt"].Roll += n * 140; p["bolt"].Size(1.5f - n * 0.3f, 1.5f - n * 0.3f, n == 1 ? 1.3f : 1.15f);
		}
		if (In(t, 0.05f, 0.1f) || In(t, 0.215f, 0.25f)) { p["arc1"].Show = 1; p["arc1"].Roll += t > 0.2f ? 35 : -15; }
		if (In(t, 0.095f, 0.138f) || In(t, 0.265f, 0.295f)) { p["arc2"].Show = t > 0.2f ? 0.85f : 1.1f; p["arc2"].Roll += t > 0.2f ? 40 : 28; }
		if (In(t, 0.15f, 0.195f) || In(t, 0.32f, 0.345f)) { p["arc3"].Show = t > 0.2f ? 0.75f : 1.1f; p["arc3"].Roll += t > 0.2f ? -30 : 20; }
	}

	/// The tips of the claw stay on their spot, so the wrist goes up and out while the forearm stands up.
	static void Arm(Poser p, string arm, string fore, string hand, int side, float t, float shakeX, float shakeY) {
		float u = prop.At(t), w = wide.At(t);
		p[arm].Move(side * (0.9f * w + 0.3f * shakeX), 0.5f * w + 0.35f * shakeY, -0.4f * w);
		p[fore].Move(side * 0.7f * w, 0.45f * w, 0); // the thick elbow covers the longer upper arm
		p.Reach(arm, fore, hand, side * (6.93f + 0.5f * u), 2.62f + 0.3f * u, 1.3f + 0.3f * u, 0);
	}
}
}
