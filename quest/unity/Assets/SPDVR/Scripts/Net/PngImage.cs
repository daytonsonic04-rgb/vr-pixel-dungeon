// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace SPDVR.Net {

/// Decodes the kinds of PNG the game has, on any thread, to exactly the pixels Unity's own decoder gives.
public sealed class PngImage {
	public int Width, Height;
	/// Bottom row first, as in a Texture2D.
	public Color32[] Pixels;

	/// Null for a file that is damaged or of a kind the game does not have (16 bits, interlaced).
	public static PngImage Decode(byte[] f) {
		try { return Read(f); } catch (Exception) { return null; }
	}

	static int Int(byte[] f, int at) => f[at] << 24 | f[at + 1] << 16 | f[at + 2] << 8 | f[at + 3];

	static PngImage Read(byte[] f) {
		if (f.Length < 33 || Int(f, 0) != unchecked((int)0x89504E47)) return null;
		int w = 0, h = 0, bits = 0, type = 0;
		byte[] palette = null, alpha = null;
		var packed = new MemoryStream(f.Length);
		for (int at = 8; at + 12 <= f.Length;) {
			int n = Int(f, at), name = Int(f, at + 4), d = at + 8;
			if (n < 0 || d + n > f.Length) return null;
			if (name == 0x49484452) { // IHDR
				w = Int(f, d); h = Int(f, d + 4); bits = f[d + 8]; type = f[d + 9];
				if (w <= 0 || h <= 0 || w > 8192 || h > 8192 || f[d + 12] != 0) return null;
			} else if (name == 0x504C5445) { palette = new byte[n]; Buffer.BlockCopy(f, d, palette, 0, n); } // PLTE
			else if (name == 0x74524E53) { alpha = new byte[n]; Buffer.BlockCopy(f, d, alpha, 0, n); } // tRNS
			else if (name == 0x49444154) packed.Write(f, d, n); // IDAT
			else if (name == 0x49454E44) break; // IEND
			at = d + n + 4;
		}
		int channels = type == 6 ? 4 : type == 2 ? 3 : type == 3 || type == 0 ? 1 : 0;
		if (w == 0 || channels == 0 || channels > 1 && bits != 8 || bits > 8 || type == 3 && palette == null) return null;
		// without a palette tRNS names one grey or colour that is transparent
		int clear = alpha == null || type == 3 || type == 6 ? -1 : type == 0 ? alpha[1] : alpha[1] << 16 | alpha[3] << 8 | alpha[5];

		int row = (w * channels * bits + 7) / 8, step = Math.Max(1, channels * bits / 8);
		var raw = new byte[(row + 1) * h];
		packed.Position = 2; // the zlib header
		using (var z = new DeflateStream(packed, CompressionMode.Decompress))
			for (int got = 0; got < raw.Length;) {
				int n = z.Read(raw, got, raw.Length - got);
				if (n <= 0) return null;
				got += n;
			}

		var px = new Color32[w * h];
		for (int y = 0; y < h; y++) {
			int start = y * (row + 1) + 1, above = start - row - 1, filter = raw[start - 1];
			for (int i = 0; i < row; i++) {
				int a = i >= step ? raw[start + i - step] : 0, b = y > 0 ? raw[above + i] : 0, c = i >= step && y > 0 ? raw[above + i - step] : 0;
				int add;
				switch (filter) {
					case 0: add = 0; break;
					case 1: add = a; break;
					case 2: add = b; break;
					case 3: add = (a + b) >> 1; break;
					case 4:
						int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
						add = pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
						break;
					default: return null;
				}
				raw[start + i] = (byte)(raw[start + i] + add);
			}
			int to = (h - 1 - y) * w;
			for (int x = 0; x < w; x++) {
				if (channels == 1) {
					int k = raw[start + x * bits / 8] >> (8 - bits - x * bits % 8) & (1 << bits) - 1;
					if (type == 0) { byte g = (byte)(k * 255 / ((1 << bits) - 1)); px[to + x] = new Color32(g, g, g, k == clear ? (byte)0 : (byte)255); }
					else px[to + x] = new Color32(palette[k * 3], palette[k * 3 + 1], palette[k * 3 + 2], alpha != null && k < alpha.Length ? alpha[k] : (byte)255);
				} else {
					int k = start + x * channels;
					px[to + x] = new Color32(raw[k], raw[k + 1], raw[k + 2], channels == 4 ? raw[k + 3] : (raw[k] << 16 | raw[k + 1] << 8 | raw[k + 2]) == clear ? (byte)0 : (byte)255);
				}
			}
		}
		return new PngImage { Width = w, Height = h, Pixels = px };
	}
}
}
