// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// How its time runs: a loop for as long as the mimic walks. t = (seconds since it began to walk) % Length, so it starts at 0, which is the pose the idle
/// begins with, on the floor. It is a whole pose by itself and takes the idle's place; it is not added on top of it (Calm = 0). Hit means nothing here.
///
/// The original (3 4 5 6 6 5 4, 10 a second: 0.7 s): one hop. 0.1 s on the floor with the lid a little open, 0.1 s on the floor with the lid 1 px higher
/// and the tongue 1 px lower; then the whole chest 1 px up, 0.2 s 2 px up, 1 px up, the lid staying wide and the tongue bent, its root out to the side and
/// its tip back towards the lock; 0.1 s on the floor again. No teeth but those of the idle.
/// Here the same hop, thrown and falling as a thing does. It leaves the floor with its front edge first and comes down on that edge first, as in the
/// approved stills of these frames; lock and tongue come late. It goes forward because the game moves it, not by itself.
sealed class MimicRun : Motion {
	public MimicRun() { Length = 0.7f; Calm = 0; Frames = new[] { 3, 4, 5, 6, 6, 5, 4 }; Fps = 10; }

	/// In the air between these, and how high, px: 1 px in the middle of frame 5, 2 px through both of frame 6.
	const float Off = 0.18f, Down = 0.62f, High = 2.2f;

	static readonly Curve
		/// Degrees the lid is further open than in frame 3.
		lid = new Curve(0, 0, 0.15f, 8, 0.25f, 8, 0.4f, 10, 0.55f, 8, 0.7f, 0),
		/// Tips up round the back edge, then down round the front edge.
		rear = new Curve(0, 0, 0.1f, 0, Off, -4, 0.38f, 0, 0.7f, 0),
		tip = new Curve(0, 0, 0.42f, 0, Down, 4, 0.7f, 0),
		/// It gives a little before it jumps and when it lands.
		tall = new Curve(0, 0.975f, 0.1f, 0.955f, Off, 1.02f, 0.4f, 1, Down, 1.02f, 0.67f, 0.965f, 0.7f, 0.975f),
		lockOut = new Curve(0, 3, 0.12f, 1, 0.22f, 9, 0.4f, 4, 0.58f, 2, 0.66f, 9, 0.7f, 3),
		/// How far the tongue is bent sideways, and how it sags with the rise and lifts with the fall, both 0 to 1.
		bend = new Curve(0, 0, 0.18f, 0, 0.32f, 1, 0.5f, 1, 0.66f, 0, 0.7f, 0),
		sag = new Curve(0, 0, 0.17f, 1, 0.3f, 0.6f, 0.45f, -0.6f, 0.6f, -0.4f, 0.7f, 0);

	static float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + 0.7f : t); }

	public override void Pose(Poser p, float t) {
		float k = (t - Off) / (Down - Off) * 2 - 1; // -1..1 in the air
		ref var body = ref p["body"];
		body.Squash(tall.At(t)); body.Y += High * Math.Max(0, 1 - k * k);
		p["rear"].Pitch += rear.At(t); p["box"].Pitch += tip.At(t);
		p["lid"].Pitch -= MimicBody.Open + lid.At(t); p["lock"].Pitch -= lockOut.At(t);
		MimicBody.Alive(p, 1);
		Link(ref p["tongue2"], t, 0, 6, 2);
		Link(ref p["tongue3"], t, 0.01f, 16, 3);
		Link(ref p["tongue4"], t, 0.02f, 6, 5);
		Link(ref p["tongue5"], t, 0.03f, -30, 6);
		Link(ref p["tongue6"], t, 0.04f, -30, 7);
	}

	static void Link(ref Joint j, float t, float late, float side, float down) => j.Turn(Late(bend, t, late) * side, Late(sag, t, late) * down);
}
}
