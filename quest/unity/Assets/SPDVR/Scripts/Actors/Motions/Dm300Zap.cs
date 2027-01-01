// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Draws itself up, arms spread, then leans in and shudders while the gas pours out of the grille.
sealed class Dm300Zap : Motion {
	public Dm300Zap() { Length = 1; Hit = 0.1f; Frames = new[] { 6, 7, 7, 6 }; Fps = 10; }
	static readonly Curve lean = new Curve(0, 0, 0.1f, -7, 0.25f, 9, 0.6f, 8, 1, 0), lift = new Curve(0, 0, 0.1f, 1.4f, 0.25f, -0.2f, 0.6f, 0, 1, 0), spread = new Curve(0, 0, 0.15f, 14, 0.6f, 11, 1, 0),
		shake = new Curve(0, 0, 0.15f, 0.5f, 0.55f, 0.45f, 0.9f, 0, 1, 0);

	public override void Pose(Poser p, float t) {
		float s = shake.At(t);
		p["hull"].Pitch += lean.At(t); p["hull"].Move(Wave.Free(t, 17) * s, lift.At(t) + Wave.Free(t, 23) * s * 0.5f, 0);
		p["armR"].Turn(spread.At(t), -spread.At(t) * 0.5f); p["armL"].Turn(spread.At(t), -spread.At(t) * 0.5f);
	}
}
}
