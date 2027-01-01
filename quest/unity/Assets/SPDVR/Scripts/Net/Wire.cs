// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Text;

namespace SPDVR.Net {

/// Message ids of quest/docs/PROTOCOL.md.
public static class Msg {
	public const int Version = 1;
	public const int DefaultPort = 47474;

	// client to server
	public const byte CHello = 1, CHandleCell = 2, CPointer = 3, CScroll = 4, CGameAction = 5, CStep = 6, CText = 7,
		CLifecycle = 8, CUiSize = 9, CQuickSlot = 10, CAck = 11, CPickUp = 12, CDebug = 100;

	// server to client
	public const byte HelloAck = 1, Scene = 2, Texture = 3, TextureGone = 4, Level = 5, Cells = 6, CustomTiles = 7,
		Visuals = 8, Chars = 9, Heaps = 10, Traps = 11, Plants = 12, Player = 13, Regions = 14, UiFrame = 15, Sound = 16,
		Music = 17, Event = 18, TextInput = 19, Targeting = 20, Log = 21, TickEnd = 22, CharExtra = 23, Hints = 24, Sight = 25, Ways = 26;
}

public sealed class ProtocolException : Exception {
	public ProtocolException(string m) : base(m) { }
}

/// Little endian reader over pinned memory. Every read is bounds checked.
public unsafe ref struct ByteReader {
	byte* p;
	readonly byte* end;
	readonly StringCache strings;

	public ByteReader(byte* start, int length, StringCache cache) { p = start; end = start + length; strings = cache; }

	public int Left => (int)(end - p);
	public byte* Ptr => p;

	byte* Take(int n) {
		if (n < 0 || end - p < n) throw new ProtocolException("message too short: need " + n + ", have " + (end - p));
		byte* r = p;
		p += n;
		return r;
	}

	public byte* Bytes(int n) => Take(n);
	public byte U8() => *Take(1);
	public sbyte I8() => (sbyte)*Take(1);
	public bool Bool() => *Take(1) != 0;
	public ushort U16() { byte* b = Take(2); return (ushort)(b[0] | b[1] << 8); }
	public short I16() { byte* b = Take(2); return (short)(b[0] | b[1] << 8); }
	public int I32() { byte* b = Take(4); return b[0] | b[1] << 8 | b[2] << 16 | b[3] << 24; }
	public uint U32() => (uint)I32();
	public float F32() { int i = I32(); return *(float*)&i; }
	public string Str() { int n = U16(); return strings.Get(Take(n), n); }
}

/// Turns UTF-8 bytes into strings without allocating when the same text was seen before.
public sealed unsafe class StringCache {
	const int Limit = 8192;

	struct Entry { public string Text; public byte[] Utf8; public int Next; }

	readonly Dictionary<ulong, int> heads = new Dictionary<ulong, int>(1024);
	readonly List<Entry> entries = new List<Entry>(1024);

	public int Count => entries.Count;

	public string Get(byte* b, int n) {
		if (n == 0) return "";
		ulong h = 14695981039346656037UL;
		for (int i = 0; i < n; i++) h = (h ^ b[i]) * 1099511628211UL;
		int head = -1;
		if (heads.TryGetValue(h, out int at)) {
			head = at;
			while (at >= 0) {
				Entry e = entries[at];
				if (Same(e.Utf8, b, n)) return e.Text;
				at = e.Next;
			}
		}
		if (entries.Count >= Limit) { entries.Clear(); heads.Clear(); head = -1; }
		var copy = new byte[n];
		for (int i = 0; i < n; i++) copy[i] = b[i];
		string s = Encoding.UTF8.GetString(copy);
		heads[h] = entries.Count;
		entries.Add(new Entry { Text = s, Utf8 = copy, Next = head });
		return s;
	}

	static bool Same(byte[] a, byte* b, int n) {
		if (a.Length != n) return false;
		for (int i = 0; i < n; i++) if (a[i] != b[i]) return false;
		return true;
	}
}

/// Growable little endian writer; <see cref="Begin"/> and <see cref="End"/> frame one message.
public sealed class ByteWriter {
	public byte[] Data;
	public int Length;
	int frameStart = -1;

	public ByteWriter(int capacity = 1024) { Data = new byte[capacity]; }

	void Need(int n) {
		if (Length + n <= Data.Length) return;
		Array.Resize(ref Data, Math.Max(Data.Length * 2, Length + n));
	}

	public void Clear() { Length = 0; frameStart = -1; }

	public ByteWriter Begin(byte type) { frameStart = Length; U32(0); U8(type); return this; }

	public void End() {
		uint n = (uint)(Length - frameStart - 4);
		Data[frameStart] = (byte)n; Data[frameStart + 1] = (byte)(n >> 8);
		Data[frameStart + 2] = (byte)(n >> 16); Data[frameStart + 3] = (byte)(n >> 24);
		frameStart = -1;
	}

	public ByteWriter U8(int v) { Need(1); Data[Length++] = (byte)v; return this; }
	public ByteWriter Bool(bool v) => U8(v ? 1 : 0);
	public ByteWriter U16(int v) { Need(2); Data[Length++] = (byte)v; Data[Length++] = (byte)(v >> 8); return this; }
	public ByteWriter I32(int v) => U32((uint)v);
	public ByteWriter U32(uint v) {
		Need(4);
		Data[Length++] = (byte)v; Data[Length++] = (byte)(v >> 8); Data[Length++] = (byte)(v >> 16); Data[Length++] = (byte)(v >> 24);
		return this;
	}
	public ByteWriter F32(float v) => I32(BitConverter.SingleToInt32Bits(v));
	public ByteWriter Bytes(byte[] b, int offset, int n) { Need(n); Buffer.BlockCopy(b, offset, Data, Length, n); Length += n; return this; }
	public ByteWriter Str(string s) {
		s = s ?? "";
		int n = Encoding.UTF8.GetByteCount(s);
		if (n > ushort.MaxValue) throw new ArgumentException("string longer than 65535 bytes");
		U16(n);
		Need(n);
		Encoding.UTF8.GetBytes(s, 0, s.Length, Data, Length);
		Length += n;
		return this;
	}
}
}
