// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original shows its one frame for 1/24 s and the blow counts (only when it was woken by rage or noise; it always misses). Here: the cap jerks up
/// and back on its stem for an instant, then slams down and forwards like a falling bell, flat and wide; at the hit spores burst from under the
/// rim on all sides (in front they are caught under it until it lifts), the gills flash, the warts swell, and the heavy hat rocks back up past upright,
/// its rim swinging on piece by piece; the young ones are pressed down, spring up and wobble. The foot never moves.
sealed class FungalCoreAttack : Motion {
	public FungalCoreAttack() { Length = 1.2f; Hit = 0.08f; Frames = new[] { 0 }; Fps = 24; }

	// the blow runs up the stem: each link bows a little later than the one below it
	static readonly Curve
		stem = new Curve(0, 0, 0.026f, -1.8f, 0.05f, 2.2f, 0.076f, 6.5f, 0.1f, 6.5f, 0.18f, 3.4f, 0.34f, -2, 0.64f, 1.1f, 0.95f, -0.2f, 1.2f, 0),
		neck = new Curve(0, 0, 0.028f, -2.2f, 0.054f, 2.6f, 0.08f, 8, 0.105f, 8, 0.2f, 4, 0.38f, -2.3f, 0.69f, 1.3f, 1, -0.2f, 1.2f, 0),
		cap = new Curve(0, 0, 0.03f, -3.2f, 0.056f, 2.5f, 0.08f, 9.5f, 0.11f, 10, 0.22f, 4.8f, 0.42f, -4, 0.74f, 2.2f, 1.03f, -0.4f, 1.2f, 0),
		rise = new Curve(0, 0, 0.03f, 2, 0.055f, 0, 0.08f, -2.2f, 0.105f, -2.3f, 0.2f, -0.6f, 0.37f, 1.4f, 0.67f, -0.6f, 0.95f, 0.1f, 1.2f, 0),
		tall = new Curve(0, 1, 0.03f, 1.06f, 0.055f, 0.94f, 0.08f, 0.8f, 0.105f, 0.8f, 0.19f, 0.93f, 0.34f, 1.05f, 0.6f, 0.975f, 0.88f, 1.008f, 1.2f, 1),
		// of the hat to its heavy side, only on the way back: it does not swing in one plane
		lean = new Curve(0, 0, 0.1f, 0, 0.3f, 3.5f, 0.6f, -2.2f, 0.9f, 0.6f, 1.2f, 0),
		// negative opens the rim
		rim = new Curve(0, 0, 0.03f, 5, 0.08f, -6, 0.1f, -10, 0.13f, -9, 0.3f, 6, 0.5f, -4, 0.72f, 2, 0.95f, -0.8f, 1.13f, 0),
		swell = new Curve(0, 1, 0.036f, 0.86f, 0.08f, 1.3f, 0.12f, 1.3f, 0.32f, 0.94f, 0.55f, 1.03f, 0.85f, 1, 1.2f, 1),
		flash = new Curve(0, 0, 0.055f, 0, 0.078f, 1, 0.13f, 1, 0.2f, 0.75f, 0.33f, 0.95f, 0.6f, 0),
		knock = new Curve(0, 0, 0.07f, 0, 0.15f, 1, 0.3f, -0.7f, 0.46f, 0.45f, 0.63f, -0.26f, 0.8f, 0.12f, 0.96f, -0.04f, 1.1f, 0),
		// the two in front are pressed down under the hat and spring up again
		press = new Curve(0, 1, 0.045f, 1, 0.082f, 0.74f, 0.14f, 0.74f, 0.27f, 1.12f, 0.42f, 0.95f, 0.58f, 1.03f, 0.75f, 1);

	static readonly string[] skirts = { "skirt0", "skirt1", "skirt2", "skirt3", "skirt4" },
		warts = { "wart0", "wart1", "wart2", "wart3", "wart4", "wart5", "wart6", "wart7", "wart8", "wart9", "wart10" },
		spores = { "spore0", "spore1", "spore2", "spore3", "spore4", "spore5", "spore6", "spore7", "spore8", "spore9" };
	/// Seconds that each piece of the rim comes after the cap, once the blow has landed.
	static readonly float[] late = { 0, 0.03f, 0.055f, 0.07f, 0.02f };
	/// Of each ball of spores: when it leaves (those in front are caught under the hat until it lifts), how far out and how high it flies,
	/// how low it starts, and how long it lasts.
	static readonly float[] start = { 0.2f, 0.17f, 0.095f, 0.068f, 0.072f, 0.066f, 0.074f, 0.07f, 0.1f, 0.18f },
		far = { 7, 9.5f, 9, 11, 8.5f, 10, 11, 8, 10.5f, 9 }, high = { 2, 4.5f, 4, 2.5f, 5, 3, 4, 5.5f, 3, 5 },
		low = { 5.5f, 3.5f, 2.5f, 1.5f, 0.5f, 0, 0.5f, 1, 2.5f, 3.5f }, lives = { 0.44f, 0.48f, 0.52f, 0.6f, 0.53f, 0.58f, 0.52f, 0.56f, 0.57f, 0.45f };

	/// The same moment, but after the blow this much later, without a jump.
	static float After(float t, float late) => t <= 0.12f ? t : t - late * Math.Min(1, (t - 0.12f) / 0.15f);

	public override void Pose(Poser p, float t) {
		p["stem"].Turn(0, stem.At(t)); p["neck"].Turn(0, neck.At(t));
		ref var hat = ref p["cap"];
		hat.Turn(0, cap.At(t), lean.At(t)); hat.Y += rise.At(t); hat.Squash(tall.At(t));
		p["ring"].Turn(0, neck.At(After(t, 0.05f)) * 0.5f);
		for (int i = 0; i < skirts.Length; i++) p[skirts[i]].Pitch += rim.At(After(t, late[i]));
		for (int i = 0; i < warts.Length; i++) p[warts[i]].Size(swell.At(After(t, i * 5 % 11 * 0.006f)));
		p["glow"].Show = Math.Max(p["glow"].Show, flash.At(t));

		// the young ones: pushed away from the falling hat, each in its own time
		Young(p, "youngR", "capR", t, 0.015f, 9, -14); Young(p, "youngL", "capL", t, 0, 11, 15); Young(p, "youngB", "capB", t, 0.04f, -12, -7);
		p["youngR"].Squash(press.At(After(t, 0.03f))); p["youngL"].Squash(press.At(t));

		for (int i = 0; i < spores.Length; i++) {
			float u = (t - start[i]) / lives[i];
			if (u <= 0 || u >= 1) continue;
			float left = 1 - u;
			ref var b = ref p[spores[i]];
			b.Show = Math.Min(1, u * 25) * (u < 0.35f ? 1 : 1 - (u - 0.35f) * (u - 0.35f) / 0.4225f);
			b.Z += far[i] * (1 - left * left * left * left);
			b.Y += high[i] * 4 * u * left - 3 * u * u - low[i];
			b.Turn(0, u * 160, (i % 2 == 0 ? 90 : -90) * u);
		}
	}

	static void Young(Poser p, string foot, string hat, float t, float late, float pitch, float roll) {
		float k = knock.At(After(t, late)), h = knock.At(After(t, late + 0.04f));
		p[foot].Turn(0, pitch * k, roll * k); p[hat].Turn(0, pitch * 0.8f * h, roll * 0.8f * h);
	}
}
}
