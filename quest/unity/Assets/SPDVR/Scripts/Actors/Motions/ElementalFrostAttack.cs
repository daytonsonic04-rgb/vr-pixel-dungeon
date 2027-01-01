// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: turns icy white and small, swells, then is at its largest with the mouth wide open (0.2 s), and the blow lands and may freeze the victim.
/// Here: It shrinks back stiffly, eyes pinched shut, and pulls all its splinters in. Then it turns white and rams straight forwards, swelling, every
/// splinter driven out and leaning ahead like a claw of ice, and out of the wide open mouth stabs the lance, longest at the hit; the icicles trail and are then
/// flung ahead, four shards burst aside, the snow round it is blown away. For a moment it stands frozen like that; a shudder runs through it, the lance
/// slides back in and the mouth closes, it glides back a little too far, and the splinters snap back into the ball one after the other.
sealed class ElementalFrostAttack : Motion {
	public ElementalFrostAttack() { Length = 1.0f; Hit = 0.2f; Calm = 1; Frames = new[] { 32, 33, 34, 28 }; Fps = 15; }

	static readonly string[] splinters = { "splinter1", "splinter2", "splinter3", "splinter4", "splinter5", "splinter6", "splinter7", "splinter8", "splinter9" };
	static readonly string[] icicles = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" };
	static readonly string[] shards = { "shard1", "shard2", "shard3", "shard4" }, flakes = { "flake1", "flake2", "flake3", "flake4", "flake5", "flake6" }, drips = { "drip1", "drip2", "drip3", "drip4" };
	/// How far each splinter leans ahead, and its turn to sink in again.
	static readonly float[] lean = { -28, -48, -50, -40, 0, 40, 50, 48, 28 };
	static readonly int[] turn = { 6, 2, 4, 0, 8, 3, 1, 5, 7 };
	static readonly float[] shardYaw = { 62, -50, -74, 40 }, shardPitch = { -38, -52, 22, 34 };

	static readonly Curve ahead = new Curve(0, 0, 0.09f, -3.2f, 0.11f, -3, 0.2f, 5, 0.31f, 4.8f, 0.46f, 4.3f, 0.76f, -0.6f, 1, 0);
	static readonly Curve up = new Curve(0, 0, 0.09f, 0.5f, 0.2f, -0.4f, 0.4f, -0.5f, 0.7f, 0.35f, 1, 0);
	static readonly Curve bow = new Curve(0, 0, 0.085f, -9, 0.14f, 9, 0.2f, -7, 0.34f, -5, 0.52f, 6, 0.76f, -5, 1, 0);
	static readonly Curve size = new Curve(0, 1, 0.09f, 0.82f, 0.2f, 1.13f, 0.4f, 1.11f, 0.68f, 0.96f, 1, 1);
	static readonly Curve longer = new Curve(0, 1, 0.09f, 0.94f, 0.15f, 1.12f, 0.2f, 1.04f, 0.3f, 1, 1, 1);
	static readonly Curve drive = new Curve(0, 0, 0.085f, -1, 0.11f, -1, 0.2f, 1.08f, 0.26f, 1);
	static readonly Curve sink = new Curve(0, 1, 0.42f, 1, 0.52f, -0.35f, 0.61f, 0);
	static readonly Curve white = new Curve(0, 0, 0.085f, 0, 0.105f, 1, 0.6f, 1, 0.68f, 0.86f, 0.7f, 0);
	static readonly Curve mouth = new Curve(0, 0.3f, 0.1f, 0.3f, 0.19f, 1.35f, 0.4f, 1.25f, 0.58f, 0.3f);
	static readonly Curve maw = new Curve(0, 0, 0.1f, 0, 0.12f, 1, 0.56f, 1, 0.62f, 0);
	static readonly Curve lance = new Curve(0, 0, 0.12f, 0, 0.2f, 1, 0.38f, 0.97f, 0.53f, 0);
	static readonly Curve lids = new Curve(0, 0, 0.03f, 0, 0.055f, 1, 0.1f, 1, 0.11f, 0);
	static readonly Curve shudder = new Curve(0, 0, 0.27f, 0, 0.33f, 1, 0.42f, 0.8f, 0.58f, 0);
	static readonly Curve swing = new Curve(0, 0, 0.1f, -18, 0.16f, 30, 0.24f, -52, 0.34f, -42, 0.5f, -30, 0.7f, -24, 0.84f, 11, 0.94f, -3, 1, 0);
	static readonly Curve fly = new Curve(0.17f, 0, 0.3f, 6, 0.5f, 10), flyShow = new Curve(0.17f, 0, 0.21f, 0.6f, 0.34f, 0.5f, 0.5f, 0);
	static readonly Curve gust = new Curve(0, 0, 0.09f, -0.25f, 0.28f, 0.8f, 1, 0);
	static readonly Curve drops = new Curve(0, 1, 0.05f, 0, 0.85f, 0, 1, 1);

	public override void Pose(Poser p, float t) {
		float sh = shudder.At(t), f = size.At(t), l = longer.At(t);
		ref var ball = ref p["ball"];
		ball.Move(sh * Wave.Free(t, 19) * 0.5f, up.At(t), ahead.At(t));
		ball.Turn(sh * Wave.Free(t, 19, 0.2f) * 5, bow.At(t), sh * Wave.Free(t, 17, 0.4f) * 5);
		ball.Size(f / l, f / l, f * l);

		float shut = lids.At(t);
		if (shut > 0) { ref var lid = ref p["lids"]; if (lid.Show < shut) { lid.Show = shut; lid.Y = 0.9f * shut; lid.Z = -0.65f * shut; lid.SX = 0.92f; lid.SY = 0.6f; } }
		p["hot"].Show = white.At(t);
		ref var m = ref p["maw"]; m.Show = maw.At(t); m.Move(0, 0.35f, 0); m.Size(1.1f, mouth.At(t), 1);

		float stab = lance.At(t);
		ref var spear = ref p["lance"];
		spear.Show = stab > 0.01f ? 1 : 0;
		spear.Move(0, -1.6f, -0.5f); spear.Size(0.75f, 0.64f, 0.15f + stab * 0.95f);

		for (int k = 0; k < 9; k++) {
			float d = drive.At(t) * sink.At(t - turn[k] * 0.045f), pos = Math.Max(0, d), neg = Math.Min(0, d), rattle = sh * Wave.Free(t, 21, k * 0.37f);
			ref var s = ref p[splinters[k]];
			s.Move(0, 0, pos * 0.3f + neg * 0.9f);
			s.Size(1 + pos * 0.1f, 1 + pos * 0.1f, 1 + pos * 0.6f + neg * 0.55f);
			s.Turn(lean[k] * pos + rattle * 5, (k == 4 ? -48 : 0) * pos + rattle * 4);
		}
		for (int k = 0; k < 7; k++) {
			ref var i = ref p[icicles[k]];
			float w = swing.At(t - (k % 3) * 0.012f * Math.Min(1, (1 - t) * 8));
			i.Turn(0, w * (0.85f + k % 2 * 0.2f), sh * Wave.Free(t, 20, k * 0.27f) * 10);
			i.Size(1, 1 + Math.Max(0, -w) * 0.007f, 1);
		}
		for (int k = 0; k < 4; k++) {
			ref var s = ref p[shards[k]];
			s.Show = flyShow.At(t - k * 0.008f);
			float out_ = 2.5f + fly.At(t) * (0.85f + k * 0.08f), c = Sculptor.Cos(shardPitch[k]);
			s.Turn(shardYaw[k], shardPitch[k]);
			s.Move(Sculptor.Sin(shardYaw[k]) * c * out_, -Sculptor.Sin(shardPitch[k]) * out_ - Math.Max(0, t - 0.22f) * 8, Sculptor.Cos(shardYaw[k]) * c * out_);
		}
		float g = gust.At(t);
		for (int k = 0; k < 6; k++) { ref var s = ref p[flakes[k]]; s.X *= 1 + g * 0.7f; s.Y *= 1 + g * 0.4f; s.Z = s.Z * (1 + g * 0.3f) + g * 3; }
		float dry = drops.At(t); // no drop hangs in the air where an icicle was
		for (int k = 0; k < 4; k++) p[drips[k]].Show *= dry;
	}
}
}
