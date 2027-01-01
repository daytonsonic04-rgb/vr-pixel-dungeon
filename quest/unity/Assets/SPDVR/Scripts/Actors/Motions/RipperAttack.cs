// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The slash. The original (0 9 10 9 at 12 fps, the damage at 0.33 s): sinks, coils back with the claws at its hips, then throws the trunk forwards over the knees
/// while the far claws (armR) sweep up in front of its face; the near ones (armL) stay low at the hip.
/// Here: the knees give and the trunk winds up to its right, the right claws drawn low behind the hip, hooks open (0.16 s). The hips push off, the trunk whips forwards
/// and to the left, and the arm comes after it in a rising arc from low outside to the height of the player's face, where hand and hooks snap shut last (0.33 s).
/// The left arm is thrown down and back against it, the jaw drops, the eyes flare, and the skull looks at the victim all the time. The claws run on up past the face,
/// the trunk sinks after them, then it rocks back a little too far into the coil and settles.
sealed class RipperAttack : Motion {
	public RipperAttack() { Length = 0.85f; Hit = 0.33f; Frames = new[] { 0, 9, 10, 9 }; Fps = 12; }

	static readonly Curve
		sink = new Curve(0, 0, 0.15f, -1.8f, 0.3f, -0.2f, 0.37f, -0.5f, 0.48f, -1.5f, 0.67f, -1.1f, 0.85f, 0),
		ahead = new Curve(0, 0, 0.14f, -2, 0.32f, 0.9f, 0.37f, 0.8f, 0.46f, 0.3f, 0.65f, -1.5f, 0.85f, 0),
		hipYaw = new Curve(0, 0, 0.14f, 9, 0.29f, -9, 0.43f, -11, 0.64f, 3, 0.85f, 0),
		hipBow = new Curve(0, 0, 0.14f, -3, 0.29f, 10, 0.43f, 12, 0.62f, -2, 0.85f, 0),
		bellyBow = new Curve(0, 0, 0.15f, -5, 0.31f, 21, 0.45f, 25, 0.64f, -4, 0.85f, 0),
		bellyYaw = new Curve(0, 0, 0.15f, 12, 0.31f, -9, 0.45f, -12, 0.65f, 4, 0.85f, 0),
		chestBow = new Curve(0, 0, 0.17f, -6, 0.33f, 21, 0.46f, 27, 0.66f, -4, 0.85f, 0),
		chestYaw = new Curve(0, 0, 0.17f, 19, 0.33f, -13, 0.46f, -19, 0.66f, 6, 0.85f, 0),
		// the striking arm: shoulder, elbow, wrist, hooks, each a little later
		armPitch = new Curve(0, 0, 0.17f, 64, 0.25f, -24, 0.335f, -142, 0.37f, -150, 0.47f, -186, 0.67f, 14, 0.85f, 0),
		armRoll = new Curve(0, 0, 0.16f, -36, 0.25f, -40, 0.335f, -4, 0.37f, -5, 0.46f, -18, 0.56f, -20, 0.71f, -6, 0.85f, 0),
		elbow = new Curve(0, 0, 0.17f, -14, 0.26f, 40, 0.335f, 60, 0.37f, 54, 0.47f, 28, 0.68f, -8, 0.85f, 0),
		wrist = new Curve(0, 0, 0.18f, -18, 0.27f, 14, 0.335f, -8, 0.385f, -40, 0.48f, -20, 0.69f, 8, 0.85f, 0),
		hooks = new Curve(0, 0, 0.16f, -34, 0.325f, -34, 0.375f, 14, 0.42f, 22, 0.56f, 8, 0.71f, -10, 0.85f, 0),
		spread = new Curve(0, 0, 0.16f, 16, 0.31f, 18, 0.38f, -4, 0.56f, 0, 0.71f, 6, 0.85f, 0),
		// the balancing one
		leftPitch = new Curve(0, 0, 0.16f, 34, 0.33f, -24, 0.46f, -14, 0.68f, 12, 0.85f, 0),
		leftRoll = new Curve(0, 0, 0.16f, -20, 0.34f, -26, 0.47f, -32, 0.7f, -7, 0.85f, 0),
		leftElbow = new Curve(0, 0, 0.16f, -22, 0.35f, 58, 0.48f, 50, 0.7f, -10, 0.85f, 0),
		leftHooks = new Curve(0, 0, 0.18f, 14, 0.37f, -26, 0.51f, -20, 0.72f, 8, 0.85f, 0),
		// where the skull looks, whatever the back does
		nod = new Curve(0, 0, 0.17f, 3, 0.33f, -5, 0.47f, 5, 0.68f, 2, 0.85f, 0),
		tilt = new Curve(0, 0, 0.18f, 7, 0.34f, -7, 0.48f, -9, 0.7f, 2, 0.85f, 0),
		mouth = new Curve(0, 0, 0.18f, 0, 0.32f, 1, 0.46f, 0.9f, 0.67f, 0, 0.85f, 0),
		neck = new Curve(0, 0, 0.14f, 1.1f, 0.26f, 0, 0.5f, 0, 0.66f, 0.7f, 0.85f, 0), // out of the collar while the shoulders rise round it
		reach = new Curve(0, 0, 0.17f, -0.5f, 0.335f, 1, 0.37f, 0.9f, 0.55f, 0, 0.85f, 0), // the shoulder itself goes along
		flare = new Curve(0, 0, 0.1f, 0, 0.2f, 1, 0.45f, 1, 0.62f, 0, 0.85f, 0),
		heel = new Curve(0, 0, 0.17f, 0, 0.32f, 24, 0.47f, 20, 0.65f, 0, 0.85f, 0);

	public override void Pose(Poser p, float t) {
		float hy = hipYaw.At(t), hb = hipBow.At(t), by = bellyYaw.At(t), bb = bellyBow.At(t), cy = chestYaw.At(t), cb = chestBow.At(t);
		p["hips"].Move(0, sink.At(t), ahead.At(t)); p["hips"].Turn(hy, hb);
		p["belly"].Turn(by, bb); p["chest"].Turn(cy, cb);

		// the skull undoes the turns of the back exactly, so that it stays on the victim
		var m = (Affine.Turn(hy, hb, 0) * Affine.Turn(by, bb, 0) * Affine.Turn(cy, cb, 0)).Inverse() * Affine.Turn(0, nod.At(t), tilt.At(t));
		float open = mouth.At(t);
		Turn(ref p["head"], m);
		p["head"].Move(0, 0.9f * open + neck.At(t), 0.5f * neck.At(t));
		p["jaw"].Turn(0, 24 * open); p["flare"].Show = flare.At(t);

		p["armR"].Turn(0, armPitch.At(t), armRoll.At(t)); p["foreR"].Turn(0, elbow.At(t)); p["handR"].Turn(0, wrist.At(t));
		float r = reach.At(t); p["armR"].Move(0, 0.7f * r, 0.7f * r);
		float w = spread.At(t);
		p["hookR1"].Turn(w, hooks.At(t)); p["hookR2"].Turn(-w, hooks.At(t - 0.012f));
		p["armL"].Turn(0, leftPitch.At(t), leftRoll.At(t)); p["foreL"].Turn(0, leftElbow.At(t));
		float h = leftHooks.At(t); p["hookL1"].Turn(-h * 0.4f, h); p["hookL2"].Turn(h * 0.4f, h);

		float lift = heel.At(t);
		Bend(p, "legR", "shinR", "footR", 0); Bend(p, "legL", "shinL", "footL", lift * 0.056f);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL", 0, lift * 0.056f, 0); p["footL"].Pitch += lift;
	}

	static void Turn(ref Joint j, in Affine m) {
		const float Deg = 57.29578f;
		j.Turn((float)Math.Atan2(m.C, m.I) * Deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * Deg, (float)Math.Atan2(-m.D, m.E) * Deg);
	}

	/// Plant squeezes legs as short as these instead of bending them, and in a deep crouch the foot misses its place. So the knee is bent here; Plant then only keeps the foot level.
	static void Bend(Poser p, string thigh, string shin, string foot, float up) {
		var bones = p.Rig.Bones; var h = p["hips"];
		Affine hips = bones[p.Rig.Find("hips")].Rest, leg = bones[p.Rig.Find(thigh)].FromParent, low = bones[p.Rig.Find(shin)].FromParent, end = bones[p.Rig.Find(foot)].FromParent, goal = bones[p.Rig.Find(foot)].Rest;
		var m = hips * new Affine { A = 1, E = 1, I = 1, X = h.X, Y = h.Y, Z = h.Z } * Affine.Turn(h.Yaw, h.Pitch, h.Roll) * leg;
		float dx = goal.X - m.X, dy = goal.Y + up - m.Y, dz = goal.Z - m.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
		m.X = m.Y = m.Z = 0;
		Affine u = m * low, l = m * end; // where thigh and shin lead when only the hips have moved
		float l1 = (float)Math.Sqrt(u.X * u.X + u.Y * u.Y + u.Z * u.Z), l2 = (float)Math.Sqrt(l.X * l.X + l.Y * l.Y + l.Z * l.Z);
		dx /= d; dy /= d; dz /= d; d = Math.Min(d, l1 + l2 - 0.01f);
		float deep = Math.Max(0, -h.Y), wy = u.Y + 1.6f * deep, wz = u.Z + 1.2f * deep; // the lower the hips, the more the knees go up and ahead, not into the floor
		float k = u.X * dx + wy * dy + wz * dz, px = u.X - k * dx, py = wy - k * dy, pz = wz - k * dz, along = (l1 * l1 - l2 * l2 + d * d) / (2 * d),
			off = (float)Math.Sqrt(Math.Max(0, l1 * l1 - along * along) / Math.Max(1e-4f, px * px + py * py + pz * pz));
		float kx = dx * along + px * off, ky = dy * along + py * off, kz = dz * along + pz * off;
		var first = m.Inverse() * Affine.Between(u.X, u.Y, u.Z, kx, ky, kz) * m;
		Turn(ref p[thigh], first);
		m = m * first; l = m * end;
		Turn(ref p[shin], m.Inverse() * Affine.Between(l.X, l.Y, l.Z, dx * d - kx, dy * d - ky, dz * d - kz) * m);
	}
}
}
