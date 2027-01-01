// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The pylon under power. The original is one still picture with the rod shining from the iron foot up through the insulator. Here the current is seen to
/// rise and build up: three rings of light leave the collar at ever shorter gaps, climb the rod faster and faster and vanish into the insulator. Each that
/// arrives knocks it a step higher on the rod; the three plates swell and lift one after the other from below, and the shining tip jumps up on top.
/// Loaded like that it hums for a moment and crackles along the rod. Then the charge leaks away: a spark creeps in jumps over the iron at one corner, where strut and bolt rattle,
/// the crown sinks back, plate after plate, and a last spark leaps round the edge of the plates. The foot is heavy and never moves; the rod is stiff.
sealed class PylonIdle : Motion {
	public PylonIdle() { Length = 4; Frames = new[] { 1 }; Fps = 1; }

	static readonly string[] rings = { "ring1", "ring2", "ring3" };
	static readonly float[] leave = { 0.1f, 0.72f, 1.18f }, arrive = { 1, 1.42f, 1.76f };
	// px that the crown stands higher on the rod: three steps up, each a little too far, then a slow sinking with a small bounce
	static readonly Curve lift = new Curve(0, 0, 0.98f, 0, 1.1f, 0.42f, 1.26f, 0.24f, 1.42f, 0.26f, 1.54f, 0.72f, 1.68f, 0.5f, 1.76f, 0.52f, 1.9f, 1.05f, 2.08f, 0.8f, 2.5f, 0.78f, 3.15f, -0.12f, 3.45f, 0.05f, 3.7f, 0, 4, 0);
	// the same for one plate: 0..1 of its swelling
	static readonly Curve swell = new Curve(0, 0, 0.98f, 0, 1.1f, 0.65f, 1.3f, 0.25f, 1.42f, 0.25f, 1.54f, 0.85f, 1.7f, 0.45f, 1.76f, 0.45f, 1.9f, 1.15f, 2.1f, 0.8f, 2.4f, 0.8f, 2.95f, -0.15f, 3.25f, 0, 4, 0);
	static readonly Curve tip = new Curve(0, 0, 1.06f, 0, 1.18f, 0.6f, 1.36f, 0.2f, 1.5f, 0.25f, 1.62f, 0.85f, 1.78f, 0.4f, 1.86f, 0.45f, 1.99f, 1.15f, 2.2f, 0.75f, 2.55f, 0.75f, 3.1f, 0, 4, 0);
	static readonly Curve hum = new Curve(0, 0.15f, 1.7f, 0.25f, 2, 1, 2.4f, 0.8f, 3, 0.15f, 4, 0.15f);
	static readonly Curve rattle = new Curve(0, 0, 2.42f, 0, 2.5f, 1, 2.9f, 0.8f, 3.15f, 0, 4, 0);

	/// 1 from one moment to the other, snapping on and off.
	static float Lit(float t, float on, float off) {
		float k = System.Math.Min(t - on, off - t) / 0.02f;
		return k <= 0 ? 0 : k >= 1 ? 1 : k;
	}

	public override void Pose(Poser p, float t) {
		// ---- the current climbs the rod
		for (int i = 0; i < 3; i++) {
			float k = (t - leave[i]) / (arrive[i] - leave[i]);
			if (k <= 0) continue;
			// out of the collar, where it is hidden at first, and right into the lowest plate, which swallows it
			float y = -1.5f + 6.5f * (0.55f * k + 0.45f * k * k), wide = 0.72f + 0.28f * System.Math.Max(0, System.Math.Min(1, (y + 0.5f) / 0.7f));
			if (y > 6 + lift.At(t)) continue;
			ref var ring = ref p[rings[i]];
			ring.Show = 1;
			ring.Move(0, y, 0);
			ring.Size(wide, k < 1 ? 1 + 2 * k * (1 - k) : 1, wide); // longer while it is fast
		}
		// full: it crackles along the rod
		float low1 = Lit(t, 1.98f, 2.06f) + Lit(t, 2.1f, 2.19f), high = Lit(t, 2.14f, 2.22f) + Lit(t, 2.26f, 2.36f);
		if (low1 > 0) { ref var s = ref p["spark1"]; s.Show = low1; s.Turn(t < 2.08f ? 20 : 75, 0); }
		if (high > 0) { ref var s = ref p["spark2"]; s.Show = high; s.Turn(t < 2.24f ? -130 : -165, 0); }

		// ---- the insulator takes it up, from below
		float buzz = hum.At(t), low = swell.At(t), mid = swell.At(t - 0.07f), top = swell.At(t - 0.14f);
		ref var crown = ref p["crown"];
		crown.Move(0, lift.At(t) + 0.07f * buzz * Wave.Of(t, Length, 52), 0);
		crown.Turn(0, 0.9f * buzz * Wave.Of(t, Length, 37), 0.9f * buzz * Wave.Of(t, Length, 43, 0.3f));
		p["plateLow"].Size(1 + 0.07f * low, 1 + 0.1f * low, 1 + 0.07f * low);
		p["plateMid"].Size(1 + 0.07f * mid, 1 + 0.1f * mid, 1 + 0.07f * mid);
		p["plateTop"].Size(1 + 0.07f * top, 1 + 0.1f * top, 1 + 0.07f * top);
		p["plateMid"].Move(0, 0.25f * mid, 0);
		p["plateTop"].Move(0, 0.5f * top, 0);
		p["tip"].Move(0, tip.At(t) + 0.5f * top, 0);

		// ---- a spark creeps over the iron, in four jumps
		float foot = Lit(t, 2.42f, 2.52f) + Lit(t, 2.56f, 2.68f) + Lit(t, 2.71f, 2.77f) + Lit(t, 2.82f, 2.96f);
		if (foot > 0) {
			ref var s = ref p["spark4"];
			s.Show = foot;
			s.Size(1.07f, 1, 1.07f); // clear of the strut
			s.Turn(t < 2.54f ? 62 : t < 2.7f ? 40 : t < 2.8f ? 22 : 2, 0);
		}
		float r = rattle.At(t);
		p["strutFR"].Turn(0, r * (-5 + 5 * Wave.Of(t, Length, 46)), r * 4 * Wave.Of(t, Length, 39));
		p["boltF"].Move(0, 0, r * (0.25f + 0.25f * Wave.Of(t, Length, 41)));
		p["boltF"].Roll += r * 14 * Wave.Of(t, Length, 33);

		// ---- and one leaps round the plates on the other side
		float edge = Lit(t, 3.38f, 3.47f) + Lit(t, 3.5f, 3.57f) + Lit(t, 3.61f, 3.73f);
		if (edge > 0) {
			ref var s = ref p["spark3"];
			s.Show = edge;
			s.Turn(t < 3.48f ? 140 : t < 3.59f ? 112 : 78, 0);
		}
	}
}
}
