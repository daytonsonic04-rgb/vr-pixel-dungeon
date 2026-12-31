// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Net;

namespace SPDVR.Tests.Net {

public unsafe class Lz4Tests {
	static int Decode(byte[] src, byte[] dst, int cap) {
		fixed (byte* s = src.Length == 0 ? new byte[1] : src) fixed (byte* d = dst.Length == 0 ? new byte[1] : dst)
			return Lz4.Decode(s, src.Length, d, cap);
	}

	/// A plain greedy compressor, so that the decoder is tested with literals, long runs and overlapping matches.
	internal static byte[] Compress(byte[] a) {
		var o = new List<byte>();
		var last = new Dictionary<uint, int>();
		int anchor = 0, i = 0, limit = a.Length - 12;
		while (i < limit) {
			uint k = BitConverter.ToUInt32(a, i);
			bool hit = last.TryGetValue(k, out int m) && i - m <= 65535;
			last[k] = i;
			if (!hit) { i++; continue; }
			int n = 4;
			while (i + n < a.Length - 5 && a[m + n] == a[i + n]) n++;
			Sequence(o, a, anchor, i - anchor, i - m, n);
			i += n;
			anchor = i;
		}
		Sequence(o, a, anchor, a.Length - anchor, 0, 0);
		return o.ToArray();
	}

	static void Sequence(List<byte> o, byte[] a, int from, int literals, int offset, int match) {
		int ml = match - 4;
		o.Add((byte)(Math.Min(literals, 15) << 4 | (match == 0 ? 0 : Math.Min(ml, 15))));
		if (literals >= 15) Long(o, literals - 15);
		for (int i = 0; i < literals; i++) o.Add(a[from + i]);
		if (match == 0) return;
		o.Add((byte)offset); o.Add((byte)(offset >> 8));
		if (ml >= 15) Long(o, ml - 15);
	}
	static void Long(List<byte> o, int v) { while (v >= 255) { o.Add(255); v -= 255; } o.Add((byte)v); }

	[Test] public void DecodesAHandMadeBlock() {
		// "abcd", then 8 bytes from 4 back (overlapping), then the literals "xy"
		var src = new byte[] { 0x44, (byte)'a', (byte)'b', (byte)'c', (byte)'d', 4, 0, 0x20, (byte)'x', (byte)'y' };
		var dst = new byte[14];
		Assert.AreEqual(14, Decode(src, dst, 14));
		Assert.AreEqual("abcdabcdabcdxy", System.Text.Encoding.ASCII.GetString(dst));
	}

	[Test] public void RoundTrips([Values(0, 1, 13, 100, 5000, 300000)] int size, [Values(1, 3, 40, 256)] int alphabet) {
		var r = new Random(size * 31 + alphabet);
		var a = new byte[size];
		for (int i = 0; i < size; i++) a[i] = i > 40 && r.Next(3) > 0 ? a[i - 1 - r.Next(1, 40)] : (byte)r.Next(alphabet);
		var back = new byte[size];
		Assert.AreEqual(size, Decode(Compress(a), back, size));
		CollectionAssert.AreEqual(a, back);
	}

	[Test] public void CorruptInputNeverWritesOutside() {
		var r = new Random(5);
		var a = new byte[2000];
		for (int i = 0; i < a.Length; i++) a[i] = (byte)(i / 9);
		var good = Compress(a);
		for (int round = 0; round < 3000; round++) {
			var bad = (byte[])good.Clone();
			for (int k = 0; k < 3; k++) bad[r.Next(bad.Length)] = (byte)r.Next(256);
			if (round % 3 == 0) Array.Resize(ref bad, r.Next(bad.Length));
			var dst = new byte[a.Length + 64];
			for (int i = a.Length; i < dst.Length; i++) dst[i] = 0xCD;
			int n = Decode(bad, dst, a.Length);
			Assert.LessOrEqual(n, a.Length);
			for (int i = a.Length; i < dst.Length; i++) Assert.AreEqual(0xCD, dst[i], "wrote past the end");
		}
	}
}
}
