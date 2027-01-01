// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using Unity.Collections;
using UnityEngine;

namespace SPDVR.UI {

/// The floor as the original shows it from above: its own tiles in its own order (GameScene.create), 16 pixels to a cell, under its
/// own fog (FogOfWar). Without creatures and things, which move. Only what changed is drawn anew, a little in every frame.
public sealed class LevelPicture {
	public const int Cell = 16;
	/// Known cells drawn in one call at most: a whole floor takes some frames, a step one or two.
	const int Batch = 140;
	const string Features = "environment/terrain_features.png", Shadows = "environment/occlusion_shadows.png", Raised = "environment/raised_terrain.png";
	const int WaterTile = 32;
	const uint Dark = 0xFF000000;

	readonly GameTextures textures;
	readonly List<int> waiting = new List<int>(4096);
	bool[] isWaiting = System.Array.Empty<bool>();
	LevelState level;
	Dictionary<int, CustomTilemap> custom;
	Color32[] buffer = new Color32[Cell * Cell];
	readonly uint[] fog = new uint[12];
	uint visited, mapped;
	bool painted;

	public Texture2D Tex { get; private set; }
	/// Everything is drawn and on the texture.
	public bool Ready => level != null && waiting.Count == 0 && !painted;

	public LevelPicture(GameTextures textures) { this.textures = textures; }

	// ---- what the host packs into two numbers, see Cells in PROTOCOL.md; -1: none
	public static int WallOf(LevelState l, int c) => l.RaisedTile[c] == -1 ? -1 : (l.RaisedTile[c] & 511) - 1;
	public static int RaisedOf(LevelState l, int c) => l.RaisedTile[c] == -1 ? -1 : ((ushort)l.RaisedTile[c] >> 9) - 1;
	public static int FeatureOf(LevelState l, int c) => l.FeatureTile[c] == -1 ? -1 : (l.FeatureTile[c] & 511) - 1;
	public static int ShadowOf(LevelState l, int c) => l.FeatureTile[c] == -1 ? 0 : (ushort)l.FeatureTile[c] >> 9;

	public void Begin(LevelState l, Dictionary<int, CustomTilemap> customTiles) {
		level = l; custom = customTiles;
		waiting.Clear();
		if (l == null) return;
		int w = l.Width * Cell, h = l.Height * Cell;
		if (Tex == null || Tex.width != w || Tex.height != h) {
			UiAssets.Kill(Tex);
			Tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Level from above", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
		}
		var all = Tex.GetRawTextureData<Color32>();
		for (int i = 0; i < all.Length; i++) all[i] = default;
		painted = true;
		isWaiting = new bool[l.Length];
		All();
	}

	public void All() {
		if (level == null) return;
		for (int c = 0; c < level.Length; c++) Want(c);
	}
	/// The fog of a cell reaches into its neighbours, and that of a wall depends on them.
	public void Changed(List<int> cells) {
		if (level == null) return;
		int w = level.Width;
		for (int i = 0; i < cells.Count; i++) {
			int x = cells[i] % w, y = cells[i] / w;
			for (int v = y - 1; v <= y + 1; v++) for (int u = x - 1; u <= x + 1; u++) if (level.Inside(u, v)) Want(u + v * w);
		}
	}
	void Want(int c) { if (!isWaiting[c]) { isWaiting[c] = true; waiting.Add(c); } }

	/// True when the texture shows something new.
	public bool Work() {
		if (level == null || waiting.Count == 0 && !painted) return false;
		FogColors();
		for (int n = 0; waiting.Count > 0 && n < Batch;) {
			int c = waiting[waiting.Count - 1];
			waiting.RemoveAt(waiting.Count - 1);
			isWaiting[c] = false;
			if (level.Known(c)) { n++; Draw(c); } else for (int i = 0; i < buffer.Length; i++) buffer[i] = default;
			Store(c);
		}
		if (waiting.Count > 0) return false;
		painted = false;
		Tex.Apply(false);
		return true;
	}

	void Store(int c) {
		painted = true;
		var all = Tex.GetRawTextureData<Color32>();
		int x = c % level.Width * Cell, top = Tex.height - 1 - c / level.Width * Cell, w = Tex.width;
		for (int y = 0, i = 0; y < Cell; y++) for (int u = 0; u < Cell; u++) all[(top - y) * w + x + u] = buffer[i++];
	}

	void Draw(int c) {
		for (int i = 0; i < buffer.Length; i++) buffer[i] = new Color32(0, 0, 0, 255);
		int x = c % level.Width, y = c / level.Width, tile = level.BaseTile[c];
		if ((level.Flags[c] & CellFlags.Water) != 0) Put(textures.Load(level.WaterTexture), x * Cell, y * Cell);
		if (tile != WaterTile) Put(level.TilesTexture, tile);
		Custom(CustomTileLayer.Floor, x, y);
		int shadow = ShadowOf(level, c);
		if (shadow > 0) Put(Shadows, shadow);
		Put(Features, FeatureOf(level, c));
		Custom(CustomTileLayer.Terrain, x, y);
		Put(Raised, RaisedOf(level, c));
		Put(level.TilesTexture, WallOf(level, c));
		Custom(CustomTileLayer.Wall, x, y);
		Fog(x, y);
	}

	void Custom(CustomTileLayer layer, int x, int y) {
		if (custom == null) return;
		foreach (var k in custom) {
			var t = k.Value;
			if (t.Layer != layer || x < t.X || y < t.Y || x >= t.X + t.W || y >= t.Y + t.H) continue;
			var sheet = textures.Get(t.TexId);
			if (sheet?.Tex != null) Put(sheet, t.Data[x - t.X + (y - t.Y) * t.W]);
		}
	}

	void Put(string path, int tile) { if (tile >= 0) Put(textures.Load(path), tile); }
	void Put(GameTexture t, int tile) {
		int columns = t.Width / Cell;
		if (tile < 0 || columns == 0 || (tile / columns + 1) * Cell > t.Height) return;
		Put(t, tile % columns * Cell, tile / columns * Cell);
	}
	/// From that pixel on, y down; the picture repeats.
	void Put(GameTexture t, int x0, int y0) {
		NativeArray<Color32> from = t.RawPixels();
		for (int y = 0, i = 0; y < Cell; y++) {
			int row = (t.Height - 1 - (y0 + y) % t.Height) * t.Width;
			for (int x = 0; x < Cell; x++, i++) {
				Color32 s = from[row + (x0 + x) % t.Width];
				if (s.a == 0) continue;
				buffer[i] = s.a == 255 ? s : Mix(buffer[i], s.r, s.g, s.b, s.a);
			}
		}
	}
	static Color32 Mix(Color32 d, int r, int g, int b, int a) =>
		new Color32((byte)((d.r * (255 - a) + r * a + 127) / 255), (byte)((d.g * (255 - a) + g * a + 127) / 255), (byte)((d.b * (255 - a) + b * a + 127) / 255), 255);

	// ---- the fog: two halves to a cell, blended between their middles, as the original's texture is

	void FogColors() {
		// both depend on the game's setting for brightness
		visited = 0x99000000; mapped = 0x99193366;
		for (int c = 0; c < level.Length; c++) {
			uint f = level.Fog[c];
			if (f == 0 || f == Dark || Wall(c) || f >> 24 == 0x99) continue;
			visited = 0x77000000; mapped = 0x77193388;
			break;
		}
	}
	bool Wall(int c) { byte t = level.Terrain[c]; return Terrain.IsWall(t); }
	uint Own(int c) {
		var f = level.Flags[c];
		return (f & CellFlags.InFov) != 0 ? 0 : (f & CellFlags.Visited) != 0 ? visited : (f & CellFlags.Mapped) != 0 ? mapped : Dark;
	}
	uint Darkest(uint a, uint b) => a == Dark || b == Dark ? Dark : a == mapped || b == mapped ? mapped : a == visited || b == visited ? visited : 0;

	/// The fog on the left or right half of a cell.
	public uint FogAt(int x, int y, bool right) {
		if (!level.Inside(x, y)) return Dark;
		int w = level.Width, c = x + y * w;
		if ((level.Flags[c] & CellFlags.Discoverable) == 0 || Own(c) == Dark) return Dark;
		if (!Wall(c)) return Own(c);
		if (y + 1 >= level.Height) return Dark;
		if (!Wall(c + w)) return Darkest(Own(c), Own(c + w)); // it faces the viewer
		int side = right ? 1 : -1;
		if (x + side < 0 || x + side >= w) return Dark;
		if (!Wall(c + side)) return Darkest(Own(c), Own(c + side));
		return Wall(c + w + side) ? Dark : Darkest(Darkest(Own(c), Own(c + w + side)), Own(c + side));
	}

	void Fog(int x, int y) {
		bool any = false;
		for (int v = 0; v < 3; v++) {
			int k = v * 4;
			fog[k] = FogAt(x - 1, y + v - 1, true);
			fog[k + 1] = FogAt(x, y + v - 1, false);
			fog[k + 2] = FogAt(x, y + v - 1, true);
			fog[k + 3] = FogAt(x + 1, y + v - 1, false);
			any |= (fog[k] | fog[k + 1] | fog[k + 2] | fog[k + 3]) != 0;
		}
		if (!any) return;
		for (int py = 0, i = 0; py < Cell; py++) {
			int fy = 2 * py + 1 - 8 + 16, v = fy >> 4, ty = fy & 15; // in sixteenths, from the middle of the lower half above
			int up = v == 0 ? 0 : 4, down = v == 2 ? 8 : 4;
			for (int px = 0; px < Cell; px++, i++) {
				int fx = 2 * px + 1 - 8 + 16, u = fx >> 4, tx = fx & 15;
				uint a = fog[up + u], b = fog[up + u + 1], c = fog[down + u], d = fog[down + u + 1];
				if ((a | b | c | d) == 0) continue;
				int wa = (16 - tx) * (16 - ty), wb = tx * (16 - ty), wc = (16 - tx) * ty, wd = tx * ty;
				int Part(int shift) => ((int)(a >> shift & 255) * wa + (int)(b >> shift & 255) * wb + (int)(c >> shift & 255) * wc + (int)(d >> shift & 255) * wd) >> 8;
				buffer[i] = Mix(buffer[i], Part(16), Part(8), Part(0), Part(24));
			}
		}
	}

	public void Dispose() { UiAssets.Kill(Tex); Tex = null; level = null; }
}
}
