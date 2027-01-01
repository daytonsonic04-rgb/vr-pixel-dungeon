// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

public enum UiHand { Left = 0, Right = 1 }

/// One hand for one frame, in rig space.
public struct UiHandInput {
	public bool Tracked;
	public Vector3 Pos;               // the grip
	public Quaternion Rot;
	public Vector3 RayPos, RayDir;    // aim; RayDir normalised
	public Vector3 Tip;               // finger tip or controller nose, for poking
	public bool Trigger, Grip;        // already debounced
	public Vector2 Stick;
}

/// A sheet that can be pointed at. Coordinates are its own pixels, y down.
public abstract class UiPanel {
	public UiPose Pose = new UiPose(Vector3.zero, Quaternion.identity);
	public PixelSheet Sheet;
	public PxRect Bounds;
	public bool Shown = true;         // drawn and touchable
	public bool Passive;              // never takes input
	public bool Pokeable = true;
	public bool Scrolls;              // the thumbstick scrolls it
	public int ExcludedHand = -1;     // the hand it is worn on
	internal readonly float[] LastDepth = { float.NaN, float.NaN };

	/// False where the ray should pass through.
	public virtual bool Solid(float x, float y) => true;
	public virtual void OnHover(int hand, Vector2 px) { }
	public virtual void OnLeave(int hand) { }
	public virtual void OnDown(int hand, Vector2 px, bool poke) { }
	public virtual void OnDrag(int hand, Vector2 px) { }
	public virtual void OnUp(int hand, Vector2 px) { }
	public virtual void OnCancel(int hand) { }
	/// amount > 0 scrolls down, in the units of the game (one wheel notch = 1).
	public virtual void OnScroll(int hand, Vector2 px, float amount) { }
	/// Called once per frame while a pointer is held down on this panel.
	public virtual void OnHeld(int hand, float dt) { }

	public bool Accepts(int hand) => Shown && !Passive && hand != ExcludedHand;

	/// Pixel under a ray, whether or not it is inside the bounds.
	public virtual bool Project(Vector3 rayPos, Vector3 rayDir, out Vector2 px, out float distance) {
		bool hit = Sheet.Sheet.Raycast(Pose.ToLocal(rayPos), Pose.DirToLocal(rayDir), out var at, out distance);
		px = hit ? Sheet.ToPixels(at) : default;
		return hit;
	}

	/// Pixel nearest to a point and its depth: negative before the panel, positive behind it.
	public Vector2 Touch(Vector3 point, out float depth) {
		var u = Sheet.Sheet.Unroll(Pose.ToLocal(point));
		depth = u.z;
		return Sheet.ToPixels(new Vector2(u.x, u.y));
	}

	public virtual Vector3 PointAt(Vector2 px, float depth = 0) => Pose.ToParent(Sheet.PixelPoint(px.x, px.y, depth));
}

/// Finds what each hand points at or touches, and turns trigger and finger into press, drag and release. A press stays
/// with its panel until it ends, even when the hand leaves it. Pure logic.
public sealed class PointerRouter {
	public const float HoverDepth = 0.05f, ReleaseDepth = 0.012f, TooDeep = 0.12f, MaxPokeSpeed = 1.4f;

	public struct HandState {
		public UiPanel Over;         // hovered or held panel
		public Vector2 Px;
		public float Distance;       // of the hit along the ray
		public bool Held, Poking;
		public bool Near;            // Px comes from the tip, not from the ray; stays so during a press
		public Vector3 Point;        // on the panel, rig space
	}

	public readonly HandState[] Hands = new HandState[2];
	/// (hand, strength 0..1, seconds)
	public Action<int, float, float> Haptic;
	/// How long the stick takes per notch at full deflection.
	public float NotchesPerSecond = 26;

	readonly bool[] trigger = new bool[2];
	readonly float[] scroll = new float[2], scrollWait = new float[2];
	readonly Vector3[] tip = new Vector3[2];
	readonly PointerFilter[] filter = { new PointerFilter(), new PointerFilter() };

	public void Update(in UiHandInput left, in UiHandInput right, List<UiPanel> panels, float dt) {
		UpdateHand(0, left, panels, dt);
		UpdateHand(1, right, panels, dt);
	}

	/// Ends what the hands do, for example when the panels are about to disappear.
	public void CancelAll() {
		for (int h = 0; h < 2; h++) Drop(h);
	}

	/// The thumbstick of this hand scrolls a panel and should do nothing else.
	public bool UsesStick(int h) => Hands[h].Over != null && Hands[h].Over.Scrolls;

	/// The panel is gone or hidden.
	public void Forget(UiPanel p) {
		for (int h = 0; h < 2; h++) if (Hands[h].Over == p) Drop(h);
	}

	void Drop(int h) {
		ref var s = ref Hands[h];
		if (s.Over != null) { if (s.Held) s.Over.OnCancel(h); else s.Over.OnLeave(h); }
		s = default;
		filter[h].Reset();
	}

	void UpdateHand(int h, in UiHandInput input, List<UiPanel> panels, float dt) {
		ref var s = ref Hands[h];
		bool pressedNow = input.Trigger && !trigger[h];
		trigger[h] = input.Trigger;
		if (!input.Tracked) {
			if (s.Over != null) Drop(h);
			for (int i = 0; i < panels.Count; i++) panels[i].LastDepth[h] = float.NaN;
			return;
		}
		if (s.Over != null && !s.Over.Accepts(h)) Drop(h);

		// ---- a press in progress
		if (s.Held) {
			var p = s.Over;
			if (s.Poking) {
				var px = p.Touch(input.Tip, out float depth);
				p.LastDepth[h] = depth;
				if (depth > TooDeep) { p.OnCancel(h); Clear(h); return; }
				px = filter[h].Apply(Clamp(px, p.Bounds), dt);
				if (depth < -ReleaseDepth) { p.OnUp(h, s.Px); s.Held = s.Poking = false; }
				else { s.Px = px; s.Point = p.PointAt(px); p.OnDrag(h, px); p.OnHeld(h, dt); }
			} else {
				// a hand that goes through a sheet meanwhile does not poke it on release
				for (int i = 0; i < panels.Count; i++) panels[i].LastDepth[h] = float.NaN;
				if (s.Near) {
					s.Px = filter[h].Apply(Clamp(p.Touch(input.Tip, out _), p.Bounds), dt);
					s.Point = p.PointAt(s.Px);
				}
				// a ray that no longer meets the sheet keeps its last position
				else if (p.Project(input.RayPos, input.RayDir, out var px, out float dist)) {
					s.Px = filter[h].Apply(Clamp(px, p.Bounds), dt);
					s.Distance = dist;
					s.Point = p.PointAt(s.Px);
				}
				if (!input.Trigger) { p.OnUp(h, s.Px); s.Held = false; }
				else { p.OnDrag(h, s.Px); p.OnHeld(h, dt); }
			}
			return;
		}

		// ---- the finger
		UiPanel touched = null, pushed = null;
		Vector2 touchPx = default;
		float nearest = float.MaxValue, pushDepth = -1;
		// a sword swing through the toolbar is not a button press
		bool calm = dt > 0 && (input.Tip - tip[h]).sqrMagnitude < MaxPokeSpeed * MaxPokeSpeed * dt * dt;
		tip[h] = input.Tip;
		for (int i = 0; i < panels.Count; i++) {
			var p = panels[i];
			if (!p.Accepts(h) || !p.Pokeable) { p.LastDepth[h] = float.NaN; continue; }
			var px = p.Touch(input.Tip, out float depth);
			float before = p.LastDepth[h];
			p.LastDepth[h] = depth;
			if (!p.Bounds.Contains(px.x, px.y) || !p.Solid(px.x, px.y)) continue;
			// pushing through from the front; of several sheets the first one on the way counts, which is now the deepest
			if (calm && before < 0 && depth >= 0 && depth < TooDeep && depth > pushDepth) {
				pushed = p; touched = p; touchPx = px; pushDepth = depth;
			} else if (depth > -HoverDepth && depth < TooDeep && pushed == null && Mathf.Abs(depth) < nearest) {
				touched = p; touchPx = px; nearest = Mathf.Abs(depth);
			}
		}
		if (touched != null) {
			Enter(h, touched);
			s.Poking = false;
			if (!s.Near) filter[h].Reset(); // no gliding over from where the ray was
			s.Near = true;
			s.Px = filter[h].Apply(touchPx, dt);
			s.Distance = 0;
			s.Point = touched.PointAt(s.Px);
			if (pushed != null) {
				filter[h].Reset();
				s.Px = filter[h].Apply(touchPx, dt);
				s.Held = s.Poking = true;
				touched.OnDown(h, s.Px, true);
				Haptic?.Invoke(h, 0.5f, 0.02f);
			} else if (pressedNow) {
				s.Held = true;
				touched.OnDown(h, s.Px, false);
				Haptic?.Invoke(h, 0.35f, 0.015f);
				return;
			} else touched.OnHover(h, s.Px);
			Scroll(h, input, dt);
			return;
		}

		// ---- the ray
		UiPanel best = null;
		Vector2 bestPx = default;
		float bestDist = float.MaxValue;
		for (int i = 0; i < panels.Count; i++) {
			var p = panels[i];
			if (!p.Accepts(h)) continue;
			if (!p.Project(input.RayPos, input.RayDir, out var px, out float dist) || dist >= bestDist) continue;
			if (!p.Bounds.Contains(px.x, px.y) || !p.Solid(px.x, px.y)) continue;
			best = p; bestPx = px; bestDist = dist;
		}
		// a trigger pulled in the world and dragged over a panel belongs to the world
		if (best == null || (input.Trigger && !pressedNow)) {
			if (s.Over != null) Drop(h);
			return;
		}
		Enter(h, best);
		s.Near = false;
		s.Px = filter[h].Apply(bestPx, dt);
		s.Distance = bestDist;
		s.Point = best.PointAt(s.Px);
		if (pressedNow) {
			s.Held = true;
			best.OnDown(h, s.Px, false);
			Haptic?.Invoke(h, 0.35f, 0.015f);
		} else {
			best.OnHover(h, s.Px);
			Scroll(h, input, dt);
		}
	}

	void Clear(int h) { Hands[h] = default; filter[h].Reset(); }

	void Enter(int h, UiPanel p) {
		ref var s = ref Hands[h];
		if (s.Over == p) return;
		if (s.Over != null) s.Over.OnLeave(h);
		filter[h].Reset();
		s.Over = p;
	}

	void Scroll(int h, in UiHandInput input, float dt) {
		if (!Hands[h].Over.Scrolls) return;
		float y = input.Stick.y;
		if (Mathf.Abs(y) < 0.25f || Mathf.Abs(y) < Mathf.Abs(input.Stick.x)) { scroll[h] = 0; scrollWait[h] = 0; return; }
		float v = (Mathf.Abs(y) - 0.25f) / 0.75f * Mathf.Sign(y);
		scroll[h] -= v * NotchesPerSecond * dt;
		scrollWait[h] -= dt;
		if (scrollWait[h] > 0) return;
		scrollWait[h] = 1f / 30f;
		Hands[h].Over.OnScroll(h, Hands[h].Px, scroll[h]);
		scroll[h] = 0;
	}

	static Vector2 Clamp(Vector2 p, in PxRect r) =>
		new Vector2(Mathf.Clamp(p.x, r.X + 0.5f, r.Right - 0.5f), Mathf.Clamp(p.y, r.Y + 0.5f, r.Bottom - 0.5f));
}

/// Sends what happens on parts of the game's surface to the game. Small tremors during a press are held back, so that
/// a tap is a tap and a long press is not taken for a drag.
public sealed class SurfacePointer {
	public IGameInput Game;
	public float RayStill = 10, PokeStill = 16; // surface pixels
	public bool Any => down[0] || down[1];
	/// While the game's menu at a cell is open: hovering outside this rectangle is kept from the game, which would close
	/// the menu, for there a mouse that leaves it means that. A ray or a finger often leaves it on its way.
	public bool Fenced;
	public PxRect Fence;
	const float FenceEdge = 2;

	readonly bool[] down = new bool[2], moved = new bool[2], hovering = new bool[2];
	readonly Vector2[] start = new Vector2[2], last = new Vector2[2];
	readonly float[] still = new float[2];
	Vector2 hoverSent = new Vector2(-1, -1);
	int lead = 1;

	public void Hover(int hand, Vector2 px) {
		hovering[hand] = true;
		if (hand != lead) { if (hovering[lead] || down[lead]) return; lead = hand; }
		if (Fenced && !new PxRect(Fence.X + FenceEdge, Fence.Y + FenceEdge, Fence.W - 2 * FenceEdge, Fence.H - 2 * FenceEdge).Contains(px.x, px.y)) return;
		if ((px - hoverSent).sqrMagnitude < 0.25f) return;
		hoverSent = px;
		Game?.Pointer(PointerPhase.Hover, px.x, px.y, hand);
	}

	public void Leave(int hand) {
		if (!hovering[hand]) return;
		hovering[hand] = false;
		if (hand != lead) return;
		if (hovering[1 - hand]) { lead = 1 - hand; return; }
		if (Fenced) return;
		hoverSent = new Vector2(-1000, -1000);
		Game?.Pointer(PointerPhase.Hover, -1000, -1000, hand); // closes the tooltip
	}

	/// Closes the menu at a cell, as a mouse leaving it does.
	public void LeaveFence() {
		// the game moves points outside the surface to its edge: take a corner that the menu does not cover
		hoverSent = Fence.Contains(0.5f, 0.5f) ? new Vector2(100000, 100000) : new Vector2(-1000, -1000);
		Game?.Pointer(PointerPhase.Hover, hoverSent.x, hoverSent.y, lead);
	}

	public void Down(int hand, Vector2 px, bool poke) {
		lead = hand;
		down[hand] = true; moved[hand] = false;
		start[hand] = last[hand] = px;
		still[hand] = poke ? PokeStill : RayStill;
		Game?.Pointer(PointerPhase.Down, px.x, px.y, hand);
	}

	public void Drag(int hand, Vector2 px) {
		if (!down[hand]) return;
		if (!moved[hand]) {
			if ((px - start[hand]).sqrMagnitude < still[hand] * still[hand]) return;
			moved[hand] = true;
		}
		if ((px - last[hand]).sqrMagnitude < 0.25f) return;
		last[hand] = px;
		Game?.Pointer(PointerPhase.Move, px.x, px.y, hand);
	}

	public void Up(int hand, Vector2 px) {
		if (!down[hand]) return;
		down[hand] = false;
		if (!moved[hand]) px = start[hand];
		Game?.Pointer(PointerPhase.Up, px.x, px.y, hand);
	}

	public void Cancel(int hand) {
		hovering[hand] = false;
		if (!down[hand]) return;
		down[hand] = false;
		Game?.Pointer(PointerPhase.Cancel, last[hand].x, last[hand].y, hand);
	}
}
}
