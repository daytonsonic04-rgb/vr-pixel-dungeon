// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace SPDVR.Net {

/// A texture of the game. The instance stays the same while its texId lives; Tex may be replaced when Version grows.
/// Orientation is Unity's (first row at the bottom); UvRect and the pixel methods take the game's y-down pixels.
public sealed class GameTexture {
	public int Id { get; internal set; }
	/// Asset path, or null for a texture the game made at run time.
	public string Path { get; internal set; }
	public int Width { get; internal set; }
	public int Height { get; internal set; }
	/// RGBA32, sRGB, point filtered, clamped, no mipmaps, readable.
	public Texture2D Tex { get; internal set; }
	public int Version { get; internal set; }
	/// False when the asset could not be loaded and a placeholder is shown.
	public bool Ok { get; internal set; }

	/// xMin, yMin, xMax, yMax in UV space for a frame in y-down texture pixels.
	public Vector4 UvRect(in TexFrame f) => UvRect(f.X, f.Y, f.W, f.H);
	public Vector4 UvRect(float x, float y, float w, float h) =>
		new Vector4(x / Width, 1f - (y + h) / Height, (x + w) / Width, 1f - y / Height);

	/// All pixels, bottom row first. Valid until the texture changes.
	public NativeArray<Color32> RawPixels() => Tex.GetRawTextureData<Color32>();

	/// Copies a frame, top row first, into dst (at least w*h). Pixels outside the texture become transparent.
	public void CopyFrame(in TexFrame f, Color32[] dst) {
		var src = RawPixels();
		int i = 0;
		for (int y = f.Y; y < f.Y + f.H; y++) {
			int row = (Height - 1 - y) * Width;
			for (int x = f.X; x < f.X + f.W; x++)
				dst[i++] = (uint)x < (uint)Width && (uint)y < (uint)Height ? src[row + x] : default;
		}
	}
}

/// Looks up the game's textures by the ids used in frames.
public sealed class GameTextures {
	readonly Dictionary<int, GameTexture> byId = new Dictionary<int, GameTexture>();
	readonly Dictionary<string, GameTexture> byPath = new Dictionary<string, GameTexture>();

	public IEnumerable<KeyValuePair<int, GameTexture>> All => byId;

	/// Null when the id is unknown.
	public GameTexture Get(int texId) => byId.TryGetValue(texId, out var t) ? t : null;

	/// Loads an asset the game has not announced itself, such as a tileset named in the Level message. Cached; the
	/// result is never null, see GameTexture.Ok.
	public GameTexture Load(string path) {
		if (byPath.TryGetValue(path, out var t)) return t;
		t = new GameTexture { Id = 0, Path = path };
		byte[] file = AssetSource.Read(path);
		var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
		t.Ok = file != null && tex.LoadImage(file, false);
		if (!t.Ok) {
			Debug.LogError("Game asset missing or unreadable: " + path);
			tex.Reinitialize(2, 2, TextureFormat.RGBA32, false);
			tex.SetPixels32(new[] { Pink, Dark, Dark, Pink });
			tex.Apply(false, false);
		} else if (tex.format != TextureFormat.RGBA32) {
			var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false, false);
			copy.SetPixels32(tex.GetPixels32());
			copy.Apply(false, false);
			UiSurface.Kill(tex);
			tex = copy;
		}
		Setup(tex, path);
		t.Tex = tex;
		t.Width = tex.width;
		t.Height = tex.height;
		t.Version = 1;
		byPath.Add(path, t);
		return t;
	}

	public bool Has(string path) => byPath.ContainsKey(path);

	/// Takes over an asset that was decoded elsewhere, see TexturePreload: the same texture as Load would make.
	internal void Put(string path, PngImage image) {
		if (byPath.ContainsKey(path)) return;
		var tex = new Texture2D(image.Width, image.Height, TextureFormat.RGBA32, false, false);
		tex.SetPixelData(image.Pixels, 0);
		tex.Apply(false, false);
		Setup(tex, path);
		byPath.Add(path, new GameTexture { Path = path, Tex = tex, Width = image.Width, Height = image.Height, Version = 1, Ok = true });
	}

	static readonly Color32 Pink = new Color32(255, 0, 255, 255), Dark = new Color32(40, 0, 40, 255);

	static void Setup(Texture2D tex, string name) {
		tex.name = name;
		tex.filterMode = FilterMode.Point;
		tex.wrapMode = TextureWrapMode.Clamp;
		tex.hideFlags = HideFlags.DontSave;
	}

	internal GameTexture SetAsset(int id, string path, int w, int h) {
		var t = Load(path);
		if (t.Ok && w > 0 && (t.Width != w || t.Height != h))
			Debug.LogWarning("Asset " + path + " is " + t.Width + "x" + t.Height + ", the host says " + w + "x" + h);
		if (byId.TryGetValue(id, out var old) && old != t) Release(old);
		if (t.Id != 0 && t.Id != id && byId.TryGetValue(t.Id, out var self) && self == t) {
			// the same file under a second id: a separate handle that shares the pixels
			t = new GameTexture { Path = path, Tex = t.Tex, Width = t.Width, Height = t.Height, Version = t.Version, Ok = t.Ok };
		}
		t.Id = id;
		byId[id] = t;
		return t;
	}

	internal unsafe GameTexture SetRaw(int id, int w, int h, byte* rgbaTopDown) {
		if (w == 0 || h == 0) throw new ProtocolException("empty texture");
		if (!byId.TryGetValue(id, out var t) || t.Path != null) byId[id] = t = new GameTexture { Id = id };
		if (t.Tex == null || t.Width != w || t.Height != h) {
			if (t.Tex != null) UiSurface.Kill(t.Tex);
			t.Tex = new Texture2D(w, h, TextureFormat.RGBA32, false, false);
			Setup(t.Tex, "dynamic " + id);
			t.Width = w;
			t.Height = h;
		}
		var dst = t.Tex.GetRawTextureData<byte>();
		byte* d = (byte*)Unity.Collections.LowLevel.Unsafe.NativeArrayUnsafeUtility.GetUnsafePtr(dst);
		long stride = w * 4L;
		for (int y = 0; y < h; y++) System.Buffer.MemoryCopy(rgbaTopDown + y * stride, d + (h - 1 - y) * stride, stride, stride);
		t.Tex.Apply(false, false);
		t.Ok = true;
		t.Version++;
		return t;
	}

	internal void Remove(int id) {
		if (!byId.TryGetValue(id, out var t)) return;
		byId.Remove(id);
		Release(t);
	}

	/// Drops all ids; files stay cached for the next connection.
	internal void Forget() {
		foreach (var t in byId.Values) Release(t);
		byId.Clear();
	}

	static void Release(GameTexture t) {
		t.Id = 0;
		if (t.Path == null && t.Tex != null) { UiSurface.Kill(t.Tex); t.Tex = null; }
	}
}
}
