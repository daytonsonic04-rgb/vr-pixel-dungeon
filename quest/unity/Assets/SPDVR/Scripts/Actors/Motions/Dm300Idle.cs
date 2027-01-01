// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// A heavy engine running: the hull shudders on its tracks and now and then settles, the drills turn slowly, the arms hang and sway a little late.
sealed class Dm300Idle : Motion {
	public Dm300Idle() { Glances = true; Length = 2.4f; Frames = new[] { 0, 1 }; Fps = 10; }
	static readonly Curve settle = new Curve(0, 0, 0.5f, 0.5f, 1.1f, -0.25f, 1.6f, 0.35f, 2.4f, 0);

	public override void Pose(Poser p, float t) {
		float shake = Wave.Of(t, Length, 24) * 0.18f;
		p["hull"].Move(0, settle.At(t) + shake, 0);
		p["hull"].Turn(Wave.Of(t, Length) * 2, Wave.Of(t, Length, 2, 0.2f) * 0.8f);
		p["armR"].Turn(0, Wave.Of(t, Length, 1, 0.1f) * 5);
		p["armL"].Turn(0, Wave.Of(t, Length, 1, 0.55f) * 5);
		p["drillR"].Roll += t / Length * 360; p["drillL"].Roll += t / Length * 360;
	}
}
}
