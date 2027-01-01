// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original sits (frame 0) and every two seconds quickly turns its head to the other side for half a second (frame 1); paws, body and tail keep still.
/// The same here, by the user's wish (1 January 2027: no hopping, nothing with the paws, they just look around): it sits still and only the head turns,
/// quickly, as in the original: ahead, to one side, ahead, to the other side. Level, never tilted. Besides that only a faint breath and a blink.
sealed class RatIdle : Motion {
	public RatIdle() { Glances = true; Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 0, 1 }; Fps = 2; }

	static readonly Curve
		look = new Curve(0, 0, 1.3f, 0, 1.46f, -38, 2.0f, -38, 2.16f, 0, 3.3f, 0, 3.46f, 38, 3.84f, 38, 4, 0),
		blink = new Curve(0, 0, 0.6f, 0, 0.64f, 1, 0.72f, 1, 0.76f, 0, 4, 0);

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 3) * 0.5f + 0.5f;
		p["chest"].Size(1 + breath * 0.025f, 1, 1 + breath * 0.03f);
		p["head"].Turn(look.At(t), 0, 0);
		p["lids"].Show = blink.At(t);
	}
}
}
