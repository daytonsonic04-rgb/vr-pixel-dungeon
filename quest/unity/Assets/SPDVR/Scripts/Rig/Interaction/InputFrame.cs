// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// One controller for one frame, in tracking space (metres, y up, relative to the rig).
public struct HandInput {
	public bool Tracked;
	public Vector3 Position;
	public Quaternion Rotation;
	/// The pointing ray. The direction is normalised.
	public Vector3 AimOrigin, AimDirection;
	public Vector2 Stick;
	public float Trigger, Grip;      // 0..1
	/// A or X; B or Y.
	public bool Primary, Secondary;
	public bool StickClick;
}

/// Everything the player does in one frame, from whatever device. Sources fill it; nothing downstream knows the device.
public sealed class InputFrame {
	/// Seconds, any origin, never decreasing.
	public float Time, DeltaTime;
	public Vector3 HeadPosition;
	public Quaternion HeadRotation = new Quaternion(0, 0, 0, 1);
	public HandInput Left, Right;
	/// The menu button. It exists only on the left Touch controller, whichever hand is dominant.
	public bool Menu;
	/// Shortcuts of a source with more keys than a controller has. An SPDAction name, or null.
	public string Shortcut;
	/// 0-based quickslot shortcut, or -1.
	public int ShortcutSlot = -1;

	public void Clear() {
		Left = default; Right = default; Menu = false; Shortcut = null; ShortcutSlot = -1;
	}
}

public interface IInputSource {
	/// Fills the frame, including Time and DeltaTime.
	void Read(InputFrame frame);
	/// 0..1 strength for a number of seconds. Sources without motors ignore it.
	void Vibrate(Hand hand, float strength, float seconds);
}

/// Follows an on/off control and tells its edges.
public struct Button {
	public bool Held, Down, Up;
	public float Since;
	/// Set by whoever used this press for something, so that its release or hold does nothing more.
	public bool Used;

	public void Update(bool now, float time) {
		Down = now && !Held;
		Up = !now && Held;
		Held = now;
		if (Down) { Since = time; Used = false; }
	}
	/// Whatever is held now, or was let go now, does nothing more.
	public void Swallow() { Down = Up = false; Used = true; }
	public float HeldFor(float time) => Held ? time - Since : 0;
}

/// An analogue control read as on/off, with separate thresholds so that a finger at rest does not flutter.
public struct AnalogButton {
	public Button State;
	public void Update(float value, float time, float press = 0.55f, float release = 0.35f) =>
		State.Update(State.Held ? value > release : value >= press, time);
}

/// Quaternion and angle helpers that are plain arithmetic, so that logic using them runs outside the engine too.
public static class Geo {
	public static Quaternion YawRotation(float degrees) {
		float h = degrees * Mathf.Deg2Rad * 0.5f;
		return new Quaternion(0, Mathf.Sin(h), 0, Mathf.Cos(h));
	}
	public static Vector3 RotateYaw(Vector3 v, float degrees) {
		float r = degrees * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
		return new Vector3(v.x * c + v.z * s, v.y, v.z * c - v.x * s);
	}
	/// Heading in degrees of a direction: 0 is +z, 90 is +x.
	public static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
	/// Heading of a rotation. Stays sensible when looking straight up or down.
	public static float Heading(Quaternion q) {
		Vector3 f = q * new Vector3(0, 0, 1);
		if (Mathf.Abs(f.y) > 0.9f) {
			Vector3 up = q * new Vector3(0, 1, 0);
			f = f.y > 0 ? -up : up;
		}
		return Heading(f);
	}
	/// Signed smallest turn from a to b, -180..180.
	public static float AngleTo(float a, float b) {
		float d = (b - a) % 360f;
		if (d > 180) d -= 360; else if (d < -180) d += 360;
		return d;
	}
	public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
	public static Quaternion Euler(float pitchDown, float yaw) {
		float p = pitchDown * Mathf.Deg2Rad * 0.5f;
		return YawRotation(yaw) * new Quaternion(Mathf.Sin(p), 0, 0, Mathf.Cos(p));
	}
}
}
