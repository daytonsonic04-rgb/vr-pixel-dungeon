// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.UI {

/// Shaders, the font and shared helpers for everything drawn by the UI area.
public static class UiAssets {
	static Font font;
	static Shader panel, widget, fader, lobby;
	static readonly int ZTest = Shader.PropertyToID("_ZTest"), Fade = Shader.PropertyToID("_Fade"), Mode = Shader.PropertyToID("_Mode");

	/// The glyphs moved in the font texture: all text must be laid out again.
	public static int FontVersion { get; private set; }
	public const int FontPx = 44;

	public static Font Font {
		get {
			if (font != null) return font;
			font = Resources.Load<Font>("UI/spdvr_pixel_font");
			if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			Font.textureRebuilt -= Rebuilt;
			Font.textureRebuilt += Rebuilt;
			return font;
		}
	}
	static void Rebuilt(Font f) { if (f == font) FontVersion++; }

	static Shader Find(ref Shader s, string file) {
		if (s == null) s = Resources.Load<Shader>("Shaders/UI/" + file);
		if (s == null) throw new InvalidOperationException("UI shader missing: " + file);
		return s;
	}
	public static Material PanelMaterial() => New(Find(ref panel, "SPDVR_UI_Panel"));
	public static Material WidgetMaterial(int mode) { var m = New(Find(ref widget, "SPDVR_UI_Widget")); m.SetFloat(Mode, mode); return m; }
	public static Material FaderMaterial() => New(Find(ref fader, "SPDVR_UI_Fader"));
	public static Material LobbyMaterial() => New(Find(ref lobby, "SPDVR_UI_Lobby"));
	static Material New(Shader s) => new Material(s) { hideFlags = HideFlags.DontSave };

	public static void SetFade(Material m, float v) => m.SetFloat(Fade, v);
	/// Panels normally respect depth, so that hands stay visible before them; over = drawn even through walls.
	public static void SetOver(Material m, bool over) => m.SetFloat(ZTest, (float)(over ? CompareFunction.Always : CompareFunction.LessEqual));

	public static void Kill(UnityEngine.Object o) {
		if (o == null) return;
		if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
	}
}

/// Collects triangles; the lists are reused, so rebuilding a mesh makes no garbage once they are large enough.
public sealed class UiMesh {
	readonly List<Vector3> pos = new List<Vector3>(256);
	readonly List<Color32> col = new List<Color32>(256);
	readonly List<Vector2> uv = new List<Vector2>(256);
	readonly List<int> tri = new List<int>(384);

	public int VertexCount => pos.Count;
	public void Clear() { pos.Clear(); col.Clear(); uv.Clear(); tri.Clear(); }

	/// Corners clockwise as the reader sees them, starting at the top left.
	public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) {
		int i = pos.Count;
		pos.Add(a); pos.Add(b); pos.Add(c); pos.Add(d);
		col.Add(color); col.Add(color); col.Add(color); col.Add(color);
		uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
		tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
	}

	public void Quad(in PixelSheet s, float x, float y, float w, float h, float depth, Color32 color) =>
		Quad(s, x, y, w, h, depth, color, Vector4.zero);

	/// uvRect: xMin, yMin, xMax, yMax with v growing upwards.
	public void Quad(in PixelSheet s, float x, float y, float w, float h, float depth, Color32 color, Vector4 uvRect) {
		Quad(s.PixelPoint(x, y, depth), s.PixelPoint(x + w, y, depth), s.PixelPoint(x + w, y + h, depth), s.PixelPoint(x, y + h, depth), color,
			new Vector2(uvRect.x, uvRect.w), new Vector2(uvRect.z, uvRect.w), new Vector2(uvRect.z, uvRect.y), new Vector2(uvRect.x, uvRect.y));
	}

	public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color32 color) {
		int i = pos.Count;
		pos.Add(a); pos.Add(b); pos.Add(c);
		col.Add(color); col.Add(color); col.Add(color);
		uv.Add(default); uv.Add(default); uv.Add(default);
		tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
	}

	/// Moves what was added since there were 'first' vertices from a sheet of its own to where that one is.
	public void Place(int first, in UiPose at) { for (int i = first; i < pos.Count; i++) pos[i] = at.ToParent(pos[i]); }

	public void Apply(Mesh m) {
		m.Clear(true);
		if (pos.Count == 0) return;
		m.SetVertices(pos);
		m.SetColors(col);
		m.SetUVs(0, uv);
		m.SetTriangles(tri, 0, true);
	}

	public enum Align { Left, Center, Right }

	/// Width of a line in the units of size.
	public static float Measure(string text, float size) {
		var f = UiAssets.Font;
		f.RequestCharactersInTexture(text, UiAssets.FontPx);
		float w = 0;
		for (int i = 0; i < text.Length; i++) if (f.GetCharacterInfo(text[i], out var c, UiAssets.FontPx)) w += c.advance;
		return w * size / UiAssets.FontPx;
	}

	static Vector2 Inset(Vector2 p, Vector2 mid, Vector2 by) => new Vector2(p.x < mid.x ? p.x + by.x : p.x - by.x, p.y < mid.y ? p.y + by.y : p.y - by.y);

	/// One line of text; y is its vertical middle. Shrinks to fit maxWidth.
	public void Text(in PixelSheet s, string text, float x, float y, float size, Color32 color, Align align, float maxWidth = 0, float depth = -0.0012f) {
		if (string.IsNullOrEmpty(text)) return;
		var f = UiAssets.Font;
		float width = Measure(text, size);
		if (maxWidth > 0 && width > maxWidth) { size *= maxWidth / width; width = maxWidth; }
		if (align == Align.Center) x -= width * 0.5f; else if (align == Align.Right) x -= width;
		float k = size / UiAssets.FontPx, baseline = y + size * 0.34f;
		// half a texel less all around, so that filtering does not reach the next glyph in the texture
		var tex = f.material.mainTexture;
		var half = new Vector2(0.5f / tex.width, 0.5f / tex.height);
		for (int i = 0; i < text.Length; i++) {
			if (!f.GetCharacterInfo(text[i], out var c, UiAssets.FontPx)) continue;
			if (c.maxX > c.minX) {
				float l = x + (c.minX + 0.5f) * k, r = x + (c.maxX - 0.5f) * k, t = baseline - (c.maxY - 0.5f) * k, b = baseline - (c.minY + 0.5f) * k;
				Vector2 mid = (c.uvTopLeft + c.uvBottomRight) * 0.5f;
				Quad(s.PixelPoint(l, t, depth), s.PixelPoint(r, t, depth), s.PixelPoint(r, b, depth), s.PixelPoint(l, b, depth),
					color, Inset(c.uvTopLeft, mid, half), Inset(c.uvTopRight, mid, half), Inset(c.uvBottomRight, mid, half), Inset(c.uvBottomLeft, mid, half));
			}
			x += c.advance * k;
		}
	}
}

/// A mesh in the world with its own material and place in the drawing order.
public sealed class UiDrawable {
	public readonly GameObject Go;
	public readonly Transform T;
	public readonly Mesh Mesh;
	public readonly Material Mat;
	readonly MeshRenderer renderer;
	bool over;
	float fade = 1;

	public UiDrawable(string name, Transform parent, Material mat, int queue) {
		Go = new GameObject(name) { layer = parent != null ? parent.gameObject.layer : 0 };
		T = Go.transform;
		T.SetParent(parent, false);
		Mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
		Mesh.MarkDynamic();
		Go.AddComponent<MeshFilter>().sharedMesh = Mesh;
		renderer = Go.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = Mat = mat;
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.receiveShadows = false;
		renderer.lightProbeUsage = LightProbeUsage.Off;
		renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
		Queue = queue;
	}

	public int Queue { get => Mat.renderQueue; set { if (Mat.renderQueue != value) Mat.renderQueue = value; } }
	public bool Visible { get => renderer.enabled; set { if (renderer.enabled != value) renderer.enabled = value; } }
	public bool Over { get => over; set { if (over != value) { over = value; UiAssets.SetOver(Mat, value); } } }
	public float Fade { get => fade; set { if (fade != value) { fade = value; UiAssets.SetFade(Mat, value); } } }

	public void Dispose() { UiAssets.Kill(Mesh); UiAssets.Kill(Mat); UiAssets.Kill(Go); }
}
}
