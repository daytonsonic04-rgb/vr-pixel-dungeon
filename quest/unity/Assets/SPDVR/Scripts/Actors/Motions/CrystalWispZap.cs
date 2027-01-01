// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// From afar. Original: the same frames 2 3 4 5 at 16 fps, but its halo swells to full strength in 0.2 s, and at that moment a ray of light
/// shoots from its middle to the enemy and the halo drops back.
/// Here the gem is the cannon and stays in its place. It rises, draws back and leans away while the glow contracts and the motes are sucked
/// in; a bright disc with four spikes opens behind it and the four front facets part like a shutter, so that the white core looks out. At 0.2 s
/// the ray stands at full length, a star at its root. The gem is kicked back while the far end of the ray stays where it hit; the ray trembles
/// and then gets thinner, not shorter. The disc dies, the facets close one after the other, the gem glides a little past its place and
/// settles, and a last glint runs over its upper facets.
sealed class CrystalWispZap : Motion {
	public CrystalWispZap(int colour) { Length = 1; Hit = 0.2f; Frames = new[] { colour * 13 + 2, colour * 13 + 3, colour * 13 + 4, colour * 13 + 5, colour * 13 }; Fps = 16; }

	/// How far the far end of the ray is from the middle of the floor, px.
	const float Tip = 15;
	static readonly Curve
		ahead = new Curve(0, 0, 0.11f, -1.6f, 0.2f, -1.2f, 0.26f, -3.6f, 0.34f, -3.1f, 0.66f, 0.9f, 0.84f, -0.15f, 1, 0),
		rise = new Curve(0, 0, 0.11f, 1.1f, 0.2f, 0.9f, 0.28f, 1.7f, 0.62f, -0.5f, 0.84f, 0.15f, 1, 0),
		lean = new Curve(0, 0, 0.11f, -14, 0.2f, 3, 0.27f, -20, 0.4f, -13, 0.68f, 9, 0.86f, -2, 1, 0),
		twist = new Curve(0, 0, 0.1f, -24, 0.2f, 0, 0.3f, 9, 0.5f, 5, 0.72f, -7, 1, 0),
		squeeze = new Curve(0, 0, 0.1f, -0.13f, 0.2f, 0.06f, 0.27f, -0.1f, 0.42f, 0.03f, 0.6f, 0, 1, 0), // longer or shorter along the shot
		glow = new Curve(0, 0, 0.04f, 0.55f, 0.13f, 0.3f, 0.16f, 0, 1, 0),
		motes = new Curve(0, 0, 0.035f, 0.95f, 0.13f, 0, 1, 0), scatter = new Curve(0, 0, 0.2f, 0, 0.29f, 1, 0.4f, 1.15f, 0.56f, 0, 1, 0),
		flare = new Curve(0, 0, 0.06f, 0, 0.125f, 0.72f, 0.19f, 1.08f, 0.24f, 0.95f, 0.42f, 0, 1, 0),
		spikes = new Curve(0, 0, 0.08f, 0, 0.2f, 1.2f, 0.27f, 0.9f, 0.46f, 0, 1, 0),
		core = new Curve(0, 1, 0.1f, 1.1f, 0.2f, 1.75f, 0.3f, 1.5f, 0.55f, 1, 1, 1),
		open = new Curve(0, 0, 0.05f, 0.25f, 0.1f, 0.3f, 0.19f, 1.6f, 0.26f, 1.9f, 0.36f, 1.5f, 1, 1.5f), close = new Curve(0, 1, 0.14f, -0.06f, 0.2f, 0, 1, 0),
		ray = new Curve(0, 0, 0.17f, 0, 0.2f, 1, 1, 1), thick = new Curve(0, 0, 0.17f, 0.5f, 0.2f, 1.45f, 0.24f, 1.15f, 0.32f, 1, 0.41f, 0, 1, 0),
		star = new Curve(0, 0, 0.165f, 0, 0.2f, 1.3f, 0.235f, 1.15f, 0.34f, 0, 1, 0), glint = new Curve(0, 0, 0.06f, 1, 0.14f, 0, 1, 0);
	static readonly string[] front = { "topLF", "lowLF", "lowRF", "topRF" }, back = { "topRB", "lowRB", "lowLB", "topLB" },
		rays = { "rayU", "rayR", "rayD", "rayL" }, sparks = { "spark1", "spark2", "spark3", "spark4", "spark5", "spark6" }, glints = { "glint1", "glint2", "glint3", "glint4" };

	public override void Pose(Poser p, float t) {
		float z = ahead.At(t);
		p["wisp"].Move(0, rise.At(t), z);
		ref var gem = ref p["gem"];
		gem.Turn(twist.At(t), lean.At(t));
		float q = squeeze.At(t); gem.Size(1 - q * 0.5f, 1 - q * 0.5f, 1 + q);

		float wide = open.At(t);
		for (int i = 0; i < 4; i++) {
			float f = wide * close.At(t - 0.34f - i * 0.05f), b = wide * close.At(t - 0.3f - i * 0.04f) * 0.25f;
			p[front[i]].Z += f; p[front[i]].Pitch += (i == 0 || i == 3 ? -9 : 9) * f;
			p[back[i]].Z += b;
		}
		p["core"].Size(core.At(t));
		p["aura"].Show += glow.At(t);

		float l = flare.At(t), k = spikes.At(t);
		p["halo"].Show += l; p["blaze"].Show += l * 0.95f;
		p["flare"].Roll += t * 70;
		for (int i = 0; i < 4; i++) { p[rays[i]].Show += k; p[rays[i]].Size(1, 1 + 0.12f * Wave.Free(t, 13, i * 0.3f), 1); }

		float w = thick.At(t); w *= 1 + 0.16f * Wave.Free(t, 21);
		ref var beam = ref p["beam"];
		if (w > 0.1f) { beam.Show = 1; beam.Size(w, w, 0.02f + 0.98f * ray.At(t) * (Tip - z) / 11); }
		p["flash"].Show += star.At(t); p["flash"].Z += 1; p["flash"].Roll += t * 160;

		float m = motes.At(t), s = scatter.At(t);
		for (int i = 0; i < 6; i++) {
			ref var j = ref p[sparks[i]]; float a = t * (i % 2 == 0 ? 360 : -360); // a whole turn: the idle may be showing one of them
			j.Yaw += a; j.Show += m;
			if (i % 2 == 1) { j.Show += s * 0.6f; j.X += Sculptor.Sin(a) * s * 3; j.Z += Sculptor.Cos(a) * s * 3; } // only the three small ones fly out again, tiny and far
		}
		for (int i = 0; i < 4; i++) { ref var g = ref p[glints[i]]; g.Show += 1.15f * glint.At(t - 0.58f - i * 0.055f); g.Roll += t * 360; }
	}
}
}
