// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Net {

/// A byte stream recorded from the real host (SPDVR_RECORD=file unity-shot.sh shots/record.txt ..., then gzip): seed 12345, floor 1, a warrior at
/// the entrance, a rat beside him; the hero window opens and closes. Surface 1280x800.
public unsafe class ReplayTests {
	static byte[] Load(string name) {
		string file = Path.Combine(Application.dataPath, "SPDVR/Tests/Editor/Net/Data", name);
		using (var z = new GZipStream(File.OpenRead(file), CompressionMode.Decompress))
		using (var m = new MemoryStream()) { z.CopyTo(m); return m.ToArray(); }
	}

	[Test] public void ARecordedGameIsUnderstood() {
		byte[] data = Load("sewers.stream.gz");
		var state = new GameState();
		var textures = new GameTextures();
		using (var ui = new UiSurface()) {
			var decoder = new StateDecoder(state, textures, ui);
			int ticks = 0, windows = 0;
			bool ratSeen = false;
			state.Ticked.Add(() => {
				ticks++;
				if (state.Regions.Any(r => r.Kind == RegionKind.Window && r.ClassName == "WndHero")) windows++;
				ratSeen |= state.Chars.Any(c => c.ClassName == "Rat" && c.Ht == 8);
			});
			fixed (byte* p = data)
				for (int at = 0; at + 5 <= data.Length;) {
					int n = *(int*)(p + at);
					if (at + 4 + n > data.Length) break; // the recording was cut
					decoder.Apply(p[at + 4], p + at + 5, n - 1);
					if (p[at + 4] == Msg.TickEnd) decoder.Dispatch();
					at += 4 + n;
				}
			Assert.AreEqual(0, decoder.BadMessages);
			Assert.Greater(ticks, 30);
			Assert.AreEqual("GameScene", state.Scene.Name);
			Assert.AreEqual((1, 33, 51), (state.Level.Depth, state.Level.Width, state.Level.Height));
			Assert.AreEqual(Region.Sewers, state.Level.Region);
			Assert.AreEqual(371, state.Hero.Cell);
			Assert.IsTrue(Terrain.IsWall(state.Level.Terrain[0]));
			Assert.AreEqual(Terrain.ENTRANCE, state.Level.Terrain[state.Level.Entrance]);
			Assert.IsTrue(state.Level.Visible(371));
			Assert.IsTrue(ratSeen);
			Assert.AreEqual("worn shortsword", state.Player.Weapon.Name);
			Assert.Greater(windows, 0, "the hero window was never open");
			Assert.Less(windows, ticks, "the hero window was never closed");
			Assert.AreEqual((1280, 800), (ui.Width, ui.Height));
			int opaque = 0;
			var status = state.Regions.First(r => r.Kind == RegionKind.Status);
			for (int y = status.Y; y < status.Y + status.H; y++)
				for (int x = status.X; x < status.X + status.W; x++) if (ui.Pixel(x, y).a == 255) opaque++;
			Assert.Greater(opaque, 100, "the status pane is empty");
			// the hero's sprite can be cut out of the texture the game names
			var t = textures.Get(state.Hero.Frame.TexId);
			Assert.IsTrue(t.Ok, t.Path);
			var frame = new Color32[state.Hero.Frame.W * state.Hero.Frame.H];
			t.CopyFrame(state.Hero.Frame, frame);
			Assert.Greater(frame.Count(c => c.a > 0), 40);
		}
	}
}
}
