// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A scowling ball of fire hovers: it sinks and rises heavily, swells and stretches with its breath, and sways. Its flames never rest (p.Time): each licks
/// up slowly and drops back quickly in its own rhythm, bends sideways and outwards with its tip coming late, and a wave runs round both rings. They trail
/// behind when the ball rises, sinks or turns. The highest peak wanders from one side of the head to the other. Scraps of fire come off its sides one
/// after another, swell, rise and go out.
/// Once a round it gathers itself, the brows draw together, steeper than before, it glares to one side, and all its flames flare up for a moment.
sealed class VaultBossFireIdle : Motion {
	public VaultBossFireIdle() { Length = 3.2f; Frames = new[] { 0, 1, 2, 3 }; Fps = 10; }

	static readonly string[] low = { "low0", "low1", "low2", "low3", "low4", "low5", "low6" }, lowTip = { "low0Tip", "low1Tip", "low2Tip", "low3Tip", "low4Tip", "low5Tip", "low6Tip" },
		high = { "high0", "high1", "high2", "high3", "high4", "high5", "high6" }, highTip = { "high0Tip", "high1Tip", "high2Tip", "high3Tip", "high4Tip", "high5Tip", "high6Tip" },
		ember = { "ember0", "ember1", "ember2", "ember3", "ember4", "ember5" };
	/// Licks per second of each flame, and where it begins.
	static readonly float[] pace = { 1.31f, 1.67f, 1.13f, 1.49f, 1.21f, 1.77f, 1.39f, 1.59f, 1.27f, 1.71f, 1.17f, 1.43f, 1.61f, 1.23f },
		start = { 0.10f, 0.62f, 0.31f, 0.85f, 0.48f, 0.05f, 0.73f, 0.22f, 0.91f, 0.40f, 0.67f, 0.16f, 0.55f, 0.80f };
	/// Those at the front are 2 and 5: moved round to the sides, clear of the face.
	static readonly float[] emberAside = { 5, 0, 0, 0, 0, -7 };

	// the small own act
	static readonly Curve look = new Curve(0, 0, 1.15f, 0, 1.45f, -8, 1.8f, 28, 2.35f, 26, 2.95f, -2, 3.2f, 0);
	static readonly Curve scowl = new Curve(0, 0, 1.2f, 0, 1.6f, 1, 2.4f, 1, 2.8f, 0, 3.2f, 0);
	static readonly Curve flare = new Curve(0, 0, 1.1f, 0, 1.5f, -0.45f, 1.86f, 1, 2.15f, 0.75f, 2.8f, 0, 3.2f, 0);

	/// A lick of flame, -1..1: climbs for two thirds of its time, then drops.
	static float Lick(float phase) {
		phase -= (float)Math.Floor(phase);
		float k = phase < 0.66f ? phase / 0.66f : (1 - phase) / 0.34f;
		return k * k * (6 - 4 * k) - 1;
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 37, glare = scowl.At(t), blaze = flare.At(t), yaw = look.At(t);
		float hover = Wave.Of(t, Length, 1, -0.25f), climb = Wave.Of(t, Length), breath = Wave.Of(t, Length, 2, 0.1f), sway = Wave.Of(t, Length, 1, 0.12f);
		float turning = (yaw - look.At(t < 0.12f ? t - 0.12f + Length : t - 0.12f)) / 0.12f; // degrees per second

		ref var ball = ref p["ball"];
		ball.Move(sway * 0.9f, hover * 1.3f + blaze * 0.5f, glare * 0.8f);
		ball.Turn(yaw + sway * 4, glare * 6 + Wave.Of(t, Length, 1, 0.4f) * 2.5f, sway * 5 - yaw * 0.12f);
		ball.Squash(1 + breath * 0.035f - blaze * 0.03f);
		ball.Size(1 + breath * 0.02f + blaze * 0.04f);

		// the brows
		p["eyeR"].Move(-glare * 0.6f, glare * 0.3f, glare * 0.9f); p["eyeL"].Move(glare * 0.6f, glare * 0.3f, glare * 0.9f);
		p["eyeR"].Roll -= glare * 10; p["eyeL"].Roll += glare * 10; // steeper, without dipping into the mouth

		float drag = Math.Max(-22, Math.Min(22, turning * 0.14f)), peak = Wave.Of(t, Length, 1, 0.3f);
		for (int i = 0; i < 7; i++) {
			Flame(ref p[low[i]], ref p[lowTip[i]], time, i, 2 * i / 7f, drag, climb, blaze, 0, 6);
			float side = Sculptor.Sin((i + 0.5f) * 360 / 7);
			Flame(ref p[high[i]], ref p[highTip[i]], time, i + 7, 2 * i / 7f + 0.4f, drag, climb, blaze, peak * side * 0.26f, 4);
		}

		// the crown
		float c = Lick(time * 1.07f), late = Lick(time * 1.07f - 0.15f);
		ref var crown = ref p["crown"];
		crown.Turn(0, -climb * 3 + Wave.Free(time, 0.71f) * 5, peak * 15 + Wave.Free(time, 0.93f, 0.3f) * 6);
		crown.Size(1 - c * 0.05f, 1.1f + c * 0.22f + blaze * 0.3f + climb * 0.05f, 1 - c * 0.05f);
		ref var crownTip = ref p["crownTip"];
		crownTip.Turn(0, Wave.Free(time, 0.71f, -0.17f) * 9, Wave.Of(t, Length, 1, 0.18f) * 15 + Wave.Free(time, 0.93f, 0.1f) * 13);
		crownTip.Size(1 - late * 0.1f, 1.08f + late * 0.28f, 1 - late * 0.1f);

		for (int i = 0; i < 6; i++) {
			float u = time * 0.55f + i * 0.5f + i / 2 / 6f; u -= (float)Math.Floor(u);
			ref var e = ref p[ember[i]];
			e.Show = Math.Min(1, u / 0.16f) * Math.Min(1, (1 - u) / 0.5f) * 1.6f;
			e.Move(emberAside[i] + Wave.Free(u, 1.3f, i * 0.37f) * 1.3f * u, -3 + u * (15 + i % 3 * 2), (emberAside[i] != 0 ? -2 : 0) + 1.5f * u);
			e.Turn(0, 0, Wave.Free(u, 1.6f, i * 0.37f) * 22);
			e.Size(0.85f, 1.25f + 0.5f * u, 0.85f);
		}
	}

	static void Flame(ref Joint root, ref Joint tip, float time, int n, float round, float drag, float climb, float blaze, float taller, float outwards) {
		float phase = time * pace[n] + start[n], a = Lick(phase), b = Lick(phase - 0.17f);
		float wave = Wave.Free(time, 0.8f, -round), waveLate = Wave.Free(time, 0.8f, -round - 0.16f);
		float bend = Wave.Free(time, pace[n] * 0.62f, start[n]), bendLate = Wave.Free(time, pace[n] * 0.62f, start[n] - 0.2f);
		root.Turn(0, outwards + wave * 5 + blaze * 6 - climb * 3, bend * 6 + wave * 3 - drag * 0.6f);
		root.Size(1 - a * 0.06f, 1.14f + a * 0.25f + wave * 0.13f + blaze * 0.35f + climb * 0.05f + taller, 1 - a * 0.06f);
		tip.Turn(0, waveLate * 13 - blaze * 6 - climb * 4, bendLate * 19 + waveLate * 5 - drag);
		tip.Size(1 - b * 0.12f, 1.15f + b * 0.4f, 1 - b * 0.12f);
	}
}
}
