// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original floats on the spot: two frames, 0.2 s each, over and over; arms held out to both sides with hanging claws, and only the tail of
/// the robe sweeps from hanging down to streaming out sideways. Both rows use this: Poser.Row 0 is the wraith, 1 the tormented spirit.
/// Here: the spirit hangs in the air as if in slow water. Twice per loop a wave runs down the robe, each link later and wider than the one above, and
/// throws the tail from one side, out behind, to the other; the torn strips flutter round it. The body drifts up and down, and once per loop
/// to the side and back, leaning into it. The arms stay out but are carried up and down, left and right not in step, hands and cuffs late,
/// the claws opening and curling one after another. Once per loop it senses the living: the hood tilts, the eyes narrow to slits, and the claws of
/// one hand (at -x) stretch wide, close, and let go again.
sealed class WraithIdle : Motion {
	public WraithIdle() { Length = 4; Frames = new[] { 0, 1 }; Fps = 5; }

	static readonly Curve tilt = new Curve(0, 0, 1.5f, 0, 2.2f, 1, 2.95f, 1, 3.7f, -0.08f, 4, 0);
	static readonly Curve narrow = new Curve(0, 1, 1.75f, 1, 2.1f, 0.45f, 2.9f, 0.5f, 3.15f, 1.2f, 3.5f, 1, 4, 1);
	/// Of the sensing hand: below 0 stretched, above 0 closed.
	static readonly Curve grasp = new Curve(0, 0, 1.6f, 0, 2.3f, -1, 2.6f, -1, 3.05f, 1, 3.3f, 0.9f, 3.9f, 0, 4, 0);

	public override void Pose(Poser p, float t) {
		float sense = tilt.At(t), uneasy = p.Row == 1 ? 1 : 0;

		// drifting
		float side = Wave.Of(t, Length), rise = Wave.Of(t, Length, 2, 0.1f);
		p["spirit"].Move(side * 1.1f + uneasy * 0.1f * Wave.Flicker(p.Time, 2.2f, p.Seed), 2.4f + rise * 0.9f, Wave.Of(t, Length, 1, 0.3f) * 0.5f);
		p["spirit"].Turn(Wave.Of(t, Length, 1, 0.1f) * 4, Wave.Of(t, Length, 1, 0.55f) * 2, Wave.Of(t, Length, 1, 0.22f) * 4);

		// breathing, and the hood that looks at you all the same
		float breath = Wave.Of(t, Length, 2, 0.95f);
		p["chest"].Turn(Wave.Of(t, Length, 1, 0) * 2.5f, -breath * 3, Wave.Of(t, Length, 1, 0.12f) * 2);
		p["chest"].Size(1 + breath * 0.02f, 1 + breath * 0.02f, 1 + breath * 0.035f);
		p["head"].Turn(-Wave.Of(t, Length, 1, 0.03f) * 6, Wave.Of(t, Length, 2, 0.8f) * 3 + sense * 5, -Wave.Of(t, Length, 1, 0.1f) * 4 + sense * 15 + uneasy * 1.2f * Wave.Flicker(p.Time, 2.6f, p.Seed + 3));
		p["eyes"].Size(1, narrow.At(t), 1);
		p["peak"].Turn(Wave.Of(t, Length, 1, 0.8f) * 9, Wave.Of(t, Length, 2, 0.6f) * 7, 0);

		// the tail: the wave comes later and grows on its way down
		Link(p, "skirt", t, 0, 4, 3);
		Link(p, "tail1", t, 0.07f, 7, 6);
		Link(p, "tail2", t, 0.16f, 8, 7);
		Link(p, "tail3", t, 0.28f, 10, 9);
		float reach = Wave.Of(t, Length, 4, -0.55f); // longest when it streams out to a side
		// evenly in the upper links, or the ones below would be sheared; only the tip is drawn out to a point
		p["tail1"].Size(1.25f + 0.08f * reach); p["tail2"].Size(1.02f + 0.04f * reach); p["tail3"].Size(0.85f, 1.5f + 0.2f * reach, 0.85f);
		Shred(p, "shredF", t, 0.15f, 7, 5, 3, 0);
		Shred(p, "shredR", t, 0.22f, 12, 7, 5, 1);
		Shred(p, "shredL", t, 0.3f, 12, 7, 4, 2);
		Shred(p, "shredBR", t, 0.26f, 14, 10, 3, 3);
		Shred(p, "shredBL", t, 0.35f, 14, 10, 5, 4);

		Veil(p, "veilR1", "veilR2", t, 0.3f); Veil(p, "veilM1", "veilM2", t, 0.42f); Veil(p, "veilL1", "veilL2", t, 0.55f);

		Arm(p, "armR", "foreR", "cuffR", "handR", "clawR1", "clawR2", "clawR3", t, 0.05f, 0, -0.5f * sense);
		p["foreR"].Yaw += 14 * sense; // out of the way of the face
		Arm(p, "armL", "foreL", "cuffL", "handL", "clawL1", "clawL2", "clawL3", t, 0.4f, grasp.At(t), sense);
	}

	/// Floats out behind, waving up and down and a little from side to side; never forwards.
	void Link(Poser p, string bone, float t, float late, float roll, float back) {
		p[bone].Turn(0, back * (2.4f + Wave.Of(t, Length, 2, 0.42f - late)), roll * (1 + 0.14f * Wave.Of(t, Length, 1, 0.1f - late)) * Wave.Of(t, Length, 2, -late)); // no two sweeps alike
	}

	void Shred(Poser p, string bone, float t, float late, float roll, float back, int quick, int which) {
		p[bone].Turn(0, back * (0.5f + 0.7f * Wave.Of(t, Length, 2, 0.35f - late)) + 4 * Wave.Of(t, Length, quick, which * 0.37f + p.Seed),
			roll * Wave.Of(t, Length, 2, -late) + 4 * Wave.Of(t, Length, quick + 1, which * 0.23f + p.Seed));
	}

	void Veil(Poser p, string upper, string lower, float t, float late) {
		p[upper].Turn(0, 5 + 5 * Wave.Of(t, Length, 2, -late), 6 * Wave.Of(t, Length, 1, 0.1f - late));
		p[lower].Turn(0, 5 + 10 * Wave.Of(t, Length, 2, -late - 0.15f), 10 * Wave.Of(t, Length, 1, -late));
	}

	/// shift: where in the swell this arm is; grasp: what the hand does of its own; lift: 1 = reaches up a little.
	void Arm(Poser p, string arm, string fore, string cuff, string hand, string claw1, string claw2, string claw3, float t, float shift, float grasp, float lift) {
		float a = -8 - 9 * Wave.Of(t, Length, 2, shift) - 7 * lift, f = -8 * Wave.Of(t, Length, 2, shift - 0.14f) - 9 * lift;
		p[arm].Turn(12 + 5 * Wave.Of(t, Length, 1, shift + 0.2f), a);
		p[fore].Turn(22 + 5 * Wave.Of(t, Length, 1, shift), f);
		p[cuff].Turn(0, -(a + f) + 7 * Wave.Of(t, Length, 2, shift - 0.35f), 6 * Wave.Of(t, Length, 1, shift - 0.1f));
		p[hand].Turn(0, 12 * Wave.Of(t, Length, 2, shift - 0.3f) - 12 * lift + 10 * grasp, 0);
		Claw(p, claw1, t, shift, 0, grasp, -1); Claw(p, claw2, t, shift, 0.12f, grasp, 0); Claw(p, claw3, t, shift, 0.24f, grasp, 1);
	}

	void Claw(Poser p, string claw, float t, float shift, float late, float grasp, int which) {
		p[claw].Turn(which * (grasp < 0 ? -grasp * 14 : -grasp * 8), 13 * Wave.Of(t, Length, 2, shift - 0.4f - late) + (grasp < 0 ? 32 : 30) * grasp, 0);
	}
}
}
