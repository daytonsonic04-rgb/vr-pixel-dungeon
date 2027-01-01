// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 19 20 20 19 at 15 fps, the shot leaves at once: arms back by a pixel, slot opens black, hull up by a pixel; then it closes again.
/// From afar, when it was hurt: ONE shot like a mortar, no stream. The hull is pressed down on its ring and bows, arms hauled back and braced, brows down, the tank behind swells, the louvres
/// snap open black. At the hit a single rust-grey clot bursts out of the vent and flies straight ahead, tearing apart only far out. The recoil throws the hull up and back on its ring, a little
/// askew; the heavy arms, left behind, are flung forwards and up late, one after the other; the lid on the roof claps, the eyes wince, the front bolts hop in their holes.
/// Thin smoke curls out of the empty vent, drifts to either side of the face and rises while the hull rocks forward and back once more; the louvres fall shut one by one. The plinth never moves.
sealed class Dm201Zap : Motion {
	public Dm201Zap() { Length = 0.95f; Hit = 0.1f; Frames = new[] { 7, 8, 8, 7 }; Fps = 15; }

	static readonly string[] gas = { "gas0", "gas1", "gas2", "gas3", "gas4", "gas5" }, slat = { "slat0", "slat1", "slat2", "slat3" }, bolt = { "bolt0", "bolt1", "bolt2", "bolt3" };
	static readonly Curve
		lean = new Curve(0, 0, 0.06f, 7, 0.095f, 8, 0.17f, -14, 0.2f, -13.5f, 0.36f, 8, 0.54f, -4.5f, 0.71f, 1.8f, 0.85f, -0.4f, 0.95f, 0),
		lift = new Curve(0, 0, 0.06f, -0.5f, 0.095f, -0.6f, 0.16f, 1.3f, 0.2f, 1.1f, 0.33f, -0.4f, 0.52f, 0.5f, 0.68f, -0.1f, 0.8f, 0, 0.95f, 0),
		ahead = new Curve(0, 0, 0.06f, -0.3f, 0.1f, 0.6f, 0.17f, -1.7f, 0.21f, -1.6f, 0.37f, 0.6f, 0.55f, -0.2f, 0.72f, 0, 0.95f, 0),
		askew = new Curve(0, 0, 0.1f, 0, 0.18f, 1, 0.33f, -0.6f, 0.5f, 0.3f, 0.68f, 0, 0.95f, 0),
		tall = new Curve(0, 1, 0.07f, 0.93f, 0.1f, 0.94f, 0.16f, 1.05f, 0.34f, 0.97f, 0.5f, 1.01f, 0.66f, 1, 0.95f, 1),
		slide = new Curve(0, 0, 0.065f, -1.8f, 0.11f, -1.9f, 0.23f, 3, 0.28f, 2.8f, 0.48f, -0.9f, 0.66f, 0.3f, 0.82f, 0, 0.95f, 0),
		swing = new Curve(0, 0, 0.065f, 12, 0.11f, 13, 0.23f, -19, 0.27f, -18, 0.44f, 10, 0.62f, -6, 0.79f, 1.5f, 0.95f, 0),
		spread = new Curve(0, 0, 0.07f, 15, 0.12f, 16, 0.26f, 3, 0.42f, 7, 0.68f, -1, 0.95f, 0),
		open = new Curve(0, 0, 0.045f, 1, 0.56f, 1, 0.64f, 0, 0.95f, 0),
		rattle = new Curve(0, 0, 0.09f, 0, 0.12f, 1, 0.4f, 0, 0.95f, 0),
		swell = new Curve(0, 0, 0.085f, 0.3f, 0.15f, -0.2f, 0.27f, 0.07f, 0.4f, -0.04f, 0.56f, 0, 0.95f, 0),
		brow = new Curve(0, 0, 0.06f, 1, 0.13f, 1.15f, 0.25f, -0.7f, 0.42f, 0.5f, 0.66f, 0, 0.95f, 0),
		wince = new Curve(0, 0, 0.09f, 0, 0.13f, 0.75f, 0.2f, 0.7f, 0.29f, 0, 0.95f, 0),
		lid = new Curve(0, 0, 0.12f, 0, 0.2f, -30, 0.3f, 0, 0.35f, -9, 0.41f, 0, 0.95f, 0),
		hop = new Curve(0, 0, 0.05f, 1, 0.13f, 0, 0.165f, 0.35f, 0.2f, 0, 1, 0),
		// the clot, from the moment it leaves
		fly = new Curve(0, -2, 0.02f, 3, 0.12f, 16, 0.22f, 24), size = new Curve(0, 0.7f, 0.03f, 1.3f, 0.12f, 1.65f, 0.22f, 1.9f), there = new Curve(0, 0, 0.012f, 1, 0.15f, 1, 0.22f, 0),
		burst = new Curve(0, 0, 0.1f, 0.15f, 0.22f, 1),
		// over the life of one wisp of smoke
		wisp = new Curve(0, 0, 0.2f, 0.9f, 0.5f, 0.8f, 1, 0), outwards = new Curve(0, 0, 0.35f, 5, 1, 7.5f), rise = new Curve(0, 0, 0.3f, 1.2f, 1, 7.5f);

	public override void Pose(Poser p, float t) {
		float a = askew.At(t);
		ref var hull = ref p["hull"];
		hull.Turn(a * 3.5f, lean.At(t), a * -2.5f); hull.Move(0, lift.At(t), ahead.At(t)); hull.Squash(tall.At(t));
		Arm(p, "armR", "pistonR", "sleeveR", "ramR", t, 1); Arm(p, "armL", "pistonL", "sleeveL", "ramL", t - 0.03f, 0.85f);

		float w = swell.At(t), r = rattle.At(t), b = brow.At(t), e = wince.At(t);
		p["tank"].Size(1 + w * 0.3f, 1 + w, 1 + w);
		p["hatch"].Pitch += lid.At(t);
		p["browR"].Roll -= 9 * b; p["browL"].Roll -= 9 * b; p["browR"].Y -= 0.45f * b; p["browL"].Y -= 0.45f * b;
		if (e > 0.02f) { ref var l = ref p["lidR"]; l.Show = 1; l.Size(1, e, 1); l = ref p["lidL"]; l.Show = 1; l.Size(1, e, 1); }
		for (int i = 0; i < 4; i++) {
			float o = open.At(t - (3 - i) * 0.022f * (t > 0.3f ? 1 : 0.25f));
			p[slat[i]].Size(1, 1 - 0.72f * o, 1 - 0.5f * o); p[slat[i]].Pitch += Wave.Free(t, 19, i * 0.27f) * r * 12;
			p[bolt[i]].Y += hop.At(t - (i > 1 ? 0.1f : 0.3f) - (i & 1) * 0.018f) * (i > 1 ? 1 : 0.45f);
		}

		float s = t - 0.082f;
		if (s > 0 && s < 0.22f) for (int i = 0; i < 3; i++) { // one clot of three clouds
			float apart = burst.At(s), side = i - 1;
			ref var c = ref p[gas[i]];
			c.Show = there.At(s);
			c.Move(side * (-0.75f + 2.6f * apart), (i == 1 ? -0.1f + 1.8f * apart : 0.1f - 0.8f * apart) + s * 7, fly.At(s) - (i == 1 ? 0 : 1.1f) - i * 1.5f * apart);
			c.Turn(0, 0, s * (i == 1 ? -500 : 400)); float k = size.At(s), draw = 1 + 0.45f * (1 - apart); c.Size(k, k, k * draw);
		}
		for (int i = 0; i < 3; i++) { // smoke
			float k = (t - 0.15f - i * 0.09f) / 0.5f; if (k <= 0 || k >= 1) continue;
			ref var c = ref p[gas[i + 3]];
			c.Show = wisp.At(k); c.Size(0.75f + 0.6f * k, 0.8f + 0.9f * k, 0.75f + 0.6f * k);
			c.Move((i == 1 ? -0.3f : 1 - i) * (1.2f + 6.5f * k) + Wave.Free(k, 1.1f, i * 0.37f) * 0.7f, rise.At(k), outwards.At(k)); c.Turn(k * (90 - i * 70), 0, 0);
		}
	}

	static void Arm(Poser p, string arm, string piston, string sleeve, string ram, float t, float force) {
		float z = slide.At(t) * force;
		p[arm].Turn(spread.At(t), swing.At(t) * force); p[piston].Z += z;
		if (z > 0) { p[sleeve].Z += z * 0.5f; p[ram].Z += z * 0.3f; } // the loose rod runs out with the jerk
	}
}
}
