// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// The wheel at the off hand while its grip is held. The inner ring holds the six quickslots, the outer one every
/// other action of the original that has no button of its own, so that nothing needs a keyboard.
/// Aim and let go to use; pull that hand's trigger on a quickslot to assign it.
public sealed class QuickWheel {
	public struct Entry {
		/// SPDAction name; null for entries of the VR version itself.
		public string Action;
		public string Label;
		/// Takes a turn, or needs the hero to be ready for another reason.
		public bool NeedsReady;
	}
	public const string OpenSettings = "vr:settings", Recentre = "vr:recentre", OnSelf = "vr:self", OpenControls = "vr:controls";

	/// Clockwise from the top. The original's own radial menus, inventory_selector and quickslot_selector, must never be
	/// sent: they capture the cursor and cannot be left with a pointer. This wheel and the quick bag take their place.
	public static readonly Entry[] Outer = {
		new Entry { Action = "tag_attack", Label = "Attack", NeedsReady = true },
		new Entry { Action = "tag_action", Label = "Special", NeedsReady = true },
		new Entry { Action = "tag_loot", Label = "Pick up", NeedsReady = true },
		new Entry { Action = "wait_or_pickup", Label = "Wait here", NeedsReady = true },
		new Entry { Action = OnSelf, Label = "On myself" },
		new Entry { Action = "hero_info", Label = "Hero" },
		new Entry { Action = OpenSettings, Label = "VR options" },
		new Entry { Action = Recentre, Label = "Recentre" },
		new Entry { Action = "journal", Label = "Journal" },
		new Entry { Action = OpenControls, Label = "Controls" },
		new Entry { Action = "tag_resume", Label = "Resume", NeedsReady = true },
		new Entry { Action = "cycle", Label = "Next foe" },
	};

	public const float Distance = 0.4f;    // m from the hand along its ray when opened
	public const float DeadRadius = 0.045f, InnerRadius = 0.13f, OuterRadius = 0.24f;
	const float StickEngage = 0.55f;

	public bool Open { get; private set; }
	/// Centre and heading of the wheel, tracking space. It stands upright, facing the player.
	public Vector3 Centre { get; private set; }
	public Quaternion Rotation { get; private set; } = new Quaternion(0, 0, 0, 1);
	/// Slot 0..slots-1, or slots + index into Outer, or -1.
	public int Selected { get; private set; } = -1;
	/// Pointed-at place on the wheel in metres from its centre, for drawing.
	public Vector2 Cursor { get; private set; }
	int slots;
	bool byStick;

	public void Show(in HandInput hand, Vector3 head, int slotCount) {
		Open = true; Selected = -1; slots = slotCount; byStick = false; Cursor = Vector2.zero;
		Centre = hand.AimOrigin + hand.AimDirection * Distance;
		Vector3 look = Centre - head;
		float flat = Geo.Flat(look).magnitude;
		Rotation = Geo.Euler(-Mathf.Atan2(look.y, Mathf.Max(0.01f, flat)) * Mathf.Rad2Deg, Geo.Heading(look));
	}
	public void Close() { Open = false; Selected = -1; }

	/// Returns true when the selection changed.
	public bool Aim(in HandInput hand) {
		if (!Open) return false;
		int before = Selected;
		Vector3 right = Rotation * new Vector3(1, 0, 0), up = Rotation * new Vector3(0, 1, 0), ahead = Rotation * new Vector3(0, 0, 1);
		if (hand.Stick.magnitude > StickEngage) {
			byStick = true;
			Selected = Sector(hand.Stick, slots);
			Cursor = hand.Stick.normalized * ((DeadRadius + InnerRadius) * 0.5f);
		} else if (hand.Tracked) {
			float facing = Vector3.Dot(hand.AimDirection, ahead);
			if (facing > 0.1f) {
				float t = Vector3.Dot(Centre - hand.AimOrigin, ahead) / facing;
				Vector3 p = hand.AimOrigin + hand.AimDirection * Mathf.Max(0, t) - Centre;
				var c = new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, up));
				// a choice made with the stick stays until the ray is clearly moved
				if (byStick && c.magnitude < InnerRadius) return Selected != before;
				byStick = false;
				Cursor = c;
				float r = c.magnitude;
				Selected = r < DeadRadius ? -1 : r < InnerRadius ? Sector(c, slots)
					: r < OuterRadius * 1.6f ? slots + Sector(c, Outer.Length) : -1;
			}
		}
		return Selected != before;
	}

	/// Sector of a ring with n entries, clockwise, the first one centred at the top.
	public static int Sector(Vector2 v, int n) {
		if (n <= 0) return -1;
		float a = Mathf.Atan2(v.x, v.y) / (2 * Mathf.PI) * n;
		return ((Mathf.RoundToInt(a) % n) + n) % n;
	}
	public static Vector2 Place(int index, int n, float radius) {
		float a = 2 * Mathf.PI * index / n;
		return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * radius;
	}
}
}
