// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the same three white-hot frames (0.2 s), but from afar, and the shot leaves at once: a bolt of frost.
/// Here: Upright and cold. In a blink it draws up and sucks its splinters in; then it is white, the mouth gapes, all splinters snap round to the front like
/// a crown of ice, and the crystal shoots out of the mouth, turning round itself. A breath of snowflakes blows after it, spreading and sinking. The ball
/// itself hardly recoils. The splinters let go one after the other from front to back, each bristling once before it sinks into its place, while the ring of them clicks back against the spin of the crystal; the icicles
/// were left behind and swing late; the mouth shuts, the white goes out, and with a short hard shiver that rattles all its ice it is at rest.
sealed class ElementalFrostZap : Motion {
	public ElementalFrostZap() { Length = 0.95f; Hit = 0.08f; Calm = 1; Frames = new[] { 32, 33, 34, 28 }; Fps = 15; }

	static readonly string[] splinters = { "splinter1", "splinter2", "splinter3", "splinter4", "splinter5", "splinter6", "splinter7", "splinter8", "splinter9" };
	static readonly string[] icicles = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" };
	static readonly string[] flakes = { "flake1", "flake2", "flake3", "flake4", "flake5", "flake6" }, drips = { "drip1", "drip2", "drip3", "drip4" };
	/// How far each splinter turns to the front.
	static readonly float[] lean = { -12, -42, -60, -58, 0, 58, 60, 42, 12 };
	/// Where each flake of the breath drifts, and when it leaves the mouth.
	static readonly float[] driftX = { 4.8f, -5, 1.5f, -6.6f, 6.8f, -3 }, driftY = { 2.6f, 0.6f, -2.6f, 3.4f, -0.6f, -2.2f }, leaves = { 0.09f, 0.11f, 0.135f, 0.165f, 0.2f, 0.235f };

	static readonly Curve ahead = new Curve(0, 0, 0.04f, -0.8f, 0.08f, 1.4f, 0.12f, 1.3f, 0.24f, -1, 0.5f, -0.7f, 0.64f, 0.35f, 0.76f, -0.12f, 0.88f, 0);
	static readonly Curve up = new Curve(0, 0, 0.045f, 0.9f, 0.1f, 0.6f, 0.32f, 0.9f, 0.6f, -0.6f, 0.76f, 0.2f, 0.9f, 0);
	static readonly Curve bow = new Curve(0, 0, 0.04f, -6, 0.08f, 2, 0.2f, -7, 0.42f, -5, 0.6f, 5, 0.74f, -2, 0.88f, 0);
	static readonly Curve size = new Curve(0, 1, 0.04f, 0.92f, 0.09f, 1.08f, 0.3f, 1.05f, 0.5f, 0.98f, 0.7f, 1);
	static readonly Curve tall = new Curve(0, 1, 0.04f, 1.08f, 0.09f, 0.98f, 0.2f, 1.06f, 0.5f, 0.97f, 0.7f, 1);
	static readonly Curve drive = new Curve(0, 0, 0.032f, -0.92f, 0.04f, -0.92f, 0.085f, 1.06f, 0.13f, 1);
	static readonly Curve sink = new Curve(0, 1, 0.24f, 1, 0.34f, -0.35f, 0.42f, 0.1f, 0.49f, 0);
	static readonly Curve bristle = new Curve(0, 0, 0.14f, 0, 0.22f, 1, 0.33f, -0.4f, 0.43f, 0.1f, 0.49f, 0);
	static readonly Curve white = new Curve(0, 0, 0.035f, 0, 0.055f, 1, 0.44f, 1, 0.5f, 0.86f, 0.52f, 0);
	static readonly Curve maw = new Curve(0, 0, 0.045f, 0, 0.06f, 1, 0.38f, 1, 0.42f, 0);
	static readonly Curve mouth = new Curve(0, 0.3f, 0.045f, 0.3f, 0.08f, 1.4f, 0.24f, 1.2f, 0.4f, 0.3f);
	static readonly Curve lids = new Curve(0, 0, 0.01f, 0, 0.03f, 1, 0.045f, 1, 0.055f, 0, 0.56f, 0, 0.6f, 1, 0.67f, 1, 0.72f, 0);
	static readonly Curve shot = new Curve(0.05f, -4.5f, 0.08f, 0, 0.3f, 8.5f), shotSize = new Curve(0.05f, 0, 0.08f, 0.85f, 0.14f, 1, 0.24f, 0.9f, 0.31f, 0);
	/// The ring of splinters gives way to the spin of the crystal, then clicks back in three ticks.
	static readonly Curve ring = new Curve(0, 0, 0.04f, 9, 0.09f, -18, 0.36f, -16, 0.4f, -9, 0.52f, -9, 0.56f, -3, 0.68f, -3, 0.72f, 2, 0.82f, 0);
	static readonly Curve swing = new Curve(0, 0, 0.06f, -10, 0.14f, 36, 0.29f, -36, 0.45f, 30, 0.6f, -20, 0.73f, 10, 0.83f, -4, 0.91f, 0);
	/// The last of it: a short hard shiver, and it is still.
	static readonly Curve shiver = new Curve(0, 0, 0.62f, 0, 0.7f, 1, 0.78f, 0.7f, 0.92f, 0);
	static readonly Curve snow = new Curve(0, 1, 0.05f, 0, 0.8f, 0, 0.95f, 1);

	public override void Pose(Poser p, float t) {
		float f = size.At(t), sh = shiver.At(t);
		ref var ball = ref p["ball"];
		ball.Move(sh * Wave.Free(t, 15) * 0.35f, up.At(t), ahead.At(t)); ball.Turn(sh * Wave.Free(t, 15, 0.15f) * 4, bow.At(t), sh * Wave.Free(t, 15, 0.35f) * 3); ball.Size(f); ball.Squash(tall.At(t));

		float shut = lids.At(t);
		if (shut > 0) { ref var lid = ref p["lids"]; if (lid.Show < shut) { lid.Show = shut; lid.Y = 0.9f * shut; lid.Z = -0.65f * shut; lid.SX = 0.92f; lid.SY = 0.6f; } }
		p["hot"].Show = white.At(t);
		ref var m = ref p["maw"]; m.Show = maw.At(t); m.Move(0, 0.35f, 0); m.Size(1.1f, mouth.At(t), 1);

		ref var orb = ref p["orb"];
		orb.Show = shotSize.At(t); orb.Move(0, -0.6f, shot.At(t)); orb.Turn(0, 0, Math.Max(0, t - 0.05f) * 1500);

		p["splinters"].Roll += ring.At(t);
		for (int k = 0; k < 9; k++) {
			float late = (4 - Math.Abs(k - 4)) * 0.085f + k % 2 * 0.02f, d = drive.At(t) * sink.At(t - late), b = bristle.At(t - late), pos = Math.Max(0, d), neg = Math.Min(0, d);
			ref var s = ref p[splinters[k]];
			s.Move(0, 0, pos * 0.3f + neg * 0.8f);
			s.Size(1, 1, 1 + pos * 0.45f + neg * 0.4f + b * 0.6f);
			s.Turn(lean[k] * d + sh * Wave.Free(t, 17, k * 0.37f) * 8, (k == 4 ? -50 : 0) * d + sh * Wave.Free(t, 16, k * 0.23f) * 7);
		}
		for (int k = 0; k < 7; k++) {
			float w = swing.At(t - k % 3 * 0.02f);
			p[icicles[k]].Turn(0, w * (0.85f + k % 2 * 0.25f), w * (k % 3 - 1) * 0.25f + sh * Wave.Free(t, 14, k * 0.27f) * 7);
		}

		float old = snow.At(t);
		for (int k = 0; k < 6; k++) {
			ref var s = ref p[flakes[k]];
			float u = (t - leaves[k]) / 0.6f;
			if (u <= 0 || u >= 1) { s.Show *= old; continue; }
			float far = 1 - (1 - u) * (1 - u) * (1 - u);
			s.Show = Math.Min(1, Math.Min(u * 8, (1 - u) * 2.5f)) * (0.8f + k % 3 * 0.15f);
			s.X = driftX[k] * far; s.Y = -2 + driftY[k] * far - u * u * 2.5f; s.Z = 4.5f + far * (10.5f - k * 0.9f);
		}
		for (int k = 0; k < 4; k++) p[drips[k]].Show *= old; // no drop hangs in the air where an icicle was
	}
}
}
