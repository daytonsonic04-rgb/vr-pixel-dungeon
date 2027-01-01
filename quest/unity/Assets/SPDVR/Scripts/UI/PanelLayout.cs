// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// What a panel is fixed to.
public enum UiAnchor : byte { Hud, Window, Wrist }

/// Where one region of the surface goes. Angles are relative to the anchor's yaw, distance is from the head.
public struct PanelPlacement {
	public RegionKind Kind;
	public int Id;
	public PxRect Px;
	public UiAnchor Anchor;
	public float Yaw, Pitch, Distance;
	public Vector2 Ref;    // surface pixel at the anchor point
	public float Mpp;      // metres per surface pixel
	public float Radius;   // curve, 0 = flat
	public int Order;      // drawing order, higher in front
	public bool Locked; // fixed to the head like the mini map, not hanging in the room
	public bool SeeThrough; // transparent pixels let the ray pass to the world
	public bool Passive;   // never takes input
	/// Regions lying over this one, whose pixels are cut out.
	public int CoverFrom;
}

/// Turns the game's list of regions into places around the player. Pure logic.
public sealed class PanelLayout {
	public const float WindowPitch = -5f;

	public float Distance = 1.3f;     // of windows, metres
	public float Size = 1f;           // user scale
	public bool LeftHanded;           // mirrors the sides
	public bool Diorama;              // keeps the space over the table free

	public readonly List<PanelPlacement> Panels = new List<PanelPlacement>(16);
	public bool HasWindow { get; private set; }
	/// Something stands in the middle: a window, a menu at a cell, the buttons after death.
	public bool HasFront { get; private set; }
	/// The game's menu for a cell or item is open. It goes away as soon as the pointer is seen outside of it.
	public bool HasMenu { get; private set; }
	public PxRect Menu { get; private set; }
	/// Everything that lies over other panels, back to front, see PanelPlacement.CoverFrom.
	public readonly List<PxRect> Covers = new List<PxRect>(8);

	/// Angle the full surface width takes up.
	public float SurfaceDegrees => 56f * Size;

	public static float MppFor(float degrees, float distance, int surfaceW) =>
		2f * distance * Mathf.Tan(Mathf.Min(degrees, 110f) * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, surfaceW);

	public void Build(List<UiRegion> regions, int surfaceW, int surfaceH, bool inGame) {
		Panels.Clear(); Covers.Clear(); HasWindow = HasFront = HasMenu = false;
		if (surfaceW <= 0 || surfaceH <= 0) return;
		if (!inGame) {
			// menus: the whole surface, whatever regions there are
			float d = Mathf.Max(1.6f, Distance * 1.4f);
			var p = new PanelPlacement {
				Kind = RegionKind.Full, Id = 0, Px = new PxRect(0, 0, surfaceW, surfaceH), Anchor = UiAnchor.Window,
				Pitch = -2f, Distance = d, Ref = new Vector2(surfaceW * 0.5f, surfaceH * 0.5f),
				Mpp = MppFor(SurfaceDegrees, d, surfaceW), Radius = d * 1.15f, Order = 10
			};
			Panels.Add(p);
			HasWindow = HasFront = true;
			return;
		}
		for (int i = 0; i < regions.Count; i++) {
			var r = regions[i];
			if (IsFront(r) && r.W > 0 && r.H > 0) Covers.Add(Clip(r, surfaceW, surfaceH));
		}
		Centre(regions, surfaceW, surfaceH);
		Zoom(regions, surfaceW, surfaceH);
		for (int i = 0; i < regions.Count; i++)
			if (regions[i].Kind == RegionKind.Toolbar && regions[i].H > 0) {
				float mpp = MppFor(BarDegrees * Mathf.Min(Size, 1.25f), BarDistance, surfaceW);
				barUp = Mathf.Atan(regions[i].H * mpp / BarDistance) * Mathf.Rad2Deg; barWide = regions[i].W * mpp;
			}
		int front = 0, hud = 0;
		for (int i = 0; i < regions.Count; i++) {
			var r = regions[i];
			var px = Clip(r, surfaceW, surfaceH);
			if (r.W <= 0 || r.H <= 0 || px.W <= 0 || px.H <= 0) continue;
			var p = new PanelPlacement { Kind = r.Kind, Id = r.Id, Px = px };
			if (IsFront(r)) {
				front++;
				HasFront = true;
				if (r.ClassName == "RightClickMenu") { HasMenu = true; Menu = px; }
				HasWindow |= r.Kind == RegionKind.Window;
				p.Anchor = UiAnchor.Window;
				p.CoverFrom = front;
				// each next one a little nearer and smaller by the same share, so it covers exactly the cut-out below it
				float d = Mathf.Max(0.4f, Distance - 0.03f * (front - 1));
				p.Pitch = WindowPitch;
				p.Distance = d;
				p.Ref = middle;
				p.Mpp = MppFor(SurfaceDegrees, d, surfaceW) * zoom;
				p.Radius = d * 1.6f;
				p.Order = 40 + 2 * front;
				p.SeeThrough = r.Kind == RegionKind.Other;
				Panels.Add(p);
				continue;
			}
			if (r.Kind == RegionKind.Log) { p.Px = px = AboveStatus(px, regions); if (px.H <= 0) continue; }
			if (!PlaceHud(r.Kind, ref p, surfaceW, surfaceH)) continue;
			if (Covered(px)) continue;
			p.Order = p.Anchor == UiAnchor.Wrist ? 38 : 10 + hud++;
			Panels.Add(p);
		}
		// a message of the game lies over the end of the log on the surface and hangs elsewhere here: no scrap of it in the log
		if (front == 0)
			for (int i = 0; i < Panels.Count; i++) {
				var p = Panels[i];
				if (p.Kind != RegionKind.Toast) continue;
				Covers.Add(new PxRect(p.Px.X - 1, p.Px.Y - 1, p.Px.W + 2, p.Px.H + 2)); // its soft edge too
				p.CoverFrom = int.MaxValue;
				Panels[i] = p;
			}
		PlaceTips(regions, surfaceW, surfaceH);
	}

	/// How visible the log stays with the wrist's panel, which is wide and low, that many degrees away from its text.
	public static float LogBehindWrist(float yaw, float pitch) =>
		Mathf.Lerp(0.1f, 1, Mathf.InverseLerp(1, 1.3f, Mathf.Sqrt(yaw * yaw / (22f * 22f) + pitch * pitch / (8f * 8f))));

	static readonly System.Predicate<UiRegion> isWindow = r => r.Kind == RegionKind.Window && r.W > 0, isOther = r => IsFront(r) && r.W > 0;
	Vector2 middle;
	int middleOf = -1;
	/// The game opens some windows at the side, next to its inventory. Here the rearmost window decides what is in the
	/// middle, by the place it opened at: later changes of its size do not move it.
	void Centre(List<UiRegion> regions, int w, int h) {
		// without a window the first menu or button does, wherever on the surface it is
		int at = regions.FindIndex(isWindow);
		if (at < 0) at = regions.FindIndex(isOther);
		if (at >= 0) {
			if (middleOf == regions[at].Id) return;
			middleOf = regions[at].Id;
			var px = Clip(regions[at], w, h);
			middle = new Vector2(px.X + px.W * 0.5f, px.Y + px.H * 0.5f);
			return;
		}
		middleOf = -1;
		middle = new Vector2(w * 0.5f, h * 0.5f);
	}

	/// The letters in small windows would be a third of a degree high, too little to read at ease in a headset. All that
	/// is open together is enlarged by one factor, as far as it fits, or upper windows would not cover their holes.
	const float MostZoom = 1.5f, ZoomedWidth = 0.62f, ZoomedHeight = 0.5f; // shares of the surface's width: about 35 and 28 degrees
	float zoom = 1;
	int zoomOf;
	void Zoom(List<UiRegion> regions, int w, int h) {
		int set = 17;
		float x = 1, y = 1;
		for (int i = 0; i < regions.Count; i++) {
			var r = regions[i];
			if (!IsFront(r) || r.W <= 0 || r.H <= 0) continue;
			set = set * 31 + r.Id;
			var px = Clip(r, w, h);
			x = Mathf.Max(x, Mathf.Max(Mathf.Abs(px.X - middle.x), Mathf.Abs(px.Right - middle.x)));
			y = Mathf.Max(y, Mathf.Max(Mathf.Abs(px.Y - middle.y), Mathf.Abs(px.Bottom - middle.y)));
		}
		float fits = Mathf.Clamp(Mathf.Min(ZoomedWidth * w / (2 * x), ZoomedHeight * w / (2 * y)), 1, MostZoom);
		// a window that changes its size does not breathe; it only shrinks when it would not fit any more
		zoom = set == zoomOf ? Mathf.Min(zoom, fits) : fits;
		zoomOf = set;
	}

	static bool IsFront(in UiRegion r) => r.Kind == RegionKind.Window || r.Kind == RegionKind.Other && !IsTip(r);

	/// The name of what is pointed at. The game lists it from the start, still invisible: as a window of its own it would cut
	/// a hole into its panel just when the trigger is pulled, and hang in the middle of the view.
	static bool IsTip(in UiRegion r) => r.Kind == RegionKind.Other && r.ClassName == "Tooltip";

	/// It hangs on the panel it lies on or next to, and takes no input.
	void PlaceTips(List<UiRegion> regions, int w, int h) {
		int panels = Panels.Count;
		for (int i = 0; i < regions.Count; i++) {
			var r = regions[i];
			if (!IsTip(r)) continue;
			var px = Clip(r, w, h);
			if (px.W <= 0 || px.H <= 0) continue;
			int at = -1;
			float nearest = 60; // pixels
			for (int k = 0; k < panels; k++) {
				var q = Panels[k].Px;
				float dx = Mathf.Max(0, Mathf.Max(q.X - px.Right, px.X - q.Right)), dy = Mathf.Max(0, Mathf.Max(q.Y - px.Bottom, px.Y - q.Bottom));
				if (Panels[k].Passive || dx + dy > nearest) continue;
				at = k; nearest = dx + dy; // of several the last one, which is the uppermost
			}
			if (at < 0) continue;
			var host = Panels[at];
			if (px.X >= host.Px.X && px.Right <= host.Px.Right && px.Y >= host.Px.Y && px.Bottom <= host.Px.Bottom) continue; // seen on it already
			host.Kind = r.Kind; host.Id = r.Id; host.Px = px;
			host.Passive = true; host.SeeThrough = true; host.Order++;
			host.CoverFrom = int.MaxValue;
			Panels.Add(host);
		}
	}

	/// A window over a HUD panel overwrites its pixels, and the game ignores the panel meanwhile: hide it.
	bool Covered(in PxRect px) {
		for (int i = 0; i < Covers.Count; i++) if (px.Overlaps(Covers[i])) return true;
		return false;
	}

	/// The log's last rows lie over the frame of the status below it, which would hang under the text as a thin line.
	static PxRect AboveStatus(PxRect log, List<UiRegion> regions) {
		for (int i = 0; i < regions.Count; i++) {
			var s = regions[i];
			if (s.Kind != RegionKind.Status || s.W <= 0 || s.X >= log.Right || s.X + s.W <= log.X || s.Y <= log.Y) continue;
			log.H = Mathf.Min(log.H, s.Y - 1 - log.Y); // one more, for the filter
		}
		return log;
	}

	static PxRect Clip(in UiRegion r, int w, int h) {
		float x0 = Mathf.Max(0, r.X), y0 = Mathf.Max(0, r.Y);
		return new PxRect(x0, y0, Mathf.Min(w, r.X + r.W) - x0, Mathf.Min(h, r.Y + r.H) - y0);
	}

	/// The hot bar's lower edge, as low as one sees with the eyes alone; and what is free between it and the inventory over it.
	public const float BarPitch = -34, PaneGap = 1.8f, BarDistance = 0.75f;
	const float BarDegrees = 47;
	float barUp = 4, barWide; // the height of the bar, degrees; its width, metres
	const float LogYaw = 34; // its outer edge, from where the text runs inwards
	const float LogScale = 1.25f; // to be read without leaning over to it
	bool PlaceHud(RegionKind kind, ref PanelPlacement p, int sw, int sh) {
		// beyond 1.25 the panels around the player would leave the comfortable field of view; windows still grow
		float size = Mathf.Min(Size, 1.25f), side = (LeftHanded ? -1f : 1f) * Mathf.Max(1, size), deg = BarDegrees * size;
		var r = p.Px;
		p.Anchor = UiAnchor.Hud;
		switch (kind) {
			case RegionKind.Status:
				p.Anchor = UiAnchor.Wrist;
				// a long row of buffs ends here; the reference stays while buffs come and go
				if (r.W > sw * 0.5f) p.Px.W = r.W = sw * 0.5f;
				p.Ref = new Vector2(r.X + sw * 0.14f, r.Bottom);
				p.Mpp = 0.6f * size / sw;
				p.SeeThrough = true;
				return true;
			case RegionKind.Toolbar:
				// a full-width bar keeps its layout; the group is centred
				p.Ref = new Vector2(r.X + r.W * 0.5f, r.Bottom);
				// Fixed in the view, in both views, with the inventory right over it.
				p.Locked = true;
				Put(ref p, 0, BarPitch, BarDistance, deg, sw);
				p.SeeThrough = true;
				return true;
			case RegionKind.Log:
				// grows upwards from a fixed corner
				p.Ref = new Vector2(r.X + (LeftHanded ? sw * 0.42f : 0), r.Bottom);
				p.Locked = true; // in the view, like the bag; clear of it also where its text begins further in
				Put(ref p, -LogYaw * side, LeftHanded ? -15.5f : -19.5f, 0.9f, deg * LogScale, sw);
				p.Passive = true;
				return true;
			case RegionKind.Menu:
				// The weapon is held where these small buttons used to hang, so its blade hid them. On the other wrist nothing
				// does. Left of the status, whose left end stays where it is; the right one moves with the buffs.
				p.Anchor = UiAnchor.Wrist;
				p.Mpp = 0.69f * size / sw;
				p.Ref = new Vector2(r.Right + (0.14f * 0.6f * size + 0.012f) / p.Mpp, r.Bottom);
				p.SeeThrough = true;
				return true;
			case RegionKind.BossBar:
				p.Ref = new Vector2(r.X + r.W * 0.5f, r.Y + r.H * 0.5f);
				Put(ref p, 0, Diorama ? 14 : 17, 1.3f, deg, sw);
				p.SeeThrough = true;
				return true;
			case RegionKind.Tag:
				// tags stack on one edge of the screen; a fixed reference keeps them from jumping when one goes away
				bool leftEdge = r.X + r.W * 0.5f < sw * 0.5f;
				p.Ref = new Vector2(leftEdge ? r.X : r.Right, sh * 0.8f);
				Put(ref p, 27 * side, Diorama ? -4 : -21, Diorama ? 1.2f : 0.9f, deg * 1.15f, sw);
				p.SeeThrough = true;
				return true;
			case RegionKind.InventoryPane:
				// Right over the hot bar, whose button puts it away, and just as wide.
				p.Ref = new Vector2(r.X + r.W * 0.5f, r.Bottom);
				p.Locked = true;
				Put(ref p, 0, BarPitch + barUp + PaneGap, BarDistance, deg, sw);
				if (barWide > 0) p.Mpp = barWide / r.W;
				return true;
			case RegionKind.Toast:
				p.Ref = new Vector2(r.X + r.W * 0.5f, r.Bottom);
				Put(ref p, 0, Diorama ? 6 : -4, 1.2f, deg, sw); // over the inventory and the direction icons
				return true;
			case RegionKind.Banner:
				p.Ref = new Vector2(r.X + r.W * 0.5f, r.Y + r.H * 0.5f);
				Put(ref p, 0, 8, 1.5f, deg * 1.25f, sw);
				p.SeeThrough = true;
				return true;
			default:
				return false; // Full means "everything else" inside the dungeon
		}
	}

	static void Put(ref PanelPlacement p, float yaw, float pitch, float distance, float degrees, int sw) {
		p.Yaw = yaw; p.Pitch = pitch; p.Distance = distance;
		p.Mpp = MppFor(degrees, distance, sw);
	}

	/// Head-relative pose of a placement for an anchor yaw and position; distance may be shortened by walls, which
	/// also shrinks the panel (see Shrink) so that it looks the same.
	public static UiPose PoseOf(in PanelPlacement p, float anchorYaw, Vector3 head, float distance) {
		float yaw = anchorYaw + p.Yaw;
		return new UiPose(head + UiPose.Dir(yaw, p.Pitch) * distance, UiPose.Look(yaw, p.Pitch));
	}
}
}
