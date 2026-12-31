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
using UnityEngine;

namespace SPDVR.World
{
    /// <summary>Makes the smaller versions of a tile and its surface normals. Rows run top to bottom, like the source images.</summary>
    public static class TerrainMips
    {
        public const int Levels = 5; // 16, 8, 4, 2, 1

        /// <summary>
        /// Gives transparent pixels the colour of their solid neighbours, so that filtering does not draw dark outlines.
        /// </summary>
        public static Color32[] Bleed(Color32[] src, int size)
        {
            var px = (Color32[])src.Clone();
            var solid = new bool[px.Length];
            bool any = false, all = true;
            for (int i = 0; i < px.Length; i++) { solid[i] = px[i].a > 0; any |= solid[i]; all &= solid[i]; }
            if (!any || all) return px;
            var next = new bool[px.Length];
            for (bool more = true; more;)
            {
                more = false;
                Array.Copy(solid, next, solid.Length);
                for (int i = 0; i < px.Length; i++)
                {
                    if (solid[i]) continue;
                    int r = 0, g = 0, b = 0, n = 0, x = i % size, y = i / size;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= size || ny >= size || !solid[ny * size + nx]) continue;
                        var c = px[ny * size + nx];
                        r += c.r; g += c.g; b += c.b; n++;
                    }
                    if (n == 0) { more = true; continue; }
                    px[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                    next[i] = true;
                }
                var t = solid; solid = next; next = t;
            }
            return px;
        }

        /// <summary>Half size, averaged in (nearly) linear light.</summary>
        public static Color32[] Half(Color32[] src, int size)
        {
            int h = size / 2;
            var dst = new Color32[h * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < h; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0, w = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var c = src[(y * 2 + (k >> 1)) * size + x * 2 + (k & 1)];
                        float f = c.a / 255f + .001f;
                        r += c.r * c.r * f; g += c.g * c.g * f; b += c.b * c.b * f; a += c.a; w += f;
                    }
                    dst[y * h + x] = new Color32(Root(r / w), Root(g / w), Root(b / w), (byte)(a / 4 + .5f));
                }
            return dst;
        }

        static byte Root(float f) { return (byte)Math.Min(255, (int)(Math.Sqrt(f) + .5)); }

        /// <summary>Share of a cut out picture that passes the 0.5 alpha test.</summary>
        static float Coverage(Color32[] px, float scale)
        {
            int n = 0;
            for (int i = 0; i < px.Length; i++) if ((int)(px[i].a * scale + .5f) >= 128) n++;
            return n / (float)px.Length;
        }

        /// <summary>All mip levels. Alpha is scaled so that grass and fences do not thin out with distance.</summary>
        public static Color32[][] Chain(Color32[] tile, int size, int levels)
        {
            var m = new Color32[levels][];
            m[0] = Bleed(tile, size);
            float want = Coverage(m[0], 1);
            for (int l = 1; l < levels; l++) m[l] = Half(m[l - 1], size >> (l - 1));
            if (want <= 0 || want >= 1) return m;
            for (int l = 1; l < levels; l++)
            {
                float best = 1, error = 2;
                for (int s = 10; s <= 60; s++)
                {
                    float e = Math.Abs(Coverage(m[l], s / 20f) - want);
                    if (e < error) { error = e; best = s / 20f; }
                }
                for (int i = 0; i < m[l].Length; i++) m[l][i].a = (byte)Math.Min(255, (int)(m[l][i].a * best + .5f));
            }
            return m;
        }

        /// <summary>Tangent space normals from brightness: dark joints lie deeper. x right, y towards the top of the picture.</summary>
        public static Color32[] Normals(Color32[] px, int size, float strength)
        {
            var n = new Color32[px.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Lum(px, size, x + 1, y) - Lum(px, size, x - 1, y), dy = Lum(px, size, x, y - 1) - Lum(px, size, x, y + 1);
                    float nx = -dx * strength, ny = -dy * strength, l = (float)Math.Sqrt(nx * nx + ny * ny + 1);
                    n[y * size + x] = new Color32(Pack(nx / l), Pack(ny / l), Pack(1 / l), 255);
                }
            return n;
        }

        static byte Pack(float f) { return (byte)(f * 127f + 128f); }

        static float Lum(Color32[] px, int size, int x, int y)
        {
            var c = px[((y + size) % size) * size + (x + size) % size];
            return (c.r * 3 + c.g * 6 + c.b) / 2550f;
        }
    }
}
