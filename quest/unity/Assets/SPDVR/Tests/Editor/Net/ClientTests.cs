// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using NUnit.Framework;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Net {

/// The real client against a scripted server on a real socket.
public class ClientTests {
	TcpListener listener;
	GameState state;
	UiSurface ui;
	BridgeClient client;

	[SetUp] public void Make() {
		listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		state = new GameState();
		ui = new UiSurface();
		client = new BridgeClient(state, new GameTextures(), ui);
	}
	[TearDown] public void Drop() { client.Dispose(); listener.Stop(); ui.Dispose(); }

	int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

	Socket Accept() {
		var clock = Stopwatch.StartNew();
		while (!listener.Pending()) { if (clock.ElapsedMilliseconds > 5000) Assert.Fail("the client does not connect"); Thread.Sleep(5); }
		var s = listener.AcceptSocket();
		s.ReceiveTimeout = 5000;
		return s;
	}

	static BinaryReader Expect(Socket s, byte type) {
		var head = new byte[5];
		Fill(s, head);
		Assert.AreEqual(type, head[4]);
		var body = new byte[BitConverter.ToInt32(head, 0) - 1];
		Fill(s, body);
		return new BinaryReader(new MemoryStream(body));
	}
	static void Fill(Socket s, byte[] b) { for (int at = 0; at < b.Length;) { int n = s.Receive(b, at, b.Length - at, SocketFlags.None); if (n == 0) Assert.Fail("closed"); at += n; } }
	static string Str(BinaryReader r) => System.Text.Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
	static void Send(Socket s, ByteWriter w) { s.Send(w.Data, 0, w.Length, SocketFlags.None); w.Clear(); }

	void PumpUntil(Func<bool> done) {
		var clock = Stopwatch.StartNew();
		while (!done()) { client.Pump(); if (clock.ElapsedMilliseconds > 5000) Assert.Fail("timed out; last error: " + client.LastError); Thread.Sleep(2); }
	}

	[Test] public void HandshakeStateInputAndReconnect() {
		client.UiSize(640, 400, 2);
		client.Connect(Port, "sesame");
		using (var s = Accept()) {
			var hello = Expect(s, Msg.CHello);
			Assert.AreEqual(1, hello.ReadUInt16());
			Assert.AreEqual("sesame", Str(hello));
			var size = Expect(s, Msg.CUiSize);
			Assert.AreEqual((640, 400, 2f), ((int)size.ReadUInt16(), (int)size.ReadUInt16(), size.ReadSingle()));

			// a tick cut in two on the wire must appear at once or not at all
			var w = new ByteWriter().Hello().Scene("GameScene", true).Level(1, 4, 4);
			int half = w.Length;
			w.TickEnd(7);
			s.Send(w.Data, 0, half, SocketFlags.None);
			Thread.Sleep(100);
			client.Pump();
			Assert.IsTrue(state.Connected);
			Assert.IsNull(state.Level, "half a tick was applied");
			s.Send(w.Data, half, w.Length - half, SocketFlags.None);
			PumpUntil(() => state.Level != null);
			Assert.AreEqual(7, Expect(s, Msg.CAck).ReadUInt32());

			client.HandleCell(11, 1);
			var cell = Expect(s, Msg.CHandleCell);
			Assert.AreEqual((11, 1), (cell.ReadInt32(), (int)cell.ReadByte()));
			client.Step(-1, 1);
			var step = Expect(s, Msg.CStep);
			Assert.AreEqual((-1, 1), ((int)step.ReadSByte(), (int)step.ReadSByte()));
			client.Pointer(PointerPhase.Down, 1.5f, 2.5f);
			var p = Expect(s, Msg.CPointer);
			Assert.AreEqual((0, 0, 0, 1.5f, 2.5f), ((int)p.ReadByte(), (int)p.ReadByte(), (int)p.ReadByte(), p.ReadSingle(), p.ReadSingle()));
			client.TapAction("wait");
			var a = Expect(s, Msg.CGameAction);
			Assert.AreEqual(("wait", 1), (Str(a), (int)a.ReadByte()));
			Assert.AreEqual(0, Expect(s, Msg.CGameAction).ReadBytes(7)[6]);
			client.Text(TextKind.ReplaceAll, "héro");
			var t = Expect(s, Msg.CText);
			Assert.AreEqual((4, "héro"), ((int)t.ReadByte(), Str(t)));
			client.QuickSlot(2, true);
			var q = Expect(s, Msg.CQuickSlot);
			Assert.AreEqual((2, 1), ((int)q.ReadByte(), (int)q.ReadByte()));
			client.Scroll(1, 2, -1);
			Assert.AreEqual(12, Expect(s, Msg.CScroll).BaseStream.Length);
			client.PickUp();
			Expect(s, Msg.CPickUp);
			client.DebugCommand("god on");
			Assert.AreEqual("god on", Str(Expect(s, Msg.CDebug)));
			client.Lifecycle(LifecycleOp.Pause);
			Assert.IsTrue(client.Flush(1000));
			Assert.AreEqual(0, Expect(s, Msg.CLifecycle).ReadByte());
		}
		PumpUntil(() => !state.Connected);
		Assert.IsNull(state.Level, "nothing of the old connection may stay");
		using (var s = Accept()) {
			Assert.AreEqual(1, Expect(s, Msg.CHello).ReadUInt16());
			Expect(s, Msg.CUiSize);
			Send(s, new ByteWriter().Hello().Scene("TitleScene", false).TickEnd(1));
			PumpUntil(() => state.Scene.Name == "TitleScene");
			Assert.AreEqual(2, client.Connections);
		}
	}

	[Test] public void CompressedUiFramesReachTheSurface() {
		client.Connect(Port, "");
		using (var s = Accept()) {
			Expect(s, Msg.CHello);
			var pixels = new byte[300 * 200 * 4];
			for (int i = 0; i < pixels.Length; i += 4) { pixels[i] = (byte)(i / 4 % 300); pixels[i + 1] = (byte)(i / 1200 / 8); pixels[i + 3] = 255; }
			byte[] packed = Lz4Tests.Compress(pixels);
			Assert.Less(packed.Length, pixels.Length);
			var w = new ByteWriter().Hello();
			w.Begin(Msg.UiFrame).U16(300).U16(200).U16(0).U16(0).U16(300).U16(200).U8(1).U32((uint)pixels.Length).Bytes(packed, 0, packed.Length).End();
			w.Begin(Msg.UiFrame).U16(300).U16(200).U16(298).U16(199).U16(2).U16(1).U8(0).U32(8).U32(0xFF030201).U32(0x80060504).End();
			Send(s, w.TickEnd(1));
			PumpUntil(() => ui.Valid && state.Tick == 1);
			Assert.AreEqual(new Color32(7, 12, 0, 255), ui.Pixel(7, 100));
			Assert.AreEqual(new Color32(1, 2, 3, 255), ui.Pixel(298, 199));
			Assert.AreEqual(new Color32(4, 5, 6, 128), ui.Pixel(299, 199));
			Assert.AreEqual(default(Color32), ui.Pixel(300, 0));

			// and the GPU copy has the same picture, top row at v = 0
			if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
			var old = RenderTexture.active;
			var plain = RenderTexture.GetTemporary(300, 200, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
			Graphics.CopyTexture(ui.Texture, 0, 0, plain, 0, 0);
			RenderTexture.active = plain;
			var back = new Texture2D(300, 200, TextureFormat.RGBA32, false, true);
			back.ReadPixels(new Rect(0, 0, 300, 200), 0, 0);
			RenderTexture.active = old;
			RenderTexture.ReleaseTemporary(plain);
			var all = back.GetPixels32();
			UnityEngine.Object.DestroyImmediate(back);
			CollectionAssert.Contains(new[] { all[0], all[199 * 300] }, new Color32(0, 0, 0, 255));
			int hits = 0;
			foreach (var c in all) if (c.Equals(new Color32(4, 5, 6, 128))) hits++;
			Assert.AreEqual(1, hits, "the small rectangle was not uploaded");
		}
	}

	[Test] public void ManyTicksInOneFrameAreAllApplied() {
		client.Connect(Port, "");
		using (var s = Accept()) {
			Expect(s, Msg.CHello);
			var w = new ByteWriter().Hello();
			for (uint t = 1; t <= 50; t++) {
				w.Begin(Msg.Log).Str("line " + t).U32(0).End();
				w.Begin(Msg.Visuals).U16(1).Visual((int)t, 0, t, 0).End();
				w.TickEnd(t);
			}
			Send(s, w);
			int lines = 0;
			state.LogAdded.Add(_ => lines++);
			PumpUntil(() => state.Tick == 50);
			Assert.AreEqual(50, lines);
			Assert.AreEqual(50, state.Visuals[0].Id);
		}
	}
}
}
