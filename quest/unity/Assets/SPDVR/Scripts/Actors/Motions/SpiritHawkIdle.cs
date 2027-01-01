// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 0 wings raised in a wide V, 1 wings bent down like an umbrella with the body a pixel higher; 6 fps, so three beats a second, on the spot.
///
/// Here: strong, calm hovering, a little over two beats a second, seven in a loop. Each beat falls from the raised V: the shoulders press down quickly, the wrists follow
/// late and the long feathers bend up against the air, until the wings hang like an umbrella; then the wrists fold first, the hands are drawn back with
/// closed, drooping feathers, and the wing opens again at the top. Every beat lifts the body a little late, while the head stays almost still in
/// the air, as a hawk's does. Legs dangle out of step, the tail dips and spreads to brake, the breast swells slowly, and the bird drifts and banks once per loop.
/// Its own act: a sharp glance to one side, held over one deeper beat, a short look to the other side, and back to the front.
sealed class SpiritHawkIdle : Motion {
	public SpiritHawkIdle() { Length = 3; Calm = 0.3f; Frames = new[] { 0, 1 }; Fps = 6; }

	const int Beats = 7; // not 6: the 12 moments of the film then show 12 different phases of the beat
	// all over one beat, 0..1; the same value and no slope at both ends
	static readonly Curve press = new Curve(0, 0, 0.42f, 1, 0.5f, 0.97f, 1, 0);          // the shoulder: 0 up, 1 down
	static readonly Curve wrist = new Curve(0, -0.1f, 0.12f, -0.16f, 0.5f, 1, 0.58f, 0.98f, 0.88f, 0.1f, 1, -0.1f);
	static readonly Curve fold = new Curve(0, 0, 0.45f, -0.1f, 0.72f, 1, 1, 0);          // the hand drawn back on the way up
	static readonly Curve air = new Curve(0, 0, 0.24f, 1, 0.5f, 0, 0.74f, -0.75f, 1, 0); // pushes the feathers up, then down
	static readonly Curve lift = new Curve(0, 0, 0.5f, 1, 1, 0);
	// over the loop, in seconds
	static readonly Curve glance = new Curve(0, 0, 0.95f, 0, 1.01f, -3, 1.13f, 38, 1.19f, 35, 1.72f, 35, 1.86f, -29, 1.92f, -26, 2.2f, -26, 2.36f, 1.5f, 2.5f, 0, 3, 0);
	static readonly Curve tilt = new Curve(0, 0, 1, 0, 1.15f, 8, 1.7f, 9, 1.88f, -6, 2.2f, -6, 2.4f, 0, 3, 0);
	static readonly Curve deep = new Curve(0, 1, 1, 1, 1.45f, 1.16f, 1.8f, 1.02f, 2.25f, 0.94f, 3, 1);

	static float At(Curve c, float t, float late) { float u = t / 3 * Beats - late + 2; return c.At(u - (int)u); }

	public override void Pose(Poser p, float t) {
		float depth = deep.At(t), sway = Wave.Of(t, Length), swayLate = Wave.Of(t, Length, 1, -0.12f);
		float up = (At(lift, t, 0.1f) * 1.7f - 0.6f) * depth, lean = (At(lift, t, 0.16f) - 0.5f) * 5 * depth;
		float look = glance.At(t);

		p["torso"].Move(sway * 1.1f, up, 0);
		p["torso"].Turn(look * 0.12f, lean, swayLate * 3.5f);
		// the head stays where it is while the body works below it
		p["head"].Move(-sway * 0.3f, -up * 0.6f, 0);
		p["head"].Turn(look * 0.88f, -lean * 0.9f, -swayLate * 3 + tilt.At(t));
		p["breast"].Size(1.17f + 0.17f * Wave.Of(t, Length, 2, -0.25f));

		Wing(p, "wingR", "secondR", "handR", "primR", t, 0, depth * (1 + 0.05f * sway));
		Wing(p, "wingL", "secondL", "handL", "primL", t, 0.035f, depth * (0.97f - 0.05f * sway));

		float brake = At(lift, t, 0.24f);
		p["tail"].Turn(-swayLate * 5 + look * -0.1f, 6 - brake * 20 * depth, 0);
		p["tail"].Size(1 + 0.2f * brake, 1, 1);

		Leg(p, "legR", "shinR", "footR", t, 0.3f, 1);
		Leg(p, "legL", "shinL", "footL", t, 0.43f, 0.8f);
	}

	static void Wing(Poser p, string wing, string second, string hand, string prim, float t, float late, float depth) {
		float a = At(air, t, late), f = At(fold, t, late);
		p[wing].Turn(f * 7 - At(press, t, late) * 4, a * 9, At(press, t, late) * 40 * depth);
		p[second].Turn(0, At(air, t, late + 0.05f) * 11);
		p[hand].Turn(f * 32, 0, At(wrist, t, late + 0.04f) * 50 * depth);
		p[prim].Turn(f * 14 - a * 3, -At(air, t, late + 0.1f) * 17);
	}

	static void Leg(Poser p, string leg, string shin, string foot, float t, float late, float much) {
		float swing = (At(lift, t, late) - 0.5f) * much;
		p[leg].Turn(0, swing * 20, Wave.Of(t, 3, 1, -0.2f) * -4);
		p[shin].Turn(0, (At(lift, t, late + 0.12f) - 0.5f) * 24 * much);
		p[foot].Turn(0, (At(lift, t, late + 0.2f) - 0.5f) * 26 * much);
	}
}
}
