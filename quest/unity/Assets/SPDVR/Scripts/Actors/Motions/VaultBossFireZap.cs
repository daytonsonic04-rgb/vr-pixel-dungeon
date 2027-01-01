// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Spits a fireball at a place far off, from where it hovers. At once: a tiny gulp back, white heat floods it, the mouth tears open with the fireball
/// swelling in it, and the ball is out, its wake stretched behind. The shot kicks the body backwards and tips its face up; its flames, left behind by
/// the recoil, whip forwards over the brows, then blow back and flare high, each tongue a little later than the one before it, tips last. Scraps of fire
/// fly up. The open mouth glows out and snaps shut, the white heat sinks back
/// into the skin, it swings forwards past its place, blinks the glare away, and settles.
sealed class VaultBossFireZap : Motion {
	public VaultBossFireZap() { Length = 0.9f; Hit = 0.08f; Frames = new[] { 4, 5, 6 }; Fps = 12; Calm = 1; }

	static readonly string[] low = { "low0", "low1", "low2", "low3", "low4", "low5", "low6" }, lowTip = { "low0Tip", "low1Tip", "low2Tip", "low3Tip", "low4Tip", "low5Tip", "low6Tip" },
		high = { "high0", "high1", "high2", "high3", "high4", "high5", "high6" }, highTip = { "high0Tip", "high1Tip", "high2Tip", "high3Tip", "high4Tip", "high5Tip", "high6Tip" },
		ember = { "ember0", "ember1", "ember2", "ember3", "ember4", "ember5" };

	/// Two scraps start in front: moved round to the sides, clear of the face.
	static readonly float[] aside = { 5, 0, 0, 0, 0, -7 };
	static readonly Curve
		// the body: gulp, spit, kick, swing back past its place, rest
		back = new Curve(0, 0, 0.035f, -1.6f, 0.08f, 1.6f, 0.17f, -4, 0.27f, -3.5f, 0.52f, 1.6f, 0.72f, -0.3f, 0.9f, 0),
		tip = new Curve(0, 0, 0.035f, -5, 0.08f, 7, 0.19f, -25, 0.29f, -21, 0.54f, 9, 0.74f, -2.5f, 0.9f, 0),
		lift = new Curve(0, 0, 0.035f, -0.4f, 0.08f, 0, 0.22f, 1.6f, 0.52f, -0.7f, 0.74f, 0.2f, 0.9f, 0),
		lean = new Curve(0, 0, 0.1f, 0, 0.24f, 5, 0.5f, -3, 0.72f, 1, 0.9f, 0),
		tall = new Curve(0, 1, 0.035f, 0.93f, 0.08f, 1.06f, 0.155f, 0.87f, 0.29f, 1.06f, 0.55f, 0.94f, 0.72f, 1.02f, 0.9f, 1),
		// the heat, the mouth, the shot
		hot = new Curve(0, 0.8f, 0.03f, 1, 0.37f, 1, 0.43f, 0.84f, 0.5f, 0.8f), swell = new Curve(0, 1, 0.03f, 1, 0.08f, 1.06f, 0.2f, 1.03f, 0.34f, 1),
		maw = new Curve(0, 0, 0.03f, 0.85f, 0.08f, 1, 0.4f, 1, 0.52f, 0.9f, 0.64f, 0), jaw = new Curve(0, 1, 0.08f, 1.05f, 0.34f, 1, 0.62f, 0.25f, 0.9f, 1),
		shot = new Curve(0, 0, 0.02f, 0.3f, 0.07f, 1, 0.12f, 0.95f, 0.19f, 0), fly = new Curve(0, 0, 0.045f, -1, 0.08f, 4, 0.12f, 11, 0.17f, 16.5f, 0.45f, 0), tail = new Curve(0.04f, 0.5f, 0.12f, 1.7f),
		blink = new Curve(0, 1, 0.47f, 1, 0.55f, 0.3f, 0.6f, 0.3f, 0.7f, 1),
		// the flames: degrees towards +z, and how long
		whip = new Curve(0, 0, 0.035f, 10, 0.08f, -18, 0.18f, 46, 0.36f, -20, 0.55f, 9, 0.72f, -3, 0.82f, 0), flare = new Curve(0, 1, 0.05f, 0.75f, 0.16f, 1.3f, 0.33f, 1.55f, 0.56f, 0.93f, 0.82f, 1),
		blaze = new Curve(0, 0, 0.1f, 1, 0.4f, 1, 0.8f, 0),
		scrap = new Curve(0, 0, 0.07f, 1.2f, 0.25f, 0.9f, 0.42f, 0), up = new Curve(0, 0, 0.42f, 15, 0.45f, 0),
		room = new Curve(0, 1, 0.09f, 0, 0.8f, 0, 0.9f, 1); // the idle's own scraps make room for these

	public override void Pose(Poser p, float t) {
		ref var b = ref p["ball"];
		b.Move(0, lift.At(t), back.At(t)); b.Turn(0, tip.At(t), lean.At(t)); b.Squash(tall.At(t));

		float h = hot.At(t);
		if (t > 0 && h > 0.805f) { p["hot"].Show = h; p["hot"].Size(swell.At(t)); }
		p["maw"].Show = maw.At(t); p["maw"].Size(1, jaw.At(t), 1); p["maw"].Move(0, (0.8f - h) * 6, (h - 0.8f) * 4); // the white heat swells the face: stay in front of it, and clear of the eyes

		p["eyeR"].Size(1, blink.At(t), 1); p["eyeL"].Size(1, blink.At(t - 0.01f), 1);

		float s = shot.At(t);
		p["fireball"].Show = s; 
		// once it is out it flies level, however far the head tips back behind it
		float away = fly.At(t), nod = System.Math.Min(0, tip.At(t)), sin = Sculptor.Sin(nod), cos = Sculptor.Cos(nod);
		p["fireball"].Move(0, 1 - cos + (12 + away) * sin, sin + (12 + away) * cos - 12); p["fireball"].Pitch -= nod;
		if (s > 0) { p["fireball"].Roll += t * 900; p["wake"].Size(1, 1, tail.At(t)); }

		float fire = blaze.At(t);
		for (int i = 0; i < 7; i++) {
			Flame(p, low[i], lowTip[i], (i + 2) * 36, t - Late(i), 0.8f, fire, i);
			Flame(p, high[i], highTip[i], (i + 0.5f) * 360 / 7, t - 0.015f - Late(i + 3), 1, fire, i + 7);
		}
		Flame(p, "crown", "crownTip", 0, t - 0.03f, 0.9f, fire, 15);

		for (int i = 0; i < 6; i++) {
			float e = t - 0.1f - i * 5 % 6 * 0.045f, k = room.At(t), u = up.At(e);
			ref var j = ref p[ember[i]];
			j.Show = j.Show * k + scrap.At(e); j.X *= k; j.Y *= k; j.Z *= k;
			j.Move(Wave.Flicker(p.Time, 0.8f, i) * u * 0.12f + aside[i] * (1 - k), u, u * 0.25f);
		}
	}

	static float Late(int i) => i * 3 % 7 * 0.008f;

	/// One tongue, standing at this angle round the ball: bends it towards the front and back of the creature, its tip later and further.
	static void Flame(Poser p, string root, string end, float angle, float t, float much, float fire, int i) {
		float z = Sculptor.Cos(angle), x = Sculptor.Sin(angle), w = whip.At(t) * much * 0.6f, w2 = whip.At(t - 0.035f) * much * 0.8f, f = Wave.Flicker(p.Time, 1.6f, i) * fire;
		p[root].Turn(0, w * z, -w * x + f * 5); p[root].Size(1, 1 + (flare.At(t) - 1) * 0.7f + f * 0.08f, 1);
		p[end].Turn(0, w2 * z, -w2 * x + f * 9); p[end].Size(1, flare.At(t - 0.03f) + f * 0.12f, 1);
	}
}
}
