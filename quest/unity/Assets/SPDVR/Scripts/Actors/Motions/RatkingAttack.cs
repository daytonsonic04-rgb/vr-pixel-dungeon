// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original (frame 0 alone at 15 fps): he only sits there; the blow would land after 1/15 s. He never fights in the game.
/// Here: an indignant royal cuff with the paw that wears the bracelet (L). A very quick gathering: the seat squashes, he leans back, the paw is cocked beside the cheek,
/// the ears go flat. Then the haunches heave him up and forward over his planted feet, the trunk twists in and the arm shoots out straight at the viewer, mouth open and
/// incisors bare, while the other paw is pressed to the chest. He holds it a moment; the bracelet slides to the hand, the crown tips over his brow. The paw sweeps down
/// and past, he plumps back on his seat, which flattens and wobbles; the crown hops, the tail whips up and comes down link by link. Last he folds his paws
/// on the belly again, half closes his eyes and lifts his nose, offended, with a last
/// huff that swells his chest.
sealed class RatkingAttack : Motion {
	public RatkingAttack() { Length = 0.9f; Hit = 0.08f; Frames = new[] { 0 }; Fps = 15; }

	// the whole of him: gathers, heaves up and forward, drops at 0.34 s
	static readonly Curve hipsY = new Curve(0, 0, 0.035f, -0.2f, 0.08f, 1.5f, 0.14f, 1.7f, 0.33f, 0, 0.9f, 0),
		hipsZ = new Curve(0, 0f, 0.007f, -0.14f, 0.02f, -0.47f, 0.029f, -0.6f, 0.036f, -0.17f, 0.055f, 0.73f, 0.07f, 1.47f, 0.08f, 1.9f, 0.13f, 1.8f, 0.34f, -0.3f, 0.5f, 0.15f, 0.7f, 0, 0.9f, 0),
		hipsBow = new Curve(0, 0, 0.032f, -4, 0.08f, 9, 0.14f, 9.5f, 0.35f, -4, 0.5f, 1.5f, 0.66f, 0, 0.9f, 0),
		rump = new Curve(0, 1, 0.035f, 0.88f, 0.08f, 1.1f, 0.15f, 1.08f, 0.31f, 1.02f, 0.37f, 0.78f, 0.47f, 1.07f, 0.58f, 0.97f, 0.7f, 1, 0.9f, 1),
		sink = new Curve(0, 0, 0.035f, -0.5f, 0.08f, 0.4f, 0.15f, 0.3f, 0.32f, 0.1f, 0.38f, -1, 0.49f, 0.35f, 0.62f, -0.1f, 0.75f, 0, 0.9f, 0),
		twist = new Curve(0, 0f, 0.007f, -2.88f, 0.02f, -9.36f, 0.029f, -12f, 0.036f, -4.52f, 0.055f, 11.32f, 0.07f, 24.52f, 0.08f, 32f, 0.12f, 33, 0.22f, 30, 0.42f, -7, 0.6f, 2, 0.8f, 0, 0.9f, 0),
		bow = new Curve(0, 0, 0.035f, -10, 0.08f, 8, 0.12f, 10, 0.2f, 15, 0.4f, -5, 0.58f, 1, 0.9f, 0),
		lean = new Curve(0, 0, 0.035f, 5, 0.085f, -5, 0.2f, -8, 0.42f, 3, 0.6f, 0, 0.9f, 0);
	// where the upper arm and the forearm of the striking side point, in the axes of the torso: x away from the body's middle
	static readonly Curve ux = new Curve(0, 1.1f, 0.007f, 1.39f, 0.02f, 2.04f, 0.029f, 2.3f, 0.036f, 2.16f, 0.055f, 1.88f, 0.07f, 1.64f, 0.08f, 1.5f, 0.13f, 1.4f, 0.25f, 0.9f, 0.4f, 1.7f, 0.62f, 1.1f, 0.9f, 1.1f),
		uy = new Curve(0, -2.4f, 0.007f, -2.18f, 0.02f, -1.7f, 0.029f, -1.5f, 0.036f, -1.09f, 0.055f, -0.23f, 0.07f, 0.49f, 0.08f, 0.9f, 0.13f, 0.7f, 0.25f, -2.2f, 0.4f, -2.5f, 0.62f, -2.4f, 0.9f, -2.4f),
		uz = new Curve(0, 2.3f, 0.007f, 1.96f, 0.02f, 1.21f, 0.029f, 0.9f, 0.036f, 1.27f, 0.055f, 2.07f, 0.07f, 2.73f, 0.08f, 3.1f, 0.13f, 3.1f, 0.25f, 2.5f, 0.4f, 1.7f, 0.62f, 2.3f, 0.9f, 2.3f),
		fx = new Curve(0, -2.8f, 0.007f, -2.25f, 0.02f, -1.01f, 0.029f, -0.5f, 0.036f, -0.19f, 0.055f, 0.45f, 0.07f, 0.99f, 0.08f, 1.3f, 0.13f, 1.1f, 0.25f, -1.4f, 0.4f, -1.9f, 0.62f, -2.8f, 0.9f, -2.8f),
		fy = new Curve(0, -0.1f, 0.007f, 0.52f, 0.02f, 1.93f, 0.029f, 2.5f, 0.036f, 2.21f, 0.055f, 1.6f, 0.07f, 1.09f, 0.08f, 0.8f, 0.13f, 0.6f, 0.25f, -2.1f, 0.42f, -0.7f, 0.62f, 0.1f, 0.75f, -0.1f, 0.9f, -0.1f),
		fz = new Curve(0, 2.3f, 0.007f, 2.25f, 0.02f, 2.14f, 0.029f, 2.1f, 0.036f, 2.32f, 0.055f, 2.79f, 0.07f, 3.18f, 0.08f, 3.4f, 0.13f, 3.4f, 0.25f, 2.6f, 0.4f, 2.7f, 0.62f, 2.3f, 0.9f, 2.3f),
		big = new Curve(0, 1, 0.035f, 1, 0.08f, 1.15f, 0.13f, 1.12f, 0.3f, 1, 0.9f, 1),
		slide = new Curve(0, 0, 0.035f, 0.1f, 0.08f, -1, 0.13f, 0.5f, 0.24f, 0.3f, 0.36f, -0.5f, 0.5f, 0.2f, 0.62f, 0, 0.9f, 0);
	// the other arm
	static readonly Curve press = new Curve(0, 0, 0.035f, 0.2f, 0.09f, 1, 0.22f, 1, 0.46f, -0.12f, 0.68f, 0, 0.9f, 0);
	// the face
	static readonly Curve nod = new Curve(0, 0, 0.035f, -4, 0.08f, 3, 0.14f, 6, 0.3f, 2, 0.37f, 6, 0.5f, -15, 0.72f, -12, 0.9f, 0),
		neck = new Curve(0, 0, 0.035f, -0.6f, 0.08f, 1, 0.16f, 0.8f, 0.34f, 0.2f, 0.4f, -0.3f, 0.52f, 0.7f, 0.72f, 0.5f, 0.9f, 0),
		jaw = new Curve(0, 0, 0.03f, 4, 0.08f, 38, 0.16f, 34, 0.33f, 12, 0.37f, 0, 0.9f, 0),
		teeth = new Curve(0, 0, 0.03f, 0.2f, 0.07f, 1, 0.24f, 1, 0.35f, 0, 0.9f, 0),
		ears = new Curve(0, 0, 0.035f, 1, 0.12f, 1.1f, 0.3f, 0.8f, 0.44f, -0.25f, 0.56f, 0.12f, 0.7f, 0, 0.9f, 0),
		tip = new Curve(0, 0, 0.035f, -3, 0.08f, -6, 0.14f, 9, 0.24f, 4, 0.34f, 5, 0.42f, -6, 0.52f, 4, 0.64f, 0, 0.9f, 0),
		hop = new Curve(0, 0, 0.33f, 0, 0.41f, 1.2f, 0.49f, 0, 0.54f, 0.35f, 0.59f, 0, 0.9f, 0),
		lids = new Curve(0, 0, 0.42f, 0, 0.5f, 0.55f, 0.72f, 0.5f, 0.84f, 0, 0.9f, 0),
		flop = new Curve(0, 0, 0.05f, -6, 0.1f, -22, 0.2f, 16, 0.34f, -4, 0.43f, -20, 0.55f, 12, 0.68f, -4, 0.8f, 0, 0.9f, 0);
	/// The last puff through the nose: the chest swells, then sinks.
	static readonly Curve huff = new Curve(0, 0, 0.44f, 0, 0.6f, 1, 0.66f, 1, 0.76f, -0.35f, 0.86f, 0, 0.9f, 0);
	static readonly Curve wobble = new Curve(0, 0, 0.035f, -0.4f, 0.1f, 0.7f, 0.16f, -0.5f, 0.23f, 0.3f, 0.32f, 0, 0.39f, 1, 0.47f, -0.7f, 0.56f, 0.4f, 0.66f, -0.2f, 0.76f, 0, 0.9f, 0),
		whip = new Curve(0, 0, 0.05f, -1, 0.15f, 18, 0.28f, 8, 0.42f, -1, 0.5f, 3, 0.6f, 0, 0.9f, 0),
		sway = new Curve(0, 0, 0.08f, -5, 0.2f, 12, 0.36f, -8, 0.5f, 3, 0.62f, 0, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float yaw = twist.At(t), hb = hipsBow.At(t), b = bow.At(t), l = lean.At(t), w = wobble.At(t);
		p["hips"].Move(0, hipsY.At(t), hipsZ.At(t)); p["hips"].Turn(yaw * 0.15f, hb);
		p["rump"].Squash(rump.At(t));
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(yaw, b, l); p["torso"].Y += sink.At(t);
		p["belly"].Size(1 + 0.05f * w, 1 - 0.09f * w, 1 + 0.06f * w); p["belly"].Y -= 0.35f * w;
		float late = wobble.At(t - 0.025f); p["chest"].Size(1 + 0.03f * late, 1 - 0.05f * late, 1 + 0.03f * late);
		float h = huff.At(t); p["chest"].Size(1 + 0.05f * h, 1 + 0.06f * h, 1 + 0.08f * h); p["torso"].Pitch -= 3.5f * h; p["torso"].Y += 0.3f * h;

		Arm(p, "armL", "foreL", ux.At(t), uy.At(t), uz.At(t), fx.At(t), fy.At(t), fz.At(t));
		float g = big.At(t); p["armL"].Size(g); p["handL"].Size(g); p["bracelet"].Z += slide.At(t);
		float q = press.At(t); // from the belly to the heart
		Arm(p, "armR", "foreR", 1.1f + 0.2f * q, -2.4f + 0.5f * q, 2.3f - 0.2f * q, -2.8f - 0.9f * q, -0.1f + 1.3f * q, 2.3f - 0.3f * q);

		p["neck"].Y += neck.At(t);
		p["head"].Turn(-yaw * 1.1f, nod.At(t) - (hb + b) * 0.8f, -l * 0.8f);
		p["jaw"].Pitch += jaw.At(t); p["teeth"].Show += teeth.At(t);
		float shut = lids.At(t); if (shut > 0.03f) { p["lids"].Show = 1; p["lids"].Y += 0.35f * Math.Min(1, shut * 4); p["lids"].Size(1, shut, 1); }
		float e = ears.At(t), e2 = ears.At(t - 0.02f); p["earR"].Turn(0, -48 * e, 14 * e); p["earL"].Turn(0, -48 * e2, -14 * e2);
		p["crown"].Pitch += tip.At(t); p["crown"].Y += hop.At(t) * (p.Has("bag") ? 0.5f : 1);
		if (p.Has("bag")) {
			float f = flop.At(t), f2 = flop.At(t - 0.05f);
			p["bag"].Turn(-f * 0.5f, f * 0.7f, f * 0.5f); p["bobble"].Turn(0, f2, f2 * 1.3f);
		}
		p["tail1"].Turn(sway.At(t), whip.At(t)); p["tail2"].Turn(sway.At(t - 0.03f), whip.At(t - 0.03f)); p["tail3"].Turn(sway.At(t - 0.06f), whip.At(t - 0.06f));
		p["tail4"].Turn(sway.At(t - 0.09f) * 1.3f, whip.At(t - 0.09f)); p["tail5"].Turn(sway.At(t - 0.12f) * 1.6f, whip.At(t - 0.12f));
	}

	/// Points the upper arm along (ax, ay, az) and the forearm along (bx, by, bz), both in the axes of the torso. At rest: (1.1, -2.4, 2.3) and (-2.8, -0.1, 2.3).
	static void Arm(Poser p, string arm, string fore, float ax, float ay, float az, float bx, float by, float bz) {
		var m = Affine.Between(1.1f, -2.4f, 2.3f, ax, ay, az); Add(ref p[arm], m);
		Add(ref p[fore], Affine.Between(-2.8f, -0.1f, 2.3f, m.A * bx + m.D * by + m.G * bz, m.B * bx + m.E * by + m.H * bz, m.C * bx + m.F * by + m.I * bz));
	}
	/// The turn as yaw, pitch and roll.
	static void Add(ref Joint j, in Affine m) {
		const double Deg = 180 / Math.PI;
		j.Turn((float)(Math.Atan2(m.C, m.I) * Deg), (float)(Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * Deg), (float)(Math.Atan2(-m.D, m.E) * Deg));
	}
}
}
