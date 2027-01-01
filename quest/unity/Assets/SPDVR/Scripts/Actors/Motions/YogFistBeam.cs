// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The bright fist. Original: the same frames as the other spells (clenched, thrust forward, fingers thrown open), but at once a ray of light stands between it and the victim
/// and fades in about a second: the open hand holds against it.
/// 0-0.045 s: it contracts, rays and halo shrink as if the light were drawn in. By 0.1 s: a thrust, the thumb flies up, the fingers spring open round a blazing star, the rays shoot
/// out behind. Until 0.7 s it holds the beam: the light throws it back, it leans into it, and at 0.42 s a second surge does it again; everything trembles, the star throbs and gets smaller, the rays flicker. Then the star goes out,
/// the hand sags, the fingers close from the little one to the index, the thumb last with a squeeze, and the rays grow back a little too far and settle.
sealed class YogFistBeam : Motion {
	public YogFistBeam() { Length = 1.2f; Hit = 0.1f; Calm = 0.5f; Frames = new[] { 0, 5, 6 }; Fps = 8; }

	static readonly string[] first = { "index1", "middle1", "ring1", "little1" }, second = { "index2", "middle2", "ring2", "little2" }, third = { "index3", "middle3", "ring3", "little3" },
		rays = { "ray1", "ray2", "ray3", "ray4", "ray5", "ray6", "ray7" };
	static readonly Curve
		ahead = new Curve(0, 0, 0.045f, -1.6f, 0.1f, 2.7f, 0.13f, 1.9f, 0.21f, 0.6f, 0.34f, 0.9f, 0.42f, -0.6f, 0.56f, -0.2f, 0.7f, -1.2f, 0.84f, 0.8f, 1.05f, -0.4f, 1.2f, 0),
		up = new Curve(0, 0, 0.04f, 0, 0.1f, 1.6f, 0.45f, 1.8f, 0.7f, 2, 0.9f, 1, 1.05f, 0.1f, 1.2f, 0),
		lean = new Curve(0, 0, 0.045f, -5, 0.1f, 3, 0.19f, -7, 0.34f, 2, 0.42f, -1.5f, 0.58f, 3.5f, 0.7f, 2.5f, 0.87f, 5, 1.07f, -2, 1.2f, 0),
		tall = new Curve(0, 1, 0.045f, 0.9f, 0.1f, 1.05f, 0.18f, 1, 0.7f, 1, 0.88f, 0.94f, 1.02f, 1.01f, 1.1f, 0.95f, 1.2f, 1),
		turn = new Curve(0, 0, 0.045f, 4, 0.1f, -8, 0.7f, -9, 1.05f, 1.5f, 1.2f, 0),
		opening = new Curve(0, 0, 0.01f, 0, 0.03f, 0.15f, 0.1f, 0.81f, 0.145f, 1.03f, 0.24f, 0.94f, 0.36f, 0.91f, 0.43f, 1.03f, 0.7f, 0.84f),
		closing = new Curve(0.7f, 0, 0.8f, 0.3f, 0.92f, 1.03f, 1, 1),
		thumb = new Curve(0, 0, 0.012f, 2, 0.065f, -48, 0.11f, -60, 0.2f, -48, 0.34f, -46, 0.43f, -55, 0.7f, -45, 0.84f, -40, 0.98f, -36, 1.09f, 5, 1.2f, 0),
		tremble = new Curve(0.06f, 0, 0.14f, 1, 0.55f, 0.85f, 0.78f, 0),
		star = new Curve(0.045f, 0, 0.1f, 1.6f, 0.2f, 1.2f, 0.34f, 1.05f, 0.42f, 1.35f, 0.6f, 0.8f, 0.7f, 0.6f, 0.8f, 0),
		bud = new Curve(0.045f, -5, 0.12f, 2.5f), // the star is born in the palm
		shine = new Curve(0, 1, 0.045f, 0.45f, 0.11f, 1.6f, 0.22f, 1.25f, 0.34f, 1.12f, 0.42f, 1.5f, 0.6f, 1.05f, 0.84f, 0.6f, 1.05f, 1.14f, 1.2f, 1),
		halo = new Curve(0, 1, 0.045f, 0.75f, 0.1f, 1.35f, 0.22f, 1.15f, 0.34f, 1.1f, 0.42f, 1.28f, 0.65f, 1.05f, 0.84f, 0.8f, 1.06f, 1.06f, 1.2f, 1);
	/// How far each finger fans up, in degrees: the widest gap is in the middle, where the star shines through.
	static readonly float[] fan = { 17, 9, -4, -5 };

	static float Open(float t, int finger, int joint) => opening.At(t - finger * 0.004f - joint * 0.003f) * (1 - closing.At(t - (3 - finger) * 0.045f + joint * 0.03f));

	public override void Pose(Poser p, float t) {
		float s = tremble.At(t), time = p.Time + p.Seed * 9;
		p["hand"].Move(Wave.Flicker(time, 6, 1) * 0.4f * s, up.At(t), ahead.At(t) + Wave.Flicker(time, 5, 2) * 0.4f * s);
		p["hand"].Turn(turn.At(t), 0); p["hand"].Squash(tall.At(t));
		p["fist"].Turn(Wave.Flicker(time, 5, 3) * 1.5f * s, lean.At(t) + Wave.Flicker(time, 5, 4) * 1.3f * s, Wave.Flicker(time, 4, 5) * 1.8f * s);
		p["wrist"].Turn(0, -lean.At(t - 0.03f) * 0.8f);
		for (int i = 0; i < 4; i++) {
			float a = Open(t, i, 0), b = Open(t, i, 1), c = Open(t, i, 2), quiver = Wave.Flicker(time, 5, 6 + i) * 4 * s;
			p[first[i]].Turn(a * (84 - i * 2) + quiver, 0, a * fan[i]);
			p[second[i]].Turn(b * 68 + quiver, 0);
			p[third[i]].Turn(c * 92 + quiver, 0);
		}
		p["thumb"].Pitch += thumb.At(t) + Wave.Flicker(time, 5, 11) * 3 * s;
		float glow = star.At(t);
		if (glow > 0.01f) {
			p["charge"].Show = 1; p["charge"].Z += bud.At(t); p["charge"].Size(glow * (1 + 0.16f * Wave.Free(t, 11) * s)); p["charge"].Roll += t * 160;
		}
		float all = shine.At(t);
		for (int i = 0; i < 7; i++) {
			float l = all * (1 + 0.17f * Wave.Flicker(time, 4, 20 + i) * s);
			p[rays[i]].Size(1, (i == 0 || i == 6) && l > 1 ? 1 + (l - 1) * 0.05f : l, 1); // the lowest two end at the floor
		}
		p["halo"].Size(halo.At(t) * (1 + 0.07f * Wave.Flicker(time, 4, 30) * s));
	}
}
}
