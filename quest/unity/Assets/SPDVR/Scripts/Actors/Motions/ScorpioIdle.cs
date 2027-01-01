// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// It lurks, then bobs: three rounds of the original (0 x8, 1 2 1 2 1 2 at 12 fps) in one calm loop.
/// 0 to 1.8 s: it stands on eight planted legs and breathes, the abdomen a little after the trunk. The tail sways over the back like a cobra, from
/// the root to the bulb, each link later than the one before. The head looks slowly to one side and the other, the jaws work, the right claw
/// opens wide and snaps shut; then the left one, smaller, while the foremost left leg lifts and taps the floor.
/// 1.8 to 3.1 s, the original's own act: three nods, the second small, the third deep. The body drops between its knees and the head bows, while the
/// claws stay on the floor. The tail is first left behind, drawn out long (frame 1), then it curls over in a wave from root to bulb and the
/// sting bobs at the viewer (frame 2). Then all settles back into the sway.
sealed class ScorpioIdle : Motion {
	public ScorpioIdle() { Length = 3.5f; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 1, 2, 1, 2 }; Fps = 12; }

	static readonly string[] tail = { "tail1", "tail2", "tail3", "tail4", "tail5", "tail6" };
	static readonly string[] legs = { "leg1R", "leg2R", "leg3R", "leg4R", "leg1L", "leg2L", "leg3L", "leg4L" },
		shins = { "shin1R", "shin2R", "shin3R", "shin4R", "shin1L", "shin2L", "shin3L", "shin4L" },
		feet = { "foot1R", "foot2R", "foot3R", "foot4R", "foot1L", "foot2L", "foot3L", "foot4L" };
	/// How far each link goes over in a nod, in degrees per px of the dip: mostly at the root, so that the bulb comes forwards more than down.
	static readonly float[] nod = { 4.5f, 2.5f, 1.5f, 0.5f, 0, 0 };
	/// How deep the body is, in px.
	static readonly Curve dip = new Curve(0, 0, 1.68f, 0, 1.8f, -0.35f, 1.98f, 1.5f, 2.2f, 0.1f, 2.36f, 1.1f, 2.56f, -0.1f, 2.76f, 1.6f, 3.1f, -0.2f, 3.5f, 0);
	static readonly Curve look = new Curve(0, 0, 0.4f, 9, 0.85f, 9, 1.25f, -8, 1.65f, -7, 1.95f, 0, 3.5f, 0);
	static readonly Curve openR = new Curve(0, 0, 0.15f, 0, 0.6f, -30, 0.78f, -32, 0.86f, 13, 0.95f, 5, 1.05f, 12, 1.5f, 0, 3.5f, 0);
	static readonly Curve openL = new Curve(0, 0, 0.95f, 0, 1.35f, -22, 1.5f, -23, 1.58f, 12, 1.9f, 4, 2.3f, -8, 2.9f, -3, 3.5f, 0);
	static readonly Curve tap = new Curve(0, 0, 1.1f, 0, 1.22f, 1.5f, 1.32f, 0, 1.42f, 1.1f, 1.52f, 0, 3.5f, 0);
	static readonly Curve jaws = new Curve(0, 0, 0.2f, 16, 0.32f, -4, 0.45f, 14, 0.6f, 0, 1.15f, 0, 1.3f, 18, 1.42f, -4, 1.6f, 0, 1.98f, 20, 2.2f, 0, 2.76f, 24, 3.1f, 0, 3.5f, 0);

	float Late(Curve c, float t, float by) { t -= by; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 2), d = dip.At(t), down = d - 0.35f * breath, bow = d * 1.6f, turn = Wave.Of(t, Length, 1, 0.05f);
		p["trunk"].Move(turn * 0.5f, -down, d * 0.25f);
		p["trunk"].Turn(0, bow, turn * 1.5f);
		p["head"].Turn(look.At(t), Late(dip, t, 0.05f) * 1.8f - 2 * breath, look.At(t) * 0.4f);
		p["fangR"].Turn(jaws.At(t), 0); p["fangL"].Turn(Late(jaws, t, 0.06f), 0);

		Claw(p, "armR", "clawR", "fingerR", openR.At(t), down, bow, turn * 1.5f);
		Claw(p, "armL", "clawL", "fingerL", openL.At(t), down, bow, turn * -1.5f);

		// the sting hangs just above the back: the sway only ever lifts it, and a nod goes forwards from the root while the sting tips up to point ahead
		p["abdomen"].Turn(Wave.Of(t, Length, 1, -0.05f) * 3, Wave.Of(t, Length, 2, -0.12f) * 1.5f - Late(dip, t, 0.06f));
		for (int i = 0; i < 6; i++) {
			float after = Late(dip, t, 0.07f + i * 0.025f), stretch = d - after; // > 0 while the body falls away under the tail
			p[tail[i]].Turn(0, after * nod[i] - stretch * 2.5f - 0.9f * (1 - Wave.Of(t, Length, 1, 0.25f - i * 0.05f)), Wave.Of(t, Length, 1, -i * 0.055f) * 6);
		}
		p["bulb"].Turn(Wave.Of(t, Length, 1, -0.38f) * 12, (Late(dip, t, 0.12f) + Late(dip, t, 0.2f)) * -20 - 2 * (1 - Wave.Of(t, Length, 1, -0.05f)), Wave.Of(t, Length, 1, -0.38f) * -8);

		for (int i = 0; i < 8; i++) p.Plant(legs[i], shins[i], feet[i], 0, i == 4 ? tap.At(t) : 0, i == 4 ? tap.At(t) * 0.5f : 0);
	}

	/// Keeps a claw where it is on the floor while the trunk moves, and opens it.
	static void Claw(Poser p, string arm, string claw, string finger, float open, float down, float bow, float lean) {
		float wide = open < 0 ? -open / 30 : 0;
		p[arm].Move(0, down + bow * 0.06f + lean * 0.05f, 0);
		p[arm].Turn(0, -bow - wide * 15, -lean);
		p[claw].Turn(wide * 10, wide * 4);
		p[finger].Turn(open, 0);
	}
}
}
