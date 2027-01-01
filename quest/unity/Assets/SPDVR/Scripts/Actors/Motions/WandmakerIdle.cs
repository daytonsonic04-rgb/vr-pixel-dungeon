// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original: an old gentleman stands quite still and looks round: the chin comes up a pixel, the head goes over to the other side, sinks again,
/// he looks there for a good half second and comes back the same way. Only the head moves; 2.4 s a round: 1.4 s ahead, 0.2 over, 0.6 there, 0.2 back.
/// The same here, by the user's wish (1 January 2027: hands in his pockets, he just looks around, no waving): two rounds, one to each side. Level, never
/// tilted. Both hands are in the coat's pockets all the time. Besides that only a faint breath and a blink.
sealed class WandmakerIdle : Motion {
	public WandmakerIdle() { Glances = true; Length = 4.8f; Frames = new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3, 3, 3, 3, 3, 3, 2, 1 }; Fps = 10; }

	static readonly Curve
		look = new Curve(0, 0, 1.35f, 0, 1.62f, -36, 2.2f, -36, 2.47f, 0, 3.75f, 0, 4.02f, 36, 4.53f, 36, 4.8f, 0),
		chin = new Curve(0, 2, 1.3f, 2, 1.48f, -6, 1.68f, 2, 2.15f, 2, 2.33f, -6, 2.52f, 2, 3.7f, 2, 3.88f, -6, 4.08f, 2, 4.48f, 2, 4.64f, -5, 4.8f, 2),
		blink = new Curve(0, 0, 0.7f, 0, 0.75f, 1, 0.84f, 1, 0.89f, 0, 3.0f, 0, 3.05f, 1, 3.14f, 1, 3.19f, 0, 4.8f, 0);

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 2) * 0.5f + 0.5f;
		p["torso"].Size(1, 1, 1 + breath * 0.02f);
		p["head"].Turn(look.At(t), chin.At(t), 0);
		p["lidR"].Show = p["lidL"].Show = blink.At(t);
		// the hand itself is out of sight in the pocket; the elbows stand out and back
		p["handR"].Show = p["handL"].Show = 0;
		p["armR"].Move(0, breath * 0.1f, 0); p["armL"].Move(0, breath * 0.1f, 0);
		p.Reach("armR", "foreR", "handR", 3.7f, 4.1f, 1.3f); p.Reach("armL", "foreL", "handL", -3.7f, 4.1f, 1.3f);
		p["pocketR"].Show = p["pocketL"].Show = 1;
	}
}
}
