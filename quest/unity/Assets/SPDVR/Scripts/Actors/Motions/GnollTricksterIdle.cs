// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A sly thrower that cannot keep still (original: the head a pixel up at 1.5-2 s and 3-4 s, all else still). 4 s, a light bounce in the knees each second:
/// 0-1.4 s head low, the shoulder with the dart pushed forwards, it plays with the dart: rolls it between the fingers and wags the tip up and down;
/// 1.5-2 s it freezes, bounce and dart too: the head pops up on a stretched neck and peers at the player, the shoulders turn away under it, one ear pricks after the other;
/// 2-3 s it ducks again and weighs the dart twice in the paw, knees giving and pushing, the second time higher, the eyes on the mark, as if measuring the throw;
/// 3-3.9 s the head comes up again, chin high, shoulders askew: one blink, the jaw drops, and the shoulders shake in a silent giggle.
/// The dart stays in the paw and points up and outwards, whatever the arm does. Pouch, tail, mane and the free arm come late.
sealed class GnollTricksterIdle : Motion {
	public GnollTricksterIdle() { Length = L; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }
	const float L = 4;

	/// Times within 0..4, ascending; runs on smoothly from the end into the beginning.
	static Curve Loop(params float[] k) {
		int n = k.Length; var a = new float[n + 8];
		for (int i = 0; i < 4; i++) { a[i] = k[n - 4 + i] - (i % 2 == 0 ? L : 0); a[n + 4 + i] = k[i] + (i % 2 == 0 ? L : 0); }
		Array.Copy(k, 0, a, 4, n);
		return new Curve(a);
	}
	/// late: seconds behind the rest.
	static float At(Curve c, float t, float late = 0) { t -= late; return c.At(t < 0 ? t + L : t >= L ? t - L : t); }

	static readonly Curve
		// hips, px: down, up, down, up..., still while it peers
		bounce = Loop(0.02f, -0.75f, 0.3f, 0.1f, 0.62f, -0.7f, 0.95f, 0.1f, 1.38f, -0.95f, 1.6f, 0.15f, 2, 0.1f, 2.2f, -0.75f, 2.42f, 0.05f, 2.64f, -0.85f, 2.88f, 0.1f, 3.02f, -0.3f, 3.2f, 0.15f, 3.6f, 0),
		// 1: over the foot at +x
		weight = Loop(0.5f, -0.9f, 1.35f, -0.7f, 1.7f, 0.9f, 2.1f, 0.8f, 2.7f, -0.5f, 3.3f, 0.5f),
		lift = Loop(0.35f, 0, 1.05f, 0.05f, 1.4f, -0.4f, 1.6f, 1.15f, 1.72f, 0.95f, 2, 1, 2.24f, 0.1f, 2.44f, 0.35f, 2.66f, -0.2f, 2.84f, 0.3f, 2.94f, 0.25f, 3.14f, 1.2f, 3.25f, 1, 3.75f, 1),
		// px forwards: the neck stretched to see better, drawn in to laugh
		crane = Loop(0.3f, 0, 1.42f, -0.3f, 1.66f, 1.2f, 2, 1.1f, 2.3f, 0, 3.15f, -0.2f, 3.7f, -0.2f),
		// the face stays with the player: of turn and tilt Poser.FaceAhead leaves only a hint
		turn = Loop(0.25f, -14, 0.8f, -9, 1.35f, -13, 1.62f, 30, 1.95f, 27, 2.32f, 4, 2.8f, 13, 3.12f, 10, 3.7f, 7),
		// of the shoulders under the steady face; positive: the one with the dart comes forwards
		twist = Loop(0.3f, 9, 0.85f, 5, 1.35f, 10, 1.64f, -13, 2, -11, 2.34f, -3, 2.58f, 4, 2.84f, -2, 3.14f, -8, 3.7f, -6),
		tilt = Loop(0.3f, -8, 0.85f, -5, 1.3f, -8, 1.65f, 4, 2, 3, 2.35f, -4, 2.58f, -6, 2.8f, 2, 3.15f, 14, 3.72f, 12),
		// the dart: degrees of its tip, up is positive, and how far it is rolled
		wag = Loop(0.08f, 12, 0.28f, -14, 0.5f, 15, 0.72f, -12, 0.92f, 16, 1.14f, -10, 1.42f, 4, 2.05f, 4, 2.2f, -4, 2.34f, -9, 2.48f, 8, 2.72f, -12, 2.9f, 10, 3.1f, 0, 3.7f, 0),
		spin = Loop(0.1f, -120, 0.55f, 120, 0.72f, 100, 1.2f, -115, 1.45f, 0, 3.8f, 0),
		// 1: the paw is as high as it gets
		heft = Loop(0.3f, 0.1f, 1.2f, 0.05f, 1.5f, 0.1f, 2, 0.1f, 2.2f, -0.35f, 2.4f, 0.8f, 2.62f, -0.5f, 2.84f, 1.15f, 3.06f, 0.05f, 3.6f, 0.1f),
		jaw = Loop(0.2f, 2, 1.4f, 0, 1.65f, 5, 2, 3, 2.4f, 0, 3, 0, 3.28f, 19, 3.68f, 17, 3.88f, 1),
		giggle = Loop(3.2f, 0, 3.28f, 1, 3.36f, -0.3f, 3.44f, 1, 3.52f, -0.3f, 3.6f, 0.8f, 3.7f, 0),
		blink = Loop(3.02f, 0, 3.09f, 1, 3.15f, 1, 3.23f, 0),
		earR = Loop(0.3f, -0.4f, 1.42f, -0.6f, 1.58f, 1.2f, 2, 1, 2.35f, -0.4f, 3.1f, -0.5f, 3.3f, 0.6f, 3.7f, 0.4f),
		earL = Loop(0.3f, 0.5f, 0.6f, 0.4f, 0.68f, -0.7f, 0.78f, 0.5f, 1.52f, -0.2f, 1.72f, 1.2f, 2.1f, 0.8f, 2.6f, 0.4f, 3, 0.3f, 3.2f, -0.9f, 3.75f, -0.7f),
		tail = Loop(0.4f, 12, 0.8f, -14, 1.35f, 8, 1.55f, -30, 1.75f, 24, 1.95f, -6, 2.4f, 14, 2.9f, -14, 3.15f, 32, 3.35f, -24, 3.55f, 22, 3.75f, -12);
	static readonly string[] mane = { "mane1", "mane2", "mane3", "mane4", "mane5", "mane6" };

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, L, 2, -0.2f), w = At(weight, t), w2 = At(weight, t, 0.1f), w3 = At(weight, t, 0.24f);
		float hop = At(bounce, t), hop2 = At(bounce, t, 0.07f), hop3 = At(bounce, t, 0.16f);
		float up = At(lift, t), up2 = At(lift, t, 0.1f), g = At(giggle, t), g2 = At(giggle, t, 0.03f);

		p["body"].Move(w * 0.7f, hop, 0);
		p["body"].Turn(0, 0, -w * 2);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		float yaw = At(twist, t, 0.04f), bow = -up2 * 4 - hop2 * 4 - breath * 1.5f - g * 2.5f, roll = w2 * 7;
		p["torso"].Turn(yaw, bow, roll);
		p["torso"].Move(0, breath * 0.25f, 0);
		p["chest"].Size(1 + breath * 0.035f, 1 + breath * 0.02f + g * 0.02f, 1 + breath * 0.05f + g * 0.03f);

		ref var head = ref p["head"];
		head.Move(At(heft, t) * 0.5f, up * 0.75f + (hop - hop3) * -0.3f + g2 * 0.4f, Math.Max(0, up) * 0.4f + At(crane, t));
		head.Turn(At(turn, t) - yaw, 5 - up * 19 - bow * 0.6f - g2 * 4, At(tilt, t) - roll * 0.6f);
		p["jaw"].Turn(0, At(jaw, t) + g * 5);
		p["nose"].Move(0, (At(lift, t) - At(lift, t, 0.06f)) * 0.3f, 0);
		float shut = At(blink, t), wide = 1 / Math.Max(0.1f, shut); // Show makes them smaller all round; lids only come down
		p["lids"].Show = shut; p["lids"].Size(wide, 1, wide);
		Ear(ref p["earR"], 1, At(earR, t), (hop - hop3) * 8); Ear(ref p["earL"], -1, At(earL, t), (hop - hop2) * 10);

		// the paw with the dart
		float h = At(heft, t);
		p["armL"].Move(0, breath * 0.2f + g * 0.8f, 0);
		p["armL"].Turn(0, -12 - h * 6 - bow * 0.6f, 24 + h * 24 - roll);
		p["foreL"].Turn(0, 2 - h * 26 - (hop - hop2) * 10);
		p["handL"].Turn(0, At(wag, t) * -0.5f - (h - At(heft, t, 0.06f)) * 20);
		p["dart"].Move(0, At(spin, t) * 0.002f, 0);
		HoldDart(p, At(spin, t), -At(wag, t), -3);

		// the free arm hangs and swings on
		p["armR"].Move(0, breath * 0.25f + g2 * 0.85f, 0);
		p["armR"].Turn(0, hop3 * 9 - up2 * 5 - bow * 0.5f + 3, -5 - breath * 2 - w3 * 5);
		p["foreR"].Turn(0, At(bounce, t, 0.1f) * 20 - 8 - g * 7);
		p["handR"].Turn(0, (hop - hop3) * 10);
		p["clawsR"].Turn(0, 16 - up * 26 + Wave.Of(t, L, 4, 0.3f) * 8);

		p["pouch"].Turn((w - w3) * 6, -Math.Abs(hop - hop3) * 16 - 2, (w - w3) * 14 + (hop3 - hop) * 9);
		p["tail1"].Turn(At(tail, t), 6 - hop3 * 10 - up2 * 6); p["tail2"].Turn(At(tail, t, 0.09f) * 1.2f, At(bounce, t, 0.24f) * -14);
		for (int i = 0; i < 6; i++) p[mane[i]].Turn(0, (At(lift, t, 0.03f + i * 0.04f) - At(lift, t, 0.16f + i * 0.04f)) * 16 + up2 * 6);
	}

	/// prick: 1 upright and turned forwards, -1 laid back.
	static void Ear(ref Joint e, int side, float prick, float late) {
		e.Turn(side * (prick < 0 ? -prick * 18 : 0), (prick < 0 ? prick * 26 : prick * 6) + late, -side * prick * 11);
		e.Size(1, 1 + prick * 0.1f, 1);
	}

	/// Turns the dart so that it points where it does at rest, tipped by pitch and roll, whatever body and arm do; spin: round its own shaft.
	/// Call it when these are posed.
	static void HoldDart(Poser p, float spin, float pitch, float roll) {
		int i = p.Rig.Find("dart"); if (i < 0) return;
		ref var b = ref p.Rig.Bones[i]; ref var j = ref p.Joints[i];
		var m = (World(p, b.Parent) * b.FromParent).Inverse() * b.Rest * Affine.Turn(0, pitch, roll) * Affine.Turn(spin, 0, 0);
		const float deg = (float)(180 / Math.PI);
		j.Yaw = (float)Math.Atan2(m.C, m.I) * deg; j.Pitch = (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * deg; j.Roll = (float)Math.Atan2(-m.D, m.E) * deg;
	}
	static Affine World(Poser p, int i) {
		ref var b = ref p.Rig.Bones[i]; ref var j = ref p.Joints[i];
		var m = new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z } * Affine.Turn(j.Yaw, j.Pitch, j.Roll);
		return i == 0 ? m : World(p, b.Parent) * b.FromParent * m;
	}
}
}
