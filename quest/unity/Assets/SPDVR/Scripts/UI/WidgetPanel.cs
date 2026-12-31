// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.UI {

public static class UiColors {
	public static readonly Color32 Back = Rgb(0x2a2822), Rim = Rgb(0x8c826a), RimDark = Rgb(0x15130f), Button = Rgb(0x5b5445),
		ButtonHover = Rgb(0x857a62), ButtonDown = Rgb(0x39342b), ButtonOn = Rgb(0x7d6420), ButtonOff = Rgb(0x35322b),
		Text = Rgb(0xffffff), Dim = Rgb(0xb0a994), Title = Rgb(0xffff44), Good = Rgb(0x55ee55), Bad = Rgb(0xff5544), Shield = Rgb(0xbbccff);
	public static Color32 Rgb(uint c, byte a = 255) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, a);
	public static Color32 WithAlpha(Color32 c, float a) { c.a = (byte)(Mathf.Clamp01(a) * 255); return c; }
}

/// A small panel of the VR client's own: labels and buttons in pixel-art style, drawn with one mesh for shapes and one
/// for text. Its pixels are its own units, not those of the game's surface.
public class WidgetPanel : UiPanel {
	struct Widget {
		public PxRect Rect;
		public string Text;
		public float Size;
		public Color32 Color;
		public UiMesh.Align Align;
		public Action Click;       // null: a label
		public bool OnDown, Repeat, On, Enabled;
	}

	public readonly float Width, Height;
	public Action<int, float, float> Haptic;
	/// No background and frame: only the widgets.
	public bool Bare;

	readonly List<Widget> widgets = new List<Widget>(64);
	readonly UiDrawable shapes, text;
	static readonly UiMesh mesh = new UiMesh();
	readonly int[] hover = { -1, -1 }, press = { -1, -1 };
	readonly float[] held = new float[2];
	bool dirty = true;
	int fontVersion = -1;
	float radius;

	public WidgetPanel(string name, Transform parent, float width, float height, float metresPerPixel, int queue) {
		Width = width; Height = height;
		Bounds = new PxRect(0, 0, width, height);
		SetScale(metresPerPixel, 0);
		shapes = new UiDrawable(name, parent, UiAssets.WidgetMaterial(0), queue);
		text = new UiDrawable(name + " text", shapes.T, UiAssets.WidgetMaterial(1), queue + 1);
		text.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		Shown = false;
		shapes.Visible = text.Visible = false;
	}

	public GameObject Go => shapes.Go;
	public float Fade { get => shapes.Fade; set { shapes.Fade = value; text.Fade = value; } }
	public bool Over { set { shapes.Over = value; text.Over = value; } }

	public void SetScale(float metresPerPixel, float curveRadius) {
		if (Sheet.Mpp == metresPerPixel && radius == curveRadius) return;
		radius = curveRadius;
		Sheet = new PixelSheet { Sheet = new SheetGeometry(curveRadius), Ref = new Vector2(Width * 0.5f, Height * 0.5f), Mpp = metresPerPixel };
		dirty = true;
	}

	public void Show(bool on) {
		if (Shown == on) return;
		Shown = on;
		hover[0] = hover[1] = press[0] = press[1] = -1;
		LastDepth[0] = LastDepth[1] = float.NaN;
		shapes.Visible = text.Visible = on;
		dirty = true;
	}

	public void Place(in UiPose pose) {
		Pose = pose;
		shapes.T.localPosition = pose.Pos;
		shapes.T.localRotation = pose.Rot;
	}

	// ---------------------------------------------------------------- content

	public void ClearWidgets() { widgets.Clear(); hover[0] = hover[1] = press[0] = press[1] = -1; dirty = true; }

	public int Label(float x, float y, float w, float h, string s, float size, Color32 color, UiMesh.Align align = UiMesh.Align.Left) {
		widgets.Add(new Widget { Rect = new PxRect(x, y, w, h), Text = s, Size = size, Color = color, Align = align, Enabled = true });
		dirty = true;
		return widgets.Count - 1;
	}

	public int Button(float x, float y, float w, float h, string s, float size, Action click, bool onDown = false, bool repeat = false) {
		widgets.Add(new Widget { Rect = new PxRect(x, y, w, h), Text = s, Size = size, Color = UiColors.Text, Align = UiMesh.Align.Center, Click = click, OnDown = onDown, Repeat = repeat, Enabled = true });
		dirty = true;
		return widgets.Count - 1;
	}

	public void SetText(int i, string s) { var w = widgets[i]; if (w.Text == s) return; w.Text = s; widgets[i] = w; dirty = true; }
	public void SetColor(int i, Color32 c) { var w = widgets[i]; if (w.Color.Equals(c)) return; w.Color = c; widgets[i] = w; dirty = true; }
	public void SetOn(int i, bool on) { var w = widgets[i]; if (w.On == on) return; w.On = on; widgets[i] = w; dirty = true; }
	public void SetEnabled(int i, bool on) { var w = widgets[i]; if (w.Enabled == on) return; w.Enabled = on; widgets[i] = w; dirty = true; }
	/// The text a widget shows and whether it is a button, for tests.
	public int Count => widgets.Count;
	public string TextOf(int i) => widgets[i].Text;
	public PxRect RectOf(int i) => widgets[i].Rect;
	public bool IsButton(int i) => widgets[i].Click != null;

	/// Rebuilds the meshes if something changed. Once per frame.
	public void Refresh() {
		if (!Shown) return;
		if (!dirty && fontVersion == UiAssets.FontVersion) return;
		dirty = false;
		mesh.Clear();
		float u = 2; // one art pixel
		if (!Bare) {
			mesh.Quad(Sheet, 0, 0, Width, Height, 0, UiColors.RimDark);
			mesh.Quad(Sheet, u, u, Width - 2 * u, Height - 2 * u, 0, UiColors.Rim);
			mesh.Quad(Sheet, 2 * u, 2 * u, Width - 4 * u, Height - 4 * u, 0, UiColors.Back);
		}
		for (int i = 0; i < widgets.Count; i++) {
			var w = widgets[i];
			if (w.Click == null) continue;
			bool down = press[0] == i || press[1] == i, over = hover[0] == i || hover[1] == i;
			var c = !w.Enabled ? UiColors.ButtonOff : down ? UiColors.ButtonDown : over ? UiColors.ButtonHover : w.On ? UiColors.ButtonOn : UiColors.Button;
			var r = w.Rect;
			mesh.Quad(Sheet, r.X, r.Y, r.W, r.H, 0, UiColors.RimDark);
			mesh.Quad(Sheet, r.X + u, r.Y + u, r.W - 2 * u, r.H - 2 * u, 0, down ? UiColors.RimDark : w.On ? UiColors.Title : UiColors.Rim);
			mesh.Quad(Sheet, r.X + u, r.Y + 2 * u, r.W - 2 * u, r.H - 3 * u, 0, c);
		}
		mesh.Apply(shapes.Mesh);
		// requesting glyphs can move the ones already laid out: repeat until the font texture stays as it is
		for (int attempt = 0; attempt < 4; attempt++) {
			fontVersion = UiAssets.FontVersion;
			mesh.Clear();
			for (int i = 0; i < widgets.Count; i++) {
				var w = widgets[i];
				float x = w.Align == UiMesh.Align.Left ? w.Rect.X : w.Align == UiMesh.Align.Right ? w.Rect.Right : w.Rect.X + w.Rect.W * 0.5f;
				mesh.Text(Sheet, w.Text, x, w.Rect.Y + w.Rect.H * 0.5f, w.Size, w.Enabled ? w.Color : UiColors.Dim, w.Align, w.Rect.W - (w.Click != null ? 8 : 0));
			}
			if (fontVersion == UiAssets.FontVersion) break;
		}
		text.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(text.Mesh);
	}

	// ---------------------------------------------------------------- pointer

	int At(Vector2 p) {
		for (int i = widgets.Count - 1; i >= 0; i--) if (widgets[i].Click != null && widgets[i].Enabled && widgets[i].Rect.Contains(p.x, p.y)) return i;
		return -1;
	}

	public override bool Solid(float x, float y) => !Bare || At(new Vector2(x, y)) >= 0;

	public override void OnHover(int hand, Vector2 px) {
		int i = At(px);
		if (i == hover[hand]) return;
		hover[hand] = i;
		dirty = true;
		if (i >= 0) Haptic?.Invoke(hand, 0.12f, 0.008f);
	}
	public override void OnLeave(int hand) { if (hover[hand] >= 0) dirty = true; hover[hand] = -1; }

	public override void OnDown(int hand, Vector2 px, bool poke) {
		int i = At(px);
		press[hand] = i; hover[hand] = i; held[hand] = 0;
		dirty = true;
		if (i >= 0 && widgets[i].OnDown) widgets[i].Click();
	}

	public override void OnHeld(int hand, float dt) {
		int i = press[hand];
		if (i < 0 || i >= widgets.Count || !widgets[i].Repeat) return;
		held[hand] += dt;
		if (held[hand] < 0.45f) return;
		held[hand] -= 0.07f;
		widgets[i].Click();
	}

	public override void OnUp(int hand, Vector2 px) {
		int i = press[hand];
		press[hand] = -1;
		dirty = true;
		// the finger or ray may slip a little off the button
		if (i >= 0 && i < widgets.Count && !widgets[i].OnDown && widgets[i].Enabled) {
			var r = widgets[i].Rect;
			if (new PxRect(r.X - 8, r.Y - 8, r.W + 16, r.H + 16).Contains(px.x, px.y)) widgets[i].Click();
		}
	}
	public override void OnCancel(int hand) { press[hand] = hover[hand] = -1; dirty = true; }

	public virtual void Dispose() { text.Dispose(); shapes.Dispose(); }
}
}
