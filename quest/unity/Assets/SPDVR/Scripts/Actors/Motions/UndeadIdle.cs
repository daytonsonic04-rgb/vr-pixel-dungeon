// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: stands stock-still for 1.1 s, slightly stooped, arms hanging; then the skull hops off the neck and rolls once round its middle like a wheel,
/// beard to the viewer's right (+x) first, in 0.25 s. The body does not move meanwhile. Here: three of its rounds, with one roll.
/// 0-2.3 s: loose bones that barely hold together: they sway over planted feet, ribs rise and rattle, arms dangle late, one claw twitches, then the other,
/// the heavy skull lolls to one side, then the other, and its teeth chatter twice, the beard swinging after.
/// 2.3-2.5: knees and shoulders dip, the skull cocks the wrong way. 2.5-3.1: it hops off the bare neck and rolls a full turn, jaw and beard flung outwards,
/// the shoulders lean against it and the arms spread. 3.1: clack, back on the neck: knees give, the jaw snaps shut, the skull rocks past upright, and ribs, arms and beard swing on.
/// The roll is a NEGATIVE roll of "skull". Past half a turn (-180) it goes on from +180, so that it ends at 0, not at -360:
/// an attack fades the idle out, and a leftover whole turn would be seen unwinding.
sealed class UndeadIdle : Motion {
	public UndeadIdle() { Glances = true; Length = 4; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3 }; Fps = 12; }

	// the roll
	static readonly Curve spin = new Curve(2.28f, 0, 2.48f, 12, 2.61f, -42, 3, -318, 3.11f, -368, 3.25f, -355, 3.4f, -362, 3.56f, -360);
	static readonly Curve lift = new Curve(2.3f, 0, 2.45f, -0.3f, 2.58f, 3.1f, 2.8f, 3.9f, 3.01f, 3.1f, 3.11f, -0.2f, 3.19f, 0.6f, 3.27f, 0);
	static readonly Curve sink = new Curve(2.26f, 0, 2.46f, -1.1f, 2.58f, 0.1f, 2.8f, -0.1f, 3.09f, 0, 3.18f, -1.2f, 3.38f, 0.1f, 3.58f, -0.2f, 3.8f, 0);
	static readonly Curve bow = new Curve(2.26f, 0, 2.47f, 9, 2.6f, -5, 2.85f, -3, 3.08f, -2, 3.2f, 8, 3.42f, -2.5f, 3.65f, 1, 3.9f, 0);
	/// The shoulders lean away from where the beard is.
	static readonly Curve lean = new Curve(2.46f, 0, 2.66f, -5, 2.95f, 5, 3.18f, -2, 3.4f, 1, 3.6f, 0);
	static readonly Curve spread = new Curve(2.3f, 0, 2.5f, -5, 2.74f, 24, 3.02f, 20, 3.24f, -6, 3.5f, 6, 3.72f, -2, 3.95f, 0);
	static readonly Curve spreadL = new Curve(2.32f, 0, 2.54f, -4, 2.68f, 4, 2.96f, 30, 3.08f, 26, 3.3f, -4, 3.58f, 5, 3.8f, -1, 3.98f, 0);
	static readonly Curve swingL = new Curve(2.3f, 0, 2.54f, 16, 2.7f, 8, 2.98f, -24, 3.1f, -18, 3.33f, 10, 3.6f, -6, 3.82f, 2, 3.98f, 0);
	static readonly Curve swing = new Curve(2.3f, 0, 2.52f, 12, 2.76f, -16, 3.05f, -8, 3.26f, 14, 3.52f, -7, 3.76f, 3, 3.98f, 0);
	static readonly Curve rattle = new Curve(2.4f, 0, 2.5f, -0.3f, 2.62f, 0.35f, 3.08f, 0, 3.16f, -0.6f, 3.24f, 0.4f, 3.32f, -0.25f, 3.4f, 0.15f, 3.5f, 0);
	// teeth: twice a double clack, then flung open in the roll
	static readonly Curve jaw = new Curve(0.5f, 0, 0.58f, 19, 0.66f, 0, 0.74f, 15, 0.81f, 0, 1.55f, 0, 1.63f, 15, 1.7f, 0, 1.78f, 20, 1.86f, 0, 1.93f, 9, 1.99f, 0,
		2.5f, 0, 2.68f, 17, 3, 17, 3.13f, 0, 3.2f, 7, 3.27f, 0);
	static readonly Curve beard = new Curve(0.5f, 0, 0.64f, 7, 0.78f, -6, 0.92f, 5, 1.1f, 0, 1.58f, 0, 1.72f, 8, 1.86f, -7, 2, 6, 2.2f, 0, 2.5f, 0, 2.7f, -10, 3, -10, 3.2f, 10, 3.36f, -7, 3.55f, 4, 3.75f, 0);
	static readonly Curve beardSide = new Curve(2.46f, 0, 2.64f, 20, 2.98f, 18, 3.18f, -20, 3.36f, 12, 3.55f, -6, 3.78f, 0);
	static readonly Curve beardLong = new Curve(2.5f, 1, 2.7f, 1.16f, 3, 1.16f, 3.14f, 0.92f, 3.28f, 1.04f, 3.42f, 1);
	static readonly Curve loll = new Curve(0, 0, 0.45f, 8, 1.15f, 10, 1.5f, -5, 2.1f, -8, 2.46f, 0, 4, 0);
	static readonly Curve look = new Curve(0, 0, 0.5f, 9, 1.2f, 11, 1.55f, -12, 2.1f, -13, 2.46f, 0, 4, 0);
	static readonly Curve clawR = new Curve(0.9f, 0, 1, -38, 1.1f, 12, 1.2f, -26, 1.36f, 0, 2.5f, 0, 2.7f, -35, 3.02f, -30, 3.2f, 20, 3.5f, 0);
	static readonly Curve clawL = new Curve(1.24f, 0, 1.34f, -34, 1.44f, 14, 1.54f, -30, 1.7f, 0, 2.54f, 0, 2.76f, -35, 3.05f, -30, 3.24f, 20, 3.55f, 0);

	public override void Pose(Poser p, float t) {
		float sway = Wave.Of(t, Length, 1), breath = 0.5f - 0.5f * Wave.Of(t, Length, 2, 0.25f);

		float down = sink.At(t) - 0.25f * (1 - breath);
		p["body"].Move(sway * 0.8f, down, 0);
		float knee = down < 0 ? (float)Math.Sqrt(-down / 1.8f) * 42 : 0;
		p["legR"].Pitch -= knee; p["shinR"].Pitch += knee * 2; p["legL"].Pitch -= knee; p["shinL"].Pitch += knee * 2;
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		float side = sway * 4 + lean.At(t), fore = bow.At(t) - breath * 3.5f;
		p["torso"].Turn(Wave.Of(t, Length, 1, 0.8f) * 3, fore, side);
		p["hips"].Turn(0, -fore * 0.5f, -side * 0.6f);
		float r = rattle.At(t) + Wave.Of(t, Length, 36) * 0.07f * breath;
		p["ribs"].Move(0, breath * 0.6f + r, 0);
		p["ribs"].Turn(0, -breath * 4, r * 5);
		p["ribs"].Size(1 + breath * 0.05f, 1, 1 + breath * 0.08f);

		// arms: loose, later than the body, and not as a pair
		float s = swing.At(t), late = swingL.At(t), o = spread.At(t), o2 = spreadL.At(t);
		p["armR"].Move(0, breath * 0.35f, 0); p["armL"].Move(0, breath * 0.35f, 0);
		p["armR"].Turn(0, Wave.Of(t, Length, 2, -0.18f) * 5 + s, -side * 0.6f - o);
		p["armL"].Turn(0, Wave.Of(t, Length, 1, -0.3f) * 7 + late, -side * 0.6f + o2);
		float clear = down < 0 ? down * 24 : 0; // elbows bend so that the claws stay off the floor
		p["foreR"].Turn(0, clear + Wave.Of(t, Length, 2, -0.3f) * 6 + swing.At(t - 0.07f) * 1.2f, -o * 0.4f);
		p["foreL"].Turn(0, clear + Wave.Of(t, Length, 1, -0.42f) * 8 + swingL.At(t - 0.06f) * 0.9f, o2 * 0.25f);
		p["handR"].Turn(0, Wave.Of(t, Length, 2, -0.42f) * 8); p["handL"].Turn(0, Wave.Of(t, Length, 1, -0.54f) * 10);
		p["fingersR"].Pitch += clawR.At(t); p["fingersL"].Pitch += clawL.At(t);

		// the head stays level while the body bows under it
		p["head"].Turn(look.At(t), -fore * 0.7f, loll.At(t) - side * 0.5f);
		float roll = spin.At(t); if (roll < -180) roll += 360;
		p["skull"].Move(0, lift.At(t), 0); p["skull"].Roll += roll;
		p["jaw"].Pitch += jaw.At(t);
		p["beardTip"].Turn(0, beard.At(t) + Wave.Of(t, Length, 2, -0.2f) * 3, beardSide.At(t) + loll.At(t - 0.12f) * 0.9f + Wave.Of(t, Length, 1, -0.15f) * 2);
		p["beardTip"].Size(1, beardLong.At(t), 1);
	}
}
}
