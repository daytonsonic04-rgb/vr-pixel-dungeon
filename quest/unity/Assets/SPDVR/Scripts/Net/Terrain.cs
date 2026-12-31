// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Net {

/// Terrain ids of com.shatteredpixel...levels.Terrain. Secret doors arrive as WALL and hidden traps as EMPTY.
public abstract class Terrain {
	public const byte CHASM = 0, EMPTY = 1, GRASS = 2, EMPTY_WELL = 3, WALL = 4, DOOR = 5, OPEN_DOOR = 6, ENTRANCE = 7,
		EXIT = 8, EMBERS = 9, LOCKED_DOOR = 10, PEDESTAL = 11, WALL_DECO = 12, BARRICADE = 13, EMPTY_SP = 14,
		HIGH_GRASS = 15, SECRET_DOOR = 16, SECRET_TRAP = 17, TRAP = 18, INACTIVE_TRAP = 19, EMPTY_DECO = 20,
		LOCKED_EXIT = 21, UNLOCKED_EXIT = 22, CUSTOM_DECO = 23, WELL = 24, STATUE = 25, STATUE_SP = 26, BOOKSHELF = 27,
		ALCHEMY = 28, WATER = 29, FURROWED_GRASS = 30, CRYSTAL_DOOR = 31, CUSTOM_DECO_EMPTY = 32, REGION_DECO = 33,
		REGION_DECO_ALT = 34, MINE_CRYSTAL = 35, MINE_BOULDER = 36, ENTRANCE_SP = 37, HERO_LKD_DR = 38, CUSTOM_DECO_WTR = 39;

	/// Full-height, wall-like terrain (walls, their decorated variants, bookshelves and dungeon exits set into walls).
	public static bool IsWall(byte t) =>
		t == WALL || t == WALL_DECO || t == BOOKSHELF || t == LOCKED_EXIT || t == UNLOCKED_EXIT || t == SECRET_DOOR;

	/// Any door, open or not.
	public static bool IsDoor(byte t) =>
		t == DOOR || t == OPEN_DOOR || t == LOCKED_DOOR || t == CRYSTAL_DOOR || t == HERO_LKD_DR;
}
}

namespace SPDVR {
/// The same under a second name: inside SPDVR.* plain "Terrain" then means this and not UnityEngine.Terrain.
public abstract class Terrain : Net.Terrain { }
}
