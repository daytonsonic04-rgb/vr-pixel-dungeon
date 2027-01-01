// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original stands stock-still: one frame, a giant mushroom rooted in the cave floor. Here it breathes like something huge and old: the cap slowly
/// swells and rises on its stem, then sinks back flatter and wider; the rim opens and droops a little later, piece after piece round the hat. The stem
/// leans lazily round in a circle with the heavy hat lagging behind, the warts throb one after another, the young ones at its foot nod, each in its
/// own rhythm. Once per breath, as the air goes out, it draws itself in and a shiver runs through hat, rim and young ones, while the gills glimmer
/// green underneath; then it is calm again. Foot and roots never move.
sealed class FungalCoreIdle : Motion {
	public FungalCoreIdle() { Length = 5; Frames = new[] { 0 }; Fps = 1; }

	static readonly string[] skirts = { "skirt0", "skirt1", "skirt2", "skirt3", "skirt4" },
		warts = { "wart0", "wart1", "wart2", "wart3", "wart4", "wart5", "wart6", "wart7", "wart8", "wart9", "wart10" };
	/// The wart on each piece of the rim.
	static readonly string[] rimWarts = { "wart2", "wart3", "wart6", "wart8", "wart4" };
	/// When each wart throbs, as a part of the loop: never two neighbours at once.
	static readonly float[] beat = { 0.05f, 0.42f, 0.24f, 0.62f, 0.8f, 0.14f, 0.52f, 0.33f, 0.9f, 0.7f, 0.97f };
	/// -1 breathed out, 1 full; held for a moment at the top.
	static readonly Curve breath = new Curve(0, -1, 2.2f, 0.95f, 2.6f, 1, 5, -1);
	static readonly Curve throb = new Curve(0, 0, 0.45f, 1, 1.3f, 0, 5, 0);
	/// The shiver: how strong; the hat ducks first. The light under the hat comes with it and goes later.
	static readonly Curve shiver = new Curve(0, 0, 3, 0, 3.25f, 1, 3.5f, 0.75f, 4, 0, 5, 0),
		duck = new Curve(0, 0, 2.7f, 0, 3.05f, 1, 3.4f, -0.35f, 3.9f, 0, 5, 0),
		glimmer = new Curve(0, 0, 3, 0, 3.3f, 0.8f, 3.48f, 0.35f, 3.7f, 1, 4.5f, 0, 5, 0);

	float Late(Curve c, float t, float delay) { t -= delay; if (t < 0) t += Length; return c.At(t); }
	float Shake(float t, float delay, float perSecond) => Late(shiver, t, delay) * Wave.Free(t - delay, perSecond);

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), d = duck.At(t);

		// the lean goes round; each part higher up comes later
		p["stem"].Turn(0, Wave.Of(t, Length, 1, 0.25f) * 2.4f, Wave.Of(t, Length) * 2.2f);
		p["neck"].Turn(0, Wave.Of(t, Length, 1, 0.17f) * 1.8f, Wave.Of(t, Length, 1, -0.08f) * 1.4f);
		p["ring"].Turn(0, Wave.Of(t, Length, 1, 0.05f) * 3, Wave.Of(t, Length, 1, -0.2f) * 3);

		ref var cap = ref p["cap"];
		cap.Move(0, 0.35f + b * 0.75f - d * 0.5f, 0);
		cap.Size(1.012f - b * 0.018f, 1.005f + b * 0.05f - d * 0.03f, 1.012f - b * 0.018f);
		cap.Turn(Shake(t, 0, 5.5f) * 2.4f, Wave.Of(t, Length, 1, 0.08f) * 2.2f, Wave.Of(t, Length, 1, -0.17f) * 1.8f + Shake(t, 0.03f, 6) * 1.7f);

		for (int i = 0; i < skirts.Length; i++) {
			float open = Late(breath, t, 0.3f + i * 0.17f) * 5 + Shake(t, 0.05f + i * 0.06f, 5) * 3;
			p[skirts[i]].Turn(0, -open);
			if (open > 0) p[rimWarts[i]].Y += open * 0.16f; // out of the crown, into which the opening rim would press it
		}

		for (int i = 0; i < warts.Length; i++) {
			float w = Late(throb, t, beat[i] * Length);
			ref var j = ref p[warts[i]]; j.Size(1 + w * (i == 1 ? 0.07f : 0.16f)); // wart1 lies so flat that the crown would show through it
			if (i != 1 && i != 5 && i != 10) j.Y += w * 0.3f; // those three are flat underneath: pushed out, they would come off the crown
		}

		// the young ones: the hats nod after the stems
		p["youngR"].Turn(0, Wave.Of(t, Length, 1, 0.3f) * 4 + Shake(t, 0.18f, 5), Wave.Of(t, Length, 2, 0.1f) * 4.5f);
		p["capR"].Turn(0, Wave.Of(t, Length, 1, 0.18f) * 6 + Shake(t, 0.24f, 5) * 4, Wave.Of(t, Length, 2, -0.06f) * 5);
		p["youngL"].Turn(0, Wave.Of(t, Length, 2, 0.6f) * 4.5f, Wave.Of(t, Length, 1, 0.75f) * 5 + Shake(t, 0.28f, 5.5f));
		p["capL"].Turn(0, Wave.Of(t, Length, 2, 0.45f) * 6, Wave.Of(t, Length, 1, 0.62f) * 5 + Shake(t, 0.34f, 5.5f) * 4);
		p["youngB"].Turn(0, Wave.Of(t, Length, 1, 0.9f) * 5, Wave.Of(t, Length, 3, 0.35f) * 3.5f + Shake(t, 0.22f, 5));
		p["capB"].Turn(0, Wave.Of(t, Length, 1, 0.78f) * 6, Wave.Of(t, Length, 3, 0.18f) * 4.5f + Shake(t, 0.28f, 5) * 3);

		// the bars of light come down out of the gills and go back into them
		float g = glimmer.At(t);
		if (g > 0.001f) { ref var glow = ref p["glow"]; glow.Show = 1; glow.Y += (1 - g * 0.85f) * 1.6f; }
	}
}
}
