// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original stands stock still (one picture). Here: a rooted, patient turret that breathes and smells its surroundings.
/// 0 - 1.6 s: one calm breath. The crown fills (wider, and more so taller) and sinks; the brim flares a little late, like a slow bellows.
///   One front root tip lifts and feels its way back into the ground.
/// 1.5 - 3.9 s: its own small act. The lips pucker, the muzzle pushes out, and the heavy head turns to one side, sniffs twice, turns to the other,
///   sniffs twice: each sniff fills the crown a bit further. Back in the middle it lets go: the lips open wide as if it breathed
///   out (no light and no spores: those belong to its shot), the crown sinks past rest and settles.
/// All the time the heavy cap sways on the thin stem in a slanting loop: lower stem, then upper stem, then the cap, which leans against it so that the
/// muzzle stays level; and a swelling travels round the cap from wart to wart, as if spores were moving under the skin.
/// Every second sentry sniffs to the other side first.
sealed class FungalSentryIdle : Motion {
	public FungalSentryIdle() { Length = 4; Frames = new[] { 0 }; Fps = 1; }

	// 0 sunken, 1 full
	static readonly Curve breath = new Curve(0, 0, 0.85f, 0.85f, 1.65f, -0.05f, 2.08f, 0.35f, 2.25f, 0.6f, 2.72f, 0.72f, 2.95f, 1.05f, 3.15f, 1.1f, 3.7f, -0.2f, 4, 0);
	static readonly Curve look = new Curve(0, 0, 1.55f, 0, 1.7f, -0.12f, 2.05f, 1, 2.4f, 1.05f, 2.78f, -1, 3.12f, -1.05f, 3.5f, 0.12f, 3.85f, 0, 4, 0);
	static readonly Curve push = new Curve(0, 0, 1.45f, 0, 1.65f, -0.5f, 2, 1.3f, 2.4f, 1.5f, 2.6f, 1, 2.85f, 1.5f, 3.12f, 1.6f, 3.3f, 1.8f, 3.65f, -0.45f, 4, 0);
	static readonly Curve sniff = new Curve(0, 0, 2.02f, 0, 2.09f, 1, 2.18f, 0, 2.25f, 1, 2.36f, 0, 2.76f, 0, 2.83f, 1, 2.92f, 0, 2.99f, 1, 3.1f, 0, 4, 0);
	static readonly Curve mouth = new Curve(0, 1, 0.9f, 1.05f, 1.45f, 1, 1.75f, 0.8f, 3.1f, 0.82f, 3.32f, 1.2f, 3.5f, 1.15f, 3.8f, 0.96f, 4, 1);
	static readonly Curve root = new Curve(0, 0, 0.35f, 0, 0.75f, -9, 0.95f, -6, 1.15f, -8, 1.5f, 0, 4, 0);
	/// In the order in which they stand round the cap.
	static readonly string[] warts = { "wart0", "wart2", "wart1", "wart3", "wart4", "wart7", "wart8", "wart6", "wart5" };
	static readonly string[] ring = { "lip0", "lip1", "lip2", "lip3", "lip4", "lip5", "lip6", "lip7" };

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float side = p.Seed < 0.5f ? 1 : -1;
		float air = breath.At(t), air2 = Late(breath, t, 0.16f), turn = look.At(t) * side, turn2 = Late(look, t, 0.07f) * side;

		// the cap sways on the stem
		p["stem"].Turn(turn * 2, Wave.Of(t, Length, 1, 0.12f) * 1.8f, Wave.Of(t, Length) * 2.8f);
		p["stem2"].Turn(turn2 * 2, Wave.Of(t, Length, 1, 0.02f) * 2.4f, Wave.Of(t, Length, 1, -0.1f) * 3.4f);
		p["stem2"].Size(1 - 0.04f * air, 1 + 0.03f * air, 1 - 0.04f * air);
		p["cap"].Turn(turn * 7, Wave.Of(t, Length, 1, -0.1f) * -3.2f - sniff.At(t) * 1.5f, Wave.Of(t, Length, 1, -0.2f) * -4 + turn2 * 2.5f);

		// bellows
		float w = 1 + 0.07f * air - 0.01f;
		p["crown"].Size(w, 1 + 0.13f * air, w);
		p["crown"].Turn(0, Wave.Of(t, Length, 2, 0.1f) * 0.8f, Wave.Of(t, Length, 1, -0.3f) * -1.5f);
		float flare = 1 + 0.045f * air2;
		p["brim"].Size(flare, 1 - 0.05f * air2, flare);
		p["brim"].Turn(0, 0, Wave.Of(t, Length, 1, -0.38f) * 1.5f);

		for (int i = 0; i < warts.Length; i++) {
			float k = Math.Max(0, Wave.Of(t, Length, 2, 0.25f - i / 9f * side)); k *= k;
			p[warts[i]].Size(1 + 0.25f * k - 0.03f);
		}

		// muzzle
		p["muzzle"].Move(0, 0, push.At(t) + sniff.At(t) * 0.4f + air * 0.35f); // the full crown would else swallow it
		p["muzzle"].Turn(turn2 * 13, sniff.At(t) * -6, 0);
		// the barrel opens and closes as a whole, the lips only ever close further: wider than the barrel they would show its edge
		float open = mouth.At(t), ring2 = Math.Min(1, 0.5f + Late(mouth, t, 0.05f) * 0.5f) - sniff.At(t) * 0.06f;
		p["muzzle"].Size(open, open, 1);
		p["lips"].Move(0, 0, (1 - ring2) * 6); // pursed: in front of the barrel, not in it
		p["lips"].Size(ring2, ring2, 2 - ring2);
		for (int i = 0; i < ring.Length; i++) p[ring[i]].Size(1.05f + 0.05f * Wave.Of(t, Length, 2, i / 8f));

		p[side > 0 ? "root4" : "root0"].Turn(0, root.At(t));
	}
}
}
