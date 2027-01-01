// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Thief and Bandit, nervous and sly. He stoops over his level dagger and breathes quickly and shallowly, three times; shoulders, hands and the
/// hem follow a little later. His weight creeps from one foot to the other and the torso leans against it. Meanwhile the fingers of the free hand
/// curl greedily one after another, twice, the dagger's point makes restless circles and the blade is tilted once to see it gleam, and he squints
/// aside (to -x) and blinks. Then (2.8 s) a little duck, and the head snaps up and aside to +x, the mouth a small "o": did someone hear him?
/// Breath, fingers and dagger freeze, hunched shoulders, the dagger drawn close; only the hood's point swings on, and the head gives one more tiny
/// jerk further. Nobody (3.9 s): mouth shut, a blink, he sinks back a touch too deep, breathes out and begins again. Both feet stay planted.
sealed class ThiefIdle : Motion {
	public ThiefIdle() { Length = 4.5f; Frames = new[] { 0, 0, 0, 1, 0 }; Fps = 1; }

	// 1 = a full breath; the last one is the gasp that he holds
	static readonly Curve breath = new Curve(0, 0, 0.4f, 1, 0.92f, 0, 1.32f, 1, 1.84f, 0, 2.24f, 1, 2.78f, -0.1f, 3.06f, 1.35f, 3.85f, 1.2f, 4.2f, -0.3f, 4.5f, 0);
	// -1 over the foot at -x, 1 over the one at +x
	static readonly Curve weight = new Curve(0, -0.5f, 0.55f, -1, 1.9f, 1, 2.8f, 0.5f, 3.1f, -0.6f, 3.85f, -0.7f, 4.5f, -0.5f);
	// the fright: below 0 the duck before and after it
	static readonly Curve alarm = new Curve(0, 0, 2.66f, 0, 2.9f, -0.35f, 3.1f, 1.12f, 3.24f, 1, 3.88f, 1, 4.2f, -0.28f, 4.5f, 0);
	static readonly Curve look = new Curve(0, 0, 0.7f, 0, 1, -9, 1.75f, -10, 2.1f, 2, 2.66f, 0, 2.9f, -5, 3.1f, 22, 3.22f, 18, 3.46f, 18, 3.56f, 25, 3.88f, 24, 4.2f, -3, 4.5f, 0);
	static readonly Curve mouth = new Curve(0, 0, 2.98f, 0, 3.07f, 1, 3.88f, 1, 3.97f, 0, 4.5f, 0);
	static readonly Curve lids = new Curve(0, 0, 1.44f, 0, 1.5f, 1, 1.58f, 1, 1.65f, 0, 3.94f, 0, 4, 1, 4.1f, 1, 4.17f, 0, 4.5f, 0);
	static readonly Curve curl = new Curve(0, 0, 0.3f, 0, 0.55f, 58, 0.75f, 52, 1.05f, -8, 1.3f, 0, 1.55f, 62, 1.8f, 55, 2.15f, -6, 2.7f, 0, 2.95f, 22, 3.1f, -14, 3.9f, -10, 4.25f, 10, 4.5f, 0);
	static readonly Curve restless = new Curve(0, 0, 0.5f, 1, 2.3f, 1, 2.85f, 0, 4.5f, 0);
	static readonly Curve gleam = new Curve(0, 0, 1.55f, 0, 1.85f, 65, 2.1f, 55, 2.5f, -8, 2.75f, 0, 4.5f, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), b1 = Late(breath, t, 0.09f), b2 = Late(breath, t, 0.17f);
		float w = weight.At(t), w1 = Late(weight, t, 0.14f);
		float a = alarm.At(t), a1 = Late(alarm, t, 0.05f), a2 = Late(alarm, t, 0.13f), a3 = Late(alarm, t, 0.22f);
		float l = look.At(t), l1 = Late(look, t, 0.08f), l2 = Late(look, t, 0.18f), l3 = Late(look, t, 0.3f);

		p["hips"].Move(w * 0.7f, -0.3f * w * w + a * 0.3f, 0);
		p["hips"].Turn(w * 2.5f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		p["torso"].Turn(l1 * 0.25f - w1 * 2, 1.5f - b * 1.6f - a1 * 4, -w1 * 3.5f);
		p["chest"].Size(1 + b * 0.05f, 1 + b * 0.025f, 1 + b * 0.07f);

		// the head stays level while the torso leans
		p["head"].Move(0, b1 * 0.25f + a * 0.55f, a * 0.2f);
		p["head"].Turn(l, b1 * 1.2f - a * 11, w1 * 2.5f + l * 0.22f);
		p["tip1"].Turn((l2 - l) * 0.9f, (a2 - a) * -12 + b2 * 2.5f);
		p["tip2"].Turn((l3 - l1) * 1.3f + w1 * 4, (a3 - a1) * -20 + b2 * 4);
		p["mouth"].Show = mouth.At(t);
		p["lids"].Show = lids.At(t);

		// shoulders up with the breath; the hands a little later
		p["armR"].Move(0, b1 * 0.3f + a1 * 0.3f, 0);
		p["armL"].Move(0, b1 * 0.3f + a1 * 0.35f, -a1 * 0.3f);
		p["armR"].Turn(0, -b2 * 1.5f + a1 * 5, w1 * 1.5f);
		p["armL"].Turn(0, -b2 * 1.5f + a1 * 5, w1 * 1.5f);
		p["foreR"].Turn(a1 * 3, -b2 * 3.5f - a2 * 3);
		p["foreL"].Turn(a1 * 4, -b2 * 3 - a2 * 4);
		p["handR"].Turn(0, curl.At(t) * 0.12f);

		p["finger3"].Turn(a1 * 14, curl.At(t));
		p["finger2"].Turn(0, Late(curl, t, 0.11f));
		p["finger1"].Turn(a1 * -14, Late(curl, t, 0.22f));

		float r = restless.At(t);
		p["knife"].Turn(Wave.Of(t, Length, 4) * 7 * r - a2 * 5, Wave.Of(t, Length, 4, 0.25f) * 6 * r + b2 * 2 + a2 * 3, gleam.At(t));

		// the hem opens with the breath and the sway, one part after another
		p["hemR"].Turn(0, -1.5f - b1 * 2 - w1 * 2 - a2 * 2);
		p["hemBR"].Turn(0, -1.5f - b2 * 2 - Late(weight, t, 0.24f) * 1.5f - a3 * 3);
		p["hemBL"].Turn(0, -1.5f - Late(breath, t, 0.26f) * 2 + Late(weight, t, 0.3f) * 1.5f - a3 * 3);
		p["hemL"].Turn(0, -1.5f - Late(breath, t, 0.34f) * 2 + Late(weight, t, 0.2f) * 2 - a2 * 2);
	}
}
}
