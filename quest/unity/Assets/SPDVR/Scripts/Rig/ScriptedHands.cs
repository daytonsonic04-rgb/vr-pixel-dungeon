// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using UnityEngine;

namespace SPDVR.Rig {

/// Two controllers that a test script holds. Poses are in tracking space, as a headset reports them.
public sealed class ScriptedHands {
	public struct One {
		public Vector3 Position;
		public Quaternion Rotation;
		public Vector2 Stick;
		public bool Trigger, Grip, Primary, Secondary, StickClick, Menu;
	}
	/// Left, right.
	public readonly One[] Hands = {
		new One { Position = new Vector3(-0.2f, 1.0f, 0.25f), Rotation = Quaternion.Euler(30, 0, 0) },
		new One { Position = new Vector3(0.22f, 1.15f, 0.35f), Rotation = Quaternion.Euler(20, 0, 0) }
	};
	readonly Vector3[] last = new Vector3[2];
	bool began;

	internal void Read(int i, HandState h, Transform space, Transform anchor, float dt) {
		ref One o = ref Hands[i];
		if (!began) { last[0] = Hands[0].Position; last[1] = Hands[1].Position; began = true; }
		h.Tracked = true;
		h.Velocity = dt > 0 ? space.TransformVector(o.Position - last[i]) / dt : Vector3.zero;
		last[i] = o.Position;
		anchor.localPosition = o.Position; anchor.localRotation = o.Rotation;
		h.Position = h.AimPosition = space.TransformPoint(o.Position);
		h.Rotation = h.AimRotation = space.rotation * o.Rotation;
		h.Stick = o.Stick;
		h.TriggerValue = o.Trigger ? 1 : 0; h.GripValue = o.Grip ? 1 : 0;
		h.Trigger.Set(o.Trigger, dt); h.Grip.Set(o.Grip, dt);
		h.Primary.Set(o.Primary, dt); h.Secondary.Set(o.Secondary, dt);
		h.StickClick.Set(o.StickClick, dt); h.Menu.Set(o.Menu, dt);
	}
}
}
