// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: none; it never strikes, its attack frames are those of the idle (16 at 8 fps). What it does is to give birth to a ripper demon. Here: the whole ball
/// clenches and draws back, all lumps swell one after the other from the back to the front, the lips are torn open, and a ripper bursts out claws first, slashes and
/// snaps at the one in front in a gush of slime (Hit), is sucked back while it claws once more with the other arm, the lips close behind it and the ball wobbles
/// until it is still.
/// Hit is free, as the original gives none: short enough to belong to what the game shows.
sealed class SpawnerAttack : Motion {
	public SpawnerAttack() { Length = 1.5f; Hit = 0.4f; Frames = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }; Fps = 8; }

	// the ball: along z, taller or longer, and how it leans
	static readonly Curve ahead = new Curve(0, 0, 0.19f, -1.8f, 0.24f, -1.5f, 0.38f, 2.2f, 0.44f, 2.2f, 0.66f, -0.9f, 0.9f, 0.5f, 1.12f, -0.25f, 1.32f, 0.08f, 1.5f, 0),
		girth = new Curve(0, 1, 0.18f, 0.92f, 0.27f, 1.05f, 0.4f, 0.94f, 0.58f, 1.03f, 0.82f, 0.98f, 0.96f, 1.05f, 1.14f, 0.98f, 1.32f, 1.008f, 1.5f, 1),
		depth = new Curve(0, 1, 0.18f, 0.9f, 0.37f, 1.13f, 0.44f, 1.11f, 0.64f, 0.94f, 0.82f, 1.03f, 0.97f, 0.94f, 1.15f, 1.03f, 1.33f, 0.99f, 1.5f, 1),
		lean = new Curve(0, 0, 0.19f, 8, 0.38f, -9, 0.46f, -7, 0.68f, 4, 0.94f, -3, 1.18f, 1.4f, 1.5f, 0),
		twist = new Curve(0, 0, 0.19f, 7, 0.4f, -6, 0.5f, -7, 0.62f, 8, 0.9f, -3, 1.2f, 1, 1.5f, 0);
	// the opening
	static readonly Curve lip = new Curve(0, 0, 0.1f, 18, 0.2f, 22, 0.27f, -46, 0.33f, -50, 0.44f, -42, 0.6f, -38, 0.72f, -44, 0.9f, 20, 1.02f, -12, 1.2f, 5, 1.38f, 0),
		purse = new Curve(0, 0, 0.18f, 0.7f, 0.27f, 0.3f, 0.6f, 0, 0.9f, 0.8f, 1.06f, -0.1f, 1.3f, 0), throat = new Curve(0, 1, 0.18f, 0.86f, 0.28f, 1.3f, 0.7f, 1.22f, 0.9f, 0.88f, 1.05f, 1.08f, 1.3f, 1),
		press = new Curve(0, 0, 0.17f, -1, 0.27f, 0.4f, 0.6f, 0.2f, 0.9f, -1, 1.04f, 0.3f, 1.25f, 0),
		unbornShow = new Curve(0, 1, 0.1f, 0.9f, 0.16f, 0, 1.02f, 0, 1.22f, 1.1f, 1.38f, 1), unbornZ = new Curve(0, 0, 0.15f, -1.5f, 1.02f, -1.5f, 1.24f, 1, 1.45f, 0);
	// the ripper
	static readonly Curve kidShow = new Curve(0, 0, 0.1f, 0, 0.18f, 1, 0.82f, 1, 0.92f, 0), kidZ = new Curve(0, 0, 0.08f, -3, 0.16f, -3, 0.24f, 0, 0.36f, 8.6f, 0.4f, 9, 0.45f, 8.9f, 0.6f, 6.2f, 0.7f, 3.5f, 0.84f, -2.5f, 0.92f, -4, 1, 0),
		kidPitch = new Curve(0, 0, 0.24f, 0, 0.33f, -13, 0.41f, 5, 0.47f, 4, 0.56f, -8, 0.64f, 4, 0.76f, 0), kidYaw = new Curve(0, 0, 0.26f, 0, 0.34f, 8, 0.42f, -7, 0.52f, -12, 0.63f, 12, 0.76f, 0),
		jaw = new Curve(0, 0, 0.24f, 5, 0.32f, 48, 0.37f, 50, 0.405f, 2, 0.45f, 0, 0.55f, 38, 0.62f, 30, 0.67f, 2, 0.74f, 24, 0.82f, 0),
		armRYaw = new Curve(0, 0, 0.08f, -8, 0.22f, -8, 0.32f, 48, 0.41f, -7, 0.46f, -14, 0.57f, 26, 0.68f, 14, 0.78f, -8, 1, 0), armRPitch = new Curve(0, 0, 0.22f, 0, 0.32f, -42, 0.4f, -6, 0.46f, 12, 0.58f, -12, 0.7f, -14, 0.78f, 0),
		clawR = new Curve(0, 0, 0.24f, 0, 0.33f, 20, 0.42f, -26, 0.5f, -22, 0.6f, 6, 0.78f, 0),
		armLYaw = new Curve(0, 0, 0.08f, 8, 0.21f, 8, 0.31f, -44, 0.4f, 4, 0.44f, 9, 0.53f, -50, 0.63f, 14, 0.68f, 16, 0.78f, 8, 1, 0), armLPitch = new Curve(0, 0, 0.21f, 0, 0.31f, -12, 0.4f, -10, 0.45f, -2, 0.54f, -50, 0.63f, 8, 0.68f, 8, 0.78f, 0),
		clawL = new Curve(0, 0, 0.23f, 0, 0.32f, -18, 0.41f, 20, 0.47f, 15, 0.55f, -22, 0.64f, 28, 0.78f, 0);
	// the slime
	static readonly Curve gushShow = new Curve(0, 0, 0.19f, 0, 0.25f, 0.9f, 0.32f, 0.75f, 0.41f, 0.45f, 0.64f, 0), gushZ = new Curve(0, 0, 0.2f, 0, 0.3f, 7.5f, 0.38f, 11, 0.5f, 12.5f, 0.7f, 13, 0.9f, 0), gushWide = new Curve(0, 1, 0.1f, 0.8f, 0.22f, 0.8f, 0.3f, 1.6f, 0.4f, 2.9f, 0.64f, 5, 0.9f, 1),
		gushFall = new Curve(0, 0, 0.27f, 0, 0.34f, -0.5f, 0.41f, -2, 0.52f, -5, 0.64f, -9, 0.9f, 0);

	static readonly float[] tear = { 0.03f, 0, 0.045f, 0.015f, 0.06f, 0.025f, 0.05f };
	// how far in front a lump or sac sits, -1 behind .. 1 in front
	static readonly float[] lumpAt = { 0.58f, 0.6f, 0.59f, 0.6f, 0.3f, -0.58f, -0.67f, 0.14f, 0.62f, 0.53f }, sacAt = { -0.14f, 0.1f, -0.53f, -1, 0.31f };

	static float Bump(float t, float mid, float half) { float k = (t - mid) / half; if (k <= -1 || k >= 1) return 0; k = 1 - k * k; return k * k; }
	/// Swings on after a push at t = 0, weaker and weaker; still at the end.
	static float Ring(float t, float perSecond, float left) => t <= 0 || left <= 0 ? 0 : (float)(Math.Sin(t * perSecond * 2 * Math.PI) * Math.Exp(-3.2f * t)) * Math.Min(1, left * 3);

	static void Swell(ref Joint j, float t, float front, int i, float big, float turn) {
		float wave = Bump(t, 0.13f + 0.05f * front, 0.11f), late = 0.03f * (i % 3) - 0.04f * front, left = 1.5f - t;
		float ring = Ring(t - 0.42f - late, 2.6f + 0.3f * (i % 4), left), shut = Ring(t - 0.9f - late, 3.1f + 0.2f * (i % 3), left);
		float w = 1 + big * (0.22f * wave + 0.08f * ring + 0.07f * shut), h = 1 + big * (0.42f * wave + 0.16f * ring + 0.14f * shut);
		j.Size(w, w, h); j.Z += 0.3f * wave;
		j.Turn(5 * turn * ring * ((i & 1) == 0 ? 1 : -1), -turn * (6 * ring + 4 * shut));
	}

	public override void Pose(Poser p, float t) {
		float left = Length - t, strain = Bump(t, 0.17f, 0.09f);
		ref var ball = ref p["ball"];
		ball.Z += ahead.At(t); ball.X += 0.25f * strain * Wave.Free(t, 24);
		float g = girth.At(t); ball.Size(g, g, depth.At(t)); ball.Turn(twist.At(t), lean.At(t), 3 * Ring(t - 0.45f, 1.9f, left));

		for (int i = 0; i < lumpAt.Length; i++) Swell(ref p[SpawnerBody.Lump[i]], t, lumpAt[i], i, 1, 1);
		for (int i = 0; i < sacAt.Length; i++) Swell(ref p[SpawnerBody.Sac[i]], t, sacAt[i], i + 1, 0.8f, 0.4f);

		for (int i = 0; i < tear.Length; i++) {
			ref var l = ref p[SpawnerBody.Lip[i]]; float at = t - tear[i] * (t < 0.6f ? 1 : 1.6f);
			l.Pitch += lip.At(at) + 5 * Bump(t, 0.5f, 0.2f) * Wave.Free(t, 9, i * 0.37f); l.Z += purse.At(at); l.Y += press.At(at);
		}
		float wide = throat.At(t); p["gullet"].Size(wide, wide, 1);
		p["unborn"].Show *= unbornShow.At(t); p["unborn"].Z += unbornZ.At(t);

		ref var kid = ref p["kid"]; kid.Show = kidShow.At(t); kid.Z += kidZ.At(t); kid.Turn(kidYaw.At(t), kidPitch.At(t));
		p["kidJaw"].Pitch += jaw.At(t);
		p["kidArmR"].Turn(armRYaw.At(t), armRPitch.At(t)); p["kidClawR"].Turn(clawR.At(t), 0);
		p["kidArmL"].Turn(armLYaw.At(t), armLPitch.At(t)); p["kidClawL"].Turn(clawL.At(t), 0);

		ref var gush = ref p["gush"]; gush.Show = gushShow.At(t); gush.Move(0, gushFall.At(t), gushZ.At(t)); float far = gushWide.At(t); gush.Size(far, far, far);
		gush.Roll += 130 + 50 * t; // the big drops fly below the face

		for (int i = 0; i < SpawnerBody.Hair.Length; i++) {
			float late = 0.02f * (i % 4); ref var h = ref p[SpawnerBody.Hair[i]];
			h.Turn(14 * Ring(t - 0.3f - late, 2.4f + 0.3f * (i % 3), left), 16 * Bump(t, 0.2f + late, 0.18f) - 24 * Ring(t - 0.34f - late, 2.7f + 0.25f * (i % 4), left));
		}
		for (int i = 0; i < SpawnerBody.Drip.Length; i++) {
			ref var d = ref p[SpawnerBody.Drip[i]]; float late = 0.05f * i;
			d.Turn(0, -14 * Bump(t, 0.2f + late, 0.17f) + 26 * Ring(t - 0.3f - late, 1.9f + 0.3f * i, left), 8 * Ring(t - 0.5f - late, 2.3f, left));
			d.Size(1, 1 + 0.5f * Bump(t, 0.55f + late, 0.3f) + 0.25f * Ring(t - 0.8f - late, 2.6f, left), 1);
		}
	}
}
}
