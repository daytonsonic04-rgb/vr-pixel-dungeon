// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// The six quickslots as a wheel. It opens when the weapon hand's stick is pressed in, and is aimed by tilting that stick.
/// The original's own radial menus, inventory_selector and quickslot_selector, must never be sent: they capture the cursor and
/// Cannot be left with a pointer. This wheel and the quick bag take their place.
public sealed class QuickWheel {
	/// What the keyboard asks of the VR version itself.
	public const string OpenSettings = "vr:settings";

	public const float Distance = 0.4f;    // m from the hand along its ray when opened
	public const float StickEngage = 0.55f;
	/// Where a tilt ends, and by how many degrees more a neighbour has to be meant.
	const float StickRelax = 0.4f, Sticky = 6;
	/// At most so far from the middle of the view, degrees, and so near to and far from the eyes, metres.
	const float AsideMost = 18, UpDownMost = 14, Nearest = 0.55f, Farthest = 0.75f;

	public bool Open { get; private set; }
	/// Centre and heading of the wheel, tracking space. It stands upright, facing the player.
	public Vector3 Centre { get; private set; }
	public Quaternion Rotation { get; private set; } = new Quaternion(0, 0, 0, 1);
	/// Slot 0..slots-1, or -1.
	public int Selected { get; private set; } = -1;
	int slots;
	bool armed;
	/// The stick is pushed towards one. Once it is not any more, Selected is what was chosen.
	public bool Tilted { get; private set; }

	/// Where the hand points, but always well in view, wherever that is.
	public void ShowItems(in HandInput hand, Vector3 head, Quaternion headRotation, int slotCount) {
		Begin(slotCount);
		Vector3 to = hand.AimOrigin + hand.AimDirection * Distance - head, gaze = headRotation * new Vector3(0, 0, 1);
		float ahead = Geo.Heading(headRotation), level = Pitch(gaze);
		float yaw = ahead + Mathf.Clamp(Geo.AngleTo(ahead, Geo.Heading(to)), -AsideMost, AsideMost);
		float pitch = level + Mathf.Clamp(Pitch(to) - level, -UpDownMost, UpDownMost);
		Centre = head + Geo.Euler(Mathf.Clamp(pitch, -80, 80), yaw) * new Vector3(0, 0, Mathf.Clamp(to.magnitude, Nearest, Farthest));
		Face(head);
	}
	/// Degrees downwards.
	static float Pitch(Vector3 v) => -Mathf.Atan2(v.y, Geo.Flat(v).magnitude) * Mathf.Rad2Deg;

	void Begin(int slotCount) {
		Open = true; Selected = -1; slots = slotCount; armed = Tilted = false;
	}
	void Face(Vector3 head) {
		Vector3 look = Centre - head;
		float flat = Geo.Flat(look).magnitude;
		Rotation = Geo.Euler(-Mathf.Atan2(look.y, Mathf.Max(0.01f, flat)) * Mathf.Rad2Deg, Geo.Heading(look));
	}
	public void Close() { Open = false; Selected = -1; }

	/// Once per frame. Returns true when the selection changed.
	/// A stick that was already pushed when it was pressed in (turning, zooming) has to come to the middle first: otherwise
	/// A press by mistake would drink a potion.
	public bool Tilt(Vector2 stick) {
		if (!Open) return false;
		int before = Selected;
		float push = stick.magnitude;
		if (!armed && push < StickRelax) armed = true;
		if (!armed) return false;
		Tilted = push > (Tilted ? StickRelax : StickEngage);
		if (Tilted) {
			float angle = Mathf.Atan2(stick.x, stick.y) * Mathf.Rad2Deg, each = 360f / Mathf.Max(1, slots);
			if (Selected < 0 || Mathf.Abs(Geo.AngleTo(Selected * each, angle)) > each / 2 + Sticky) Selected = Sector(stick, slots);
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
