// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 0 1 at 5 fps: it hovers on the spot with its arms held out and the hands hanging limp; only the wisp of its tail waves, from hanging with the tip curled
/// under to flicked up and out behind. Smooth: a shroud that hangs in the air as in water. The whole ghost drifts up and down and sways, twice and once per loop; a wave
/// runs down the four links of the tail, each later and wider, so that the tip slowly sinks back behind it and then flicks up and out to the side. The arms stay held out
/// and follow the body late, the right one before the left; hands, fingers and sleeve tips trail after them. Its own act: the head slowly sinks in grief to one side, the
/// eyes close, a sigh lifts the shoulders and lets them fall, then it looks up again, and the point of the hood comes after.
sealed class GhostIdle : Motion {
	public GhostIdle() { Length = 4.8f; Frames = new[] { 0, 1 }; Fps = 5; }

	// the grief, in seconds: head down, and the same a little later for the hood
	static readonly Curve bow = new Curve(0, 0, 0.5f, -0.06f, 1.7f, 1, 3.1f, 0.94f, 4.3f, -0.03f, 4.8f, 0);
	static readonly Curve blink = new Curve(0, 0, 1.75f, 0, 1.95f, 1, 2.75f, 1, 3.05f, 0, 4.8f, 0);
	// breath: in, held, out with a long fall
	static readonly Curve sigh = new Curve(0, 0, 1.3f, 0, 2.05f, 1, 2.2f, 1, 2.95f, -0.8f, 3.3f, -0.7f, 4.4f, 0, 4.8f, 0);

	/// One wave of the tail, -1 curled under, 1 flicked out: down slowly, up fast.
	static float Whip(float swings) {
		double a = swings * 2 * Math.PI;
		return (float)Math.Sin(a + 0.55 * Math.Cos(a));
	}
	static float Loop(float t, float length) { t %= length; return t < 0 ? t + length : t; }

	public override void Pose(Poser p, float t) {
		float u = t / Length, grief = bow.At(t), late = bow.At(Loop(t - 0.28f, Length)), air = sigh.At(t), air2 = sigh.At(Loop(t - 0.15f, Length));

		float sway = Wave.Of(t, Length, 1, 0.1f);
		p["chest"].Move(sway * 0.8f, 1.1f + Wave.Of(t, Length, 2) * 0.9f + air * 0.45f, Wave.Of(t, Length, 1, 0.4f) * 0.3f);
		p["chest"].Turn(Wave.Of(t, Length, 1, 0.3f) * 4, grief * 4 - air * 2, Wave.Of(t, Length, 1, 0.95f) * 4);
		p["chest"].Size(1 + air * 0.02f, 1 + air * 0.025f, 1 + air * 0.03f);

		for (int i = 1; i <= 4; i++) { // always floating out behind it
			float at = u * 2 - 0.02f - i * 0.085f, w = Whip(at);
			ref var j = ref p[i == 1 ? "tail1" : i == 2 ? "tail2" : i == 3 ? "tail3" : "tail4"];
			j.Turn(0, w * (i == 4 ? 12 : 2 + i * 2) + 4, Wave.Of(t, Length, 1, 0.15f - i * 0.08f) * (i == 4 ? 12 : 3 + i * 2)); // up and down behind it, and slowly from side to side; never forwards
			j.Move(0, i == 1 ? 0 : -0.25f - 0.25f * w, 0); // the cloth stretches as it flies out
		}

		p["head"].Move(0, grief * 0.7f, grief * 0.8f); // the neck comes forward, so that the chin stays in front of the chest
		p["head"].Turn(grief * 10 + Wave.Of(t, Length, 1, 0.55f) * 3, grief * 15 - air * 3, grief * 11 - sway * 2);
		p["hood1"].Turn(-late * 12 - Wave.Of(t, Length, 1, 0.3f) * 6, late * 8 + Wave.Of(t, Length, 2, 0.35f) * 7, 0);
		p["hood2"].Turn(-late * 14 - Wave.Of(t, Length, 1, 0.2f) * 9, late * 10 + Wave.Of(t, Length, 2, 0.24f) * 12, 0);
		float shut = blink.At(t); p["lidR"].Show = shut; p["lidL"].Show = shut;

		Arm(p, t, "armR", "foreR", "handR", "sleeveR", 0.80f, air2, grief);
		Arm(p, t, "armL", "foreL", "handL", "sleeveL", 0.62f, air2, grief * 0.6f);
		for (int i = 1; i <= 3; i++) {
			p[i == 1 ? "fingerR1" : i == 2 ? "fingerR2" : "fingerR3"].Turn(0, 6 + Wave.Of(t, Length, 2, 0.42f - i * 0.06f) * 13);
			p[i == 1 ? "fingerL1" : i == 2 ? "fingerL2" : "fingerL3"].Turn(0, 6 + Wave.Of(t, Length, 2, 0.22f - i * 0.07f) * 13);
		}
	}

	/// The arm rises (pitch below 0) after the body; the forearm, the hand and the sleeve each still later. shift: its place in the body's swing.
	void Arm(Poser p, float t, string arm, string fore, string hand, string sleeve, float shift, float air, float grief) {
		p[arm].Turn(Wave.Of(t, Length, 1, shift) * 5, -Wave.Of(t, Length, 2, shift) * 8 - air * 8 + grief * 6);
		p[fore].Turn(0, -Wave.Of(t, Length, 2, shift - 0.1f) * 9 - air * 4 + grief * 4);
		p[hand].Turn(Wave.Of(t, Length, 1, shift - 0.1f) * 6, -Wave.Of(t, Length, 2, shift - 0.24f) * 16 + grief * 6);
		p[sleeve].Turn(0, Wave.Of(t, Length, 2, shift - 0.2f) * 12, Wave.Of(t, Length, 1, shift - 0.1f) * 12);
	}
}
}
