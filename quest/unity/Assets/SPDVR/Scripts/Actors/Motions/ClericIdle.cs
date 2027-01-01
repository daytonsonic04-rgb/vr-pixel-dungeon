// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): he stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: Gentle and steady. Two slow even breaths: the chest swells, soft shoulders and their plates rise and sink a little later, the arms float out
/// with them. The turn of the original's second frame is a quiet turn of chest and hips to one side and back, while the face stays with the player
/// (Poser.FaceAhead). His own act: both hands rise in an arc and come together before the chest, one a touch before the other; the head bows over them
/// with closed eyes for a second of prayer and one small nod (the amen), the knees give a little; then he looks up, opens the hands towards the player as a blessing, and lets
/// them sink. Fringe, curls and nape nod late and swing out. The arms are posed by angles, not by Reach, so that an attack can play on top.
sealed class ClericIdle : Motion {
	public ClericIdle() { Length = 4.8f; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	static readonly Curve breath = new Curve(0, 0, 0.9f, 1, 1.1f, 0.97f, 2.05f, -0.1f, 2.5f, -0.1f, 3.35f, 1.2f, 3.6f, 1.15f, 4.6f, 0, 4.8f, 0),
		turn = new Curve(0, 0.1f, 0.75f, 1, 1.1f, 0.95f, 1.8f, 0, 2.9f, 0, 3.5f, -0.35f, 4.3f, -0.1f, 4.8f, 0.1f),
		// the three places of the hands, in parts of 1: low before the belly, together before the chest, open towards the player
		gather = new Curve(0, 0, 1, 0, 1.38f, 0.72f, 1.72f, 0, 4.8f, 0),
		pray = new Curve(0, 0, 1.15f, 0, 1.8f, 0.97f, 1.95f, 1, 2.9f, 1, 3.4f, 0, 4.8f, 0),
		offer = new Curve(0, 0, 2.9f, 0, 3.42f, 1.06f, 3.65f, 1, 3.85f, 0.95f, 4.5f, -0.04f, 4.8f, 0),
		bow = new Curve(0, 0, 1.2f, 0, 1.55f, -0.18f, 2.1f, 1, 2.35f, 0.84f, 2.6f, 1.05f, 2.72f, 1, 3.25f, -0.35f, 3.7f, -0.2f, 4.5f, 0.02f, 4.8f, 0),
		lids = new Curve(0, 0, 0.4f, 0, 0.45f, 1, 0.52f, 1, 0.58f, 0, 1.76f, 0, 1.83f, 1, 2.9f, 1, 2.96f, 0, 4.8f, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), b1 = Late(breath, t, 0.12f), b2 = Late(breath, t, 0.24f), w = turn.At(t), w1 = Late(turn, t, 0.15f), n = bow.At(t), n0 = Late(bow, t, -0.07f);

		p["body"].Move(w * 0.7f, -0.1f - Math.Max(0, n0) * 0.45f - Math.Abs(w) * 0.08f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(w1 * 16, -2.5f * b + n0 * 5, -w1 * 2); p["torso"].Move(0, 0.3f * b, 0);
		p["torso"].Size(1 + 0.02f * b, 1 + 0.02f * b, 1 + 0.06f * b);
		p["skirtF"].Turn(0, -n * 4 + b2); p["skirtB"].Turn(0, b2 * 2);

		Arm(p, "armR", "foreR", "handR", "padR", 1, t, b1, b2);
		Arm(p, "armL", "foreL", "handL", "padL", -1, t - 0.08f, b1, b2);

		p["head"].Turn(0, n * 12 + 2 * b); p["head"].Move(0, b1 * 0.15f, Math.Max(0, n) * 0.3f);
		p["lids"].Show = lids.At(t);
		float dn = Late(bow, t, 0.13f) - n, dn2 = Late(bow, t, 0.22f) - n, dw = w1 - w;
		p["fringeR"].Turn(0, dn * 7 - b2, -b2 * 1.5f); p["fringeL"].Turn(0, dn * 7 - b2, b2 * 1.5f);
		p["curlR"].Turn(0, dn2 * 9, -dn2 * 22 - b2 * 5); p["curlL"].Turn(0, dn2 * 9, dn2 * 22 + b2 * 5);
		p["nape"].Turn(0, dn2 * 14 + b2 * 4, dw * 8);
	}

	void Arm(Poser p, string arm, string fore, string hand, string pad, int side, float t, float b1, float b2) {
		if (t < 0) t += Length;
		float g = gather.At(t), q = pray.At(t), o = offer.At(t), rest = 1 - Math.Min(1, g + q + o);
		p[arm].Move(-side * 0.7f * q, 0.35f * b1 - 0.1f * q, 0.3f * g + 1.1f * q + 0.8f * o);
		p[arm].Turn(side * (g * -50.8f + q * -68.4f + o * -11.5f), g * -19f + q * -45.6f + o * -29.6f + b2 * 2 * rest, side * (g * -19.3f + q * -29.4f + o * -19.1f - b2 * 6 * rest));
		p[fore].Turn(0, g * -35.7f + q * -33.8f + o * -30.5f - b2 * 6 * rest);
		p[hand].Turn(side * (g * 25f + q * -13.8f + o * 100f), g * -24.9f + q * -22.3f + o * -18.6f, side * (g * -22.4f + q * -59.1f + o * 7.9f));
		p[hand].Size(1 - 0.32f * q - 0.2f * o, 1 + 0.3f * q + 0.15f * o, 1 - 0.05f * q);
		p[pad].Move(0, 0.4f * b1 + 0.25f * q, 0.6f * q + 0.5f * o); p[pad].Turn(0, -q * 14 - o * 8 - g * 5, -side * (b1 * 5 + o * 4));
	}
}
}
