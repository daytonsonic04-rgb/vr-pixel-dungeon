// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.UI {

/// Draws the quickslot wheel: quickslots with their items in the inner ring, other actions in the outer one. What the
/// hand chooses is decided by Rig.Interaction.QuickWheel.
public sealed class WheelView {
	const float Mpp = 0.0005f, Size = 1060, Mid = Size / 2; // pixels
	const float SlotRing = (QuickWheel.DeadRadius + QuickWheel.InnerRadius) / 2 / Mpp + 8;
	const float ActionRing = (QuickWheel.InnerRadius + QuickWheel.OuterRadius) / 2 / Mpp;
	const float Tile = 92, TagW = 184, TagH = 54;

	readonly PixelSheet sheet = new PixelSheet { Ref = new Vector2(Mid, Mid), Mpp = Mpp };
	readonly UiDrawable shapes, text;
	readonly UiDrawable[] icons = new UiDrawable[8];
	readonly Transform root;
	readonly UiMesh mesh = new UiMesh();
	readonly GameTextures textures;
	int drawnSelection = -2, fontVersion = -1, slots;

	public bool Shown { get; private set; }

	public WheelView(Transform parent, GameTextures textures, int queue) {
		this.textures = textures;
		root = new GameObject("Quickslot wheel").transform;
		root.SetParent(parent, false);
		shapes = new UiDrawable("Slots", root, UiAssets.WidgetMaterial(0), queue) { Over = true };
		for (int i = 0; i < icons.Length; i++) icons[i] = new UiDrawable("Icon " + i, root, UiAssets.WidgetMaterial(2), queue + 1) { Over = true };
		text = new UiDrawable("Slot text", root, UiAssets.WidgetMaterial(1), queue + 2) { Over = true };
		root.gameObject.SetActive(false);
	}

	/// The slots changed: draw again.
	public void Invalidate() { drawnSelection = -2; }

	/// Once per frame.
	public void Tick(QuickWheel wheel, PlayerState player) {
		bool open = wheel != null && wheel.Open;
		if (open != Shown) { Shown = open; root.gameObject.SetActive(open); drawnSelection = -2; }
		if (!open) return;
		root.localPosition = wheel.Centre;
		root.localRotation = wheel.Rotation;
		if (drawnSelection == wheel.Selected && fontVersion == UiAssets.FontVersion) return;
		drawnSelection = wheel.Selected;
		slots = Mathf.Min(player.QuickSlots.Count, icons.Length);
		Shapes(player);
		for (int attempt = 0; attempt < 4; attempt++) {
			fontVersion = UiAssets.FontVersion;
			Text(player);
			if (fontVersion == UiAssets.FontVersion) break;
		}
		text.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(text.Mesh);
	}

	void Shapes(PlayerState player) {
		mesh.Clear();
		for (int i = 0; i < slots; i++) {
			Slot(i, out float x, out float y, out float s);
			bool on = i == drawnSelection, has = player.QuickSlots[i].Has;
			Box(x, y, s, s, 4, on, has ? UiColors.Button : UiColors.Back);
			Icon(i, player.QuickSlots[i], x, y, s);
		}
		for (int i = slots; i < icons.Length; i++) icons[i].Visible = false;
		for (int i = 0; i < QuickWheel.Outer.Length; i++) {
			Tag(i, out float x, out float y);
			Box(x, y, TagW, TagH, 3, drawnSelection == slots + i, UiColors.Back);
		}
		mesh.Quad(sheet, Mid - 78, Mid - 24, 156, 48, 0, UiColors.WithAlpha(UiColors.RimDark, 0.85f));
		mesh.Apply(shapes.Mesh);
	}

	void Box(float x, float y, float w, float h, float u, bool on, Color32 fill) {
		mesh.Quad(sheet, x, y, w, h, 0, UiColors.RimDark);
		mesh.Quad(sheet, x + u, y + u, w - 2 * u, h - 2 * u, 0, on ? UiColors.Title : UiColors.Rim);
		mesh.Quad(sheet, x + 2 * u, y + 2 * u, w - 4 * u, h - 4 * u, 0, on ? UiColors.ButtonHover : fill);
	}

	void Text(PlayerState player) {
		mesh.Clear();
		int sel = drawnSelection;
		string name = sel < 0 ? "Let go: cancel" : sel >= slots ? QuickWheel.Outer[sel - slots].Label
			: player.QuickSlots[sel].Has ? player.QuickSlots[sel].Name : "Choose item";
		mesh.Text(sheet, name, Mid, Mid, 28, sel < 0 ? UiColors.Dim : UiColors.Title, UiMesh.Align.Center, 148);
		for (int i = 0; i < slots; i++) {
			var q = player.QuickSlots[i];
			if (!q.Has || q.Quantity <= 1) continue;
			Slot(i, out float x, out float y, out _);
			mesh.Text(sheet, q.Quantity.ToString(), x + 12, y + 24, 30, UiColors.Text, UiMesh.Align.Left, 0, -0.003f);
		}
		for (int i = 0; i < QuickWheel.Outer.Length; i++) {
			Tag(i, out float x, out float y);
			mesh.Text(sheet, QuickWheel.Outer[i].Label, x + TagW / 2, y + TagH / 2, 32, UiColors.Text, UiMesh.Align.Center, TagW - 18);
		}
	}

	void Slot(int i, out float x, out float y, out float s) {
		var d = QuickWheel.Place(i, slots, SlotRing);
		s = i == drawnSelection ? Tile * 1.1f : Tile;
		x = Mid + d.x - s / 2;
		y = Mid - d.y - s / 2;
	}

	static void Tag(int i, out float x, out float y) {
		var d = QuickWheel.Place(i, QuickWheel.Outer.Length, ActionRing);
		// labels are wide: the ring is stretched sideways a little so that neighbours do not touch
		x = Mid + d.x * 1.12f - TagW / 2;
		y = Mid - d.y - TagH / 2;
	}

	static readonly UiMesh iconMesh = new UiMesh();
	void Icon(int i, in QuickSlotState q, float x, float y, float s) {
		var d = icons[i];
		var t = q.Has ? textures.Get(q.Frame.TexId) : null;
		d.Visible = t != null && t.Tex != null && q.Frame.W > 0 && q.Frame.H > 0;
		if (!d.Visible) return;
		d.Mat.mainTexture = t.Tex;
		float k = (s - 26) / Mathf.Max(16f, Mathf.Max(q.Frame.W, q.Frame.H)), w = q.Frame.W * k, h = q.Frame.H * k;
		float ex = 0.02f / t.Width, ey = 0.02f / t.Height; // do not touch the neighbours on the sheet
		var uv = t.UvRect(q.Frame) + new Vector4(ex, ey, -ex, -ey);
		iconMesh.Clear();
		iconMesh.Quad(sheet, x + (s - w) / 2, y + (s - h) / 2, w, h, -0.001f, q.Usable ? UiColors.Text : new Color32(255, 255, 255, 110), uv);
		iconMesh.Apply(d.Mesh);
	}

	public void Dispose() {
		shapes.Dispose(); text.Dispose();
		foreach (var i in icons) i.Dispose();
		UiAssets.Kill(root.gameObject);
	}
}
}
