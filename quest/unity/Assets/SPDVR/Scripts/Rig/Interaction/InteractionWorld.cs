// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

public struct PickChar {
	public int Id, Cell;
	public CharKind Kind;
	/// Where it stands, in world-root local space (1 unit = 1 cell).
	public Vector3 Foot;
	/// Size of the body in cells.
	public float Width, Height;
	/// The crystal spire of the mine: the game counts it as neutral, but the pickaxe is meant to break it.
	public bool Spire;
}

public struct PickHeap { public int Cell; public byte Type; }

/// What interaction needs to know about the game, as plain data. An adapter refreshes it once per frame.
/// Positions are in world-root local space: 1 unit = 1 cell, x = column, z = -row.
public sealed class InteractionWorld {
	// ---- where we are
	/// The dungeon is on screen and playable (GameScene).
	public bool InGame;
	/// A window of the game or a panel of the VR client is open: only the UI may be used.
	public bool WindowOpen;
	/// It is the menu or the settings: the hero may walk all the same.
	public bool MayWalk;
	/// The open window is one of the game's.
	public bool GameWindow;
	/// The floor is still being built behind black. WindowOpen is true as well then.
	public bool Dark;
	/// The game waits for the player's next action.
	public bool Ready;
	public bool Resting;
	public bool Alive = true;
	public uint Tick;
	public int LevelSerial;
	/// The last cell that was clicked, from anywhere, and how many have been.
	public int ClickedCell = -1, Clicks;

	// ---- level, one entry per cell
	public int Width, Height;
	public byte[] Terrain = System.Array.Empty<byte>();
	public CellFlags[] Flags = System.Array.Empty<CellFlags>();
	/// Height of walls as drawn now, in cells. The diorama cuts them low.
	public float WallHeight = Coords.WallHeight;
	/// Height of the surface of a cell where that is not 0: water lies lower, a pedestal is raised. Null: all is flat.
	public System.Func<int, float> Floor;
	public float FloorAt(int cell) => Floor == null || !Valid(cell) ? 0 : Floor(cell);
	/// The middle of a cell on its surface.
	public Vector3 Ground(int cell) { Vector3 p = Centre(cell); p.y = FloorAt(cell); return p; }
	/// Walls can be dug here (the blacksmith's mine), so pointing at one means the wall itself.
	public bool Mining;
	/// The weapon in the hand is the pickaxe: a blow at the rock digs.
	public bool PickaxeInHand;

	// ---- things
	public readonly List<PickChar> Chars = new List<PickChar>(64);
	public readonly List<PickHeap> Heaps = new List<PickHeap>(64);
	public int HeroCell = -1;
	public int HeroId = -1;
	public Vector3 HeroPosition;
	public int HeroHp;
	/// The cell the game's own attack button would hit, or -1.
	public int AttackTargetCell = -1;
	/// Whom the hero can attack, in the game's own words; only when AttackableKnown.
	public readonly List<int> Attackable = new List<int>(16);
	public bool AttackableKnown;

	// ---- cell selection for an item, spell or examine
	/// The first pull at an enemy was made with a wand in the hand; the next one shoots.
	public bool WandAsks;
	public bool Targeting;
	public string Prompt = "";
	public int MaxRange;
	public AimKind Aim;
	/// The game's inventory pane waits for an item.
	public bool ChoosingItem;

	public int QuickSlotCount = 6;

	public bool Inside(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;
	public bool Valid(int cell) => (uint)cell < (uint)Flags.Length;
	public bool Known(int cell) => (Flags[cell] & (CellFlags.Visited | CellFlags.Mapped | CellFlags.InFov)) != 0;
	public bool Passable(int cell) => (Flags[cell] & CellFlags.Passable) != 0;
	public Vector3 Centre(int cell) => Coords.CellCentre(cell, Width);
	public int CellAt(Vector3 p) {
		int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(-p.z);
		return Inside(x, y) ? x + y * Width : -1;
	}
	public bool Adjacent(int a, int b) {
		if (a == b || a < 0 || b < 0) return false;
		return Mathf.Abs(a % Width - b % Width) <= 1 && Mathf.Abs(a / Width - b / Width) <= 1;
	}
	/// A blow may hit this character. Reach, charm and the like are the game's business once it tells; neutral ones,
	/// among them mimics that still pass for chests, are never struck by a wave of the hand.
	public bool CanAttack(in PickChar c) {
		if (c.Spire) return Mining && PickaxeInHand && Adjacent(c.Cell, HeroCell);
		if (c.Kind != CharKind.Enemy) return false;
		if (AttackableKnown) return Attackable.Contains(c.Id);
		return Adjacent(c.Cell, HeroCell) || c.Cell == AttackTargetCell;
	}
	/// What Hero.handle digs: rock, ore, crystals and boulders of the mine, but not its outermost cells.
	public bool Mineable(int cell) {
		if (!Mining || !Valid(cell) || !Known(cell)) return false;
		int x = cell % Width, y = cell / Width;
		if (x == 0 || y == 0 || x == Width - 1 || y == Height - 1) return false;
		byte t = Terrain[cell];
		return t == Net.Terrain.WALL || t == Net.Terrain.WALL_DECO || t == Net.Terrain.MINE_CRYSTAL || t == Net.Terrain.MINE_BOULDER;
	}
	/// Stairs up or down, where a click on one's own cell leaves the level.
	public bool StairsAt(int cell) {
		byte t = Terrain[cell];
		return t == Net.Terrain.ENTRANCE || t == Net.Terrain.ENTRANCE_SP || t == Net.Terrain.EXIT || t == Net.Terrain.UNLOCKED_EXIT;
	}
	public bool HeapAt(int cell) {
		for (int i = 0; i < Heaps.Count; i++) if (Heaps[i].Cell == cell) return true;
		return false;
	}
	/// Index in Chars of the character in a cell other than the hero, or -1.
	public int CharAt(int cell) {
		for (int i = 0; i < Chars.Count; i++) if (Chars[i].Cell == cell && Chars[i].Id != HeroId) return i;
		return -1;
	}

	/// The point under a character's feet, from its sprite rectangle in game pixels. The game draws a sprite with its
	/// lower edge 6 px above the lower edge of the cell (CharSprite.perspectiveRaise).
	public static Vector3 FootOf(float x, float y, float h) => Coords.PxToLocal(x, y + h * 0.5f - 2f);

	/// Height in cells of terrain that stops a pointing ray, 0 when it can be pointed through.
	/// Low furniture is narrower than its cell; see <see cref="Inset"/>.
	public float BlockHeight(int cell) {
		byte t = Terrain[cell];
		if (Net.Terrain.IsWall(t)) return WallHeight;
		switch (t) {
			case Net.Terrain.DOOR: case Net.Terrain.LOCKED_DOOR: case Net.Terrain.CRYSTAL_DOOR: case Net.Terrain.HERO_LKD_DR:
				return WallHeight;
			case Net.Terrain.BARRICADE: case Net.Terrain.MINE_CRYSTAL: case Net.Terrain.MINE_BOULDER:
			case Net.Terrain.REGION_DECO: case Net.Terrain.REGION_DECO_ALT:
				return Mathf.Min(0.9f, WallHeight);
			case Net.Terrain.STATUE: case Net.Terrain.STATUE_SP:
				return Mathf.Min(1.1f, WallHeight);
			case Net.Terrain.ALCHEMY: case Net.Terrain.CUSTOM_DECO: case Net.Terrain.CUSTOM_DECO_WTR:
				return Mathf.Min(0.6f, WallHeight);
			case Net.Terrain.WELL: case Net.Terrain.EMPTY_WELL:
				return Mathf.Min(0.35f, WallHeight);
			case Net.Terrain.PEDESTAL:
				return Mathf.Min(0.25f, WallHeight);
			default: return 0;
		}
	}
	/// Stands in the way and is good for nothing else: a click on it does nothing in the original.
	public static bool Scenery(byte t) => t == Net.Terrain.STATUE || t == Net.Terrain.STATUE_SP || t == Net.Terrain.REGION_DECO || t == Net.Terrain.REGION_DECO_ALT
		|| t == Net.Terrain.CUSTOM_DECO || t == Net.Terrain.CUSTOM_DECO_WTR;
	public static float Inset(byte t) =>
		Net.Terrain.IsWall(t) || Net.Terrain.IsDoor(t) || t == Net.Terrain.BARRICADE ? 0 : 0.12f;

	/// True where the player's head must not go: anything solid and tall, and everything not yet seen.
	public bool BlocksHead(int x, int y) {
		if (!Inside(x, y)) return true;
		int c = x + y * Width;
		return !Known(c) || BlockHeight(c) > 0.7f && Terrain[c] != Net.Terrain.UNLOCKED_EXIT;
	}

	/// A cell where a click cannot do anything: solid, and nothing walkable that the player has seen touches it, so the
	/// original finds no way there and the hero stays where he is. -1 when there is none.
	public int InertCell() {
		for (int c = 0; c < Width * Height; c++) {
			if (Known(c) && !Net.Terrain.IsWall(Terrain[c])) continue;
			bool lonely = true;
			for (int dy = -1; dy <= 1 && lonely; dy++)
				for (int dx = -1; dx <= 1; dx++) {
					int x = c % Width + dx, y = c / Width + dy;
					if (!Inside(x, y)) continue;
					int n = x + y * Width;
					if (n == HeroCell || Known(n) && !Net.Terrain.IsWall(Terrain[n])) { lonely = false; break; }
				}
			if (lonely) return c;
		}
		return -1;
	}

	/// A plain wall: nothing happens when the hero is sent there, so pointing at it means the floor before it.
	public bool IsInertWall(int cell) {
		if (Mineable(cell)) return false;
		byte t = Terrain[cell];
		return t == Net.Terrain.WALL || t == Net.Terrain.WALL_DECO || t == Net.Terrain.SECRET_DOOR || t == Net.Terrain.BOOKSHELF;
	}
}
}
