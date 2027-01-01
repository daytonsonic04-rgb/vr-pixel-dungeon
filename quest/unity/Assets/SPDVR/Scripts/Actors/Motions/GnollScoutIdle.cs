// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// A hungry, nervous scavenger on watch (original: the head a pixel up at 1.5-2 s and 3-4 s, all else still). 4 s:
/// 0-1.3 s hunched, head low, a glance to one side after a blink, the weight sinks onto one foot, the claws knead, left and right by turns;
/// 1.5-2 s something in the air: it ducks a little, then the snout snaps up, the nose twitches, one ear pricks after the other;
/// 2-2.9 s nothing: it sinks back and shifts to the other foot; 3-3.8 s there it is again: the long sniff, higher, to the other side,
/// jaw open, eyes closed for a moment, chest filling in small gulps; then the head drops into the hunch again.
/// It breathes twice; arms, tail and mane come late, the locks one after the other from brow to back.
sealed class GnollScoutIdle : Motion {
	public GnollScoutIdle() { Length = L; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }
	const float L = 4;

	/// Times within 0..4, ascending; runs on smoothly from the end into the beginning.
	static Curve Loop(params float[] k) {
		int n = k.Length; var a = new float[n + 8];
		for (int i = 0; i < 4; i++) { a[i] = k[n - 4 + i] - (i % 2 == 0 ? L : 0); a[n + 4 + i] = k[i] + (i % 2 == 0 ? L : 0); }
		System.Array.Copy(k, 0, a, 4, n);
		return new Curve(a);
	}
	/// late: seconds behind the rest.
	static float At(Curve c, float t, float late = 0) { t -= late; return c.At(t < 0 ? t + L : t >= L ? t - L : t); }

	static readonly Curve
		headPitch = Loop(0.3f, 10, 0.8f, 7, 1.32f, 13, 1.6f, -17, 1.78f, -13, 2, -15, 2.45f, 8, 2.82f, 13, 3.12f, -24, 3.32f, -19, 3.66f, -22),
		headTurn = Loop(0.2f, 0, 0.5f, 24, 0.95f, 21, 1.3f, 5, 1.65f, -9, 2.1f, -5, 2.7f, 3, 3.15f, -27, 3.4f, -20, 3.7f, -25),
		headTilt = Loop(0.15f, 0, 0.55f, 8, 1, 6, 1.4f, 0, 1.7f, 5, 2.1f, 3, 2.6f, -3, 3.2f, 7, 3.7f, 4),
		// 1: stands up to smell, -1: ducked
		rise = Loop(0.35f, -0.7f, 0.9f, -0.5f, 1.3f, -1, 1.65f, 0.8f, 2, 0.65f, 2.5f, -0.6f, 2.8f, -1, 3.18f, 1.15f, 3.7f, 1),
		// the weight: 1 on the foot at +x
		weight = Loop(0.25f, 0.2f, 0.75f, 1, 1.9f, 0.85f, 2.6f, -1, 3.5f, -0.9f),
		// small gulps of air
		gulp = Loop(1.55f, 0, 1.62f, 1, 1.7f, 0.1f, 1.78f, 1, 1.87f, 0.1f, 1.94f, 0.8f, 2.05f, 0,
			3.08f, 0, 3.15f, 1, 3.23f, 0.1f, 3.3f, 1, 3.38f, 0.1f, 3.45f, 1, 3.53f, 0.1f, 3.6f, 0.9f, 3.72f, 0),
		jaw = Loop(0.3f, 0, 1.3f, 0, 1.65f, 5, 2, 4, 2.4f, 0, 2.9f, 0, 3.25f, 14, 3.65f, 12, 3.9f, 1),
		blink = Loop(0.3f, 0, 0.37f, 1, 0.43f, 1, 0.52f, 0, 3.36f, 0, 3.44f, 1, 3.62f, 1, 3.72f, 0),
		earR = Loop(0.3f, -0.6f, 1.45f, -0.7f, 1.6f, 1.2f, 2.05f, 0.9f, 2.4f, -0.5f, 2.55f, -0.6f, 2.62f, 0.5f, 2.72f, -0.6f, 3.05f, -0.6f, 3.2f, 1.2f, 3.75f, 1),
		earL = Loop(0.3f, -0.5f, 0.66f, -0.5f, 0.73f, 0.7f, 0.82f, -0.5f, 0.9f, 0.5f, 1, -0.6f, 1.6f, -0.6f, 1.76f, 1.2f, 2.1f, 0.9f, 2.5f, -0.6f, 3.16f, -0.6f, 3.33f, 1.2f, 3.8f, 0.9f),
		clawsR = Loop(0.1f, 0, 0.55f, 38, 0.8f, 34, 1.25f, -6, 1.9f, 0, 2.3f, 22, 2.8f, 0, 3.2f, -14, 3.7f, -8),
		clawsL = Loop(0.3f, 0, 0.75f, 6, 1.2f, 38, 1.5f, 33, 1.72f, -12, 2.2f, 0, 2.7f, 34, 3.1f, 30, 3.35f, -14, 3.8f, 0),
		tail = Loop(0.5f, 6, 0.95f, -30, 1.2f, 22, 1.45f, -12, 1.7f, 4, 2.3f, 0, 2.75f, 32, 3, -24, 3.25f, 14, 3.5f, -5),
		bristle = Loop(0.1f, -4, 0.4f, 0, 1.45f, 0, 1.64f, 26, 1.82f, 8, 2.1f, 13, 2.5f, -7, 2.9f, 0, 3.15f, 34, 3.35f, 12, 3.7f, 17);

	static readonly string[] mane = { "mane1", "mane2", "mane3", "mane4", "mane5", "mane6" };

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, L, 2, -0.2f), late = Wave.Of(t, L, 2, -0.29f);
		float w = At(weight, t), up = At(rise, t), upLate = At(rise, t, 0.1f), wLate = At(weight, t, 0.14f), air = At(gulp, t);

		// hips over one foot, the free side hangs; the torso stays over the foot
		p["body"].Move(w * 1, -0.3f + up * 0.25f, 0);
		p["body"].Turn(w * 3, 0, -w * 4);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		p["torso"].Move(0, breath * 0.38f, 0);
		float bow = 1.5f - upLate * 4 - breath * 1.2f;
		p["torso"].Turn(-wLate * 4, bow, wLate * 6.5f);
		p["chest"].Size(1 + breath * 0.035f + air * 0.015f, 1 + breath * 0.02f, 1 + breath * 0.055f + air * 0.03f);

		ref var head = ref p["head"];
		head.Move(0, 0.1f + up * 0.45f, up < 0 ? -up * 0.3f : 0);
		head.Turn(At(headTurn, t), At(headPitch, t) - air * 2.5f - bow * 0.5f, At(headTilt, t) - wLate * 2);
		p["jaw"].Pitch += At(jaw, t) + late * 1.5f + 1.5f - air * 3;
		p["nose"].Move(0, air * 0.45f, 0); p["nose"].Turn(0, -air * 14);
		// Show makes a part smaller all round; lids only come down
		float shut = At(blink, t), wide = 1 / System.Math.Max(0.1f, shut);
		p["lids"].Show = shut; p["lids"].Size(wide, 1, wide);
		Ear(ref p["earR"], 1, At(earR, t)); Ear(ref p["earL"], -1, At(earL, t));

		// the arms hang: they stay behind when the torso moves, and the shoulders rise with the breath
		float swing = At(rise, t, 0.2f);
		Arm(p, "armR", "foreR", "handR", 1, swing, At(weight, t, 0.26f), late, bow);
		Arm(p, "armL", "foreL", "handL", -1, At(rise, t, 0.27f), At(weight, t, 0.2f), Wave.Of(t, L, 2, -0.34f), bow);
		p["clawsR"].Pitch += At(clawsR, t); p["clawsL"].Pitch += At(clawsL, t);

		p["tail1"].Turn(At(tail, t), 5 - upLate * 8); p["tail2"].Turn(At(tail, t, 0.1f) * 1.2f, -At(rise, t, 0.22f) * 10);
		for (int i = 0; i < 6; i++) p[mane[i]].Turn(-wLate * 3, At(bristle, t, i * 0.055f));
	}

	/// prick: 1 upright and turned forwards, -1 laid back.
	static void Ear(ref Joint e, int side, float prick) {
		e.Turn(side * (prick < 0 ? -prick * 18 : 0), prick < 0 ? prick * 26 : prick * 6, -side * prick * 11);
		e.Size(1, 1 + prick * 0.1f, 1);
	}
	static void Arm(Poser p, string arm, string fore, string hand, int side, float swing, float weight, float breath, float bow) {
		p[arm].Move(0, breath * 0.25f, 0);
		p[arm].Turn(0, -bow * 0.6f - swing * 5 - breath * 2, -side * (breath * 2.5f + 2) - weight * 5);
		p[fore].Turn(0, -swing * swing * 9 - breath * 2.5f - 2); // drawn in when it ducks, lifted when it smells
		p[hand].Turn(0, swing * 6, -weight * 4);
	}
}
}
