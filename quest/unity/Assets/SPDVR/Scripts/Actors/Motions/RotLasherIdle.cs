// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original stands still in one frame: a question mark of a vine, the stem leaning back from its roots, the top bent over, the tip aimed forwards.
/// Here it lurks like a snake before it strikes: the stem sways slowly, each link a little later than the one below, while the bud keeps looking ahead; the S of the stem
/// tightens and eases as if it breathed, the coil with it; roots and their tips creep, each in its own rhythm. Once per loop the bud cocks itself to one side and draws back,
/// parts its jaws a crack, shivering, with the sepals flared, then snaps shut with a small jerk forwards and settles.
sealed class RotLasherIdle : Motion {
	public RotLasherIdle() { Glances = true; Length = 4; Frames = new[] { 0 }; Fps = 1; }

	// The act, each part a little later than the one before: the stem draws back, the head cocks, the sepals flare, the jaws part; all end with the snap at 2.9
	static readonly Curve draw = new Curve(0, 0, 1.3f, 0, 2.1f, 1, 2.75f, 1.1f, 2.98f, -0.95f, 3.3f, 0.25f, 3.65f, 0, 4, 0);
	static readonly Curve cock = new Curve(0, 0, 1.45f, 0, 2.05f, 1.1f, 2.3f, 1, 2.8f, 1, 3.08f, -0.25f, 3.45f, 0.06f, 3.75f, 0, 4, 0);
	static readonly Curve flare = new Curve(0, 0, 1.75f, 0, 2.2f, 1, 2.8f, 1.1f, 2.98f, -0.2f, 3.3f, 0, 4, 0);
	static readonly Curve gape = new Curve(0, 0, 1.85f, 0, 2.3f, 1, 2.8f, 1.05f, 2.9f, 0, 4, 0);

	// the jerk of the snap: the bud pecks down and forwards and nods out
	static readonly Curve peck = new Curve(0, 0, 2.78f, 0, 3, 1, 3.28f, -0.4f, 3.55f, 0.12f, 3.8f, 0, 4, 0);

	static float Sway(float t, float late) => Wave.Of(t, 4, 1, -late);

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 2, 0.1f), d = draw.At(t), c = cock.At(t), f = flare.At(t), g = gape.At(t), k = peck.At(t);

		// ---- the stem. Below it leans back, above it bends over: both more, then both less
		float low = breath * 2 + d * 3.4f, high = breath * 2.8f + d * 4;
		p["stem1"].Turn(Sway(t, 0) * 2.5f, -low * 0.7f, Sway(t, 0) * 4);
		p["stem2"].Turn(Sway(t, 0.05f) * 2.5f, -low, Sway(t, 0.05f) * 5);
		p["stem3"].Turn(Sway(t, 0.11f) * 2.5f, -low + k * 3, Sway(t, 0.11f) * 5);
		p["stem4"].Turn(Sway(t, 0.18f) * 4, high + k * 3, Sway(t, 0.18f) * 3);
		p["stem5"].Turn(Sway(t, 0.25f) * 4 + c * 3, high, 0);
		p["stem6"].Turn(Sway(t, 0.32f) * 3 + c * 4, high * 0.6f, 0);
		// the head takes back what the stem turned, so that it looks ahead
		p["head"].Turn(-Sway(t, 0.17f) * 13 + c * 9, 2.7f * low - 2.6f * high - g * 3 + k * 4, -Sway(t, 0.12f) * 12 + c * 24);

		// ---- the bud
		float shiver = g * Wave.Of(t, Length, 36) * 1.3f, sniff = (1 + Wave.Of(t, Length, 2, -0.1f)) * 0.8f;
		p["jawD"].Turn(0, -sniff - g * 11 - shiver);
		p["jawL"].Turn(0, -sniff - g * 10 + shiver);
		p["jawR"].Turn(0, -sniff - g * 10 - shiver * 0.7f);
		p["tongue"].Size(1, 1, 1 - g * 0.3f); // or it plugs the open mouth
		p["sepals"].Size(1 + f * 0.3f + breath * 0.04f, 1 + f * 0.3f + breath * 0.04f, 1);

		// ---- the strands and the roots
		float loose = 1 - breath * 0.04f - d * 0.04f;
		p["coil"].Size(loose, 1, loose);
		p["coil"].Turn(Wave.Of(t, Length, 1, 0.3f) * 5 + d * 4, 0);
		p["root1"].Turn(Wave.Of(t, Length, 1, 0.15f) * 7, 0);
		p["root2"].Turn(Wave.Of(t, Length, 2, 0.6f) * 4, 0);
		p["root3"].Turn(Wave.Of(t, Length, 1, 0.7f) * 7, 0);
		p["root4"].Turn(Wave.Of(t, Length, 1, 0.4f) * 6, 0);
		p["root5"].Turn(Wave.Of(t, Length, 2, 0.05f) * 4, 0);
		p["tip1"].Turn(Wave.Of(t, Length, 1, 0) * 13, -4 + Wave.Of(t, Length, 2, 0.3f) * 4);
		p["tip3"].Turn(Wave.Of(t, Length, 1, 0.5f) * 13, -4 + Wave.Of(t, Length, 1, 0.1f) * 4);
		p["tip5"].Turn(Wave.Of(t, Length, 2, 0.9f) * 9, -4 + Wave.Of(t, Length, 1, 0.8f) * 4);
	}
}
}
