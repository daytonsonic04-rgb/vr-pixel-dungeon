// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, from afar: the frames of the claw swipe, but a bolt in the colour of its mask leaves at once: arms wide to gather the spell, then the near arm (armL)
/// throws it. Hit: the moment of the throwing frame.
/// Here: both paws spring out to the sides, a spark at each, chest open; then both are thrust forwards beside the muzzle, the left one first and higher, and
/// between them a spiked star flares up and shoots off. It holds the pose, claws trembling, sparks dying on them, head, ears, mane and ruff blown back by
/// the recoil and the knees giving; then the arms sink, the right one first, the trunk swings back past its rest, and mane and tail settle last.
sealed class ShamanZap : Motion {
	public ShamanZap() { Length = 1; Hit = 0.084f; Frames = new[] { 2, 3, 0 }; Fps = 12; }
	// how much of each pose: arms wide, arms thrust
	static readonly Curve wideL = new Curve(0, 0, 0.033f, 1, 0.062f, 0.55f, 0.092f, 0), wideR = new Curve(0, 0, 0.037f, 1, 0.068f, 0.55f, 0.105f, 0),
		castL = new Curve(0, 0, 0.026f, 0, 0.055f, 0.5f, 0.084f, 1, 0.14f, 0.93f, 0.43f, 0.9f, 0.78f, -0.1f, 0.92f, 0.02f, 1, 0), castR = new Curve(0, 0, 0.03f, 0, 0.062f, 0.5f, 0.096f, 1, 0.15f, 0.92f, 0.35f, 0.86f, 0.66f, -0.1f, 0.84f, 0.03f, 1, 0),
		bow = new Curve(0, 0, 0.042f, -13, 0.084f, 12, 0.16f, 1, 0.38f, 9, 0.7f, -9, 0.88f, 2, 1, 0),
		twist = new Curve(0, 0, 0.042f, -7, 0.084f, 10, 0.17f, 5, 0.38f, 6, 0.7f, -3, 1, 0),
		ahead = new Curve(0, 0, 0.042f, -0.8f, 0.084f, 1.7f, 0.16f, -0.5f, 0.38f, 1, 0.7f, -0.7f, 1, 0),
		sink = new Curve(0, 0, 0.042f, 0.25f, 0.084f, -0.5f, 0.17f, -1.2f, 0.4f, -0.7f, 0.7f, 0.3f, 1, 0),
		head = new Curve(0, 0, 0.045f, 5, 0.084f, -10, 0.15f, -17, 0.38f, -9, 0.72f, 7, 0.88f, -1.5f, 1, 0),
		blown = new Curve(0, 0, 0.05f, 0.25f, 0.084f, -0.3f, 0.15f, 1, 0.38f, 0.75f, 0.66f, -0.35f, 0.84f, 0.15f, 1, 0),
		late = new Curve(0, 0, 0.06f, -0.5f, 0.16f, 1, 0.42f, 0.8f, 0.72f, -0.5f, 0.88f, 0.2f, 1, 0),
		spread = new Curve(0, 0, 0.042f, 1, 0.4f, 1, 0.75f, 0), shake = new Curve(0, 0, 0.084f, 0, 0.12f, 1, 0.4f, 0.5f, 0.55f, 0),
		star = new Curve(0, 0, 0.044f, 0, 0.08f, 1.25f, 0.1f, 1.1f, 0.17f, 0), fly = new Curve(0, -2.5f, 0.05f, -2.5f, 0.084f, 0, 0.17f, 3.5f),
		glowL = new Curve(0, 0, 0.03f, 1.5f, 0.06f, 1, 0.12f, 0.7f, 0.2f, 0.85f, 0.44f, 0), glowR = new Curve(0, 0, 0.034f, 1.5f, 0.06f, 1, 0.13f, 0.75f, 0.24f, 0.65f, 0.37f, 0);

	public override void Pose(Poser p, float t) {
		float b = blown.At(t), l = late.At(t), z = ahead.At(t), tw = twist.At(t);
		p["torso"].Turn(tw, bow.At(t)); p["torso"].Move(0, sink.At(t), z);
		p["head"].Turn(-tw * 0.8f, head.At(t)); p["head"].Move(0, 0, -0.5f * b);
		p["chest"].Size(1 + 0.05f * (wideL.At(t) + b), 1, 1 + 0.04f * wideL.At(t));
		p["earR"].Turn(0, -30 * b, 10 * b); p["earL"].Turn(0, -26 * l, -10 * l);
		p["mane"].Pitch -= 16 * b; p["ruff"].Pitch -= 20 * l;
		p["tail1"].Turn(6 * l, 28 * l); p["tail2"].Turn(-8 * b, 22 * l);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		Arm(p, t, "armR", "foreR", "handR", "clawsR", "sparkR", 1, wideR.At(t), castR.At(t), glowR.At(t));
		Arm(p, t, "armL", "foreL", "handL", "clawsL", "sparkL", -1, wideL.At(t), castL.At(t), glowL.At(t));
		// the sparks are parts of the body's space: put them on the claws, wherever those are now
		p.Solve(); Stick(p, "sparkR", "clawsR", 6); Stick(p, "sparkL", "clawsL", -6);
		ref var s = ref p["bolt"];
		s.Show = star.At(t); s.Z += fly.At(t); s.Y -= 2; s.Turn(0, 0, t * 1500);
	}

	static void Stick(Poser p, string spark, string claws, float restX) {
		var (x, y, z) = p.Where(claws); p[spark].Move(x - restX, y - 4, z + 1 - 5);
	}

	static void Arm(Poser p, float t, string arm, string fore, string hand, string claws, string spark, int side, float wide, float cast, float glow) {
		float q = shake.At(t), a = spread.At(t), high = side < 0 ? 12 : 0, f = Wave.Flicker(p.Time, 9, side + 3) * q;
		p[arm].Turn(0, -(90 + high) * cast - 18 * wide + f * 2, -side * (48 * wide + (side < 0 ? 19 : 9) * cast)); p[arm].Move(side * 0.5f * cast, 0.4f * cast, 1.4f * cast);
		p[arm].Size(1, 1 + 0.25f * cast + 0.15f * wide, 1);
		p[fore].Pitch += 30 * cast + 15 * wide;
		p[hand].Turn(0, -28 * cast, -side * 20 * wide + f * 5);
		p[claws].Size(1 + 0.35f * a, 1 + 0.4f * a, 1); p[claws].Turn(0, -20 * a + f * 12);
		p[spark].Show = glow * (1 + 0.3f * f);
	}
}
}
