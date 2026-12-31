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
using System.Runtime.InteropServices;
using UnityEngine;

namespace SPDVR.World
{
    /// <summary>
    /// GPU vertex, 28 bytes. Position is in WorldRoot local space (1 unit = 1 cell). Uv is in tiles with v running DOWN the original
    /// image. Slice selects the tile, Sway is how far wind moves the vertex, Emit is self illumination.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TerrainVertex
    {
        public Vector3 Position;
        public sbyte Nx, Ny, Nz, Emit;
        public Color32 Color;
        public ushort U, V, Slice, Sway; // half floats

        public static ushort Half(float f)
        {
            if (f == 0f) return 0;
            int bits = BitConverter.SingleToInt32Bits(f);
            int sign = (bits >> 16) & 0x8000, exp = ((bits >> 23) & 0xff) - 112, man = bits & 0x7fffff;
            if (exp <= 0) return (ushort)sign;
            if (exp >= 31) return (ushort)(sign | 0x7bff);
            int h = sign | (exp << 10) | (man >> 13);
            if ((man & 0x1000) != 0) h++;
            return (ushort)h;
        }
    }

    /// <summary>A coordinate frame: X to the right and Y up as seen by a viewer the surface faces, Z out of the surface.</summary>
    public struct Frame
    {
        public Vector3 O, X, Y, Z;

        public Frame(Vector3 o, Vector3 x, Vector3 y, Vector3 z) { O = o; X = x; Y = y; Z = z; }

        public Vector3 P(float x, float y, float z) { return O + X * x + Y * y + Z * z; }

        public Vector3 D(float x, float y, float z) { return X * x + Y * y + Z * z; }

        /// <summary>Upright frame at a point, turned about the vertical axis; at angle 0 it faces south, like the sprites.</summary>
        public static Frame Upright(Vector3 o, float degrees)
        {
            float a = degrees * Mathf.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Frame(o, new Vector3(c, 0, s), new Vector3(0, 1, 0), new Vector3(s, 0, -c));
        }

        /// <summary>Tilts around the frame's own X then Z axis.</summary>
        public Frame Tilt(float aroundX, float aroundZ)
        {
            float a = aroundX * Mathf.PI / 180f, b = aroundZ * Mathf.PI / 180f;
            float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a), cb = (float)Math.Cos(b), sb = (float)Math.Sin(b);
            Vector3 y = Y * ca + Z * sa, z = Z * ca - Y * sa;
            return new Frame(O, X * cb + y * sb, y * cb - X * sb, z);
        }

        public Frame At(float x, float y, float z) { return new Frame(P(x, y, z), X, Y, Z); }
    }

    /// <summary>A texture reference: a slice and an offset in texels from the tile's top left corner.</summary>
    public struct Tex
    {
        public int Slice;
        public float U, V;

        public Tex(int slice, float u = 0, float v = 0) { Slice = slice; U = u; V = v; }
    }

    /// <summary>Growable list of quads. Reused between chunk builds, so steady state rebuilds do not allocate.</summary>
    public sealed class TerrainMeshBuffer
    {
        public const float Px = 1f / 16f;

        public TerrainVertex[] Vertices = new TerrainVertex[4096];
        public int Count;

        public void Clear() { Count = 0; }

        void Reserve(int n)
        {
            if (Count + n > Vertices.Length) Array.Resize(ref Vertices, Math.Max(Vertices.Length * 2, Count + n));
        }

        static sbyte Sn(float f) { return (sbyte)Mathf.Clamp((int)(f * 127f + (f < 0 ? -0.5f : 0.5f)), -127, 127); }

        public static Color32 Mul(Color32 c, float f)
        {
            return new Color32((byte)Mathf.Clamp((int)(c.r * f + .5f), 0, 255), (byte)Mathf.Clamp((int)(c.g * f + .5f), 0, 255),
                (byte)Mathf.Clamp((int)(c.b * f + .5f), 0, 255), c.a);
        }

        public static Color32 Grey(float f)
        {
            byte v = (byte)Mathf.Clamp((int)(f * 255f + .5f), 0, 255);
            return new Color32(v, v, v, 255);
        }

        /// <summary>One vertex; the caller adds them in groups of four: bottom left, top left, top right, bottom right.</summary>
        public void Vertex(Vector3 p, Vector3 n, float u, float v, int slice, Color32 c, float emit = 0, float sway = 0)
        {
            Reserve(4);
            int i = Count++;
            Vertices[i].Position = p;
            Vertices[i].Nx = Sn(n.x); Vertices[i].Ny = Sn(n.y); Vertices[i].Nz = Sn(n.z); Vertices[i].Emit = Sn(emit);
            Vertices[i].Color = c;
            Vertices[i].U = TerrainVertex.Half(u); Vertices[i].V = TerrainVertex.Half(v);
            Vertices[i].Slice = TerrainVertex.Half(slice); Vertices[i].Sway = TerrainVertex.Half(sway);
        }

        public static Vector3 Normal(Vector3 bl, Vector3 tl, Vector3 br)
        {
            // Unity is left handed: up cross right points at the viewer.
            Vector3 a = tl - bl, b = br - bl;
            float x = a.y * b.z - a.z * b.y, y = a.z * b.x - a.x * b.z, z = a.x * b.y - a.y * b.x;
            float l = (float)Math.Sqrt(x * x + y * y + z * z);
            return l < 1e-9f ? new Vector3(0, 1, 0) : new Vector3(x / l, y / l, z / l);
        }

        /// <summary>Flat quad. Texture rectangle in texels: u0..u1 left to right, v0 at the top edge, v1 at the bottom edge.</summary>
        public void Quad(Vector3 bl, Vector3 tl, Vector3 tr, Vector3 br, int slice, float u0, float v0, float u1, float v1,
            Color32 bottom, Color32 top, float emit = 0)
        {
            Vector3 n = Normal(bl, tl, (br - bl).sqrMagnitude > 1e-9f ? br : tr);
            Vertex(bl, n, u0 * Px, v1 * Px, slice, bottom, emit);
            Vertex(tl, n, u0 * Px, v0 * Px, slice, top, emit);
            Vertex(tr, n, u1 * Px, v0 * Px, slice, top, emit);
            Vertex(br, n, u1 * Px, v1 * Px, slice, bottom, emit);
        }

        /// <summary>Rectangle in a frame, sizes in pixels (1/16 cell), textured one texel per pixel.</summary>
        public void Rect(Frame f, float x, float y, float w, float h, float z, Tex t, Color32 bottom, Color32 top, float emit = 0)
        {
            float x0 = x * Px, x1 = (x + w) * Px, y0 = y * Px, y1 = (y + h) * Px, d = z * Px;
            Quad(f.P(x0, y0, d), f.P(x0, y1, d), f.P(x1, y1, d), f.P(x1, y0, d), t.Slice, t.U, t.V, t.U + w, t.V + h, bottom, top, emit);
        }

        /// <summary>
        /// Box centred on the frame's origin in X and Z and standing on it, sizes in pixels. The side texture wraps around it one
        /// texel per pixel; Y rows are anchored at the top.
        /// </summary>
        public void Box(Frame f, float w, float h, float d, Tex side, Tex top, Color32 bottomTint, Color32 topTint, bool under = false,
            float emit = 0, bool cap = true)
        {
            float x = w * .5f, z = d * .5f;
            for (int k = 0; k < 4; k++)
            {
                float fw = (k & 1) == 0 ? w : d, off = (k & 1) == 0 ? z : x;
                Frame s;
                switch (k)
                {
                    case 0: s = f; break;
                    case 1: s = new Frame(f.O, -f.Z, f.Y, f.X); break;
                    case 2: s = new Frame(f.O, -f.X, f.Y, -f.Z); break;
                    default: s = new Frame(f.O, f.Z, f.Y, -f.X); break;
                }
                float shade = (k & 1) == 0 ? 1f : .9f;
                Rect(s, -fw * .5f, 0, fw, h, off, side, Mul(bottomTint, shade), Mul(topTint, shade), emit);
            }
            if (cap)
                Rect(new Frame(f.P(0, h * Px, 0), f.X, -f.Z, f.Y), -x, -z, w, d, 0, top, topTint, topTint, emit);
            if (under)
                Rect(new Frame(f.O, f.X, f.Z, -f.Y), -x, -z, w, d, 0, top, Mul(bottomTint, .6f), Mul(bottomTint, .6f), emit);
        }

        /// <summary>One ring of a faceted round shape around the frame's Y axis, radii and heights in pixels.</summary>
        public void Ring(Frame f, int sides, float r0, float y0, float r1, float y1, Tex t, float vSpan, Color32 bottom, Color32 top,
            float emit = 0, float turn = .5f)
        {
            float w = 2f * Math.Max(r0, r1) * (float)Math.Sin(Math.PI / sides);
            for (int k = 0; k < sides; k++)
            {
                // Runs so that each facet reads left to right from outside.
                double a0 = Math.PI * 2 * (k - turn) / sides, a1 = Math.PI * 2 * (k + 1 - turn) / sides;
                float s0 = (float)Math.Sin(a0), c0 = (float)Math.Cos(a0), s1 = (float)Math.Sin(a1), c1 = (float)Math.Cos(a1);
                float shade = 1f - .07f * (k & 1);
                Quad(f.P(s0 * r0 * Px, y0 * Px, c0 * r0 * Px), f.P(s0 * r1 * Px, y1 * Px, c0 * r1 * Px),
                    f.P(s1 * r1 * Px, y1 * Px, c1 * r1 * Px), f.P(s1 * r0 * Px, y0 * Px, c1 * r0 * Px),
                    t.Slice, t.U + 8 - w * .5f, t.V, t.U + 8 + w * .5f, t.V + vSpan, Mul(bottom, shade), Mul(top, shade), emit);
            }
        }

        /// <summary>Horizontal regular polygon facing up, textured from above.</summary>
        public void Disc(Frame f, int sides, float r, float y, Tex t, Color32 c, float emit = 0, float turn = .5f)
        {
            // An even polygon is a strip of quads between mirrored corners.
            int half = sides / 2;
            for (int k = 0; k < half - 0; k++)
            {
                double a0 = Math.PI * 2 * (k - turn) / sides, a1 = Math.PI * 2 * (k + 1 - turn) / sides;
                float x0 = (float)Math.Sin(a0) * r, z0 = (float)Math.Cos(a0) * r, x1 = (float)Math.Sin(a1) * r, z1 = (float)Math.Cos(a1) * r;
                Vector3 n = f.Y;
                float cu = t.U + 8, cv = t.V + 8;
                // Two mirrored corners pairs: (a0, -a0) and (a1, -a1) about the axis through turn + half.
                Vector3 c0 = f.P(0, y * Px, 0), p0 = f.P(x0 * Px, y * Px, z0 * Px), p1 = f.P(x1 * Px, y * Px, z1 * Px);
                double b1 = Math.PI * 2 * (k + 2 - turn) / sides;
                if ((k & 1) == 1) continue;
                for (int m = 0; m < 2; m++)
                {
                    double o = m * Math.PI;
                    float ax = (float)Math.Sin(a0 + o) * r, az = (float)Math.Cos(a0 + o) * r;
                    float bx = (float)Math.Sin(a1 + o) * r, bz = (float)Math.Cos(a1 + o) * r;
                    float ex = (float)Math.Sin(b1 + o) * r, ez = (float)Math.Cos(b1 + o) * r;
                    Vertex(c0, n, cu * Px, cv * Px, t.Slice, c, emit);
                    Vertex(f.P(ex * Px, y * Px, ez * Px), n, (cu + ex) * Px, (cv + ez) * Px, t.Slice, c, emit);
                    Vertex(f.P(bx * Px, y * Px, bz * Px), n, (cu + bx) * Px, (cv + bz) * Px, t.Slice, c, emit);
                    Vertex(f.P(ax * Px, y * Px, az * Px), n, (cu + ax) * Px, (cv + az) * Px, t.Slice, c, emit);
                }
            }
        }
    }
}
