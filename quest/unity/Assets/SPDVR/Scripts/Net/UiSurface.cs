// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace SPDVR.Net {

/// The original UI as one texture. Its content is premultiplied RGBA in gamma space with the TOP row at v = 0, so
/// uv = (x / Width, y / Height) for surface pixels with y down. Draw it with the shader "SPDVR/UISurface".
/// The texture has mipmaps, and only the changed parts are uploaded.
public sealed unsafe class UiSurface : IDisposable {
	const int Tile = 128;
	const int RingSize = 96;      // tile textures; none is reused within the frames the GPU may still be reading
	const int MaxTilesPerFrame = 24; // beyond this one full upload is cheaper

	public int Width { get; private set; }
	public int Height { get; private set; }
	public bool Valid => Width > 0;
	/// The texture to draw. Replaced when the size changes (see Resized).
	public RenderTexture Texture { get; private set; }
	/// Grows whenever the picture changed.
	public int Version { get; private set; }
	public readonly Signal Resized = new Signal();

	Texture2D shadow;             // the whole picture on the CPU, and the source of full uploads
	NativeArray<Color32> pixels;
	bool[] dirty = Array.Empty<bool>();
	int tilesX, tilesY, dirtyCount;
	readonly Texture2D[] ring = new Texture2D[RingSize];
	int ringNext;
	NativeArray<byte> scratch;

	internal byte* Scratch(int size) {
		if (!scratch.IsCreated || scratch.Length < size) {
			if (scratch.IsCreated) scratch.Dispose();
			scratch = new NativeArray<byte>(Mathf.NextPowerOfTwo(Mathf.Max(size, 1 << 16)), Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
		}
		return (byte*)scratch.GetUnsafePtr();
	}

	internal void Write(int surfaceW, int surfaceH, int x, int y, int w, int h, byte* rgba) {
		if (surfaceW != Width || surfaceH != Height) Resize(surfaceW, surfaceH);
		if (w == 0 || h == 0) return;
		var dst = (byte*)pixels.GetUnsafePtr();
		long row = w * 4L;
		for (int i = 0; i < h; i++) Buffer.MemoryCopy(rgba + i * row, dst + ((y + i) * (long)Width + x) * 4, row, row);
		for (int ty = y / Tile; ty <= (y + h - 1) / Tile; ty++)
			for (int tx = x / Tile; tx <= (x + w - 1) / Tile; tx++) {
				int t = ty * tilesX + tx;
				if (!dirty[t]) { dirty[t] = true; dirtyCount++; }
			}
	}

	void Resize(int w, int h) {
		Release();
		Width = w; Height = h;
		if (w == 0 || h == 0) return;
		shadow = new Texture2D(w, h, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.DontInitializePixels) {
			name = "UI upload", hideFlags = HideFlags.DontSave
		};
		pixels = shadow.GetRawTextureData<Color32>();
		UnsafeUtility.MemClear(pixels.GetUnsafePtr(), pixels.Length * 4L);
		var d = new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, 0) { useMipMap = true, autoGenerateMips = false };
		Texture = new RenderTexture(d) {
			name = "UI surface", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
		};
		Texture.Create();
		tilesX = (w + Tile - 1) / Tile; tilesY = (h + Tile - 1) / Tile;
		dirty = new bool[tilesX * tilesY];
		for (int i = 0; i < dirty.Length; i++) dirty[i] = true;
		dirtyCount = dirty.Length;
		Version++;
		Resized.Fire();
	}

	/// Uploads the whole picture with the next frame: the GPU's copy may be lost while the app was paused.
	public void Invalidate() {
		for (int i = 0; i < dirty.Length; i++) dirty[i] = true;
		dirtyCount = dirty.Length;
	}

	/// Uploads what changed. Called once per frame.
	internal void Upload() {
		if (Valid && !Texture.IsCreated()) { Texture.Create(); Invalidate(); }
		if (dirtyCount == 0 || !Valid) return;
		Version++;
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { ClearDirty(); return; }
		if (dirtyCount > MaxTilesPerFrame || (SystemInfo.copyTextureSupport & CopyTextureSupport.TextureToRT) == 0) {
			shadow.Apply(false, false);
			if ((SystemInfo.copyTextureSupport & CopyTextureSupport.TextureToRT) != 0) Graphics.CopyTexture(shadow, 0, 0, Texture, 0, 0);
			else Graphics.Blit(shadow, Texture);
		} else {
			var src = (Color32*)pixels.GetUnsafeReadOnlyPtr();
			for (int ty = 0; ty < tilesY; ty++)
				for (int tx = 0; tx < tilesX; tx++) {
					if (!dirty[ty * tilesX + tx]) continue;
					int x = tx * Tile, y = ty * Tile, w = Mathf.Min(Tile, Width - x), h = Mathf.Min(Tile, Height - y);
					var t = NextTile();
					var dst = (Color32*)t.GetRawTextureData<Color32>().GetUnsafePtr();
					for (int i = 0; i < h; i++) UnsafeUtility.MemCpy(dst + i * Tile, src + (y + i) * Width + x, w * 4L);
					t.Apply(false, false);
					Graphics.CopyTexture(t, 0, 0, 0, 0, w, h, Texture, 0, 0, x, y);
				}
		}
		Texture.GenerateMips();
		ClearDirty();
	}

	void ClearDirty() { Array.Clear(dirty, 0, dirty.Length); dirtyCount = 0; }

	Texture2D NextTile() {
		int i = ringNext;
		ringNext = (ringNext + 1) % RingSize;
		if (ring[i] == null)
			ring[i] = new Texture2D(Tile, Tile, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.DontInitializePixels) { name = "UI tile", hideFlags = HideFlags.DontSave };
		return ring[i];
	}

	/// Premultiplied colour of one pixel, y down; transparent outside.
	public Color32 Pixel(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height ? pixels[y * Width + x] : default;

	/// UV rectangle (xMin, yTop, xMax, yBottom) of a region in surface pixels.
	public Vector4 UvRect(float x, float y, float w, float h) =>
		new Vector4(x / Width, y / Height, (x + w) / Width, (y + h) / Height);

	/// The picture as PNG, for tests and debugging.
	public byte[] EncodePng() {
		if (!Valid) return null;
		var t = new Texture2D(Width, Height, TextureFormat.RGBA32, false, true);
		var d = t.GetRawTextureData<Color32>();
		for (int y = 0; y < Height; y++) NativeArray<Color32>.Copy(pixels, y * Width, d, (Height - 1 - y) * Width, Width);
		byte[] png = t.EncodeToPNG();
		if (Application.isPlaying) UnityEngine.Object.Destroy(t); else UnityEngine.Object.DestroyImmediate(t);
		return png;
	}

	void Release() {
		if (shadow != null) Kill(shadow);
		if (Texture != null) { Texture.Release(); Kill(Texture); }
		shadow = null; Texture = null; pixels = default;
	}

	internal static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

	public void Dispose() {
		Release();
		Width = Height = 0;
		foreach (var t in ring) if (t != null) Kill(t);
		Array.Clear(ring, 0, ring.Length);
		if (scratch.IsCreated) scratch.Dispose();
	}
}
}
