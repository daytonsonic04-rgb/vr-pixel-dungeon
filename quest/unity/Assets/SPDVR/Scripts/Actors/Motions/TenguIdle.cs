// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original: still in a wide, low stance with one hand before the chest and the other out low; every two seconds head, chest and hands sink by a pixel for
/// half a second and rise again, the feet never move. Here: two such breaths in four seconds, the second one deeper.
/// In: the tunic swells and the torso straightens. Out: the whole body sinks into the legs over planted feet, the torso bows, the head counters, so that the
/// mask keeps staring. Meanwhile the weight drifts from one leg to the other, the guard hand draws a slow circle before the chest and the low hand opens
/// outwards and comes back, the wrists late. His own small act: as he rises from the second sink the head snaps aside like a bird's, holds and glides back,
/// while the low hand turns over, ready to draw a star. Hood tip, aprons, knot and sash ends follow late, each in its own time.
/// The loop begins in the middle of the calm, after the second rise.
sealed class TenguIdle : Motion {
	public TenguIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1 }; Fps = 2; }

	// 0 up and full of air, 1 sunk
	static readonly Curve sink = new Curve(0, 0.06f, 0.5f, -0.1f, 1.1f, -0.12f, 1.6f, 0.85f, 1.85f, 0.85f, 2.5f, -0.1f, 2.95f, -0.15f, 3.35f, 1, 3.6f, 1, 4, 0.06f);
	static readonly Curve tilt = new Curve(0, 1, 0.45f, 1.04f, 1.2f, 0, 3.66f, 0, 3.72f, -0.12f, 3.86f, 1.1f, 4, 1);
	static readonly Curve turnOver = new Curve(0, 0.75f, 0.2f, 1, 0.55f, 1, 1.35f, 0, 3.6f, 0, 4, 0.75f);

	public override void Pose(Poser p, float t) {
		float down = sink.At(t), late = sink.At(Loop(t - 0.1f)), later = sink.At(Loop(t - 0.2f)), last = sink.At(Loop(t - 0.32f));
		float side = Wave.Of(t, Length, 1, 0.1f), sideLate = Wave.Of(t, Length, 1, 0.04f);
		float act = tilt.At(t), hand = turnOver.At(t);

		p["body"].Move(side * 0.7f, -1.4f * down, 0);
		p["torso"].Turn(side * 4, -1.5f + 5 * down, side * 1.5f);
		p["chest"].Size(1.05f - 0.05f * down, 1.02f - 0.02f * down, 1.09f - 0.09f * down);
		p["head"].Turn(-side * 4 - act * 6, 1.5f - 5 * late + act * 2, -side * 1.5f + act * 15);

		// the guard hand: a slow circle; the low hand: out and back, a quarter later
		p["armL"].Turn(Wave.Of(t, Length, 1, 0.3f) * 6, Wave.Of(t, Length, 1, 0.55f) * 4 - 2 + late * 2, 1 - late * 2);
		p["foreL"].Turn(0, Wave.Of(t, Length, 1, 0.45f) * 7, 0);
		p["handL"].Turn(0, Wave.Of(t, Length, 1, 0.3f) * 12, 0);
		p["armR"].Turn(0, late * 4, -5 - Wave.Of(t, Length, 1, 0.75f) * 6 - hand * 12);
		p["foreR"].Turn(hand * 30, -hand * 12 + later * 5, 0);
		p["handR"].Turn(hand * 60, Wave.Of(t, Length, 1, 0.5f) * 8 - hand * 15, 0); p["handR"].Move(0, -0.25f, 0);

		p["hoodTip"].Turn(-sideLate * 4 - act * 5, (later - down) * 16);
		p["apronF"].Turn(0, -5 * later, -sideLate * 4);
		p["apronB"].Turn(0, 5 * last, -sideLate * 5);
		p["knot"].Turn(0, (later - down) * 8, -sideLate * 4);
		p["sashR"].Turn(0, 2 + (last - down) * 16, Wave.Of(t, Length, 1, 0.9f) * 8);
		p["sashR2"].Turn(0, 2 + Wave.Of(t, Length, 2, 0.3f) * 9, Wave.Of(t, Length, 1, 0.8f) * 10);
		p["sashL"].Turn(0, 2 + Wave.Of(t, Length, 2, 0.55f) * 8, Wave.Of(t, Length, 1, 0.82f) * 7);
		p["sashL2"].Turn(0, 2 + Wave.Of(t, Length, 2, 0.42f) * 10, Wave.Of(t, Length, 1, 0.7f) * 9);

		// A leg that leans further out would push its shin through the inside of the shoe: the wrapping gets a little shorter from the knee down,
		// and the ankle (half a leg of 3.3 px below the knee) stays where it was.
		float wrap = 0.94f - 0.12f * (down > 0 ? down : 0), ankle = -3.3f * (1 / wrap - 1), thin = 0.5f + wrap * 0.48f;
		p["shinR"].Size(thin, wrap, thin); p["footR"].Move(0, ankle, 0);
		p["shinL"].Size(thin, wrap, thin); p["footL"].Move(0, ankle, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}

	float Loop(float t) => t < 0 ? t + Length : t;
}
}
