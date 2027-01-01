// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original, 0.3 s round, over and over: the ball hangs still with sleepy slits for eyes; only the glow round it changes: two or three pixels of flame
/// jump about above it. Flames pour off it all the time.
/// Here: Bobs slowly on a flat figure of eight and breathes. Every tongue licks (shoots up, hangs, ducks) and sways by p.Time, each in its own rhythm, the
/// wave running from root to tip; when the ball turns or rises they trail behind. Embers rise from the top, drift and shrink away.
/// Once a round: it blinks, turns sleepily to one side, looks, sinks and draws its flames in, then flares up with all crown tongues long, one after the
/// other, throws a handful of embers, turns back and settles with a small wobble.
sealed class ElementalFireIdle : Motion {
	public ElementalFireIdle() { Length = 3.2f; Frames = new[] { 0, 1, 2 }; Fps = 10; }

	static readonly string[][] collar = Links("flame", 9, false), crown = Links("crown", 5, true);
	static readonly string[] top = { "top", "topb", "topc" }, ember = { "ember1", "ember2", "ember3", "ember4" };
	static string[][] Links(string name, int n, bool three) {
		var l = new string[n][];
		for (int k = 0; k < n; k++) { string s = name + (k + 1); l[k] = three ? new[] { s, s + "b", s + "c" } : new[] { s, s + "b" }; }
		return l;
	}

	// the little act
	static readonly Curve look = new Curve(0, 0, 0.55f, 0, 0.68f, -4, 1.0f, 30, 1.6f, 33, 1.8f, 35, 2.1f, 20, 2.5f, -5, 2.85f, 1, 3.2f, 0);
	static readonly Curve tilt = new Curve(0, 0, 0.7f, 0, 1.1f, 9, 1.6f, 10, 2.1f, -5, 2.5f, 2.5f, 2.9f, 0, 3.2f, 0);
	static readonly Curve nod = new Curve(0, 0, 0.6f, 0, 1.0f, -5, 1.5f, -3, 1.8f, 13, 2.05f, -12, 2.45f, 4, 2.9f, 0, 3.2f, 0);
	static readonly Curve hop = new Curve(0, 0, 1.3f, 0, 1.8f, -1.3f, 2.08f, 1.5f, 2.5f, -0.4f, 2.9f, 0, 3.2f, 0);
	static readonly Curve tall = new Curve(0, 1, 1.35f, 1, 1.8f, 0.86f, 2.03f, 1.14f, 2.3f, 0.95f, 2.6f, 1.02f, 2.9f, 1, 3.2f, 1);
	/// How far the fire is drawn in (-1) or flares (1).
	static readonly Curve flare = new Curve(0, 0, 1.3f, 0, 1.8f, -1, 2.05f, 1, 2.3f, 0.85f, 2.75f, 0, 3.2f, 0);
	static readonly Curve lids = new Curve(0, 0, 0.60f, 0, 0.67f, 1, 0.75f, 1, 0.83f, 0, 1.68f, 0, 1.76f, 1, 1.90f, 1, 1.96f, 0, 3.2f, 0);
	/// One lick of a tongue: shoots up, hangs, ducks.
	static readonly Curve lick = new Curve(0, -1, 0.38f, 0.9f, 0.55f, 1, 1, -1);

	// when each ember leaves the crown; those after 2 s belong to the flare and fly higher
	static readonly float[][] births = { new[] { 0.10f, 2.02f }, new[] { 0.75f, 2.10f }, new[] { 1.20f, 2.20f }, new[] { 0.45f, 1.55f, 2.62f } };
	const float Life = 0.9f;

	float Ago(Curve c, float t, float late) { t -= late; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 20, bob = Wave.Of(t, Length, 1, 0.1f), breath = Wave.Of(t, Length, 2, 0.15f);
		p["ball"].Move(Wave.Of(t, Length) * 0.5f, bob * 0.7f + hop.At(t), Wave.Of(t, Length, 2) * 0.3f);
		p["ball"].Turn(look.At(t) + Wave.Of(t, Length, 1, 0.3f) * 3, nod.At(t) + Wave.Of(t, Length, 1, 0.55f) * 2, tilt.At(t) + Wave.Of(t, Length, 1, 0.8f) * 3);
		p["ball"].Squash(tall.At(t) * (1 + breath * 0.03f));
		p["lids"].Show = lids.At(t); p["lids"].Size(0.95f, 0.95f, 0.95f); p["lids"].Move(0, 0, -0.15f);

		for (int k = 0; k < 9; k++) Tongue(p, collar[k], t, time, k, 1.15f, 0.5f, -7);
		for (int k = 0; k < 5; k++) Tongue(p, crown[k], t, time, k + 9, 1.35f, 1.15f, -3);
		Tongue(p, top, t, time, 14, 1.35f, 1.35f, 0);

		for (int k = 0; k < 4; k++) foreach (float born in births[k]) {
			float a = t - born; if (a < 0) a += Length; a /= Life; if (a >= 1) continue;
			bool strong = born > 2 && born < 2.5f; float side = k * 2.3f + born * 5, x = (float)Math.Sin(side), z = (float)Math.Cos(side), up = a * (2 - a);
			ref var e = ref p[ember[k]];
			e.Move(x * (1.5f + a * 1.6f) + Wave.Free(a, 1.3f, k * 0.3f) * 0.7f * a, 5.5f + up * (strong ? 9.5f : 6.5f), z * (1.5f + a * 1.2f));
			e.Turn(a * 300 + k * 50, a * 200, 45);
			e.Show = Math.Min(1, a * 7) * (1 - a * a) * (strong ? 0.9f : 0.7f);
		}
	}

	/// wild: how much it licks and sways; much: how much it takes part in the flare; spread: degrees it leans out with the flare; drawn in, all lie close to the ball.
	void Tongue(Poser p, string[] links, float t, float time, int which, float wild, float much, float spread) {
		float own = which * 0.618f % 1, rate = 1.15f + own * 0.75f, wait = own * 0.09f;
		for (int n = 0; n < links.Length; n++) {
			float late = wait + n * 0.07f, then = time - n * 0.11f, u = then * rate + which * 0.37f; u -= (float)Math.Floor(u);
			float l = lick.At(u), f = Ago(flare, t, late);
			// what the air does to it while the ball turns and rises
			float drag = (Ago(look, t, late * 0.5f) - Ago(look, t, late * 0.5f + 0.08f)) * 0.6f, sink = (Ago(hop, t, 0) - Ago(hop, t, 0.08f)) * 6;
			ref var j = ref p[links[n]];
			float sway = Wave.Flicker(then, 0.75f + own * 0.35f, which + 1) * (10 + n * 11) + Wave.Free(then, 0.55f + own * 0.3f, own) * (4 + n * 3);
			if (f > 0) sway *= 1 - 0.45f * f; // a strong flame stands straight
			j.Turn(0, Wave.Flicker(then, 0.7f + own * 0.3f, which + 31) * (6 + n * 6) * wild + (f > 0 ? f * spread : f * 6) + sink * (0.5f + n * 0.5f), sway * wild - drag * (0.6f + n * 0.5f));
			float more = 1 + l * (0.10f + n * 0.09f) * wild + (f > 0 ? f * 0.34f : f * 0.2f) * much;
			float thin = 1 - l * 0.05f * wild + (f < 0 ? -f * 0.05f : 0);
			j.Size(thin, more, thin);
		}
	}
}
}
