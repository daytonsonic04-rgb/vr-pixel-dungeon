// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Calls up the vortex; no lunge. It shuts its eyes, sinks and winds itself up against the spin, then goes off like a top: white hot for a moment with
/// scowl and open mouth, stretched and rising, once right round, leaning so that it staggers as a top does. The beard flies out into a skirt, the tips
/// trailing, the front of the whirl first. At the hit a wreath of splinters bursts out under it, runs ahead of the body, climbs past it, widens, and closes to a point
/// over its head, where it melts; shards and snow are caught by it and climb round the body in a funnel, wider the higher. The body turns a little too far, comes back and wobbles
/// to rest, the icicles fall in, clash inwards and swing out, and the heavy eyelids sink once more.
sealed class VaultBossFrostOperate : Motion {
	public VaultBossFrostOperate() { Length = 1.3f; Hit = 0.25f; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly string[] ice = { "ice0", "ice1", "ice2", "ice3", "ice4", "ice5", "ice6", "ice7", "ice8", "ice9", "ice10", "ice11", "ice12", "ice13" };
	static readonly string[] inner = { "in0", "in1", "in2", "in3", "in4", "in5", "in6" };
	static readonly string[] shard = { "shard0", "shard1", "shard2", "shard3", "shard4", "shard5" };
	static readonly string[] flake = { "flake0", "flake1", "flake2", "flake3" };

	static readonly Curve spin = new Curve(0, 0, 0.12f, -32, 0.25f, 42, 0.45f, 215, 0.65f, 325, 0.88f, 374, 1.08f, 354, 1.3f, 360);
	static readonly Curve height = new Curve(0, 0, 0.12f, -1.6f, 0.3f, 3.2f, 0.55f, 3, 0.92f, -0.7f, 1.1f, 0.3f, 1.3f, 0);
	static readonly Curve tall = new Curve(0, 1, 0.12f, 0.9f, 0.25f, 1.1f, 0.45f, 1.03f, 0.7f, 1, 0.93f, 0.95f, 1.1f, 1.02f, 1.3f, 1);
	static readonly Curve lean = new Curve(0, 0, 0.12f, 6, 0.25f, -9, 0.4f, -8, 0.7f, -4, 0.88f, 8, 1.06f, -5, 1.3f, 0), side = new Curve(0, 0, 0.12f, -5, 0.3f, 7, 0.6f, 7, 0.8f, -7, 0.97f, 6, 1.14f, -3, 1.3f, 0);
	static readonly Curve hot = new Curve(0.03f, 0, 0.13f, 0.88f, 0.21f, 1, 0.27f, 1.05f, 0.34f, 1, 0.44f, 0.88f, 0.55f, 0);
	static readonly Curve lids = new Curve(0, 1, 0.1f, 0.3f, 0.17f, 0.3f, 0.3f, 1.5f, 0.7f, 1.4f, 0.95f, 0.45f, 1.08f, 0.45f, 1.3f, 1);
	static readonly Curve mouth = new Curve(0.16f, 0, 0.3f, 1, 0.6f, 0.9f, 0.88f, 0);
	/// The beard: outwards (degrees; what hangs goes outwards with negative pitch), and how far the tips trail.
	static readonly Curve flare = new Curve(0, 0, 0.1f, -8, 0.32f, 66, 0.5f, 60, 0.84f, -16, 0.98f, 17, 1.11f, -6, 1.23f, 0), trail = new Curve(0, 0, 0.12f, -10, 0.28f, 32, 0.45f, 26, 0.82f, -14, 1.0f, 11, 1.13f, -4, 1.23f, 0);
	static readonly Curve whirl = new Curve(0.17f, 0, 0.25f, 0.8f, 0.34f, 1.12f, 0.6f, 1.4f, 0.84f, 0.02f), thick = new Curve(0.17f, 0.3f, 0.25f, 1.3f, 0.6f, 1.1f, 0.84f, 0.02f), climb = new Curve(0.17f, -9, 0.3f, -7, 0.62f, 7, 0.84f, 15), whirlTurn = new Curve(0.17f, 0, 0.45f, 280, 0.84f, 620);
	/// The loose ice: how much the vortex has hold of it, and how far it has carried it.
	static readonly Curve hold = new Curve(0.06f, 0, 0.3f, 1, 0.65f, 0.95f, 1.15f, 0), swept = new Curve(0.1f, 0, 0.25f, 50, 0.6f, 250, 1.2f, 360);

	public override void Pose(Poser p, float t) {
		ref var ball = ref p["ball"];
		ball.Turn(spin.At(t), lean.At(t), side.At(t)); ball.Y += height.At(t); ball.Squash(tall.At(t));

		p["hot"].Show += hot.At(t);
		p["maw"].Show += mouth.At(t);
		float lid = lids.At(t); Lid(ref p["eyeR"], lid); Lid(ref p["eyeL"], lids.At(t - 0.03f));

		for (int i = 0; i < 14; i++) {
			float late = (i * 5 % 7) * 0.011f, f = flare.At(t - late);
			p[ice[i]].Turn(0, -f * (1 - i % 3 * 0.1f), trail.At(t - late));
			p[ice[i]].SY *= 1 + Math.Max(0, f) * 0.009f;
		}
		for (int i = 0; i < 7; i++) {
			float late = 0.03f + i * 3 % 7 * 0.01f;
			p[inner[i]].Turn(0, -flare.At(t - late) * 0.6f, trail.At(t - late) * 0.8f);
		}

		if (t > 0.17f && t < 0.84f) {
			ref var r = ref p["ring"]; float w = whirl.At(t);
			r.Show = 1; r.Size(w, Math.Max(0.02f, thick.At(t)), w); r.Yaw += whirlTurn.At(t); r.Turn(0, 7, 0); r.Y += climb.At(t);
		}

		float h = hold.At(t), a = swept.At(t);
		for (int i = 0; i < 6; i++) {
			int level = i % 3;
			Sweep(ref p[shard[i]], 12.5f, h, a, 14 + level * 2.5f, level * 2.5f - 2 + 3 * h, 1.15f);
			p[shard[i]].Roll += 65 * h;
		}
		for (int i = 0; i < 4; i++) {
			Sweep(ref p[flake[i]], 11.5f, h, a * 2, 13 + i * 1.5f, i * 2.5f - 5, 0.9f);
			p[flake[i]].Roll += a;
		}
	}

	/// The lower edge stays.
	static void Lid(ref Joint eye, float lid) { eye.Move(0, (1 - lid) * 0.5f, 0.3f * Math.Min(1, Math.Abs(1 - lid) * 4)); eye.SY *= lid; }

	/// Carries a loose piece from where the idle has it round the middle of the ball, home px from there in its own axes.
	static void Sweep(ref Joint j, float home, float hold, float angle, float radius, float y, float show) {
		float x = j.X, z = j.Z + home, far = (float)Math.Sqrt(x * x + z * z), s = Sculptor.Sin(angle), c = Sculptor.Cos(angle);
		float k = far < 0.1f ? 1 : 1 + (radius / far - 1) * hold;
		j.X = (x * c + z * s) * k; j.Z = (z * c - x * s) * k - home; j.Y += (y - j.Y) * hold;
		j.Yaw += angle; j.Show += (show - j.Show) * hold;
	}
}
}
