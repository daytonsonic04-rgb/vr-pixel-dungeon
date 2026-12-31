// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Rig.Interaction {

public enum TurnMode { Snap, Smooth }
/// Glide: the view slides from cell to cell; long walks fade out and back in on arrival. Blink: every move is a short
/// fade. Follow: the view stays with the hero at the game's own pace, for players who never feel sick.
public enum MoveMode { Glide, Blink, Follow }

/// Player preferences of this layer. Plain fields so that it can be stored with JsonUtility.
[Serializable]
public sealed class InteractionSettings {
	public bool LeftHanded;
	public TurnMode Turn = TurnMode.Snap;
	public float SnapDegrees = 45;
	public float SmoothTurnSpeed = 110; // degrees per second
	public MoveMode Move = MoveMode.Glide;
	/// 0 none .. 1 strongest.
	public float Vignette = 0.75f;
	/// Raises a seated player to standing eye height.
	public bool Seated;
	public bool SwingToAttack = true;
	/// How fast the weapon hand must move to count, in m/s.
	public float SwingSpeed = 1.6f;
	public float Haptics = 1;
	/// Shortest time between two steps while the stick is held, seconds.
	public float StepRepeat = 0.25f;

	/// Brings values from an old or edited file back into range.
	public void Sanitize() {
		SnapDegrees = Clamp(SnapDegrees, 15, 90, 45);
		SmoothTurnSpeed = Clamp(SmoothTurnSpeed, 30, 240, 110);
		Vignette = Clamp(Vignette, 0, 1, 0.75f);
		SwingSpeed = Clamp(SwingSpeed, 1.2f, 3f, 1.6f);
		Haptics = Clamp(Haptics, 0, 1, 1);
		StepRepeat = Clamp(StepRepeat, 0.12f, 1, 0.25f);
		if (!Enum.IsDefined(typeof(TurnMode), Turn)) Turn = TurnMode.Snap;
		if (!Enum.IsDefined(typeof(MoveMode), Move)) Move = MoveMode.Glide;
	}
	static float Clamp(float v, float lo, float hi, float fallback) =>
		float.IsNaN(v) || float.IsInfinity(v) ? fallback : v < lo ? lo : v > hi ? hi : v;
}
}
