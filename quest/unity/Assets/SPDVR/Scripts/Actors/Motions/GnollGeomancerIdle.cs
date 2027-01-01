// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// In its fur. Original: 0 0 0 1 0 0 1 1 at 2 fps (4 s): stands hunched with the near paw at its hip; only the masked head rises by a pixel, once briefly (at 1.5 s)
/// and once for longer (3 to 4 s), as an old beast that draws breath and sniffs the air.
/// Here: two heavy breaths, a short and a long one. With each the hunched back straightens, the shoulders and the hanging arms follow late, and at the top of it the mask
/// comes up, nose into the wind, and sniffs in small jerks with the jaw ajar; the ears prick one after the other. On the long one it follows the scent slowly to one side,
/// then sinks back into its hunch with a sigh, glancing askance to the other side. Between them the weight goes from one leg to the other and the claws knead: the near paw comes up
/// a little and weighs a pinch of earth that is not there. Mane, cheeks and tail come last.
sealed class GnollGeomancerIdle : Motion {
	public GnollGeomancerIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	/// The curves begin at the bottom of the breath, this long after the original's first frame.
	const float Start = 0.65f;
	static readonly Curve
		breath = new Curve(0, 0, 1, 0.75f, 1.65f, 0.12f, 2.45f, 1, 3, 0.95f, 4, 0),
		nose = new Curve(0, 2, 0.6f, 4, 1, -13, 1.2f, -12, 1.6f, 4, 1.8f, 5, 2.48f, -17, 3.05f, -15, 3.55f, 4, 4, 2),
		sniff = new Curve(0, 0, 0.92f, 0, 1, 1, 1.09f, 0, 1.18f, 1, 1.3f, 0, 2.35f, 0, 2.44f, 1, 2.54f, 0, 2.64f, 1, 2.75f, 0, 2.9f, 0.8f, 3.05f, 0, 4, 0),
		jaw = new Curve(0, 0, 0.8f, 0, 1.05f, 9, 1.25f, 7, 1.6f, 0, 2.2f, 0, 2.5f, 11, 3.1f, 9, 3.35f, 13, 3.8f, 0, 4, 0),
		scent = new Curve(0, -13, 0.35f, -14, 0.9f, -3, 1.6f, -5, 2.3f, 0, 2.95f, 22, 3.15f, 21, 3.7f, -6, 4, -13),
		prickR = new Curve(0, 0, 0.85f, 0, 1, 1, 1.35f, 0.8f, 1.7f, -0.2f, 2.5f, 0, 2.66f, 1.1f, 3.1f, 0.9f, 3.6f, -0.2f, 4, 0),
		prickL = new Curve(0, 0, 0.3f, 0, 0.4f, 0.7f, 0.55f, 0, 1.1f, 0, 1.25f, 0.8f, 1.6f, 0, 2.25f, 0, 2.4f, 1.1f, 3.2f, 0.9f, 3.75f, -0.2f, 4, 0),
		kneadR = new Curve(0, 0, 0.5f, 22, 0.75f, -18, 1, 18, 1.6f, -4, 2.3f, 20, 2.8f, -16, 3.5f, 4, 4, 0),
		paw = new Curve(0, 0.3f, 0.45f, 1, 0.75f, 0.85f, 1.3f, 0, 3.3f, 0, 4, 0.3f),
		kneadL = new Curve(0, 6, 0.7f, -8, 1.3f, 22, 1.9f, -14, 2.7f, 2, 3.2f, 22, 3.65f, -4, 4, 6);

	/// The value of a curve, some time ago.
	float Late(Curve c, float t, float ago = 0) { t -= Start + ago; while (t < 0) t += Length; return c.At(t); }

	public override void Pose(Poser p, float t) {
		float b = Late(breath, t), late = Late(breath, t, 0.14f), last = Late(breath, t, 0.28f);
		float side = Wave.Of(t, Length, 1, 0.05f), sideLate = Wave.Of(t, Length, 1, -0.03f);
		float up = -0.55f + 0.7f * b, over = side * 0.8f, lift = Late(paw, t);
		// hips: sink and go over the one leg, then the other (the torso's axes are bowed by 20 degrees)
		p["torso"].Move(over, up * 0.94f, -up * 0.34f);
		p["torso"].Turn(sideLate * 4, 1.5f - 6 * b, -side * 2.6f);
		p["torso"].Size(1 + 0.02f * b, 1 + 0.012f * b, 1 + 0.035f * b);
		p["legR"].Move(over, up, 0); p["legL"].Move(over, up, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// arms hang from the shoulders and come late
		p["armR"].Move(0, 0.4f * late, 0); p["armL"].Move(0, 0.4f * late, 0);
		p["armR"].Turn(0, -4 - 5 * late + sideLate * 4 - 5 * lift, -4 * late + 5 * lift);
		p["armL"].Turn(0, -5 - 4 * last - sideLate * 4, 4 * last);
		p["foreR"].Turn(0, -4 - 8 * last - 20 * lift); p["foreL"].Turn(0, -2 - 9 * Late(breath, t, 0.4f));
		p["handR"].Turn(0, -4 + 8 * last - 10 * lift, 0); p["handL"].Turn(0, -4 + 8 * late, 0);
		p["clawsR"].Turn(0, Late(kneadR, t)); p["clawsL"].Turn(0, Late(kneadL, t));

		// the mask goes up into the wind
		float n = Late(nose, t), s = Late(sniff, t), turn = Late(scent, t), forth = -n / 17;
		p["head"].Move(0, 0.35f * forth, 0.7f * forth);
		p["head"].Turn(turn - sideLate * 2, n - 2.8f * s, side * 2.6f - turn * 0.3f);
		p["jaw"].Turn(0, Late(jaw, t) - 3 * s);
		float r = Late(prickR, t), l = Late(prickL, t);
		p["earR"].Turn(r * 10, 14 * r - 6, -12 * r); p["earL"].Turn(l * -10, 14 * l - 6, 12 * l);

		// fur follows
		float drag = Late(nose, t, 0.16f) - n, drag2 = Late(nose, t, 0.26f) - Late(nose, t, 0.08f), swing = Late(scent, t, 0.2f) - turn;
		p["cheekR"].Turn(swing * 0.5f, drag * 0.5f, -5 * late); p["cheekL"].Turn(swing * 0.5f, drag * 0.5f, 5 * late);
		p["crest1"].Turn(swing * 0.5f, drag * 0.7f); p["crest2"].Turn(swing * 0.7f, drag * 0.9f); p["crest3"].Turn(swing * 0.9f, drag2);
		p["mane1"].Turn(-sideLate * 3, 8 * late - 3); p["mane2"].Turn(-sideLate * 4, 9 * last - 3); p["mane3"].Turn(-sideLate * 5, 10 * Late(breath, t, 0.42f) - 3);
		p["tail1"].Turn(Wave.Of(t, Length, 1, -0.12f) * 14, 6 * last - 3); p["tail2"].Turn(Wave.Of(t, Length, 1, -0.24f) * 20, 8 * Late(breath, t, 0.45f) - 4);
	}
}
}
