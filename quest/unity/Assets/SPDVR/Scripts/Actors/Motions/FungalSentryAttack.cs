// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Next to it. The original shows its one picture for 0.04 s and the blow has landed (and poisons). Here the whole cap is a club:
/// 0 to 0.04 s: the crooked stem coils back and down, the heavy cap tips back and flattens, the lips clench.
/// 0.04 to 0.08 s: the force runs up through lower stem, upper stem and cap, which is swung forward and down on the target, muzzle first.
/// At the hit it is furthest forward; then it flattens on what it struck and sticks for a moment. Dust flies out of the gills, the warts
/// bulge late, the brim flares, the roots behind are pulled up a little.
/// 0.11 to 0.45 s: it peels off, lower stem first and the cap dragging behind, and springs back past upright, the crown shooting up.
/// Then the cap nods twice more on its stem, less each time, every part later than the one below it, and is at rest at 0.95 s.
sealed class FungalSentryAttack : Motion {
	public FungalSentryAttack() { Length = 0.95f; Hit = 0.08f; Frames = new[] { 0 }; Fps = 24; }

	static readonly Curve
		// the bow, from the ground up
		low = new Curve(0, 0, 0.034f, -3.5f, 0.08f, 10, 0.11f, 9.5f, 0.3f, -4, 0.46f, 2.4f, 0.63f, -1.1f, 0.8f, 0),
		mid = new Curve(0, 0, 0.037f, -3.5f, 0.08f, 10.5f, 0.115f, 10.5f, 0.34f, -4.5f, 0.51f, 3, 0.69f, -1.5f, 0.87f, 0),
		top = new Curve(0, 0, 0.04f, -4, 0.08f, 12.5f, 0.125f, 13.5f, 0.39f, -6.5f, 0.57f, 4.5f, 0.75f, -2, 0.95f, 0),
		// a little to the side on the way back, so that it goes round instead of to and fro
		sway = new Curve(0, 0, 0.08f, 0, 0.24f, 3.5f, 0.45f, -2.5f, 0.66f, 1.2f, 0.95f, 0),
		reach = new Curve(0, 0, 0.036f, -0.3f, 0.08f, 0.7f, 0.12f, 0.2f, 0.36f, 0.3f, 0.55f, -0.1f, 0.8f, 0),
		capTall = new Curve(0, 1, 0.036f, 0.92f, 0.07f, 1.05f, 0.095f, 0.85f, 0.12f, 0.86f, 0.32f, 1.07f, 0.48f, 0.96f, 0.66f, 1.02f, 0.9f, 1),
		crown = new Curve(0, 0, 0.1f, 0, 0.36f, 0.07f, 0.54f, -0.015f, 0.74f, 0.015f, 0.95f, 0),
		brimWide = new Curve(0, 0, 0.05f, -0.02f, 0.1f, 0.09f, 0.28f, 0.02f, 0.42f, 0.05f, 0.62f, -0.01f, 0.95f, 0),
		brimLag = new Curve(0, 0, 0.06f, -3, 0.12f, 3, 0.28f, 3, 0.44f, -2.5f, 0.62f, 1.5f, 0.95f, 0),
		lips = new Curve(0, 1, 0.036f, 0.84f, 0.08f, 0.94f, 0.14f, 1.2f, 0.34f, 1.05f, 0.5f, 0.95f, 0.8f, 1),
		muzzle = new Curve(0, 0, 0.036f, -0.8f, 0.075f, 1.2f, 0.1f, -0.9f, 0.3f, 0.5f, 0.5f, -0.2f, 0.8f, 0),
		wart = new Curve(0, 0, 0.06f, -0.05f, 0.14f, 0.24f, 0.28f, -0.08f, 0.44f, 0.1f, 0.62f, -0.03f, 0.8f, 0),
		lift = new Curve(0, 0, 0.05f, 0, 0.09f, 1, 0.14f, 0.9f, 0.27f, -0.15f, 0.36f, 0),
		// the dust
		there = new Curve(0, 0, 0.068f, 0, 0.09f, 1.1f, 0.16f, 1.4f, 0.45f, 0),
		fly = new Curve(0.068f, 0, 0.15f, 3.6f, 0.45f, 5.6f);
	static readonly string[] warts = { "wart0", "wart1", "wart2", "wart3", "wart4", "wart5", "wart6", "wart7", "wart8" },
		clouds = { "cloud0", "cloud1", "cloud2", "cloud3" };
	static readonly float[] late = { 0, 0.012f, 0.02f, 0.03f, 0.036f, 0.026f, 0.05f, 0.056f, 0.046f };

	public override void Pose(Poser p, float t) {
		float side = p.Seed < 0.5f ? 1 : -1, s = sway.At(t) * side;
		p["stem"].Turn(0, low.At(t), s * 0.4f);
		p["stem2"].Turn(0, mid.At(t), s * 0.6f);
		p["cap"].Turn(s * 0.8f, top.At(t), sway.At(t - 0.05f) * side); p["cap"].Y += reach.At(t); p["cap"].Squash(capTall.At(t));
		p["crown"].Size(1 + crown.At(t) * 0.3f, 1 + crown.At(t), 1 + crown.At(t) * 0.3f);
		float w = 1 + brimWide.At(t); p["brim"].Size(w, 1, w); p["brim"].Pitch += brimLag.At(t);
		float l = lips.At(t); p["lips"].Size(l, l, 1); p["muzzle"].Z += muzzle.At(t);
		for (int i = 0; i < warts.Length; i++) { float b = wart.At(t - late[i]); p[warts[i]].Size(1 + b * 0.6f, 1 + b * 0.6f, 1 + b); }
		for (int i = 0; i < clouds.Length; i++) {
			float c = t - i * 0.008f, f = fly.At(c);
			ref var j = ref p[clouds[i]]; j.Show = there.At(c) * (1 - i % 2 * 0.2f); j.Turn(0, f * 40, (i % 2 * 2 - 1) * f * 25); j.Move((i % 2 * 2 - 1) * f * 0.25f, -f * (0.3f + f * 0.07f), f);
		}
		float r = lift.At(t);
		p["root2"].Pitch -= 8 * r; p["root1"].Pitch -= 7 * lift.At(t - 0.01f); p["root3"].Pitch -= 6 * lift.At(t - 0.02f);
	}
}
}
