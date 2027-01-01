// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SPDVR.Net {

public enum PointerPhase : byte { Down, Up, Move, Hover, Cancel }
public enum TextKind : byte { Insert, Backspace, Enter, Cancel, ReplaceAll }
public enum LifecycleOp : byte { Pause, Resume, Quit }

/// Everything the client can tell the game. All methods are for the main thread, cheap, and do nothing while disconnected.
public interface IGameInput {
	/// button: 0 left, 1 right, 2 middle, 3 pointed at with the trigger (see InteractionController.Pointed).
	void HandleCell(int cell, int button = 0);
	void Pointer(PointerPhase phase, float x, float y, int pointer = 0, int button = 0);
	void Scroll(float x, float y, float amount);
	void GameAction(string name, bool pressed);
	/// Presses and releases an SPDAction, for example "wait".
	void TapAction(string name);
	void Step(int dx, int dy);
	void Text(TextKind kind, string text = "");
	void Lifecycle(LifecycleOp op);
	/// Remembered and sent again after a reconnect.
	void UiSize(int w, int h, float density);
	void QuickSlot(int slot, bool longPress = false);
	void PickUp();
	void DebugCommand(string command);
}

/// The connection to the game host. One thread reads whole ticks into pooled buffers, one writes; the main thread
/// applies the ticks in Pump(). Reconnects by itself until it is disposed.
public sealed class BridgeClient : IGameInput, IDisposable {
	const int MaxFrame = 64 << 20;
	const int MaxQueued = 240; // ticks; then the reader waits and TCP pushes back
	const int Ready = 64;      // batches made at the start, 4 MB: a second of ticks can wait for a late frame without new memory
	const int Big = 1 << 22, MaxBig = 3; // do not hoard buffers of whole-screen updates

	enum BatchKind : byte { Tick, Connected, Disconnected }
	struct FrameRef { public byte Type; public int Offset, Length; }

	sealed class Batch {
		public BatchKind Kind;
		public string Reason;
		public byte[] Data = new byte[1 << 16];
		public int Length;
		public bool HasVisuals, HasAck;
		public uint Tick;
		public readonly List<FrameRef> Frames = new List<FrameRef>(32);
		public void Clear() { Kind = BatchKind.Tick; Reason = null; Length = 0; HasVisuals = HasAck = false; Frames.Clear(); }
	}

	public readonly GameState State;
	public readonly StateDecoder Decoder;
	readonly UiSurface ui;

	readonly object gate = new object();       // guards queue, free, bigFree, port, token, generation
	readonly Queue<Batch> queue = new Queue<Batch>(MaxQueued);
	readonly Stack<Batch> free = new Stack<Batch>(MaxQueued);
	int bigFree;                               // how many in free are over Big
	string host = "127.0.0.1";
	int port;
	string token = "";

	readonly object sendGate = new object();   // guards outgoing, live
	ByteWriter outgoing = new ByteWriter(4096), sending = new ByteWriter(4096);
	bool live;

	Thread reader, writer;
	volatile bool stopping;
	volatile Socket socket;
	FileStream record;
	int uiW, uiH;
	float uiDensity = 1;

	// ---- statistics for the debug overlay
	public long BytesReceived { get; private set; }
	public int TicksApplied { get; private set; }
	public string LastError { get; private set; } = "";
	public int Connections { get; private set; }

	public BridgeClient(GameState state, GameTextures textures, UiSurface ui) {
		State = state;
		this.ui = ui;
		Decoder = new StateDecoder(state, textures, ui);
		for (int i = 0; i < Ready; i++) free.Push(new Batch());
	}

	/// Starts connecting to 127.0.0.1:port, or changes the address of a running client.
	public void Connect(int port, string token) {
		lock (gate) { this.port = port; this.token = token ?? ""; }
		if (reader != null) { CloseSocket(); return; }
		reader = new Thread(ReadLoop) { Name = "SPDVR bridge in", IsBackground = true };
		writer = new Thread(WriteLoop) { Name = "SPDVR bridge out", IsBackground = true };
		reader.Start();
		writer.Start();
	}

	/// Saves every received byte to a file that tests can replay. Call before Connect.
	public void RecordTo(string file) { record = new FileStream(file, FileMode.Create, FileAccess.Write); }

	void CloseSocket() { var s = socket; if (s != null) try { s.Close(); } catch (Exception) { } }

	public void Dispose() {
		if (stopping) return;
		stopping = true;
		lock (sendGate) Monitor.PulseAll(sendGate);
		lock (gate) Monitor.PulseAll(gate);
		CloseSocket();
		reader?.Join(1000);
		writer?.Join(1000);
		record?.Dispose();
	}

	// ---------------------------------------------------------------- main thread

	/// Applies all ticks received so far, in order, and informs the subscribers of each. Once per frame.
	public unsafe void Pump() {
		while (true) {
			Batch b;
			bool newerVisuals = false;
			lock (gate) {
				if (queue.Count == 0) break;
				b = queue.Dequeue();
				foreach (var q in queue) { // a struct enumerator: no garbage
					if (q.Kind != BatchKind.Tick) break;
					if (q.HasVisuals) { newerVisuals = true; break; }
				}
				Monitor.PulseAll(gate);
			}
			switch (b.Kind) {
				case BatchKind.Connected:
					Decoder.ResetState();
					State.Connected = true;
					Connections++;
					LastError = "";
					State.ConnectionChanged.Fire();
					break;
				case BatchKind.Disconnected:
					LastError = b.Reason ?? "";
					if (State.Connected) {
						State.Connected = false;
						Decoder.ResetState();
						State.ConnectionChanged.Fire();
					}
					break;
				default:
					Decoder.SkipVisuals = newerVisuals;
					fixed (byte* p = b.Data)
						for (int i = 0; i < b.Frames.Count; i++) {
							var f = b.Frames[i];
							Decoder.Apply(f.Type, p + f.Offset, f.Length);
						}
					Decoder.SkipVisuals = false;
					Decoder.Dispatch();
					TicksApplied++;
					if (b.HasAck) Ack(b.Tick);
					break;
			}
			Recycle(b);
		}
		ui.Upload();
	}

	/// True once if Begin/End may be used: the connection is up. Holds sendGate until EndSend.
	bool BeginSend(byte type) {
		Monitor.Enter(sendGate);
		if (!live) { Monitor.Exit(sendGate); return false; }
		outgoing.Begin(type);
		return true;
	}

	void EndSend() {
		outgoing.End();
		Monitor.PulseAll(sendGate);
		Monitor.Exit(sendGate);
	}

	void Ack(uint tick) { if (BeginSend(Msg.CAck)) { outgoing.U32(tick); EndSend(); } }

	/// The last cell that was clicked, and how many have been: a walk may begin with each.
	public int ClickedCell { get; private set; } = -1;
	public int Clicks { get; private set; }

	public void HandleCell(int cell, int button = 0) { if (button != 1) { ClickedCell = cell; Clicks++; } if (BeginSend(Msg.CHandleCell)) { outgoing.I32(cell).U8(button); EndSend(); } }
	public void Pointer(PointerPhase phase, float x, float y, int pointer = 0, int button = 0) {
		if (BeginSend(Msg.CPointer)) { outgoing.U8((int)phase).U8(pointer).U8(button).F32(x).F32(y); EndSend(); }
	}
	public void Scroll(float x, float y, float amount) { if (BeginSend(Msg.CScroll)) { outgoing.F32(x).F32(y).F32(amount); EndSend(); } }
	public void GameAction(string name, bool pressed) { if (BeginSend(Msg.CGameAction)) { outgoing.Str(name).Bool(pressed); EndSend(); } }
	public void TapAction(string name) { GameAction(name, true); GameAction(name, false); }
	public void Step(int dx, int dy) { if (BeginSend(Msg.CStep)) { outgoing.U8(dx).U8(dy); EndSend(); } }
	public void Text(TextKind kind, string text = "") { if (BeginSend(Msg.CText)) { outgoing.U8((int)kind).Str(text); EndSend(); } }
	public void Lifecycle(LifecycleOp op) { if (BeginSend(Msg.CLifecycle)) { outgoing.U8((int)op); EndSend(); } }
	public void UiSize(int w, int h, float density) {
		lock (sendGate) { uiW = w; uiH = h; uiDensity = density; }
		if (BeginSend(Msg.CUiSize)) { WriteUiSize(); EndSend(); }
	}
	void WriteUiSize() => outgoing.U16(uiW).U16(uiH).F32(uiDensity);
	public void QuickSlot(int slot, bool longPress = false) { if (BeginSend(Msg.CQuickSlot)) { outgoing.U8(slot).Bool(longPress); EndSend(); } }
	public void PickUp() { if (BeginSend(Msg.CPickUp)) EndSend(); }
	public void DebugCommand(string command) { if (BeginSend(Msg.CDebug)) { outgoing.Str(command); EndSend(); } }

	/// Waits until everything sent so far was handed to the system, for example before the app is suspended.
	public bool Flush(int milliseconds) {
		var clock = Stopwatch.StartNew();
		lock (sendGate) {
			while (live && (outgoing.Length > 0 || sendingNow)) {
				int left = milliseconds - (int)clock.ElapsedMilliseconds;
				if (left <= 0) return false;
				Monitor.Wait(sendGate, left);
			}
			return live;
		}
	}
	bool sendingNow;

	// ---------------------------------------------------------------- network threads

	void ReadLoop() {
		int wait = 50;
		while (!stopping) {
			int p; string t;
			lock (gate) { p = port; t = token; }
			string reason;
			bool connected = false;
			try {
				var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true, ReceiveBufferSize = 1 << 20 };
				socket = s;
				s.Connect(new IPEndPoint(IPAddress.Parse(host), p));
				lock (sendGate) {
					outgoing.Clear();
					outgoing.Begin(Msg.CHello).U16(Msg.Version).Str(t);
					outgoing.End();
					if (uiW > 0) { outgoing.Begin(Msg.CUiSize); WriteUiSize(); outgoing.End(); }
					live = true;
					Monitor.PulseAll(sendGate);
				}
				reason = Receive(s, ref connected);
			} catch (Exception e) {
				reason = e is SocketException se ? se.SocketErrorCode.ToString() : e.Message;
			}
			lock (sendGate) { live = false; Monitor.PulseAll(sendGate); }
			CloseSocket();
			socket = null;
			if (stopping) return;
			if (connected) wait = 50; // it worked before, so retry quickly
			var b = Take();
			b.Kind = BatchKind.Disconnected;
			b.Reason = reason;
			Post(b);
			Thread.Sleep(wait);
			wait = Math.Min(wait * 2, 1000);
		}
	}

	byte[] chunk = new byte[1 << 18];
	int chunkAt, chunkEnd;

	/// Fills dst completely; false at the end of the stream.
	bool ReadExactly(Socket s, byte[] dst, int offset, int count) {
		while (count > 0) {
			if (chunkAt == chunkEnd) {
				int n = count >= chunk.Length ? s.Receive(dst, offset, count, SocketFlags.None) : s.Receive(chunk, 0, chunk.Length, SocketFlags.None);
				if (n <= 0) return false;
				BytesReceived += n;
				if (count >= chunk.Length) { record?.Write(dst, offset, n); offset += n; count -= n; continue; }
				record?.Write(chunk, 0, n);
				chunkAt = 0;
				chunkEnd = n;
			}
			int k = Math.Min(count, chunkEnd - chunkAt);
			Buffer.BlockCopy(chunk, chunkAt, dst, offset, k);
			chunkAt += k; offset += k; count -= k;
		}
		return true;
	}

	/// Returns why the connection ended.
	string Receive(Socket s, ref bool connected) {
		var head = new byte[5];
		chunkAt = chunkEnd = 0;
		var b = Take();
		try {
			while (!stopping) {
				if (!ReadExactly(s, head, 0, 5)) return connected ? "the game host closed the connection" : "the game host refused the connection";
				uint length = (uint)(head[0] | head[1] << 8 | head[2] << 16 | head[3] << 24);
				if (length == 0 || length > MaxFrame) return "bad frame length " + length;
				byte type = head[4];
				int n = (int)length - 1;
				if (b.Length + n > b.Data.Length) Array.Resize(ref b.Data, Mathf.NextPowerOfTwo(b.Length + n));
				if (!ReadExactly(s, b.Data, b.Length, n)) return "the connection broke inside a message";
				if (!connected) {
					if (type != Msg.HelloAck) return "the host did not say hello";
					connected = true;
					var c = Take();
					c.Kind = BatchKind.Connected;
					Post(c);
				}
				var frame = new FrameRef { Type = type, Offset = b.Length, Length = n };
				if (type == Msg.UiFrame) Unpack(b, ref frame);
				b.Frames.Add(frame);
				if (type == Msg.Visuals) b.HasVisuals = true;
				if (type == Msg.TickEnd) {
					if (n >= 4) {
						int o = b.Length;
						b.Tick = (uint)(b.Data[o] | b.Data[o + 1] << 8 | b.Data[o + 2] << 16 | b.Data[o + 3] << 24);
						b.HasAck = true;
					}
					Post(b);
					b = Take();
				} else b.Length = frame.Offset + frame.Length;
			}
			return "stopped";
		} finally {
			Recycle(b);
		}
	}

	/// Decompresses a UI rectangle here, off the main thread, by rewriting the message as an uncompressed one.
	static unsafe void Unpack(Batch b, ref FrameRef f) {
		const int Head = 17; // six u16, the encoding and the raw size
		int src = f.Offset, n = f.Length;
		if (n < Head || b.Data[src + 12] != 1) return;
		uint raw = (uint)(b.Data[src + 13] | b.Data[src + 14] << 8 | b.Data[src + 15] << 16 | b.Data[src + 16] << 24);
		if (raw > MaxFrame) return;
		int dst = src + n, end = dst + Head + (int)raw;
		if (end > b.Data.Length) Array.Resize(ref b.Data, Mathf.NextPowerOfTwo(end));
		fixed (byte* d = b.Data) {
			if (Lz4.Decode(d + src + Head, n - Head, d + dst + Head, (int)raw) != (int)raw) return; // the decoder reports it
			Buffer.MemoryCopy(d + src, d + dst, Head, Head);
			d[dst + 12] = 0;
		}
		f.Offset = dst;
		f.Length = Head + (int)raw;
	}

	Batch Take() {
		lock (gate) {
			if (free.Count == 0) return new Batch();
			var b = free.Pop();
			if (b.Data.Length > Big) bigFree--;
			return b;
		}
	}

	void Recycle(Batch b) {
		b.Clear();
		lock (gate) {
			if (b.Data.Length > Big) {
				if (bigFree >= MaxBig) return;
				bigFree++;
			}
			free.Push(b);
		}
	}

	void Post(Batch b) {
		lock (gate) {
			while (queue.Count >= MaxQueued && !stopping) Monitor.Wait(gate);
			queue.Enqueue(b);
		}
	}

	void WriteLoop() {
		while (!stopping) {
			lock (sendGate) {
				while (!stopping && (!live || outgoing.Length == 0)) Monitor.Wait(sendGate);
				if (stopping) return;
				var swap = sending; sending = outgoing; outgoing = swap;
				outgoing.Clear();
				sendingNow = true;
			}
			var s = socket;
			try {
				int at = 0;
				while (at < sending.Length) at += s.Send(sending.Data, at, sending.Length - at, SocketFlags.None);
			} catch (Exception) {
				CloseSocket(); // the reader notices and reconnects
			}
			lock (sendGate) { sendingNow = false; Monitor.PulseAll(sendGate); }
		}
	}
}
}
