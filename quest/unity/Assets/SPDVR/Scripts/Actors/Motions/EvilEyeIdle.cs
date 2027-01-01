// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 0 1 2 at 8 fps: the ball hangs still in the air and stares, only the tentacles wriggle restlessly.
/// Here: the ball bobs slowly, tips and rolls a little after it, breathes and grinds its teeth; every tentacle waves in its own rhythm without end
/// (EyeTentacles.Wave(p, 1), by p.Time), trails behind the bobbing, and now and then flicks its tip up, one after the other.
/// Once in the loop the eye darts to one side, holds, darts to the other, the ball turning after it with the lids narrowed;
/// then it snaps back to the viewer, blinks once and stares on.
sealed class EvilEyeIdle : Motion {
	public EvilEyeIdle() { Length = 4.5f; Frames = new[] { 0, 1, 2 }; Fps = 8; }

	// the glance: the eye jumps in a few hundredths, the ball comes slowly after it
	static readonly Curve look = new Curve(0, 0, 1.2f, 0, 1.3f, 24, 1.95f, 22, 2.1f, -16, 2.85f, -14, 2.95f, 2, 3.05f, 0, 4.5f, 0);
	static readonly Curve lookUp = new Curve(0, 0, 1.2f, 0, 1.3f, -5, 1.95f, -4, 2.1f, 5, 2.85f, 4, 2.95f, 0, 4.5f, 0);
	static readonly Curve follow = new Curve(0, 0, 1.28f, 0, 1.85f, 11, 2.1f, 10, 2.8f, -9, 2.95f, -8, 3.45f, 2, 3.9f, 0, 4.5f, 0);
	static readonly Curve squint = new Curve(0, 0, 1.2f, 0, 1.4f, 1, 2.8f, 1, 2.95f, 0, 4.5f, 0);
	static readonly Curve blink = new Curve(0, 0, 3.15f, 0, 3.21f, 1, 3.25f, 1, 3.34f, -0.08f, 3.5f, 0, 4.5f, 0);

	/// These are rolled up so tightly at rest that the flick opens them; the others curl up.
	static readonly bool[] coiled = { false, false, true, false, false, true, true, true, true, false, true, true, false };

	public override void Pose(Poser p, float t) {
		float turn = follow.At(t), shut = blink.At(t), narrow = squint.At(t);
		ref var ball = ref p["ball"];
		ball.Move(Wave.Of(t, Length, 1, 0.1f) * 0.3f, Wave.Of(t, Length, 2) * 0.9f, 0);
		ball.Turn(turn, Wave.Of(t, Length, 2, -0.15f) * 3, Wave.Of(t, Length, 1, -0.1f) * 3 - turn * 0.25f);
		float breath = Wave.Of(t, Length, 2, -0.3f) * 0.015f;
		ball.Size(1 + breath, 1 - breath * 0.4f, 1 + breath);

		ref var eye = ref p["eye"];
		eye.Turn(look.At(t), lookUp.At(t));
		eye.Size(1 - shut * 0.22f); eye.Z -= shut * 0.5f + narrow * 0.35f; // drawn in, or its white shows in the corners of the shut lids and the iris through the narrowed ones
		p["lidUp"].Pitch += shut * 72 + narrow * (1 - shut) * 9 + Wave.Of(t, Length, 2, 0.4f) * 1.5f;
		p["lidUp"].Z += narrow * 0.2f;
		p["lidLow"].Pitch -= shut * 38 + narrow * (1 - shut) * 6;
		p["jaw"].Turn(Wave.Of(t, Length, 3, 0.2f) * 1.2f, 2 + Wave.Of(t, Length, 5) * 2 + Wave.Of(t, Length, 2, -0.3f) * 1.5f);

		EyeTentacles.Wave(p, 1);
		for (int k = 0; k < 3; k++) { // they stay behind when the ball rises, sinks and turns, the tips longest
			float late = -0.06f - 0.05f * k;
			EyeTentacles.Lean(p, k, 0, -Wave.Of(t, Length, 2, 0.25f + late) * (3 + 2 * k), 0);
		}
		for (int i = 0; i < EyeTentacles.Count; i++) { // the flick up and out of the original's second frame, each at its own moment
			float f = Wave.Free(p.Time, 0.55f + (i * 4 % 7) * 0.05f, i * 0.381f);
			if (f <= 0) continue;
			f *= f * f * (coiled[i] ? -1 : 1);
			int last = EyeTentacles.Link(i, 2) == null ? 1 : 2;
			p[EyeTentacles.Link(i, last)].Pitch -= f * 32; p[EyeTentacles.Link(i, last - 1)].Pitch -= f * 14;
		}
	}
}
}
