// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, 12 fps: 2 rears up with the wings thrown high and the feet drawn up; 3 slams the wings down and shoots both feet forward, talons spread and
/// white; then one wing beat (0 1). The blow lands after all four frames.
/// Here, a raptor's strike, feet first. To 0.16 s it draws back and rears, wings nearly meeting above its back, hands after the arms, feet tucked up under the
/// breast, tail dipped and fanned, eyes level on the target. To 0.33 s the wings slam down and forwards and throw the body ahead; thighs, shins and feet whip
/// out one after the other, the right foot just before the left, the talons spread and white with long hooks. It hangs there a moment, the talons close and rake down and
/// back, one great beat (up at 0.55 s, down at 0.75 s) carries it backwards, a little too far; legs swing out, tail and wing tips settle last.
sealed class SpiritHawkAttack : Motion {
	public SpiritHawkAttack() { Length = 1; Hit = 0.33f; Calm = 0.1f; Frames = new[] { 2, 3, 0, 1 }; Fps = 12; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.15f, -2.8f, 0.32f, 6.3f, 0.36f, 6.2f, 0.68f, -1.3f, 0.86f, 0.3f, 1, 0),
		up = new Curve(0, 0, 0.05f, -0.4f, 0.16f, 1.2f, 0.31f, 2, 0.38f, 1.8f, 0.56f, -0.5f, 0.76f, 1, 0.9f, -0.15f, 1, 0),
		rear = new Curve(0, 0, 0.15f, -18, 0.21f, -13, 0.32f, -34, 0.37f, -33, 0.53f, 5, 0.72f, -5, 0.88f, 1.5f, 1, 0),
		neck = new Curve(0, 0, 0.15f, 0.5f, 0.32f, 1.3f, 0.38f, 1.2f, 0.6f, -0.2f, 1, 0), // stretched over the rising breast
		nod = new Curve(0, 0, 0.15f, 3, 0.33f, 14, 0.42f, 15, 0.62f, -3, 0.8f, 2, 1, 0),
		wing = new Curve(0, 0, 0.14f, -33, 0.18f, -31, 0.3f, 33, 0.37f, 30, 0.55f, -16, 0.74f, 30, 0.91f, -4, 1, 0),
		sweep = new Curve(0, 0, 0.14f, 8, 0.3f, -13, 0.38f, -10, 0.55f, 10, 0.74f, -7, 1, 0),
		twist = new Curve(0, 0, 0.14f, -8, 0.24f, 14, 0.36f, -6, 0.55f, -8, 0.68f, 10, 0.85f, 0, 1, 0),
		hand = new Curve(0, 0, 0.06f, 12, 0.17f, -28, 0.21f, -32, 0.33f, 40, 0.39f, 36, 0.47f, 30, 0.59f, -14, 0.68f, -8, 0.79f, 32, 0.95f, -3, 1, 0),
		// air under the long feathers: above 0 their ends are bent up
		air = new Curve(0, 0, 0.08f, -10, 0.17f, 4, 0.25f, 24, 0.35f, 5, 0.47f, -14, 0.58f, 0, 0.68f, 15, 0.82f, -4, 1, 0),
		spread = new Curve(0, 0, 0.16f, 8, 0.36f, 10, 0.5f, -10, 0.62f, 4, 1, 0),
		tail = new Curve(0, 0, 0.17f, -16, 0.3f, 14, 0.4f, 20, 0.6f, -14, 0.78f, 8, 0.92f, -3, 1, 0),
		fan = new Curve(0, 1, 0.16f, 1.3f, 0.38f, 1.4f, 0.6f, 0.95f, 0.76f, 1.12f, 1, 1),
		thigh = new Curve(0, 0, 0.15f, -58, 0.19f, -56, 0.3f, -49, 0.36f, -47, 0.47f, -24, 0.61f, 18, 0.76f, -10, 0.9f, 3, 1, 0),
		shin = new Curve(0, 0, 0.15f, 88, 0.19f, 84, 0.31f, -4, 0.36f, -2, 0.46f, 26, 0.64f, -10, 0.8f, 6, 1, 0),
		stretch = new Curve(0, 0, 0.15f, 0.5f, 0.2f, 0.3f, 0.31f, -1.5f, 0.36f, -1.45f, 0.52f, -0.3f, 0.7f, 0, 1, 0),
		foot = new Curve(0, 0, 0.15f, 15, 0.21f, 10, 0.31f, 10, 0.36f, 9, 0.44f, 50, 0.6f, 20, 0.78f, -8, 1, 0),
		apart = new Curve(0, 0, 0.15f, 4, 0.31f, -12, 0.37f, -11, 0.5f, 2, 0.66f, -4, 1, 0),
		claws = new Curve(0, 1, 0.15f, 0.8f, 0.22f, 0.9f, 0.31f, 1.3f, 0.36f, 1.28f, 0.44f, 0.8f, 0.62f, 0.9f, 0.85f, 1, 1, 1),
		flash = new Curve(0, 0, 0.265f, 0, 0.29f, 1, 0.41f, 1, 0.445f, 0, 1, 0);

	public override void Pose(Poser p, float t) {
		float r = rear.At(t);
		p["torso"].Turn(0, r); p["torso"].Move(0, up.At(t), ahead.At(t));
		p["head"].Turn(0, nod.At(t) - r); float n = neck.At(t); p["head"].Move(0, n * 0.7f, n);
		p["breast"].Size(1 + 0.004f * -r * (r < 0 ? 1 : 0));
		p["tail"].Turn(0, tail.At(t)); p["tail"].Size(fan.At(t), 1, 1);
		Wing(p, t, "wingR", "secondR", "handR", "primR");
		Wing(p, t - 0.01f * Ease(t), "wingL", "secondL", "handL", "primL");
		Leg(p, t, 0, "legR", "shinR", "footR", "flashR", "hooksR");
		Leg(p, t - 0.022f * Ease(t), 5, "legL", "shinL", "footL", "flashL", "hooksL");
	}

	/// Lag of the left side: none at the beginning and the end.
	static float Ease(float t) => t < 0.1f ? t * 10 : t > 0.8f ? (1 - t) * 5 : 1;

	static void Wing(Poser p, float t, string arm, string second, string tip, string prim) {
		p[arm].Turn(sweep.At(t), twist.At(t), wing.At(t));
		p[second].Pitch += air.At(t) * 0.6f;
		p[tip].Roll += hand.At(t);
		p[prim].Turn(-spread.At(t), -air.At(t));
	}

	static void Leg(Poser p, float t, float lower, string leg, string shank, string sole, string white, string hooks) {
		p[leg].Turn(0, thigh.At(t), apart.At(t));
		float s = stretch.At(t);
		p[shank].Pitch += shin.At(t) + lower * -s; p[shank].Y += s;
		p[sole].Pitch += foot.At(t); p[sole].Y += s;
		float c = claws.At(t); p[sole].Size(0.5f + c * 0.5f, 1, c);
		p[white].Show = flash.At(t); p[hooks].Show = flash.At(t);
	}
}
}
