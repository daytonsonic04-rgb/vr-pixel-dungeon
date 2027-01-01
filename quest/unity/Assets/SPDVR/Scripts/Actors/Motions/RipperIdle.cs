// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original (1 0 1 2 at 4 fps, one second): a pent-up bob on bent knees. It sinks a pixel, feet where they are, comes up, and sinks again with skull and hands
/// a pixel further ahead; the open claws are held out in front all the time.
/// Here in 3.2 s: it drops into its knees with the weight on one leg (+x), comes up with the skull cocked to one side and the jaw falling open for a moment, then sinks
/// again on the other leg while trunk, skull and claws creep forwards, about to pounce, and jerks back with clutching claws: not yet. It pants all the while, the shoulders
/// heave after the breath, the arms follow late and out of step, and the long hooks open and curl one after the other, itching to grab. The skull stays level and stares.
sealed class RipperIdle : Motion {
	public RipperIdle() { Length = 3.2f; Frames = new[] { 1, 0, 1, 2 }; Fps = 4; }

	static readonly Curve
		sink = new Curve(0, 0, 0.42f, 1.8f, 0.8f, 1.5f, 1.25f, -0.15f, 1.6f, 0, 2.1f, 1.8f, 2.55f, 2.1f, 2.92f, -0.2f, 3.2f, 0),
		side = new Curve(0, 0, 0.5f, 1, 0.9f, 0.85f, 1.45f, 0, 2.15f, -0.65f, 2.6f, -0.55f, 3.2f, 0),
		creep = new Curve(0, 0, 0.45f, -0.2f, 1.1f, 0, 1.55f, -0.15f, 2.2f, 0.75f, 2.58f, 1, 2.92f, -0.22f, 3.2f, 0), // ahead, 0..1
		cock = new Curve(0, 0, 0.75f, 0, 1, 1, 1.45f, 0.9f, 1.75f, 0, 3.2f, 0),
		gape = new Curve(0, 0, 0.95f, 0, 1.12f, 1, 1.25f, 0.75f, 1.36f, 0.95f, 1.55f, 0, 3.2f, 0),
		grab = new Curve(0, 0, 0.16f, -0.55f, 0.42f, 1, 0.75f, 0, 3.2f, 0), // one hook: opens, curls, lets go
		clutch = new Curve(0, 0, 2.5f, 0, 2.84f, 1, 3.2f, 0); // all of them, as it jerks back

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t >= Length ? t - Length : t); }

	public override void Pose(Poser p, float t) {
		float s = sink.At(t), x = side.At(t), c = creep.At(t), late = Late(creep, t, 0.09f);
		float breath = Wave.Of(t, Length, 3), heave = Wave.Of(t, Length, 3, -0.14f);

		p["hips"].Move(x * 1.3f, -s, c * 1.6f - s * 0.2f);
		p["hips"].Turn(-x * 5, 0, x * 3);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		// the back bends over the sinking hips, then uncoils ahead
		float bow1 = c * 14 - breath * 1.2f, bow2 = s * 1.5f + late * 13 - heave * 2.2f, lean = -x * 5, turn = x * 7;
		p["belly"].Turn(turn * 0.4f, bow1, lean * 0.6f);
		p["chest"].Turn(turn * 0.6f, bow2, lean * 0.4f);
		float w = 1 - breath * 0.05f, b = 1 + heave * 0.06f;
		p["belly"].Size(w, 1, w); p["chest"].Size(b / w, 1, b / w);

		// the skull takes back what the trunk does
		float tilt = cock.At(t), open = gape.At(t);
		p["head"].Size(1 / b, 1, 1 / b);
		p["head"].Turn(-turn + x * 5, -(bow1 + bow2) + 2 * c - open * 7, -lean - x * 3 + tilt * 15);
		p["head"].Move(0, tilt * 0.4f + open * 0.5f - late * 0.3f, late * 0.8f + open * 0.8f - s * 0.15f);
		p["jaw"].Turn(0, open * 22);

		Arm(p, t, "armR", "foreR", "handR", "hookR1", "hookR2", b, bow1 + bow2, heave, 0.1f, 0.3f, 1);
		Arm(p, t, "armL", "foreL", "handL", "hookL1", "hookL2", b, bow1 + bow2, heave, 0.2f, 1.55f, -1);
	}

	void Arm(Poser p, float t, string arm, string fore, string hand, string outer, string inner, float b, float bow, float heave, float by, float itch, int right) {
		float s = Late(sink, t, by), c = Late(creep, t, by), x = Late(side, t, by) * right;
		float sway = Wave.Of(t, Length, 2, right > 0 ? 0.1f : 0.42f);
		float up = -bow * 0.8f + s * 5 - c * 14 + sway * 4, bend = -s * 7 + c * 5 - sway * 3;
		p[arm].Size(1 / b, 1, 1 / b);
		p[arm].Move(0, heave * 0.45f, 0);
		p[arm].Turn(x * 3 + c * 3, up, -s * 3 - heave * 2);
		p[fore].Turn(0, bend);
		p[hand].Turn(c * 4, -up - bend - bow + sway * 3 - c * 4);
		float reach = Late(creep, t, by + 0.05f) * 12;
		p[outer].Turn(reach * 0.5f, Late(grab, t, itch) * 32 + Late(clutch, t, by * 0.3f) * 20 - reach);
		p[inner].Turn(-reach * 0.3f, Late(grab, t, itch + 0.2f) * 32 + Late(clutch, t, by * 0.3f + 0.07f) * 20 - reach);
	}
}
}
