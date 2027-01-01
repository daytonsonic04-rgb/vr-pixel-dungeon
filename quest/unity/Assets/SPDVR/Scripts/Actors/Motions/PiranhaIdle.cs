// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 0 1 2 1 at 8 fps, half a second a round: a shadow under water that beats its tail from side to side on the spot without a pause.
/// Here: a predator that hangs at the surface, its face towards the player, and is never still. The beat runs as a wave from the gills to the tail fin,
/// five to a loop, swelling and fading. Slower than that it breathes, rises, sinks and rolls, and the breast fins scull out of step.
/// Once per loop it gets hungry: the pupils fix on the player, the beat dies down, it draws back with its tail bent like a spring and its fins raised;
/// then the snout comes up, the jaw gapes and snaps shut with a little lunge, and the tail whips it back into the beat.
sealed class PiranhaIdle : Motion {
	public PiranhaIdle() { Length = 4; Frames = new[] { 0, 1, 2, 1 }; Fps = 8; }

	// strength of the beat: fades to almost nothing while it stares, strongest right after the snap
	static readonly Curve beat = new Curve(0, 0.85f, 0.7f, 1, 1.35f, 0.75f, 1.8f, 0.12f, 2.2f, 0.12f, 2.6f, 1.12f, 3.2f, 1, 4, 0.85f);
	static readonly Curve eyes = new Curve(1.3f, 0, 1.42f, 1, 2.6f, 1, 2.9f, 0);
	static readonly Curve spring = new Curve(1.5f, 0, 2.05f, 1, 2.26f, 1.1f, 2.5f, -0.2f, 2.8f, 0);
	static readonly Curve snout = new Curve(1.6f, 0, 2.02f, 3, 2.28f, -17, 2.36f, -17, 2.47f, 0, 2.66f, -4, 3, 0);
	static readonly Curve gape = new Curve(1.8f, 0, 2.05f, -2, 2.28f, 25, 2.36f, 25, 2.45f, -4, 2.56f, 3, 2.7f, -1, 2.9f, 0);
	static readonly Curve lunge = new Curve(1.55f, 0, 2.1f, -1.3f, 2.3f, 0.3f, 2.45f, 1.9f, 2.8f, 0.5f, 3.4f, 0);
	static readonly Curve breathing = new Curve(0, 1, 1.5f, 1, 1.85f, 0, 2.6f, 0, 3.1f, 1, 4, 1);

	public override void Pose(Poser p, float t) {
		PiranhaBody.Whole(p); // the underside, which is under water; keep this
		// the beat slows down towards the stare and hurries after it
		float phase = t / Length * 5 + 0.22f * Wave.Of(t, Length), a = beat.At(t);
		float coil = spring.At(t), nose = snout.At(t), open = gape.At(t);

		// trunk: answers the tail, breathes; the head stays on the player (see Poser.FaceAhead), as the original's does
		p["fish"].Turn(-3 * a * S(phase - 0.05f) - 4 * coil, 1.2f * Wave.Of(t, Length, 2, 0.1f) + nose * 0.3f, 3.5f * Wave.Of(t, Length, 1, 0.3f));
		p["fish"].Move(0.4f * a * S(phase - 0.2f), 0.15f + 0.3f * Wave.Of(t, Length, 2, 0.35f) - nose * 0.03f, lunge.At(t));
		p["head"].Turn(-4 * a * S(phase + 0.08f), nose * 0.7f);

		p["jaw"].Turn(0, (2.5f + 2.5f * Wave.Of(t, Length, 3, 0.6f)) * breathing.At(t) + open);
		p["teeth"].Show = Math.Max(0, Math.Min(1, (open - 4) / 6));
		float e = eyes.At(t); // along the round of the eyes to the front (the left side is mirrored)
		p["pupilR"].Move(-0.3f * e, 0, 0.14f * e); p["pupilL"].Move(-0.3f * e, 0, 0.14f * e);

		// the wave, each link later than the one before
		p["rear"].Turn(10 * a * S(phase) + 9 * coil, 0);
		p["tail"].Turn(16 * a * S(phase - 0.14f) + 15 * spring.At(t - 0.04f), 1.5f * Wave.Of(t, Length, 2, 0.2f));
		p["tailFin"].Turn(22 * a * S(phase - 0.29f) + 14 * spring.At(t - 0.09f), 2 * Wave.Of(t, Length, 2, 0.05f));
		p["dorsal"].Turn(0, nose * 0.5f, 6 * a * S(phase - 0.3f) + 3 * coil);

		// breast fins: raised while it lurks, pressed down with the snap
		Scull(p, "finR", "finTipR", t, 0);
		Scull(p, "finL", "finTipL", t, 0.37f);
	}

	void Scull(Poser p, string fin, string tip, float t, float shift) {
		float lurk = spring.At(t - shift * 0.1f), go = 1 - 0.6f * Math.Max(0, lurk);
		p[fin].Turn(14 * go * Wave.Of(t, Length, 4, shift + 0.25f), 5 * Wave.Of(t, Length, 2, shift), -8 + 15 * go * Wave.Of(t, Length, 4, shift) - 14 * lurk);
		p[tip].Turn(0, 0, 14 * go * Wave.Of(t, Length, 4, shift - 0.16f) - 10 * spring.At(t - 0.07f));
	}
	static float S(float turns) => (float)Math.Sin(turns * 2 * Math.PI);
}
}
