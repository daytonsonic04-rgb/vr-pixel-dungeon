// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: stands still for 1.75 s, then the arms come away from the body, chest, head and hair shift over to one leg for half a second, one arm
/// swinging out and the other coming in, and back: proud stillness, then one slow sway, like a fighter who is sure of her prey.
/// Here, in 5 s: two calm breaths (breastplate, then shoulders, then arms, never in step) while the head turns slowly and she blinks once. At 1.7 s she
/// draws herself up and both arms come away from the body. At 2.4 s her weight goes over to the leg at +x and stays there: hips first, torso leaning
/// after them, the head tilted against it with the eyes on her prey, the outer arm wide, the inner one close, fists clenched. From 3.5 s she comes back
/// through the middle, a little too far, and settles; plates and hair arrive last. The feet never leave their place.
sealed class SuccubusIdle : Motion {
	public SuccubusIdle() { Length = 5; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 2, 1 }; Fps = 8; }

	// 0..1 how far the weight is over the leg at +x: the hips lead, each next part comes later and swings further past the middle
	static readonly Curve hips = new Curve(0, 0, 1.75f, 0, 2.05f, -0.16f, 2.6f, 1.04f, 3.4f, 1, 4.05f, -0.1f, 4.5f, 0, 5, 0);
	static readonly Curve lean = new Curve(0, 0, 1.8f, 0, 2.12f, -0.16f, 2.72f, 1.08f, 3.0f, 1, 3.48f, 1, 4.15f, -0.13f, 4.65f, 0, 5, 0);
	static readonly Curve tilt = new Curve(0, 0, 1.9f, 0, 2.2f, -0.1f, 2.85f, 1.05f, 3.55f, 1, 4.25f, -0.12f, 4.75f, 0, 5, 0);
	// drawing herself up before the sway, and the knees giving under the weight
	static readonly Curve rise = new Curve(0, 0, 1.6f, 0, 2.1f, 1, 2.65f, -0.5f, 3.4f, -0.3f, 3.85f, 0.55f, 4.5f, 0, 5, 0);
	// degrees away from the body, and the clenching of the fists
	static readonly Curve outR = new Curve(0, 0, 1.65f, 0, 2.15f, 13, 2.8f, 29, 3.1f, 25, 3.55f, 25, 4.25f, -2, 4.7f, 0, 5, 0);
	static readonly Curve outL = new Curve(0, 0, 1.72f, 0, 2.22f, 16, 2.85f, -5, 3.6f, -4, 4.1f, 6, 4.75f, 0, 5, 0);
	static readonly Curve fist = new Curve(0, 0, 2.2f, 0, 2.9f, 1, 3.5f, 1, 4.3f, 0, 5, 0);
	// hair and plates: thrown back by the movement, then swinging out
	static readonly Curve drag = new Curve(0, 0, 1.85f, 0, 2.15f, 2, 2.5f, -8, 2.95f, 5, 3.3f, -1.5f, 3.55f, 0, 3.9f, 8, 4.35f, -4.5f, 4.65f, 1.5f, 4.85f, 0, 5, 0);
	static readonly Curve look = new Curve(0, 0, 0.35f, 0, 1.15f, -6, 1.6f, -6, 2.3f, 0, 5, 0);
	static readonly Curve blink = new Curve(0, 0, 1.28f, 0, 1.32f, 1, 1.4f, 1, 1.45f, 0, 5, 0);

	public override void Pose(Poser p, float t) {
		float chest = Wave.Of(t, Length, 2, -0.05f), breath = Wave.Of(t, Length, 2, -0.12f), armsR = Wave.Of(t, Length, 2, -0.2f), armsL = Wave.Of(t, Length, 2, -0.28f);
		float h = hips.At(t), l = lean.At(t), k = tilt.At(t), up = rise.At(t), f = fist.At(t), d = drag.At(t), tip = drag.At(t - 0.13f);

		// the hips go over the leg, which gives a little
		p["body"].Move(h * 0.7f, up * 0.3f, 0);
		p["torso"].Move(l * 0.5f, breath * 0.25f + up * 0.25f, 0);
		p["torso"].Turn(look.At(t) * 0.45f - l * 5, -breath * 1.2f - up * 2, l * 8);
		p["chest"].Size(1 + chest * 0.022f, 1 + chest * 0.02f, 1 + chest * 0.05f);
		p["head"].Turn(look.At(t) * 0.55f + l * 5, breath * 0.9f + up * 1.5f + f * 2, -k * 9);

		p["armR"].Turn(0, armsR * 1.5f - f * 6, -armsR * 2.2f - outR.At(t));
		p["armL"].Turn(0, armsL * 1.5f + f * 7, armsL * 2.2f + outL.At(t));
		p["foreR"].Turn(0, -f * 20 - armsR * 2);
		p["foreL"].Turn(0, -f * 26 - armsL * 2);
		p["handR"].Size(1 + f * 0.05f); p["handL"].Size(1 + f * 0.05f);

		p["skirtF"].Turn(0, -breath * 1.2f, -d * 0.5f);
		p["skirtB"].Turn(0, breath * 1.2f, -tip * 0.5f);
		// roll +: the ends go to -x. They stay behind when the head goes to +x, and hang straight while it is tilted
		p["hairR"].Turn(0, breath * 1.5f, -d * 0.9f + k * 2.5f - 1 - armsL);
		p["hairL"].Turn(0, armsR * 1.5f, -tip * 0.9f + k * 6 + 1 + armsR - look.At(t) * 0.5f); // clear of the shoulder plate
		p["hairL"].Move(-k * 0.25f, k * 0.5f, 0);
		p["hairB"].Turn(0, 1.5f + armsR * 1.5f + up * 2, -d * 0.8f + k * 3);
		p["tipB"].Turn(0, 1.5f + armsL * 2, -tip * 0.9f);
		float lid = blink.At(t); p["lidR"].Show = lid; p["lidL"].Show = lid;

		// the thighs slant, the boots stay nearly upright
		p["shinR"].Roll -= h * 9; p["shinL"].Roll -= h * 9;
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
