// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original (0 0 0 1 at 2 fps, 2 s): sits quite still on his haunches, paws on the belly, looking ahead; after 1.5 s the head alone snaps to the other side for
/// half a second, looks, and is back.
/// Here, in 4 s: a fat, self-satisfied king on his throne. He breathes deeply (the belly first, then chest, arms and head; the seat spreads as he breathes out) and
/// rocks slowly from one haunch to the other, feet planted. He sniffs twice with lifted nose, flicks an ear, curls the tip of the tail, blinks.
/// 2.2 s, the original's act: he ducks, draws a big breath and swells up: the shoulders swing to -x, the neck grows, the nose goes up, and through half closed lids he
/// inspects the player down his snout; the crown slips back late, the tail flicks, the toes of one foot tap twice. 3.3 s: a sigh, he sags with a wobbling belly and nods,
/// crown or bobble come to rest last.
/// The head (Poser.FaceAhead) does not turn away as far as in the original: the player wants to be faced all the time, so only a hint of the turn in `look` is left.
sealed class RatkingIdle : Motion {
	public RatkingIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1 }; Fps = 2; }

	static readonly Curve
		breath = new Curve(0, 0, 0.9f, 1, 1.9f, 0, 2.2f, 0.1f, 2.6f, 1.5f, 3.2f, 1.35f, 3.6f, -0.35f, 3.82f, 0.12f, 4, 0),
		look = new Curve(0, 0, 2.2f, 0, 2.5f, -47, 2.62f, -42, 3.3f, -43, 3.72f, 6, 4, 0),
		twist = new Curve(0, 0, 2.2f, 0, 2.3f, 3, 2.58f, -19, 2.72f, -15, 3.02f, -11, 3.3f, -16, 3.75f, 3, 4, 0),
		nod = new Curve(0, 0, 0.3f, 1, 0.55f, -8, 1.15f, -7, 1.5f, 1, 2.15f, 0, 2.32f, 14, 2.54f, -15, 2.68f, -10, 2.98f, -8, 3.26f, -13, 3.62f, 9, 3.84f, -2, 4, 0),
		neck = new Curve(0, 0, 2.15f, 0, 2.32f, -0.7f, 2.56f, 1.9f, 2.7f, 1.5f, 3.28f, 1.6f, 3.62f, -0.6f, 3.84f, 0.15f, 4, 0),
		// two quick twitches of the nose, each up and down
		sniff = new Curve(0, 0, 0.58f, 0, 0.64f, 1, 0.71f, -0.2f, 0.77f, 1, 0.9f, 0, 1.0f, 0, 1.06f, 1, 1.13f, 0, 4, 0),
		flick = new Curve(0, 0, 1.3f, 0, 1.36f, 1, 1.43f, -0.35f, 1.5f, 0.7f, 1.62f, 0, 4, 0),
		lids = new Curve(0, 0, 1.68f, 0, 1.75f, 1, 1.81f, 1, 1.9f, 0, 2.24f, 0, 2.32f, 1, 2.4f, 1, 2.55f, 0.5f, 3.3f, 0.55f, 3.42f, 1, 3.52f, 1, 3.64f, 0, 4, 0),
		tap = new Curve(0, 0, 2.66f, 0, 2.78f, 1, 2.86f, 0, 2.93f, 0, 3.05f, 1, 3.13f, 0, 4, 0),
		// the crown: pitch; it tips forward when he ducks, slides back when the nose is up, and rocks when he sags
		slip = new Curve(0, 0, 2.25f, 0, 2.4f, 9, 2.66f, -13, 2.84f, -6, 3.35f, -8, 3.68f, 9, 3.82f, -3, 3.93f, 1, 4, 0),
		// bag and bobble of the cap: thrown by each stop of the head, then they hang again
		toss = new Curve(0, 0, 2.3f, 0, 2.46f, 5, 2.68f, -12, 2.86f, 7, 3.02f, -3, 3.16f, 0, 3.4f, 0, 3.6f, -9, 3.74f, 9, 3.86f, -4, 3.95f, 1, 4, 0),
		// a wobble of the fat after each stop
		wobble = new Curve(0, 0, 2.5f, 0, 2.62f, 1, 2.74f, -0.6f, 2.86f, 0.3f, 2.98f, 0, 3.4f, 0, 3.58f, -1, 3.7f, 0.8f, 3.81f, -0.45f, 3.91f, 0.2f, 4, 0),
		curl = new Curve(0, 0, 0.5f, 0, 1.15f, 1, 1.5f, 0.8f, 2.05f, 0, 2.3f, 0, 2.48f, 1.5f, 2.7f, -0.2f, 3.0f, 0, 4, 0);

	/// Also for moments before the beginning: the loop goes round.
	static float At(Curve c, float t) { t %= 4; return c.At(t < 0 ? t + 4 : t); }

	public override void Pose(Poser p, float t) {
		float belly = breath.At(t), chest = At(breath, t - 0.14f), late = At(breath, t - 0.24f), fat = wobble.At(t), sway = Wave.Of(t, Length, 1, 0.05f);

		// the seat: rocks over the planted feet and spreads when the air goes out
		p["hips"].Turn(0, 0, sway * 2.2f); p["hips"].Move(sway * 0.45f, 0, 0);
		p["rump"].Size(1.02f - belly * 0.03f - fat * 0.02f, 0.99f + belly * 0.02f + fat * 0.03f, 1.02f - belly * 0.03f);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["toesR"].Pitch -= tap.At(t) * 38;

		p["torso"].Turn(twist.At(t), chest * -2 + nod.At(t) * 0.25f, sway * -3.2f);
		p["torso"].Move(0, chest * 0.45f + fat * 0.15f, 0);
		p["belly"].Size(1 + belly * 0.07f + fat * 0.03f, 1 + belly * 0.03f - fat * 0.05f, 1 + belly * 0.09f + fat * 0.03f);
		p["chest"].Size(1 + chest * 0.05f, 1 + chest * 0.04f, 1 + chest * 0.06f);

		// the paws lie on the belly and ride on it
		p["armR"].Turn(0, belly * -2 - fat * 2, late * 2); p["armL"].Turn(0, belly * -2 - fat * 2, late * 2);
		p["foreR"].Turn(0, late * -1.5f); p["foreL"].Turn(0, At(breath, t - 0.3f) * -1.5f);
		p["handR"].Move(0, 0, 0.35f); p["handL"].Move(0, 0, 0.35f); // or the end of the forearm shows through the moving paw
		p["bracelet"].Turn(0, 0, fat * 12);

		p["neck"].Move(0, neck.At(t) + late * 0.15f, 0);
		float snuff = sniff.At(t);
		p["head"].Turn(look.At(t), nod.At(t) + chest * 1.2f - snuff * 2.5f, 0);
		p["nose"].Move(0, snuff * 0.45f, snuff * 0.2f); p["nose"].Size(1 + Math.Max(0, snuff) * 0.12f);
		float shut = lids.At(t);
		if (shut > 0.01f) { p["lids"].Show = 1; p["lids"].SY = Math.Max(0.05f, shut); p["lids"].Y += (1 - shut) * 0.4f; } // half closed they still cover the top of the eyes
		float drag = At(nod, t - 0.09f) - nod.At(t), twitch = flick.At(t);
		p["earR"].Turn(0, drag * 1.1f - 6 * late, twitch * 8); p["earL"].Turn(twitch * 25, At(nod, t - 0.12f) - nod.At(t) - 6 * late + twitch * 24, twitch * 12);

		// the cap sits tighter than a crown, or the bag would show under its rim
		bool cap = p.Has("bag"); float tip = slip.At(t) * (cap ? 0.4f : 1);
		p["crown"].Turn(0, tip, At(slip, t - 0.05f) * (cap ? 0.3f : 0.6f)); p["crown"].Move(0, Math.Abs(tip) * 0.03f, tip * 0.03f);
		if (cap) {
			float swing = At(toss, t - 0.04f), end = At(toss, t - 0.11f);
			p["bag"].Turn(swing * 0.8f, 0, swing * 0.6f + Wave.Of(t, Length, 1, -0.1f) * 3); p["bag"].Move(0, 0.1f + Math.Abs(swing) * 0.03f + Math.Abs(tip) * 0.08f, 0);
			p["bobble"].Turn(end * 1.5f, end, end * 2.2f + Wave.Of(t, Length, 1, -0.2f) * 7);
		}

		p["tail1"].Turn(Wave.Of(t, Length, 1, 0.1f) * 3, 0);
		p["tail2"].Turn(Wave.Of(t, Length, 1) * 6, 0);
		p["tail3"].Turn(Wave.Of(t, Length, 1, -0.1f) * 9 + At(curl, t) * 5, At(curl, t) * 4);
		p["tail4"].Turn(Wave.Of(t, Length, 1, -0.2f) * 12 + At(curl, t - 0.08f) * 14, At(curl, t - 0.08f) * 13);
		p["tail5"].Turn(Wave.Of(t, Length, 1, -0.3f) * 15 + At(curl, t - 0.16f) * 26, At(curl, t - 0.16f) * 20);
	}
}
}
