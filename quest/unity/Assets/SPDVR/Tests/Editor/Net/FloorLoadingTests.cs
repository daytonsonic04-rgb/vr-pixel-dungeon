// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Entering a floor must not freeze the picture. The times themselves are measured by quest/tools/shots/floor-times.txt.
// FAILS IF: any assertion below fails; the comment over each test says what that would mean for the player.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SPDVR.Audio;
using SPDVR.Net;
using SPDVR.Tests.Interaction;
using SPDVR.Tests.World;
using SPDVR.UI;
using SPDVR.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace SPDVR.Tests.FloorLoading {

public class FloorLoadingTests {
	static readonly string[] Folders = { "environment", "environment/custom_tiles", "sprites", "effects" };
	static string Assets => Path.Combine(AssetSource.RepoRoot, "core/src/main/assets");
	static IEnumerable<string> OnDisk(string folder) =>
		Directory.GetFiles(Path.Combine(Assets, folder), "*.png").Select(f => folder + "/" + Path.GetFileName(f));

	/// FAILS IF a picture of the dungeon is missing from the list (its first use would hitch) or the list names one that is not there.
	[Test] public void EveryPictureIsPreloaded() {
		CollectionAssert.AreEquivalent(Folders.SelectMany(OnDisk).ToList(), TexturePreload.Files);
	}

	/// FAILS IF a preloaded picture differs in any pixel, its size, format or filter from the one Load makes: the finished
	/// world would look different. Checked for every picture on the list, by the two ways a texture can come into being.
	[Test] public void PreloadedPicturesAreTheSame() {
		var wrong = new List<string>();
		foreach (var path in TexturePreload.Files) {
			var image = PngImage.Decode(AssetSource.Read(path));
			if (image == null) { wrong.Add(path + ": not decoded, it would be loaded on the main thread"); continue; }
			GameTextures ahead = new GameTextures(), direct = new GameTextures();
			ahead.Put(path, image);
			GameTexture a = ahead.Load(path), b = direct.Load(path);
			Assert.IsTrue(b.Ok, path);
			Assert.AreSame(a, ahead.Load(path));
			Assert.AreEqual((b.Width, b.Height, b.Ok, b.Version, b.Path), (a.Width, a.Height, a.Ok, a.Version, a.Path), path);
			Assert.AreEqual((b.Tex.format, b.Tex.filterMode, b.Tex.wrapMode, b.Tex.mipmapCount, b.Tex.isReadable, b.Tex.isDataSRGB),
				(a.Tex.format, a.Tex.filterMode, a.Tex.wrapMode, a.Tex.mipmapCount, a.Tex.isReadable, a.Tex.isDataSRGB), path);
			var p = a.RawPixels().ToArray(); var q = b.RawPixels().ToArray();
			int differ = 0;
			for (int i = 0; i < q.Length; i++) if (p[i].r != q[i].r || p[i].g != q[i].g || p[i].b != q[i].b || p[i].a != q[i].a) differ++;
			if (differ > 0) wrong.Add(path + ": " + differ + " pixels differ");
			UnityEngine.Object.DestroyImmediate(a.Tex); UnityEngine.Object.DestroyImmediate(b.Tex);
		}
		Assert.IsEmpty(wrong, string.Join("\n", wrong));
	}

	/// FAILS IF a damaged file throws or gives a picture instead of being left to the ordinary way.
	[Test] public void DamagedPicturesAreRefused() {
		var file = AssetSource.Read("sprites/rat.png");
		Assert.IsNotNull(PngImage.Decode(file));
		Assert.IsNull(PngImage.Decode(new byte[0]));
		Assert.IsNull(PngImage.Decode(file.Take(file.Length / 2).ToArray()));
	}

	/// FAILS IF a track of music does not arrive, or not in full length. That it is streamed cannot be asked of the clip.
	[UnityTest] public IEnumerator MusicIsWhole() {
			using (var bank = new AudioBank()) {
				bank.Request("music/sewers_1.ogg", true, true);
				var wait = System.Diagnostics.Stopwatch.StartNew();
				while (bank.Pending > 0 && wait.Elapsed.TotalSeconds < 20) {
					bank.Update();
					yield return null;
				}
				var clip = bank.Get("music/sewers_1.ogg");
				Assert.IsNotNull(clip);
				Assert.AreEqual(26.5f, clip.length, 0.1f);
			}
	}

	/// FAILS IF the view clears in the first frame after a freeze (the player would see the freeze and what is not drawn yet),
	/// the world counts as shown while it is black, or as hidden when it can be seen.
	[Test] public void BlackOutlastsAFreeze() {
		var t = new TransitionLogic();
		t.Cut(true, false);
		Assert.IsTrue(t.Dark);
		t.Update(false, 0.014f);
		t.Update(true, 0.55f); // the frame that took so long
		Assert.AreEqual(1, t.Fade); Assert.IsTrue(t.Dark);
		int frames = 0;
		for (; t.Dark && frames < 1000; frames++) t.Update(true, 1f / 72);
		Assert.That(frames, Is.InRange(8, 20), "frames drawn behind black once everything is there");
		float before = t.Fade;
		t.Update(true, 0.55f);
		Assert.Greater(t.Fade, before - 0.1f, "a long frame must not end the fade in one jump");
		t.Cut(false, true);
		Assert.IsFalse(t.Dark, "a menu is not a dungeon");
	}

	/// FAILS IF a floor that never gets ready leaves the player in the dark for more than five seconds.
	[Test] public void BlackEnds() {
		var t = new TransitionLogic();
		t.Cut(true, false);
		float s = 0;
		for (; t.Fade > 0 && s < 10; s += 1f / 72) t.Update(false, 1f / 72);
		Assert.Less(s, 5);
	}

	/// FAILS IF trigger, buttons, stick or a stroke of the weapon do anything in a floor that is still black, or the same
	/// input does nothing once it is shown (then this test would prove nothing).
	[Test] public void NothingIsStruckInTheDark() {
		foreach (bool dark in new[] { true, false }) {
			var s = new Session("#########", "#.......#", "#...e...#", "#...@...#", "#.......#", "#########");
			// as InteractionSystem.Refresh sets them, in every frame
			void Run(float seconds) {
				for (int i = Mathf.RoundToInt(seconds / Player.Dt); i > 0; i--) {
					s.P.Next(); s.Game.Advance(s.P.F.Time);
					if (dark) { s.W.Dark = s.W.WindowOpen = true; s.W.GameWindow = false; }
					s.C.Tick(s.P.F, s.W, s.Ui);
				}
			}
			s.AimAtCell(4, 2);
			Run(0.2f); s.P.F.Right.Trigger = 1; Run(0.12f); s.P.F.Right.Trigger = 0; Run(0.5f);
			s.P.F.Right.Secondary = true; Run(0.1f); s.P.F.Right.Secondary = false; Run(0.3f);
			s.P.F.Right.Primary = true; Run(0.1f); s.P.F.Right.Primary = false; Run(0.3f);
			s.P.F.Left.Grip = 1; Run(0.1f); s.P.F.Left.Grip = 0; Run(0.3f); s.Game.Resting = false; Run(0.2f); // that one rests
			s.P.F.Left.Stick = new Vector2(0, 1); Run(0.4f); s.P.F.Left.Stick = Vector2.zero; Run(0.2f);
			if (!dark) Assert.IsNotEmpty(s.Game.Calls); // the buttons work
			Vector3 from = new Vector3(0.5f, 1.4f, 0.3f), to = new Vector3(-0.35f, 1.2f, 0.45f);
			s.P.RightHand = from; Run(0.5f);
			int before = s.Game.Calls.Count;
			for (int i = 1; i <= 22; i++) { s.P.RightHand = Vector3.Lerp(from, to, Player.Ease(i / 22f)); Run(Player.Dt); }
			Run(0.3f);
			if (dark) Assert.IsEmpty(s.Game.Calls, s.Log()); else Assert.Greater(s.Game.Calls.Count, before, "the stroke");
		}
	}

	/// FAILS IF the picture of a tile, its smaller versions or its normals as prepared on the builder's thread differ from
	/// those computed the direct way.
	[Test] public void TilesPreparedAheadAreTheSame() {
		var atlas = new TileAtlas(new TerrainFixture.Images());
		for (int i = 0; i < 60; i++) atlas.Slice("environment/tiles_sewers.png", i * 4);
		atlas.Prepare();
		for (int i = 0; i < 20; i++) atlas.Slice("environment/terrain_features.png", i); // these are left to Chain
		for (int s = 0; s < atlas.Count; s++) {
			var c = atlas.Chain(s);
			var want = TerrainMips.Chain(atlas.Pixels(s), TileAtlas.Size, TerrainMips.Levels);
			for (int l = 0; l < TerrainMips.Levels; l++) {
				CollectionAssert.AreEqual(want[l], c.Tiles[l]);
				CollectionAssert.AreEqual(TerrainMips.Normals(want[l], TileAtlas.Size >> l, 1.1f), c.Normals[l]);
			}
		}
	}

	/// FAILS IF a floor that was built over many frames, chunk by chunk from where the hero stands, differs from the one built
	/// at once: in any corner of any surface, in its material, in any pixel of the tile on it (all sizes, with normals), in the
	/// fog of war, or in how the level is lit; or Settled is true before that. Pictures cannot be compared: water and grass move.
	[Test] public void BuiltOverFramesIsTheSame([Values("s10_d02_b0", "s10_d13_b1", "s10_d22_b0")] string level) {
		List<string> once, frames;
		using (var s = new TerrainStage()) { TerrainFixture.Read(level).Into(s.View); s.View.BuildAll(); once = Describe(s); }
		using (var s = new TerrainStage()) {
			var f = TerrainFixture.Read(level);
			f.Into(s.View);
			var at = new Vector3(f.Hero % f.Level.Width + 0.5f, 0.8f, -(f.Hero / f.Level.Width) - 0.5f);
			int steps = 0;
			for (; !s.View.Settled && steps < 20000; steps++) {
				s.View.Tick(1 / 72f, at);
				if (!s.View.Settled) CollectionAssert.AreNotEqual(once, Describe(s), "complete, but not settled");
				System.Threading.Thread.Sleep(1);
			}
			Assert.IsTrue(s.View.Settled);
			Assert.Greater(steps, 2, "it was built at once");
			for (int i = 0; i < 200; i++) s.View.Tick(0.05f, at); // the fog of war has finished moving
			frames = Describe(s);
		}
		Assert.Greater(once.Count, 4, "there is nothing to compare");
		CollectionAssert.AreEqual(once, frames);
	}

	/// One line for every chunk that is drawn, in an order that does not depend on when it was built, and one for the rest.
	static List<string> Describe(TerrainStage s) {
		var m = s.View.Materials;
		var tiles = (Texture2DArray)m.Solid.GetTexture("_Tiles"); var normals = (Texture2DArray)m.Solid.GetTexture("_Normals");
		var known = new Dictionary<int, ulong>(); // the number of a tile depends on the order of building, its pixels do not
		ulong Tile(int slice) {
			if (known.TryGetValue(slice, out ulong h)) return h;
			h = 1;
			for (int l = 0; l < tiles.mipmapCount; l++) { h = Hash(h, tiles.GetPixelData<byte>(l, slice)); h = Hash(h, normals.GetPixelData<byte>(l, slice)); }
			return known[slice] = h;
		}
		var all = new List<string>();
		foreach (var r in s.Root.GetComponentsInChildren<MeshRenderer>()) {
			if (!r.enabled) continue;
			var mesh = r.GetComponent<MeshFilter>().sharedMesh;
			var line = new System.Text.StringBuilder(mesh.bounds.ToString("F4"));
			using (var data = Mesh.AcquireReadOnlyMeshData(mesh)) {
				var v = data[0].GetVertexData<TerrainVertex>();
				for (int k = 0; k < mesh.subMeshCount; k++) {
					var part = mesh.GetSubMesh(k);
					ulong h = 1;
					for (int i = part.firstVertex; i < part.firstVertex + part.vertexCount; i++) {
						var c = v[i];
						ulong tile = Tile(Mathf.RoundToInt(Mathf.HalfToFloat(c.Slice)));
						c.Slice = 0;
						h = Mix(Mix(Mix(Mix(h, tile), (ulong)c.Position.GetHashCode()), (uint)(c.Nx << 24 | (byte)c.Ny << 16 | (byte)c.Nz << 8 | (byte)c.Emit)),
							(ulong)(c.Color.r << 24 | c.Color.g << 16 | c.Color.b << 8 | c.Color.a));
						h = Mix(h, (ulong)c.U << 32 | (ulong)c.V << 16 | c.Sway);
					}
					line.Append(' ').Append(r.sharedMaterials[k].shader.name).Append(' ').Append(part.vertexCount).Append(' ').Append(h);
				}
			}
			all.Add(line.ToString());
		}
		all.Sort(StringComparer.Ordinal);
		all.Add("fog " + Hash(1, ((Texture2D)m.Solid.GetTexture("_FogMap")).GetRawTextureData<byte>()) + " " + m.Water.GetTexture("_WaterMap")?.name
			+ " " + m.Solid.GetVector("_Sky") + m.Solid.GetVector("_Ground") + m.Solid.GetVector("_Look") + m.Solid.GetVector("_FogScale"));
		return all;
	}
	static ulong Mix(ulong h, ulong v) => (h ^ v) * 1099511628211UL + 7;
	static ulong Hash(ulong h, Unity.Collections.NativeArray<byte> a) { for (int i = 0; i < a.Length; i++) h = Mix(h, a[i]); return h; }
}
}
