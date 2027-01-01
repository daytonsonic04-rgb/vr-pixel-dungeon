// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 2.5 s it stands like a statue with dim yellow eyes, then the eyes blaze up for 1 s (from 2.5 to 3.5 s). No limb moves.
/// Here: 0-2.2 s one deep breath of stone. It sinks on planted feet, then rises with its weight over one leg; the two chest slabs part and heave
/// forwards one after the other, the shoulder boulders lift later still and drop back with a bump, the heavy fists swing late and out of step.
/// 2.2-2.6 s it gathers itself, draws itself up, the brow stone lifts and the eyes blaze up, one just before the other.
/// 2.6-3.2 s with burning eyes it turns its head slowly to one side, watchful, and a little back; the torso follows.
/// 3.2-3.5 s the head comes back, the eyes go out, the brow drops, and the stones sink back one after the other, the last ones over the seam of the loop.
sealed class GuardianIdle : Motion {
	public GuardianIdle() { Length = 3.5f; Frames = new[] { 0, 0, 0, 0, 0, 1, 1 }; Fps = 2; }

	static readonly Curve height = new Curve(0, 0, 0.5f, -0.75f, 1.3f, 0.2f, 1.75f, 0, 2.22f, -0.5f, 2.58f, 0.6f, 3.12f, 0.5f, 3.38f, -0.2f, 3.5f, 0);
	static readonly Curve bow = new Curve(0, 0, 0.5f, 5, 1.3f, -5, 2.22f, 4, 2.6f, -4, 3.12f, -3, 3.5f, 0);
	static readonly Curve breath = new Curve(0, 0, 0.4f, -0.1f, 1.3f, 1, 1.5f, 0.95f, 2.15f, 0, 2.62f, 0.65f, 3.1f, 0.5f, 3.4f, 0, 3.5f, 0);
	static readonly Curve boulder = new Curve(0, 0, 0.4f, -0.1f, 1.3f, 1, 1.5f, 0.9f, 1.85f, -0.15f, 1.97f, 0.12f, 2.15f, 0, 2.6f, 0.8f, 3.05f, 0.7f, 3.28f, -0.15f, 3.4f, 0.1f, 3.5f, 0);
	static readonly Curve look = new Curve(0, 0, 2.56f, 0, 2.86f, 27, 3.04f, 29, 3.42f, -2, 3.5f, 0);
	static readonly Curve brow = new Curve(0, 0, 2.1f, 0, 2.3f, -0.12f, 2.55f, 0.7f, 3.2f, 0.6f, 3.38f, -0.12f, 3.5f, 0);
	static readonly Curve eyes = new Curve(0, 0, 2.4f, 0, 2.52f, 1.15f, 2.64f, 1, 3.26f, 1, 3.4f, 0, 3.5f, 0);

	/// How hard the stones grind on each other while they are heaved up.
	static readonly Curve grind = new Curve(0, 0, 0.5f, 0, 0.8f, 1, 1.2f, 0, 2.25f, 0, 2.42f, 1.3f, 2.6f, 0, 3.5f, 0);

	/// The curve, this much later; what hangs over the end comes at the start of the next round.
	float Late(Curve c, float t, float late) { t -= late; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float side = Wave.Of(t, Length, 1, -0.03f), turn = look.At(t), follow = Late(look, t, 0.1f), lean = bow.At(t), shake = Wave.Of(t, Length, 49) * grind.At(t);
		p["body"].Move(side * 0.8f, height.At(t), 0);
		p["torso"].Turn(follow * 0.25f + shake * 0.5f, lean, side * 3.5f);

		// the slabs over the dark core
		float r = Late(breath, t, 0.02f), l = Late(breath, t, 0.16f);
		p["chestR"].Move(r * 0.6f, r * 0.55f, r * 0.8f); p["chestR"].Turn(r * 5, -r * 6, r * 3);
		p["chestL"].Move(-l * 0.5f, l * 0.35f, l * 0.8f); p["chestL"].Turn(-l * 5, -l * 6, -l * 3);
		r = Late(boulder, t, 0.2f); l = Late(boulder, t, 0.1f);
		p["shoulderR"].Move(r * 0.2f, r * 0.8f, 0); p["shoulderR"].Turn(0, 0, r * 6);
		p["shoulderL"].Move(-l * 0.2f, l * 0.8f, 0); p["shoulderL"].Turn(0, 0, -l * 6);

		// arms hang straight down whatever the torso does, and swing on late
		r = Late(bow, t, 0.3f); l = Late(bow, t, 0.12f);
		p["armR"].Turn(0, -lean * 0.8f + r * 2, 3 + side * 1.5f); p["foreR"].Turn(0, Late(bow, t, 0.44f) * 1.2f - 4);
		p["armL"].Turn(0, -lean * 0.8f + l * 1.1f, -3 + side); p["foreL"].Turn(0, Late(bow, t, 0.2f) * 1.2f - 4);
		p["handR"].Turn(0, Late(bow, t, 0.56f) * 1.2f); p["handL"].Turn(0, Late(bow, t, 0.28f) * 1.2f);

		p["head"].Move(0, Late(breath, t, 0.12f) * 0.25f, 0);
		p["head"].Turn(turn, -lean * 0.5f - turn * 0.15f, -side * 2.5f + turn * 0.1f + shake * 0.5f);
		p["brow"].Move(0, brow.At(t), 0);
		p["eyeR"].Show = eyes.At(t); p["eyeL"].Show = Late(eyes, t, 0.05f);

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
