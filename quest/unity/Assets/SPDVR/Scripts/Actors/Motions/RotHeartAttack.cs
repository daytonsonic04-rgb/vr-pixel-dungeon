// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// It cannot strike: when it is struck, it bursts out toxic gas. The roots clench and the heart is pressed together, low and wide; then it bulges
/// forwards, the pore on its front tears open and the gas shoots out at the hit, cloud after cloud towards the player, while the roots are flung open;
/// then it sags, twitches twice in smaller and smaller beats, the pore closes and the roots take hold again, the front ones first.
/// Hit: the original has one frame at 1 fps for an attack that never happens, and lets the gas out at once when it is struck; so the shortest time that
/// still leaves room for a wind-up. The clouds string out into a plume, each later one smaller and shorter of breath, and shrink away. Clouds at most 14 px beyond the front.
sealed class RotHeartAttack : Motion {
	public RotHeartAttack() { Length = 1.2f; Hit = 0.22f; Frames = new[] { 0 }; Fps = 1; }

	static readonly string[] grips = { "grip0", "grip1", "grip2", "grip3", "grip4" }, tips = { "gripTip0", "gripTip1", "gripTip2", "gripTip3", "gripTip4" },
		roots = { "root0", "root1", "root2", "root3", "root4", "root5", "root6", "root7" }, curls = { "curl1", "curl3", "curl5", "curl7" },
		puffs = { "puff0", "puff1", "puff2", "puff3" };

	// the heart: pressed flat, swollen, held, sunken, two weaker beats
	static readonly Curve tall = new Curve(0, 1, 0.1f, 0.8f, 0.12f, 0.8f, 0.22f, 1.14f, 0.27f, 1.13f, 0.42f, 0.78f, 0.55f, 1.08f, 0.69f, 0.88f, 0.82f, 1.045f, 0.97f, 0.97f, 1.2f, 1),
		wide = new Curve(0, 1, 0.1f, 1.09f, 0.12f, 1.09f, 0.22f, 1.12f, 0.27f, 1.12f, 0.42f, 0.95f, 0.55f, 1.05f, 0.69f, 0.98f, 0.82f, 1.025f, 0.97f, 1, 1.2f, 1),
		deep = new Curve(0, 1, 0.1f, 1.05f, 0.12f, 1.05f, 0.22f, 1.17f, 0.27f, 1.15f, 0.42f, 0.95f, 0.55f, 1.05f, 0.69f, 0.98f, 0.82f, 1.025f, 0.97f, 1, 1.2f, 1),
		rise = new Curve(0, 0, 0.1f, -1.1f, 0.12f, -1.1f, 0.22f, 1, 0.27f, 0.9f, 0.42f, -1.5f, 0.55f, 0.6f, 0.69f, -0.8f, 0.82f, 0.3f, 0.97f, -0.2f, 1.2f, 0),
		ahead = new Curve(0, 0, 0.11f, -0.8f, 0.22f, 1.3f, 0.27f, 1.1f, 0.42f, -0.6f, 0.62f, 0.15f, 0.9f, 0),
		lean = new Curve(0, 0, 0.11f, -7, 0.22f, 6, 0.27f, 4, 0.42f, -5, 0.58f, 3, 0.76f, -1.5f, 1, 0),
		list = new Curve(0, 0, 0.24f, 0, 0.44f, 3.5f, 0.6f, -2, 0.8f, 1, 1.1f, 0),
		pore = new Curve(0, 0, 0.14f, 0, 0.21f, 1, 0.42f, 0.9f, 0.62f, 0, 1.2f, 0), gape = new Curve(0, 1, 0.14f, 0.6f, 0.23f, 1.35f, 0.3f, 1.1f, 0.38f, 1.25f, 0.6f, 0.7f, 1.2f, 1),
		tight = new Curve(0, 1, 0.1f, 0.91f, 0.13f, 0.91f, 0.24f, 1.06f, 0.45f, 0.97f, 0.65f, 1.015f, 0.9f, 1, 1.2f, 1), wring = new Curve(0, 0, 0.11f, 6, 0.25f, -5, 0.5f, 2, 0.8f, 0);

	// roots; each has its own delay
	static readonly float[] late = { 0, 0.09f, 0.19f, 0.14f, 0.04f }, far = { 31, 35, 28, 33, 29 }, sway = { -6, 7, -5, 6, 8 },
		lift = { -19, -25, -21, -24, -20, -26, -22, -21 }, sweep = { 5, -7, 6, -5, 7, -6, 5, -7 };
	static readonly Curve[] hold = new Curve[5], holdTip = new Curve[5], root = new Curve[8], curl = new Curve[4];
	// gas: way along z, and size
	static readonly Curve[] way = new Curve[4], cloud = new Curve[4];
	static readonly float[] leave = { 0.165f, 0.235f, 0.3f, 0.375f }, reach = { 16.5f, 15, 13, 11.5f }, big = { 1.6f, 1.45f, 1.25f, 1 };

	static RotHeartAttack() {
		for (int i = 0; i < 5; i++) {
			float d = late[i];
			hold[i] = new Curve(0, 0, 0.1f, -5, 0.13f, -5, 0.225f, far[i], 0.27f + d * 0.4f, far[i] * 0.97f, 0.58f + d, -6, 0.74f + d, 3, 0.96f + d, 0);
			holdTip[i] = new Curve(0, 0, 0.11f, -4, 0.15f, -4, 0.27f, far[i] * 1.1f, 0.34f + d * 0.4f, far[i] * 0.8f, 0.66f + d, -6, 0.82f + d, 4, 1 + d, 0);
		}
		for (int i = 0; i < 8; i++) {
			float d = i * 3 % 8 * 0.014f;
			root[i] = new Curve(0, 0, 0.11f, -3, 0.24f + d * 0.2f, lift[i], 0.3f + d, lift[i] * 0.85f, 0.52f + d, 0, 0.62f + d, lift[i] * 0.25f, 0.76f + d, 0);
		}
		for (int i = 0; i < 4; i++) {
			float d = i * 3 % 4 * 0.03f, a = leave[i];
			curl[i] = new Curve(0, 0, 0.12f, -32, 0.16f, -30, 0.31f + d, 42, 0.5f + d, -16, 0.7f + d, 9, 0.88f + d, -3, 1.05f + d, 0);
			way[i] = new Curve(a, 0, a + 0.05f, 10, a + 0.16f, reach[i] * 0.78f + 1, a + 0.34f, reach[i] * 0.95f, a + 0.52f, reach[i]);
			cloud[i] = new Curve(a, 0, a + 0.05f, 1, a + 0.2f, big[i], a + 0.3f, big[i] * 0.95f, a + 0.52f, 0);
		}
	}

	public override void Pose(Poser p, float t) {
		ref var heart = ref p["heart"];
		heart.Size(wide.At(t), tall.At(t), deep.At(t)); heart.Move(0, rise.At(t), ahead.At(t)); heart.Turn(0, lean.At(t), list.At(t));
		p["pore"].Show = pore.At(t); p["pore"].Size(gape.At(t), gape.At(t), 1);
		float n = tight.At(t); p["nest"].Size(n, 1, n); p["nest"].Yaw += wring.At(t);
		for (int i = 0; i < 5; i++) {
			float h = hold[i].At(t);
			p[grips[i]].Turn(0, h, h / 30 * sway[i]); p[tips[i]].Turn(0, holdTip[i].At(t), h / 30 * sway[i]);
		}
		for (int i = 0; i < 8; i++) { float r = root[i].At(t); p[roots[i]].Turn(r / lift[i] * sweep[i], r); }
		for (int i = 0; i < 4; i++) {
			p[curls[i]].Pitch += curl[i].At(t);
			float c = cloud[i].At(t); if (c <= 0.01f) continue;
			ref var g = ref p[puffs[i]]; g.Show = 1; g.Size(c); g.Move(0, 0, way[i].At(t)); g.Roll += (i % 2 == 0 ? 90 : -110) * (t - leave[i]);
		}
	}
}
}
