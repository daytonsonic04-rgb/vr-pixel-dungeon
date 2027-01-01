// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 16 frames at 8 fps, 2 s: the dark opening wanders once round the middle of the ball, a pixel or two off it, smaller and larger; the flesh
/// shimmers and the hairs at the rim come and go. Here a floating heart of flesh, two turns of that in 4 s: a strong beat, a weaker one right after it, a rest;
/// then again, a little differently. Every beat starts in the throat, which widens while the lips gape one after the other, and runs as a swelling over the
/// lumps in front, the sacs at the sides and last the back. The opening goes round all the while, and the lips purse on the side it goes to. The ball rises,
/// sinks and leans slowly; hairs and hanging slime come late, a drip grows long and springs back. Once in the loop, in the second rest, the unborn one pushes
/// forwards out of the throat, the lips bulge, close over it and press it back in, and the sac on its +x side jerks twice as if something kicked in it.
/// The slow floating by 1/3 px comes from the game's own position: what is added here goes only through "ball".
sealed class SpawnerIdle : Motion {
	public SpawnerIdle() { Length = 4; Frames = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }; Fps = 8; }

	// two pairs of beats; before each a short drawing in
	static readonly Curve beat = new Curve(0, 0, 0.1f, -0.25f, 0.28f, 1, 0.52f, 0.1f, 0.68f, 0.6f, 1.05f, -0.12f, 1.5f, 0, 1.95f, 0, 2.06f, -0.2f, 2.22f, 0.88f, 2.44f, 0.15f, 2.58f, 0.72f, 2.95f, -0.15f, 3.3f, 0, 4, 0);
	// the unborn one: a feeler, the push, pressed back
	static readonly Curve push = new Curve(0, 0, 2.85f, 0, 3.02f, 0.3f, 3.12f, 0.2f, 3.36f, 1, 3.48f, 0.95f, 3.68f, -0.12f, 3.9f, 0, 4, 0);
	// the lips shut behind it
	static readonly Curve shut = new Curve(0, 0, 3.38f, 0, 3.64f, 1, 3.74f, 0.9f, 4, 0);
	static readonly Curve kick = new Curve(0, 0, 3.12f, 0, 3.19f, 1, 3.3f, -0.15f, 3.38f, 0.1f, 3.45f, 0.8f, 3.58f, -0.2f, 3.72f, 0.07f, 3.86f, 0, 4, 0);
	static readonly Curve drop = new Curve(0, 0, 0.5f, 0.1f, 1.7f, 0.9f, 1.84f, -0.25f, 1.98f, 0.18f, 2.14f, -0.08f, 2.35f, 0, 4, 0);

	// when the beat arrives, and how strong it is there
	static readonly float[] lumpLate = { 0.09f, 0.11f, 0.12f, 0.1f, 0.17f, 0.31f, 0.34f, 0.23f, 0.13f, 0.14f }, lumpBy = { 1, 0.9f, 1, 1, 0.8f, 0.9f, 0.9f, 0.8f, 0.9f, 1 },
		sacLate = { 0.2f, 0.22f, 0.3f, 0.37f, 0.19f }, sacBy = { 1, 0.95f, 1, 1, 0.9f };

	static float At(Curve c, float t) => c.At(t < 0 ? t + 4 : t);

	public override void Pose(Poser p, float t) {
		// ---- the ball: rises and sinks once, leans after where the opening goes
		float b = At(beat, t - 0.15f), act = push.At(t), jerk = kick.At(t);
		ref var ball = ref p["ball"];
		ball.Move(0.35f * Wave.Of(t, Length, 1, 0.3f), 0.7f * Wave.Of(t, Length, 1, 0.05f) + 0.15f * b, 0.35f * act);
		ball.Turn(4 * Wave.Of(t, Length, 1, 0.4f), 2.5f * Wave.Of(t, Length, 1, 0.75f) - 2.5f * b + 3 * act, 3 * Wave.Of(t, Length, 1, 0.15f) + 2 * jerk);
		ball.Squash(1 - 0.025f * b);

		// ---- the throat and the opening
		float throat = beat.At(t), ax = Wave.Of(t, Length, 2, 0.25f), ay = Wave.Of(t, Length, 2), close = shut.At(t), far = 0.68f + 0.1f * Wave.Of(t, Length, 1, 0.6f);
		ref var maw = ref p["maw"];
		maw.Move(far * ax - 0.3f, far * ay, 0.2f * throat);
		maw.Turn(1.5f * ax, -3 * ay);
		float wide = 1 + 0.2f * throat + 0.06f * act - 0.12f * close;
		p["gullet"].Size(wide, wide, 1);
		p["unborn"].Move(0, 0.2f * act, 0.8f * throat + 3 * act - 0.3f * close);
		p["unborn"].Turn(14 * act, 0, 10 * Wave.Of(t, Length, 1, 0.1f) + 20 * act);
		p["unborn"].Size(1 + 0.1f * throat + 0.1f * act);
		for (int i = 0; i < 7; i++) {
			float a = i * 360f / 7 + 12, to = Sculptor.Cos(a) * ax + Sculptor.Sin(a) * ay, late = (i * 3 % 7) * 0.016f;
			float open = At(beat, t - 0.03f - late), bulge = At(push, t - 0.03f - late), c = At(shut, t - late);
			ref var l = ref p[SpawnerBody.Lip[i]];
			l.Turn(0, -20 * open - 9 * bulge + 7 * to + 17 * c);
			l.Move(0, 0.3f * open + 0.1f * bulge - 0.3f * c, 0.25f * to + 0.7f * bulge + 0.5f * c);
			float fat = 1 + 0.08f * open + 0.14f * bulge + 0.06f * c; l.Size(fat, fat, fat);
		}

		// ---- the swelling runs over the flesh
		for (int i = 0; i < 10; i++) {
			float w = At(beat, t - lumpLate[i]) * lumpBy[i], own = Wave.Of(t, Length, 2 + (i & 1), i * 0.37f);
			p[SpawnerBody.Lump[i]].Size(1 + 0.17f * w + 0.02f * own, 1 + 0.17f * w + 0.02f * own, 1 + 0.42f * w + 0.05f * own);
			p[SpawnerBody.Lump[i]].Turn(2 * own, 2 * w);
		}
		for (int i = 0; i < 5; i++) {
			float w = At(beat, t - sacLate[i]) * sacBy[i], own = Wave.Of(t, Length, 1 + (i & 1), i * 0.29f);
			p[SpawnerBody.Sac[i]].Size(1 + 0.15f * w + 0.02f * own, 1 + 0.15f * w + 0.02f * own, 1 + 0.43f * w + 0.05f * own);
			p[SpawnerBody.Sac[i]].Turn(2 * own, -2 * w);
		}
		ref var sac = ref p["sacR"];
		sac.Size(1 + 0.04f * jerk, 1 + 0.04f * jerk, 1 + 0.75f * jerk); sac.Turn(7 * jerk, -7 * jerk);

		// ---- what hangs on comes late; the hairs also grow and shrink back, as the stray pixels round the original come and go
		float rise = Wave.Of(t, Length, 1, 0.3f - 0.07f), lean = Wave.Of(t, Length, 1, 0.4f - 0.08f);
		for (int i = 0; i < 8; i++) {
			float w = At(beat, t - 0.3f - i * 0.02f), v = At(beat, t - 0.44f - i * 0.02f), own = Wave.Of(t, Length, 2 + i % 3, i * 0.41f);
			ref var h = ref p[SpawnerBody.Hair[i]];
			h.Turn(12 * lean + 12 * own, 16 * rise + 22 * (w - v) + 6 * own);
			h.Size(1, 1, 1 + 0.32f * own + 0.18f * w);
		}
		for (int i = 0; i < 2; i++) {
			float d = At(drop, t - i * 1.3f < 0 ? t - i * 1.3f + 4 : t - i * 1.3f), w = At(beat, t - 0.3f) - At(beat, t - 0.42f);
			ref var s = ref p[SpawnerBody.Drip[i]];
			s.Size(1 - 0.15f * d, 1 + 0.5f * d + 0.15f * w, 1 - 0.15f * d);
			s.Turn(0, 5 * Wave.Of(t, Length, 1, 0.55f + i * 0.1f) + 8 * w, -7 * Wave.Of(t, Length, 1, 0.02f - i * 0.06f));
		}
	}
}
}
