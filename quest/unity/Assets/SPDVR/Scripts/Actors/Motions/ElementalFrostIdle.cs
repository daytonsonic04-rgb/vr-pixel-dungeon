// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original, 0.3 s round, over and over: the ball hangs still with sleepy slits for eyes; only the glow round it changes: drips form below it and fall.
/// Blue magic glimmers round it.
/// Here: Cold, slow and stiff. The ball hardly rises and sinks and looks sleepily from side to side; the ring of splinters turns against it and a wave runs
/// round it: one spike after the other grows out and sinks in again. Icicles lengthen until a drop hangs at the tip, falls, and the icicle springs back.
/// Snowflakes sink round it in a spiral, twirling. Once a round it is too cold even for the frost: it shuts its eyes, draws all splinters in, and shivers
/// from head to foot, so that the splinters rattle and the icicles lose a shower of drops; then it breathes out, bristling, and dozes on.
sealed class ElementalFrostIdle : Motion {
	public ElementalFrostIdle() { Length = 4.5f; Frames = new[] { 28, 29, 30 }; Fps = 10; }

	static readonly string[] splinters = { "splinter1", "splinter2", "splinter3", "splinter4", "splinter5", "splinter6", "splinter7", "splinter8", "splinter9" };
	static readonly string[] icicles = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" };
	static readonly string[] flakes = { "flake1", "flake2", "flake3", "flake4", "flake5", "flake6" };
	static readonly string[] drips = { "drip1", "drip2", "drip3", "drip4" };
	/// Where the icicles hang from the ball's middle, and how far down they reach from there.
	static readonly float[] hangX = { 1.15f, 2.3f, 1.15f, -1.15f, -2.3f, -1.15f, 0 }, hangZ = { 2, 0, -2, -2, 0, 2, 0 }, hangY = { -3.5f, -3.5f, -3.5f, -3.5f, -3.5f, -3.5f, -4.4f }, reach = { 1.7f, 3.3f, 2.5f, 1.7f, 3.3f, 2.5f, 3.5f };
	/// The drops: when they fall, from which icicle, and which part plays them.
	static readonly float[] fallAt = { 0.5f, 1.25f, 2.0f, 3.3f, 3.38f, 3.47f, 3.6f };
	static readonly int[] fallFrom = { 6, 4, 1, 5, 2, 0, 6 }, fallPart = { 0, 1, 2, 0, 1, 2, 3 };

	static readonly Curve rise = new Curve(0, 0, 1.1f, 0.55f, 1.5f, 0.55f, 2.6f, -0.3f, 3.0f, -0.65f, 3.55f, -0.5f, 3.95f, 0.3f, 4.5f, 0);
	static readonly Curve look = new Curve(0, 0, 0.7f, 9, 1.2f, 9, 2.1f, -9, 2.6f, -9, 3.0f, 0, 4.5f, 0);
	static readonly Curve ring = new Curve(0, 0, 1.0f, -14, 1.3f, -14, 2.4f, 12, 2.9f, 12, 3.9f, -3, 4.5f, 0);
	/// Draws itself together (1), lets go (below 0).
	static readonly Curve cower = new Curve(0, 0, 2.5f, 0, 2.95f, 1, 3.5f, 0.9f, 3.85f, -0.75f, 4.5f, 0);
	static readonly Curve shiver = new Curve(0, 0, 2.95f, 0, 3.1f, 1, 3.45f, 0.85f, 4.0f, 0, 4.5f, 0);
	static readonly Curve lids = new Curve(0, 0, 2.8f, 0, 2.86f, 1, 3.66f, 1, 3.74f, 0, 4.5f, 0);
	static readonly Curve swell = new Curve(-1.1f, 0, -0.1f, 1, 0, 1, 0.1f, -0.3f, 0.22f, 0.12f, 0.36f, 0);

	float Past(float t, float when) { float u = t - when; return u > Length * 0.7f ? u - Length : u < -Length * 0.5f ? u + Length : u; }
	float Shake(float t, int swings, float shift) => Wave.Of(t, Length, swings, shift);

	public override void Pose(Poser p, float t) {
		float y = rise.At(t), c = cower.At(t), sh = shiver.At(t), yaw = look.At(t) + sh * Shake(t, 50, 0) * 8, roll = sh * Shake(t, 50, 0.3f) * 4 + Wave.Of(t, Length, 1, 0.1f) * 2, sideways = sh * Shake(t, 50, 0.1f) * 0.45f;
		ref var ball = ref p["ball"];
		ball.Move(sideways, y, 0);
		ball.Turn(yaw, c * 5 + Wave.Of(t, Length, 1, 0.4f) * 2, roll);
		ball.Squash(1 - c * 0.07f);
		float shut = lids.At(t);
		if (shut > 0) { ref var lid = ref p["lids"]; lid.Show = Math.Max(lid.Show, shut); lid.Move(0, 0.9f * shut, -0.65f * shut); lid.Size(0.92f, 0.6f, 1); } // pinched: a thin line is left

		p["splinters"].Yaw += ring.At(t);
		for (int k = 0; k < 9; k++) {
			float late = (2 - k % 3) * 0.06f, w = Math.Max(0, Wave.Of(t, Length, 2, -k / 9f)), rattle = shiver.At(t - late);
			w *= w * (1 - Math.Max(0, c));
			ref var s = ref p[splinters[k]];
			s.Move(0, 0, w * 0.5f - Math.Max(0, c) * 0.9f + rattle * Shake(t, 58, k * 0.37f) * 0.35f);
			s.Size(1, 1, 1 + w * 0.5f - Math.Max(0, c) * 0.22f - Math.Min(0, c) * 0.5f);
			s.Turn(rattle * Shake(t, 54, k * 0.31f) * 8, rattle * Shake(t, 62, k * 0.23f) * 8 - w * 5);
		}

		float after = shiver.At(t - 0.15f);
		for (int k = 0; k < 7; k++) {
			float grown = 0;
			for (int d = 0; d < fallAt.Length; d++) if (fallFrom[d] == k) grown += swell.At(Past(t, fallAt[d]));
			ref var i = ref p[icicles[k]];
			i.Size(1, 1 + grown * 0.35f, 1);
			i.Turn(0, SwingZ(t, k, after), SwingX(t, k, after));
		}

		for (int d = 0; d < fallAt.Length; d++) {
			float u = Past(t, fallAt[d]); if (u < -0.6f || u > 0.5f) continue;
			int k = fallFrom[d]; float hang = Math.Min(u, 0), fall = Math.Max(u, 0), at = t - fall, then = shiver.At(at - 0.15f);
			float down = reach[k] * (1 + swell.At(hang) * 0.35f);
			ref var drop = ref p[drips[fallPart[d]]];
			drop.Show = u < 0 ? (u + 0.6f) / 0.6f : u > 0.4f ? (0.5f - u) * 10 : 1;
			drop.Size(0.8f, 0.9f + Math.Min(0.4f, fall * 2), 0.8f);
			drop.Move(hangX[k] - down * Sculptor.Sin(SwingX(at, k, then)), rise.At(at) + hangY[k] - down - 0.3f - fall * fall * 34, hangZ[k] - down * Sculptor.Sin(SwingZ(at, k, then)));
		}

		float gust = Math.Max(0, -cower.At(t)) * 1.5f;
		for (int k = 0; k < 6; k++) { // snow: sinks round it in a spiral, from above its brow round the back to below its chin, so that the face stays free
			float a = p.Time * 0.16f + k / 6f + p.Seed; a -= (float)Math.Floor(a);
			float turn = a * 360 + k % 2 * 16 - 8, wide = 7 + 2.5f * Sculptor.Sin(a * 180) + k % 2 + gust;
			ref var f = ref p[flakes[k]];
			f.Show = Math.Min(1, Math.Min(a, 1 - a) * 6) * (0.55f + k % 3 * 0.13f);
			f.Move(Sculptor.Sin(turn) * wide, 8 - a * 15 + Wave.Free(p.Time, 0.4f, k * 0.3f) * 0.6f, Sculptor.Cos(turn) * wide);
			f.Turn(p.Time * (70 + k * 13) % 360, 30, p.Time * (k % 2 * 200 - 100) % 360);
		}
	}

	float SwingX(float t, int k, float after) => Wave.Of(t, Length, 2, k * 0.13f) * 5 + after * Shake(t, 36, k * 0.27f) * 11;
	float SwingZ(float t, int k, float after) => Wave.Of(t, Length, 1, k * 0.19f) * 5 + after * Shake(t, 32, k * 0.41f) * 11;
}
}
