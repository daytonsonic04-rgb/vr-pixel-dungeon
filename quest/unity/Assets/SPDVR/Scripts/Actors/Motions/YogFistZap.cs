// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: clenched, then thrust forward with the thumb off the fingers, then all four fingers thrown open towards the victim. The bolt leaves at once.
/// Here: the fist squeezes and recoils a little, snaps forward, the thumb flies up and the fingers burst open from the index to the little one, unrolling from the knuckles; what it casts
/// flashes up in the palm and shoots out between them. The shot kicks the open hand back; it hangs there, fingers spread and quivering, until they roll shut one after the other, the little
/// one first, and the thumb locks them with a last clench. Flames, roots, bones, cuff and shadows are blown back and swing after it.
/// Burning, soiled, rotting, rusted and dark.
sealed class YogFistZap : Motion {
	public YogFistZap() { Length = 0.95f; Hit = 0.1f; Frames = new[] { 0, 5, 6 }; Fps = 8; }

	// the whole hand
	static readonly Curve ahead = new Curve(0, 0, 0.042f, -1.7f, 0.1f, 4, 0.12f, 3.7f, 0.21f, -0.9f, 0.36f, 0.5f, 0.6f, -1.8f, 0.83f, 0.5f, 0.95f, 0),
		lift = new Curve(0, 0, 0.042f, 0.7f, 0.1f, 2.1f, 0.21f, 2.5f, 0.42f, 1.9f, 0.68f, 1.5f, 0.85f, 0.3f, 0.95f, 0),
		lean = new Curve(0, 0, 0.042f, -7, 0.1f, 10, 0.21f, -9, 0.34f, -3, 0.46f, -4.5f, 0.64f, -5, 0.84f, 3, 0.95f, 0),
		aim = new Curve(0, 0, 0.042f, 6, 0.12f, -15, 0.22f, -12, 0.42f, -16, 0.72f, 7, 0.95f, 0), // the fingers point straight at the victim
		tilt = new Curve(0, 0, 0.042f, 4, 0.13f, -9, 0.25f, -2, 0.44f, -6, 0.7f, 7, 0.86f, -1.5f, 0.95f, 0),
		tall = new Curve(0, 1, 0.042f, 0.93f, 0.11f, 1.05f, 0.2f, 0.98f, 0.4f, 1, 0.72f, 1.02f, 0.86f, 0.94f, 0.95f, 1);
	static readonly Curve thumbUp = new Curve(0, 0, 0.035f, 4, 0.095f, -42, 0.14f, -60, 0.22f, -46, 0.45f, -56, 0.66f, -52, 0.84f, 5, 0.88f, 5, 0.95f, 0);

	// the fingers: index, middle, ring, little; three joints each
	static readonly string[,] joints = { { "index1", "index2", "index3" }, { "middle1", "middle2", "middle3" }, { "ring1", "ring2", "ring3" }, { "little1", "little2", "little3" } };
	static readonly Curve[] knuckles = new Curve[4], middles = new Curve[4], tips = new Curve[4], fans = new Curve[4];
	static YogFistZap() {
		for (int i = 0; i < 4; i++) {
			// later ones open later and close earlier; while the hand hangs open each is bent a little differently
			float a = i * 0.01f, b = (3 - i) * 0.045f, fan = i == 0 ? 11 : i == 1 ? 4 : i == 2 ? -3 : -8, slack = i == 0 ? 0.8f : i == 1 ? 0.5f : i == 2 ? 0.95f : 1.5f;
			knuckles[i] = new Curve(0, 0, 0.04f, -4, 0.05f + a, -3, 0.15f + a, 82, 0.2f + a, 87, 0.33f, 87 - 9 * slack, 0.45f + b, 85 - 9 * slack, 0.69f + b, -4, 0.87f, -4, 0.95f, 0);
			middles[i] = new Curve(0, 0, 0.065f + a, 0, 0.17f + a, 74, 0.215f + a, 84, 0.33f, 85 - 24 * slack, 0.41f + b, 83 - 24 * slack, 0.63f + b, 0, 0.95f, 0);
			tips[i] = new Curve(0, 0, 0.075f + a, 0, 0.185f + a, 102, 0.235f + a, 118, 0.34f, 116 - 30 * slack, 0.37f + b, 112 - 30 * slack, 0.59f + b, 0, 0.95f, 0);
			fans[i] = new Curve(0, 0, 0.08f + a, 0, 0.2f + a, fan, 0.44f + b, fan * 0.7f, 0.62f + b, 0, 0.95f, 0);
		}
	}
	static readonly Curve quiver = new Curve(0, 0, 0.16f, 0, 0.24f, 1, 0.42f, 0.7f, 0.58f, 0, 0.95f, 0);

	// what it casts
	static readonly Curve flash = new Curve(0, 0, 0.05f, 0, 0.08f, 0.9f, 0.115f, 1.5f, 0.15f, 1.2f, 0.18f, 0, 0.95f, 0), shot = new Curve(0, -5, 0.06f, -5, 0.1f, 0, 0.18f, 13);

	// what hangs on it: degrees, below 0 is blown back
	static readonly Curve blown = new Curve(0, 0, 0.045f, 7, 0.14f, -34, 0.2f, -30, 0.34f, 17, 0.5f, -9, 0.66f, 5, 0.8f, 0, 0.95f, 0),
		flare = new Curve(0, 1, 0.045f, 0.85f, 0.13f, 1.4f, 0.3f, 0.8f, 0.5f, 1.1f, 0.8f, 1, 0.95f, 1), stump = new Curve(0, 0, 0.045f, -4, 0.13f, 11, 0.27f, -8, 0.45f, 4, 0.7f, -3, 0.95f, 0),
		alive = new Curve(0, 0, 0.1f, 1, 0.8f, 1, 0.95f, 0);
	static readonly string[] flames = { "flame1", "flame2", "flame3", "flame4", "flame5" }, grass = { "grass1", "grass2", "grass3", "grass4", "grass5", "grass6" }, boils = { "boil1", "boil2", "boil3", "boil4" },
		roots = { "root1", "root1b", "root1c", "root2", "root2b", "root2c", "root3", "root3b", "root3c" },
		shadows = { "shadow1", "shadow1b", "shadow1c", "shadow2", "shadow2b", "shadow2c", "shadow3", "shadow3b", "shadow3c", "shadow4", "shadow4b", "shadow4c" };

	public override void Pose(Poser p, float t) {
		float w = 1 / tall.At(t);
		ref var hand = ref p["hand"]; hand.Move(0, lift.At(t), ahead.At(t)); hand.Pitch += lean.At(t); hand.Size(w, tall.At(t), w);
		p["fist"].Turn(aim.At(t), 0, tilt.At(t));
		p["thumb"].Pitch += thumbUp.At(t) + quiver.At(t) * 2.5f * Wave.Free(t, 13);

		float q = quiver.At(t);
		for (int i = 0; i < 4; i++) {
			float n = q * Wave.Free(t, 11 + i * 1.7f, i * 0.37f);
			p[joints[i, 0]].Turn(knuckles[i].At(t) + n * 2, 0, fans[i].At(t) + n * 1.2f);
			p[joints[i, 1]].Yaw += middles[i].At(t) + n * 4;
			p[joints[i, 2]].Yaw += tips[i].At(t) + n * 6;
		}

		ref var charge = ref p["charge"]; charge.Show = flash.At(t); charge.Move(-1.5f, 0.5f, shot.At(t)); charge.Roll += t * 900;

		p["wrist"].Turn(-aim.At(t) * 0.35f, stump.At(t));
		Trail(p, t);
	}

	static void Trail(Poser p, float t) {
		float live = alive.At(t);
		if (p.Has("flame1")) for (int i = 0; i < 5; i++) {
			ref var f = ref p[flames[i]]; float late = t - i * 0.012f, k = flare.At(late);
			f.Turn(0, blown.At(late) * 1.1f + live * 8 * Wave.Flicker(p.Time, 2, i), live * 9 * Wave.Flicker(p.Time, 2.3f, i + 7));
			f.Size(0.5f + k * 0.5f, k * (1 + live * 0.12f * Wave.Flicker(p.Time, 3, i + 3)), 0.5f + k * 0.5f);
		}
		if (p.Has("grass1")) for (int i = 0; i < 6; i++) p[grass[i]].Turn(0, blown.At(t - i * 0.009f) * 1.1f, live * 5 * Wave.Free(t, 5, i * 0.3f));
		if (p.Has("root1")) for (int i = 0; i < 9; i++) Swing(ref p[roots[i]], t, i, -0.75f);
		if (p.Has("shadow1")) for (int i = 0; i < 12; i++) Swing(ref p[shadows[i]], t, i, 0.7f);
		if (p.Has("boil1")) for (int i = 0; i < 4; i++) p[boils[i]].Size(1 + (flare.At(t - i * 0.02f) - 1) * 1.1f);
		if (p.Has("arm1")) { p["arm1"].Turn(blown.At(t) * 0.3f, -blown.At(t) * 0.55f); p["arm2"].Turn(-blown.At(t - 0.03f) * 0.35f, -blown.At(t - 0.03f) * 0.5f); }
		if (p.Has("plate")) { float b = blown.At(t); p["plate"].Turn(b * 0.12f, b * 0.15f); p["plate"].X -= b * 0.015f; }
		if (p.Has("cuff")) { float b = blown.At(t - 0.01f); p["cuff"].Turn(b * 0.12f, -b * 0.12f, b * 0.4f); p["cuff"].Z += b * 0.02f; }
	}
	/// One link of something in three links; each further one is later and swings further. way: below 0 for what points backwards: blown back it flies up.
	static void Swing(ref Joint j, float t, int i, float way) {
		int link = i % 3, which = i / 3; float b = blown.At(t - link * 0.025f - which * 0.011f) * way * (0.7f + link * 0.25f);
		j.Turn(b * (which % 2 == 0 ? 0.3f : -0.3f), b);
	}
}
}
