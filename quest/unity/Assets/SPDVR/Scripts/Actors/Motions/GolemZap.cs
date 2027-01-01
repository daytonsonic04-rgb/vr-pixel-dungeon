// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: the same frames as the attack, 6 7 8 at 10 fps, but from afar: a green bolt leaves at once, at the beginning, and fetches the enemy to its side.
/// Here: no blow, both arms together. The trunk dips back with the shoulders drawn in while the signs flare gold from the lowest up over the hood; at once both beams are thrust level at the target,
/// a little towards each other, and the ball of light between the fists swells, leaves and bursts. So it stays, trembling, the fists lit. Then it draws itself up and opens both arms wide, the whole strip
/// of signs to be seen, as in the original's first frame; and with elbows out and fists before the chest it hauls: the trunk leans far back, the pillars give, the left arm a little after the right.
/// The arms sink forwards to level, a little past it, and settle; the lights go out from top to bottom.
sealed class GolemZap : Motion {
	public GolemZap() { Length = 1.1f; Hit = 0.1f; Frames = new[] { 6, 7, 8 }; Fps = 10; }

	static readonly Curve
		// the trunk
		ahead = new Curve(0, 0, 0.045f, -1.2f, 0.1f, 1.8f, 0.15f, 0.9f, 0.27f, 1.5f, 0.48f, -0.2f, 0.58f, 0, 0.74f, -1.9f, 0.83f, -1.5f, 1, 0.3f, 1.1f, 0),
		lift = new Curve(0, 0, 0.045f, -0.5f, 0.1f, -0.2f, 0.28f, -0.4f, 0.47f, 1.5f, 0.57f, 1.3f, 0.76f, -1.3f, 0.84f, -1, 1, 0.15f, 1.1f, 0),
		bow = new Curve(0, 0, 0.045f, -7, 0.1f, 7, 0.15f, 2.5f, 0.27f, 6, 0.47f, -7, 0.57f, -5, 0.76f, -19, 0.83f, -16, 1, 2, 1.1f, 0),
		twist = new Curve(0, 0, 0.3f, 0, 0.5f, -3, 0.72f, 8, 0.84f, 5, 1, -1, 1.1f, 0),
		// an arm; the left one runs a little later
		push = new Curve(0, 0, 0.045f, -1.8f, 0.1f, 3, 0.15f, 2, 0.27f, 3, 0.45f, 0, 0.58f, 0, 0.75f, -2.4f, 0.83f, -2, 1, 0.4f, 1.1f, 0),
		swing = new Curve(0, 0, 0.045f, 5, 0.1f, -7, 0.27f, -6, 0.47f, 88, 0.56f, 84, 0.74f, 52, 0.82f, 47, 1, -2, 1.1f, 0),
		fold = new Curve(0, 0, 0.1f, 0, 0.27f, 0, 0.42f, -14, 0.52f, 6, 0.6f, 0, 0.75f, -80, 0.82f, -74, 1, 2, 1.1f, 0),
		raise = new Curve(0, 0, 0.045f, 5, 0.1f, -7, 0.27f, -6, 0.46f, -8, 0.56f, -3, 0.75f, 30, 0.84f, 26, 0.98f, 4, 1.1f, 0),
		bend = new Curve(0, 0, 0.55f, 0, 0.75f, -20, 0.84f, -17, 1, 2, 1.1f, 0),
		// the pillars
		lean = new Curve(0, 0, 0.045f, -2, 0.1f, 4, 0.28f, 3.5f, 0.5f, -1, 0.76f, -5, 0.84f, -4.5f, 1, 0.5f, 1.1f, 0),
		squash = new Curve(0, 1, 0.045f, 0.95f, 0.1f, 0.97f, 0.28f, 0.96f, 0.48f, 1.03f, 0.58f, 1.02f, 0.76f, 0.91f, 0.84f, 0.94f, 1, 1, 1.1f, 1),
		shudder = new Curve(0, 0, 0.09f, 0, 0.12f, 1, 0.24f, 0.7f, 0.32f, 0, 0.7f, 0, 0.78f, 0.6f, 0.88f, 0, 1.1f, 0),
		// the light between the fists
		ball = new Curve(0, 0, 0.03f, 0.2f, 0.095f, 1.25f, 0.13f, 1.5f, 0.17f, 0, 1.1f, 0), fly = new Curve(0, 0, 0.085f, 0, 0.17f, 9, 1.1f, 9);
	static readonly string[] gold = Names("gold", 7), amber = Names("amber", 7), dim = Names("out", 7), face = Names("face", 5);
	static string[] Names(string kind, int n) { var s = new string[n]; for (int i = 0; i < n; i++) s[i] = kind + (i + 1); return s; }

	public override void Pose(Poser p, float t) {
		float shake = shudder.At(t), a = Wave.Free(t, 21) * shake, b = Wave.Free(t, 17, 0.3f) * shake, back = bow.At(t), turn = twist.At(t);
		p["hips"].Move(a * 0.15f, lift.At(t), ahead.At(t)); p["hips"].Turn(turn * 0.3f, back * 0.35f);
		p["torso"].Turn(turn * 0.7f, back * 0.65f + b * 0.8f);
		p["head"].Turn(-turn, -bow.At(t - 0.025f) * 0.75f + a);

		Arm(p, "shoulderR", "armR", "foreR", 1, t, a); Arm(p, "shoulderL", "armL", "foreL", -1, t - 0.035f * Later(t), b);

		float l = lean.At(t), q = squash.At(t);
		p["shinR"].Pitch += l * 0.5f; p["legR"].Pitch += l * 0.5f; p["shinL"].Pitch += l * 0.4f; p["legL"].Pitch += l * 0.4f;
		p["shinR"].Size(1, q, 1); p["shinL"].Size(1, 1 + (q - 1) * 0.7f, 1);

		// the signs: on from the lowest up, out again from the top down
		for (int i = 0; i < 12; i++) {
			if (t < 0.005f + (11 - i) * 0.005f || t > 0.8f + i * 0.022f) continue;
			if (i < 5) { p[face[4 - i]].Show = 1; continue; }
			int k = i - 5; bool spark = Spark(k, t);
			p[gold[k]].Show = spark ? 0 : 1; p[amber[k]].Show = spark ? 1 : 0; p[dim[k]].Show = 0;
		}
		if (t > 0.055f && t < 0.82f) p["palmR"].Show = 1;
		if (t > 0.065f && t < 0.87f) p["palmL"].Show = 1;
		float g = ball.At(t);
		if (g > 0.01f) { p["glow"].Show = g; p["glow"].Move(0, 1.5f, fly.At(t)); p["glow"].Turn(t * 900, t * 500); }
	}

	/// The thrust is made by both arms at once; only after it the left one lags.
	static float Later(float t) => System.Math.Max(0, System.Math.Min(1, (t - 0.2f) / 0.2f)) * System.Math.Max(0, System.Math.Min(1, (1.1f - t) / 0.1f));

	/// While it holds and hauls, amber runs through the gold: up the strip and out with the shot, down it again with what is fetched.
	static bool Spark(int sign, float t) {
		float at = t < 0.45f ? 6 - (t - 0.1f) * 40 : (t - 0.5f) * 30, off = (at - sign) % 4;
		return t > 0.1f && (off < 0 ? off + 4 : off) < 1.3f;
	}

	static void Arm(Poser p, string shoulder, string arm, string fore, int side, float t, float shake) {
		p[shoulder].Move(0, shake * 0.2f, push.At(t));
		p[arm].Turn(side * swing.At(t), raise.At(t) + shake * 1.5f);
		p[fore].Turn(side * fold.At(t), bend.At(t));
	}
}
}
