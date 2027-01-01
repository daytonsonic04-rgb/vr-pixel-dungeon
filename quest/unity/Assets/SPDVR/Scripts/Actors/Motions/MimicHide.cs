// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original: five seconds a chest like any other, then for one second the lid is a little open and the tongue hangs out.
/// Here: five seconds of nothing at all. Then the lid lifts a finger's breadth, waits, and eases open; the tongue slides out over the rim beside the
/// lock, its tip licks once along the rim and up, and slips back; the lid snaps shut on its heels, bounces once, and it is a chest again.
/// The body is MimicChest (Solids/Mimic.cs); at rest no part may differ from its place, or the chest would give itself away.
sealed class MimicHide : Motion {
	public MimicHide() { Length = 6; Frames = new[] { 1, 1, 1, 1, 1, 2 }; Fps = 1; }

	const float Start = 5;

	// seconds from Start
	/// Degrees the lid is open.
	static readonly Curve open = new Curve(0, 0, 0.1f, 3, 0.16f, 3.4f, 0.32f, 14, 0.5f, 13, 0.66f, 14.5f, 0.74f, 14, 0.84f, 0, 0.885f, 2.2f, 0.93f, 0, 1, 0);
	static readonly Curve whole = new Curve(0, 1, 0.08f, 0, 0.87f, 0, 0.945f, 1);
	/// The lock swings on its loop, late.
	static readonly Curve swing = new Curve(0, 0, 0.12f, 1, 0.3f, 9, 0.44f, 3, 0.6f, 7, 0.76f, 4, 0.84f, 0, 0.89f, 7, 0.945f, 0, 1, 0);
	/// The box gives a little under the lid that falls on it.
	static readonly Curve give = new Curve(0, 0, 0.82f, 0, 0.86f, -0.025f, 0.91f, 0.01f, 0.97f, 0, 1, 0);
	/// How far the tongue is out, 0 to 1.
	static readonly Curve tongue = new Curve(0, 0, 0.18f, 0, 0.38f, 1, 0.62f, 1, 0.78f, 0, 1, 0);
	/// The lick: sideways along the rim, and the tip up.
	static readonly Curve side = new Curve(0, 0, 0.34f, 0, 0.45f, -0.35f, 0.56f, 1, 0.68f, 0, 1, 0);
	static readonly Curve lift = new Curve(0, 0, 0.36f, 0, 0.44f, 0.1f, 0.55f, 1, 0.66f, 0, 1, 0);

	/// Of each link of the tongue as it hangs out: how steeply it points down, and how far from the throat it is.
	static readonly float[] angle, at;
	static MimicHide() { (angle, at) = MimicBody.PeepLinks(); }
	static readonly string[] links = { "tongue1", "tongue2", "tongue3", "tongue4", "tongue5", "tongue6" };

	/// The tongue follows its own way over the rim: how steep that is, this far from the throat.
	static float Steep(float s) {
		if (s <= at[0]) return angle[0];
		for (int i = 1; i < 6; i++) if (s < at[i]) return angle[i - 1] + (angle[i] - angle[i - 1]) * (s - at[i - 1]) / (at[i] - at[i - 1]);
		return angle[5];
	}

	public override void Pose(Poser p, float t) {
		t -= Start;
		if (t <= 0 || t >= 1) return; // a chest
		float o = open.At(t), there = System.Math.Min(1, o / 3); // the teeth come with the first crack and go with the last
		// two halves take the place of the chest in one piece, which shrinks away inside them
		p["low"].Show = p["lid"].Show = p["lock"].Show = t < 0.95f ? 1 : 0;
		p["shut"].Show = whole.At(t);
		p["body"].Squash(1 + give.At(t));
		p["lid"].Pitch -= o;
		p["lock"].Pitch -= swing.At(t);
		p["fangs"].Show = p["teeth"].Show = there;

		float e = tongue.At(t), before = 0;
		if (e <= 0.001f) return;
		p["tongue1"].Move(0, 0, -2 * (1 - e)); p["tongue1"].Size(0.5f + 0.5f * e);
		for (int i = 0; i < 6; i++) {
			ref var j = ref p[links[i]];
			float late = t - i * 0.012f, up = lift.At(late), turn = Steep(at[i] - 7 * (1 - e)) - angle[i];
			if (i > 2) turn -= up * 19 * (i - 2);
			j.Show = System.Math.Min(1, e * 8);
			j.Turn(i > 1 ? side.At(late) * 17 : 0, turn - before);
			before = turn;
		}
	}
}
}
