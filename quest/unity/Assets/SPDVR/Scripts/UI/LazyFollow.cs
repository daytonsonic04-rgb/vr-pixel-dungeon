// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.UI {

/// Follows the head only when it really moved away, so panels stand perfectly still while the player reads them.
/// Yaw in degrees and position in rig space.
public sealed class LazyFollow {
	public float YawDeadZone = 32, DistanceDeadZone = 0.14f;
	public float SmoothTime = 0.28f;
	/// The head must stay outside the dead zone this long before anything moves.
	public float Patience = 0;

	public float Yaw { get; private set; }
	public Vector3 Pos { get; private set; }
	public bool Moving { get; private set; }

	float yawSpeed, waited;
	Vector3 speed;
	bool placed;

	public void Snap(float headYaw, Vector3 headPos) {
		Yaw = Wrap(headYaw); Pos = headPos;
		yawSpeed = 0; speed = Vector3.zero; waited = 0;
		Moving = false; placed = true;
	}

	/// Turned at once, as by a stick.
	public void Turn(float degrees) { if (placed) { Yaw = Wrap(Yaw + degrees); Moving = false; waited = 0; yawSpeed = 0; } }

	/// Forgets the place; the next Update snaps.
	public void Clear() { placed = false; }

	/// True when the pose changed.
	public bool Update(float headYaw, Vector3 headPos, float dt) {
		if (!placed) { Snap(headYaw, headPos); return true; }
		float dy = Wrap(headYaw - Yaw);
		Vector3 dp = headPos - Pos;
		if (!Moving) {
			bool away = Mathf.Abs(dy) > YawDeadZone || dp.sqrMagnitude > DistanceDeadZone * DistanceDeadZone;
			waited = away ? waited + dt : 0;
			if (!away || waited < Patience) return false;
			Moving = true;
		}
		if (dt <= 0) return false;
		Yaw = Wrap(Yaw + Damp(dy, ref yawSpeed, dt));
		Vector3 move = new Vector3(Damp(dp.x, ref speed.x, dt), Damp(dp.y, ref speed.y, dt), Damp(dp.z, ref speed.z, dt));
		Pos += move;
		if (Mathf.Abs(Wrap(headYaw - Yaw)) < 1.5f && (headPos - Pos).sqrMagnitude < 0.0004f) {
			Moving = false; waited = 0; yawSpeed = 0; speed = Vector3.zero;
		}
		return true;
	}

	/// Step of a critically damped spring towards an offset; stable for any dt.
	float Damp(float offset, ref float v, float dt) {
		float w = 2f / SmoothTime, e = Mathf.Exp(-w * dt);
		float x = -offset;                 // current minus target
		float c = v + w * x;
		float nx = (x + c * dt) * e;
		v = (v - w * c * dt) * e;
		return nx - x;
	}

	public static float Wrap(float a) { a %= 360f; return a > 180f ? a - 360f : a <= -180f ? a + 360f : a; }
}

/// One-euro filter: steady when slow, immediate when fast. For pointer positions in pixels.
public sealed class PointerFilter {
	public float MinCutoff = 2.2f, Beta = 0.012f;
	Vector2 value, speed;
	bool has;

	public void Reset() { has = false; }

	public Vector2 Apply(Vector2 raw, float dt) {
		if (!has || dt <= 0) { if (!has) { value = raw; speed = Vector2.zero; has = true; } return value; }
		Vector2 v = (raw - value) / dt;
		speed += (v - speed) * Alpha(1f, dt);
		float cutoff = MinCutoff + Beta * speed.magnitude;
		value += (raw - value) * Alpha(cutoff, dt);
		return value;
	}

	static float Alpha(float cutoff, float dt) { float tau = 1f / (2f * Mathf.PI * cutoff); return 1f / (1f + tau / dt); }
}
}
