// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: a single still frame, but the gem bobs: it sinks by a pixel and rises again along |sin|, once in 3.14 s, soft at the bottom
/// and quick at the top; a faint halo of its colour is always round it. It is a light, so it must shimmer and move all the time.
///
/// Here, two bobs in 6.28 s. The gem rolls through the bottom and taps the top like a light ball under a ceiling, drifting in a slow loop sideways
/// and forwards; it sways round its upright axis and leans into the drift a little late. It breathes light: the facets open, the upper ones first,
/// the white core swells in the seams, the halo of its colour wells out when they close. One star at a time twinkles on a facet, and now and then a mote
/// of light leaves the gem, circles it and is drawn in again.
/// Its own act, at the top between the two bobs: it closes tight and dims, then shivers with light: the facets spring open and tremble,
/// two stars flash one after the other, the halo puffs out, and everything settles.
sealed class CrystalWispIdle : Motion {
	public CrystalWispIdle(int colour) { Length = 6.28f; Frames = new[] { colour * 13 }; Fps = 1; }

	static readonly string[] facets = { "topLF", "topRF", "topRB", "topLB", "lowLF", "lowRF", "lowRB", "lowLB" };
	/// The shiver: -1 shut, 1 wide open.
	static readonly Curve act = new Curve(2.65f, 0, 3.02f, -1, 3.1f, -1, 3.24f, 1, 3.5f, 0.8f, 4.1f, 0);
	static readonly Curve twist = new Curve(2.6f, 0, 3.05f, -12, 3.32f, 16, 3.75f, -5, 4.2f, 0);

	/// A soft bump from 0 to 1 and back, from a to b.
	static float Bump(float t, float a, float b) { if (t <= a || t >= b) return 0; float s = (float)Math.Sin((t - a) / (b - a) * Math.PI); return s * s; }
	/// Comes, stays and goes, between a and b.
	static float Stay(float t, float a, float b, float ease) { float k = Math.Min(1, Math.Min(t - a, b - t) / ease); return k <= 0 ? 0 : k * k * (3 - 2 * k); }

	static void Twinkle(Poser p, string glint, float t, float at, float size, float roll) {
		float k = Bump(t, at, at + 0.3f); if (k <= 0) return;
		p[glint].Show += k * size; p[glint].Roll += roll * (t - at - 0.15f);
	}
	static void Mote(Poser p, string spark, float t, float a, float b, float from, float perSecond) {
		float k = Stay(t, a, b, 0.55f); if (k <= 0) return; // turns only while it is there, so the loop closes
		p[spark].Show += k * 0.85f; p[spark].Size(0.95f, 0.95f, 1); p[spark].Yaw += from + perSecond * (t - a);
	}

	public override void Pose(Poser p, float t) {
		float a = act.At(t), open = Math.Max(0, a), shut = Math.Max(0, -a);
		float dip = (float)Math.Sin(t / Length * 2 * Math.PI);
		dip = (float)Math.Sqrt(dip * dip + 0.01f); // |sin| with the point taken off

		p["wisp"].Move(Wave.Of(t, Length) * 0.8f, 0.8f - 1.5f * dip + open * 0.2f, Wave.Of(t, Length, 1, 0.3f) * 0.5f);
		p["gem"].Turn(Wave.Of(t, Length, 1, 0.1f) * 32 + twist.At(t), Wave.Of(t, Length, 1, 0.45f) * 8, Wave.Of(t, Length, 1, 0.15f) * 10);

		for (int i = 0; i < 8; i++) {
			bool top = i < 4;
			float breath = 0.5f + 0.5f * Wave.Of(t, Length, 2, (top ? 0.05f : -0.05f) - (i & 3) * 0.025f);
			float b = top ? a : act.At(t - 0.045f), wide = Math.Max(0, b), tight = Math.Max(0, -b); // the lower ones a little later
			float tremble = wide * (float)Math.Sin(t * 42 + i * 2.4f) * 0.14f;
			p[facets[i]].Move(0, 0, (0.05f + 0.75f * breath) * (1 - tight) * (1 - wide * 0.6f) + wide * 1.05f + tremble);
		}
		p["core"].Size((1 + 0.22f * Wave.Of(t, Length, 2, 0.02f)) * (1 - 0.25f * shut) + 0.45f * open);
		// most of the time within the core, unseen, so that it does not lie over the gem like a veil; it wells out when the facets close
		float glow = 0.5f - 0.5f * Wave.Of(t, Length, 2, -0.02f);
		p["aura"].Show += 0.2f + 0.6f * glow * glow * glow * (1 - Stay(t, 2.6f, 4.2f, 0.4f)) + 0.7f * Bump(t, 3.36f, 4.1f);

		Twinkle(p, "glint2", t, 0.55f, 0.6f, 160);
		// between the swellings of the halo, which would cover them
		Twinkle(p, "glint1", t, 1.15f, 0.55f, -140);
		Twinkle(p, "glint4", t, 1.65f, 0.5f, 150);
		Twinkle(p, "glint1", t, 3.2f, 0.6f, 200);
		Twinkle(p, "glint2", t, 3.38f, 0.55f, -200);
		Twinkle(p, "glint3", t, 4.25f, 0.5f, 140);
		Twinkle(p, "glint2", t, 4.7f, 0.6f, -150);
		Twinkle(p, "glint1", t, 5.94f, 0.5f, 150);

		Mote(p, "spark1", t, 0.2f, 2.75f, -60, 150);
		Mote(p, "spark4", t, 3.25f, 5.6f, 40, -185);
		Mote(p, "spark6", t, 4.2f, 6.25f, 0, 120);
	}
}
}
