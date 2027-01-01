// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Impatient waiting, in the original's own rhythm of 5.4 s: restless tapping, then a sudden frozen stare.
/// 0-0.8 two taps of the hoof at +x, 0.4 s each: his weight on the other leg, lids half shut, the hoof goes up toe first (0.1), swings out (0.2), smacks down (0.3) and is drawn
/// back in (0.4). Every smack jolts hips, head and ears; the tail whips up with the hoof and droops as it swings out; the fist at his hip drums along.
/// 0.8-1.1 he stops, both hooves take his weight, the tail sinks. 1.1-2.1 what was that? A dip, and the head pops up and turns aside, ears pricked, eyes wide, wings half open;
/// quite still but for breath, tail tip and one blink; then back to you. 2.1-2.9 two taps, harder, 2.9-3.2 a hasty half one; 3.2-3.5 a shrug.
/// 3.5-4.3 well? Straight at you, chin up, chest out, the loose hand turned outwards. 4.3-4.6 the head drops. 4.6-5.4 a smaller look with the head tilted the other way and
/// a sly squint, which melts into the slouch of the first tap. Three breaths go through it all.
sealed class ImpIdle : Motion {
	public ImpIdle() { Glances = true;
		Length = 5.4f; Fps = 10;
		Frames = new[] { 0, 1, 2, 3, 0, 1, 2, 3, 0, 0, 0, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
			0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 3, 0, 0, 0, 4, 4, 4, 4, 4, 4, 4, 4, 0, 0, 0, 4, 4, 4, 4, 4, 4, 4, 4 };
	}

	// one tap, from its start
	static readonly Curve up = new Curve(0, 0, 0.12f, 1, 0.21f, 0.8f, 0.3f, 0), toe = new Curve(0, 0, 0.11f, 1, 0.22f, 0.9f, 0.27f, 0.7f, 0.33f, 0),
		outwards = new Curve(0.06f, 0, 0.22f, 1, 0.32f, 1, 0.43f, 0), jolt = new Curve(0.27f, 0, 0.33f, 1, 0.42f, -0.3f, 0.52f, 0),
		whip = new Curve(0, 0, 0.12f, 0.75f, 0.25f, -1.1f, 0.42f, 0), drum = new Curve(0, 0, 0.16f, 1, 0.31f, -0.35f, 0.44f, 0);
	// when he does what
	static readonly Curve slouch = new Curve(0, 1, 0.78f, 1, 1.05f, 0, 1.85f, 0, 2.1f, 1, 3.15f, 1, 3.4f, 0, 4.95f, 0, 5.4f, 1),
		aside = new Curve(0.95f, 0, 1.08f, -0.25f, 1.2f, 1.12f, 1.32f, 1, 1.84f, 1, 2.08f, 0),
		well = new Curve(3.38f, 0, 3.49f, -0.3f, 3.62f, 1.12f, 3.75f, 1, 4.22f, 1, 4.4f, -0.2f, 4.52f, 0),
		sly = new Curve(4.5f, 0, 4.58f, -0.2f, 4.71f, 1.1f, 4.84f, 1, 5.08f, 1, 5.4f, 0),
		shrug = new Curve(3.14f, 0, 3.27f, 1, 3.33f, 1, 3.48f, 0),
		lids = new Curve(0, 0.5f, 1.08f, 0.55f, 1.18f, 0.04f, 1.55f, 0.04f, 1.6f, 1, 1.64f, 1, 1.72f, 0.04f, 1.88f, 0.04f, 2.1f, 0.5f, 3.44f, 0.6f, 3.58f, 0.04f, 4.22f, 0.04f,
			4.38f, 1, 4.44f, 1, 4.7f, 0.45f, 5.4f, 0.5f);

	/// The value of a tap's curve, late seconds after the hoof, for whichever taps are under way.
	static float Beat(Curve c, float t, float late = 0) {
		t -= late; if (t < 0) t += 5.4f;
		return c.At(t) + c.At(t - 0.4f) + 1.15f * (c.At(t - 2.1f) + c.At(t - 2.5f)) + 0.75f * c.At((t - 2.9f) * 1.3f);
	}
	static float Late(Curve c, float t, float late) => c.At(t < late ? t - late + 5.4f : t - late);

	public override void Pose(Poser p, float t) {
		float w = slouch.At(t), a = aside.At(t), q = well.At(t), y = sly.At(t), sh = shrug.At(t), look = a + q + 0.55f * y;
		float breath = Wave.Of(t, Length, 3, -0.1f), after = Wave.Of(t, Length, 3, -0.22f), j = Beat(jolt, t), lift = Beat(up, t);

		p["hips"].Move(-0.55f * w, -0.15f * w + 0.06f * breath - 0.28f * j + 0.15f * look, 0);
		p["hips"].Turn(4 * w + 5 * a, 1.5f * w - 2 * q, -3 * w);
		float swell = 1 + 0.03f * breath + 0.03f * q;
		p["torso"].Size(swell, 1, swell); p["head"].Size(1 / swell, 1, 1 / swell);
		p["torso"].Move(0, 0.2f * breath + 0.1f * a - 0.15f * q + 0.2f * sh, 0);
		p["torso"].Turn(-4 * w + 5 * a, 4 * w + 1.5f * j - 3 * q - 1.5f * breath, 5 * w + 2 * lift);

		float jh = Beat(jolt, t, 0.03f);
		p["head"].Move(0, 0.5f * look - 0.25f * jh - 0.35f * sh + 0.12f * after, 0.25f * q);
		p["head"].Turn(22 * a - 5 * y + 3 * w, 3 * w + 3.5f * jh - 9 * q - 3 * a + 3 * y, 6 * a - 11 * y - 5 * w - 3 * Beat(drum, t, 0.05f));
		float ear = Late(aside, t, 0.03f) + Late(well, t, 0.03f) + 0.6f * Late(sly, t, 0.03f), flick = Beat(jolt, t, 0.07f);
		p["earR"].Turn(0, 0, -20 * ear + 9 * w + 12 * flick);
		p["earL"].Turn(0, 0, 20 * Late(aside, t, 0.06f) + 20 * Late(well, t, 0.05f) + 5 * Late(sly, t, 0.05f) - 9 * w - 10 * Beat(jolt, t, 0.09f));
		float lid = lids.At(t); p["lids"].Show = lid > 0.05f ? 1 : 0; p["lids"].Size(1, lid, 0.7f);

		// the fist at the hip drums; the loose arm hangs, and asks
		float ask = Late(well, t, 0.05f);
		p["armR"].Turn(0, -4 * after - 6 * Beat(drum, t), -2 * breath - 8 * sh - 5 * a - 12 * lift);
		p["foreR"].Turn(0, -28 * Beat(drum, t, 0.02f) - 4 * look);
		p["armL"].Turn(0, 5 * Wave.Of(t, Length, 3, -0.35f) + 4 * w - 22 * ask, 3 * after + 10 * sh + 24 * ask + 6 * a);
		p["foreL"].Turn(-10 * ask, 4 * Wave.Of(t, Length, 3, -0.45f) - 30 * ask - 3 * j, 22 * ask);

		float open = 4 * breath + 22 * a + 28 * q + 10 * y + 12 * sh, tips = 5 * after + 14 * (Late(aside, t, 0.06f) + Late(well, t, 0.06f)) + 8 * Late(shrug, t, 0.05f);
		p["wingR"].Turn(-open, -2 * breath - 10 * look - 12 * sh + 3 * j); p["wingL"].Turn(-open * 0.9f, -2 * after - 9 * look - 11 * sh + 3 * flick);
		p["tipR"].Turn(-tips, 0); p["tipL"].Turn(-tips * 0.85f, 0);

		// the tail: each link later than the one before
		float held = -6 * look + 3 * w;
		float back = 7 * Beat(up, t, 0.03f);
		p["tail1"].Turn(back + 4 * Wave.Of(t, Length, 2), held - 7 * Beat(whip, t));
		p["tail2"].Turn(back + 5 * Wave.Of(t, Length, 2, -0.08f), held - 13 * Beat(whip, t, 0.025f));
		p["tail3"].Turn(back + 7 * Wave.Of(t, Length, 2, -0.16f), held - 19 * Beat(whip, t, 0.05f) + 3 * Wave.Of(t, Length, 4, -0.1f));
		p["spade"].Turn(9 * Wave.Of(t, Length, 2, -0.24f), held - 26 * Beat(whip, t, 0.08f) + 9 * Wave.Of(t, Length, 4, -0.2f));

		p["legR"].Turn(0, -24 * lift); p["shinR"].Turn(0, 38 * lift);
		p.Plant("legR", "shinR", "footR", 0.85f * Beat(outwards, t), 1.2f * lift, 0.5f * lift);
		p["footR"].Turn(8 * Beat(outwards, t), -23 * Beat(toe, t));
		p.Plant("legL", "shinL", "footL");
	}
}
}
