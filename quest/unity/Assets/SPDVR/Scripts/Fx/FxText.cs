// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Fx {

/// Quads that are rebuilt every frame and drawn with one call. Arrays only grow; a steady scene allocates nothing.
public sealed class FxQuadMesh : IDisposable {
	[StructLayout(LayoutKind.Sequential)]
	public struct Vertex { public Vector3 P; public Color32 C; public Vector2 Uv; }

	static readonly VertexAttributeDescriptor[] Layout = {
		new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
		new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
		new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
	};
	const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices |
		MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;
	const int MaxQuads = 16000; // 16-bit indices

	Vertex[] data = new Vertex[256 * 4];
	Mesh mesh;
	int capacity;
	public Material Material { get; }
	public int Quads { get; private set; }

	public FxQuadMesh(string name, bool additive, bool font, int queue) {
		mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
		mesh.MarkDynamic();
		var shader = Resources.Load<Shader>("Shaders/Fx/FxMesh");
		if (shader == null) { Debug.LogError("Effect shader missing: Resources/Shaders/Fx/FxMesh"); return; }
		Material = new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave, renderQueue = queue };
		Material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
		Material.SetFloat("_Additive", additive ? 1 : 0);
		if (font) Material.EnableKeyword("_FX_FONT");
	}

	public void Clear() { Quads = 0; }

	public void Add(in Vertex a, in Vertex b, in Vertex c, in Vertex d) {
		if (Quads >= MaxQuads) return;
		int i = Quads++ * 4;
		if (i + 4 > data.Length) Array.Resize(ref data, data.Length * 2);
		data[i] = a; data[i + 1] = b; data[i + 2] = c; data[i + 3] = d;
	}

	void Grow() {
		capacity = Mathf.Min(MaxQuads, data.Length / 4);
		mesh.Clear();
		mesh.SetVertexBufferParams(capacity * 4, Layout);
		mesh.SetIndexBufferParams(capacity * 6, IndexFormat.UInt16);
		var index = new ushort[capacity * 6];
		for (int q = 0, k = 0, v = 0; q < capacity; q++, v += 4) {
			index[k++] = (ushort)v; index[k++] = (ushort)(v + 1); index[k++] = (ushort)(v + 2);
			index[k++] = (ushort)v; index[k++] = (ushort)(v + 2); index[k++] = (ushort)(v + 3);
		}
		mesh.SetIndexBufferData(index, 0, 0, index.Length, Quiet);
		mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
		mesh.subMeshCount = 1;
	}

	/// Draws the quads, whose vertices are in the space of 'toWorld'.
	public void Draw(in Matrix4x4 toWorld, int layer) {
		if (Quads == 0 || Material == null) return;
		if (Quads > capacity) Grow();
		mesh.SetVertexBufferData(data, 0, 0, Quads * 4, 0, Quiet);
		mesh.SetSubMesh(0, new SubMeshDescriptor(0, Quads * 6) { bounds = mesh.bounds, vertexCount = Quads * 4 }, Quiet);
		var rp = new RenderParams(Material) {
			worldBounds = new Bounds(toWorld.GetColumn(3), Vector3.one * 2000), layer = layer,
			shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
			lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
		};
		Graphics.RenderMesh(rp, mesh, 0, toWorld);
	}

	public void Dispose() { FxUtil.Destroy(mesh); FxUtil.Destroy(Material); mesh = null; }
}

/// Damage numbers, status words and other text in the world, in the game's own pixel font. Characters the font lacks
/// (Chinese, Korean, ...) come from the system's fonts.
public sealed class FxText : IDisposable {
	struct Entry { public string Text; public Vector3 Pos, Right, Up; public float Height; public Color32 Color; }

	const int GlyphSize = 32;
	readonly Font font;
	readonly FxQuadMesh mesh;
	Entry[] entries = new Entry[32];
	int count;

	public int Count => count;
	public bool Ready => font != null && mesh.Material != null;

	public FxText() {
		font = Resources.Load<Font>("Fx/pixel_font");
		if (font == null) {
			Debug.LogError("Font missing: Resources/Fx/pixel_font");
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}
		mesh = new FxQuadMesh("fx text", false, true, (int)RenderQueue.Transparent + 60);
	}

	public void Clear() { count = 0; }

	/// 'height' is the height of a line, 'pos' its middle.
	public void Add(string text, Vector3 pos, Vector3 right, Vector3 up, float height, Color32 color) {
		if (string.IsNullOrEmpty(text) || color.a == 0) return;
		if (count == entries.Length) Array.Resize(ref entries, count * 2);
		entries[count++] = new Entry { Text = text, Pos = pos, Right = right, Up = up, Height = height, Color = color };
	}

	public void Draw(in Matrix4x4 toWorld, int layer) {
		mesh.Clear();
		if (count == 0 || font == null || mesh.Material == null) return;
		// all requests first: a request may rebuild the atlas and move the glyphs already in it
		for (int i = 0; i < count; i++) font.RequestCharactersInTexture(entries[i].Text, GlyphSize, FontStyle.Normal);
		for (int i = 0; i < count; i++) Build(entries[i]);
		mesh.Material.mainTexture = font.material.mainTexture;
		mesh.Draw(toWorld, layer);
	}

	void Build(in Entry e) {
		int lines = 1;
		for (int i = 0; i < e.Text.Length; i++) if (e.Text[i] == '\n') lines++;
		float scale = e.Height / GlyphSize;
		float y = (lines - 1) * 0.5f * GlyphSize - GlyphSize * 0.34f; // baseline of the first line
		for (int start = 0; start <= e.Text.Length;) {
			int end = e.Text.IndexOf('\n', start);
			if (end < 0) end = e.Text.Length;
			float w = 0;
			for (int i = start; i < end; i++) if (font.GetCharacterInfo(e.Text[i], out var g, GlyphSize)) w += g.advance;
			float x = -w / 2;
			for (int i = start; i < end; i++) {
				if (!font.GetCharacterInfo(e.Text[i], out var g, GlyphSize)) continue;
				if (g.glyphWidth > 0) {
					// a dark rim, then the letter; the rim lies a hair behind so that neighbours do not cut into it
					const float O = GlyphSize * 0.07f;
					var dark = new Color32(0, 0, 0, (byte)(e.Color.a * 3 / 4));
					Glyph(e, g, x - O, y, scale, dark); Glyph(e, g, x + O, y, scale, dark);
					Glyph(e, g, x, y - O, scale, dark); Glyph(e, g, x, y + O, scale, dark);
				}
				x += g.advance;
			}
			x = -w / 2;
			for (int i = start; i < end; i++) {
				if (!font.GetCharacterInfo(e.Text[i], out var g, GlyphSize)) continue;
				if (g.glyphWidth > 0) Glyph(e, g, x, y, scale, e.Color);
				x += g.advance;
			}
			y -= GlyphSize;
			start = end + 1;
		}
	}

	void Glyph(in Entry e, in CharacterInfo g, float x, float y, float s, Color32 c) {
		Vector3 r = e.Right * s, u = e.Up * s;
		float x0 = x + g.minX, x1 = x + g.maxX, y0 = y + g.minY, y1 = y + g.maxY;
		mesh.Add(
			new FxQuadMesh.Vertex { P = e.Pos + r * x0 + u * y0, C = c, Uv = g.uvBottomLeft },
			new FxQuadMesh.Vertex { P = e.Pos + r * x0 + u * y1, C = c, Uv = g.uvTopLeft },
			new FxQuadMesh.Vertex { P = e.Pos + r * x1 + u * y1, C = c, Uv = g.uvTopRight },
			new FxQuadMesh.Vertex { P = e.Pos + r * x1 + u * y0, C = c, Uv = g.uvBottomRight });
	}

	public void Dispose() => mesh.Dispose();
}
}
