// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 2 1 0 0 1 at 10 fps: sinks from drawn up to flat and broad, rests there, rises again; the foot stays on the floor.
/// Here: three uneven bobs, heavy and wet. Each begins as a swelling in the belly that runs up through the skin to the crown while the heap draws itself
/// up; it hangs a moment, drops fast to flat and broad, the foot spreads a little late, and it wobbles out. First a big one, then a small one, then a
/// middling one on which it stays up: the crown reaches out forwards, sniffs twice, noses to one side and to the other as if it smelled prey, and slumps back.
/// All the while the heap sways, the crown behind the belly; the drips run down slowly and snap back one after the other; the bubbles swell slowly
/// and sink quickly, each in its own rhythm.
sealed class GooIdle : Motion {
	public GooIdle() { Length = 4; Frames = new[] { 2, 1, 0, 0, 1 }; Fps = 10; }

	/// How tall the heap is: 1 as built.
	static readonly Curve tall = new Curve(0, 0.865f, 0.56f, 1.17f, 0.7f, 1.18f, 0.88f, 0.83f, 1.01f, 0.93f, 1.13f, 0.86f, 1.25f, 0.88f,
		1.66f, 1.06f, 1.76f, 1.06f, 1.92f, 0.86f, 2.03f, 0.92f, 2.15f, 0.88f,
		2.62f, 1.12f, 3.05f, 1.09f, 3.4f, 1.13f, 3.58f, 0.84f, 3.69f, 0.93f, 3.8f, 0.86f, 3.9f, 0.885f, 4, 0.865f);
	/// The swelling as it passes through the belly; further up it comes later.
	static readonly Curve swell = new Curve(0, -0.1f, 0.2f, 1, 0.55f, -0.5f, 0.8f, -0.3f, 0.95f, 0.4f, 1.15f, 0, 1.42f, 0.7f, 1.7f, -0.35f, 1.98f, 0.25f, 2.12f, 0.1f,
		2.38f, 0.9f, 2.7f, -0.3f, 3.1f, 0.15f, 3.42f, -0.35f, 3.65f, 0.4f, 4, -0.1f);
	/// The crown reaches forwards (0..1) and noses to +x (1) and back (-1).
	static readonly Curve reach = new Curve(0, 0, 2.3f, 0, 2.5f, -0.25f, 2.74f, 1, 2.86f, 0.5f, 2.97f, 1, 3.08f, 0.5f, 3.2f, 1, 3.4f, 0.95f, 3.6f, -0.25f, 3.78f, 0.1f, 4, 0);
	static readonly Curve nose = new Curve(0, 0, 2.4f, 0, 2.76f, 1, 2.98f, 0.9f, 3.28f, -0.9f, 3.4f, -0.85f, 3.64f, 0.2f, 3.85f, 0, 4, 0);
	/// A drip: runs down slowly, hangs, snaps back. A bubble: swells slowly, sinks at once. Over one round of 0..1.
	static readonly Curve drip = new Curve(0, 0.5f, 0.08f, 0.62f, 0.36f, 0.9f, 0.76f, 1.28f, 0.86f, 1.3f, 1, 0.5f);
	static readonly Curve bubble = new Curve(0, 0.62f, 0.07f, 0.76f, 0.14f, 0.7f, 0.82f, 1.35f, 0.9f, 1.38f, 1, 0.62f);

	static readonly string[] spine = { "belly", "waist", "chest", "crown" }, rings = { "ring1", "ring2", "ring3", "ring4" },
		drips = { "drip0", "drip1", "drip2", "drip3", "drip4", "drip5", "drip6", "drip7", "drip8" }, bubbles = { "bubble0", "bubble1", "bubble2", "bubble3" };
	static readonly float[] bend = { 0.45f, 0.8f, 0.85f, 0.7f }, order = { 0.46f, 0.91f, 0.24f, 0.69f, 0.02f, 0.36f, 0.8f, 0.13f, 0.58f }, blown = { 0.29f, 0.44f, 0.69f, 0.54f };
	static readonly int[] often = { 2, 1, 1, 2 };

	static float Loop(float t, float length) { t %= length; return t < 0 ? t + length : t; }

	public override void Pose(Poser p, float t) {
		p["heap"].Squash(tall.At(t));
		float late = tall.At(Loop(t - 0.07f, Length)), foot = 1 + (1 - late) * 0.45f;
		p["foot"].Size(foot, 1, foot);
		for (int i = 0; i < 4; i++) {
			float then = Loop(t - i * 0.09f, Length), w = 1 + swell.At(then) * 0.085f;
			p[rings[i]].Size(w, 1, w);
			ref var j = ref p[spine[i]];
			float ahead = reach.At(Loop(t - i * 0.03f, Length)), side = nose.At(Loop(t - i * 0.04f, Length));
			j.Turn(0, (Wave.Of(then, Length, 2, 0.1f) + ahead * 8) * bend[i], (Wave.Of(then, Length) * 2 + side * 6) * bend[i]);
			if (i > 0) j.Move(side * 0.3f * bend[i], 0, ahead * 0.85f * bend[i]);
		}
		float up = Math.Max(0, reach.At(Loop(t - 0.05f, Length)));
		p["chest"].Size(1, 1 + up * 0.08f, 1); p["crown"].Size(1, 1 + up * 0.14f, 1); // it stretches after the smell and gets narrower
		p["ring3"].Size(1 - up * 0.03f, 1, 1 - up * 0.03f); p["ring4"].Size(1 - up * 0.06f, 1, 1 - up * 0.06f);
		float over = Math.Max(0, foot - 1 - swell.At(t) * 0.085f); // how far the foot sticks out under the belly
		for (int i = 0; i < drips.Length; i++) {
			ref var j = ref p[drips[i]]; j.Size(1, drip.At(Loop(t / Length + order[i], 1)), 1);
			j.Turn(0, -Math.Min(8, 110 * over)); j.Move(0, 0, Math.Min(0.45f, 8 * over)); // over the foot when that spreads
		}
		for (int i = 0; i < bubbles.Length; i++) p[bubbles[i]].Size(bubble.At(Loop(t / Length * often[i] + blown[i], 1)));
	}
}
}
