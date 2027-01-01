// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, 0.3 s round, over and over: the ball hangs still with sleepy slits for eyes; only the glow round it changes: the same as fire, in green.
/// Here: Young and restless, it cannot hang still yet. Two quick hops on the air, squashed flat before each and stretched in flight, tipping over to one
/// side and then to the other like a toddler; then it looks round with a jerk to either side and blinks. It draws itself in, flames flat, cheeks full:
/// hic! It pops up with its mouth open, the flames shoot up and a puff of embers flies out of the crown; it drops, wobbles and has forgotten about it.
/// The flames are short and nervous, each in its own rhythm (by p.Time), and come late after every move of the ball, the tips latest.
sealed class ElementalNewbornIdle : Motion {
	public ElementalNewbornIdle() { Length = 2.4f; Frames = new[] { 14, 15, 16 }; Fps = 10; }

	static readonly string[] collar = { "flame1", "flame2", "flame3", "flame4", "flame5", "flame6", "flame7", "flame8", "flame9" },
		collarB = { "flame1b", "flame2b", "flame3b", "flame4b", "flame5b", "flame6b", "flame7b", "flame8b", "flame9b" },
		crown = { "crown1", "crown2", "crown3", "crown4", "crown5", "top" }, crownB = { "crown1b", "crown2b", "crown3b", "crown4b", "crown5b", "topb" },
		crownC = { "crown1c", "crown2c", "crown3c", "crown4c", "crown5c", "topc" }, ember = { "ember1", "ember2", "ember3", "ember4" };
	// where each crumb flies in the puff, and how high
	static readonly float[] puffX = { 4.5f, -5, 2, -1.5f }, puffZ = { 2, 1, -3.5f, 3.5f }, puffY = { 6, 5, 8, 7.5f };

	const float Hic = 1.72f;
	// the underside of the ball, up and down; it bounces on that
	static readonly Curve lift = new Curve(0, 0, 0.09f, -1.1f, 0.22f, 2.3f, 0.36f, -1.1f, 0.42f, -1.1f, 0.56f, 2.6f, 0.71f, -1, 0.84f, 0.5f, 1, 0, 1.4f, 0.2f, 1.64f, -1.4f, Hic, -1.3f, 1.84f, 4.2f, 2.03f, -1.3f, 2.17f, 0.7f, 2.29f, -0.2f, 2.4f, 0),
		tall = new Curve(0, 1, 0.09f, 0.82f, 0.17f, 1.17f, 0.25f, 1, 0.31f, 1.1f, 0.39f, 0.8f, 0.5f, 1.18f, 0.59f, 1, 0.65f, 1.1f, 0.73f, 0.82f, 0.85f, 1.07f, 1, 1, 1.38f, 1.03f, 1.64f, 0.77f, Hic, 0.75f, 1.79f, 1.3f, 1.9f, 1, 1.97f, 1.1f, 2.05f, 0.78f, 2.17f, 1.1f, 2.28f, 0.96f, 2.4f, 1),
		lean = new Curve(0, 0, 0.22f, 17, 0.37f, 12, 0.56f, -18, 0.72f, -12, 0.9f, 3, 1.05f, -7, 1.18f, -7, 1.28f, 7, 1.42f, 6, 1.6f, 0, 1.9f, 0, 2.05f, 7, 2.18f, -5, 2.3f, 2, 2.4f, 0),
		side = new Curve(0, 0, 0.1f, -0.2f, 0.3f, 1.7f, 0.42f, 1.8f, 0.64f, -1.6f, 0.75f, -1.7f, 1, -0.5f, 1.3f, 0.4f, 1.6f, 0, 2.4f, 0),
		look = new Curve(0, 0, 0.3f, 8, 0.6f, -8, 0.84f, -4, 0.93f, -21, 1.12f, -18, 1.24f, 40, 1.44f, 36, 1.56f, 0, 2.4f, 0),
		nod = new Curve(0, 0, 0.09f, 6, 0.22f, -8, 0.39f, 6, 0.56f, -8, 0.73f, 6, 0.9f, -3, 1.4f, -2, 1.64f, 12, Hic, 12, 1.82f, -17, 2.03f, 6, 2.2f, -2, 2.4f, 0),
		flare = new Curve(0, 0, 1.4f, 0, 1.62f, -0.45f, Hic, -0.45f, 1.84f, 0.55f, 2, 0.2f, 2.15f, -0.15f, 2.4f, 0),
		mouth = new Curve(0, 0, Hic - 0.01f, 0, 1.78f, 1, 1.9f, 0.95f, 1.99f, 0, 2.4f, 0),
		lids = new Curve(0, 0, 1.12f, 0, 1.16f, 1, 1.2f, 1, 1.25f, 0, 1.56f, 0, 1.62f, 1, Hic, 1, 1.77f, 0, 2.4f, 0);

	float Before(Curve c, float t, float ago) { t -= ago; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float h = tall.At(t), y = lift.At(t) + 4.4f * (h - 1), roll = lean.At(t);
		ref var ball = ref p["ball"];
		ball.Move(side.At(t), y, 0); ball.Turn(look.At(t), nod.At(t), roll); ball.Squash(h);

		// a hiccup opens the mouth; "maw" is made for the larger hot face
		float open = mouth.At(t);
		if (open > 0.01f) { ref var maw = ref p["maw"]; maw.Show = open; maw.Z -= 0.4f; maw.Size(0.8f, 0.35f + 0.5f * open, 1); }
		ref var lid = ref p["lids"]; lid.Show = lids.At(t); lid.Z -= 0.3f; lid.Size(0.92f, 1, 1); // flush with the face

		// flames: what the ball did a moment ago bends them
		float rise = lift.At(t) - Before(lift, t, 0.06f), rise2 = Before(lift, t, 0.05f) - Before(lift, t, 0.11f);
		float tip = roll - Before(lean, t, 0.07f), tip2 = Before(lean, t, 0.05f) - Before(lean, t, 0.13f), turn = look.At(t) - Before(look, t, 0.07f), up = flare.At(t);
		float time = p.Time + p.Seed * 20;
		for (int k = 0; k < 9; k++) {
			float f = Wave.Flicker(time, 1.7f + k % 3 * 0.25f, k), g = Wave.Flicker(time - 0.06f, 1.5f + k % 4 * 0.2f, k + 20);
			ref var a = ref p[collar[k]]; ref var b = ref p[collarB[k]];
			a.Size(1, Limit(1 + f * 0.3f + up * 0.5f - rise * 0.06f, 0.6f, 1.35f), 1); b.Size(1, Limit(1 + g * 0.35f + up * 0.4f - rise2 * 0.06f, 0.6f, 1.35f), 1);
			a.Turn(0, Limit(rise * 9, -14, 9) - up * 10 + f * 7, g * 7 - turn * 0.3f); b.Turn(0, Limit(rise2 * 13, -16, 15) - up * 8 + g * 12, f * 12 - turn * 0.4f);
		}
		for (int k = 0; k < 6; k++) {
			float f = Wave.Flicker(time, 1.9f + k % 3 * 0.3f, k + 40), g = Wave.Flicker(time - 0.05f, 1.8f + k % 2 * 0.3f, k + 60), e = Wave.Flicker(time - 0.1f, 1.9f, k + 60);
			ref var a = ref p[crown[k]]; ref var b = ref p[crownB[k]]; ref var c = ref p[crownC[k]];
			a.Size(1, Limit(1 + f * 0.45f + up - rise * 0.15f, 0.45f, 1.8f), 1); b.Size(1, Limit(1 + g * 0.4f + up * 0.6f - rise2 * 0.15f, 0.5f, 1.7f), 1);
			a.Turn(0, f * 7 - up * 10, 0); b.Turn(0, g * 12 + rise2 * 5, 0); c.Turn(0, e * 18 + rise2 * 7, 0);
			// sideways drag in the ball's axes, whichever way the tongue faces
			float face = k == 5 ? 180 : k * 72 + 36, cos = Sculptor.Cos(face), sin = Sculptor.Sin(face);
			a.Turn(0, -tip * 0.7f * sin, -tip * 0.7f * cos + g * 6); b.Turn(0, -tip2 * 1.1f * sin, -tip2 * 1.1f * cos + e * 9); c.Turn(0, -tip2 * 1.3f * sin, -tip2 * 1.3f * cos + f * 12);
		}

		// crumbs of fire: one after the other rises while it plays; all four at once with the hiccup
		for (int k = 0; k < 4; k++) {
			ref var j = ref p[ember[k]];
			float u = (t - Hic - 0.03f) / (0.52f + k * 0.04f), w = (t - 0.08f - k * 0.36f) / 0.5f;
			if (u > 0 && u < 1) {
				float o = 1 - (1 - u) * (1 - u);
				j.Move(puffX[k] * o, 8 + puffY[k] * (2.6f * u - 1.9f * u * u), puffZ[k] * o); j.Turn(u * 200, u * 260); j.Show = Limit(0.95f * (1 - u * u), 0, Limit(u * 10, 0, 0.95f));
			} else if (w > 0 && w < 1) {
				j.Move((k % 2 * 2 - 1) * (1.5f + w) + Before(side, t, 0.1f), 4.5f + 7 * w, (k > 1 ? 1.5f : -1.5f)); j.Turn(w * 180, w * 120); j.Show = 2.6f * w * (1 - w);
			}
		}
	}
	static float Limit(float v, float low, float high) => v < low ? low : v > high ? high : v;
}
}
