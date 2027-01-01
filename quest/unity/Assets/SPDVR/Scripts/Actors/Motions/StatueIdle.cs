// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: for 2.5 s nothing moves at all, the left fist (-x) held a little forward; then the eyes flash red for 1 s, and go out. The body stays still.
/// Here the stone has weight, and wakes with its eyes:
/// 0 to 2.3 s: dark eyes, slumped. The trunk sinks over giving knees, its load goes from the leg at +x to the one at -x and slowly back; helmet, fists
/// and skirt hang after it, each later than the one before. 2.3 to 2.5 s: dead still.
/// 2.5 s: the eyes flicker on, first one, then the other. In three hard jerks, each with a stop, the helmet grinds up and round; the chest
/// rises and squares, both forearms come up with clenched fists, the left one further. It stares.
/// 3.2 s: it lets go. The eyes die, out at 3.5 s, and the weight comes down again, on into the next round. No springing, no swinging on: stone stops where it stops.
sealed class StatueIdle : Motion {
	public StatueIdle() { Length = 3.5f; Frames = new[] { 0, 0, 0, 0, 0, 1, 1 }; Fps = 2; }

	/// All curves count from the moment when it is dead still, so that the sinking runs on smoothly over the seam of the loop.
	const float Still = 2.4f;
	static readonly Curve
		eyeR = new Curve(0.1f, 0, 0.15f, 0.9f, 0.19f, 0.35f, 0.25f, 1, 0.8f, 1, 0.9f, 0.55f, 0.95f, 0.7f, 1.06f, 0),
		eyeL = new Curve(0.14f, 0, 0.21f, 0.6f, 0.24f, 0.45f, 0.3f, 1, 0.84f, 1, 1.02f, 0),
		sink = new Curve(0, -0.45f, 0.14f, -0.45f, 0.52f, 0, 0.8f, 0, 1.55f, -0.95f, 2.4f, -0.3f, 3.2f, -0.45f, 3.5f, -0.45f),
		load = new Curve(0, 0.6f, 0.14f, 0.6f, 0.55f, 0.05f, 0.82f, 0.05f, 1.8f, -0.6f, 3.15f, 0.6f, 3.5f, 0.6f),
		bow = new Curve(0, 3.5f, 0.15f, 3.5f, 0.56f, -3.5f, 0.8f, -3.5f, 1.6f, 6.5f, 2.45f, 1.5f, 3.2f, 3.5f, 3.5f, 3.5f),
		// the helmet's three jerks
		turn = new Curve(0, -9, 0.16f, -9, 0.26f, -2, 0.33f, -2, 0.43f, 6, 0.5f, 6, 0.6f, 13, 0.84f, 13, 1.75f, 4, 3.2f, -9, 3.5f, -9),
		nod = new Curve(0, 6, 0.16f, 6, 0.26f, 2, 0.33f, 2, 0.43f, -2, 0.5f, -2, 0.6f, -6, 0.82f, -6, 1.65f, 8, 2.55f, 3, 3.2f, 6, 3.5f, 6),
		// 0 hanging, 1 clenched and raised
		lift = new Curve(0, 0, 0.18f, 0, 0.36f, 0.5f, 0.43f, 0.55f, 0.62f, 1, 0.8f, 1, 1.4f, -0.1f, 2.2f, 0.05f, 3.1f, 0, 3.5f, 0);

	static float At(Curve c, float t, float late = 0) {
		float u = t - Still - late; while (u < 0) u += 3.5f;
		return c.At(u);
	}

	public override void Pose(Poser p, float t) {
		float side = At(load, t), lean = At(load, t, 0.1f), b = At(bow, t), l = At(lift, t), r = At(lift, t, 0.05f);
		p["body"].Move(side, At(sink, t), 0);
		p["eyeR"].Show = At(eyeR, t); p["eyeL"].Show = At(eyeL, t);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		// the boots are drawn with the shins: these stay upright, only the thighs lean
		p["shinR"].Turn(0, 0, side * -24); p["shinL"].Turn(0, 0, side * -24);
		p["torso"].Turn(At(turn, t, 0.08f) * 0.35f, b, -lean * 6.5f);
		p["head"].Turn(At(turn, t), At(nod, t) - b * 0.4f, lean * 5);

		// the fists hang from the shoulders and follow late
		float hang = At(bow, t, 0.14f), sway = At(load, t, 0.18f);
		p["armL"].Turn(0, -8 - hang - l * 20, 2 + sway * 6 + l * 9); p["foreL"].Turn(0, -12 - l * 48); p["handL"].Turn(0, -l * 14);
		p["armR"].Turn(0, -hang - r * 6, -2 + sway * 6 - r * 11); p["foreR"].Turn(0, -5 - r * 38); p["handR"].Turn(0, -r * 12);
		p["padL"].Turn(0, -l * 5, l * 6 + sway * 2); p["padR"].Turn(0, -r * 3, -r * 6 + sway * 2);
		p["skirt"].Turn(-At(turn, t, 0.18f) * 0.2f, -hang * 0.5f, sway * 2);
	}
}
}
