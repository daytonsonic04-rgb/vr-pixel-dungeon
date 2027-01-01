// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Hovers, never lands. Original: 0 1 1 0 2 2 at 12 fps, half a second: wings half up; flat while the body is a pixel higher; half up; steep while
/// the body is a pixel lower. So the body rides on the beat of the wings, always against them, with the abdomen hanging behind.
/// Here the wings whirr 8.5 times a second (p.Time: they never stop), the hind pair just behind the front pair, the outer halves dragging and twisting.
/// The body bobs 5 times in 3 s, quickly up and slowly down, and as in the original the wings beat lower while it is high and steeper while it is low.
/// Over that it drifts once through a flat figure of eight, leaning into it; the abdomen trails like a rudder, ring after ring, and pumps with its breath;
/// the legs dangle late. The head stays level on its prey, but for one nervous glance aside at 1.4 s, feelers up, after which the body half follows.
sealed class BeeIdle : Motion {
	const float Beat = 8.5f;
	const int Bobs = 5, Breaths = 6;
	public BeeIdle() { Length = 3; Frames = new[] { 0, 1, 1, 0, 2, 2 }; Fps = 12; }

	static readonly string[] tail = { "tail1", "tail2", "tail3", "tail4", "tail5", "tail6" },
		legR = { "legFR", "legMR", "legHR" }, legL = { "legFL", "legML", "legHL" }, shinR = { "shinFR", "shinMR", "shinHR" }, shinL = { "shinFL", "shinML", "shinHL" };
	/// The glance: two darts to its right, then back a little too far.
	static readonly Curve glance = new Curve(0, 0, 1.3f, 0, 1.4f, 20, 1.52f, 20, 1.6f, 31, 1.86f, 31, 2, -5, 2.16f, 0, 3, 0);
	static readonly Curve follow = new Curve(0, 0, 1.38f, 0, 1.75f, 7, 1.95f, 6, 2.45f, 0, 3, 0);
	static readonly Curve alert = new Curve(0, 0, 1.24f, 0, 1.36f, 1, 1.5f, 0.6f, 1.62f, 1, 1.85f, 0.8f, 2.1f, -0.25f, 2.35f, 0, 3, 0);
	static readonly Curve twitchR = new Curve(0, 0, 0.3f, 0, 0.37f, 1, 0.45f, -0.3f, 0.53f, 0.7f, 0.68f, 0, 2.5f, 0, 2.57f, 0.8f, 2.72f, 0, 3, 0);
	static readonly Curve twitchL = new Curve(0, 0, 0.72f, 0, 0.8f, 1, 0.95f, 0, 2.3f, 0, 2.37f, 1, 2.46f, -0.2f, 2.54f, 0.6f, 2.7f, 0, 3, 0);

	/// Up quickly, down slowly; late: in seconds.
	float Bob(float t, float late = 0) { t -= late; return Wave.Of(t, Length, Bobs) + 0.22f * Wave.Of(t, Length, Bobs * 2); }
	/// How fast it drifts to +x and forwards, -1..1.
	float Aside(float t, float late = 0) => Wave.Of(t - late, Length, 1, 0.25f);
	float Ahead(float t, float late = 0) => Wave.Of(t - late, Length, 2, 0.25f);
	/// The same curve, this much later, still a loop.
	float Late(Curve c, float t, float late) { t -= late; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float bob = Bob(t), aside = Aside(t), ahead = Ahead(t), turn = follow.At(t) + aside * 4;
		float pitch = ahead * 5 - Bob(t, 0.06f) * 2.5f, roll = aside * 8;

		p["chest"].Move(Wave.Of(t, Length) * 1.5f, bob * 1.2f, Wave.Of(t, Length, 2) * 0.8f);
		p["chest"].Turn(turn, pitch, roll);
		float breath = Wave.Of(t, Length, Breaths);
		p["thorax"].Size(1 + breath * 0.025f, 1 + breath * 0.03f, 1 + breath * 0.02f);

		Wings(p, "wingR", "wingtipR", 37, 0, bob); Wings(p, "wingL", "wingtipL", 37, 0.02f, bob);
		Wings(p, "hindR", "hindtipR", 33, 0.11f, bob); Wings(p, "hindL", "hindtipL", 33, 0.13f, bob);

		// the abdomen: trails, hangs back from every bob, curls slowly, and lengthens with each breath
		for (int i = 0; i < tail.Length; i++) {
			float late = 0.07f * (i + 1);
			ref var j = ref p[tail[i]];
			j.Turn(Aside(t, late + 0.1f) * 2.6f, -Bob(t, late) * 1.7f + Wave.Of(t - late, Length, 1, 0.6f) * 1.6f - pitch * (i == 0 ? 0.5f : 0));
			if (i < 4) { float b = Wave.Of(t - i * 0.03f, Length, Breaths); j.Size(1 + b * 0.008f, 1 + b * 0.008f, 1 + b * 0.03f); }
		}
		p["sting"].Move(0, 0, 0.1f - 0.5f * Wave.Of(t, Length, Breaths / 2, 0.1f));

		// the head stays level and lags behind the bobbing
		float look = glance.At(t), up = alert.At(t);
		p["head"].Move(0, -bob * 0.25f, 0);
		p["head"].Turn(look - turn, -pitch - up * 3, -roll * 0.9f + look * 0.22f);
		p["snout"].Turn(0, Wave.Of(t, Length, 9) * 5);

		// the feelers sway and flick up and outwards, each at its own moments, the tips a little later; never down over the eyes
		float sway = Wave.Of(t, Length, 4) * 5, sway2 = Wave.Of(t, Length, 4, 0.35f) * 5;
		p["feelerR"].Turn(sway2 * 0.8f + twitchR.At(t) * 16, sway - twitchR.At(t) * 20 - up * 14); p["feelerL"].Turn(sway * 0.8f + twitchL.At(t) * 16, sway2 - twitchL.At(t) * 20 - up * 14);
		p["feelertipR"].Turn(0, Wave.Of(t, Length, 4, -0.15f) * 8 - 4 - Late(twitchR, t, 0.05f) * 30 - Late(alert, t, 0.05f) * 20);
		p["feelertipL"].Turn(0, Wave.Of(t, Length, 4, 0.2f) * 8 - 4 - Late(twitchL, t, 0.05f) * 30 - Late(alert, t, 0.05f) * 20);

		// the legs: hang a little apart, clear of the belly, pulled in on the way up and falling open on the way down; left ones are mirrored, so what sways to one side has the opposite sign there
		for (int i = 0; i < 3; i++) for (int side = 0; side < 2; side++) {
			float late = 0.1f + i * 0.05f + side * 0.035f, s = side == 0 ? 1 : -1;
			ref var leg = ref p[side == 0 ? legR[i] : legL[i]]; ref var shin = ref p[side == 0 ? shinR[i] : shinL[i]];
			leg.Turn(0, Ahead(t, late) * 12 + Bob(t, late) * (i - 1) * 7 + Wave.Of(t - late, Length, 2, 0.3f * i) * 5, s * Aside(t, late) * 8 + Bob(t, late) * 8 - 12);
			shin.Turn(0, Ahead(t, late + 0.1f) * 16 + Wave.Of(t - late - 0.1f, Length, 2, 0.3f * i) * 6, s * Aside(t, late + 0.1f) * 8 + Bob(t, late + 0.09f) * 13 - 4);
		}
	}

	/// One wing: roll > 0 is down. It sweeps back a little when low, clear of the eyes. The outer half drags behind the stroke; the front edge dips on the way down and lifts on the way up.
	static void Wings(Poser p, string wing, string tip, float far, float late, float bob) {
		float beat = p.Time * Beat - late + p.Seed;
		beat -= (float)Math.Floor(beat);
		p[wing].Turn(3 + Wave.Free(beat, 1, -0.1f) * 5, Wave.Free(beat, 1, 0.2f) * 13, Wave.Free(beat, 1) * far - 3 + bob * 7);
		p[tip].Turn(0, Wave.Free(beat, 1, 0.1f) * 10, -Wave.Free(beat, 1, 0.14f) * 17);
	}
}
}
