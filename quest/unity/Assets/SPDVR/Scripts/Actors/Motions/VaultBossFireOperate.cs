// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Calls up the walls of fire; no shot, no lunge. It sinks, bows and squeezes its eyes shut, all flames sucked in short and close; then it shoots up,
/// white hot and roaring, and its flames open to twice their length like a flower, the crown first. At the hit a wreath of fire bursts from its
/// middle, turns as it widens, sinks away into the floor, embers fly in arcs. It sinks back a little too deep; the flames fall one after another
/// round the head, their tips last.
sealed class VaultBossFireOperate : Motion {
	public VaultBossFireOperate() { Length = 1.2f; Hit = 0.25f; Calm = 1; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly string[] low = { "low0", "low1", "low2", "low3", "low4", "low5", "low6" }, lowTip = { "low0Tip", "low1Tip", "low2Tip", "low3Tip", "low4Tip", "low5Tip", "low6Tip" },
		high = { "high0", "high1", "high2", "high3", "high4", "high5", "high6" }, highTip = { "high0Tip", "high1Tip", "high2Tip", "high3Tip", "high4Tip", "high5Tip", "high6Tip" },
		ember = { "ember0", "ember1", "ember2", "ember3", "ember4", "ember5" };

	static readonly Curve
		rise = new Curve(0, 0, 0.13f, -1.6f, 0.25f, 4, 0.46f, 3.3f, 0.8f, -0.9f, 1.0f, 0.3f, 1.2f, 0),
		tall = new Curve(0, 1, 0.13f, 0.87f, 0.22f, 1.12f, 0.3f, 0.98f, 0.45f, 1.02f, 0.8f, 0.94f, 1.0f, 1.02f, 1.2f, 1),
		bow = new Curve(0, 0, 0.13f, 11, 0.25f, -11, 0.48f, -7, 0.8f, 4, 1.0f, -1, 1.2f, 0),
		shake = new Curve(0, 0, 0.2f, 0, 0.27f, 0.35f, 0.5f, 0.2f, 0.65f, 0),
		// flames: how long, how far open, how much they twist; before the hit, and from there on each at its own time
		length = new Curve(0, 1, 0.13f, 0.5f, 0.25f, 1.95f, 0.36f, 1.85f, 0.66f, 0.85f, 0.8f, 1.08f, 0.92f, 1),
		open = new Curve(0, 0, 0.13f, -17, 0.25f, 40, 0.36f, 46, 0.66f, -8, 0.8f, 3, 0.92f, 0),
		twist = new Curve(0, 0, 0.13f, 16, 0.28f, -14, 0.45f, -6, 0.7f, 5, 0.92f, 0),
		late = new Curve(0, 0, 0.2f, 0, 0.5f, 1, 1.2f, 1),
		// inside the ball up to 0.9, over it at 1
		hot = new Curve(0, 0, 0.1f, 0, 0.17f, 0.86f, 0.22f, 1, 0.5f, 1, 0.54f, 0.86f, 0.62f, 0, 1.2f, 0),
		maw = new Curve(0, 0, 0.12f, 0, 0.19f, 1, 0.6f, 1, 0.82f, 0, 1.2f, 0),
		lids = new Curve(0, 1, 0.1f, 0.3f, 0.15f, 0.3f, 0.19f, 1, 1.2f, 1),
		wide = new Curve(0, 0.35f, 0.2f, 0.35f, 0.25f, 0.8f, 0.36f, 1.1f, 0.68f, 1.36f, 1.2f, 1.36f),
		flare = new Curve(0, 0.3f, 0.2f, 0.3f, 0.27f, 1.25f, 0.4f, 1.1f, 0.56f, 0.8f, 0.68f, 0.2f, 1.2f, 0.2f),
		drop = new Curve(0, -5, 0.22f, -5.5f, 0.33f, -8, 0.54f, -9.5f, 0.68f, -15.5f, 1.2f, -15.5f),
		turn = new Curve(0, 0, 0.2f, 0, 0.72f, 75, 1.2f, 75),
		mine = new Curve(0, 0, 0.14f, 1, 0.9f, 1, 1.1f, 0, 1.2f, 0);

	public override void Pose(Poser p, float t) {
		float k = shake.At(t);
		ref var ball = ref p["ball"];
		ball.Move(Wave.Free(p.Time, 15) * k, rise.At(t) + Wave.Free(p.Time, 19, 0.3f) * k * 0.6f, 0);
		ball.Turn(0, bow.At(t)); ball.Squash(tall.At(t));
		float lid = lids.At(t); p["eyeR"].Size(1, lid, 1); p["eyeL"].Size(1, lid, 1);
		p["hot"].Show = hot.At(t); p["maw"].Show = maw.At(t);

		for (int i = 0; i < 7; i++) {
			// one after another round the head, in no even order
			Flame(ref p[low[i]], ref p[lowTip[i]], p.Time, t, 0.035f + (i * 3 % 7) * 0.03f, i > 1 && i < 5 ? 0.6f : 0.9f, i == 3 ? 0.7f : 0.9f, i);
			float brow = i == 0 || i == 6 ? 0.45f : 0.85f; // those over the face keep out of its eyes
			Flame(ref p[high[i]], ref p[highTip[i]], p.Time, t, (i * 5 % 7) * 0.03f, brow, 1, i + 7);
		}
		Flame(ref p["crown"], ref p["crownTip"], p.Time, t, 0.1f, 0.1f, 0.85f, 14);

		ref var ring = ref p["ring"];
		ring.Show = t > 0.2f && t < 0.68f ? 1 : 0;
		float w = wide.At(t); ring.Size(w, flare.At(t), w); ring.Turn(0, -bow.At(t)); // level, whatever the ball does
		ring.Yaw += turn.At(t); ring.Y += drop.At(t);

		// embers: the idle's ones give way to those that the burst throws out
		float m = mine.At(t);
		for (int i = 0; i < 6; i++) {
			ref var e = ref p[ember[i]];
			float s = (t - 0.21f - (i * 5 % 6) * 0.025f) / (0.5f + (i * 2 % 3) * 0.07f), there = s <= 0 || s >= 1 ? 0 : Math.Min(1, s * 8) * Math.Min(1, (1 - s) * 2.2f);
			float far = 1 - (1 - s) * (1 - s);
			e.X *= 1 - m; e.Y = e.Y * (1 - m) + m * (s * (20 + i % 3 * 5) - s * s * 14); e.Z = e.Z * (1 - m) + m * (far * (8 + i % 2 * 3) - 3);
			if (i == 0 || i == 5) e.X += m * (i == 0 ? 1 : -1) * (5 + far * 7); // not across its face
			e.Roll += m * s * (i % 2 * 2 - 1) * 70; e.Show = e.Show * (1 - m) + m * there * 1.3f;
		}
	}

	static void Flame(ref Joint root, ref Joint tip, float time, float t, float delay, float lean, float reach, int which) {
		float r = t - delay * late.At(t), q = t < 0.02f ? 0 : r - 0.025f - 0.05f * late.At(t); // the tip comes after
		float l = 1 + (length.At(r) - 1) * reach, o = open.At(r) * lean, blaze = Math.Max(0, l - 1), f = Wave.Flicker(time, 1.6f, which);
		root.Size(1 - blaze * 0.12f, l * (1 + f * 0.1f * blaze), 1 - blaze * 0.12f);
		root.Turn(0, o + f * 5 * blaze, twist.At(r) * (0.4f + lean * 0.6f));
		// dragging while it opens, whipping out and curling up after
		tip.Turn(0, (open.At(q) - open.At(r)) * 0.9f * lean - o * 0.3f, (twist.At(q) - twist.At(r)) * 0.8f + f * 9 * blaze);
		tip.Size(1, 1 + (length.At(q) - 1) * 0.2f, 1);
	}
}
}
