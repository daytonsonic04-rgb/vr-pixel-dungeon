// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original: the eye rolls from the ceiling down to straight ahead, stares, rolls up; then to its one side and back; then to the other and back.
/// Here the rest pose looks straight ahead. An old, huge, wakeful eye: it breathes in its nest, the roots creep, the nerve pulses, and the look wanders:
/// it glides up to the ceiling and hangs there; drops in one dart to the viewer and stares, the pupil a narrow point, the tongues of muscle clenched;
/// rolls up and over to -x, where it searches with two tiny darts; back over the top and at once on to +x, where it lingers, creeps a little further,
/// and comes slowly home. Darts take a tenth of a second, holds are long. The whole eye leans after the gaze, a little late; the tongues on the far side
/// are drawn out, those on the near side go slack; the roots on the side it looks to rise and feel about.
sealed class YogIdle : Motion {
	public YogIdle() { Length = 5; Frames = new[] { 0, 1, 2, 2, 1, 0, 3, 4, 4, 3, 0, 5, 6, 6, 5 }; Fps = 10; }

	// where it looks, from the rest pose: to +x, and up (degrees)
	static readonly Curve aside = new Curve(0, 0, 2.05f, 0, 2.16f, -12, 2.28f, -31.5f, 2.38f, -29.5f, 2.62f, -29.5f, 2.68f, -24.5f, 2.86f, -24.5f, 2.92f, -30, 3.1f, -30,
		3.24f, -14, 3.38f, 0, 3.46f, 0, 3.55f, 14, 3.64f, 30, 3.73f, 27, 4.0f, 27, 4.3f, 30, 4.48f, 30, 4.68f, 14, 4.88f, 0, 5, 0);
	static readonly Curve above = new Curve(0, 0, 0.1f, 0, 0.42f, 20.5f, 0.6f, 19, 0.96f, 19.5f, 1.09f, -3.5f, 1.2f, -1, 2.02f, -1, 2.16f, 10, 2.28f, 3, 2.62f, 3, 2.68f, 6, 2.86f, 6, 2.92f, 1, 3.1f, 1,
		3.25f, 9, 3.38f, 13, 3.46f, 13, 3.55f, 10, 3.64f, 2, 4.0f, 2, 4.3f, 4, 4.48f, 4, 4.68f, 9, 4.9f, 0, 5, 0);
	// how wide the pupil is; between 0.85 and 1 its edge would flicker in the iris, so it only hurries through there
	static readonly Curve pupil = new Curve(0, 1.04f, 0.5f, 1.09f, 1.0f, 1.09f, 1.14f, 0.54f, 1.28f, 0.64f, 1.95f, 0.6f, 2.2f, 1.06f, 2.62f, 1.06f, 2.72f, 0.76f, 3.05f, 0.8f, 3.3f, 1.08f, 3.6f, 1.06f, 3.74f, 0.74f,
		4.4f, 0.8f, 4.7f, 1.04f, 5, 1.04f);
	static readonly Curve clench = new Curve(0, 0, 0.98f, 0, 1.14f, 1, 1.35f, 0.75f, 1.95f, 0.85f, 2.25f, 0, 5, 0);

	float Back(float t, float late) { t -= late; return t < 0 ? t + Length : t; }
	/// The same, later and softer.
	float Late(Curve c, float t, float late) => (c.At(Back(t, late - 0.06f)) + c.At(Back(t, late)) * 2 + c.At(Back(t, late + 0.06f)) + c.At(Back(t, late + 0.12f))) / 5;
	/// 0..1, long low and shortly high.
	static float Pulse(float w) { w = (w + 1) / 2; return w * w; }

	public override void Pose(Poser p, float t) {
		float yaw = aside.At(t), up = above.At(t), yawLate = Late(aside, t, 0.12f), upLate = Late(above, t, 0.12f), hold = clench.At(t), holdLate = Late(clench, t, 0.1f);

		p["gaze"].Turn(yaw, -up);
		YogBody.Pupil(p, pupil.At(t) + Wave.Of(t, Length, 9) * 0.015f);

		// breath, twice per round: the swelling climbs the nerve, then fills the eye; the nest gives way a little later
		float breath = Wave.Of(t, Length, 2, -0.1f), sink = Wave.Of(t, Length, 2, -0.24f);
		float low = Pulse(Wave.Of(t, Length, 2, 0.16f)), high = Pulse(Wave.Of(t, Length, 2, 0.03f));
		p["nerve2"].Size(1 + 0.2f * low, 1, 1 + 0.2f * low);
		p["nerve1"].Size(1 + 0.2f * high, 1, 1 + 0.2f * high);
		ref var eye = ref p["eye"];
		eye.Size(1 + 0.018f * breath - 0.02f * holdLate, 1 + 0.03f * breath + 0.01f * holdLate, 1 + 0.018f * breath + 0.02f * holdLate);
		eye.Move(0, 0.2f + 0.2f * breath, 0.4f * holdLate);
		eye.Turn(yawLate * 0.2f, -upLate * 0.3f + holdLate * 3, yawLate * 0.14f);
		p["nest"].Size(1 - 0.02f * sink, 1 + 0.06f * sink, 1 - 0.02f * sink);

		for (int i = 0; i < YogBody.Grips.Length; i++) {
			int a = (i < 3 ? i : i + 1) * 60;
			float near = Sculptor.Sin(a) * yawLate / 30 + Sculptor.Cos(a) * upLate / 20; // 1: it looks to this tongue, -1: away
			float work = Wave.Of(t, Length, 2 + i % 2, i * 0.37f);
			ref var g = ref p[YogBody.Grips[i]];
			g.Size(1, 1, 1 + (near < 0 ? -0.42f : -0.12f) * near + 0.14f * holdLate + 0.03f * work);
			g.Pitch += -9 * Math.Max(0, near) + 2.5f * holdLate - 1.5f - 1.5f * work;
		}

		for (int i = 0; i < YogBody.Root.Length; i++) {
			float round = i * 40, shift = i * 0.381f; int n = i % 3 == 1 ? 2 : 1; // no two neighbours in step
			float feel = Math.Max(0, Sculptor.Sin(round) * yawLate / 30) + Math.Max(0, Sculptor.Cos(round)) * holdLate * 0.8f;
			Link(p, YogBody.Root[i], t, n, shift, 6, 3.5f + 2 * feel);
			Link(p, YogBody.RootB[i], t, n, shift - 0.12f, 9, 5 + 4 * feel);
			if (YogBody.RootC[i] != null) Link(p, YogBody.RootC[i], t, n, shift - 0.24f, 13, 8 + 8 * feel);
		}
	}
	/// It lifts while it sweeps one way and lies down for the way back: creeping.
	void Link(Poser p, string name, float t, int n, float shift, float sweep, float lift) =>
		p[name].Turn(Wave.Of(t, Length, n, shift) * sweep, -lift * (1 + Wave.Of(t, Length, n, shift + 0.25f)));
}
}
