// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// At a neighbour, too close for the long spear: he ducks behind the shield, the spear paw goes back beside the shoulder with the elbow behind him, the
/// spear leans back and then drops to level while it slides back through the fist, gripped short. Hips, chest and arm follow one another into a short
/// hard jab past the rim of the shield, which shoves along; snarling, ears flat, eyes on the target. The feet stay where they are. He tears
/// the spear back, it swings upright, tips a little too far and settles; the tail whips late.
sealed class GnollGuardAttack : Motion {
	public GnollGuardAttack() { Length = 0.85f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// hips: down and back, forwards into the blow
		sink = new Curve(0, 0, 0.11f, -1.1f, 0.18f, -0.7f, 0.245f, -0.15f, 0.31f, -0.25f, 0.5f, 0.15f, 0.66f, -0.15f, 0.85f, 0),
		ahead = new Curve(0, 0, 0.11f, -1.1f, 0.16f, -0.5f, 0.23f, 0.8f, 0.3f, 0.75f, 0.5f, -0.3f, 0.7f, 0.1f, 0.85f, 0),
		hips = new Curve(0, 0, 0.1f, -7, 0.2f, 4, 0.3f, 3, 0.52f, -2, 0.85f, 0),
		// chest
		twist = new Curve(0, 0, 0.12f, -20, 0.17f, -13, 0.245f, 22, 0.29f, 20, 0.5f, -6, 0.68f, 1.5f, 0.85f, 0),
		bow = new Curve(0, 0, 0.11f, 1, 0.17f, 3, 0.25f, 10, 0.3f, 9, 0.5f, -4, 0.68f, 1, 0.85f, 0),
		lean = new Curve(0, 0, 0.11f, -5, 0.25f, 4, 0.5f, -1, 0.85f, 0),
		// the spear arm
		armYaw = new Curve(0, 0, 0.12f, -76, 0.18f, -48, 0.25f, 13, 0.28f, 13, 0.47f, 3, 0.85f, 0),
		armPitch = new Curve(0, 0, 0.12f, -12, 0.18f, -14, 0.25f, -40, 0.28f, -39, 0.47f, 30, 0.66f, -4, 0.85f, 0),
		armRoll = new Curve(0, 0, 0.12f, 36, 0.25f, 31, 0.28f, 31, 0.48f, 12, 0.85f, 0),
		fore = new Curve(0, 0, 0.11f, -56, 0.17f, -46, 0.25f, 8, 0.28f, 8, 0.45f, -44, 0.66f, 3, 0.85f, 0),
		// the spear itself: 0 upright, 90 level
		level = new Curve(0, 0, 0.065f, -20, 0.165f, 80, 0.2f, 88, 0.25f, 84, 0.28f, 84, 0.37f, 76, 0.55f, -11, 0.69f, 4, 0.85f, 0),
		inward = new Curve(0, 0, 0.065f, 0, 0.165f, 6, 0.25f, 20, 0.28f, 20, 0.48f, 0, 0.85f, 0),
		slide = new Curve(0, 0, 0.07f, -0.3f, 0.15f, -4, 0.18f, -4, 0.25f, -1.3f, 0.28f, -1.3f, 0.34f, -1.8f, 0.44f, 0.4f, 0.55f, 0.5f, 0.68f, 0.1f, 0.85f, 0),
		// the shield arm
		guardYaw = new Curve(0, 0, 0.11f, 42, 0.17f, 30, 0.25f, -12, 0.3f, -12, 0.55f, 2, 0.85f, 0),
		guardPitch = new Curve(0, 0, 0.11f, -14, 0.17f, -20, 0.25f, -66, 0.3f, -62, 0.52f, 6, 0.7f, -2, 0.85f, 0),
		guardRoll = new Curve(0, 0, 0.11f, -10, 0.25f, 4, 0.55f, 0, 0.85f, 0),
		guardFore = new Curve(0, 0, 0.11f, -4, 0.17f, 0, 0.25f, 52, 0.3f, 48, 0.54f, -8, 0.85f, 0),
		shieldYaw = new Curve(0, 0, 0.11f, -10, 0.25f, 4, 0.3f, 6, 0.55f, -3, 0.85f, 0),
		shieldPitch = new Curve(0, 0, 0.11f, -8, 0.17f, -6, 0.25f, 11, 0.31f, 8, 0.55f, -4, 0.72f, 1, 0.85f, 0),
		// face and what hangs loose
		nod = new Curve(0, 0, 0.11f, 4, 0.25f, -14, 0.31f, -12, 0.52f, 5, 0.7f, -1, 0.85f, 0),
		jaw = new Curve(0, 0, 0.12f, 8, 0.23f, 30, 0.34f, 27, 0.5f, 5, 0.62f, 0, 0.85f, 0),
		ears = new Curve(0, 0, 0.12f, -28, 0.27f, -44, 0.36f, -38, 0.58f, 8, 0.72f, -3, 0.85f, 0),
		wag = new Curve(0, 0, 0.15f, 16, 0.31f, -34, 0.47f, 26, 0.64f, -10, 0.85f, 0),
		lift = new Curve(0, 0, 0.13f, -8, 0.3f, 24, 0.5f, 6, 0.85f, 0),
		held = new Curve(0, 0, 0.05f, 1, 0.66f, 1, 0.85f, 0);

	public override void Pose(Poser p, float t) {
		ref var body = ref p["body"];
		body.Move(0, sink.At(t), ahead.At(t)); body.Turn(hips.At(t), 0);
		p.Plant("legL", "shinL", "footL"); p.Plant("legR", "shinR", "footR");
		p["torso"].Turn(twist.At(t), bow.At(t), lean.At(t));
		p["head"].Turn(-twist.At(t) - hips.At(t), nod.At(t), -lean.At(t));

		p["armL"].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t)); p["foreL"].Pitch += fore.At(t);
		p["armR"].Turn(guardYaw.At(t), guardPitch.At(t), guardRoll.At(t)); p["foreR"].Pitch += guardFore.At(t);
		float w = held.At(t);
		Aim(p, "handL", inward.At(t), level.At(t), slide.At(t), w);
		Aim(p, "handR", shieldYaw.At(t), shieldPitch.At(t), 0, w);

		p["jaw"].Pitch += jaw.At(t);
		p["earL"].Turn(0, ears.At(t)); p["earR"].Turn(0, ears.At(t - 0.015f) * 0.9f);
		p["tail1"].Turn(wag.At(t), lift.At(t)); p["tail2"].Turn(wag.At(t - 0.05f) * 1.2f, lift.At(t - 0.05f) * 0.8f);
	}

	/// Turns what a hand holds to this direction of the body's space (0, 0: as at rest), whatever chest and arm do now: GnollGuardBody.Hold with their
	/// turns taken out. slide: px along its upright axis. w: how much of it, 0 leaves the joint as it is. After all joints further in.
	static void Aim(Poser p, string hand, float yaw, float pitch, float slide, float w) {
		int i = p.Rig.Find(hand); if (i < 0) return;
		var m = p.Rig.Bones[i].FromParent;
		for (int k = p.Rig.Bones[i].Parent; ; k = p.Rig.Bones[k].Parent) {
			ref var a = ref p.Joints[k]; m = Affine.Turn(a.Yaw, a.Pitch, a.Roll) * m;
			if (k == 0) break;
			m = p.Rig.Bones[k].FromParent * m;
		}
		m.X = m.Y = m.Z = 0; var r = p.Rig.Bones[i].Rest; r.X = r.Y = r.Z = 0;
		var t = m.Inverse() * Affine.Turn(yaw, pitch, 0);
		ref var j = ref p.Joints[i];
		j.Move(t.B * slide * w, t.E * slide * w, t.H * slide * w);
		t *= r;
		const float Deg = (float)(180 / Math.PI);
		j.Yaw += ((float)Math.Atan2(t.C, t.I) * Deg - j.Yaw) * w;
		j.Pitch += ((float)Math.Asin(Math.Max(-1, Math.Min(1, -t.F))) * Deg - j.Pitch) * w;
		j.Roll += ((float)Math.Atan2(-t.D, t.E) * Deg - j.Roll) * w;
	}
}
}
