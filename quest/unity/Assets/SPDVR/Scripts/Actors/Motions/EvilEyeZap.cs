// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 4 3 at 8 fps, after 0.25 s the death ray leaves the middle of the eye (the game draws it up to the target).
/// Here: it comes out of the charge, so the iris burns and the eye swells at once. 0-0.13 s: the ball draws back and crouches, the last sparks are sucked
/// into the pupil, the lids narrow to take aim, the tentacles curl in. 0.13-0.25 s: it thrusts forward, the lids are torn open, the eye bulges white-hot.
/// 0.25 s: the ray bursts out of the pupil and trembles; its recoil throws the ball back and tips it up, while the eye stays on the target and the tentacles
/// fly forward past it, tips last. By 0.6 s the fire is out: the ball sinks, the lid droops, tired; it blinks, rises and settles. The teeth stay clenched.
sealed class EvilEyeZap : Motion {
	public EvilEyeZap() { Length = 1.1f; Hit = 0.25f; Frames = new[] { 4, 3 }; Fps = 8; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.13f, -3.4f, 0.25f, 3.4f, 0.37f, -5, 0.44f, -4.5f, 0.68f, 0.8f, 0.88f, -0.3f, 1.06f, 0),
		up = new Curve(0, 0, 0.12f, -0.8f, 0.24f, 0.2f, 0.38f, 1.3f, 0.64f, -1.8f, 0.74f, -1.6f, 0.93f, 0.4f, 1.07f, 0),
		bow = new Curve(0, 0, 0.13f, -7, 0.25f, 9, 0.37f, -20, 0.45f, -15, 0.65f, 9, 0.86f, -2.5f, 1.06f, 0),
		tall = new Curve(0, 1, 0.12f, 0.9f, 0.22f, 1.05f, 0.25f, 1.03f, 0.31f, 0.92f, 0.44f, 1.02f, 0.64f, 0.95f, 0.88f, 1.02f, 1.05f, 1),
		swell = new Curve(0, 1, 0.05f, 1.17f, 0.13f, 1.08f, 0.24f, 1.3f, 0.41f, 1.25f, 0.6f, 0.95f, 0.85f, 1),
		burn = new Curve(0, 0, 0.05f, 1, 0.13f, 0.72f, 0.24f, 1.15f, 0.42f, 1.05f, 0.58f, 0),
		white = new Curve(0.14f, 0, 0.23f, 0.95f, 0.27f, 1.2f, 0.33f, 0.85f, 0.42f, 0.75f, 0.5f, 0),
		lidUp = new Curve(0, 0, 0.04f, -8, 0.13f, 24, 0.15f, 23, 0.23f, -26, 0.41f, -22, 0.6f, 30, 0.7f, 33, 0.76f, 75, 0.79f, 75, 0.9f, 6, 1.05f, 0),
		lidLow = new Curve(0, 0, 0.04f, 5, 0.13f, -15, 0.15f, -14, 0.23f, 16, 0.41f, 14, 0.6f, -6, 0.7f, -7, 0.76f, -30, 0.79f, -30, 0.9f, -2, 1.05f, 0),
		drag = new Curve(0, 0, 0.11f, 10, 0.24f, -26, 0.37f, 46, 0.45f, 40, 0.64f, -14, 0.82f, 5, 0.96f, 0),
		curl = new Curve(0, 0, 0.13f, 32, 0.24f, 4, 0.37f, -24, 0.46f, -16, 0.66f, 12, 0.84f, -4, 0.98f, 0),
		stretch = new Curve(0, 1, 0.13f, 0.93f, 0.25f, 1.02f, 0.37f, 1.1f, 0.6f, 1, 0.9f, 1),
		suck = new Curve(0, 1.5f, 0.04f, 1.35f, 0.16f, 0.2f), there = new Curve(0, 0, 0.035f, 1, 0.13f, 1, 0.17f, 0),
		rayLong = new Curve(0.24f, 0.05f, 0.28f, 1), rayWide = new Curve(0.24f, 0.5f, 0.275f, 1.15f, 0.41f, 1, 0.5f, 0.02f),
		shake = new Curve(0.05f, 0, 0.13f, 0.35f, 0.24f, 0.4f, 0.28f, 1, 0.41f, 0.7f, 0.5f, 0);

	public override void Pose(Poser p, float t) {
		float s = shake.At(t), sx = Wave.Free(t, 21) * s, sy = Wave.Free(t, 27, 0.3f) * s, tip = bow.At(t);
		ref var b = ref p["ball"];
		b.Move(sx * 0.35f, up.At(t) + sy * 0.3f, ahead.At(t)); b.Turn(0, tip, sx * 2); b.Squash(tall.At(t));
		p["jaw"].Pitch -= 4 * System.Math.Min(1, System.Math.Min(t / 0.1f, (Length - t) / 0.3f));

		float e = swell.At(t);
		ref var eye = ref p["eye"]; eye.Size(e); eye.Pitch -= tip; // whatever the ball does, the eye stays on the target
		ref var u = ref p["lidUp"]; u.Size(e); u.Pitch += lidUp.At(t) - tip * 0.5f;
		ref var l = ref p["lidLow"]; l.Size(e); l.Pitch += lidLow.At(t) - tip * 0.5f;
		float fire = burn.At(t);
		if (fire > 0.01f) { ref var z = ref p["blaze"]; z.Show = fire * (1 + sy * 0.06f); z.Z += 0.3f - 0.5f * System.Math.Max(0, lidUp.At(t) / 24); } // behind the narrowed lids
		float hot = white.At(t);
		if (hot > 0.01f) { ref var z = ref p["flash"]; z.Show = hot * (1 + sx * 0.12f); z.Z += 0.05f; }
		float k0 = there.At(t);
		if (k0 > 0.01f) { ref var m = ref p["sparks"]; m.Show = k0; m.Size(suck.At(t)); m.Roll += t * 900; }
		if (t > 0.24f && t < 0.5f) {
			float w = rayWide.At(t) * (1 + Wave.Free(t, 30) * 0.16f);
			ref var r = ref p["ray"]; r.Show = 1; r.Size(w, w, rayLong.At(t) / e);
		}

		float on = System.Math.Max(0, System.Math.Min(1, System.Math.Min(t / 0.08f, (Length - t) / 0.2f))); // just what Calm takes away from the idle's waving
		EyeTentacles.Wave(p, (1 - Calm) * on * on * (3 - 2 * on));
		for (int i = 0; i < EyeTentacles.Count; i++) for (int k = 0; k < 3; k++) {
			string name = EyeTentacles.Link(i, k); if (name == null) continue;
			float late = t - k * 0.03f - i * 5 % 7 * 0.005f, z = drag.At(late) * (0.85f + i * 3 % 5 * 0.07f);
			ref var r = ref p.Rig.Bones[p.Rig.Find(name)].Rest;
			ref var j = ref p[name];
			j.Turn(r.G * z + sx * 3, -r.H * z - curl.At(late) + sy * 3); j.Size(1, 1, stretch.At(late));
		}
	}
}
}
