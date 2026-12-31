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
using UnityEngine;

namespace SPDVR.World
{
    /// <summary>
    /// Turns pixel art into solid geometry: every pixel gets a height above a base plane, equal neighbours are merged into large
    /// rectangles and the steps between them are closed with side walls. The result is a reusable template.
    /// </summary>
    public sealed class Relief
    {
        public struct V
        {
            public Vector3 P, N; // in the target frame, units of cells
            public float U, Tv, Shade, Emit;
            public int Slice;
        }

        public const float Hole = -999f;

        public V[] Verts = new V[0];

        /// <summary>
        /// Adds the template to a buffer. The shade is multiplied by a gradient: <paramref name="foot"/> at the bottom rising to 1 at
        /// 7 pixels, and from <paramref name="left"/> to <paramref name="right"/> across.
        /// </summary>
        public void Emit(TerrainMeshBuffer b, Frame f, Color32 tint, float foot = 1f, float left = 1f, float right = 1f)
        {
            for (int i = 0; i < Verts.Length; i++)
            {
                var v = Verts[i];
                float s = v.Shade;
                if (foot < 1f && v.P.y < .4375f) s *= foot + (1f - foot) * Mathf.Max(0f, v.P.y) / .4375f;
                if (left < 1f || right < 1f) s *= left + (right - left) * v.P.x;
                b.Vertex(f.P(v.P.x, v.P.y, v.P.z), f.D(v.N.x, v.N.y, v.N.z), v.U, v.Tv, v.Slice, TerrainMeshBuffer.Mul(tint, s), v.Emit);
            }
        }

        // Describes the picture being converted.
        public sealed class Picture
        {
            public readonly int W, H;
            public readonly Color32[] Px;
            public readonly int[] Slice;
            public readonly byte[] Tx, Ty;
            public readonly float[] Z, E;
            /// <summary>What the outside of the picture counts as: north, east, south, west.</summary>
            public readonly float[] Edge = { Hole, Hole, Hole, Hole };
            /// <summary>Holes are closed down to this height.</summary>
            public float HoleZ;
            /// <summary>Force a seam so that the foot shading has vertices to hold on to; -1 for none.</summary>
            public int Seam = -1;

            public Picture(int w, int h)
            {
                W = w; H = h;
                Px = new Color32[w * h]; Slice = new int[w * h]; Tx = new byte[w * h]; Ty = new byte[w * h];
                Z = new float[w * h]; E = new float[w * h];
                for (int i = 0; i < Z.Length; i++) Z[i] = Hole;
            }

            /// <summary>Copies tile rows into the picture and sets their height to 0 where the pixel is solid.</summary>
            public void Blit(TileAtlas a, int slice, int dx, int dy, int sx = 0, int sy = 0, int w = 16, int h = 16)
            {
                var px = a.Pixels(slice);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int tx = (sx + x) & 15, ty = (sy + y) & 15, i = (dy + y) * W + dx + x;
                        if (dy + y < 0 || dy + y >= H || dx + x < 0 || dx + x >= W) continue;
                        var c = px[ty * 16 + tx];
                        if (c.a < 128) continue;
                        Px[i] = c; Slice[i] = slice; Tx[i] = (byte)tx; Ty[i] = (byte)ty; Z[i] = 0;
                    }
            }

            /// <summary>Rows of the picture that contain solid pixels.</summary>
            public void Bounds(out int top, out int bottom)
            {
                top = H; bottom = -1;
                for (int i = 0; i < Z.Length; i++)
                    if (Z[i] > Hole) { top = Math.Min(top, i / W); bottom = Math.Max(bottom, i / W); }
            }

            public Picture Mirrored()
            {
                var m = new Picture(W, H) { HoleZ = HoleZ, Seam = Seam };
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x, j = y * W + W - 1 - x;
                        m.Px[j] = Px[i]; m.Slice[j] = Slice[i]; m.Tx[j] = Tx[i]; m.Ty[j] = Ty[i]; m.Z[j] = Z[i]; m.E[j] = E[i];
                    }
                m.mirrored = !mirrored;
                return m;
            }

            internal bool mirrored;
        }

        static readonly List<V> tmp = new List<V>(1024);

        /// <summary>
        /// The picture's left bottom corner becomes the frame origin. <paramref name="baseRow"/> rows below the picture's bottom are
        /// cut off (used to stand sprites on the floor).
        /// </summary>
        public static Relief Build(Picture p, float x0 = 0, float y0 = 0, float sideShade = .78f)
        {
            tmp.Clear();
            int w = p.W, h = p.H;
            var used = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    if (used[i] || p.Z[i] <= Hole) continue;
                    int x1 = x + 1;
                    while (x1 < w && Same(p, used, i, y * w + x1, x1 - x, 0)) x1++;
                    int y1 = y + 1;
                    while (y1 < h && y1 != p.Seam)
                    {
                        bool ok = true;
                        for (int k = x; k < x1 && ok; k++) ok = Same(p, used, i, y1 * w + k, k - x, y1 - y);
                        if (!ok) break;
                        y1++;
                    }
                    for (int yy = y; yy < y1; yy++) for (int xx = x; xx < x1; xx++) used[yy * w + xx] = true;
                    Face(p, i, x, y, x1, y1, x0, y0);
                }
            for (int y = 0; y < h; y++) { Side(p, y, false, x0, y0, sideShade); }
            for (int x = 0; x < w; x++) { Side(p, x, true, x0, y0, sideShade); }
            return new Relief { Verts = tmp.ToArray() };
        }

        static bool Same(Picture p, bool[] used, int a, int b, int dx, int dy)
        {
            if (used[b] || p.Z[b] != p.Z[a] || p.E[b] != p.E[a] || p.Slice[b] != p.Slice[a]) return false;
            int sx = p.mirrored ? -dx : dx;
            return p.Tx[b] == p.Tx[a] + sx && p.Ty[b] == p.Ty[a] + dy;
        }

        static float Shade(float z) { return z >= 0 ? 1f : Mathf.Max(.3f, 1f + z * .07f); }

        static void Face(Picture p, int i, int x, int y, int x1, int y1, float ox, float oy)
        {
            const float P = TerrainMeshBuffer.Px;
            float z = p.Z[i] * P, u0 = p.Tx[i] * P, v0 = p.Ty[i] * P, u1, v1 = v0 + (y1 - y) * P, s = Shade(p.Z[i]);
            if (p.mirrored) { u0 += P; u1 = u0 - (x1 - x) * P; } else u1 = u0 + (x1 - x) * P;
            float l = (x + ox) * P, r = (x1 + ox) * P, b = (p.H - y1 + oy) * P, t = (p.H - y + oy) * P;
            var n = new Vector3(0, 0, 1);
            Add(new Vector3(l, b, z), n, u0, v1, s, p, i); Add(new Vector3(l, t, z), n, u0, v0, s, p, i);
            Add(new Vector3(r, t, z), n, u1, v0, s, p, i); Add(new Vector3(r, b, z), n, u1, v1, s, p, i);
        }

        static void Add(Vector3 pos, Vector3 n, float u, float v, float s, Picture p, int i)
        {
            tmp.Add(new V { P = pos, N = n, U = u, Tv = v, Shade = s, Emit = p.E[i], Slice = p.Slice[i] });
        }

        static float Height(Picture p, int x, int y)
        {
            float z;
            if (y < 0) z = p.Edge[0]; else if (x >= p.W) z = p.Edge[1]; else if (y >= p.H) z = p.Edge[2]; else if (x < 0) z = p.Edge[3];
            else z = p.Z[y * p.W + x];
            return z <= Hole ? p.HoleZ : z;
        }

        // Walks along one row (looking at steps between rows y-1 and y handled by the column pass) or one column.
        static void Side(Picture p, int line, bool column, float ox, float oy, float shade)
        {
            const float P = TerrainMeshBuffer.Px;
            // column == true: horizontal edges between (x, y-1) and (x, y) are merged along x, so iterate per edge row instead.
            int w = p.W, h = p.H;
            if (!column)
            {
                // Edges above row `line` and, for the last row, below it.
                for (int e = line; e <= (line == h - 1 ? h : line); e++)
                    for (int x = 0; x < w;)
                    {
                        float a = Height(p, x, e - 1), b = Height(p, x, e);
                        if (a == b) { x++; continue; }
                        bool upper = a > b; // the pixel above the edge is higher: the side faces down (south)
                        int oyr = upper ? e - 1 : e, i = oyr >= 0 && oyr < h ? oyr * w + x : -1;
                        if (i < 0 || p.Z[i] <= Hole) { x++; continue; }
                        int x1 = x + 1;
                        while (x1 < w && Height(p, x1, e - 1) == a && Height(p, x1, e) == b && p.Slice[oyr * w + x1] == p.Slice[i]
                            && p.E[oyr * w + x1] == p.E[i]) x1++;
                        float lo = Math.Min(a, b) * P, hi = Math.Max(a, b) * P, yy = (h - e + oy) * P, l = (x + ox) * P, r = (x1 + ox) * P;
                        float v = (p.Ty[i] + .5f) * P, u0 = p.Tx[i] * P, u1 = u0 + (x1 - x) * P;
                        if (p.mirrored) { u0 += P; u1 = u0 - (x1 - x) * P; }
                        float s = Shade(Math.Max(a, b)) * shade, s0 = Shade(Math.Min(a, b)) * shade;
                        var n = new Vector3(0, upper ? -1 : 1, 0);
                        if (upper)
                        {
                            Add(new Vector3(l, yy, lo), n, u0, v, s0, p, i); Add(new Vector3(l, yy, hi), n, u0, v, s, p, i);
                            Add(new Vector3(r, yy, hi), n, u1, v, s, p, i); Add(new Vector3(r, yy, lo), n, u1, v, s0, p, i);
                        }
                        else
                        {
                            Add(new Vector3(r, yy, lo), n, u1, v, s0, p, i); Add(new Vector3(r, yy, hi), n, u1, v, s, p, i);
                            Add(new Vector3(l, yy, hi), n, u0, v, s, p, i); Add(new Vector3(l, yy, lo), n, u0, v, s0, p, i);
                        }
                        x = x1;
                    }
                return;
            }
            for (int e = line; e <= (line == w - 1 ? w : line); e++)
                for (int y = 0; y < h;)
                {
                    float a = Height(p, e - 1, y), b = Height(p, e, y);
                    if (a == b) { y++; continue; }
                    bool left = a > b; // the pixel left of the edge is higher: the side faces right
                    int c = left ? e - 1 : e, i = c >= 0 && c < w ? y * w + c : -1;
                    if (i < 0 || p.Z[i] <= Hole) { y++; continue; }
                    int y1 = y + 1;
                    while (y1 < h && y1 != p.Seam && Height(p, e - 1, y1) == a && Height(p, e, y1) == b && p.Slice[y1 * w + c] == p.Slice[i]
                        && p.E[y1 * w + c] == p.E[i] && p.Ty[y1 * w + c] == p.Ty[i] + y1 - y) y1++;
                    float lo = Math.Min(a, b) * P, hi = Math.Max(a, b) * P, xx = (e + ox) * P, bt = (h - y1 + oy) * P, tp = (h - y + oy) * P;
                    float u = (p.Tx[i] + .5f) * P, v0 = p.Ty[i] * P, v1 = v0 + (y1 - y) * P;
                    float s = Shade(Math.Max(a, b)) * shade, s0 = Shade(Math.Min(a, b)) * shade;
                    var n = new Vector3(left ? 1 : -1, 0, 0);
                    if (left)
                    {
                        Add(new Vector3(xx, bt, hi), n, u, v1, s, p, i); Add(new Vector3(xx, tp, hi), n, u, v0, s, p, i);
                        Add(new Vector3(xx, tp, lo), n, u, v0, s0, p, i); Add(new Vector3(xx, bt, lo), n, u, v1, s0, p, i);
                    }
                    else
                    {
                        Add(new Vector3(xx, bt, lo), n, u, v1, s0, p, i); Add(new Vector3(xx, tp, lo), n, u, v0, s0, p, i);
                        Add(new Vector3(xx, tp, hi), n, u, v0, s, p, i); Add(new Vector3(xx, bt, hi), n, u, v1, s, p, i);
                    }
                    y = y1;
                }
        }

        /// <summary>
        /// Rounds a sprite: height grows with the distance to the outline. Stands on the frame origin, centred in X, and is closed
        /// at the back with its mirror image. Inner pixels darker than <paramref name="sunkenBelow"/> are set back.
        /// </summary>
        public static Relief Inflate(Picture p, float maxDepth, int sunkenBelow = -1)
        {
            int top, bottom;
            p.Bounds(out top, out bottom);
            if (bottom < 0) return new Relief();
            int w = p.W, h = p.H;
            var d = new int[w * h];
            for (int i = 0; i < d.Length; i++) d[i] = p.Z[i] > Hole ? 99 : 0;
            for (int pass = 0; pass < 12; pass++)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = y * w + x;
                        if (d[i] == 0) continue;
                        int m = Math.Min(x == 0 ? 0 : d[i - 1], x == w - 1 ? 0 : d[i + 1]);
                        m = Math.Min(m, y == 0 ? 0 : d[i - w]);
                        if (y < bottom) m = Math.Min(m, d[i + w]); // the foot rests on the floor and stays thick
                        d[i] = Math.Min(d[i], m + 1);
                    }
            for (int i = 0; i < d.Length; i++)
                if (d[i] > 0) p.Z[i] = Math.Min(maxDepth, d[i] <= 1 ? 1.5f : d[i] == 2 ? 3f : d[i] == 3 ? 4f : 5f);
            if (sunkenBelow >= 0)
                for (int i = 0; i < d.Length; i++)
                {
                    var c = p.Px[i];
                    if (d[i] > 2 && (c.r * 3 + c.g * 6 + c.b) / 10 < sunkenBelow) p.Z[i] = Math.Max(.5f, p.Z[i] - 1.25f);
                }
            p.HoleZ = 0;
            float oy = bottom + 1 - h;
            var front = Build(p, -w * .5f, oy);
            var back = Build(p.Mirrored(), -w * .5f, oy);
            var all = new V[front.Verts.Length + back.Verts.Length];
            front.Verts.CopyTo(all, 0);
            for (int i = 0; i < back.Verts.Length; i++)
            {
                var v = back.Verts[i];
                v.P = new Vector3(-v.P.x, v.P.y, -v.P.z); v.N = new Vector3(-v.N.x, v.N.y, -v.N.z);
                all[front.Verts.Length + i] = v;
            }
            return new Relief { Verts = all };
        }
    }
}
