// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: wings up in a V, wings folded down like an umbrella, 8 frames a second: about 4 beats a second without a pause, the body 1 px higher on every downbeat.
/// Here: 11 beats in 3 s (11, not 12: the film's 12 moments then show 12 different phases of the beat). Each beat: the arms throw the open wings down and
/// forwards, the hands fold after them, the finger tips trail; then the arms lead up with folded hands, and the wings snap open at the top.
/// Every downstroke heaves the body up a little late, feet and tail dangle after it, and the whole bat wanders sideways in a small figure of eight, leaning into it.
/// Once per loop it hunts for an echo: cocks the head, turns one ear, then the other, blinks, and looks ahead again.
sealed class BatIdle : Motion {
	const int Beats = 11;
	public BatIdle() { Length = 3; Frames = new[] { 0, 1 }; Fps = 8; }

	// over one beat: 0 = wings at the top, 0.42 = at the bottom, 1 = at the top again
	static readonly Curve arm = new Curve(0, -10, 0.42f, 20, 1, -10), sweep = new Curve(0, 7, 0.45f, -18, 1, 7), elbow = new Curve(0, -4, 0.3f, -2, 0.68f, 12, 1, -4),
		hand = new Curve(0, -5, 0.14f, 1, 0.47f, 76, 0.64f, 67, 1, -5), tip = new Curve(0, 6, 0.22f, -26, 0.52f, 20, 0.82f, 24, 1, 6);
	// over the loop
	static readonly Curve look = new Curve(0, 0, 0.8f, 0, 1.02f, 1, 1.95f, 0.9f, 2.25f, -0.1f, 2.5f, 0, 3, 0),
		earR = new Curve(0, 0, 1.05f, 0, 1.17f, 1, 1.4f, 0.85f, 1.56f, 0, 3, 0), earL = new Curve(0, 0, 1.42f, 0, 1.54f, 1, 1.8f, 0.85f, 1.98f, 0, 3, 0);

	/// Where in the beat, late by this part of one.
	static float Phase(float t, float late) { float b = t / 3 * Beats - late + 1; return b - (int)b; }

	static void Wing(Poser p, string arm_, string fore, string hand_, string finger, string tip_, float t, float late, float size) {
		float fold = hand.At(Phase(t, late)) * size;
		p[arm_].Turn(sweep.At(Phase(t, late)) * size, 0, arm.At(Phase(t, late)) * size);
		p[fore].Roll += elbow.At(Phase(t, late)) * size;
		p[hand_].Roll += fold;
		p[finger].Roll += fold * 0.33f; // a third, not half: its skin ends at the hip and would sweep over the neck; less, and it sticks out above the first finger
		p[tip_].Roll += tip.At(Phase(t, late + 0.04f)) * size;
	}

	public override void Pose(Poser p, float t) {
		// it beats harder while it climbs, softer while it sinks
		float effort = 1 + Wave.Of(t, Length, 2, 0.25f) * 0.07f;
		Wing(p, "armR", "foreR", "handR", "fingerR", "tipR", t, 0, effort);
		Wing(p, "armL", "foreL", "handL", "fingerL", "tipL", t, 0.03f, effort * 0.97f);

		// heaved up by the beat, highest just after the wings are down; wandering
		float heave = Wave.Of(t, Length, Beats, -0.33f), lean = Wave.Of(t, Length, 1, 0.2f) * 5, pump = Wave.Of(t, Length, Beats, -0.15f) * 3;
		p["bat"].Move(Wave.Of(t, Length) * 1.1f, heave * 0.8f * effort + Wave.Of(t, Length, 2) * 0.8f, 0);
		p["bat"].Turn(0, Wave.Of(t, Length, 2, 0.3f) * 2, lean);
		p["chest"].Turn(0, pump);

		float l = look.At(t);
		p["armR"].Roll += l * 6; // makes room for the ear
		p["head"].Turn(l * 20, -pump - Wave.Of(t, Length, 2, 0.3f) * 2 + l * -4, -lean * 0.8f + l * 14);
		p["head"].Move(0, heave * -0.25f, 0);
		float r = earR.At(t), e = earL.At(t), flick = Wave.Of(t, Length, Beats, 0.35f) * 2.5f;
		p["earR"].Turn(r * 45, flick + r * 14, r * -4);
		p["earL"].Turn(e * 45, -flick + e * 6, e * 20);
		if (t > 2.03f && t < 2.14f) { p["lids"].Show = 1; p["lids"].Size(1.04f); } // at once: half open they would flicker in the eyes

		float drag = Wave.Of(t, Length, 1, 0.08f) * -7;
		p["footR"].Turn(0, Wave.Of(t, Length, Beats, 0.1f) * 9 + 5, drag);
		p["footL"].Turn(0, Wave.Of(t, Length, Beats, -0.04f) * 8 + 5, -drag);
		p["tail"].Turn(0, Wave.Of(t, Length, Beats, 0.02f) * 11, drag * 1.3f);
	}
}
}
