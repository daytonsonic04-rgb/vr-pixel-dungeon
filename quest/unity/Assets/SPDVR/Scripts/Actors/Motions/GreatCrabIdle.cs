// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A heavy fighter that parries everything. Original: 0 1 0 2 at 5 fps: sinks by a pixel and slides aside over its feet, to either side in turn, the huge claw held high.
/// Here: slow, with the body giving way under the huge left claw (deep and leaning), rising, and sinking less to the other side; the claw sways late in an arc, like a shield.
/// As the body rises the claw slowly gapes; then it clacks shut, and the whole crab jolts and sinks. In between, the small right claw picks food to the mouth, three quick nips,
/// while the feelers chew; the eye stalks look slowly from side to side, one a little after the other.
sealed class GreatCrabIdle : Motion {
	public GreatCrabIdle() { Length = 3.8f; Frames = new[] { 0, 1, 0, 2 }; Fps = 5; }

	// + is the side of the small claw. All begin and end at a turning point, so that the loop runs through
	static readonly Curve aside = new Curve(0, 1, 0.95f, -1.6f, 1.2f, -1.6f, 1.95f, 0.1f, 2.1f, 0.1f, 2.75f, -0.8f, 3.8f, 1);
	static readonly Curve sink = new Curve(0, -0.9f, 0.45f, 0.1f, 1, -1.5f, 1.2f, -1.4f, 1.95f, 0.5f, 2.08f, 0.5f, 2.17f, -0.7f, 2.3f, -0.2f, 2.75f, -1, 3.25f, 0.1f, 3.8f, -0.9f);
	static readonly Curve lean = new Curve(0, 2.5f, 1, -5, 1.2f, -5, 1.95f, 1, 2.1f, 1, 2.75f, -2.5f, 3.8f, 2.5f);
	static readonly Curve jolt = new Curve(0, 0, 2.08f, 0, 2.15f, 1, 2.26f, -0.5f, 2.4f, 0.2f, 2.55f, 0, 3.8f, 0);
	// the huge claw: outwards, and how far it gapes (1) or is shut (-1); and how far it turns its flat side to the enemy meanwhile
	static readonly Curve sway = new Curve(0, -5, 0.3f, -7, 1.3f, 9, 2.1f, -2, 3.0f, 5, 3.8f, -5);
	static readonly Curve gape = new Curve(0, 0, 1.0f, 0, 1.95f, 1, 2.08f, 1.05f, 2.15f, -0.9f, 2.4f, -0.75f, 3.1f, 0, 3.8f, 0);
	static readonly Curve show = new Curve(0, 0, 1.05f, 0, 1.9f, 1, 2.2f, 0.9f, 3.1f, 0, 3.8f, 0);
	// the small claw: to the mouth
	static readonly Curve pick = new Curve(0, 0.05f, 0.2f, 1, 0.42f, 0.1f, 0.62f, 1, 1, 0, 2.5f, 0, 2.9f, -0.25f, 3.25f, 1, 3.5f, 1, 3.8f, 0.05f);
	static readonly Curve look = new Curve(0, -20, 0.5f, -20, 1.3f, 24, 1.9f, 24, 2.3f, 0, 2.7f, 0, 3.5f, -20, 3.8f, -20);

	public override void Pose(Poser p, float t) {
		float j = jolt.At(t), g = gape.At(t), s = sway.At(t), k = pick.At(t);
		p["hull"].Move(aside.At(t), sink.At(t), j * 0.4f);
		p["hull"].Turn(-s * 0.35f, 1.5f * Wave.Of(t, Length, 1, 0.3f) + j * 3 + k * 1.5f, lean.At(t));

		p["armL"].Turn(0, -g * 4, s * 0.8f);
		p["foreL"].Turn(0, Wave.Of(t, Length, 1, 0.6f) * 4, s * 0.5f);
		p["clawL"].Turn(s - show.At(t) * 45, g * 5 + j * 6, s * 0.6f);
		p["thumbL"].Roll += g > 0 ? -g * 30 : -g * 22;
		p["tipL"].Roll += g > 0 ? g * 16 : g * 19;

		p["armR"].Turn(0, k * 6, -k * 14);
		p["foreR"].Turn(0, 14 - k * 10, -k * 26);
		p["clawR"].Turn(-k * 58, 14 - k * 24, 0); // held a little lower than at rest, so that it leaves the eyes free
		p["thumbR"].Roll += k * 20 - 11;

		float chew = Wave.Of(t, Length, 9);
		p["mouthR"].Turn(0, chew * 9, chew * 13); p["mouthL"].Turn(0, -chew * 9, Wave.Of(t, Length, 9, 0.35f) * 13);

		float late = look.At(t < 0.12f ? t - 0.12f + Length : t - 0.12f);
		p["eyeR"].Turn(look.At(t), 0, look.At(t) * 0.6f - lean.At(t) * 0.8f);
		p["eyeL"].Turn(-late, 0, -late * 0.6f + lean.At(t) * 0.8f); // its axes are mirrored
		CrabLegs.Stand(p); // stays the LAST line: it reads what was done to the hull and keeps the feet on their spots
	}
}
}
