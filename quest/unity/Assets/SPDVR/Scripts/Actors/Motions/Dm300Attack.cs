// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Rears back with the right drill cocked, rams it forward with the whole hull behind it, then the left one, as the original's two punches.
sealed class Dm300Attack : Motion {
	public Dm300Attack() { Length = 0.95f; Hit = 0.2f; Frames = new[] { 3, 4, 5 }; Fps = 15; }
	static readonly Curve right = new Curve(0, 0, 0.09f, -4, 0.2f, 9, 0.27f, 8.5f, 0.45f, -2, 0.95f, 0), left = new Curve(0, 0, 0.2f, -3.5f, 0.32f, -4, 0.43f, 9, 0.52f, 8.5f, 0.95f, 0),
		twist = new Curve(0, 0, 0.09f, 9, 0.2f, -16, 0.28f, -13, 0.43f, 16, 0.52f, 13, 0.95f, 0), bow = new Curve(0, 0, 0.09f, -6, 0.2f, 9, 0.3f, 3, 0.43f, 9, 0.55f, 6, 0.8f, -1.5f, 0.95f, 0),
		ahead = new Curve(0, 0, 0.09f, -1.5f, 0.2f, 2.5f, 0.3f, 1.2f, 0.43f, 2.5f, 0.55f, 2, 0.95f, 0), spin = new Curve(0, 0, 0.15f, 260, 0.55f, 1100, 0.95f, 1440);

	public override void Pose(Poser p, float t) {
		p["hull"].Turn(twist.At(t), bow.At(t)); p["hull"].Z += ahead.At(t);
		float r = right.At(t), l = left.At(t);
		p["armR"].Z += r; p["armR"].Pitch -= r * 1.6f; p["armL"].Z += l; p["armL"].Pitch -= l * 1.6f;
		p["drillR"].Roll += spin.At(t); p["drillL"].Roll += spin.At(t);
	}
}
}
