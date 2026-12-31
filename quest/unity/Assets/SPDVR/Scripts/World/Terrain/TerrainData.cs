/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

using System.Collections.Generic;

namespace SPDVR.World
{
    /// <summary>The parts of the protocol's Level message that terrain needs.</summary>
    public struct TerrainLevel
    {
        public int Serial, Depth, Branch, Width, Height, Entrance, Exit;
        public string LevelClass, TilesPath, WaterPath;
    }

    /// <summary>One cell of the protocol's Cells message.</summary>
    public struct TerrainCell
    {
        public byte Terrain, Vis, Variance;
        /// <summary>ARGB of the 2D fog; only its alpha is used, to follow the brightness setting.</summary>
        public uint Fog;
    }

    /// <summary>One entry of the protocol's Traps message.</summary>
    public struct TerrainTrap
    {
        public int Cell;
        public byte Color, Shape;
        public bool Active;
    }

    /// <summary>One tilemap of the protocol's CustomTiles message.</summary>
    public sealed class TerrainOverlay
    {
        public int Id;
        public byte Layer; // 0 floor, 1 terrain, 2 wall
        public string ClassName, TexturePath;
        public int X, Y, W, H;
        public short[] Data;
        public float Alpha = 1f;

        public int At(int cx, int cy)
        {
            int x = cx - X, y = cy - Y;
            return x < 0 || y < 0 || x >= W || y >= H ? -1 : Data[y * W + x];
        }
    }

    /// <summary>The state of the level as the client knows it. Cells the player has not seen read as <see cref="Tid.Unknown"/>.</summary>
    public sealed class TerrainGrid
    {
        public const int Visited = 1, Mapped = 2, InFov = 4, Discoverable = 8;

        public TerrainLevel Level;
        public int W, H, Region;
        public bool Mining;
        public TerrainCell[] Cells = new TerrainCell[0];
        readonly Dictionary<int, TerrainTrap> traps = new Dictionary<int, TerrainTrap>();
        public readonly List<TerrainOverlay> Overlays = new List<TerrainOverlay>();

        public void Reset(TerrainLevel level)
        {
            Level = level; W = level.Width; H = level.Height;
            Region = TerrainRegion.FromTiles(level.TilesPath);
            Mining = level.TilesPath != null && (level.TilesPath.Contains("crystal") || level.TilesPath.Contains("gnoll"));
            if (Cells.Length < W * H) Cells = new TerrainCell[W * H];
            else System.Array.Clear(Cells, 0, Cells.Length);
            traps.Clear();
            Overlays.Clear();
        }

        public bool Inside(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }

        public bool Seen(int x, int y)
        {
            return Inside(x, y) && IsSeen(Cells[y * W + x].Vis);
        }

        public static bool IsSeen(int vis)
        {
            return (vis & Discoverable) != 0 && (vis & (Visited | Mapped | InFov)) != 0;
        }

        /// <summary>Terrain id, or Unknown for anything the player has not seen. All geometry goes through this.</summary>
        public int T(int x, int y)
        {
            if (!Inside(x, y)) return Tid.Unknown;
            var c = Cells[y * W + x];
            if (!IsSeen(c.Vis)) return Tid.Unknown;
            return c.Terrain == Tid.SecretDoor ? Tid.Wall : c.Terrain == Tid.SecretTrap ? Tid.Empty : c.Terrain;
        }

        public int Variance(int x, int y) { return Inside(x, y) ? Cells[y * W + x].Variance : 0; }

        public bool Wall(int x, int y) { return Tid.IsWall(T(x, y)); }

        /// <summary>A bottomless cell. Prison cages of the alternative kind hang over a chasm.</summary>
        public bool Pit(int x, int y)
        {
            int t = T(x, y);
            return t == Tid.Chasm || (t == Tid.RegionDecoAlt && Region == TerrainRegion.Prison);
        }

        public bool Water(int x, int y) { return Tid.IsWater(T(x, y)); }

        public void SetTraps(TerrainTrap[] list, int count)
        {
            traps.Clear();
            for (int i = 0; i < count; i++) traps[list[i].Cell] = list[i];
        }

        public void CopyTraps(TerrainGrid from)
        {
            traps.Clear();
            foreach (var t in from.traps) traps[t.Key] = t.Value;
        }

        /// <summary>Marks the cells of traps that the new list no longer has.</summary>
        public void MarkMissingTraps(TerrainTrap[] list, int count, TerrainBuilder builder)
        {
            foreach (var t in traps)
            {
                bool still = false;
                for (int i = 0; i < count && !still; i++) still = list[i].Cell == t.Key;
                if (!still) builder.Mark(t.Key % W, t.Key / W);
            }
        }

        public bool Trap(int cell, out TerrainTrap trap) { return traps.TryGetValue(cell, out trap); }
    }
}
