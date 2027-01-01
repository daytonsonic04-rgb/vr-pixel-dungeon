// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original (pumpAttack): 4 3 2 1 0 7 at 20 fps: one last pillar that falls in and bursts to a flat puddle; the blow lands at the end, up to 2 cells away.
/// The heap shoots up to a narrow trembling pillar, its foot pulled in and its bubbles swollen, and hangs there for a blink. Then the crown drops down the
/// middle, the rest after it, and at Hit it is a pancake in a pool twice as broad: six tongues shoot up round the rim, those in front first, and topple
/// outwards; six drops fly off in arcs and shrink away where they fall. The puddle draws together again, the middle swells up first, too tall, and wobbles to rest.
sealed class GooBurst : Motion {
	public GooBurst() { Length = 1.2f; Hit = 0.3f; Frames = new[] { 4, 3, 2, 1, 0, 7 }; Fps = 20; }

	static readonly Curve
		tall = new Curve(0, 1, 0.09f, 1.66f, 0.14f, 1.7f, 0.24f, 0.85f, 0.3f, 0.39f, 0.35f, 0.37f, 0.5f, 0.47f, 0.78f, 1.22f, 0.93f, 0.92f, 1.06f, 1.025f, 1.2f, 1),
		wide = new Curve(0, 1, 0.09f, 0.7f, 0.14f, 0.67f, 0.24f, 1.1f, 0.3f, 1.4f, 0.35f, 1.44f, 0.52f, 1.32f, 0.8f, 0.9f, 0.95f, 1.04f, 1.08f, 0.99f, 1.2f, 1),
		foot = new Curve(0, 1, 0.09f, 0.88f, 0.15f, 0.9f, 0.24f, 1.06f, 0.35f, 1.04f, 0.6f, 1.06f, 0.85f, 0.97f, 1.2f, 1),
		// how far each link has dropped into the one below
		crown = new Curve(0, 0, 0.09f, 0.3f, 0.13f, 0.2f, 0.21f, -1.5f, 0.35f, -1.5f, 0.45f, -1.3f, 0.7f, 0.25f, 0.85f, -0.1f, 1.2f, 0),
		chest = new Curve(0, 0, 0.14f, 0, 0.24f, -1.3f, 0.35f, -1.4f, 0.48f, -1.2f, 0.75f, 0.15f, 1.2f, 0),
		waist = new Curve(0, 0, 0.17f, 0, 0.28f, -1.1f, 0.37f, -1.1f, 0.52f, -0.9f, 0.8f, 0.1f, 1.2f, 0),
		taper = new Curve(0, 0, 0.09f, 1, 0.14f, 1, 0.24f, 0, 0.5f, 0, 0.72f, 0.9f, 0.95f, -0.2f, 1.2f, 0),
		swell = new Curve(0, 1, 0.08f, 1.15f, 0.14f, 1.25f, 0.24f, 0.8f, 0.35f, 0.7f, 0.6f, 0.8f, 0.88f, 1.15f, 1.05f, 0.96f, 1.2f, 1),
		shake = new Curve(0, 0, 0.06f, 0.6f, 0.13f, 1, 0.2f, 0, 1.2f, 0),
		drip = new Curve(0, 1, 0.09f, 0.7f, 0.2f, 1.25f, 0.35f, 1, 0.7f, 1, 0.84f, 1.2f, 1.2f, 1),
		wobble = new Curve(0, 0, 0.6f, 0, 0.76f, 1, 0.9f, -0.8f, 1.03f, 0.4f, 1.2f, 0),
		pool = new Curve(0.2f, 0.6f, 0.3f, 1.5f, 0.35f, 1.55f, 0.55f, 1.42f, 0.85f, 0.75f),
		poolThere = new Curve(0.2f, 0, 0.24f, 1, 0.8f, 1, 0.86f, 0),
		// tongues, by their own time: 0 they leave the floor
		rise = new Curve(0, 0.1f, 0.06f, 1.15f, 0.11f, 1.3f, 0.2f, 1.05f, 0.34f, 0.2f),
		topple = new Curve(0, -6, 0.06f, 12, 0.14f, 26, 0.34f, 68),
		there = new Curve(0, 0, 0.02f, 1, 0.29f, 1, 0.36f, 0);

	static readonly string[] splash = { "splash0", "splash1", "splash2", "splash3", "splash4", "splash5" }, drop = { "drop0", "drop1", "drop2", "drop3", "drop4", "drop5" },
		drips = { "drip0", "drip1", "drip2", "drip3", "drip4", "drip5", "drip6", "drip7", "drip8" }, bubble = { "bubble0", "bubble1", "bubble2", "bubble3" };
	static readonly float[]
		late = { 0, 0.018f, 0.045f, 0.06f, 0.036f, 0.01f }, high = { 1.12f, 0.92f, 1.05f, 0.85f, 0.96f, 1.08f },
		// drops: when they leave, how long they fly (s), how high and how far (px)
		leaves = { 0.235f, 0.26f, 0.275f, 0.29f, 0.265f, 0.245f }, flies = { 0.34f, 0.27f, 0.33f, 0.25f, 0.31f, 0.28f },
		big = { 1.35f, 1, 1.2f, 0.9f, 1.3f, 1.1f }, up = { 8, 5.5f, 7, 5, 7.5f, 6 }, far = { 13, 11, 12, 10, 11.5f, 13.5f };

	public override void Pose(Poser p, float t) {
		float w = wide.At(t), s = shake.At(t), b = wobble.At(t), n = taper.At(t);
		p["heap"].Size(w, tall.At(t), w);
		p["foot"].Size(foot.At(t), 1, foot.At(t));
		p["waist"].Y += waist.At(t); p["chest"].Y += chest.At(t); p["crown"].Y += crown.At(t);
		p["ring2"].Size(1 - 0.02f * n, 1, 1 - 0.02f * n); p["ring3"].Size(1 - 0.06f * n, 1, 1 - 0.06f * n); p["ring4"].Size(1 - 0.12f * n, 1, 1 - 0.12f * n);

		// trembles while it is tall, sways when it has stood up again
		p["waist"].Turn(0, 2.5f * b, Wave.Free(t, 24) * 2.2f * s + 2 * b);
		p["chest"].Turn(0, Wave.Free(t, 21, 0.3f) * 2.5f * s + 2.5f * wobble.At(t - 0.03f), Wave.Free(t, 24, -0.2f) * 3 * s + 2 * b);
		p["crown"].Turn(0, 3 * wobble.At(t - 0.06f), Wave.Free(t, 24, -0.4f) * 4 * s);

		for (int i = 0; i < bubble.Length; i++) { ref var j = ref p[bubble[i]]; j.Size(swell.At(t - 0.008f * i)); if (i % 2 == 0) j.Move(0, 0, -0.9f * n); } // the upper ones would stand out as shoulders
		for (int i = 0; i < drips.Length; i++) p[drips[i]].Size(1, drip.At(t - 0.01f * (i * 5 % 4)), 1);

		float there0 = poolThere.At(t), r = pool.At(t);
		p["pool"].Show = there0; p["pool"].Size(r, 1, r);

		for (int i = 0; i < splash.Length; i++) {
			float u = t - 0.225f - late[i]; if (u <= 0 || u >= 0.36f) continue;
			ref var j = ref p[splash[i]];
			float h = rise.At(u) * high[i];
			j.Show = there.At(u); float fall = topple.At(u); j.Move(0, 1.5f * Sculptor.Sin(System.Math.Max(0, fall)), 1 + 5.5f * Ease(u / 0.12f));
			j.Turn((p.Seed - 0.5f) * 14, fall, (i % 2 * 2 - 1) * 40 * u); j.Size(1.15f, h, 1.15f - 1.6f * System.Math.Max(0, u - 0.14f));
		}
		for (int i = 0; i < drop.Length; i++) {
			float u = (t - leaves[i]) / flies[i]; if (u <= 0) continue;
			ref var j = ref p[drop[i]];
			float fly = u < 1 ? u : 1, lie = (t - leaves[i] - flies[i]) / 0.13f;
			if (lie >= 1) continue;
			j.Move(0, 4 * up[i] * fly * (1 - fly) - 3.2f * fly, far[i] * fly);
			if (lie <= 0) { j.Show = u < 0.15f ? u / 0.15f : 1; float l = 1 + 0.22f * System.Math.Abs(1 - 2 * fly); j.Size(big[i] / l, big[i] * l, big[i] / l); }
			else { j.Show = 1 - lie * lie; j.Move(0, -0.5f * lie, 0); j.Size(1.4f * big[i], 0.5f, 1.4f * big[i]); }
		}
	}
	static float Ease(float k) => k >= 1 ? 1 : k <= 0 ? 0 : 1 - (1 - k) * (1 - k);
}
}
