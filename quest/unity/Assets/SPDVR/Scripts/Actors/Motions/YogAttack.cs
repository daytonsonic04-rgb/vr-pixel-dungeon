// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The death gaze: the original has one still frame (1/12 s) and then a purple-white ray out of the eye, at any distance.
/// Here the eye flinches back and flat, its pupil a point, while the muscles clench and a swelling runs up the nerve; then it bulges forwards, and at the hit
/// a star of light and the ray burst out of the white-hot pupil, level at the target whatever the ball does. The recoil rocks the ball far back,
/// throws the tips of the muscles off it and jerks the roots off the floor, the front ones first, their tips whipping after. The ray's tail runs out along it,
/// the star closes, the glare dies last and leaves a wide, dazed pupil; the eye sways forwards past its rest and settles while the roots drop one by one.
sealed class YogAttack : Motion {
	public YogAttack() { Length = 1.1f; Hit = 1 / 12f; Frames = new[] { 0 }; Fps = 12; }

	static readonly Curve
		lean = new Curve(0, 0, 0.04f, -5, 0.083f, 9, 0.1f, 8, 0.18f, -15, 0.25f, -13, 0.55f, 4, 0.8f, -1.2f, 1.1f, 0),
		ahead = new Curve(0, 0, 0.04f, -0.8f, 0.083f, 1.9f, 0.1f, 1.7f, 0.19f, -1.5f, 0.27f, -1.2f, 0.55f, 0.5f, 0.8f, 0, 1.1f, 0),
		tall = new Curve(0, 1, 0.04f, 0.87f, 0.083f, 1.1f, 0.17f, 0.91f, 0.28f, 1.04f, 0.46f, 0.97f, 0.66f, 1.015f, 0.88f, 1, 1.1f, 1),
		roll = new Curve(0, 0, 0.083f, 0, 0.22f, 3, 0.45f, -2, 0.72f, 0.8f, 1.1f, 0),
		fix = new Curve(0, 0, 0.035f, 1, 0.5f, 1, 1.1f, 0),
		pupil = new Curve(0, 1, 0.04f, 0.45f, 0.06f, 0.5f, 0.083f, 1, 0.3f, 1, 0.43f, 1.22f, 0.6f, 1.2f, 1, 1, 1.1f, 1),
		glare = new Curve(0, 0, 0.045f, 0, 0.078f, 1, 0.28f, 0.95f, 0.42f, 0, 1.1f, 0),
		flash = new Curve(0, 0, 0.055f, 0, 0.083f, 1.1f, 0.13f, 0.8f, 0.22f, 0.65f, 0.38f, 0, 1.1f, 0),
		ray = new Curve(0, 0, 0.06f, 0, 0.083f, 1, 0.22f, 1, 0.36f, 0, 1.1f, 0),
		thick = new Curve(0, 1, 0.083f, 1.25f, 0.13f, 0.95f, 0.24f, 0.75f, 0.4f, 0.25f, 1.1f, 0.25f),
		grip = new Curve(0, 0, 0.04f, 5, 0.075f, 4, 0.17f, -24, 0.25f, -17, 0.42f, 3, 0.58f, -3, 0.8f, 0, 1.1f, 0),
		creep = new Curve(0, 1, 0.04f, 1.12f, 0.17f, 0.95f, 0.42f, 1.06f, 0.8f, 1, 1.1f, 1),
		// each link of a root from its own start on: up, hang, drop, one small bounce
		root = new Curve(0, 0, 0.09f, -20, 0.15f, -18, 0.34f, 0, 0.42f, -4, 0.52f, 0),
		rootB = new Curve(0, 0, 0.04f, 10, 0.13f, -22, 0.2f, -12, 0.36f, 0, 0.45f, -5, 0.56f, 0),
		rootC = new Curve(0, 0, 0.06f, 12, 0.17f, -34, 0.27f, 8, 0.38f, 0, 0.48f, -8, 0.6f, 0),
		sweep = new Curve(0, 0, 0.14f, 1, 0.3f, -0.5f, 0.55f, 0),
		pump = new Curve(0, 1, 0.04f, 1.28f, 0.1f, 0.94f, 0.18f, 1.18f, 0.34f, 0.97f, 0.5f, 1);
	// when each root starts, round from the front over R, the back and L; never two at once
	static readonly float[] start = { 0.045f, 0.06f, 0.095f, 0.14f, 0.19f, 0.215f, 0.16f, 0.11f, 0.075f };

	public override void Pose(Poser p, float t) {
		float shown = ray.At(t), shake = t > Hit ? shown : 0, k = lean.At(t), f = 1 - fix.At(t);
		ref var eye = ref p["eye"];
		eye.Turn(0, k + Wave.Flicker(t, 11, 0.3f) * shake * 0.7f, roll.At(t) + Wave.Flicker(t, 9, 0.7f) * shake * 0.8f);
		eye.Z += ahead.At(t); eye.Squash(tall.At(t));
		// the look stays on the target: the iris rolls against the ball
		ref var gaze = ref p["gaze"];
		gaze.Yaw *= f; gaze.Pitch = gaze.Pitch * f - k * 0.9f;
		float wide = pupil.At(t); YogBody.Pupil(p, wide);
		if (wide > 1) p["glint"].Move((wide - 1) * 1.5f, 0, System.Math.Min(0.75f, (wide - 1) * 4)); // stays on top of the grown pupil
		p["glare"].Show = glare.At(t) * (1 + Wave.Flicker(t, 14, 0.1f) * 0.08f);
		p["flash"].Show = flash.At(t) * (1 + Wave.Flicker(t, 12, 0.5f) * shake * 0.15f); p["flash"].Roll += t * 100;
		// its far end stays, its tail runs out after it
		ref var beam = ref p["ray"]; float w = thick.At(t) * (1 + Wave.Flicker(t, 16, 0.9f) * shake * 0.2f);
		if (shown > 0.12f) { beam.Show = 1; beam.Size(w, w, shown); if (t > Hit) beam.Z += 11 * (1 - shown); }

		for (int i = 0; i < YogBody.Grips.Length; i++) {
			float at = t - (i * 2 % 5) * 0.009f * (t > Hit ? 1 : 0);
			ref var g = ref p[YogBody.Grips[i]]; g.Pitch += grip.At(at); g.SZ *= creep.At(at);
		}
		float n = pump.At(t), n1 = pump.At(t - 0.035f);
		p["nerve2"].Size(n, 1, n); p["nerve1"].Size(n1, 1, n1);

		for (int i = 0; i < start.Length; i++) {
			float at = t - start[i], side = i % 2 == 0 ? 1 : -1, much = 1 - i % 3 * 0.12f;
			p[YogBody.Root[i]].Turn(sweep.At(at) * side * 5, root.At(at) * much);
			p[YogBody.RootB[i]].Turn(sweep.At(at - 0.03f) * side * 9, rootB.At(at - 0.02f) * much);
			if (YogBody.RootC[i] != null) p[YogBody.RootC[i]].Turn(sweep.At(at - 0.05f) * side * -14, rootC.At(at - 0.03f) * much);
		}
	}
}
}
