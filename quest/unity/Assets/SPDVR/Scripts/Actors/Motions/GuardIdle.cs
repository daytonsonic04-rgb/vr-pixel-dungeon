// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 0 0 0 1 0 0 1 1 at 2 fps: a post that turns only its helmet to the other side, short at 1.5-2 s and long from 3 s on.
/// In frame 0 the side of his helmet shows on the left, so he looks a little to his right (+x), in frame 1 to his left (-x).
/// Here: a bored, heavy, suspicious jailer, two slow breaths a loop. The plates rise with each, the brass shoulders and the hanging arms open a little later,
/// his right later than his left. At 1.4 s something rattles: the pupils slide to his left (-x), then the helmet dips and swings after them, the shoulders
/// follow a few degrees; nothing there, back. He blinks, clenches his fists, first the right, then the left, and moves his weight onto his right leg. From
/// 3 s the long look the same way, slower and further, the trunk turning along and bowing towards it, the eyes narrowed; they
/// sweep back once, then the helmet pushes on a little further. Over the seam the helmet swings home, a bit too far,
/// he blinks, sighs, and sinks back onto his left leg. Skirt halves and the chain behind swing late. The feet never move.
sealed class GuardIdle : Motion {
	public GuardIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// All curves run from First to First + 4 s and are read round the clock, so that the loop closes whatever lags behind.
	const float First = 0.9f;
	static readonly Curve
		breath = new Curve(0.9f, 1, 1.15f, 0.9f, 2.0f, -0.3f, 2.2f, -0.3f, 2.85f, 0.95f, 3.1f, 1, 3.95f, 0, 4.2f, -0.15f, 4.9f, 1),
		look = new Curve(0.9f, 11, 1.34f, 14, 1.64f, -15, 1.95f, -14, 2.3f, 13, 2.6f, 11, 2.95f, 14, 3.38f, -19, 3.6f, -21, 3.82f, -25, 4.4f, 15, 4.9f, 11),
		dip = new Curve(0.9f, 0, 1.3f, -1, 1.5f, 6, 1.75f, 2.5f, 2.0f, 2, 2.15f, 5, 2.4f, 0, 2.95f, -2, 3.2f, 7, 3.6f, 4, 3.85f, 3, 4.15f, 8, 4.6f, 0, 4.9f, 0),
		eyes = new Curve(0.9f, 0, 1.28f, 0, 1.4f, -0.5f, 1.85f, -0.45f, 2.0f, 0.3f, 2.3f, 0, 2.8f, 0, 2.94f, -0.5f, 3.38f, -0.5f, 3.5f, -0.1f, 3.58f, -0.1f, 3.68f, -0.5f, 3.78f, -0.5f, 3.92f, 0.3f, 4.3f, 0, 4.9f, 0),
		blink = new Curve(0.9f, 0, 2.38f, 0, 2.46f, 1, 2.54f, 1, 2.64f, 0, 3.05f, 0, 3.3f, 0.4f, 3.8f, 0.45f, 4.02f, 0.4f, 4.11f, 1, 4.17f, 1, 4.27f, 0, 4.9f, 0),
		weight = new Curve(0.9f, -1, 2.1f, -0.85f, 3.1f, 1, 3.8f, 0.9f, 4.9f, -1),
		sink = new Curve(0.9f, 0, 2.1f, 0, 2.55f, 1, 3.1f, 0, 3.8f, 0, 4.3f, 1, 4.9f, 0),
		fist = new Curve(0.9f, 0, 2.0f, 0, 2.3f, 1, 2.65f, 0.9f, 3.15f, 0, 4.9f, 0);

	static float At(Curve c, float t) { while (t < First) t += 4; while (t >= First + 4) t -= 4; return c.At(t); }

	public override void Pose(Poser p, float t) {
		float air = At(breath, t), airL = At(breath, t - 0.12f), airR = At(breath, t - 0.24f);
		float side = At(weight, t), late = At(weight, t - 0.2f) - side, later = At(weight, t - 0.35f) - side;
		float turn = At(look, t), follow = At(look, t - 0.12f), low = At(sink, t);
		float fistR = At(fist, t), fistL = At(fist, t - 0.17f);

		// hips over one leg, then over the other; the trunk leans back to the middle
		p["body"].Move(side * 0.8f, -low * 0.4f, 0);
		p["torso"].Move(0, air * 0.45f, 0);
		p["torso"].Turn((follow - 8) * 0.28f, 1.5f - air * 3.6f - (follow - 11) * 0.08f, -side * 4);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		p["head"].Turn(turn * 0.9f, At(dip, t) + air * 1.5f, side * 2.5f - turn * 0.06f);
		p["head"].Move(0, air * 0.15f, 0);
		p["eyes"].Move(At(eyes, t), 0, 0);
		p["eyes"].Size(1, 1 - At(blink, t) * 0.85f, 1);

		// the arms hang: shoulders up with the breath, elbows open, all behind the trunk; a fist closes and draws the forearm up
		p["armR"].Move(airR * 0.15f, airR * 0.4f, 0); p["armL"].Move(-airL * 0.15f, airL * 0.4f, 0);
		p["armR"].Turn(0, airR * 3 + fistR * 5, -2 - airR * 5 - fistR * 4 + side * 2.5f + late * 5);
		p["armL"].Turn(0, airL * 3 + fistL * 5, 2 + airL * 5 + fistL * 4 + side * 2.5f + late * 5);
		p["foreR"].Turn(0, -At(breath, t - 0.4f) * 5 - fistR * 26); p["foreL"].Turn(0, -At(breath, t - 0.28f) * 5 - fistL * 22);
		p["handR"].Turn(0, At(breath, t - 0.5f) * 5 - fistR * 10); p["handL"].Turn(0, At(breath, t - 0.38f) * 5 - fistL * 10);
		p["handR"].Size(1 - fistR * 0.08f); p["handL"].Size(1 - fistL * 0.08f);

		// what hangs on the belt
		p["flapR"].Turn(0, -At(breath, t - 0.2f) * 4 - 1, -2 + late * 4); p["flapL"].Turn(0, -At(breath, t - 0.33f) * 4 - 1, 2 + late * 4);
		p["loop"].Turn((At(look, t - 0.3f) - follow) * 0.3f, 6 + At(breath, t - 0.45f) * 7, later * 11 + side * 3);
	}
}
}
