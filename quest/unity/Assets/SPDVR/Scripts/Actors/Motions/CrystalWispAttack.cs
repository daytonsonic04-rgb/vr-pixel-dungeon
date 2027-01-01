// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Close by. Original: 2 3 4 5 at 16 fps: a dim block of its colour closes round the gem, then white light bursts out round it, small, large,
/// and begins to shrink. The burst itself is the blow; it lands when the frames are over, at 0.25 s.
/// Here: a ram that bursts. 0-0.12 s it sucks light in: it draws back and down, its top tipped away, the gem shrinks and winds up against its spin,
/// motes spiral in and the deep aura closes round it. 0.12-0.25 s it darts forwards and up in half a turn, tipping into the blow; the disc of light
/// opens behind it, four spikes shoot out one after the other while they roll, the facets burst apart (those in front first) round the swollen
/// white core, and a white star stands before it at the hit. Then the star goes first, spikes and disc shrink, the motes fly off and go out;
/// the facets snap shut, top before bottom, and the gem floats back past its place while its spin runs out.
sealed class CrystalWispAttack : Motion {
	public CrystalWispAttack(int colour) { Length = 0.95f; Hit = 0.25f; Frames = new[] { colour * 13 + 2, colour * 13 + 3, colour * 13 + 4, colour * 13 + 5, colour * 13 }; Fps = 16; }

	static readonly Curve ahead = new Curve(0, 0, 0.115f, -2.5f, 0.25f, 5.8f, 0.285f, 5.6f, 0.52f, -1.3f, 0.74f, 0.55f, 0.95f, 0),
		up = new Curve(0, 0, 0.11f, -0.9f, 0.25f, 1.3f, 0.3f, 1.3f, 0.5f, -0.7f, 0.72f, 0.4f, 0.95f, 0),
		tip = new Curve(0, 0, 0.12f, -20, 0.25f, 20, 0.29f, 18, 0.49f, -12, 0.71f, 7, 0.95f, 0),
		spin = new Curve(0, 0, 0.11f, -35, 0.25f, 180, 0.3f, 205, 0.5f, 322, 0.72f, 376, 0.95f, 360),
		lean = new Curve(0, 0, 0.12f, 8, 0.25f, -8, 0.42f, -5, 0.64f, 6, 0.95f, 0),
		gem = new Curve(0, 1, 0.12f, 0.84f, 0.22f, 1.04f, 0.4f, 1, 0.95f, 1),
		// how far the facets stand out, px; each comes a little late in its own way
		burst = new Curve(0, 0, 0.14f, 0, 0.235f, 2, 0.275f, 2, 0.43f, -0.22f, 0.54f, 0.16f, 0.66f, 0),
		core = new Curve(0, 1, 0.12f, 0.7f, 0.25f, 1.6f, 0.28f, 1.6f, 0.4f, 1, 0.95f, 1),
		auraShow = new Curve(0, 0, 0.04f, 1, 0.14f, 1, 0.2f, 0), aura = new Curve(0, 1.25f, 0.12f, 0.76f, 0.2f, 1),
		halo = new Curve(0.1f, 0, 0.17f, 0.55f, 0.25f, 1.08f, 0.29f, 1.08f, 0.52f, 0), blaze = new Curve(0.13f, 0, 0.18f, 0.5f, 0.25f, 1, 0.29f, 0.97f, 0.46f, 0),
		roll = new Curve(0.12f, -20, 0.25f, 15, 0.5f, 40, 0.6f, 40, 0.95f, 0), ray = new Curve(0.14f, 0, 0.225f, 1.12f, 0.27f, 1.05f, 0.4f, 0),
		flash = new Curve(0.195f, 0, 0.25f, 1, 0.28f, 1, 0.345f, 0), twirl = new Curve(0.19f, -50, 0.25f, 0, 0.35f, 25, 0.5f, 25, 0.95f, 0),
		// the motes: way from the middle, size, turn
		far = new Curve(0, 10, 0.12f, 1.5f, 0.235f, 2, 0.33f, 8, 0.62f, 11.5f), mote = new Curve(0, 0, 0.03f, 0.75f, 0.1f, 0.55f, 0.125f, 0, 0.235f, 0, 0.29f, 0.85f, 0.38f, 0.7f, 0.62f, 0),
		orbit = new Curve(0, -150, 0.12f, 0, 0.25f, 60, 0.6f, 130);
	static readonly string[] facets = { "topLF", "topRF", "topRB", "topLB", "lowLF", "lowRF", "lowRB", "lowLB" }, rays = { "rayU", "rayR", "rayD", "rayL" },
		sparks = { "spark1", "spark2", "spark3", "spark4", "spark5", "spark6" };

	public override void Pose(Poser p, float t) {
		float way = p.Seed < 0.5f ? 1 : -1; // some spin to the left, some to the right

		p["wisp"].Move(0, up.At(t), ahead.At(t));
		p["gem"].Turn(way * spin.At(t), 0); p["gem"].Size(gem.At(t));
		p["wisp"].Turn(0, tip.At(t), way * lean.At(t));
		p["flare"].Turn(0, -0.5f * tip.At(t), way * roll.At(t));

		for (int i = 0; i < 8; i++) {
			// at the hit it has made half a turn: what was behind is in front
			float late = ((i & 3) < 2 ? 0.016f : 0) + (i < 4 ? 0 : 0.035f * Later(t)) + (i & 1) * 0.006f, d = burst.At(t - late);
			ref var f = ref p[facets[i]]; f.Z += d; f.Pitch += (i < 4 ? 5 : -5) * d;
		}
		p["core"].Size(core.At(t));
		p["aura"].Show = p["aura"].Show * (1 - blaze.At(t)) + auraShow.At(t); p["aura"].Size(aura.At(t));
		p["halo"].Show += halo.At(t); p["blaze"].Show += blaze.At(t);
		for (int i = 0; i < 4; i++) {
			float k = ray.At(t - i * 0.009f);
			ref var r = ref p[rays[i]]; r.Show += k > 0.02f ? 1 : 0; r.Size(0.5f + 0.5f * k, k > 0.02f ? k : 1, 0.5f + 0.5f * k);
		}
		p["flash"].Show += flash.At(t); p["flash"].Size(1.2f, 1.2f, 0.9f); p["flash"].Move(0, 1.7f * flash.At(t), 0.5f * flash.At(t)); p["flash"].Turn(0, -tip.At(t), way * twirl.At(t));

		for (int i = 0; i < 6; i++) {
			float s = mote.At(t - i * 0.004f), a = way * (orbit.At(t) + i % 3 * 12), own = 6 + i % 4 * 0.5f, off = far.At(t) * (0.9f + i % 3 * 0.1f) - own * s;
			ref var m = ref p[sparks[i]]; m.Show += s; m.Yaw += a; m.X += Sculptor.Sin(a) * off; m.Z += Sculptor.Cos(a) * off;
		}
	}
	/// The lower facets burst with the upper ones, but shut after them.
	static float Later(float t) => t < 0.25f ? 0 : t > 0.35f ? 1 : (t - 0.25f) * 10;
}
}
