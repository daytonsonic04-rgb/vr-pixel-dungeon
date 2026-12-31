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
using NUnit.Framework;
using SPDVR.World;
using UnityEngine;
using Object = UnityEngine.Object;
using Range = NUnit.Framework.RangeAttribute;

namespace SPDVR.Tests.World
{
    /// <summary>
    /// Contact sheets for looking at: every terrain in every region, and whole levels, through the real shaders. Written to
    /// $SPDVR_TERRAIN_OUT, skipped without it. What would be wrong in a picture: holes that show black through a wall or floor, faces
    /// missing or inside out, flicker patterns of two surfaces in one place, stretched or misplaced tile pixels, a prop nobody could
    /// name, burnt out or unreadably dark surfaces, light beyond the seen area.
    /// Besides that a picture FAILS IF more than 97% of it is black or more than 5% is pure white.
    /// </summary>
    public sealed class TerrainPictures
    {
        static readonly Color[] Ambient = { C(0x5A6E62), C(0x5C5E70), C(0x70624E), C(0x6A6478), C(0x74504A) };
        static Color C(int rgb) { return new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f); }

        static void Check(Color32[] px, string what)
        {
            int black = 0, white = 0;
            foreach (var c in px) { if (c.r + c.g + c.b < 6) black++; if (c.r > 253 && c.g > 253 && c.b > 253) white++; }
            Assert.Less(black, px.Length * .97f, what + " is empty"); Assert.Less(white, px.Length * .05f, what + " is burnt out");
        }

        static void Sheet(string name, int cols, int size, List<Color32[]> pics)
        {
            int rows = (pics.Count + cols - 1) / cols;
            var t = new Texture2D(cols * size, rows * size, TextureFormat.RGBA32, false);
            t.SetPixels32(new Color32[t.width * t.height]);
            for (int i = 0; i < pics.Count; i++) t.SetPixels32(i % cols * size, (rows - 1 - i / cols) * size, size, size, pics[i]);
            Directory.CreateDirectory(TerrainStage.Folder);
            File.WriteAllBytes(Path.Combine(TerrainStage.Folder, name + ".png"), t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }

        [Test]
        public void EveryTerrain([Values("eye", "above")] string from, [Range(0, 3)] int part)
        {
            if (TerrainStage.Folder == null) Assert.Ignore("SPDVR_TERRAIN_OUT is not set");
            var pics = new List<Color32[]>();
            for (int id = part * 10; id < part * 10 + 10; id++)
                for (int region = 0; region < 5; region++)
                    using (var s = new TerrainStage(from == "eye" ? 2 : .12f))
                    {
                        TerrainFixture.Room(region, id).Into(s.View);
                        s.View.Style = from == "eye" ? WallStyle.Vault : WallStyle.CutLow;
                        s.View.BuildAll();
                        s.Mood(from == "eye" ? Ambient[region] : Color.Lerp(Ambient[region], Color.white, .35f));
                        s.Light(new Vector3(4.5f, 1f, -6.2f));
                        pics.Add(from == "eye" ? s.Shoot(new Vector3(4.9f, .82f, -6.6f), -8, 14, 66, 300, 300) : s.Shoot(new Vector3(4.5f, 4.6f, -8.9f), 0, 48, 42, 300, 300));
                        Check(pics[pics.Count - 1], "terrain " + id + " in region " + region);
                    }
            Sheet("terrain_" + from + "_" + part * 10, 5, 300, pics);
        }

        /// <summary>Each fixture level from the hero's eyes (four directions) and from above, fully explored.</summary>
        [Test]
        public void Levels([ValueSource(typeof(TerrainFixture), nameof(TerrainFixture.Files))] string level)
        {
            if (TerrainStage.Folder == null) Assert.Ignore("SPDVR_TERRAIN_OUT is not set");
            var f = TerrainFixture.Read(level);
            int w = f.Level.Width, region = TerrainRegion.FromTiles(f.Level.TilesPath), hero = Free(f);
            var at = new Vector3(hero % w + .5f, .82f, -(hero / w) - .5f);
            var pics = new List<Color32[]>();
            using (var s = new TerrainStage(2))
            {
                f.Into(s.View); s.View.BuildAll(); s.Mood(Ambient[region]); s.Light(at + Vector3.up * .25f);
                for (int k = 0; k < 4; k++) pics.Add(s.Shoot(at, k * 90, 12, 80, 480, 480));
            }
            using (var s = new TerrainStage(.12f))
            {
                f.Into(s.View); s.View.Style = WallStyle.CutLow; s.View.BuildAll(); s.Mood(Color.Lerp(Ambient[region], Color.white, .35f)); s.Light(at);
                pics.Add(s.Shoot(at + new Vector3(0, 8, -6), 0, 52, 60, 480, 480));
                float far = Mathf.Max(f.Level.Width, f.Level.Height) * 1.05f;
                pics.Add(s.Shoot(new Vector3(w * .5f, far, -f.Level.Height * .5f - far * .35f), 0, 71, 55, 480, 480));
            }
            foreach (var p in pics) Check(p, level);
            Sheet("level_" + level, 3, 480, pics);
        }

        // The hero's cell, or the nearest one with room around it.
        static int Free(TerrainFixture f)
        {
            int w = f.Level.Width, best = f.Hero; float bestScore = -1e9f;
            for (int c = w + 1; c < f.Cells.Length - w - 1; c++)
            {
                if (f.Cells[c].Terrain != Tid.Empty && f.Cells[c].Terrain != Tid.EmptySp) continue;
                float open = 0;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int n = c + dy * w + dx;
                        if (n >= 0 && n < f.Cells.Length && f.Cells[n].Vis != 0 && !Tid.IsWall(f.Cells[n].Terrain)) open++;
                    }
                float ax = c % w - f.Hero % w, ay = c / w - f.Hero / w, score = open - Mathf.Sqrt(ax * ax + ay * ay) * .7f;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }
    }
}
