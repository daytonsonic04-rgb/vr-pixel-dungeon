// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: stands clenched for a second, then for half a second sinks by a pixel and grips tighter, index finger and thumb ducking. One heavy clench per round, while
/// fire, grass, boils, rust, light or shadow on it never rest. All six fists: ask p.Has for the parts that only some have.
/// Here: it swells as if drawing breath and leans over; then it sinks and broadens, the fingers press in from the little one to the index, the thumb comes down on them last,
/// and it trembles with force. Then the thumb lets go, the fingers open a crack one after the other, the fist rises a little too high and settles into a second, small squeeze (the original's two per three seconds: a great one and a faint one). The stump follows late.
/// The force squeezes out what lives in it: the flames flare, the boils bulge, the rays blaze, the shadow billows, plate and cuff rattle.
sealed class YogFistIdle : Motion {
	public YogFistIdle() { Length = 3; Frames = new[] { 0, 0, 1 }; Fps = 2; }

	// the whole fist: how tall and how wide
	static readonly Curve tall = new Curve(0, 0, 0.7f, 0.045f, 1.08f, -0.085f, 1.62f, -0.1f, 2.05f, 0.035f, 2.55f, -0.035f, 3, 0);
	static readonly Curve wide = new Curve(0, 0, 0.7f, 0.025f, 1.12f, 0.06f, 1.62f, 0.068f, 2.1f, -0.018f, 2.6f, 0.02f, 3, 0);
	static readonly Curve bow = new Curve(0, 0, 0.65f, -3.2f, 1.15f, 4, 1.62f, 4.8f, 2.1f, -1.8f, 2.6f, 0.9f, 3, 0);
	// one finger: presses in, and later lets go, past its place and back
	static readonly Curve press = new Curve(0, 0, 0.48f, 0, 0.68f, -0.35f, 0.9f, 1.15f, 1.03f, 1);
	static readonly Curve loosen = new Curve(0, 0, 1.58f, 0, 1.88f, -2.15f, 2.06f, -2, 2.42f, -0.65f, 2.7f, -1);
	/// How hard it strains, 0 to 1.
	static readonly Curve force = new Curve(0, 0, 0.8f, 0, 1.25f, 1, 1.6f, 1, 1.88f, 0, 3, 0);
	/// What is squeezed out of it: later, and dies down slowly.
	static readonly Curve surge = new Curve(0, 0, 0.9f, 0, 1.45f, 1, 1.75f, 0.9f, 2.7f, 0, 3, 0);
	static readonly Curve stump = new Curve(0, 0, 0.3f, -1, 0.85f, 3, 1.4f, -7, 1.8f, -6, 2.3f, 3.5f, 2.75f, -1, 3, 0);

	static readonly string[] first = { "little1", "ring1", "middle1", "index1" }, second = { "little2", "ring2", "middle2", "index2" };
	static readonly string[] flames = { "flame1", "flame2", "flame3", "flame4", "flame5" }, grass = { "grass1", "grass2", "grass3", "grass4", "grass5", "grass6" };
	static readonly string[] roots = { "root1", "root2", "root3" }, rootsB = { "root1b", "root2b", "root3b" }, rootsC = { "root1c", "root2c", "root3c" };
	static readonly string[] boils = { "boil1", "boil2", "boil3", "boil4" }, rays = { "ray1", "ray2", "ray3", "ray4", "ray5", "ray6", "ray7" };
	static readonly string[] shadows = { "shadow1", "shadow2", "shadow3", "shadow4" }, shadowsB = { "shadow1b", "shadow2b", "shadow3b", "shadow4b" }, shadowsC = { "shadow1c", "shadow2c", "shadow3c", "shadow4c" };

	public override void Pose(Poser p, float t) {
		float strain = force.At(t), out_ = surge.At(t), time = p.Time + p.Seed * 50, tremble = strain * Wave.Flicker(time, 5, 1);
		ref var hand = ref p["hand"];
		float w = 1 + wide.At(t);
		hand.Size(w, 1 + tall.At(t), w);
		float nod = bow.At(t), lean = Wave.Of(t, Length, 1, 0.02f) * 3.4f + tremble * 0.7f;
		hand.Turn(Wave.Of(t, Length, 1, 0.1f) * 3 + tremble * 0.8f, nod, lean);
		hand.Move(0, (nod < 0 ? -nod : nod) * 0.06f + (lean < 0 ? -lean : lean) * 0.03f, 0); // it rolls on its edge instead of sinking into the floor

		for (int i = 0; i < 4; i++) { // from the little finger to the index
			float grip = press.At(t - i * 0.1f) + loosen.At(t - (3 - i) * 0.1f), open = grip < 0 ? -grip : 0, shut = grip > 0 ? grip : 0;
			p[first[i]].Turn(open * 12 - shut * 5 + strain * Wave.Flicker(time, 4.5f, 3 + i) * 0.9f, 0);
			p[first[i]].Move(0, -shut * (0.12f + i * 0.16f) + open * i * 0.14f, -shut * 0.3f);
			p[second[i]].Turn(open * 4 + shut * 7.5f, 0); // closing: turned back, or its side would sink into the palm
			p[second[i]].Move(-shut * 0.15f, 0, 0);
			float cover = 1 + (open + shut < 0.5f ? (open + shut) * 0.18f : 0.09f); // the cut end of the bone before it would show
			p[second[i]].Size(cover, cover, 1);
		}
		float thumb = press.At(t - 0.42f) + loosen.At(t + 0.08f);
		p["thumb"].Turn(0, thumb < 0 ? thumb * 11 : thumb * 5 + strain * Wave.Flicker(time, 4.5f, 9) * 0.8f);
		if (thumb > 0) p["thumb"].Move(0, -thumb * 0.5f, 0);
		p["wrist"].Turn(Wave.Of(t, Length, 1, -0.12f) * -6, stump.At(t), Wave.Of(t, Length, 1, -0.15f) * 4);

		if (p.Has("flame1")) Burn(p, time, out_);
		if (p.Has("grass1")) Grow(p, time, out_, strain);
		if (p.Has("boil1")) Rot(p, time, out_);
		if (p.Has("plate")) Rattle(p, time, strain, t);
		if (p.Has("ray1")) Shine(p, time, out_);
		if (p.Has("shadow1")) Smoke(p, time, out_);
	}

	static void Burn(Poser p, float time, float surge) {
		for (int i = 0; i < 5; i++) {
			ref var f = ref p[flames[i]];
			float lick = Wave.Flicker(time, 1.15f + i * 0.13f, i), h = 1 + lick * 0.38f + surge * 0.35f;
			f.Size(1 - lick * 0.12f + surge * 0.08f, h, 1 - lick * 0.12f + surge * 0.08f);
			f.Turn(Wave.Flicker(time, 0.5f, i + 20) * 25, Wave.Flicker(time, 0.8f + i * 0.07f, i + 5) * 15 - 4, Wave.Flicker(time, 0.9f - i * 0.06f, i + 11) * 17);
		}
	}

	static void Grow(Poser p, float time, float surge, float strain) {
		for (int i = 0; i < 6; i++) { // a breeze runs through it
			ref var g = ref p[grass[i]];
			g.Turn(0, Wave.Free(time, 0.43f, i * 0.09f) * 14 + strain * Wave.Flicker(time, 4, i) * 7, Wave.Free(time, 0.6f, i * 0.13f) * 16);
			g.Size(1, 1 + surge * 0.25f, 1);
		}
		for (int i = 0; i < 3; i++) {
			float s = i * 0.37f, v = 0.31f + i * 0.05f;
			p[roots[i]].Turn(Wave.Free(time, v, s) * 13, Wave.Free(time, v * 1.3f, s + 0.2f) * 9 - surge * 6);
			p[rootsB[i]].Turn(Wave.Free(time, v, s - 0.14f) * 20, Wave.Free(time, v * 1.3f, s + 0.06f) * 15 - surge * 12);
			p[rootsC[i]].Turn(Wave.Free(time, v, s - 0.28f) * 26, Wave.Free(time, v * 1.3f, s - 0.08f) * 20 - surge * 16);
		}
	}

	static void Rot(Poser p, float time, float surge) {
		for (int i = 0; i < 4; i++) {
			float b = Wave.Free(time, 0.5f + i * 0.06f, i * 0.27f);
			p[boils[i]].Size(1.05f + b * 0.24f + surge * 0.25f);
		}
		// the dead nerves: now and then a jerk
		float a = Jerk(time, 0.45f, 0), c = Jerk(time, 0.37f, 0.45f);
		p["arm1"].Turn(a * 11 + Wave.Free(time, 0.3f) * 4, -a * 9 + surge * 5); p["arm2"].Turn(-c * 12 + Wave.Free(time, 0.26f, 0.3f) * 4, c * 9 - surge * 5);
	}
	static float Jerk(float time, float perSecond, float shift) { float s = Wave.Free(time, perSecond, shift); s = s > 0 ? s * s * s * s : 0; return s * s * (0.7f + 0.3f * Wave.Free(time, 9)); }

	static readonly Curve loose = new Curve(0, 0.1f, 0.7f, 0.3f, 1.1f, 1, 1.65f, 0.9f, 1.9f, 1, 2.5f, 0.15f, 3, 0.1f);
	static void Rattle(Poser p, float time, float strain, float t) {
		float l = loose.At(t);
		p["plate"].Turn(l * Wave.Flicker(time, 3.1f, 2) * 3, 0, l * Wave.Flicker(time, 3.6f, 4) * 4);
		p["plate"].Move(0.15f * l + strain * 0.35f, -l * 0.3f + l * Wave.Flicker(time, 3.3f, 6) * 0.3f, 0);
		p["cuff"].Turn(l * Wave.Flicker(time, 2.7f, 7) * 5, l * Wave.Flicker(time, 2.9f, 8) * 5, l * Wave.Flicker(time, 2.3f, 9) * 8);
		p["cuff"].Move(0, 0, -strain * 0.4f);
	}

	static void Shine(Poser p, float time, float surge) {
		for (int i = 0; i < 7; i++) {
			float b = Wave.Free(time, 0.8f, (i & 1) * 0.5f + i * 0.04f), low = i == 0 || i == 6 ? 1 : 0; // the lowest two end just above the floor
			ref var r = ref p[rays[i]];
			r.Size(1 + surge * 0.3f, (low > 0 ? 0.8f + b * 0.16f : 1 + b * 0.24f + surge * 0.15f) + Wave.Flicker(time, 3, i) * 0.03f, 1 + surge * 0.3f);
			r.Roll += Wave.Free(time, 0.21f) * 7;
		}
		p["halo"].Size(1.06f + Wave.Free(time, 0.8f, 0.2f) * 0.11f + surge * 0.15f);
	}

	static void Smoke(Poser p, float time, float surge) {
		for (int i = 0; i < 4; i++) {
			float s = i * 0.29f, v = 0.36f + i * 0.045f;
			p[shadows[i]].Turn(Wave.Free(time, v * 0.7f, s) * 9, Wave.Free(time, v, s + 0.3f) * 7, Wave.Free(time, v, s) * 10);
			p[shadows[i]].Size(1 + surge * 0.1f, 1 + surge * 0.14f, 1 + surge * 0.1f);
			p[shadowsB[i]].Turn(0, Wave.Free(time, v, s + 0.14f) * 13, Wave.Free(time, v, s - 0.16f) * 19);
			p[shadowsC[i]].Turn(0, Wave.Free(time, v, s - 0.02f) * 17, Wave.Free(time, v, s - 0.32f) * 27);
			p[shadowsC[i]].Size(1, 1.05f + Wave.Free(time, v * 1.7f, s) * 0.2f + surge * 0.15f, 1);
		}
	}
}
}
