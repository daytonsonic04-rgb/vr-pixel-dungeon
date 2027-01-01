// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original: fist on the hip, he tosses a coin from his open hand (+x), again and again, once in 0.9 s: the hand goes up by a pixel for 0.5 s, the coin
/// leaves it, rises 5 px, falls back within 0.5 s, and the hand is down for 0.4 s. Nothing else moves.
/// Here: a merchant who has all the time in the world. Four of the original's rounds (3.6 s):
/// 0-0.9 s a small toss out of elbow and wrist, two flips, as high and as long as the original's, his eyes go along; 0.9-1.9 s he weighs the coin with two
/// bobs of the palm, leans on his other leg, looks his customer in the face, blinks, lifts his brows, the moustache twitches; 1.9-3.0 s a high toss from the
/// knees upwards, four flips, his head bows to the coin, follows it up and down, and hand, elbow, shoulder, belly and knees give at the catch; then a
/// pleased nod. He breathes all the time; the fist stays on the hip, the feet on the floor.
/// The coin flies free: its parabola is worked out in the body's space, from where the palm lets go to where the palm will be at the catch.
sealed class ShopkeeperIdle : Motion {
	public ShopkeeperIdle() { Length = 3.6f; Frames = new[] { 1, 1, 1, 1, 1, 0, 0, 0, 0 }; Fps = 10; }

	/// The two flights: when the coin leaves and lands. Fall: px/s2, as the original's (5 px in a quarter of a second).
	const float Up1 = 0.28f, Down1 = 0.78f, Up2 = 2.30f, Down2 = 2.96f, Fall = 160;
	/// Degrees that the palm points to the side.
	const float Aside = 25;

	static readonly Curve
		weight = new Curve(0, 0.3f, 0.95f, 0.3f, 1.5f, -0.5f, 1.95f, -0.5f, 2.4f, 0.3f, 3.6f, 0.3f),
		sink = new Curve(0, 0, 0.14f, -0.15f, 0.3f, 0.05f, 0.78f, 0, 0.92f, -0.2f, 1.15f, 0, 1.9f, 0, 2.16f, -0.55f, 2.33f, 0.1f, 2.92f, 0, 3.08f, -0.5f, 3.36f, 0, 3.6f, 0),
		bow = new Curve(0, 0, 0.16f, 2, 0.34f, -2, 0.76f, -0.5f, 0.94f, 1.8f, 1.2f, 0, 1.5f, -1.5f, 1.9f, 0, 2.17f, 6, 2.38f, -5, 2.7f, -4, 2.94f, -1, 3.12f, 4.5f, 3.4f, -0.5f, 3.6f, 0),
		twist = new Curve(0, 0, 0.17f, 2, 0.34f, -3, 0.7f, -1, 0.95f, 1, 1.2f, 0, 1.55f, -3, 1.9f, -1, 2.18f, 6, 2.38f, -6, 2.9f, -3, 3.12f, 2, 3.45f, 0, 3.6f, 0),
		shoulder = new Curve(0, 0, 0.17f, 9, 0.32f, -22, 0.52f, -14, 0.7f, -18, 0.93f, 5, 1.15f, 0, 1.9f, 0, 2.2f, 18, 2.35f, -36, 2.62f, -20, 2.86f, -26, 3.11f, 9, 3.4f, 0, 3.6f, 0),
		elbow = new Curve(0, 0, 0.19f, 18, 0.34f, -44, 0.54f, -22, 0.7f, -28, 0.9f, 17, 1.08f, -4, 1.22f, 0, 1.33f, 15, 1.46f, -14, 1.6f, 13, 1.73f, -8, 1.86f, 0, 1.96f, 0,
			2.22f, 26, 2.365f, -60, 2.62f, -28, 2.86f, -38, 3.09f, 24, 3.3f, -5, 3.48f, 0, 3.6f, 0),
		wrist = new Curve(0, 0, 0.2f, 9, 0.35f, -20, 0.55f, 0, 0.75f, -4, 0.88f, 9, 1.1f, 0, 1.95f, 0, 2.23f, 12, 2.38f, -28, 2.65f, 0, 2.92f, -6, 3.07f, 12, 3.3f, -2, 3.6f, 0),
		fingers = new Curve(0, -8, 0.18f, -42, 0.31f, 14, 0.74f, 10, 0.87f, -42, 1.15f, -12, 1.85f, -10, 2.18f, -48, 2.33f, 18, 2.9f, 12, 3.04f, -48, 3.35f, -10, 3.6f, -8),
		thumb = new Curve(0, 8, 0.19f, 42, 0.3f, -22, 0.55f, -6, 0.76f, -8, 0.88f, 36, 1.2f, 10, 1.9f, 10, 2.2f, 46, 2.32f, -28, 2.6f, -8, 2.93f, -8, 3.05f, 42, 3.4f, 8, 3.6f, 8),
		// head, eyes and face
		look = new Curve(0, 5, 0.2f, 13, 0.75f, 14, 1.0f, 10, 1.35f, -6, 1.8f, -6, 2.12f, 14, 2.95f, 17, 3.15f, 12, 3.4f, 4, 3.6f, 5),
		nod = new Curve(0, 2, 0.17f, 6, 0.52f, -3, 0.84f, 6, 1.1f, 3, 1.4f, -2, 1.85f, -1, 2.16f, 12, 2.36f, 0, 2.66f, -5, 2.84f, -3, 3.06f, 9, 3.2f, -1, 3.34f, 8, 3.5f, 1, 3.6f, 2),
		tilt = new Curve(0, 0, 1.0f, 0, 1.45f, 6, 1.85f, 5, 2.2f, -2, 2.65f, -4, 3.1f, 1, 3.6f, 0),
		gaze = new Curve(0, -0.1f, 0.16f, -0.2f, 0.5f, 0.35f, 0.82f, -0.2f, 1.2f, 0, 1.9f, 0, 2.12f, -0.25f, 2.6f, 0.45f, 2.98f, -0.2f, 3.3f, 0, 3.6f, -0.1f),
		brows = new Curve(0, 0, 0.2f, -0.1f, 0.5f, 0.6f, 0.9f, 0, 1.3f, 0, 1.5f, 0.85f, 1.8f, 0.7f, 2.14f, -0.2f, 2.58f, 0.95f, 2.9f, 0.5f, 3.1f, -0.15f, 3.25f, 0.5f, 3.45f, 0, 3.6f, 0),
		lids = new Curve(0, 1, 1.22f, 1, 1.29f, 0.15f, 1.33f, 0.15f, 1.42f, 1, 2.96f, 1, 3.0f, 0.3f, 3.1f, 1, 3.24f, 1, 3.34f, 0.5f, 3.5f, 1, 3.6f, 1),
		whiskers = new Curve(0, 0, 1.5f, 0, 1.58f, 9, 1.66f, -7, 1.74f, 6, 1.84f, 0, 3.6f, 0),
		smile = new Curve(0, 0, 0.4f, 0, 0.9f, 0.1f, 1.45f, 0.1f, 1.6f, 0.3f, 1.9f, 0, 2.95f, 0, 3.2f, 0.35f, 3.42f, 0.25f, 3.6f, 0),
		shake = new Curve(0, 0, 0.8f, 0, 0.95f, -0.1f, 1.1f, 0.05f, 1.25f, 0, 2.98f, 0, 3.13f, -0.2f, 3.27f, 0.12f, 3.4f, 0, 3.6f, 0);

	/// 0 breathed out, 1 in; twice in a loop. late: seconds.
	float Breath(float t, float late = 0) => 0.5f + 0.5f * Wave.Of(t - late, Length, 2, 0.1f);

	// The joints from the floor to the wrist, apart from the pose because the coin needs them at other moments too.
	static Joint Hips(float t) { float w = weight.At(t); return new Joint { X = w, Y = sink.At(t), Yaw = twist.At(t) * 0.8f, Pitch = bow.At(t) * 0.6f, Roll = w * -5 }; }
	Joint Torso(float t) => new Joint { Y = Breath(t) * 0.3f, Yaw = twist.At(t - 0.03f) * 0.7f, Pitch = bow.At(t - 0.03f) * 0.7f - Breath(t) * 1.2f, Roll = weight.At(t - 0.06f) * 6.5f };
	Joint ArmR(float t) => new Joint { Y = Breath(t, 0.05f) * 0.25f, Pitch = shoulder.At(t) };
	/// He holds the hand out to the side, as in the original, so that the coin flies beside his face and not before it.
	static Joint ForeR(float t) => new Joint { Yaw = 50, Pitch = elbow.At(t) };

	static Affine Step(in Affine m, in Bone b, in Joint j) => m * b.FromParent * new Affine { A = 1, E = 1, I = 1, X = j.X, Y = j.Y, Z = j.Z } * Affine.Turn(j.Yaw, j.Pitch, j.Roll);
	static void Add(ref Joint to, in Joint j) { to.Move(j.X, j.Y, j.Z); to.Turn(j.Yaw, j.Pitch, j.Roll); }

	Affine Forearm(Rig r, float t) =>
		Step(Step(Step(Step(Affine.One, r.Bones[r.Find("hips")], Hips(t)), r.Bones[r.Find("torso")], Torso(t)), r.Bones[r.Find("armR")], ArmR(t)), r.Bones[r.Find("foreR")], ForeR(t));
	/// Where the coin lies on the palm at t, in the body's space: the hand is level but for the turn of the wrist.
	Affine Palm(Rig r, float t) {
		var m = Forearm(r, t) * r.Bones[r.Find("handR")].FromParent; var h = Affine.Turn(Aside, wrist.At(t), 0); h.X = m.X; h.Y = m.Y; h.Z = m.Z;
		return h * r.Bones[r.Find("coin")].FromParent;
	}

	public override void Pose(Poser p, float t) {
		const float deg = 57.29578f;
		var rig = p.Rig; float breath = Breath(t), lateBreath = Breath(t, 0.14f);

		// ---- trunk and legs
		Add(ref p["hips"], Hips(t)); Add(ref p["torso"], Torso(t));
		float fat = 1.016f + breath * 0.024f; p["belly"].Size(fat, 1 + shake.At(t) * 0.06f, fat); p["belly"].Move(0, shake.At(t), 0);
		p["legR"].Move(-0.15f, -0.5f, 0.15f); p["legL"].Move(0.15f, -0.5f, 0.15f); // the thighs a little deeper, or they show through the waistcoat when he leans
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// ---- the arm that tosses; the hand undoes all turns above it, so that the palm stays level
		Add(ref p["armR"], ArmR(t)); Add(ref p["foreR"], ForeR(t));
		var q = Forearm(rig, t); q.X = q.Y = q.Z = 0; q = q.Inverse() * Affine.Turn(Aside, wrist.At(t), 0);
		p["handR"].Turn((float)Math.Atan2(q.C, q.I) * deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -q.F))) * deg, (float)Math.Atan2(-q.D, q.E) * deg);
		p["fingersR"].Turn(0, fingers.At(t)); p["thumbR"].Turn(0, 0, thumb.At(t));

		// ---- the coin
		ref var coin = ref p["coin"]; coin.Show = 1;
		bool first = t > Up1 && t < Down1;
		if (first || t > Up2 && t < Down2) {
			float from = first ? Up1 : Up2, to = first ? Down1 : Down2, s = t - from, k = s / (to - from);
			Affine a = Palm(rig, from), b = Palm(rig, to), now = Palm(rig, t);
			var back = now.Inverse();
			float x = a.X + (b.X - a.X) * k, y = a.Y + (b.Y - a.Y) * k + 0.5f * Fall * s * (to - t), z = a.Z + (b.Z - a.Z) * k;
			coin.Move(back.A * x + back.B * y + back.C * z + back.X, back.D * x + back.E * y + back.F * z + back.Y, back.G * x + back.H * y + back.I * z + back.Z);
			float w0 = wrist.At(from), w1 = wrist.At(to);
			coin.Turn(0, w0 + (w1 - w0 - (first ? 2 : 4) * 360) * k - wrist.At(t));
		}

		// ---- the fist stays where it is on the hip, the elbow swings with the breath
		p["armL"].Move(0, Breath(t, 0.1f) * 0.25f, 0); p["armL"].Turn(lateBreath * 7 - twist.At(t - 0.08f) * 1.2f, 0, lateBreath * -5);
		ref var hip = ref rig.Bones[rig.Find("hips")]; ref var fist = ref rig.Bones[rig.Find("handL")];
		var on = Step(Affine.One, hip, Hips(t)) * hip.Undo * fist.Rest;
		p.Reach("armL", "foreL", "handL", on.X, on.Y, on.Z);

		// ---- head and face; the head undoes part of the lean of the body
		p["head"].Turn(look.At(t) - twist.At(t), nod.At(t) - bow.At(t) * 0.6f, tilt.At(t) - weight.At(t - 0.1f) * 2);
		p["head"].Move(0, (lateBreath - breath) * 0.3f, 0);
		float g = gaze.At(t), side = Math.Max(0, look.At(t)) * 0.014f, away = Math.Min(0, look.At(t)) * 0.05f, lid = lids.At(t), // turned away from the coin, the far eye would stand out from the cheek
			 brow = brows.At(t) * 0.75f, brow2 = brows.At(t - 0.04f) * 0.65f;
		p["eyeR"].Move(side, g, away); p["eyeL"].Move(side, g, away); p["eyeR"].Size(1, lid, 1); p["eyeL"].Size(1, lid, 1);
		p["browR"].Move(0, brow, brow * -1.1f + away); p["browL"].Move(0, brow2, brow2 * -1.1f + away); // along the round forehead
		 p["browR"].Turn(0, 0, brow * 6); p["browL"].Turn(0, 0, brow * -6);
		p["moustache"].Move(0, smile.At(t), 0); p["moustache"].Turn(0, 0, whiskers.At(t)); p["moustache"].Size(1 + smile.At(t) * 0.25f, 1, 1);
	}
}
}
