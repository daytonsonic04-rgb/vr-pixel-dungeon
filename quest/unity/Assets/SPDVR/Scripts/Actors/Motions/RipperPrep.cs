// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Getting ready to leap. The original holds one frame (9) until it leaps: lower, leaning back, the claws drawn in to the hips, the eyes on the target.
/// Here: a short stretch upwards, then it drops deep between wide knees, the trunk bows over them like a spring, both arms are drawn back low beside the hips with
/// the hooks spread, the skull is thrust ahead and the eyes flare up (Hit: it is down). It holds that, trembling, sinks a little deeper, treads from foot to foot like
/// a cat before its jump, opens and closes its hooks one by one; then it rises and takes aim again. The game repeats this for as long as it aims.
sealed class RipperPrep : Motion {
	public RipperPrep() { Length = 3.2f; Hit = 0.4f; Frames = new[] { 9 }; Fps = 1; }

	/// 0 at rest, 1 down in the crouch. Legs first, then the trunk, the arms and the head, each a little later; up again in the same order.
	static readonly Curve down = new Curve(0, 0, 0.1f, -0.14f, 0.36f, 1.06f, 0.52f, 0.96f, 1.5f, 1.03f, 2.6f, 1.12f, 3.08f, -0.03f, 3.2f, 0),
		bow = new Curve(0, 0, 0.17f, -0.42f, 0.42f, 1.08f, 0.6f, 0.95f, 2.6f, 1.06f, 3.1f, -0.03f, 3.2f, 0),
		arms = new Curve(0, 0, 0.13f, -0.22f, 0.44f, 1.1f, 0.64f, 0.96f, 2.64f, 1.06f, 3.12f, -0.03f, 3.2f, 0),
		head = new Curve(0, 0, 0.16f, -0.2f, 0.46f, 1.1f, 0.66f, 0.97f, 2.62f, 1.05f, 3.2f, 0),
		hold = new Curve(0, 0, 0.35f, 0, 0.7f, 1, 2.45f, 1, 2.85f, 0, 3.2f, 0),
		sway = new Curve(0, 0, 0.5f, 0, 0.9f, 1, 1.3f, -1, 1.7f, 1, 2.06f, -1, 2.4f, 0.8f, 2.8f, 0, 3.2f, 0),
		flare = new Curve(0, 0, 0.24f, 0, 0.42f, 1.25f, 0.6f, 1, 2.6f, 1, 2.9f, 0, 3.2f, 0);
	// one hook after the other: outer right, inner left, inner right, outer left
	static readonly Curve r1 = new Curve(0, 0, 0.7f, 0, 0.9f, 1, 1.1f, 0, 1.9f, 0, 2.08f, 1, 2.28f, 0, 3.2f, 0), l2 = new Curve(0, 0, 0.95f, 0, 1.15f, 1, 1.35f, 0, 2.1f, 0, 2.3f, 1, 2.5f, 0, 3.2f, 0),
		r2 = new Curve(0, 0, 1.2f, 0, 1.4f, 1, 1.62f, 0, 3.2f, 0), l1 = new Curve(0, 0, 1.45f, 0, 1.66f, 1, 1.88f, 0, 3.2f, 0);

	public override void Pose(Poser p, float t) {
		float d = down.At(t), b = bow.At(t), a = arms.At(t), h = head.At(t), k = hold.At(t), w = sway.At(t);
		float shake = Wave.Flicker(p.Time, 5, p.Seed) * k, shake2 = Wave.Flicker(p.Time, 5.6f, p.Seed + 3) * k;

		p["hips"].Move(w * 1.1f + shake * 0.07f, -2.3f * d, -1.9f * d);
		p["hips"].Turn(w * 5, 8 * b, w * -4);
		p["belly"].Turn(0, 16 * b, w * 2);
		p["chest"].Turn(w * -4 + shake * 0.8f, 12 * b + shake2 * 1.2f, w * 3);
		p["head"].Turn(w * -2, -31 * h - shake2 * 1.2f, w * -2);
		p["head"].Move(0, 0.2f * h, 1.0f * h);
		p["jaw"].Turn(0, 17 * h + 3 * shake); p["jaw"].Z += 0.9f * h;
		p["flare"].Show = flare.At(t) * (0.82f + 0.14f * Wave.Of(t, Length, 8) * k);

		float low = 3.9f - 2.3f * d, back = 1.9f * d;
		Leg(p, "legR", "shinR", "footR", 18 * d, 0, 8 * b, Math.Max(0, -w) * 0.6f, 1.7f - w * 1.1f, low, 0.5f + back, 0.5f);
		Leg(p, "legL", "shinL", "footL", 42 * d, -56 * d - 16 * Math.Max(0, w), 8 * b, Math.Max(0, w) * 0.6f, 1.7f + w * 1.1f, low, back - 3.9f, -3.9f);
		Arm(p, "armR", "foreR", "handR", "hookR1", "hookR2", a, shake, r1.At(t), r2.At(t));
		Arm(p, "armL", "foreL", "handL", "hookL1", "hookL2", a, shake2, l1.At(t), l2.At(t));
	}

	const float Thigh = 2.65f, Shin = 3, Deg = 57.2958f;
	static float Angle(float cos) => (float)Math.Acos(Math.Max(-1, Math.Min(1, cos))) * Deg;
	/// Of a leg, seen from the side, whose ankle is (outwards, down, ahead) px from the hip (outwards 1.7 at rest, which the thigh alone makes up for): how far the thigh is lifted ahead, and how far the knee is bent.
	static void Bent(float outwards, float down, float ahead, out float lift, out float knee) {
		float d2 = Math.Max(1, down * down + ahead * ahead + outwards * outwards - 1.7f * 1.7f), d = (float)Math.Sqrt(d2);
		lift = (float)Math.Atan2(ahead, down) * Deg + Angle((Thigh * Thigh + d2 - Shin * Shin) / (2 * Thigh * d));
		knee = 180 - Angle((Thigh * Thigh + Shin * Shin - d2) / (2 * Thigh * Shin));
	}

	/// Folds the leg by as much as the hip came nearer to the foot (Plant alone would shorten it). yaw, roll: turn the knee outwards and up. raise: the foot without the weight treads.
	static void Leg(Poser p, string leg, string shin, string foot, float yaw, float roll, float hips, float raise, float outwards, float down, float ahead, float ahead0) {
		Bent(outwards, down - raise, ahead, out float lift, out float knee); Bent(1.7f, 3.9f, ahead0, out float lift0, out float knee0);
		p[leg].Turn(yaw, lift0 - lift - hips, roll); p[shin].Pitch += knee - knee0;
		p.Plant(leg, shin, foot, 0, raise, 0);
	}

	static void Arm(Poser p, string arm, string fore, string hand, string outer, string inner, float a, float shake, float one, float two) {
		float pass = Math.Max(0, 4 * a * (1 - a)); // half way the hooks swing wide and open, past the knees
		p[arm].Turn(0, 60 * a + shake * 1.5f, -24 * a + 20 * pass);
		p[fore].Turn(0, 4 * a, 8 * a);
		p[hand].Turn(10 * a, -108 * a - 22 * pass + shake * 2, 12 * a);
		p[outer].Turn(20 * a, -14 * a + 36 * one); p[inner].Turn(4 * a + 22 * pass, -14 * a - 26 * pass + 36 * two);
	}
}
}
