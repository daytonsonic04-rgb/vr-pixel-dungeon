// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 3-11 at 20 fps: shoots up out of the water snout first (3-6), tips over and is level at the highest point (7), drops back snout first (8-11).
/// The bite lands at the end of it, 9 frames / 20 = 0.45 s.
/// Here: it draws back and curls its tail (to 0.08 s), the tail whips round and throws it up, nearly upright, belly and grey jaw forwards, the jaw tearing open
/// (0.24), it tips over in an arc towards the target with the mouth at its widest, darts and snaps shut (0.45), tears at the bite with two shakes of the head,
/// drops back nose down with the tail fin last in the air, slaps flat into the water (0.77), bobs, and its tail and fins swing out.
sealed class PiranhaAttack : Motion {
	public PiranhaAttack() { Length = 1.1f; Hit = 0.45f; Frames = new[] { 3, 4, 5, 6, 7, 8, 9, 10, 11, 1 }; Fps = 20; }

	// the whole fish; up and ahead in px of the body
	static readonly Curve up = new Curve(0, 0, 0.06f, 0.05f, 0.105f, 3.2f, 0.14f, 8, 0.23f, 12.2f, 0.31f, 12.6f, 0.45f, 9.5f, 0.49f, 9, 0.61f, 7.2f, 0.7f, 3.3f, 0.775f, 0, 0.88f, 1.4f, 1, -0.1f, 1.1f, 0),
		ahead = new Curve(0, 0, 0.08f, -2.4f, 0.16f, -1.5f, 0.25f, 0.5f, 0.37f, 4.5f, 0.45f, 11.5f, 0.48f, 11.3f, 0.62f, 5.5f, 0.77f, 0.8f, 0.9f, -0.6f, 1.1f, 0),
		pitch = new Curve(0, 0, 0.06f, 3, 0.16f, -55, 0.22f, -60, 0.35f, -9, 0.45f, 18, 0.5f, 20, 0.61f, 43, 0.77f, 2, 0.84f, -9, 0.96f, 3, 1.1f, 0),
		yaw = new Curve(0, 0, 0.08f, 5, 0.18f, -6, 0.3f, 4, 0.45f, 0, 0.51f, 6, 0.57f, -6, 0.68f, 3, 0.85f, -2, 1.1f, 0),
		lean = new Curve(0, 0, 0.08f, -5, 0.2f, 9, 0.34f, -6, 0.45f, 0, 0.52f, 10, 0.6f, -8, 0.76f, 5, 0.9f, -3, 1.1f, 0);
	// stretched in the leap and in the dart, short and deep when it slaps in
	static readonly Curve length = new Curve(0, 0, 0.07f, -0.05f, 0.15f, 0.08f, 0.28f, 0, 0.37f, -0.03f, 0.45f, 0.08f, 0.52f, -0.03f, 0.62f, 0.04f, 0.79f, -0.05f, 0.9f, 0.02f, 1.1f, 0);
	// head and mouth
	static readonly Curve neck = new Curve(0, 0, 0.08f, 3, 0.18f, -14, 0.34f, -13, 0.41f, -16, 0.45f, 10, 0.5f, 8, 0.64f, -4, 0.8f, 3, 1.1f, 0),
		shake = new Curve(0, 0, 0.46f, 0, 0.5f, 17, 0.55f, -16, 0.605f, 9, 0.67f, -4, 0.75f, 0, 1.1f, 0),
		jaw = new Curve(0, 0, 0.08f, -3, 0.2f, 36, 0.37f, 45, 0.405f, 44, 0.45f, -3, 0.58f, -3, 0.66f, 9, 0.76f, -3, 0.9f, 1, 1.1f, 0),
		fangs = new Curve(0, 0, 0.09f, 0, 0.12f, 1, 0.74f, 1, 0.78f, 0, 1.1f, 0);
	// the tail: beat to the side, and up (> 0) or down; each link later than the one before
	static readonly Curve beat = new Curve(0, 0, 0.07f, 20, 0.14f, -22, 0.22f, 16, 0.31f, -12, 0.4f, 12, 0.47f, -14, 0.55f, 14, 0.65f, -9, 0.78f, 15, 0.88f, -11, 0.97f, 4, 1.05f, 0),
		curl = new Curve(0, 0, 0.06f, 4, 0.14f, -13, 0.22f, -6, 0.33f, -14, 0.43f, 6, 0.48f, 13, 0.6f, 4, 0.7f, 12, 0.79f, 8, 0.88f, -4, 0.97f, 2, 1.02f, 0);
	// breast fins
	static readonly Curve lower = new Curve(0, 0, 0.07f, -8, 0.17f, 28, 0.28f, -6, 0.37f, -18, 0.46f, 24, 0.6f, -18, 0.75f, -24, 0.83f, 12, 0.94f, -5, 1.05f, 0),
		sweep = new Curve(0, 0, 0.07f, 26, 0.17f, -10, 0.3f, -14, 0.45f, 22, 0.6f, 8, 0.78f, -10, 0.92f, 4, 1.05f, 0);
	static readonly Curve crest = new Curve(0, 0, 0.1f, -14, 0.24f, 6, 0.4f, -8, 0.5f, 6, 0.7f, -6, 0.84f, 5, 1.1f, 0), glance = new Curve(0, 0, 0.1f, 0, 0.18f, -0.35f, 0.3f, -0.3f, 0.45f, 0.1f, 0.62f, 0.25f, 0.85f, 0, 1.1f, 0);

	public override void Pose(Poser p, float t) {
		PiranhaBody.Whole(p); // the underside, which is under water at rest; keep this
		p["fish"].Move(0, up.At(t) / PiranhaBody.Big, ahead.At(t) / PiranhaBody.Big);
		p["fish"].Turn(yaw.At(t), pitch.At(t), lean.At(t));

		float l = length.At(t); p["fish"].Size(1 - l * 0.5f, 1 - l * 0.5f, 1 + l);

		p["head"].Turn(shake.At(t), neck.At(t), shake.At(t) * 0.5f);
		p["jaw"].Pitch += jaw.At(t);
		p["teeth"].Show = fangs.At(t);
		float look = glance.At(t);
		p["pupilR"].Move(0, look, 0); p["pupilL"].Move(0, look, 0);

		p["rear"].Turn(beat.At(t) * 0.6f, curl.At(t) * 0.7f);
		p["tail"].Turn(beat.At(t - 0.02f) * 0.95f, curl.At(t - 0.02f));
		p["tailFin"].Turn(beat.At(t - 0.045f) * 1.15f, curl.At(t - 0.045f) * 1.2f);

		p["finR"].Turn(0, sweep.At(t), lower.At(t)); p["finL"].Turn(0, sweep.At(t - 0.012f) * 0.9f, lower.At(t - 0.015f));
		p["finTipR"].Turn(0, sweep.At(t - 0.035f) * 0.5f, lower.At(t - 0.04f) * 0.7f); p["finTipL"].Turn(0, sweep.At(t - 0.045f) * 0.5f, lower.At(t - 0.05f) * 0.7f);
		p["ventR"].Turn(0, curl.At(t - 0.03f), lower.At(t - 0.03f) * 0.4f); p["ventL"].Turn(0, curl.At(t - 0.04f), lower.At(t - 0.045f) * 0.4f);
		p["dorsal"].Turn(0, crest.At(t), -beat.At(t - 0.03f) * 0.5f);
	}
}
}
