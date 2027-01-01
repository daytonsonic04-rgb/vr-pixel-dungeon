// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 4 3 at 8 fps, the blow lands after 0.25 s: the eye flares up, without a ray; only against what stands next to it.
/// Here a lunge and a bite. 0-0.12 s: the ball sinks back and tips its face up, the lids narrow to a scowl, the jaw drops, the tentacles curl in and are left behind in front.
/// 0.12-0.25 s: it shoots forward in an arc and bows into the target, the eye bulges out of its torn-open lids, all tentacles stream behind.
/// 0.25 s, furthest forward: the jaw snaps shut, the ball squashes and shakes its prey, then tears itself off with the face
/// jerked up and snaps once more, as if it swallowed. It drifts back past its place and settles, the tentacles whip
/// forward past it, root first and tips last, and swing out; the eye shrinks back and blinks.
/// No ray and no blazing iris, so that nobody takes it for the shot.
sealed class EvilEyeAttack : Motion {
	public EvilEyeAttack() { Length = 0.95f; Hit = 0.25f; Frames = new[] { 4, 3 }; Fps = 8; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.12f, -3.6f, 0.25f, 9, 0.29f, 8.7f, 0.35f, 7.4f, 0.52f, 1.6f, 0.71f, -2, 0.95f, 0),
		up = new Curve(0, 0, 0.1f, -1.2f, 0.18f, 1.8f, 0.25f, -0.3f, 0.31f, -1, 0.48f, 1.8f, 0.73f, -0.7f, 0.95f, 0),
		bow = new Curve(0, 0, 0.12f, -26, 0.19f, -15, 0.25f, 15, 0.31f, 14, 0.48f, -15, 0.71f, 6, 0.95f, 0), // the upper teeth come down last
		shake = new Curve(0, 0, 0.24f, 0, 0.28f, 15, 0.335f, -15, 0.395f, 11, 0.46f, -7, 0.54f, 4, 0.65f, 0),
		tall = new Curve(0, 1, 0.1f, 0.95f, 0.19f, 1.07f, 0.25f, 0.96f, 0.28f, 0.88f, 0.36f, 1.05f, 0.47f, 0.98f, 0.6f, 1),
		jaw = new Curve(0, 0, 0.12f, 27, 0.2f, 32, 0.25f, -6, 0.37f, -6, 0.45f, 17, 0.5f, -6, 0.56f, -5, 0.68f, 3, 0.85f, 0),
		swell = new Curve(0, 1, 0.1f, 0.96f, 0.21f, 1.22f, 0.34f, 1.19f, 0.64f, 0.97f, 0.85f, 1),
		lidUp = new Curve(0, 0, 0.1f, 26, 0.13f, 25, 0.2f, -22, 0.34f, -18, 0.54f, 2, 0.63f, 4, 0.69f, 75, 0.72f, 75, 0.85f, 0),
		lidLow = new Curve(0, 0, 0.1f, -14, 0.13f, -13, 0.2f, 14, 0.34f, 12, 0.54f, 0, 0.63f, -2, 0.69f, -30, 0.72f, -30, 0.85f, 0),
		drag = new Curve(0, 0, 0.1f, 20, 0.2f, -46, 0.31f, -43, 0.48f, 42, 0.63f, -20, 0.75f, 9, 0.85f, 0),
		curl = new Curve(0, 0, 0.1f, 18, 0.2f, -20, 0.32f, -12, 0.5f, -12, 0.64f, 10, 0.85f, 0);

	public override void Pose(Poser p, float t) {
		ref var b = ref p["ball"];
		float s = shake.At(t);
		b.Move(s * 0.08f, up.At(t), ahead.At(t)); b.Turn(s * 0.8f, bow.At(t), s); b.Squash(tall.At(t));
		p["jaw"].Pitch += jaw.At(t);
		float e = swell.At(t);
		p["eye"].Size(e); p["lidUp"].Size(e); p["lidLow"].Size(e);
		p["eye"].Pitch -= bow.At(t) * 0.45f; // keeps staring at its prey
		p["lidUp"].Pitch += lidUp.At(t); p["lidLow"].Pitch += lidLow.At(t);

		float on = System.Math.Max(0, System.Math.Min(1, System.Math.Min(t / 0.08f, (Length - t) / 0.2f))); // just what Calm takes away from the idle's waving
		EyeTentacles.Wave(p, (1 - Calm) * on * on * (3 - 2 * on));
		for (int i = 0; i < EyeTentacles.Count; i++) for (int k = 0; k < 3; k++) {
			string name = EyeTentacles.Link(i, k); if (name == null) continue;
			float late = t - k * 0.035f - i * 5 % 7 * 0.005f, z = drag.At(late) * (0.9f + i * 3 % 5 * 0.06f);
			ref var r = ref p.Rig.Bones[p.Rig.Find(name)].Rest;
			p[name].Turn(r.G * z + s * 0.5f, -r.H * z - curl.At(late));
		}
	}
}
}
