// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Shrinks together and back, its flames pressed down and its eyes narrowed, while white heat glows in its mouth and then breaks through its skin; brows drop,
/// the mouth tears open, and it throws itself at the one beside it, stretched along its path, all flames streaming behind, tips last. It flattens against
/// the victim, scraps of fire fly off, it bounces back past its place, the flames whip forwards over it and flare up, and it cools and settles.
sealed class VaultBossFireAttack : Motion {
	public VaultBossFireAttack() { Length = 0.9f; Hit = 0.25f; Calm = 1; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly Curve ahead = new Curve(0, 0, 0.12f, -3.6f, 0.15f, -3.4f, 0.25f, 7.5f, 0.29f, 7.3f, 0.5f, -3.4f, 0.69f, 0.8f, 0.85f, 0),
		up = new Curve(0, 0, 0.12f, -1.6f, 0.19f, 1.4f, 0.25f, 0.4f, 0.3f, -0.4f, 0.44f, 2.4f, 0.62f, -0.9f, 0.76f, 0.3f, 0.86f, 0),
		bow = new Curve(0, 0, 0.12f, -19, 0.15f, -17, 0.24f, 13, 0.3f, 9, 0.48f, -13, 0.66f, 4, 0.84f, 0),
		lean = new Curve(0, 0, 0.12f, 7, 0.25f, -6, 0.3f, -5, 0.5f, 5, 0.7f, -2, 0.86f, 0),
		// along its path, and across it
		along = new Curve(0, 1, 0.1f, 0.84f, 0.14f, 0.88f, 0.2f, 1.28f, 0.25f, 1.02f, 0.285f, 0.74f, 0.38f, 1.12f, 0.5f, 0.95f, 0.64f, 1.03f, 0.84f, 1),
		across = new Curve(0, 1, 0.1f, 0.88f, 0.14f, 0.95f, 0.2f, 0.9f, 0.25f, 1.02f, 0.285f, 1.15f, 0.38f, 0.94f, 0.5f, 1.03f, 0.64f, 0.98f, 0.84f, 1),
		heat = new Curve(0, 0, 0.04f, 0.7f, 0.08f, 0.89f, 0.12f, 0.95f, 0.15f, 1, 0.36f, 1, 0.47f, 0.94f, 0.56f, 0.88f, 0.68f, 0.7f, 0.82f, 0),
		swell = new Curve(0, 1, 0.14f, 1, 0.22f, 1.06f, 0.3f, 1.06f, 0.4f, 1),
		// the flames: degrees towards the back, the same for the tips on top of it, and their length
		stream = new Curve(0, 0, 0.1f, -14, 0.14f, -6, 0.24f, 72, 0.3f, 78, 0.48f, -24, 0.62f, 12, 0.73f, -4, 0.82f, 0),
		whip = new Curve(0, 0, 0.1f, -22, 0.24f, 26, 0.31f, 34, 0.48f, -38, 0.63f, 16, 0.74f, -6, 0.82f, 0),
		tall = new Curve(0, 1, 0.1f, 0.5f, 0.14f, 0.6f, 0.24f, 1.6f, 0.32f, 1.5f, 0.43f, 1, 0.56f, 1.35f, 0.7f, 0.95f, 0.82f, 1),
		// the roots at the sides sink under the white skin, those at the back stand off it
		sink = new Curve(0, 0, 0.12f, 1, 0.34f, 1, 0.5f, 0), lift = new Curve(0.13f, 0, 0.23f, 1, 0.32f, 1, 0.48f, 0),
		roar = new Curve(0.14f, 0, 0.23f, 1, 0.32f, 1, 0.42f, 0),
		squint = new Curve(0, 1, 0.1f, 0.5f, 0.3f, 0.5f, 0.5f, 0.4f, 0.62f, 0.5f, 0.74f, 1.1f, 0.84f, 1),
		ember = new Curve(0.24f, 0, 0.31f, 1, 0.45f, 0.85f, 0.68f, 0), fly = new Curve(0.24f, 0, 0.4f, 0.7f, 0.68f, 1), mine = new Curve(0.12f, 0, 0.2f, 1, 0.7f, 1, 0.88f, 0);

	static readonly string[] low = { "low0", "low1", "low2", "low3", "low4", "low5", "low6" }, lowTip = { "low0Tip", "low1Tip", "low2Tip", "low3Tip", "low4Tip", "low5Tip", "low6Tip" },
		high = { "high0", "high1", "high2", "high3", "high4", "high5", "high6" }, highTip = { "high0Tip", "high1Tip", "high2Tip", "high3Tip", "high4Tip", "high5Tip", "high6Tip" },
		embers = { "ember0", "ember1", "ember2", "ember3", "ember4", "ember5" };

	public override void Pose(Poser p, float t) {
		ref var ball = ref p["ball"];
		ball.Move(0, up.At(t), ahead.At(t)); ball.Turn(-lean.At(t) * 0.6f, bow.At(t), lean.At(t));
		ball.Size(across.At(t), across.At(t), along.At(t));
		ref var hot = ref p["hot"];
		hot.Show = heat.At(t); hot.Size(swell.At(t));
		p["eyeR"].Size(1, squint.At(t), 1); p["eyeL"].Size(1, squint.At(t - 0.015f), 1);

		float wide = roar.At(t), off = lift.At(t);
		ref var maw = ref p["maw"];
		maw.Show = wide; maw.Size(1, 1.15f, 1); maw.Move(0, -1.3f, 1.3f * wide);

		for (int i = 0; i < 7; i++) {
			float late = (i * 3 % 7) * 0.005f; // none in step with its neighbour
			Flame(p, low[i], lowTip[i], (i + 2) * 36, t - late, 1);
			p[low[i]].Z -= 2.3f * sink.At(t);
			float brow = i == 0 || i == 6 ? 1 : i == 1 || i == 5 ? 0.3f : 0; // these draw back from the brows, which must be seen
			p[high[i]].Move(0, (1.2f - 2.2f * brow) * off, (1.2f - 6 * brow) * off);
			Flame(p, high[i], highTip[i], (i + 0.5f) * 360 / 7, t - 0.01f - late, i == 0 || i == 6 ? 0.75f : 0.85f);
		}
		Flame(p, "crown", "crownTip", 0, t - 0.02f, 0.72f);
		p["crown"].Move(0, 1 * off, -4 * off);

		float own = mine.At(t), f = fly.At(t);
		for (int i = 0; i < 6; i++) {
			ref var e = ref p[embers[i]];
			float keep = 1 - own, far = 5 + i * 5 % 4;
			e.X *= keep; e.Y *= keep; e.Z *= keep; e.Show = e.Show * keep + ember.At(t - i * 2 % 3 * 0.015f) * own;
			e.Move((i == 0 ? 3 + 5 * f : i == 5 ? -3 - 7 * f : 0) * own, ((6 + i % 3 * 2) * f * f + 2 * f) * own, (4 + far * f) * own); e.Roll += (i % 2 * 2 - 1) * 50 * f * own;
		}
	}

	/// Bends a flame that stands at this angle round the ball towards the back of the creature, whatever its own axes, and its tip a little later.
	static void Flame(Poser p, string root, string tip, float angle, float t, float much) {
		ref var r = ref p[root]; ref var e = ref p[tip];
		Back(ref r, angle, stream.At(t) * much); Back(ref e, angle, whip.At(t - 0.03f) * much);
		float l = tall.At(t), m = tall.At(t - 0.03f);
		float thick = Math.Min(1, 0.75f + 0.25f * l);
		r.Size(thick, l, thick); e.Size(1, 0.5f + 0.5f * m, 1);
	}
	static void Back(ref Joint j, float angle, float bend) {
		float s = Sculptor.Sin(bend), side = Sculptor.Sin(angle) * s, outwards = -Sculptor.Cos(angle) * s;
		j.Turn(0, (float)(Math.Atan2(outwards, Sculptor.Cos(bend)) * 180 / Math.PI), (float)(Math.Asin(side) * 180 / Math.PI));
	}
}
}
