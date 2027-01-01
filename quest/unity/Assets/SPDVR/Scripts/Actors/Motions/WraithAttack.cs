// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original: 0.1 s at rest, 0.1 s with both hands thrown up beside the hood, claws to the sky, 0.1 s with both claws slashing at once, which
/// leaves curved tracks in the air from above the hood down to the shoulders; then the blow lands (0.3 s). Both rows use this.
/// Here: the spirit draws back and rises, the chest leans back, both arms fly up beside the hood with the claws spread and the eyes wide, the right one
/// a little ahead. Then it shoots forward, chest first with the eyes on the target, and shoulders, elbows, hands and claws whip over the top and down to the
/// front, each later than the one before, tearing the tracks open behind them from the top down. The arms follow through down and inwards, the spirit glides
/// back past its place, the arms float out again. Skirt, tail, torn strips, cuffs, veil and hood point stream behind in the lunge, swing forward under the
/// body when it stops, and settle last.
sealed class WraithAttack : Motion {
	public WraithAttack() { Length = 1; Hit = 0.3f; Frames = new[] { 0, 2, 3 }; Fps = 10; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.14f, -1.6f, 0.19f, -1.2f, 0.3f, 5, 0.335f, 4.9f, 0.62f, -0.7f, 0.82f, 0.15f, 1, 0),
		up = new Curve(0, 0, 0.15f, 1.3f, 0.3f, -0.4f, 0.4f, -0.7f, 0.66f, 0.4f, 1, 0),
		lean = new Curve(0, 0, 0.14f, -4, 0.28f, 9, 0.34f, 8, 0.62f, -3, 1, 0),
		bow = new Curve(0, 0, 0.14f, -15, 0.18f, -13, 0.29f, 18, 0.38f, 21, 0.66f, -4, 0.84f, 1, 1, 0),
		twist = new Curve(0, 0, 0.13f, 7, 0.28f, -7, 0.4f, -4, 0.66f, 3, 1, 0),
		nod = new Curve(0, 0, 0.14f, 12, 0.3f, -24, 0.38f, -23, 0.68f, 5, 1, 0),
		eyes = new Curve(0, 1, 0.13f, 1.4f, 0.2f, 1.35f, 0.3f, 0.82f, 0.42f, 0.85f, 0.7f, 1.05f, 1, 1),
		// the arms
		armYaw = new Curve(0, 0, 0.13f, 24, 0.19f, 25, 0.255f, 8, 0.305f, -34, 0.34f, -40, 0.46f, -50, 0.7f, 8, 1, 0),
		armPitch = new Curve(0, 0, 0.13f, -50, 0.19f, -56, 0.3f, -36, 0.34f, -30, 0.47f, 14, 0.72f, -9, 0.87f, 2, 1, 0),
		foreYaw = new Curve(0, 0, 0.14f, 34, 0.22f, 44, 0.3f, 38, 0.35f, 32, 0.48f, -4, 0.74f, 8, 1, 0),
		forePitch = new Curve(0, 0, 0.15f, -30, 0.21f, -34, 0.3f, 8, 0.35f, 10, 0.48f, 16, 0.74f, -8, 1, 0),
		hand = new Curve(0, 0, 0.05f, 14, 0.16f, -24, 0.24f, -44, 0.305f, 2, 0.345f, 4, 0.47f, 34, 0.77f, -12, 1, 0),
		claw = new Curve(0, 0, 0.15f, -26, 0.26f, -32, 0.31f, 4, 0.35f, 10, 0.5f, 38, 0.8f, -8, 1, 0),
		spread = new Curve(0, 0, 0.14f, 16, 0.25f, 14, 0.34f, 2, 0.5f, -3, 1, 0),
		late = new Curve(0, 0, 0.1f, 0.028f, 0.3f, 0.008f, 0.55f, 0.045f, 1, 0),
		// the tail stays swept out to one side, as in the original
		sweep = new Curve(0, 0, 0.14f, 0.8f, 0.34f, 1, 0.66f, -0.25f, 0.85f, 0.08f, 1, 0),
		// what trails behind: 1 = streaming back, minus = swung forward
		drag = new Curve(0, 0, 0.1f, -0.35f, 0.18f, -0.1f, 0.3f, 1, 0.47f, -1.05f, 0.67f, 0.35f, 0.84f, -0.1f, 1, 0);

	static readonly Curve[] open = { new Curve(0.19f, 0, 0.235f, 1), new Curve(0.225f, 0, 0.27f, 1), new Curve(0.255f, 0, 0.3f, 1) },
		shut = { new Curve(0.315f, 1, 0.37f, 0), new Curve(0.345f, 1, 0.4f, 0), new Curve(0.375f, 1, 0.43f, 0) };
	static readonly string[] trackR = { "trackR1", "trackR2", "trackR3" }, trackL = { "trackL1", "trackL2", "trackL3" };
	static readonly float[] edge = { 100, 62, 26, -10 };

	/// Drag of a part that comes this much later; whatever the delay, at rest at both ends.
	static float Drag(float t, float delay) { float u = t / 0.9f; return drag.At(t - delay * (u >= 1 ? System.Math.Max(0, (1 - t) * 10) : 1)); }

	public override void Pose(Poser p, float t) {
		p["spirit"].Move(0, up.At(t), ahead.At(t));
		p["spirit"].Turn(0, lean.At(t));
		p["chest"].Turn(twist.At(t), bow.At(t), twist.At(t) * 0.4f);
		p["head"].Turn(-twist.At(t), nod.At(t));
		p["eyes"].Size(1, eyes.At(t), 1);

		Arm(p, t, ref p["armR"], ref p["foreR"], ref p["cuffR"], ref p["handR"], ref p["clawR1"], ref p["clawR2"], ref p["clawR3"]);
		Arm(p, t - late.At(t), ref p["armL"], ref p["foreL"], ref p["cuffL"], ref p["handL"], ref p["clawL1"], ref p["clawL2"], ref p["clawL3"]);

		float w = sweep.At(t), a = Drag(t, 0), b = Drag(t, 0.03f), c = Drag(t, 0.06f), d = Drag(t, 0.09f);
		float Behind(float x) => x < 0 ? x * 0.25f : x; // the tail never swings forward under it
		p["skirt"].Turn(0, Behind(a) * 8, w * 4);
		p["tail1"].Turn(0, Behind(b) * 9, w * 5); p["tail2"].Turn(0, Behind(c) * 10, w * 6); p["tail3"].Turn(0, Behind(d) * 12, w * 8);
		p["shredF"].Turn(0, Behind(b) * 12); p["shredR"].Turn(0, b * 18, b * -5); p["shredL"].Turn(0, c * 20, c * 5);
		p["shredBR"].Turn(0, c * 22); p["shredBL"].Turn(0, d * 20);
		p["peak"].Turn(0, b * -16);
		p["veilR1"].Turn(0, b * 20); p["veilM1"].Turn(0, a * 24); p["veilL1"].Turn(0, c * 22);
		p["veilR2"].Turn(0, d * 24); p["veilM2"].Turn(0, c * 26); p["veilL2"].Turn(0, d * 28);

		for (int i = 0; i < 3; i++) { Track(ref p[trackR[i]], i, t); Track(ref p[trackL[i]], i, t - 0.01f); }
	}

	static void Arm(Poser p, float t, ref Joint arm, ref Joint fore, ref Joint cuff, ref Joint hand_, ref Joint claw1, ref Joint claw2, ref Joint claw3) {
		float up = armPitch.At(t), bend = forePitch.At(t);
		arm.Turn(armYaw.At(t), up);
		fore.Turn(foreYaw.At(t), bend);
		cuff.Turn(0, -(up + bend) * 0.6f + Drag(t, 0.03f) * 18);
		hand_.Turn(0, hand.At(t));
		float s = spread.At(t);
		claw1.Turn(-s, claw.At(t)); claw2.Turn(0, claw.At(t - 0.012f)); claw3.Turn(s, claw.At(t - 0.024f));
	}

	/// Tears open from its upper end, later closes towards its lower one.
	static void Track(ref Joint j, int i, float t) {
		float o = open[i].At(t), s = shut[i].At(t), f = o * s;
		if (f < 0.4f) return;
		float from = s < 1 ? edge[i + 1] : edge[i];
		j.Show = 1; j.Size(f);
		j.Move(4.6f * (1 - f), 7.8f * Sculptor.Sin(from) * (1 - f), (1 + 7.8f * Sculptor.Cos(from)) * (1 - f));
	}
}
}
