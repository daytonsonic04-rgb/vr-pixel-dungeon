// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original stands stock-still and stares for a second and a half, then chews the cud once (3/8 s): the jaw drops to one side, swings over the
/// middle to the other and shuts, with a bit of pink under the nose. 16 frames at 8 fps: 2 s; this loop is two of them.
/// Here: the wool swells and sinks with slow breaths, the trunk shifts its weight over four planted hooves, tuft and tail come late.
/// 0-1.3 s: the blank stare; one slow blink, one flick of the right ear. 1.3-2.3 s: three round chews, down on the left, over the lowest point with
/// the tongue showing, up on the right; the head rocks against the jaw and the ears jiggle after it. 2.3-2.9 s: it forgets to finish, jaw hanging off
/// to one side, tilts its head over a thought and wags its stub of a tail. 2.9-3.7 s: it remembers and chews back the other way round, the left ear
/// dips, and it stares again.
sealed class SheepIdle : Motion {
	public SheepIdle() { Length = 4; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 0 }; Fps = 8; }

	/// Rounds of the jaw; at whole numbers it is shut. It stops just short of the third, and goes back from there.
	static readonly Curve rounds = new Curve(1.25f, 0, 1.5f, 0.5f, 1.68f, 1, 1.86f, 1.5f, 2.04f, 2, 2.2f, 2.5f, 2.38f, 2.84f, 2.88f, 2.84f, 3.1f, 2.5f, 3.28f, 2, 3.46f, 1.5f, 3.72f, 1);
	static readonly Curve blink = new Curve(0.42f, 0, 0.54f, 1, 0.64f, 1, 0.84f, 0);
	static readonly Curve flick = new Curve(0.9f, 0, 0.98f, 1, 1.08f, -0.45f, 1.17f, 0.5f, 1.3f, -0.15f, 1.45f, 0);
	static readonly Curve tilt = new Curve(2.1f, 0, 2.5f, 1.1f, 2.62f, 1, 2.85f, 1, 3.2f, -0.2f, 3.55f, 0);
	static readonly Curve dip = new Curve(2.9f, 0, 3.08f, 1, 3.3f, 0.7f, 3.55f, -0.15f, 3.8f, 0);
	static readonly Curve wag = new Curve(2.3f, 0, 2.4f, 0.8f, 2.52f, -1, 2.64f, 1, 2.76f, -0.9f, 2.88f, 0.5f, 3.02f, -0.2f, 3.2f, 0);

	static float Aside(float t) => -Sculptor.Sin(rounds.At(t) * 360);
	static float Open(float t) { float s = Math.Abs(Sculptor.Sin(rounds.At(t) * 180)); return s * s * (1.5f - 0.5f * s); }

	/// Comes down over the eye from above, hardly thicker than the eye itself.
	static void Lid(ref Joint lid, float shut) { lid.Show = 1; lid.Move(0, -0.2f, 0); lid.Size(0.72f, 0.88f * shut, 0.82f); }

	public override void Pose(Poser p, float t) {
		// ---- breath and weight
		float breath = Wave.Of(t, Length, 2), late = Wave.Of(t, Length, 2, -0.1f), sway = Wave.Of(t, Length, 1, 0.1f), swayLate = Wave.Of(t, Length, 1, 0);
		p["fleece"].Size(1 + 0.045f * breath, 1 + 0.035f * breath, 1 + 0.025f * breath);
		p["trunk"].Move(0.35f * sway, 0.4f * breath, 0);
		p["trunk"].Turn(1.6f * wag.At(t - 0.03f), 0.8f * late, 2 * sway);
		p.Plant("legFR", "shinFR", "footFR"); p.Plant("legFL", "shinFL", "footFL");
		p.Plant("legBR", "shinBR", "footBR"); p.Plant("legBL", "shinBL", "footBL");

		// ---- the chew
		float aside = Aside(t), open = Open(t), asideLate = Aside(t - 0.07f), openLate = Open(t - 0.07f), think = tilt.At(t);
		p["jaw"].Move(1.05f * aside, -0.75f * open, 0);
		p["jaw"].Turn(0, 7 * open, -4 * aside);
		p["tongue"].Move(-0.35f * aside, 0.35f * open, 0.7f * open);

		// ---- the head: keeps level and staring while the trunk sways under it
		p["neck"].Turn(0, 1.6f * late, -1.5f * swayLate + 5 * think);
		p["neck"].Move(0, 0.2f * late, 0);
		p["head"].Turn(-2.5f * asideLate - 1.6f * wag.At(t - 0.03f), -3 * openLate, -3 * asideLate + 9 * think);
		p["tuft"].Turn(0, 3 * Wave.Of(t, Length, 2, -0.22f) + 5 * Open(t - 0.14f), 4 * Aside(t - 0.14f) - 5 * tilt.At(t - 0.12f));

		float shut = blink.At(t);
		if (shut > 0.12f) Lid(ref p["lidR"], shut);
		if (shut > 0.12f) Lid(ref p["lidL"], shut);

		// ---- ears
		float jiggle = Open(t - 0.1f), jiggleTip = Open(t - 0.17f);
		p["earR"].Turn(0, 14 * flick.At(t), -38 * flick.At(t) + 7 * jiggle + 3 * late);
		p["earTipR"].Turn(0, 10 * flick.At(t - 0.06f), -36 * flick.At(t - 0.06f) + 9 * jiggleTip);
		p["earL"].Turn(0, 8 * dip.At(t), 15 * dip.At(t) + 6 * Open(t - 0.13f) + 3 * swayLate);
		p["earTipL"].Turn(0, 0, 14 * dip.At(t - 0.07f) + 8 * Open(t - 0.2f));

		// ---- tail
		p["tail"].Turn(0, 5 * late + 14 * Math.Abs(wag.At(t)), -3 * swayLate + 30 * wag.At(t));
		p["tailTip"].Turn(0, 5 * Wave.Of(t, Length, 2, -0.2f), -3 * Wave.Of(t, Length, 1, -0.1f) + 22 * wag.At(t - 0.06f));
	}
}
}
