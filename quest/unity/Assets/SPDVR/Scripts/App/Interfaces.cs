// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.App {

// The contracts between areas. Get them with GameContext.Get<T>() in GameSystem.Start.

public enum Hand { Left = 0, Right = 1 }

public struct ButtonState {
	public bool Held, Down, Up; // Down and Up are true for one frame
	public float HeldFor;       // seconds
	public void Set(bool held, float dt) {
		Down = held && !Held;
		Up = !held && Held;
		HeldFor = held ? (Down ? 0 : HeldFor + dt) : HeldFor;
		Held = held;
	}
}

/// One hand (or its desktop stand-in) in this frame. Poses and velocities are in Unity world space.
public sealed class HandState {
	public bool Tracked;
	public Vector3 Position;    // grip
	public Quaternion Rotation = Quaternion.identity;
	public Vector3 AimPosition; // pointing pose, forward is the ray
	public Quaternion AimRotation = Quaternion.identity;
	public Vector3 Velocity, AngularVelocity; // relative to the rig, so walking and teleporting add nothing
	public Vector2 Stick;
	public float TriggerValue, GripValue;
	public ButtonState Trigger, Grip, Primary, Secondary, StickClick, Menu; // Primary = A or X, Secondary = B or Y
	public Ray Ray => new Ray(AimPosition, AimRotation * Vector3.forward);
}

/// The player's body. Provided by the Rig area.
public interface IRig {
	/// True with a headset, false with the mouse and keyboard fallback.
	bool IsXR { get; }
	/// Move and turn this to move the player. Its origin is the floor under the centre of the play space.
	Transform Root { get; }
	Camera Camera { get; }
	/// Head height above the floor of the play space, metres.
	float EyeHeight { get; }
	HandState Left { get; }
	HandState Right { get; }
	/// Follows the hand's grip pose; parent held things here.
	Transform Anchor(Hand hand);
	void Haptic(Hand hand, float strength, float seconds);
	/// While set, the rig leaves the camera alone (screenshots, cut scenes).
	bool CameraOverride { get; set; }
}

public enum ViewMode { FirstPerson, Diorama }

/// Where the level is. Provided by World/WorldSpace.cs.
public interface IWorldSpace {
	/// 1 local unit = 1 cell; x right, z = -(row). Parent level geometry, characters and effects here.
	Transform Root { get; }
	ViewMode Mode { get; set; }
	/// Metres per cell in the current mode.
	float CellSize { get; }
	/// Fired after the mode changed.
	Net.Signal ModeChanged { get; }
}

public struct UiHit {
	public Vector2 Pixel;   // UI surface pixels, y down
	public Vector3 Point;   // Unity world space
	public float Distance;
}

/// Finds which panel a ray points at. Provided by the UI area.
public interface IUiPicker { bool Pick(Ray ray, out UiHit hit); }
}
