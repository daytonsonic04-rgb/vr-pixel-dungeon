// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Three slow breaths, as the original's 0 1 1 0 at 3 fps: the drop swells more than one px taller and steeper, holds it, then sinks back broad,
/// a little below its rest; the glint rides along and the rim on the floor draws in and spreads. No two breaths are equally deep.
/// The top wanders in a small circle, slower than the breath. A ripple swells round the foot: front, right, back, left.
/// Its own small act: out of the second, deepest breath it lets go and slumps into a low cake, which shivers as jelly does, up and down and
/// from round to oval, dying away while the third breath, a small one, already lifts it.
/// The dark core floats: it comes about an eighth of a second after everything else, bobbing and tilting.
/// Pose the whole with SlimeForm.Shape; see the parts above SlimeBody.
sealed class SlimeIdle : Motion {
	public SlimeIdle() { Length = 4; Frames = new[] { 0, 1, 1, 0 }; Fps = 3; }

	/// Times as high as at rest.
	static readonly Curve breath = new Curve(0, 0.95f, 0.5f, 1.155f, 0.86f, 1.165f, 1.33f, 0.94f, 1.8f, 1.17f, 2.14f, 1.19f, 2.5f, 0.8f, 2.85f, 0.87f, 3.38f, 1.11f, 3.6f, 1.115f, 4, 0.95f);
	const float Slump = 2.5f, Late = 0.13f;

	/// The shiver after the slump, -1..1: about three swings a second, gone before the loop ends.
	static float Shiver(float t, float shift) {
		float a = t - Slump;
		if (a <= 0 || a >= 1.3f) return 0;
		float fade = 1 - a / 1.3f;
		return fade * fade * Math.Min(1, a * 8) * (float)Math.Sin((a * 3.2f + shift) * 2 * Math.PI);
	}
	float Tall(float t) { if (t < 0) t += Length; return breath.At(t) + 0.13f * Shiver(t, 0); }
	float SwayX(float t) => 1.3f * Wave.Of(t, Length, 1, 0.1f) + 0.8f * Shiver(t, 0.3f);
	float SwayZ(float t) => 1.1f * Wave.Of(t, Length, 1, 0.35f) + 0.5f * Shiver(t, 0.6f);

	public override void Pose(Poser p, float t) {
		float tall = Tall(t), wide = 1 / (float)Math.Sqrt(tall), oval = 1 + 0.06f * Shiver(t, 0.45f) + 0.015f * Wave.Of(t, Length, 2, 0.15f);
		SlimeForm.Shape(p, tall, wide * oval, wide / oval, SwayX(t) * tall, SwayZ(t) * tall); // a low cake leans less

		float before = t < Late ? t - Late + Length : t - Late;
		float lag = Tall(before) - tall, lagX = SwayX(before) - SwayX(t), lagZ = SwayZ(before) - SwayZ(t);
		p["core"].Move(lagX * 0.9f, lag * 4.5f, lagZ * 0.9f);
		p["core"].Turn(0, 10 * Wave.Of(t, Length, 1, 0.2f) + lagZ * 12, 10 * Wave.Of(t, Length, 2, 0.4f) - lagX * 12);
		p["core"].Squash(1 - lag * 0.8f);

		Ripple(p, "lobeF", t, 0, 0, 1); Ripple(p, "lobeR", t, 0.25f, 1, 0); Ripple(p, "lobeB", t, 0.5f, 0, -1); Ripple(p, "lobeL", t, 0.75f, -1, 0);
	}

	/// One lobe swells out of the skin and goes back in, twice in the loop.
	void Ripple(Poser p, string lobe, float t, float turn, float x, float z) {
		float w = 0.5f + 0.5f * Wave.Of(t, Length, 2, 0.25f - turn);
		w *= w;
		// level and not too high: slanted or taller it breaks the skin in rows that look like a mouth, and covers the glint
		p[lobe].Move(x * 1.1f * w, 0.1f * w, z * 1.1f * w);
		p[lobe].Size(1 + 0.1f * w, 1 + 0.15f * w, 1 + 0.1f * w);
	}
}
}
