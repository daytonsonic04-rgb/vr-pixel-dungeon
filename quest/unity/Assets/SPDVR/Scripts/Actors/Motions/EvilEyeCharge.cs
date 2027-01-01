// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 3 4 at 12 fps for as long as the charged eye waits: the eye swells and flickers white-pink and orange, magic is sucked into it.
/// Here: the game repeats this while it waits, one gathering after the other, without a ray. 0-0.7 s: in three gulps, each faster than the one before, motes from
/// far out and a ring of sparks behind them whirl into the pupil; with each gulp the ball is pushed further back and up, the lids are torn open another notch, the eye swells,
/// the fire spreads from the pupil and a pale halo comes out from behind the lids; the tentacles spread out and stiffen, the teeth clench.
/// Hit (0.7 s) is the fullest charge. To 2 s it is held: the eye throbs three times a second with its halo and swallows a ring at each throb, the iris flickers,
/// the ball draws itself up further and trembles more and more, up to the tips of the tentacles. 2-2.4 s: it sags with a sigh, the lids droop, fire and halo shrink back,
/// the tentacles sink, tips last; then the next gathering begins.
sealed class EvilEyeCharge : Motion {
	public EvilEyeCharge() { Length = 2.4f; Hit = 0.7f; Calm = 0.3f; Frames = new[] { 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3 }; Fps = 12; }

	static readonly Curve
		back = new Curve(0, 0, 0.2f, -0.5f, 0.3f, -1.2f, 0.42f, -0.9f, 0.51f, -1.9f, 0.58f, -1.6f, 0.7f, -2.5f, 0.88f, -1.9f, 1.95f, -3.3f, 2.16f, 0.8f, 2.4f, 0),
		up = new Curve(0, 0, 0.12f, -0.4f, 0.3f, 0.5f, 0.42f, 0.2f, 0.51f, 0.9f, 0.58f, 0.7f, 0.7f, 1.4f, 0.88f, 1, 1.95f, 2, 2.17f, -1.3f, 2.4f, 0),
		bow = new Curve(0, 0, 0.12f, 2, 0.3f, -5, 0.42f, -3, 0.51f, -8, 0.58f, -6, 0.7f, -12, 0.88f, -8.5f, 1.95f, -14, 2.17f, 7, 2.4f, 0),
		swell = new Curve(0, 1, 0.15f, 0.97f, 0.3f, 1.1f, 0.42f, 1.06f, 0.51f, 1.18f, 0.58f, 1.13f, 0.7f, 1.26f, 0.84f, 1.2f, 1.97f, 1.24f, 2.18f, 0.97f, 2.4f, 1),
		open = new Curve(0, 0, 0.17f, -0.15f, 0.29f, 0.4f, 0.42f, 0.34f, 0.5f, 0.75f, 0.58f, 0.68f, 0.69f, 1.1f, 0.84f, 1, 1.97f, 1.05f, 2.17f, -0.5f, 2.4f, 0),
		fire = new Curve(0, 0, 0.2f, 0, 0.32f, 0.5f, 0.42f, 0.42f, 0.52f, 0.78f, 0.58f, 0.7f, 0.7f, 1.12f, 0.84f, 1, 1.97f, 1.05f, 2.2f, 0),
		aura = new Curve(0, 0, 0.12f, 0, 0.3f, 1, 0.42f, 0.95f, 0.51f, 1.17f, 0.58f, 1.1f, 0.7f, 1.31f, 0.84f, 1.19f, 1.97f, 1.27f, 2.2f, 0.7f, 2.32f, 0),
		stiff = new Curve(0, 0, 0.14f, -0.15f, 0.3f, 0.35f, 0.42f, 0.28f, 0.51f, 0.7f, 0.58f, 0.62f, 0.72f, 1.12f, 0.9f, 0.92f, 1.98f, 1.3f, 2.22f, -0.25f, 2.36f, 0),
		shake = new Curve(0.45f, 0, 0.7f, 0.3f, 1.4f, 0.55f, 1.97f, 1, 2.1f, 0),
		clench = new Curve(0, 0, 0.3f, 1, 1.97f, 1, 2.18f, -0.8f, 2.4f, 0),
		held = new Curve(0.7f, 0, 0.85f, 0.8f, 1.9f, 1.25f, 2, 0);

	// the gulps: when each ring is swallowed, and how long it takes; the far motes come first, the ring of sparks halfway behind them, so that the stream never breaks
	static readonly float[] gulp = { 0.3f, 0.51f, 0.7f, 1.04f, 1.36f, 1.68f, 1.98f }, takes = { 0.29f, 0.27f, 0.24f, 0.36f, 0.34f, 0.32f, 0.29f };

	/// How far a ring is on its way at t: k 0..1, or -1 if none is there.
	static float Way(float t, float late, out int ring) {
		for (ring = 0; ring < gulp.Length; ring++) { float end = gulp[ring] + late, k = 1 - (end - t) / takes[ring]; if (t < end) return k > 0 && end < 2.04f ? k : -1; }
		return -1;
	}
	static float There(float k) => System.Math.Min(1, System.Math.Min(k / 0.25f, (1 - k) / 0.12f));

	public override void Pose(Poser p, float t) {
		float s = shake.At(t), sx = Wave.Free(t, 17) * s, sy = Wave.Free(t, 21, 0.3f) * s, sr = Wave.Free(t, 13, 0.6f) * s;
		float h = held.At(t), throb = Wave.Free(t - 0.72f, 3.125f, 0.25f) * h, tip = bow.At(t); // largest when a ring is swallowed
		ref var b = ref p["ball"];
		b.Move(sx * 0.35f, up.At(t) + sy * 0.25f, back.At(t) - throb * 0.25f); b.Turn(sr * 1.5f, tip + sy * 1.2f, sx * 2); b.Size(1 + throb * 0.012f);
		p["jaw"].Turn(sx * 1.2f, -5 * clench.At(t));

		float e = swell.At(t) + throb * 0.045f, o = open.At(t) + throb * 0.12f;
		ref var eye = ref p["eye"]; eye.Size(e); eye.Pitch -= tip * 0.8f; // stays on its victim
		ref var u = ref p["lidUp"]; u.Size(e); u.Pitch -= o * 24 + tip * 0.3f;
		ref var l = ref p["lidLow"]; l.Size(e); l.Pitch += o * 15 - tip * 0.3f;

		float burn = fire.At(t), flick = Wave.Free(t, 6) * h;
		if (burn > 0.01f) { ref var z = ref p["blaze"]; z.Show = burn * (1 + flick * 0.07f + throb * 0.06f); z.Z += 0.3f; }
		float hot = burn * (0.46f + flick * 0.22f + throb * 0.1f);
		if (hot > 0.01f) { ref var z = ref p["flash"]; z.Show = hot; z.Z += 0.4f; }

		float glow = aura.At(t) + throb * 0.08f; // comes out from behind the lids
		if (glow > 0.01f) { ref var z = ref p["halo"]; z.Show = glow; z.Size(1.6f); }

		float way = Way(t, 0, out int n);
		if (way > 0) { float pull = way * way; ref var m = ref p["motes"]; m.Show = There(way); m.Size(1.05f - 0.97f * pull); m.Roll += n * 47 + 40 * way + 130 * pull; m.Z += 3 * (1 - pull); }
		way = Way(t, 0.1f, out n);
		if (way > 0) { float pull = way * way; ref var m = ref p["sparks"]; m.Show = There(way); m.Size(1.4f - 1.22f * pull); m.Roll += n * 23 + 60 * way + 200 * pull; m.Z += 2 * (1 - pull); }

		float on = System.Math.Max(0, System.Math.Min(1, System.Math.Min(t / 0.3f, (Length - t) / 0.3f))); on *= on * (3 - 2 * on);
		EyeTentacles.Wave(p, -0.1f * on); // what Calm leaves of the waving, less a little: tense
		for (int i = 0; i < EyeTentacles.Count; i++) for (int k = 0; k < 3; k++) {
			string name = EyeTentacles.Link(i, k); if (name == null) continue;
			float late = t - k * 0.035f - i * 5 % 7 * 0.006f, x = stiff.At(late);
			ref var j = ref p[name];
			float q = s * (1 + 1.6f * k);
			j.Turn(Wave.Free(t, 8 + i % 3, i * 0.37f + k * 0.2f) * q * 1.1f, x * (10 + 9 * k) + Wave.Free(t, 9 + i % 4, i * 0.21f - k * 0.2f) * q * 1.1f);
			j.Size(1, 1, 1 + x * 0.13f);
		}
	}
}
}
