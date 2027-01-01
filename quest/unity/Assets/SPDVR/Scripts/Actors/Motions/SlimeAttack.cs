// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original's pounce (2 3 4 6 5 at 15 fps): gathers, draws up narrow and tall, is a tight ball high up, slaps down wide and flat, swells back.
/// Here the foot holds on to the floor. A quick squat; the drop rears up, narrow, leaning away from the victim, the core left behind below; then it whips
/// over forwards out of its foot, the crown bulging ahead and the tip after it, a round fist that comes down in an arc, furthest at Hit. It sticks
/// there for a blink, collapses into a broad flat cake whose rim spreads, drops spraying low from the front edge, and swells back past its height
/// and wobbles out, less each time, core and side lobes swinging late and out of step. Pose the whole with SlimeForm.Shape; see the parts above SlimeBody.
sealed class SlimeAttack : Motion {
	public SlimeAttack() { Length = 1.1f; Hit = 0.333f; Frames = new[] { 2, 3, 4, 6, 5 }; Fps = 15; }

	static readonly Curve
		tall = new Curve(0, 1, 0.07f, 0.78f, 0.175f, 1.48f, 0.26f, 1.3f, 0.333f, 1.06f, 0.36f, 1, 0.45f, 0.53f, 0.49f, 0.56f, 0.64f, 1.13f, 0.78f, 0.92f, 0.91f, 1.045f, 1.02f, 0.985f, 1.1f, 1),
		// beyond what the height asks for at the same volume
		wide = new Curve(0, 1, 0.07f, 1.02f, 0.2f, 0.94f, 0.333f, 0.9f, 0.363f, 0.92f, 0.46f, 1.02f, 0.58f, 1.03f, 0.72f, 0.97f, 0.86f, 1.02f, 1.1f, 1),
		deep = new Curve(0, 1, 0.07f, 1, 0.2f, 0.96f, 0.333f, 1.12f, 0.36f, 1.1f, 0.46f, 1.02f, 0.58f, 0.97f, 0.72f, 1.03f, 0.86f, 0.98f, 1.1f, 1),
		lean = new Curve(0, 0, 0.07f, 0.3f, 0.18f, -2.3f, 0.333f, 6.3f, 0.36f, 6.2f, 0.46f, 1.5f, 0.64f, -1.1f, 0.79f, 0.7f, 0.93f, -0.3f, 1.1f, 0),
		sway = new Curve(0, 0, 0.5f, 0, 0.68f, 0.6f, 0.84f, -0.4f, 0.98f, 0.15f, 1.1f, 0),
		// the fist
		crownZ = new Curve(0, 0, 0.19f, -0.5f, 0.333f, 5, 0.36f, 4.9f, 0.46f, 0, 1.1f, 0),
		crownY = new Curve(0, 0, 0.2f, 0, 0.333f, 0.7f, 0.36f, 0.6f, 0.45f, 0, 1.1f, 0),
		crownBow = new Curve(0, 0, 0.19f, -8, 0.333f, 36, 0.36f, 42, 0.46f, 0, 1.1f, 0),
		crownSize = new Curve(0, 1, 0.19f, 1, 0.333f, 1.08f, 0.36f, 1.08f, 0.46f, 0.9f, 0.6f, 1, 1.1f, 1),
		crownLong = new Curve(0, 1, 0.2f, 1, 0.333f, 1.14f, 0.36f, 1.12f, 0.45f, 1, 1.1f, 1),
		tipZ = new Curve(0, 0, 0.23f, -0.4f, 0.333f, 3.1f, 0.36f, 3, 0.45f, 0, 1.1f, 0),
		// inside and along the rim, all later than the whole
		coreY = new Curve(0, 0, 0.08f, -0.7f, 0.19f, -1, 0.3f, 0.5f, 0.42f, 0.5f, 0.52f, -0.6f, 0.7f, 0.7f, 0.85f, -0.4f, 0.98f, 0.2f, 1.1f, 0),
		coreZ = new Curve(0, 0, 0.14f, 0.3f, 0.24f, -0.8f, 0.37f, 1.6f, 0.52f, 0.8f, 0.7f, -0.8f, 0.86f, 0.4f, 1.1f, 0),
		rim = new Curve(0, 1, 0.07f, 1.04f, 0.18f, 0.94f, 0.333f, 1, 0.47f, 1.1f, 0.66f, 0.98f, 0.8f, 1.02f, 1.1f, 1),
		lobeR = new Curve(0, 0, 0.4f, 0, 0.52f, 1.2f, 0.67f, -0.5f, 0.82f, 0.7f, 0.96f, -0.2f, 1.1f, 0),
		lobeL = new Curve(0, 0, 0.42f, 0, 0.57f, 1.2f, 0.73f, -0.5f, 0.88f, 0.6f, 1, -0.15f, 1.1f, 0),
		lobeF = new Curve(0, 0, 0.07f, 0.5f, 0.2f, 0, 0.36f, 0.3f, 0.47f, 1.4f, 0.62f, -0.3f, 0.77f, 0.6f, 0.92f, -0.1f, 1.1f, 0),
		lobeB = new Curve(0, 0, 0.17f, 0.6f, 0.3f, 0, 0.5f, 0.2f, 0.62f, 1, 0.78f, -0.3f, 0.92f, 0.3f, 1.1f, 0),
		dropSize = new Curve(0, 0, 0.12f, 1, 0.45f, 0.9f, 1, 0);

	static readonly string[] drops = { "dropA", "dropB", "dropC", "dropD", "dropE", "dropF" };
	// px that each flies outwards, how high, when it leaves, how long it lives
	static readonly float[] far = { 7, 9, 10.5f, 8.5f, 10, 6.5f }, high = { 2, 3, 2.2f, 3.6f, 2.4f, 2.8f }, leave = { 0.405f, 0.39f, 0.375f, 0.38f, 0.395f, 0.415f }, life = { 0.25f, 0.28f, 0.27f, 0.31f, 0.27f, 0.26f };

	public override void Pose(Poser p, float t) {
		float h = tall.At(t), w = 1 / (float)System.Math.Sqrt(h), side = p.Seed < 0.5f ? 1 : -1;
		SlimeForm.Shape(p, h, w * wide.At(t), w * deep.At(t), sway.At(t) * side, lean.At(t));
		float r = rim.At(t); p["sole"].Size(r, 1, r);

		p["crown"].Move(0, crownY.At(t), crownZ.At(t)); p["crown"].Pitch += crownBow.At(t); { float c = crownSize.At(t), k = crownLong.At(t); p["crown"].Size(c, c * k, c * k); }
		p["tip"].Z += tipZ.At(t);
		p["core"].Move(sway.At(t - 0.06f) * side, coreY.At(t), coreZ.At(t));
		p["lobeR"].X += lobeR.At(t); p["lobeL"].X -= lobeL.At(t); p["lobeF"].Z += lobeF.At(t); p["lobeB"].Z -= lobeB.At(t);

		for (int i = 0; i < drops.Length; i++) {
			float k = (t - leave[i]) / life[i];
			if (k <= 0 || k >= 1) continue;
			ref var d = ref p[drops[i]];
			float a = -65 + 26 * i, o = 1 + far[i] * k * (1.6f - 0.6f * k);
			d.Show = dropSize.At(k);
			d.Move(Sculptor.Sin(a) * o, high[i] * 4 * k * (1 - k) - 0.8f * k, Sculptor.Cos(a) * o);
		}
	}
}
}
