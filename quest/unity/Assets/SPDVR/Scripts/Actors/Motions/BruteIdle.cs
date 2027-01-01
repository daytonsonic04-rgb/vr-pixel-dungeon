// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: frames 0 0 0 1 0 0 1 1 at 2 fps (4 s). He stands like a wall; only the face moves: at 1.5 s the eyes and the snout come up by a pixel under the
/// helmet for half a second (a short sniff), and from 3 s to 4 s once more, longer. Helmet, arms, legs stay still.
/// Here: two heavy breaths, each drawn in through the lifted nose: the barrel chest swells and straightens, shoulders, elbows and hanging fists follow late,
/// the right side later than the left. At 1.5 s a short lift of the muzzle with one twitch; something is there. He puts his weight on the other leg, and from
/// 3 s the head goes higher and turns to the scent, the nose sniffs three times, the jaw opens a little. Then it all sinks back with a sigh, and the weight
/// returns. The heavy helmet stays behind each time the head rises, slides after it, and nods over when the head drops. In between he sinks
/// together and his head droops, which makes the next lift an awakening. A blink before each lift.
/// Mane, tail, cloth and pauldrons drift late. Serves the bare (row 0) and the armoured brute (row 1).
sealed class BruteIdle : Motion {
	public BruteIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// All curves run from First to First + 4 s and are read round the clock, so that the loop closes whatever lags behind.
	const float First = 0.9f;
	static readonly Curve
		breath = new Curve(0.9f, -0.25f, 1.3f, 0.2f, 1.8f, 0.8f, 2.0f, 0.85f, 2.65f, 0.05f, 2.85f, 0.1f, 3.4f, 0.95f, 3.75f, 1, 4.3f, 0.4f, 4.9f, -0.25f),
		lift = new Curve(0.9f, 5.5f, 1.2f, 3.5f, 1.42f, 5, 1.68f, -11, 1.95f, -10, 2.25f, 1.5f, 2.5f, 0, 2.75f, 0, 2.93f, 2.5f, 3.25f, -15, 3.75f, -17, 4.12f, 3.5f, 4.4f, 1, 4.9f, 5.5f),
		turn = new Curve(0.9f, 0, 1.4f, 0, 1.75f, -5, 2.0f, -5, 2.4f, 0, 2.9f, 0, 3.4f, 14, 3.75f, 15, 4.25f, 0, 4.9f, 0),
		weight = new Curve(0.9f, -1, 2.0f, -0.85f, 2.8f, 1, 3.9f, 0.85f, 4.9f, -1),
		sink = new Curve(0.9f, 0, 2.0f, 0, 2.4f, -1, 2.85f, 0, 3.9f, 0, 4.4f, -1, 4.9f, 0),
		sniff = new Curve(0.9f, 0, 1.62f, 0, 1.72f, 1, 1.86f, 0, 3.2f, 0, 3.28f, 1, 3.39f, 0.1f, 3.47f, 1, 3.58f, 0.1f, 3.66f, 1, 3.82f, 0, 4.9f, 0),
		jaw = new Curve(0.9f, 0, 3.1f, 0, 3.4f, 9, 3.75f, 8, 4.0f, 13, 4.4f, 0, 4.9f, 0),
		blink = new Curve(0.9f, 0, 1.24f, 0, 1.3f, 1, 1.38f, 1, 1.46f, 0, 2.62f, 0, 2.68f, 1, 2.78f, 1, 2.86f, 0, 4.9f, 0);

	static float At(Curve c, float t) { while (t < First) t += 4; while (t >= First + 4) t -= 4; return c.At(t); }

	public override void Pose(Poser p, float t) {
		float air = At(breath, t), airL = At(breath, t - 0.1f), airR = At(breath, t - 0.2f);
		float side = At(weight, t), sideLate = At(weight, t - 0.18f), sideLater = At(weight, t - 0.35f), low = At(sink, t);
		float up = At(lift, t), look = At(turn, t), s = At(sniff, t);

		// hips over one leg, then over the other; the spine leans back to the middle
		p["body"].Move(side * 0.9f, low * 0.45f, 0);
		p["torso"].Move(0, air * 0.35f, 0);
		p["torso"].Turn(look * 0.3f, 1 - air * 4.5f, -side * 3.2f);
		p["chest"].Size(1 + air * 0.07f, 1 + air * 0.08f, 1 + air * 0.11f);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// shoulders rise with the breath, elbows open, fists swing after
		p["armR"].Move(airR * 0.3f, airR * 0.7f, 0); p["armL"].Move(-airL * 0.3f, airL * 0.7f, 0);
		p["armR"].Turn(0, airR * 4 - 2, -airR * 5 + (sideLate - side) * 5 + side * 2);
		p["armL"].Turn(0, airL * 4 - 2, airL * 5 + (sideLate - side) * 5 + side * 2);
		p["foreR"].Turn(0, -At(breath, t - 0.36f) * 13); p["foreL"].Turn(0, -At(breath, t - 0.24f) * 13);
		p["handR"].Turn(0, At(breath, t - 0.5f) * 8 - 3); p["handL"].Turn(0, At(breath, t - 0.36f) * 8 - 3);
		p["padR"].Turn(0, 0, (airR - At(breath, t - 0.34f)) * 9); p["padL"].Turn(0, 0, (At(breath, t - 0.24f) - airL) * 9);

		// the muzzle goes up, the pot comes after it
		p["head"].Turn(look * 0.8f, up + air * 2.5f, side * 1.5f + look * 0.25f);
		p["head"].Move(0, -up * 0.045f, -up * 0.02f);
		float lag = At(lift, t - 0.17f) - up;
		p["helmet"].Turn((At(turn, t - 0.17f) - look) * 0.8f, lag * 0.8f, 0);
		p["helmet"].Move(0, -System.Math.Max(0, lag) * 0.05f, 0);
		p["nose"].Move(0, s * 0.45f, 0); p["nose"].Turn(0, -s * 11); p["nose"].Size(1 + s * 0.15f, 1 + s * 0.1f, 1);
		p["jaw"].Turn(0, At(jaw, t));
		p["lids"].Show = At(blink, t);

		// what hangs and stands on him
		p["maneTop"].Turn(0, At(breath, t - 0.25f) * 9 - 3 + System.Math.Min(0, up) * 0.6f); // pressed flat by the lifted head
		p["maneBack"].Turn(0, At(breath, t - 0.4f) * 12 - 3);
		// the cloth hangs plumb under the leaning hips, and the thigh of the free leg pushes it out on its side
		float hang = (sideLater - side) * 5 + side * 2, outR = System.Math.Max(0, -side), outL = System.Math.Max(0, side), wide = 1 + 0.06f * System.Math.Abs(side);
		p["clothF"].Turn(0, -1 - At(breath, t - 0.2f) * 3, hang); p["clothB"].Turn(0, 1 + At(breath, t - 0.3f) * 3, hang);
		p["clothF"].Size(wide, 1, 1.03f); p["clothB"].Size(wide, 1, 1.03f);
		p["clothR"].Turn(0, 0, hang - outR * 5); p["clothL"].Turn(0, 0, hang + outL * 5);
		p["clothR"].Size(1, 1, wide); p["clothL"].Size(1, 1, wide);
		p["tail1"].Turn(Wave.Of(t, Length, 1, 0.1f) * 16, At(breath, t - 0.3f) * 8); p["tail2"].Turn(Wave.Of(t, Length, 1, -0.03f) * 20, At(breath, t - 0.5f) * 12);
	}
}
}
