/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

namespace SPDVR.World
{
    /// <summary>Terrain ids of levels/Terrain.java and the stitching sets of tiles/DungeonTileSheet.java.</summary>
    public static class Tid
    {
        public const int Unknown = -1; // off the map, or a cell the player has not seen; behaves as solid rock
        public const int Chasm = 0, Empty = 1, Grass = 2, EmptyWell = 3, Wall = 4, Door = 5, OpenDoor = 6, Entrance = 7,
            Exit = 8, Embers = 9, LockedDoor = 10, Pedestal = 11, WallDeco = 12, Barricade = 13, EmptySp = 14,
            HighGrass = 15, SecretDoor = 16, SecretTrap = 17, Trap = 18, InactiveTrap = 19, EmptyDeco = 20,
            LockedExit = 21, UnlockedExit = 22, CustomDeco = 23, Well = 24, Statue = 25, StatueSp = 26, Bookshelf = 27,
            Alchemy = 28, Water = 29, FurrowedGrass = 30, CrystalDoor = 31, CustomDecoEmpty = 32, RegionDeco = 33,
            RegionDecoAlt = 34, MineCrystal = 35, MineBoulder = 36, EntranceSp = 37, HeroLockedDoor = 38, CustomDecoWater = 39;
        public const int Count = 40;

        public static bool IsWall(int t)
        {
            return t == Unknown || t == Wall || t == WallDeco || t == SecretDoor || t == LockedExit || t == UnlockedExit || t == Bookshelf;
        }

        public static bool IsDoor(int t)
        {
            return t == Door || t == OpenDoor || t == LockedDoor || t == HeroLockedDoor || t == CrystalDoor;
        }

        public static bool IsWater(int t) { return t == Water || t == CustomDecoWater; }

        /// <summary>Ground whose edge is drawn over neighbouring water.</summary>
        public static bool StitchesWater(int t, int region)
        {
            switch (t)
            {
                case Empty: case Grass: case EmptyWell: case Entrance: case Exit: case Embers: case Barricade: case HighGrass:
                case FurrowedGrass: case SecretTrap: case Trap: case InactiveTrap: case EmptyDeco: case CustomDeco: case Well:
                case Statue: case RegionDeco: case Alchemy: case CustomDecoEmpty: case MineCrystal: case MineBoulder:
                case Door: case OpenDoor: case LockedDoor: case HeroLockedDoor: case CrystalDoor:
                    return true;
                case RegionDecoAlt: return region == TerrainRegion.Halls;
                default: return false;
            }
        }
    }

    public static class TerrainRegion
    {
        public const int Sewers = 0, Prison = 1, Caves = 2, City = 3, Halls = 4;

        /// <summary>The look follows the tileset, not the depth (the last shop is city at depth 21, mines are caves).</summary>
        public static int FromTiles(string path)
        {
            if (path == null) return Sewers;
            if (path.Contains("prison")) return Prison;
            if (path.Contains("caves")) return Caves;
            if (path.Contains("city")) return City;
            if (path.Contains("halls")) return Halls;
            return Sewers;
        }
    }

    /// <summary>Tile indices in a 256x256 region tileset, from DungeonTileSheet.java.</summary>
    public static class Sheet
    {
        public const int Floor = 0, FloorDeco = 1, Grass = 2, Embers = 3, FloorSp = 4, MineFloorHeavy = 5, FloorAlt1 = 6,
            FloorDecoAlt = 7, GrassAlt = 8, EmbersAlt = 9, FloorSpAlt = 10, MineFloorHeavyAlt = 11, FloorAlt2 = 12;
        public const int Entrance = 16, Exit = 17, Well = 18, EmptyWell = 19, Pedestal = 20, EntranceSp = 22;
        public const int Chasm = 24, ChasmFloor = 25, ChasmFloorSp = 26, ChasmWall = 27, ChasmWater = 28;
        public const int Water = 32;
        public const int FlatWall = 48, FlatWallDeco = 49, FlatBookshelf = 50, FlatWallAlt = 52, FlatWallDecoAlt = 53, FlatBookshelfAlt = 54;
        public const int FlatDoor = 56, FlatDoorOpen = 57, FlatDoorLocked = 58, FlatDoorCrystal = 59, UnlockedExit = 60, LockedExit = 61;
        public const int FlatAlchemy = 64, FlatBarricade = 65, FlatHighGrass = 66, FlatFurrowed = 67;
        public const int FlatStatue = 72, FlatStatueSp = 73, FlatRegionDeco = 74, FlatRegionDecoAlt = 75, FlatMine = 76;
        public const int RaisedWall = 80, RaisedWallDeco = 84, RaisedWallDoor = 88, RaisedShelf = 92;
        public const int RaisedDoorSideways = 116;
        public const int RaisedAlchemy = 120, RaisedBarricade = 121, RaisedHighGrass = 122;
        public const int RaisedRegionDeco = 130, RaisedRegionDecoAlt = 131, RaisedMine = 132;
        public const int InternalWall = 144, InternalDeco = 160, InternalWood = 176;
        public const int Overhang = 192, OverhangDeco = 196, OverhangWood = 200;
        public const int AlchemyOver = 232, BarricadeOver = 233, HighGrassOver = 234, FurrowedOver = 235, HighGrassOverAlt = 237, FurrowedOverAlt = 238;
        public const int StatueOver = 240, StatueSpOver = 241, RegionDecoOver = 242, RegionDecoAltOver = 243, MineOver = 244;

        /// <summary>DungeonTileSheet.getVisualWithAlts for the tiles used in 3D.</summary>
        public static int WithAlts(int visual, int variance)
        {
            switch (visual)
            {
                case Floor: return variance < 5 ? FloorAlt2 : variance < 52.5f ? FloorAlt1 : Floor;
                case FloorDeco: return variance < 50 ? FloorDecoAlt : visual;
                case Grass: return variance < 50 ? GrassAlt : visual;
                case Embers: return variance < 50 ? EmbersAlt : visual;
                case FloorSp: return variance < 50 ? FloorSpAlt : visual;
                case MineFloorHeavy: return variance < 50 ? MineFloorHeavyAlt : visual;
                case FlatWall: case FlatWallDeco: case FlatBookshelf: return variance < 50 ? visual + 4 : visual;
                default: return visual;
            }
        }
    }
}
