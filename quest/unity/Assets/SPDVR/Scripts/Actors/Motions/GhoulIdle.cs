// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// A starved thing that only waits: hunched in its wide crouch, arms hanging, weight creeping from one leg to the other.
/// One shallow breath while the skull tips crookedly to one side and rights itself; then it squeezes the air out, and takes one deep rattling gasp:
/// the back swells and rises, the shoulders draw back, the far arm (R) lifts off the knee and forwards, its claws spread and then curl, the jaw drops
/// open and snaps shut. Everything sags again; the point of the kerchief and the near arm (L), which only dangles, swing on late.
/// Original: 0 0 0 1 at 2 fps: still for 1.5 s, then for 0.5 s the back swells, the shoulders draw back and the far hand (R) lifts a pixel off the knee.
sealed class GhoulIdle : Motion {
	public GhoulIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1 }; Fps = 2; }

	// 1 = the top of the gasp, below 0 = squeezed out
	static readonly Curve breath = new Curve(0, -0.25f, 1, 0.5f, 2, -0.35f, 2.55f, 1, 2.95f, 0.95f, 3.35f, 0.1f, 4, -0.25f);
	static readonly Curve lift = new Curve(0, 0, 2.05f, 0, 2.3f, -0.12f, 2.8f, 1, 3.05f, 0.95f, 3.5f, -0.15f, 3.8f, 0.05f, 4, 0);
	static readonly Curve claws = new Curve(0, 0, 2.2f, 0, 2.7f, -45, 2.9f, -40, 3.2f, 36, 3.7f, -4, 4, 0);
	static readonly Curve jaw = new Curve(0, 0, 2.15f, 0, 2.6f, 20, 2.95f, 17, 3.1f, 0, 3.18f, 5, 3.28f, 0, 4, 0);
	static readonly Curve tilt = new Curve(0, 0, 0.35f, 0, 0.8f, 11, 1.55f, 9.5f, 1.85f, -1.5f, 2.2f, 0, 4, 0);
	static readonly Curve dangle = new Curve(0, 0, 0.5f, -2, 1.3f, 2, 2.1f, 0, 2.75f, 7, 3.3f, -9, 3.65f, 4, 4, 0);
	static readonly Curve scarf = new Curve(0, 0, 1, -3, 2, 0, 2.5f, -5, 3, -3, 3.3f, -20, 3.6f, 1, 3.8f, -3, 4, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), s = Late(breath, t, 0.12f), up = lift.At(t), sway = Wave.Of(t, Length, 1, 0.05f);
		float gasp = b > 0.4f ? (b - 0.4f) / 0.6f : 0, rattle = Wave.Of(t, Length, 36) * gasp;
		float sink = -0.3f + 0.3f * b;

		p["body"].Move(sway * 0.65f, sink, -0.15f * b);
		p["torso"].Turn(-2 * up, -6 * b + rattle * 0.4f, -sway * 1.5f);
		p["chest"].Turn(0, -3 * b);
		p["chest"].Size(1 + 0.085f * b + 0.006f * rattle, 1 + 0.06f * b, 1 + 0.14f * b + 0.008f * rattle);

		p["head"].Move(0, 0.25f * s, 0);
		p["head"].Turn(2 * up - tilt.At(t) * 0.5f, 5 * s, sway * 1.5f + tilt.At(t) + rattle * 0.7f);
		p["jaw"].Turn(0, jaw.At(t));
		p["scarf"].Turn(0, scarf.At(t));

		p["armR"].Move(0.1f * s, 0.35f * s, -0.45f * s);
		p["armR"].Turn(0, 6 * s - 17 * up, 4 * up);
		p["foreR"].Turn(0, 9 * sink - 18 * Late(lift, t, 0.07f));
		p["handR"].Turn(0, 10 * Late(lift, t, 0.15f));
		p["clawsR"].Turn(0, claws.At(t));

		p["armL"].Move(-0.1f * s, 0.35f * s, -0.4f * s);
		p["armL"].Turn(0, 5 * s + dangle.At(t), Late(dangle, t, 0.2f) * 0.3f);
		p["foreL"].Turn(0, 9 * sink + Late(dangle, t, 0.15f) * 0.8f - 2);
		p["handL"].Turn(0, Late(dangle, t, 0.28f));

		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
	}
}
}
