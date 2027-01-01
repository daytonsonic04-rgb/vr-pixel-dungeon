// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original (12 fps, 1.17 s, here three times): stands like a statue, sword level at his side and pointing at the enemy, the other fist raised; then the front
/// foot (footR) lifts toes first, the fist (handR) jerks up with it, and the foot stamps down. Impatient, proud, heavy.
/// Here, 3.5 s: one deep, slow breath (chest, then plates, then beard and cape; the sword's heavy point sinks late and comes up again) while he turns his head
/// from one side to the other and blinks once. At 1.85 s his weight goes over to the leg on the sword side, he draws himself up, chin high, the foot comes up toes
/// first and the fist with it; a moment of threat; at 2.42 s foot and fist come down together, the body sinks into the blow, and crown, plates, beard, cape and
/// sword shake after it, each in its own time. A second, smaller, grumbling stamp at 2.86 s, then he stands again.
sealed class KingIdle : Motion {
	public KingIdle() { Length = 3.5f; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2 }; Fps = 12; }

	const float Stamp = 2.42f, Again = 2.86f;
	// 0..1: lungs full
	static readonly Curve breath = new Curve(0, 0, 0.95f, 1, 1.75f, 0.1f, 2.22f, 1.15f, 2.35f, 1.15f, 2.55f, -0.1f, 3.5f, 0);
	// 0..1: drawn up on the leg of the sword side, before the stamp
	static readonly Curve rear = new Curve(0, 0, 1.8f, 0, 2.2f, 1, 2.34f, 1.06f, 2.44f, 0.15f, 2.6f, 0.25f, 2.76f, 0.4f, 2.88f, 0.1f, 3.4f, 0, 3.5f, 0);
	static readonly Curve lift = new Curve(0, 0, 1.95f, 0, 2.2f, 2.2f, 2.34f, 2.45f, Stamp, 0, 2.64f, 0, 2.77f, 1, Again, 0, 3.5f, 0);
	static readonly Curve toes = new Curve(0, 0, 1.85f, 0, 2.08f, -22, 2.34f, -16, Stamp, 0, 2.6f, 0, 2.75f, -14, Again, 0, 3.5f, 0);
	static readonly Curve fist = new Curve(0, 0, 1.9f, -0.12f, 2.2f, 1, 2.34f, 1.1f, 2.46f, -0.55f, 2.62f, 0.1f, 2.77f, 0.4f, 2.9f, -0.25f, 3.1f, 0.04f, 3.5f, 0);
	static readonly Curve look = new Curve(0, 0, 0.5f, -9, 0.95f, -9, 1.45f, 8, 1.85f, 7, 2.15f, 0, 3.5f, 0);
	static readonly Curve blink = new Curve(0, 0, 1.08f, 0, 1.13f, 1, 1.19f, 1, 1.25f, 0, 3.5f, 0);
	static readonly Curve frown = new Curve(0, 0, 0.5f, 0.3f, 1.8f, 0.3f, 2.15f, 1, 3, 0.8f, 3.5f, 0);
	static readonly Curve dip = new Curve(0, 0, 2.39f, 0, 2.47f, -0.6f, 2.64f, 0.08f, 2.84f, 0, 2.91f, -0.28f, 3.1f, 0.03f, 3.5f, 0);

	/// What hangs loose shakes after both stamps: swings per second, how fast it dies down, how much later it begins.
	static float Shake(float t, float perSecond, float dying, float late = 0) => One(t - Stamp - late, perSecond, dying) + 0.45f * One(t - Again - late, perSecond, dying);
	static float One(float t, float perSecond, float dying) => t <= 0 ? 0 : (float)(Math.Exp(-dying * t) * Math.Sin(t * perSecond * 2 * Math.PI));
	/// The same curve, some time later, round the loop.
	float Late(Curve c, float t, float by) => c.At(t < by ? t - by + Length : t - by);

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), b1 = Late(breath, t, 0.12f), b2 = Late(breath, t, 0.25f), r = rear.At(t), r1 = Late(rear, t, 0.08f), f = fist.At(t), f1 = Late(fist, t, 0.05f);
		float sway = Wave.Of(t, Length, 1, 0.9f);

		// hips and legs
		p["torso"].Move(-0.3f * b - 0.9f * r, 0.5f * b + 0.25f * r + dip.At(t), -0.25f * r);
		p["torso"].Turn(sway * 1.5f - 4 * r, -3 * b - 3 * r + 4 * Shake(t, 2.2f, 7), -1.2f * b - 4 * r);
		float hx = -0.25f * b - 0.7f * r, hy = 0.15f * b + 0.1f * r + dip.At(t);
		p["legR"].Move(hx, hy, 0); p["legL"].Move(hx, hy, 0);
		float up = lift.At(t);
		p["footR"].Turn(0, toes.At(t));
		p.Plant("legR", "shinR", "footR", 0, up, up * 0.55f);
		p.Plant("legL", "shinL", "footL");

		// breath
		p["chest"].Size(1 + 0.06f * b, 1 + 0.04f * b, 1 + 0.1f * b);
		float jolt = Shake(t, 4, 6, 0.02f);
		p["plateR"].Move(0, 0.45f * b1 - 0.5f * jolt, 0); p["plateR"].Turn(0, 0, -5 * b1 - 5 * f1 + 6 * jolt);
		p["plateL"].Move(0, 0.45f * b2 - 0.5f * jolt, 0); p["plateL"].Turn(0, 0, 5 * b2 - 6 * Shake(t, 3.6f, 6, 0.05f));

		// head: keeps its eyes on the enemy while the body leans
		p["head"].Turn(look.At(t) + 3 * r - sway, 2 * b + 0.5f * r - 7 * r1 + 6 * Shake(t, 2.6f, 7, 0.03f), 0.8f * b + 3 * r);
		p["brows"].Move(0, -0.35f * frown.At(t), 0.1f);
		p["lids"].Show = blink.At(t);
		p["crown"].Move(0, 0.8f * Math.Max(0, Shake(t, 3.2f, 6, 0.03f)), 0);
		p["crown"].Turn(0, 0, 4 * Shake(t, 4.3f, 5, 0.05f));
		p["beard"].Turn(-0.25f * (look.At(t) - Late(look, t, 0.15f)), -3 * b1 - 3 * r1 - 8 * Math.Max(0, Shake(t, 2.8f, 5, 0.05f)), sway);
		p["beardEnd"].Turn(0, -5 * b2 - 12 * Math.Max(-0.2f, Shake(t, 3, 4.5f, 0.12f)), 5 * Shake(t, 2.3f, 4, 0.1f) + 3 * Wave.Of(t, Length, 1, 0.65f));

		// the raised fist
		p["armR"].Turn(4 * f, -4 * b1 - 6 * f, 2 * b1);
		p["foreR"].Turn(4 * f1, 2 * b2 - 9 * f1);
		p["handR"].Turn(0, -14 * f1); p["handR"].Size(1 + 0.07f * r);

		// the sword: its point is heavy and late, and never leaves the enemy
		float heavy = 6 * Late(breath, t, 0.4f);
		p["armL"].Turn(0, 1.5f * b1 + 2 * r, 2 * b2);
		p["foreL"].Turn(0, 1.5f * b + 1.5f * r);
		p["sword"].Turn(3 * r1 - sway, heavy - 2 + 2 * Wave.Of(t, Length, 1, 0.25f) + 6 * Shake(t, 2.4f, 4.5f, 0.04f), 0);

		// skirt and cape
		p["skirtR"].Turn(0, 2 * b - 7 * up / 2.4f); p["skirtL"].Turn(0, 2 * b + 3 * r);
		p["cape"].Turn(0, 2.5f * b + 2 * r + 2 * Wave.Of(t, Length, 1, 0.8f) + 5 * Shake(t, 1.8f, 4, 0.04f), 1.5f * b + 4 * r);
		p["cape2"].Turn(0, 3 * Wave.Of(t, Length, 1, 0.65f) + 7 * Shake(t, 1.8f, 4, 0.12f), 2 * r1);
		p["cape3"].Turn(0, 4 * Wave.Of(t, Length, 1, 0.5f) + 9 * Shake(t, 1.8f, 4, 0.2f), 2 * Wave.Of(t, Length, 1, 0.3f));
	}
}
}
