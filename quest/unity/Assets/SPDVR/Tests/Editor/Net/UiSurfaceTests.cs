// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using NUnit.Framework;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Tests.Net {

/// FAILS IF: the texture on the GPU differs from the picture that was sent, after a full or a partial upload, after the
/// texture was lost, or after its content was lost while the app was paused.
public unsafe class UiSurfaceTests {
	const int W = 300, H = 200;
	UiSurface ui;

	[SetUp] public void Make() {
		if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Fail("needs a graphics device");
		ui = new UiSurface();
		Fill(0, 0, W, H, 1);
		ui.Upload();
	}
	[TearDown] public void Drop() => ui.Dispose();

	static Color32 Colour(int x, int y, int seed) => new Color32((byte)(x * seed), (byte)(y * 3 + seed), (byte)(x ^ y), 255);

	void Fill(int x, int y, int w, int h, int seed) {
		var c = new Color32[w * h];
		for (int i = 0; i < c.Length; i++) c[i] = Colour(x + i % w, y + i / w, seed);
		fixed (Color32* p = c) ui.Write(W, H, x, y, w, h, (byte*)p);
	}

	Color32[] Gpu() {
		var old = RenderTexture.active;
		RenderTexture.active = ui.Texture;
		var t = new Texture2D(W, H, TextureFormat.RGBA32, false, true);
		t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
		RenderTexture.active = old;
		var c = t.GetPixels32();
		Object.DestroyImmediate(t);
		return c;
	}

	int Wrong() {
		var gpu = Gpu();
		// ReadPixels may give the rows in either order, depending on the graphics API; the picture is not symmetrical
		int same = 0, flipped = 0;
		for (int y = 0; y < H; y++)
			for (int x = 0; x < W; x++) {
				var c = ui.Pixel(x, y);
				if (!c.Equals(gpu[y * W + x])) same++;
				if (!c.Equals(gpu[(H - 1 - y) * W + x])) flipped++;
			}
		return Mathf.Min(same, flipped);
	}

	void Wipe() {
		var old = RenderTexture.active;
		RenderTexture.active = ui.Texture;
		GL.Clear(false, true, Color.clear);
		RenderTexture.active = old;
	}

	[Test] public void APartialUploadArrives() {
		Assert.AreEqual(0, Wrong());
		Fill(120, 60, 50, 90, 7);
		Assert.Greater(Wrong(), 1000); // not uploaded yet, so the comparison can tell
		ui.Upload();
		Assert.AreEqual(0, Wrong());
	}

	[Test] public void ALostTextureIsFilledAgain() {
		ui.Texture.Release();
		ui.Upload();
		Assert.AreEqual(0, Wrong());
	}

	[Test] public void LostContentComesBackAfterAPause() {
		Wipe();
		ui.Upload();
		Assert.Greater(Wrong(), 1000);
		ui.Invalidate();
		ui.Upload();
		Assert.AreEqual(0, Wrong());
	}
}
}
