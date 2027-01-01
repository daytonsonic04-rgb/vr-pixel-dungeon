// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Nervous and quick. Original: 0 1 0 2 at 5 fps: the body sinks by a pixel and slides aside over its standing feet, rises, sinks and slides to the other side; claws up.
/// Here: a deep dip to its left (-x), up, a dip to the other side, up, then a short double dip back; it leans into each slide and the raised claws are dragged along late, each in
/// its own rhythm. Then it stands high: the left claw turns its fingers to the viewer, gapes and snips twice while a front foot on the other side taps the floor. The mouth chews, the eye stalks twitch one by one.
sealed class CrabIdle : Motion {
	public CrabIdle() { Length = 2.8f; Frames = new[] { 0, 1, 0, 2 }; Fps = 5; }

	static readonly Curve aside = new Curve(0, 0, 0.24f, -1.15f, 0.42f, -1.2f, 0.66f, 0.1f, 0.9f, 1, 1.08f, 1.05f, 1.3f, 0, 1.46f, -0.6f, 1.6f, -0.4f, 1.76f, -0.8f, 2.02f, 0.15f, 2.3f, 0.1f, 2.8f, 0),
		sink = new Curve(0, 0, 0.22f, -1.4f, 0.42f, -1.25f, 0.64f, 0.25f, 0.88f, -1.3f, 1.06f, -1.15f, 1.28f, 0.2f, 1.45f, -0.85f, 1.6f, -0.15f, 1.75f, -0.95f, 2, 0.4f, 2.5f, 0.3f, 2.8f, 0),
		// the snipping claw: -1 gapes, 1 is shut
		snip = new Curve(0, 0, 1.85f, 0, 2.05f, -1, 2.14f, -1, 2.2f, 1, 2.27f, 1, 2.38f, -0.85f, 2.42f, -0.85f, 2.48f, 1, 2.56f, 1, 2.74f, 0, 2.8f, 0),
		// and how far it is turned to show its open fingers
		show = new Curve(0, 0, 1.66f, 0, 2, 1, 2.52f, 1, 2.8f, 0),
		reach = new Curve(0, 0, 1.8f, 0, 2.1f, 1, 2.22f, 0.6f, 2.36f, 1, 2.45f, 0.6f, 2.8f, 0),
		tap = new Curve(0, 0, 0.5f, 0, 2, 0, 2.1f, 1, 2.19f, 0, 2.24f, 0, 2.33f, 0.75f, 2.41f, 0, 2.8f, 0),
		eyeR = new Curve(0, 0, 0.5f, 0, 0.57f, 1, 0.72f, 0.8f, 0.8f, 0, 1.9f, 0, 1.97f, -0.7f, 2.3f, -0.6f, 2.4f, 0, 2.8f, 0),
		eyeL = new Curve(0, 0, 0.12f, 0, 0.2f, -0.6f, 0.3f, 0, 1.15f, 0, 1.22f, 1, 1.45f, 0.8f, 1.53f, 0, 2.8f, 0);

	/// A curve some seconds ago, round the end of the loop.
	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float x = aside.At(t), y = sink.At(t);
		ref var hull = ref p["hull"];
		hull.Move(x, y, 0);
		hull.Turn(x * 3, y * -2.5f, Late(aside, t, -0.03f) * 5.5f);

		// the claws are dragged along: how far the body has come since a moment ago (the axes of L are mirrored)
		float dragR = Late(aside, t, 0.13f) - x, dragL = x - Late(aside, t, 0.19f), fallR = Late(sink, t, 0.12f) - y, fallL = Late(sink, t, 0.17f) - y, r = reach.At(t), s = snip.At(t);
		p["armR"].Turn(0, -fallR * 7 + Wave.Of(t, Length, 2, 0.1f) * 3, dragR * 9);
		p["foreR"].Turn(0, -fallR * 5, dragR * 7);
		p["clawR"].Turn(Wave.Of(t, Length, 2, 0.3f) * 6, Wave.Of(t, Length, 3, 0.2f) * 5, dragR * 9);
		p["armL"].Turn(0, -fallL * 6 + Wave.Of(t, Length, 1, 0.6f) * 3 - r * 8, dragL * 6.5f + r * 5);
		p["foreL"].Turn(0, -fallL * 5, dragL * 5);
		p["clawL"].Turn(Wave.Of(t, Length, 1, 0.4f) * 5 - show.At(t) * 52, r * 12 + Wave.Of(t, Length, 2, 0.75f) * 4, dragL * 6.5f - r * 6);
		p["thumbL"].Roll += s > 0 ? s * 21 : s * 26; p["tipL"].Roll += s > 0 ? s * -18 : s * -10;
		p["thumbR"].Roll += Wave.Of(t, Length, 3, 0.5f) * 5;

		float chew = Wave.Of(t, Length, 11), chew2 = Wave.Of(t, Length, 11, 0.35f);
		p["mouthR"].Turn(0, chew2 * 10, chew * 16); p["mouthL"].Turn(0, chew * 10, chew2 * 16);
		p["eyeR"].Turn(0, eyeR.At(t) * 8, eyeR.At(t) * 16); p["eyeL"].Turn(0, eyeL.At(t) * 8, eyeL.At(t) * 16);

		CrabLegs.Stand(p); // after all that moves the hull: it keeps the feet on their spots
		float up = tap.At(t);
		if (up > 0) CrabLegs.Foot(p, 1, 1, up * 0.7f, up * 2.5f, up * 1.5f);
	}
}
}
