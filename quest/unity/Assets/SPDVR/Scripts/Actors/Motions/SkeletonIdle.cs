// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Loose bones that nobody holds together: they sway over the planted feet, the two rings of ribs open and close one after the other as if there were
/// something to breathe with, the arms dangle late and not alike, claws twitch, and once the jaw chatters. Then its one trick: the skull ducks into the
/// collar and tips the wrong way, pops up off the neck, whirls once all the way round like a wheel with the jaw flying open, turns a little too far, and
/// drops back with a clack that runs down through jaw, ribs, arms and hips. The beard is flung outwards, drags behind, and swings on after the stop.
/// The original stands dead still for a second, then its skull alone whirls once round on the neck, counter-clockwise for who looks at its face
/// (chin to the right, up, to the left, down; 0.33 s, every 1.33 s). Both kinds; the bearded one has beard and beardTip besides.
sealed class SkeletonIdle : Motion {
	public SkeletonIdle() { Length = 4; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3 }; Fps = 12; }

	/// When the skull lands on the neck.
	const float Clack = 2.98f;
	static readonly Curve whirl = new Curve(0, 0, 2.02f, 0, 2.3f, 15, 2.4f, 13, 2.53f, -65, 2.62f, -155, 2.71f, -245, 2.81f, -325, 2.92f, -373, 2.98f, -369, 3.1f, -357, 3.24f, -361.5f, 3.4f, -360, 4, -360);
	// high while a corner of the skull passes the neck, lower while its flat top lies on it
	static readonly Curve lift = new Curve(0, 0, 2.05f, 0, 2.32f, -0.6f, 2.39f, -0.55f, 2.53f, 2.05f, 2.65f, 1.6f, 2.77f, 2.1f, 2.86f, 1.7f, Clack, -0.3f, 3.08f, 0.35f, 3.17f, -0.1f, 3.28f, 0, 4, 0);
	static readonly Curve jaw = new Curve(0, 0, 0.8f, 0, 0.87f, 11, 0.94f, 0, 1.01f, 9, 1.08f, 0, 1.3f, 0, 1.36f, 6, 1.42f, 0, 2.4f, 0, 2.6f, 14, 2.84f, 12, Clack, 0, 3.05f, 11, 3.12f, 0, 3.19f, 6, 3.26f, 0, 4, 0);
	// the body ducks with the skull, is pulled up by its jump, and is knocked down by its landing
	static readonly Curve sink = new Curve(0, 0, 2, 0, 2.33f, -0.7f, 2.53f, 0.35f, 2.84f, 0.2f, 3.04f, -0.75f, 3.2f, 0.15f, 3.38f, -0.1f, 3.6f, 0, 4, 0);
	// the trunk is turned back by the swing it gives the skull, and is taken along when that stops
	static readonly Curve recoil = new Curve(0, 0, 2, 0, 2.33f, -2, 2.56f, 5, 2.82f, 3, 3.05f, -4.5f, 3.24f, 2, 3.45f, -0.7f, 3.65f, 0, 4, 0);
	static readonly Curve drag = new Curve(0, 0, 2.05f, 0, 2.3f, -6, 2.52f, 21, 2.72f, 12, 2.84f, 0, 2.97f, -25, 3.15f, 18, 3.34f, -10, 3.52f, 5, 3.72f, 0, 4, 0);
	static readonly Curve flung = new Curve(0, 0, 2.38f, 0, 2.58f, 1, 2.8f, 1, 2.97f, 0, 4, 0);
	static readonly Curve twitchR = new Curve(0, 0, 0.45f, 0, 0.53f, -32, 0.64f, 6, 0.72f, -18, 0.9f, 0, 2.35f, 0, 2.6f, -34, 2.85f, -28, 3.03f, 12, 3.25f, 0, 4, 0);
	static readonly Curve twitchL = new Curve(0, 0, 1.5f, 0, 1.6f, -36, 1.75f, -30, 1.86f, 5, 2, 0, 2.4f, 0, 2.66f, -26, 2.88f, -22, 3.07f, 14, 3.35f, 0, 4, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }
	/// The knock of the landing: bones that shiver and come to rest, -1..1.
	static float Rattle(float t, float perSecond, float late) {
		t -= Clack + late; if (t <= 0) return 0;
		return (float)(Math.Sin(t * perSecond * 2 * Math.PI) * Math.Exp(-t * 6));
	}

	public override void Pose(Poser p, float t) {
		float sway = Wave.Of(t, Length, 1, 0.05f), late = Wave.Of(t, Length, 1, -0.06f), nod = Wave.Of(t, Length, 2, 0.1f);
		float back = recoil.At(t), x = sway, y = sink.At(t) - 0.15f + 0.15f * nod, z = nod * 0.15f;

		p["torso"].Move(x, y, z); p["legR"].Move(x, y, z); p["legL"].Move(x, y, z);
		p["torso"].Turn(late * 6, 1 + nod * 2.5f - Late(sink, t, 0.03f) * 5, sway * 3.5f + back);
		p["pelvis"].Turn(-late * 3 + Rattle(t, 7, 0.06f) * 4, -nod * 1.5f, -sway * 6 - back);
		p["ribHi"].Turn(Rattle(t, 9, 0) * 5, -4 * Wave.Of(t, Length, 2, 0) - 2 + Rattle(t, 8, 0.01f) * 9);
		p["ribLo"].Turn(Rattle(t, 8, 0.05f) * -6, -4.5f * Wave.Of(t, Length, 2, -0.17f) + Rattle(t, 9, 0.05f) * 9);

		p["head"].Turn(-late * 2 + Wave.Of(t, Length, 1, -0.2f) * 7, -nod * 1.5f, -late * 5 - back * 0.5f);
		float r = whirl.At(t); if (r < -180) r += 360; // so that an attack, which fades the idle, finds no whole turn to unwind
		p["skull"].Move(0, lift.At(t), 0);
		p["skull"].Roll += r;
		p["jaw"].Turn(0, jaw.At(t));

		float duck = -Late(sink, t, 0.07f);
		p["armR"].Turn(0, Wave.Of(t, Length, 1, -0.12f) * 9 + Rattle(t, 5, 0.03f) * 11, -duck * 9 - late * 3 - Late(recoil, t, 0.05f) * 1.5f);
		p["foreR"].Turn(0, Wave.Of(t, Length, 1, -0.2f) * 6 - 3 + Rattle(t, 5, 0.09f) * 15);
		p["handR"].Turn(0, Wave.Of(t, Length, 1, -0.28f) * 7 + Rattle(t, 6, 0.13f) * 16);
		p["armL"].Turn(0, Wave.Of(t, Length, 2, 0.3f) * 6 - Rattle(t, 4.4f, 0.05f) * 9, duck * 7 - late * 3 - Late(recoil, t, 0.08f) * 1.2f);
		p["foreL"].Turn(0, Wave.Of(t, Length, 2, 0.2f) * 5 - 2 - Rattle(t, 4.6f, 0.11f) * 14);
		p["handL"].Turn(0, Wave.Of(t, Length, 2, 0.1f) * 6 - Rattle(t, 5.5f, 0.15f) * 15);
		p["fingersR"].Turn(0, twitchR.At(t)); p["fingersL"].Turn(0, twitchL.At(t));

		if (p.Has("beard")) {
			float d = drag.At(t), f = flung.At(t);
			p["beard"].Turn(0, -late * 1.5f, d * 0.4f);
			p["beardTip"].Turn(0, nod * 4 - 6 * f, Late(drag, t, 0.05f) - Wave.Of(t, Length, 1, -0.15f) * 5);
			p["beardTip"].Size(1 - 0.05f * f, 1 + 0.25f * f, 1 - 0.05f * f);
		}
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
