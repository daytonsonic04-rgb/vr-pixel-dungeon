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

namespace SPDVR.World
{
    /// <summary>
    /// The fog of war as a small picture: (2W+1) x (2H+1) texels, one in the middle of every cell and one on every border and
    /// corner. Borders take the darker of the two cells, so filtering gives soft edges and light never leaks into the unseen.
    /// Two bytes per texel: brightness, and how strongly the "known from a map" blue applies. Changes fade in over a moment.
    /// </summary>
    public sealed class TerrainFogMap
    {
        const float Speed = 5f; // full range per second

        public int W { get; private set; }
        public int H { get; private set; }
        public int TexW { get { return 2 * W + 1; } }
        public int TexH { get { return 2 * H + 1; } }
        /// <summary>Row 0 is the north edge of the level.</summary>
        public byte[] Texels = new byte[0];

        float[] light = new float[0], blue = new float[0], lightTo = new float[0], blueTo = new float[0];
        int[] fading = new int[0];
        bool[] listed = new bool[0];
        int fadingCount;
        bool dirty;

        public bool Fading { get { return fadingCount > 0; } }

        public void Reset(int w, int h)
        {
            W = w; H = h;
            int n = w * h;
            if (light.Length < n)
            {
                light = new float[n]; blue = new float[n]; lightTo = new float[n]; blueTo = new float[n]; fading = new int[n]; listed = new bool[n];
            }
            else
            {
                Array.Clear(light, 0, n); Array.Clear(blue, 0, n); Array.Clear(lightTo, 0, n); Array.Clear(blueTo, 0, n); Array.Clear(listed, 0, n);
            }
            fadingCount = 0;
            Texels = new byte[TexW * TexH * 2];
            dirty = true;
        }

        /// <summary>What a cell's fog should look like. fogArgb is the colour the 2D game puts over the cell.</summary>
        public static void Target(int vis, uint fogArgb, out float light, out float blue)
        {
            blue = 0;
            if (!TerrainGrid.IsSeen(vis)) { light = 0; return; }
            if ((vis & TerrainGrid.InFov) != 0) { light = 1; return; }
            float a = (fogArgb >> 24) / 255f;
            // An opaque or missing value would hide or reveal too much: use the game's normal shade.
            light = a <= 0 || a >= 1 ? .4f : 1 - a;
            if ((vis & TerrainGrid.Visited) == 0) blue = 1;
        }

        public void Set(int cell, int vis, uint fogArgb, bool atOnce)
        {
            float l, b;
            Target(vis, fogArgb, out l, out b);
            lightTo[cell] = l; blueTo[cell] = b;
            if (light[cell] == l && blue[cell] == b) return;
            if (atOnce) { light[cell] = l; blue[cell] = b; dirty = true; }
            else if (!listed[cell]) { listed[cell] = true; fading[fadingCount++] = cell; }
        }

        /// <summary>Advances the fades. True when <see cref="Texels"/> changed and must be uploaded.</summary>
        public bool Tick(float dt)
        {
            if (fadingCount == 0 && !dirty) return false;
            int x0 = W, y0 = H, x1 = -1, y1 = -1;
            if (dirty) { x0 = y0 = 0; x1 = W - 1; y1 = H - 1; }
            float step = Math.Max(0, dt) * Speed;
            int keep = 0;
            for (int i = 0; i < fadingCount; i++)
            {
                int c = fading[i], x = c % W, y = c / W;
                light[c] = Toward(light[c], lightTo[c], step);
                blue[c] = Toward(blue[c], blueTo[c], step);
                if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y;
                if (light[c] == lightTo[c] && blue[c] == blueTo[c]) listed[c] = false;
                else fading[keep++] = c;
            }
            fadingCount = keep;
            dirty = false;
            if (x1 < 0) return false;
            for (int ty = 2 * y0; ty <= 2 * y1 + 2; ty++)
                for (int tx = 2 * x0; tx <= 2 * x1 + 2; tx++)
                {
                    // An odd texel coordinate is inside one cell, an even one is on the line between two.
                    int cx1 = tx >> 1, cx0 = (tx & 1) == 1 ? cx1 : cx1 - 1, cy1 = ty >> 1, cy0 = (ty & 1) == 1 ? cy1 : cy1 - 1;
                    float l = 1, b = 0;
                    for (int cy = cy0; cy <= cy1; cy++)
                        for (int cx = cx0; cx <= cx1; cx++)
                        {
                            if (cx < 0 || cy < 0 || cx >= W || cy >= H) { l = 0; continue; }
                            int c = cy * W + cx;
                            if (light[c] < l) l = light[c];
                            if (blue[c] > b) b = blue[c];
                        }
                    int t = (ty * TexW + tx) * 2;
                    Texels[t] = (byte)(l * 255 + .5f); Texels[t + 1] = (byte)(b * 255 + .5f);
                }
            return true;
        }

        static float Toward(float v, float to, float step) { return v < to ? Math.Min(to, v + step) : Math.Max(to, v - step); }
    }
}
