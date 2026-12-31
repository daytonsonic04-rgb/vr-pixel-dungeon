// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Actors {

/// Heap.Type of the original game.
public enum HeapType : byte { Heap, ForSale, Chest, LockedChest, CrystalChest, Tomb, Skeleton, Remains }

/// A heap: the item on top of it, a chest, a tomb, bones or goods of a shop.
public sealed class HeapView {
	public readonly ActorBody Body;
	public int Cell { get; private set; }
	public int Price { get; private set; } = -1;
	public Vector3 Ground { get; private set; }
	public float Top { get; private set; }
	public float ShadowRadius { get; private set; }
	public float ShadowStrength { get; private set; }
	internal int Seen;

	HeapState heap;
	FacingState facing;
	float drop = -1, hop;

	const float DropTime = 0.4f, DropHeight = 10; // ItemSprite.drop: 100 px/s up, 500 px/s2 down

	public HeapView(ActorBody body) { Body = body; }

	public void Set(in HeapState h) {
		if (h.Type != heap.Type || h.Title != heap.Title || Price < 0) Price = h.Type == (byte)HeapType.ForSale ? ShopPrice.Parse(h.Title) : -1;
		heap = h; Cell = h.Cell;
	}

	/// The frame of items.png a heap type always has, or -1 for those that show their top item.
	public static int Container(byte type) {
		switch ((HeapType)type) {
			case HeapType.Chest: return 4;
			case HeapType.LockedChest: return 5;
			case HeapType.CrystalChest: return 6;
			case HeapType.Tomb: return 2;
			case HeapType.Skeleton: return 0;
			case HeapType.Remains: return 1;
			default: return -1;
		}
	}

	public void Draw(GameState state, ActorAssets assets, GameTextures textures, SquareYaws squares, in ActorViewer v) {
		var level = state.Level;
		if (level == null || !level.Valid(Cell)) { Body.Show(false); return; }
		float x = Cell % level.Width + 0.5f, z = -(Cell / level.Width + 0.5f);
		var mul = Color.white; var add = Vector4.zero;
		GameSheet sheet = null;
		TexFrame frame = default;
		state.VisualById.TryGetValue(heap.VisualId, out var pic);
		if (pic != null) {
			sheet = assets.Sheet(textures.Get(pic.Frame.TexId));
			frame = pic.Frame;
			mul = TintUtil.Rgba(pic.Mul); add = TintUtil.Add(pic.Add);
			Fall(pic, level, ref x, ref z, v.Dt);
		} else if (Container(heap.Type) is int col && col >= 0) {
			// containers always look the same, so they do not depend on the sprite having arrived
			sheet = assets.Sheet(textures.Load("sprites/items.png"));
			frame = ContainerFrame(col);
			hop = 0;
		}
		if (sheet == null) { Body.Show(false); ShadowRadius = 0; return; }
		var look = SpriteLooks.Item(sheet.Key, frame.X, frame.Y);
		Body.SetFrame(sheet, frame, look.Extrude, false);
		float floor = v.FloorAt(Cell);
		float size = pic != null && frame.W > 0 && pic.W > 0 ? pic.W / frame.W : 1;
		ItemPose.Place(Body, look, x, z, floor + hop, size, Cell, squares, ref facing, v);
		float fog = 1 - (level.Fog[Cell] >> 24) / 255f;
		Body.SetLook(mul, add, Color.clear, look.Glow, false, fog);
		Body.Show(level.Known(Cell));
		Ground = new Vector3(x, floor, z);
		Top = Body.HasMesh ? hop + Body.Bounds.max.y * ItemPose.Scale(look, v.FirstPerson) * size : 0;
		ShadowRadius = Body.Visible ? ItemPose.ShadowRadius(Body, look, v.FirstPerson, size) : 0;
		ShadowStrength = fog * mul.a / (1 + hop * 2);
	}

	/// Frame sizes as in ItemSpriteSheet.
	public static TexFrame ContainerFrame(int col) {
		int w = col < 2 ? 14 : col < 4 ? 14 : 16, h = col < 2 ? 11 : col < 4 ? 15 : 14;
		return new TexFrame { X = (short)(col * 16), Y = 32, W = (short)w, H = (short)h };
	}

	/// The game drops items in an arc drawn on the flat screen; here it becomes a real one.
	void Fall(VisualState pic, LevelState level, ref float x, ref float z, float dt) {
		float raise = pic.H < 8 ? 13 - pic.H : 5;
		float foot = pic.SmoothY + pic.H / 2 + raise - 8, px = pic.SmoothX;
		if (!float.IsNaN(pic.Z)) { // the game knows how high it is
			drop = -1; hop = pic.Z / 16;
			x = px / 16; z = -(foot + pic.Z) / 16;
			return;
		}
		float cx = x * 16, cy = -z * 16;
		if (Mathf.Abs(px - cx) + Mathf.Abs(foot - cy) < 1) { drop = -1; hop = 0; return; }
		if (drop < 0) drop = 0; else drop += dt;
		if (drop > DropTime * 1.5f) { hop = 0; return; } // not a drop
		float p = Mathf.Clamp01(drop / DropTime);
		float rise = DropHeight * 4 * p * (1 - p);
		hop = rise / 16;
		x = px / 16; z = -(foot + rise) / 16;
	}
}

/// A plant. In 2D it is part of the map; here it is a solid like everything else that stands on the floor.
public sealed class PlantView {
	public readonly ActorBody Body;
	public int Cell { get; private set; }
	internal int Seen;
	int image;
	float grown;
	FacingState facing;
	public float ShadowRadius { get; private set; }
	public float ShadowStrength { get; private set; }
	public Vector3 Ground { get; private set; }

	public PlantView(ActorBody body) { Body = body; }
	/// growing: it sprang up just now (PlantSprite of the original grows for 0.2 s), it was not there when the level was entered.
	public void Set(in PlantState p, bool growing) { Cell = p.Cell; image = p.Image; grown = growing ? 0 : 1; facing = default; }
	public bool Is(in PlantState p) => p.Cell == Cell && p.Image == image;

	public void Draw(LevelState level, GameSheet sheet, in ActorViewer v) {
		if (level == null || !level.Valid(Cell)) { Body.Show(false); ShadowRadius = 0; return; }
		Body.SetFrame(sheet, new TexFrame { TexId = 0, X = (short)(image * 16), Y = SpriteLooks.PlantRow * 16, W = 16, H = 16 }, SpriteLooks.Plant, false);
		grown = Mathf.Min(1, grown + v.Dt / 0.2f);
		float x = Cell % level.Width + 0.5f, z = -(Cell / level.Width + 0.5f);
		var eye = v.From(x, z);
		Facing.Turn(ref facing, Stance.Turn, 90, false, 1, 0, eye.x, eye.y, false, v.Dt);
		float s = (v.FirstPerson ? 0.75f : 0.95f) * Mathf.Max(0.05f, grown);
		// drawn in the middle of the tile, with empty rows below; roots belong on the floor
		float floor = v.FloorAt(Cell);
		Body.T.localPosition = new Vector3(x, floor - Body.Bounds.min.y * s, z);
		Body.T.localRotation = Quaternion.Euler(0, facing.Yaw, 0);
		Body.T.localScale = new Vector3(s, s, s);
		float fog = 1 - (level.Fog[Cell] >> 24) / 255f;
		Body.SetLook(Color.white, Vector4.zero, Color.clear, 0, false, fog);
		Body.Show(level.Known(Cell));
		Ground = new Vector3(x, floor, z);
		ShadowRadius = Body.Visible ? Body.Bounds.extents.x * s : 0;
		ShadowStrength = fog * 0.6f;
	}
}
}
