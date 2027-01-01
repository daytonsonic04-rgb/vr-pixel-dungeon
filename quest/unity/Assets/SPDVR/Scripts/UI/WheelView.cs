// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.UI {

/// Draws the quickslot wheel: the six slots with all that the original draws on them in its bar: how many or how many charges,
/// the upgrades, and what a known potion, scroll or ring does. What the hand chooses is decided by Rig.Interaction.QuickWheel.
public sealed class WheelView {
	const float Mpp = 0.0005f, Size = 1060, Mid = Size / 2; // pixels
	/// What is used up is drawn as in the original's quickslots, where it is 30% there. That is mixed with the colours as they are
	/// stored, here with the amounts of light: this share looks the same.
	static readonly Color32 Full = new Color32(255, 255, 255, 255), UsedUp = new Color32(255, 255, 255, 54);
	const float ItemRing = 262, ItemTile = 158;

	readonly PixelSheet sheet = new PixelSheet { Ref = new Vector2(Mid, Mid), Mpp = Mpp };
	readonly UiDrawable shapes, text;
	readonly UiDrawable[] icons = new UiDrawable[8], marks = new UiDrawable[8];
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
		for (int i = 0; i < marks.Length; i++) marks[i] = new UiDrawable("Mark " + i, root, UiAssets.WidgetMaterial(2), queue + 2) { Over = true };
		text = new UiDrawable("Slot text", root, UiAssets.WidgetMaterial(1), queue + 3) { Over = true };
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
			Box(x, y, s, s, on ? 7 : 4, on, has ? UiColors.Button : UiColors.Back);
			Icon(i, player.QuickSlots[i], x, y, s);
		}
		for (int i = slots; i < icons.Length; i++) icons[i].Visible = marks[i].Visible = false;
		const float w = 312, h = 84;
		mesh.Quad(sheet, Mid - w / 2, Mid - h / 2, w, h, 0, UiColors.WithAlpha(UiColors.RimDark, 0.85f));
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
		string name = sel < 0 || sel >= slots ? "Tilt to an item" : player.QuickSlots[sel].Has ? player.QuickSlots[sel].Name : "Choose item";
		mesh.Text(sheet, name, Mid, Mid, 52, sel < 0 ? UiColors.Dim : UiColors.Title, UiMesh.Align.Center, 296);
		for (int i = 0; i < slots; i++) {
			var q = player.QuickSlots[i];
			if (!q.Has) continue;
			Slot(i, out float x, out float y, out float s);
			Number(q.Status, x + 16, y + 32, q.StatusColor, q.Usable, UiMesh.Align.Left);
			Number(q.Level, x + s - 16, y + s - 30, q.LevelColor, q.Usable, UiMesh.Align.Right);
		}
	}

	/// With a dark edge, as the original's digits have, so that it can be read on any picture.
	void Number(string what, float x, float y, uint argb, bool usable, UiMesh.Align align) {
		if (string.IsNullOrEmpty(what)) return;
		byte a = usable ? Full.a : UsedUp.a;
		for (int k = 0; k < 4; k++) mesh.Text(sheet, what, x + (k % 2 * 8 - 4), y + (k / 2 * 8 - 4), 46, new Color32(0, 0, 0, a), align, 0, -0.0028f);
		mesh.Text(sheet, what, x, y, 46, new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, a), align, 0, -0.003f);
	}

	void Slot(int i, out float x, out float y, out float s) {
		var d = QuickWheel.Place(i, slots, ItemRing);
		s = ItemTile * (i != drawnSelection ? 1 : 1.25f);
		x = Mid + d.x - s / 2;
		y = Mid - d.y - s / 2;
	}

	static readonly UiMesh iconMesh = new UiMesh();
	void Icon(int i, in QuickSlotState q, float x, float y, float s) {
		float k = (s - 26) / Mathf.Max(16f, Mathf.Max(q.Frame.W, q.Frame.H)), w = q.Frame.W * k, h = q.Frame.H * k;
		Picture(icons[i], q.Has, q.Frame, x + (s - w) / 2, y + (s - h) / 2, k, q.Usable, -0.001f);
		Picture(marks[i], q.Has, q.Icon, x + s - 13 - q.Icon.W * k, y + 13, k, q.Usable, -0.002f);
	}

	void Picture(UiDrawable d, bool has, in TexFrame f, float x, float y, float k, bool usable, float depth) {
		var t = has && f.W > 0 && f.H > 0 ? textures.Get(f.TexId) : null;
		d.Visible = t != null && t.Tex != null;
		if (!d.Visible) return;
		d.Mat.mainTexture = t.Tex;
		float ex = 0.02f / t.Width, ey = 0.02f / t.Height; // do not touch the neighbours on the sheet
		var uv = t.UvRect(f) + new Vector4(ex, ey, -ex, -ey);
		iconMesh.Clear();
		iconMesh.Quad(sheet, x, y, f.W * k, f.H * k, depth, usable ? Full : UsedUp, uv);
		iconMesh.Apply(d.Mesh);
	}

	public void Dispose() {
		shapes.Dispose(); text.Dispose();
		foreach (var i in icons) i.Dispose();
		foreach (var i in marks) i.Dispose();
		UiAssets.Kill(root.gameObject);
	}
}
}
