// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original's 3 4 3 4 at 12 fps: one, two, one, two: straight punches at chin height, left and right by turns, the other fist guarding the beard,
/// shoulders turning fully with the second. The last one, the right, lands at the end of the fourth frame (4 / 12 s). The feet stand.
/// Here: a tiny coil, then left, right, left like a machine, each fist snapping back beside the beard as the other leaves. Before the last right the
/// right shoulder is drawn well back; then hips, trunk, shoulder, arm and fist fire one after the other, the weight going onto the left foot. The fist
/// stands for a moment, sinks back to the guard in a small arc, the body rocks a little too far back and settles. The face stays on the target
/// all the while; beard and sash ends whip after each turn.
sealed class MonkAttack : Motion {
	public MonkAttack() { Length = 0.95f; Hit = 0.333f; Frames = new[] { 3, 4, 3, 4 }; Fps = 12; Calm = 0.15f; }

	static readonly Curve
		// the whole turn of the shoulders; positive: left fist ahead. The hips have their share of it, earlier
		turn = new Curve(0, 0, 0.035f, 9, 0.083f, 26, 0.165f, -36, 0.228f, 27, 0.252f, 34, 0.328f, -51, 0.366f, -51, 0.6f, 7, 0.76f, -2, 0.88f, 0),
		left = new Curve(0, 0, 0.03f, -0.08f, 0.078f, 0.95f, 0.1f, 0.95f, 0.15f, 0, 0.192f, -0.05f, 0.24f, 1, 0.262f, 1, 0.315f, 0, 0.95f, 0),
		right = new Curve(0, 0, 0.11f, -0.08f, 0.16f, 0.9f, 0.18f, 0.9f, 0.222f, 0, 0.258f, -0.1f, 0.333f, 1, 0.37f, 1, 0.56f, 0.02f, 0.64f, -0.07f, 0.84f, 0),
		arc = new Curve(0, 0, 0.37f, 0, 0.46f, 1, 0.62f, 0), // the right's way home
		cock = new Curve(0, 0, 0.2f, 0, 0.255f, 1, 0.328f, 0), // the right drawn back before the last blow
		ahead = new Curve(0, 0, 0.035f, -0.5f, 0.083f, 0.5f, 0.16f, 0.8f, 0.258f, -0.3f, 0.328f, 1.8f, 0.37f, 1.8f, 0.62f, -0.8f, 0.8f, 0.15f, 0.9f, 0),
		sink = new Curve(0, 0, 0.04f, -0.3f, 0.16f, -0.4f, 0.27f, -0.8f, 0.333f, -0.6f, 0.4f, -0.75f, 0.6f, 0.1f, 0.78f, 0),
		bow = new Curve(0, 0, 0.035f, -3, 0.083f, 3, 0.165f, 5, 0.258f, -4, 0.333f, 11, 0.37f, 11, 0.61f, -6, 0.79f, 1.5f, 0.9f, 0),
		sash = new Curve(0, 0, 0.06f, 12, 0.12f, -20, 0.2f, 24, 0.28f, -24, 0.37f, 34, 0.48f, -22, 0.6f, 13, 0.73f, -7, 0.85f, 2, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		p.Solve(); // where the idle has hands and feet: everything here starts from there
		var hr = p.Where("handR"); var hl = p.Where("handL"); var fr = p.Where("footR"); var fl = p.Where("footL");

		float y = turn.At(t), hip = 0.3f * turn.At(t + 0.014f * Math.Min(1, t / 0.05f)), b = bow.At(t), z = ahead.At(t), down = sink.At(t), over = -0.45f * Math.Max(0, z);
		p["hips"].Move(over, down, z); p["hips"].Yaw += hip;
		p["torso"].Turn(0.2f * y, b * 0.6f); p["chest"].Turn(0.8f * y - hip, b * 0.4f, -0.05f * y);
		p["head"].Turn(-y * 0.97f, -b * 0.9f, 0.05f * y); p["head"].Z += 0.2f * z;

		Arm(p, "armL", "foreL", "handL", hl.x + over, hl.y - 0.06f * b, hl.z, -1, left.At(t), 0, 0, -y, z, down, -2, 12);
		Arm(p, "armR", "foreR", "handR", hr.x + over, hr.y - 0.06f * b, hr.z, 1, right.At(t), arc.At(t), cock.At(t), y, z, down, 0.4f, 13.2f);

		float whip = turn.At(t - 0.045f) - y;
		p["beard"].Turn(whip * 0.28f, -Math.Abs(whip) * 0.12f, whip * 0.12f);
		float s = sash.At(t), late = sash.At(t - 0.025f);
		p["sashR"].Turn(0, -Math.Abs(s) * 0.7f, s); p["sashL"].Turn(0, -Math.Abs(late) * 0.5f, late * 0.8f);

		Stand(p, "legR", "shinR", "footR", fr.x, fr.y, fr.z); Stand(p, "legL", "shinL", "footL", fl.x, fl.y, fl.z);
	}

	/// x, y, z: the guard. side: 1 right. k: 0 guard .. 1 straight out. cock: drawn back beside the chest. mid, far: where the punch ends. back: degrees by which this shoulder is turned ahead (then negative) or back.
	static void Arm(Poser p, string arm, string fore, string hand, float x, float y, float z, int side, float k, float arc, float cock, float back, float ahead, float down, float mid, float far) {
		float o = Math.Max(0, k), g = 1 - Math.Min(1, o), pull = Math.Max(0, back) / 50 * g;
		p[fore].Y -= 1.05f * o * o; p[hand].Y -= 1.05f * o * o;
		float gz = z + ahead + Math.Min(0, k) * 6 - 1.7f * pull - 2 * cock, gx = x + side * (0.7f * pull + 0.9f * cock), gy = y + down - 0.9f * cock;
		p.Reach(arm, fore, hand, gx + (mid - gx) * o + side * 1.2f * arc, gy + (9.7f - gy) * o - 1.3f * arc, gz + (far - gz) * o, 0);
	}
	static void Stand(Poser p, string leg, string shin, string foot, float x, float y, float z) {
		var r = p.Rig.Bones[p.Rig.Find(foot)].Rest; p.Plant(leg, shin, foot, x - r.X, y - r.Y, z - r.Z);
	}
}
}
