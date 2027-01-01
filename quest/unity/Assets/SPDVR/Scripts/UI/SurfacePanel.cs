// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// One part of the game's surface as a sheet in the world.
public sealed class SurfacePanel : UiPanel {
	public PanelPlacement Place;
	public readonly UiDrawable Draw;
	public bool Used;              // by the latest layout
	internal bool Kept;            // while a new layout is matched to the panels there are
	/// Part of the wanted distance the walls leave, eased.
	public float Share = 1;
	/// The controls send the ray's events for the surface themselves; only fingers count here.
	public bool RayElsewhere;

	readonly SurfacePointer pointer;
	readonly UiSurface surface;
	readonly Transform home;
	static readonly UiMesh mesh = new UiMesh();
	static readonly List<PxRect> cells = new List<PxRect>(64);
	static readonly List<PxRect> above = new List<PxRect>(8);
	int covered;

	public SurfacePanel(Transform parent, UiSurface surface, SurfacePointer pointer) {
		this.surface = surface; home = parent;
		this.pointer = pointer;
		Draw = new UiDrawable("Panel", parent, UiAssets.PanelMaterial(), 4000);
	}

	/// Takes a new placement; rebuilds the mesh when its shape changed.
	public void Set(in PanelPlacement p, List<PxRect> covers) {
		int hash = 17;
		above.Clear();
		if (p.Anchor == UiAnchor.Window || p.Kind == RegionKind.Log)
			for (int i = p.CoverFrom; i < covers.Count; i++) {
				above.Add(covers[i]);
				hash = hash * 31 + covers[i].X.GetHashCode(); hash = hash * 31 + covers[i].Y.GetHashCode();
				hash = hash * 31 + covers[i].W.GetHashCode(); hash = hash * 31 + covers[i].H.GetHashCode();
			}
		bool shape = !Used || !Place.Px.Same(p.Px) || Place.Ref != p.Ref || Place.Mpp != p.Mpp || Place.Radius != p.Radius || covered != hash;
		if (!Used || Place.Kind != p.Kind || Place.Id != p.Id) {
			Share = 1;
			LastDepth[0] = LastDepth[1] = float.NaN;
			Draw.Go.name = p.Kind + " " + p.Id;
			Draw.Fade = 0; // eased in by UiSystem
		}
		Place = p;
		covered = hash;
		Used = Shown = true;
		Draw.Visible = true;
		Bounds = p.Px;
		Passive = p.Passive;
		// not the inventory pane: nothing in it scrolls, and a resting hand often points at it, whose stick must walk or turn
		Scrolls = p.Kind == RegionKind.Window || p.Kind == RegionKind.Full || p.Kind == RegionKind.Other;
		Sheet = new PixelSheet { Sheet = new SheetGeometry(p.Radius), Ref = p.Ref, Mpp = p.Mpp };
		Draw.Queue = 4000 + p.Order;
		if (shape) Rebuild();
	}

	/// scale: the share of its distance the panel keeps. It shrinks alike, so it looks the same from the head.
	/// camera: what it is drawn fixed to, at the pose onCamera; the headset moves that once more after everything was placed.
	public void SetPose(in UiPose pose, float scale, Transform camera = null, UiPose onCamera = default) {
		Pose = pose;
		var to = camera != null ? camera : home;
		if (Draw.T.parent != to) Draw.T.SetParent(to, false);
		var drawn = camera != null ? onCamera : pose;
		Draw.T.localPosition = drawn.Pos;
		Draw.T.localRotation = drawn.Rot;
		Draw.T.localScale = new Vector3(scale, scale, scale);
		Sheet = new PixelSheet { Sheet = new SheetGeometry(Place.Radius * scale), Ref = Place.Ref, Mpp = Place.Mpp * scale };
	}

	void Rebuild() {
		cells.Clear();
		// columns of about 4 degrees along the curve
		float column = Place.Radius > 0 ? Place.Radius * 0.07f / Place.Mpp : 0;
		PanelCutter.Cut(Place.Px, above, column, cells);
		mesh.Clear();
		float iw = 1f / surface.Width, ih = 1f / surface.Height;
		for (int i = 0; i < cells.Count; i++) {
			var c = cells[i];
			// the picture's top row is at v = 0
			mesh.Quad(Sheet, c.X, c.Y, c.W, c.H, 0, White, new Vector4(c.X * iw, c.Bottom * ih, c.Right * iw, c.Y * ih));
		}
		mesh.Apply(Draw.Mesh);
	}
	static readonly Color32 White = new Color32(255, 255, 255, 255);

	public override bool Solid(float x, float y) {
		if (!Place.SeeThrough) return true;
		// anything drawn within a finger's width counts
		int cx = (int)x, cy = (int)y;
		for (int dy = -8; dy <= 8; dy += 4)
			for (int dx = -8; dx <= 8; dx += 4)
				if (surface.Pixel(cx + dx, cy + dy).a > 24) return true;
		return false;
	}

	readonly bool[] poking = new bool[2];
	bool Mine(int hand) => !RayElsewhere || poking[hand];
	public override void OnHover(int hand, Vector2 px) { if (!RayElsewhere) pointer.Hover(hand, px); }
	public override void OnLeave(int hand) => pointer.Leave(hand);
	public override void OnDown(int hand, Vector2 px, bool poke) { poking[hand] = poke; if (Mine(hand)) pointer.Down(hand, px, poke); }
	public override void OnDrag(int hand, Vector2 px) { if (Mine(hand)) pointer.Drag(hand, px); }
	public override void OnUp(int hand, Vector2 px) { if (Mine(hand)) pointer.Up(hand, px); poking[hand] = false; }
	public override void OnCancel(int hand) { pointer.Cancel(hand); poking[hand] = false; }
	public override void OnScroll(int hand, Vector2 px, float amount) { if (!RayElsewhere) pointer.Game?.Scroll(px.x, px.y, amount); }
}
}
