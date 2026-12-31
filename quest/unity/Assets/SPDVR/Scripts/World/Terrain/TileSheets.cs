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
using UnityEngine;

namespace SPDVR.World
{
    /// <summary>A decoded texture. Rows run top to bottom, as in the PNG.</summary>
    public sealed class TileImage
    {
        public readonly int Width, Height;
        public readonly Color32[] Pixels;

        public TileImage(int width, int height, Color32[] topRowFirst)
        {
            Width = width; Height = height; Pixels = topRowFirst;
        }
    }

    /// <summary>Supplies the original environment textures by asset path, for example "environment/tiles_sewers.png".</summary>
    public interface ITileImages
    {
        /// <returns>null when the image is not available (yet).</returns>
        TileImage Get(string assetPath);
    }

    /// <summary>
    /// Every 16x16 tile the terrain uses becomes one slice of a texture array, so that one material draws everything, tiles never
    /// bleed into each other and mip maps work. Slices are assigned on first use. This class holds the pixels only;
    /// <see cref="TerrainTextures"/> uploads them.
    /// </summary>
    public sealed class TileAtlas
    {
        public const int Size = 16;
        public const int Capacity = 1024;

        readonly ITileImages source;
        readonly Dictionary<string, Color32[][]> sheets = new Dictionary<string, Color32[][]>();
        readonly Dictionary<long, int> bySheet = new Dictionary<long, int>();
        readonly Dictionary<string, int> sheetIds = new Dictionary<string, int>();
        readonly Dictionary<string, int> named = new Dictionary<string, int>();
        readonly List<Color32[]> slices = new List<Color32[]>();

        public int Count { get { return slices.Count; } }
        /// <summary>Slices from this index on have not been uploaded yet.</summary>
        public int FirstDirty;

        public TileAtlas(ITileImages source)
        {
            this.source = source;
            // Slice 0 is a neutral noise used for solid coloured parts, slice 1 is plain white.
            var noise = new Color32[Size * Size];
            var white = new Color32[Size * Size];
            for (int i = 0; i < noise.Length; i++)
            {
                byte v = (byte)(214 + (Hash.Int(i % Size / 2, i / Size / 2, 71) & 31) + (Hash.Int(i, 3, 5) & 9));
                noise[i] = new Color32(v, v, v, 255);
                white[i] = new Color32(255, 255, 255, 255);
            }
            Add("#noise", noise);
            Add("#white", white);
        }

        public const int Noise = 0, White = 1;

        public Color32[] Pixels(int slice) { return slices[slice]; }

        /// <summary>A slice as the GPU gets it: the smaller versions and their normals.</summary>
        public struct Chains { public Color32[][] Tiles, Normals; }
        readonly List<Chains> chains = new List<Chains>();

        /// <summary>Computes the chains of all new slices. The builder thread does it, so that the main thread only copies.</summary>
        public void Prepare()
        {
            for (int s = chains.Count; s < slices.Count; s++)
            {
                var c = new Chains { Tiles = TerrainMips.Chain(slices[s], Size, TerrainMips.Levels), Normals = new Color32[TerrainMips.Levels][] };
                for (int l = 0; l < TerrainMips.Levels; l++) c.Normals[l] = TerrainMips.Normals(c.Tiles[l], Size >> l, 1.1f);
                chains.Add(c);
            }
        }

        public Chains Chain(int slice) { if (slice >= chains.Count) Prepare(); return chains[slice]; }

        public int Add(string name, Color32[] px)
        {
            int s;
            if (named.TryGetValue(name, out s)) return s;
            if (slices.Count >= Capacity) return Noise;
            s = slices.Count;
            slices.Add(px);
            named[name] = s;
            return s;
        }

        public bool TryGetNamed(string name, out int slice) { return named.TryGetValue(name, out slice); }

        /// <summary>Pixels of one tile of a sheet, or null when the sheet is missing or the index is out of range.</summary>
        public Color32[] Tile(string path, int index)
        {
            Color32[][] tiles;
            if (!sheets.TryGetValue(path, out tiles))
            {
                var img = source.Get(path);
                if (img == null) return null;
                int cols = img.Width / Size, rows = img.Height / Size;
                tiles = new Color32[cols * rows][];
                for (int t = 0; t < tiles.Length; t++)
                {
                    var px = new Color32[Size * Size];
                    int ox = t % cols * Size, oy = t / cols * Size;
                    for (int y = 0; y < Size; y++)
                        System.Array.Copy(img.Pixels, (oy + y) * img.Width + ox, px, y * Size, Size);
                    tiles[t] = px;
                }
                sheets[path] = tiles;
            }
            return index >= 0 && index < tiles.Length ? tiles[index] : null;
        }

        /// <summary>The array slice showing a tile. Falls back to the noise slice if the texture is missing.</summary>
        public int Slice(string path, int index)
        {
            int id;
            if (!sheetIds.TryGetValue(path, out id)) sheetIds[path] = id = sheetIds.Count;
            long key = ((long)id << 32) | (uint)index;
            int s;
            if (bySheet.TryGetValue(key, out s)) return s;
            var px = Tile(path, index);
            if (px == null || slices.Count >= Capacity) return Noise;
            s = slices.Count;
            slices.Add(px);
            bySheet[key] = s;
            return s;
        }

        /// <summary>Average colour of the solid pixels inside a rectangle of a tile.</summary>
        public Color32 Average(string path, int index, int x0, int y0, int w, int h)
        {
            var px = Tile(path, index);
            if (px == null) return new Color32(128, 128, 128, 255);
            int r = 0, g = 0, b = 0, n = 0;
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                {
                    var c = px[y * Size + x];
                    if (c.a < 128) continue;
                    r += c.r; g += c.g; b += c.b; n++;
                }
            if (n == 0) return new Color32(128, 128, 128, 255);
            return new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
        }
    }

    /// <summary>Stable pseudo random numbers from integer coordinates, so a rebuilt chunk always looks the same.</summary>
    public static class Hash
    {
        public static int Int(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2147483647u + 0x9E3779B9u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (int)(h & 0x7fffffff);
            }
        }

        public static float F(int a, int b, int c) { return (Int(a, b, c) & 0xffff) / 65535f; }

        /// <summary>-1 to 1.</summary>
        public static float S(int a, int b, int c) { return F(a, b, c) * 2f - 1f; }
    }
}
