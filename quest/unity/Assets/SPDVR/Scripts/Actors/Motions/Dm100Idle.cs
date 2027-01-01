// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: a second low, a second one px higher, claws and feet stay on the floor: it pumps itself up and sinks back, while the eye stares.
/// Here two strokes of that pump, 2 s each. It gathers itself with a small dip, the hydraulics press first the hips and a moment later the hull up, with a catch on the way
/// and a little overshoot; that pushes the elbows up over the propped claws. High up it hums and its weight shifts to one side, then it lets off pressure, drops and bounces softly,
/// and the pack on the back pops out and rattles into place.
/// The first stroke lets off in two steps, and one finger taps the floor twice. Before the second one it looks: the lens darts aside, the hull follows, the lens focuses, blinks like a shutter and snaps back ahead of the hull; then it drops at once, and the other claw opens and shuts.
sealed class Dm100Idle : Motion {
	public Dm100Idle() { Length = 4; Frames = new[] { 0, 1 }; Fps = 1; }

	// the loop begins at the bottom of the second drop, so all that bounces after it runs on through the seam
	static readonly Curve
		hips = new Curve(0, -0.35f, 0.14f, 0.15f, 0.27f, 0, 0.45f, 0, 0.6f, -0.3f, 0.78f, 0.35f, 0.86f, 0.38f, 1.08f, 0.88f, 1.24f, 0.7f, 1.8f, 0.7f, 1.95f, 0.35f, 2.03f, 0.38f, 2.2f, -0.25f, 2.36f, 0.06f, 2.48f, 0, 2.6f, 0, 2.72f, -0.25f, 3.0f, 0.82f, 3.14f, 0.68f, 3.72f, 0.7f, 4, -0.35f),
		hull = new Curve(0, -0.3f, 0.19f, 0.2f, 0.34f, 0, 0.5f, 0, 0.64f, -0.25f, 0.84f, 0.5f, 0.93f, 0.52f, 1.16f, 1.3f, 1.34f, 0.95f, 1.84f, 0.95f, 2.0f, 0.5f, 2.09f, 0.52f, 2.26f, -0.25f, 2.42f, 0.1f, 2.54f, 0, 2.66f, 0, 2.78f, -0.2f, 3.08f, 1.2f, 3.24f, 0.92f, 3.75f, 0.95f, 4, -0.3f),
		lean = new Curve(0, 0.6f, 0.3f, 0, 0.6f, 0, 1.5f, 3, 1.85f, 2.6f, 2.25f, -0.8f, 2.6f, 0, 3.2f, -2.6f, 3.7f, -2.2f, 4, 0.6f),
		bow = new Curve(0, 3.5f, 0.2f, -0.8f, 0.36f, 0, 0.62f, 2.5f, 1.0f, -2.8f, 1.35f, -1, 1.8f, -1, 2.24f, 2.5f, 2.45f, 0, 2.78f, 1.8f, 3.05f, -2, 3.3f, -0.5f, 3.72f, -0.5f, 4, 3.5f),
		look = new Curve(0, 0, 2.55f, 0, 2.84f, 16, 2.98f, 14.5f, 3.42f, 14.5f, 3.72f, -2, 3.9f, 0, 4, 0),
		glance = new Curve(0, 0, 2.42f, 0, 2.54f, 0.6f, 2.85f, 0.25f, 3.32f, 0.25f, 3.43f, -0.4f, 3.7f, 0, 4, 0),
		zoom = new Curve(0, 0, 2.95f, 0, 3.08f, 0.9f, 3.18f, 0.9f, 3.3f, -0.2f, 3.4f, 0, 4, 0),
		lid = new Curve(0, 1, 3.36f, 1, 3.4f, 0.1f, 3.45f, 0.1f, 3.53f, 1, 4, 1),
		pack = new Curve(0, 0, 0.09f, 1.1f, 0.22f, 0.1f, 0.33f, 0.5f, 0.44f, 0, 0.52f, 0.18f, 0.6f, 0, 2.16f, 0, 2.28f, 0.7f, 2.4f, 0.05f, 2.5f, 0.3f, 2.6f, 0, 4, 0),
		tap = new Curve(0, 0, 1.28f, 0, 1.44f, -45, 1.51f, 0, 1.58f, 0, 1.71f, -34, 1.78f, 0, 4, 0),
		grip = new Curve(0, 0, 0.2f, 0, 0.42f, 1, 0.6f, 0.9f, 0.72f, 0, 4, 0),
		hum = new Curve(0, 0, 1.05f, 0, 1.25f, 1, 1.7f, 1, 1.85f, 0, 3.05f, 0, 3.2f, 1, 3.6f, 1, 3.72f, 0, 4, 0);

	public override void Pose(Poser p, float t) {
		float h = hum.At(t), up = hips.At(t) + hull.At(t), z = zoom.At(t);
		p["hips"].Move(lean.At(t) * 0.12f, hips.At(t), 0);
		p["hull"].Move(0, hull.At(t) + Wave.Of(t, Length, 56) * 0.07f * h, 0);
		p["hull"].Turn(look.At(t), bow.At(t), lean.At(t) + Wave.Of(t, Length, 44) * 0.25f * h);

		p["lens"].Move(glance.At(t), 0, z);
		p["lens"].Size(1 + z * 0.1f, (1 + z * 0.1f) * lid.At(t), 1);

		float k = pack.At(t);
		p["pack"].Move(0, 0, -k);
		p["pack"].Turn(0, k * 5, k * 4);

		p["clawR"].Turn(0, tap.At(t));
		float g = grip.At(t);
		p["clawL"].Turn(0, g * -42); p["thumbL"].Turn(0, g * 26);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		// and when the hull turns, the elbows go along but the claws keep their direction
		float turn = look.At(t) * 0.8f;
		p["handR"].Turn(0, turn); p["handL"].Turn(0, -turn);
		// stretched arms stand steeper, so the wrists rise a little to keep the tips on the floor
		p.Reach("armR", "foreR", "handR", 6.93f, 2.62f + up * 0.14f, 1.3f, 0);
		p.Reach("armL", "foreL", "handL", -6.93f, 2.62f + up * 0.14f + g * 0.5f, 1.3f, 0);
	}
}
}
