/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */


using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using SPDVR.Net;
using SPDVR.World;
using UnityEngine;

namespace SPDVR.Tests.World
{
    /// <summary>
    /// Levels for the terrain tests: small rooms with one terrain in the middle, and levels the original generator made
    /// (Levels~/*.lvl, written by Offline~/dump from the unmodified Java code; "base" are the floor tiles the 2D game shows).
    /// </summary>
    public sealed class TerrainFixture
    {
        public TerrainLevel Level;
        public TerrainCell[] Cells;
        public int[] Base;
        public int Hero;
        public readonly List<TerrainTrap> Traps = new List<TerrainTrap>();
        public readonly List<TerrainOverlay> Overlays = new List<TerrainOverlay>();

        public static readonly string[] Regions = { "sewers", "prison", "caves", "city", "halls" };
        public const byte Seen = TerrainGrid.Visited | TerrainGrid.InFov | TerrainGrid.Discoverable;

        static string Here([CallerFilePath] string path = "") { return Path.GetDirectoryName(path); }

        public static string LevelFolder
        {
            get
            {
                string f = Path.Combine(Application.dataPath, "SPDVR/Tests/Editor/Terrain/Levels~");
                return Directory.Exists(f) ? f : Path.Combine(Here(), "Levels~");
            }
        }

        public static IEnumerable<string> Files()
        {
            var files = Directory.GetFiles(LevelFolder, "*.lvl");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files) yield return Path.GetFileNameWithoutExtension(f);
        }

        /// <summary>A 5x5 room inside 9x9 cells with one kind of terrain, alone or in a small group, or set into its walls.</summary>
        public static TerrainFixture Room(int region, int id, int salt = 5)
        {
            const int W = 9;
            string sheet = id == Tid.MineCrystal && region == 2 ? "caves_crystal" : id == Tid.MineBoulder && region == 2 ? "caves_gnoll" : Regions[region];
            var f = new TerrainFixture
            {
                Level = new TerrainLevel { Depth = region * 5 + 2, Width = W, Height = W, LevelClass = "Test",
                    TilesPath = "environment/tiles_" + sheet + ".png", WaterPath = "environment/water" + region + ".png" },
                Cells = new TerrainCell[W * W], Hero = 4 * W + 4
            };
            for (int i = 0; i < W * W; i++)
            {
                int x = i % W, y = i / W;
                bool wall = x < 2 || y < 2 || x > 6 || y > 6;
                f.Cells[i] = new TerrainCell { Terrain = (byte)(wall ? Tid.Wall : Tid.Empty), Vis = Seen, Variance = (byte)(Hash.Int(x, y, salt) % 100) };
            }
            Action<int, int> set = (x, y) => f.Cells[y * W + x].Terrain = (byte)id;
            if (Tid.IsWall(id)) { set(3, 2); set(4, 2); set(5, 2); }
            else if (Tid.IsDoor(id)) { f.Cells[W + 4].Terrain = (byte)Tid.Empty; set(4, 2); set(2, 4); f.Cells[4 * W + 1].Terrain = (byte)Tid.Empty; }
            else { set(4, 4); if (id != Tid.Entrance && id != Tid.Exit && id != Tid.EntranceSp) { set(3, 4); set(4, 3); } }
            if (id == Tid.Trap || id == Tid.InactiveTrap)
                for (int k = 0; k < 9; k++)
                {
                    int c = (3 + k / 3) * W + 3 + k % 3;
                    f.Cells[c].Terrain = (byte)id;
                    f.Traps.Add(new TerrainTrap { Cell = c, Color = (byte)((k + region) % 8), Shape = (byte)((k + region) % 7), Active = id == Tid.Trap });
                }
            return f;
        }

        public static TerrainFixture Read(string name)
        {
            var f = new TerrainFixture();
            foreach (var line in File.ReadAllLines(Path.Combine(LevelFolder, name + ".lvl")))
            {
                var p = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                switch (p[0])
                {
                    case "level":
                        f.Level = new TerrainLevel { Depth = N(p[1]), Branch = N(p[2]), LevelClass = p[3], Width = N(p[4]), Height = N(p[5]), TilesPath = p[6], WaterPath = p[7] };
                        f.Hero = N(p[10]);
                        f.Cells = new TerrainCell[f.Level.Width * f.Level.Height];
                        f.Base = new int[f.Cells.Length];
                        break;
                    case "terrain": for (int i = 1; i < p.Length; i++) f.Cells[i - 1].Terrain = (byte)N(p[i]); break;
                    case "variance": for (int i = 1; i < p.Length; i++) f.Cells[i - 1].Variance = (byte)N(p[i]); break;
                    case "base": for (int i = 1; i < p.Length; i++) f.Base[i - 1] = N(p[i]); break;
                    case "discoverable": for (int i = 0; i < f.Cells.Length; i++) f.Cells[i].Vis = On(p, i) ? Seen : (byte)0; break;
                    case "trap":
                        if (Yes(p[5])) f.Traps.Add(new TerrainTrap { Cell = N(p[1]), Color = (byte)N(p[2]), Shape = (byte)N(p[3]), Active = Yes(p[4]) });
                        break;
                    case "custom":
                        var o = new TerrainOverlay { Id = N(p[1]), Layer = (byte)N(p[2]), ClassName = p[3], TexturePath = p[4], X = N(p[5]), Y = N(p[6]), W = N(p[7]), H = N(p[8]) };
                        o.Data = new short[o.W * o.H];
                        for (int i = 0; i < o.Data.Length; i++) o.Data[i] = (short)N(p[9 + i]);
                        f.Overlays.Add(o);
                        break;
                }
            }
            return f;
        }

        static int N(string s) { return int.Parse(s); }
        static bool Yes(string s) { return s == "1" || s == "true"; }
        static bool On(string[] p, int i) { return p.Length > 2 ? p[i + 1] == "1" : p[1][i] == '1'; }

        public void Into(TerrainGrid g)
        {
            g.Reset(Level);
            Array.Copy(Cells, g.Cells, Cells.Length);
            g.SetTraps(Traps.ToArray(), Traps.Count);
            g.Overlays.AddRange(Overlays);
        }

        public void Into(TerrainView v)
        {
            v.LoadLevel(Level);
            for (int i = 0; i < Cells.Length; i++) v.SetCell(i, Cells[i]);
            foreach (var o in Overlays) v.SetOverlay(o);
            v.SetTraps(Traps.ToArray(), Traps.Count);
        }

        // ------------------------------------------------------------------------------------------------ pictures

        static readonly Dictionary<string, TileImage> loaded = new Dictionary<string, TileImage>();

        public static TileImage Load(string path)
        {
            TileImage i;
            if (loaded.TryGetValue(path, out i)) return i;
            var file = AssetSource.Read(path);
            if (file == null) return null;
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            t.LoadImage(file, false);
            i = TerrainSystem.FromTexture(t);
            UnityEngine.Object.DestroyImmediate(t);
            return loaded[path] = i;
        }

        public sealed class Images : ITileImages { public TileImage Get(string path) { return Load(path); } }
    }
}
