// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Lurking on eight planted legs. The fat abdomen swells and sinks twice and bobs a little late at the waist; the hull sinks and rises between the knees and leans
/// to one side and back. First half: with the weight off it, one front leg lifts, feels ahead, taps, feels once more and is put down, the head turned after it; the
/// other one only twitches, later. Second half, the original's act (frame 1, at the same moments of its clock): the fangs spread, snap shut in the middle twice,
/// quickly one after the other, each with a jerk of jaws, head and body, and slowly open again; then the spinneret twitches. Caps wobble late, each in its own rhythm.
/// Half of the spiders (Seed) do all this with the other side.
sealed class SpinnerIdle : Motion {
	public SpinnerIdle() { Length = 3.2f; Frames = new[] { 0, 0, 0, 0, 0, 1, 0, 1 }; Fps = 10; }

	// the feeling leg: up, ahead, outwards; the twitch of the other
	static readonly Curve up = new Curve(0.15f, 0, 0.42f, 3.8f, 0.62f, 3.2f, 0.76f, 0.2f, 0.82f, 0.2f, 0.98f, 2.3f, 1.12f, 0.2f, 1.18f, 0.2f, 1.34f, 1.3f, 1.55f, 0),
		ahead = new Curve(0.15f, 0, 0.42f, 1.2f, 0.66f, 2.6f, 0.82f, 2.2f, 1, 2.4f, 1.18f, 1.9f, 1.55f, 0), aside = new Curve(0.15f, 0, 0.5f, 0.8f, 0.82f, -0.7f, 1.14f, 1, 1.55f, 0),
		twitch = new Curve(1.5f, 0, 1.6f, 1.2f, 1.68f, 0.5f, 1.75f, 0.9f, 1.88f, 0),
		look = new Curve(0, 0, 0.2f, 0, 0.55f, 9, 0.9f, 10, 1.2f, 7, 1.5f, 7, 1.72f, -5, 1.95f, 0, 3.2f, 0), rear = new Curve(0, 0, 0.1f, 0, 0.45f, -3.5f, 0.8f, -1.5f, 1, -2.5f, 1.55f, 0, 3.2f, 0);
	// the fangs: degrees to the middle; the jerk that goes through jaws, head and body
	static readonly Curve fangs = new Curve(0, 0, 1.6f, 0, 2.02f, -19, 2.08f, -19, 2.13f, 16.5f, 2.18f, 16.5f, 2.24f, -13, 2.27f, -13, 2.32f, 16.5f, 2.42f, 16.5f, 2.95f, -2, 3.2f, 0),
		jerk = new Curve(1.6f, 0, 2.04f, -0.6f, 2.14f, 1, 2.25f, -0.2f, 2.34f, 1.1f, 2.5f, 0.3f, 2.9f, 0), spin = new Curve(2.5f, 0, 2.6f, 1, 2.69f, -0.6f, 2.78f, 0.7f, 2.95f, 0);

	public override void Pose(Poser p, float t) {
		int a = p.Seed < 0.5f ? 4 : 0; float side = a == 0 ? 1 : -1; // the leg that feels, and where it is
		float breath = Wave.Of(t, Length, 2, -0.25f), late = Wave.Of(t, Length, 2, -0.4f), shift = Wave.Of(t, Length, 1, -0.02f), j = jerk.At(t);

		ref var hull = ref p["hull"];
		hull.Move(-1.1f * side * shift, -0.35f + breath * 0.35f - j * 0.25f, j * 0.45f);
		hull.Turn(look.At(t) * 0.2f * side, rear.At(t) + j * 1.5f, -3 * side * shift);

		p["abdomen"].Size(1.03f + breath * 0.05f, 1.03f + breath * 0.065f, 1.02f + breath * 0.035f);
		p["abdomen"].Turn(-2.5f * side * Wave.Of(t, Length, 1, -0.12f), late * 3 - rear.At(t) * 0.6f + jerk.At(t - 0.07f) * 3);
		p["spinneret"].Turn(spin.At(t) * 14, late * 4 - spin.At(t) * 16);

		p["head"].Turn(look.At(t) * side, late * -1.5f + j * 5, look.At(t) * 0.3f * side);
		float f = fangs.At(t);
		p["jawR"].Turn(-f * 0.3f, -j * 7); p["jawL"].Turn(-f * 0.3f, -j * 7);
		float idle = Wave.Of(t, Length, 2, 0.1f) * 1.5f;
		p["fangR"].Turn(0, -j * 4, f + idle * 0.5f); p["fangL"].Turn(0, -jerk.At(t - 0.01f) * 4, f - idle * 0.5f);

		SpinnerLegs.PlantAll(p);
		SpinnerLegs.Plant(p, a, aside.At(t) * side, up.At(t), ahead.At(t));
		SpinnerLegs.Plant(p, 4 - a, 0, twitch.At(t), twitch.At(t) * 0.5f);

		if (!p.Has("cap1")) return;
		p["cap1"].Turn(0, Wave.Of(t, Length, 2, -0.5f) * 7 - jerk.At(t - 0.12f) * 9, Wave.Of(t, Length, 1, -0.2f) * 6);
		p["cap2"].Turn(0, Wave.Of(t, Length, 3, 0.3f) * 6 - jerk.At(t - 0.08f) * 11, Wave.Of(t, Length, 2, -0.35f) * 8);
		p["cap3"].Turn(0, Wave.Of(t, Length, 4, 0.1f) * 6 - jerk.At(t - 0.17f) * 13, Wave.Of(t, Length, 3, 0.55f) * 8);
	}
}
}
