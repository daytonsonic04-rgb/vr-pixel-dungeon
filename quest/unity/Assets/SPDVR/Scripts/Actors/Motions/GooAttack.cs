// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 8 9 10 at 10 fps: piles up at the back, stands up tall, topples forwards with its top over the victim; the blow lands at the end.
/// It squats and its mass flows back (0.07 s), rears up into a tall pillar that still leans back (0.17 s), then breaks forwards like a wave: belly, waist,
/// chest, crown, each a little later, the mass running up through it until the crown hangs swollen over the victim (Hit), the foot dragging behind.
/// It squashes down on the victim, hauls itself back from the foot upwards, the crown last, rocks a little too far back, sags flat and wobbles out.
/// The drips stretch and the bubbles swell late.
sealed class GooAttack : Motion {
	public GooAttack() { Length = 1.1f; Hit = 0.3f; Frames = new[] { 8, 9, 10 }; Fps = 10; }

	static readonly Curve
		tall = new Curve(0, 1, 0.07f, 0.8f, 0.17f, 1.5f, 0.24f, 1.4f, 0.3f, 1.3f, 0.33f, 1.24f, 0.41f, 0.86f, 0.52f, 1, 0.68f, 0.82f, 0.82f, 1.12f, 0.95f, 0.94f, 1.1f, 1),
		ahead = new Curve(0, 0, 0.08f, -1.5f, 0.17f, -0.8f, 0.3f, 5.8f, 0.33f, 5.5f, 0.42f, 3.2f, 0.64f, 0.2f, 0.76f, -0.6f, 0.92f, 0.1f, 1.1f, 0),
		// the foot within the heap: how far it stays behind, and how broad it lies there
		footBack = new Curve(0, 0, 0.08f, 0.8f, 0.17f, 0.4f, 0.3f, -3, 0.34f, -2.9f, 0.42f, -1.6f, 0.56f, 0.4f, 0.74f, 0, 1.1f, 0),
		footWide = new Curve(0, 1, 0.07f, 1.04f, 0.17f, 1.18f, 0.3f, 1.1f, 0.4f, 1.08f, 0.68f, 1.06f, 0.82f, 1, 1.1f, 1),
		footLong = new Curve(0, 1, 0.07f, 1.04f, 0.17f, 1.2f, 0.3f, 1.3f, 0.4f, 1.18f, 0.68f, 1.05f, 0.82f, 1, 1.1f, 1),
		sway = new Curve(0, 0, 0.1f, 2, 0.28f, -1.5f, 0.5f, 2, 0.7f, -2, 0.9f, 1, 1.1f, 0);
	static readonly string[] spine = { "belly", "waist", "chest", "crown" }, rings = { "ring1", "ring2", "ring3", "ring4" };
	static readonly Curve[] bow = {
		new Curve(0, 0, 0.07f, -5, 0.14f, -5, 0.23f, 3, 0.33f, 3.5f, 0.41f, 6, 0.6f, -2, 0.7f, -2.5f, 0.86f, 1, 1.1f, 0),
		new Curve(0, 0, 0.08f, -8, 0.16f, -9, 0.255f, 5, 0.33f, 6, 0.42f, 10, 0.64f, -2, 0.74f, -4, 0.89f, 1.5f, 1.1f, 0),
		new Curve(0, 0, 0.09f, -9, 0.18f, -10, 0.28f, 7, 0.33f, 8, 0.43f, 11, 0.69f, -2, 0.78f, -5, 0.93f, 2.5f, 1.1f, 0),
		new Curve(0, 0, 0.1f, -9, 0.2f, -12, 0.3f, 9, 0.33f, 10, 0.44f, 12, 0.74f, -2, 0.83f, -6, 0.97f, 3, 1.1f, 0),
	}, slide = {
		new Curve(0, 0, 0.07f, -0.8f, 0.15f, -0.6f, 0.24f, 1.8f, 0.33f, 1.7f, 0.42f, 1.1f, 0.6f, -0.2f, 0.84f, 0.1f, 1.1f, 0),
		new Curve(0, 0, 0.08f, -1.1f, 0.16f, -0.8f, 0.265f, 2.1f, 0.33f, 2, 0.43f, 1.3f, 0.65f, -0.3f, 0.88f, 0.1f, 1.1f, 0),
		new Curve(0, 0, 0.09f, -1.2f, 0.18f, -0.9f, 0.285f, 2.1f, 0.33f, 2, 0.45f, 1.3f, 0.71f, -0.5f, 0.92f, 0.2f, 1.1f, 0),
		new Curve(0, 0, 0.1f, -1.1f, 0.2f, -0.9f, 0.3f, 2, 0.33f, 2, 0.46f, 1.3f, 0.77f, -0.5f, 0.96f, 0.3f, 1.1f, 0),
	}, girth = { // the mass runs up, and down again
		new Curve(0, 1, 0.07f, 1.07f, 0.17f, 1.04f, 0.3f, 0.96f, 0.42f, 0.97f, 0.68f, 1.06f, 0.84f, 0.98f, 1.1f, 1),
		new Curve(0, 1, 0.08f, 1.03f, 0.2f, 1.06f, 0.3f, 1.03f, 0.46f, 1.02f, 0.68f, 1.04f, 0.88f, 0.99f, 1.1f, 1),
		new Curve(0, 1, 0.1f, 0.97f, 0.18f, 0.98f, 0.3f, 1.12f, 0.4f, 1.1f, 0.68f, 1.01f, 0.92f, 1.02f, 1.1f, 1),
		new Curve(0, 1, 0.1f, 0.92f, 0.2f, 0.91f, 0.3f, 1.19f, 0.4f, 1.19f, 0.7f, 0.98f, 0.95f, 1.03f, 1.1f, 1),
	};
	static readonly string[] drips = { "drip0", "drip1", "drip2", "drip3", "drip4", "drip5", "drip6", "drip7", "drip8" }, bubbles = { "bubble0", "bubble1", "bubble2", "bubble3" };
	static readonly Curve drip = new Curve(0, 1, 0.08f, 0.85f, 0.21f, 1.28f, 0.34f, 0.85f, 0.5f, 0.95f, 0.64f, 1.15f, 0.8f, 0.9f, 1, 1),
		bubble = new Curve(0, 1, 0.1f, 1.12f, 0.2f, 0.85f, 0.38f, 1.25f, 0.56f, 0.9f, 0.74f, 1.1f, 0.9f, 0.97f, 1, 1);

	public override void Pose(Poser p, float t) {
		p["heap"].Squash(tall.At(t)); p["heap"].Z += ahead.At(t);
		p["foot"].Z += footBack.At(t); p["foot"].Size(footWide.At(t), 1, footLong.At(t));
		float side = (p.Seed < 0.5f ? 1 : -1) * sway.At(t);
		for (int i = 0; i < 4; i++) {
			p[spine[i]].Turn(0, bow[i].At(t), side); p[spine[i]].Z += slide[i].At(t);
			float g = girth[i].At(t); p[rings[i]].Size(g, 1, g);
		}
		for (int i = 0; i < drips.Length; i++) p[drips[i]].Size(1, drip.At(t - i * 4 % 9 * 0.011f), 1);
		for (int i = 0; i < bubbles.Length; i++) p[bubbles[i]].Size(bubble.At(t - i * 0.03f));
	}
}
}
