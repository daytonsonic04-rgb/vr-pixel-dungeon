// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A living heart in a nest of roots. The original is one still picture with a puff of toxic gas rising every 0.7 s: so the body beats, slow and sickly,
/// twice in every loop, 1.4 s apart (each beat with every second puff): lub, it squeezes tall and narrow, dub, it swells round and wide, then sinks back
/// with a small after-swing. The first beat is the strong one; the second comes lopsided and sags longer. The roots that hold it give way and grip again,
/// late, one after the other round the ball, their tips last; the nest gives a little, and the push runs on into the floor roots, which lift in turn.
/// Those creep and the raised tips feel about, each in its own time. Its own small act, once a loop, between the beats: the roots tighten for a moment,
/// wring and press the heart narrow, the raised tips flinch inwards, and it shudders as in a cramp. Nothing leaves its place and it never turns to anybody.
sealed class RotHeartIdle : Motion {
	public RotHeartIdle() { Length = 2.8f; Frames = new[] { 0 }; Fps = 1; }

	// all of these are 0 at both ends, so they may be read late (see Late) and the loop still closes
	static readonly Curve wide = new Curve(0, 0, 0.16f, -0.065f, 0.33f, 0.11f, 0.42f, 0.1f, 0.84f, -0.018f, 1.02f, 0,
		1.13f, -0.06f, 1.34f, -0.05f, 1.46f, 0.01f, 1.57f, -0.04f, 1.77f, 0.075f, 1.88f, 0.07f, 2.42f, -0.014f, 2.8f, 0);
	static readonly Curve tall = new Curve(0, 0, 0.16f, 0.075f, 0.35f, -0.03f, 0.44f, -0.025f, 0.86f, 0.018f, 1.02f, 0,
		1.13f, 0.05f, 1.34f, 0.04f, 1.46f, -0.01f, 1.57f, 0.045f, 1.78f, -0.055f, 1.92f, -0.05f, 2.42f, 0.01f, 2.8f, 0);
	/// How far the dub pushes outwards, and what follows it: 0..1.
	static readonly Curve push = new Curve(0, 0, 0.16f, -0.2f, 0.36f, 1, 0.46f, 0.9f, 0.9f, -0.12f, 1.1f, 0, 1.44f, 0, 1.56f, -0.15f, 1.8f, 0.8f, 1.92f, 0.7f, 2.45f, -0.08f, 2.8f, 0);
	/// The cramp: 0..1.
	static readonly Curve cramp = new Curve(0, 0, 0.96f, 0, 1.12f, 1, 1.32f, 0.9f, 1.5f, 0, 2.8f, 0);
	static readonly Curve lopsided = new Curve(0, 0, 1.5f, 0, 1.78f, 1, 1.95f, 0.8f, 2.5f, -0.15f, 2.8f, 0);

	static readonly string[] grips = { "grip0", "grip1", "grip2", "grip3", "grip4" }, tips = { "gripTip0", "gripTip1", "gripTip2", "gripTip3", "gripTip4" },
		roots = { "root0", "root1", "root2", "root3", "root4", "root5", "root6", "root7" }, curls = { "curl1", "curl3", "curl5", "curl7" };
	static readonly float[] give = { 7, 8, 6, 8, 7.5f }, sweep = { 7, 10, 6, 9, 8, 10, 7, 9 }, shift = { 0, 0.37f, 0.81f, 0.15f, 0.58f, 0.93f, 0.29f, 0.7f };
	static readonly int[] swings = { 1, 1, 2, 1, 1, 1, 2, 1 };

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float w = wide.At(t), h = tall.At(t), tight = cramp.At(t), skew = lopsided.At(t), shiver = tight * Wave.Of(t, Length, 25);
		ref var heart = ref p["heart"];
		heart.Size(1 + w + shiver * 0.012f, 1 + h, 1 + Late(wide, t, 0.03f) - shiver * 0.012f);
		heart.Turn(shiver * 3, 0, skew * 4 + shiver * 2.2f);
		heart.Move(shiver * 0.12f, 0, 0);

		for (int i = 0; i < grips.Length; i++) {
			float d = 0.03f + i * 0.045f, k = give[i], clench = Late(cramp, t, i * 0.02f);
			p[grips[i]].Turn(0, Late(push, t, d) * k - clench * 1.5f, Wave.Of(t, Length, 1, i * 0.37f) * 2.5f + clench * 5);
			p[tips[i]].Turn(0, Late(push, t, d + 0.1f) * k * 1.5f - clench * 2, Wave.Of(t, Length, 1, i * 0.37f - 0.12f) * 5 + clench * 6);
		}

		float n = 1 + Late(push, t, 0.08f) * 0.035f - tight * 0.025f;
		ref var nest = ref p["nest"]; nest.Size(n, 1, n); nest.Turn(tight * 2.5f, 0);

		for (int i = 0; i < roots.Length; i++) {
			float creep = Wave.Of(t, Length, swings[i], shift[i]), lift = 0.5f + 0.5f * Wave.Of(t, Length, swings[i], shift[i] - 0.22f);
			p[roots[i]].Turn(creep * sweep[i], -lift * 5 - Math.Max(0, Late(push, t, 0.12f + (i * 3 % 8) * 0.02f)) * 4);
		}
		for (int i = 0; i < curls.Length; i++) {
			float s = shift[i * 2 + 1];
			p[curls[i]].Turn(0, Wave.Of(t, Length, 1, s - 0.15f) * 17 + Wave.Of(t, Length, 2, s * 2) * 4 + Late(push, t, 0.25f + i * 0.03f) * 6 - Late(cramp, t, 0.05f + i * 0.03f) * 9, Wave.Of(t, Length, 1, s + 0.1f) * 15);
		}
	}
}
}
