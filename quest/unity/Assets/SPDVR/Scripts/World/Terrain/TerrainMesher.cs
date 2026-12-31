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
    /// <summary>How walls are drawn.</summary>
    public enum WallStyle
    {
        /// <summary>Full height, continued upwards into darkness; for standing inside the dungeon.</summary>
        Vault,
        /// <summary>Cut low with a lit top, so that rooms can be looked into from above.</summary>
        CutLow,
        /// <summary>Full height with a lit top.</summary>
        Full,
    }

    /// <summary>The geometry of one chunk, by material.</summary>
    public sealed class TerrainChunkMesh
    {
        public readonly TerrainMeshBuffer Solid = new TerrainMeshBuffer(), Cutout = new TerrainMeshBuffer(),
            Blend = new TerrainMeshBuffer(), Water = new TerrainMeshBuffer();

        public void Clear() { Solid.Clear(); Cutout.Clear(); Blend.Clear(); Water.Clear(); }
    }

    /// <summary>
    /// Builds dungeon geometry from a <see cref="TerrainGrid"/>. Pure data in, vertex arrays out; no Unity objects.
    /// Split over several files: this one has the entry point, floors and walls.
    /// </summary>
    public sealed partial class TerrainMesher
    {
        const float P = TerrainMeshBuffer.Px;
        public const float WallHeight = 1.5f, CutHeight = .5f, VaultHeight = 3.25f, ChasmDepth = 2.5f;

        // Directions: north, east, south, west. North is up on the 2D map and +z here.
        static readonly int[] DX = { 0, 1, 0, -1 }, DY = { -1, 0, 1, 0 };
        static readonly Vector3 Up = new Vector3(0, 1, 0);
        static readonly Vector3[] Out = { new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(-1, 0, 0) };
        static readonly Vector3[] Right = { new Vector3(-1, 0, 0), new Vector3(0, 0, 1), new Vector3(1, 0, 0), new Vector3(0, 0, -1) };
        static readonly Color32 One = new Color32(255, 255, 255, 255), Black = new Color32(0, 0, 0, 255);

        readonly TerrainGrid g;
        readonly TileAtlas a;
        TerrainMeshBuffer solid, cutout, blend, water;
        readonly Dictionary<long, Relief> reliefs = new Dictionary<long, Relief>();

        string sheet;
        const string Features = "environment/terrain_features.png";
        int region;
        WallStyle style;
        float wallH;
        int wallPx;

        public TerrainMesher(TerrainGrid grid, TileAtlas atlas) { g = grid; a = atlas; }

        /// <summary>Call after the grid was reset for a new level.</summary>
        public void LevelChanged()
        {
            sheet = g.Level.TilesPath ?? "environment/tiles_sewers.png";
            region = g.Region;
        }

        public void Build(TerrainChunkMesh mesh, int x0, int y0, int x1, int y1, WallStyle wallStyle)
        {
            mesh.Clear();
            solid = mesh.Solid; cutout = mesh.Cutout; blend = mesh.Blend; water = mesh.Water;
            style = wallStyle;
            wallH = style == WallStyle.CutLow ? CutHeight : WallHeight;
            wallPx = style == WallStyle.CutLow ? 8 : 24;
            for (int y = Math.Max(0, y0); y < Math.Min(g.H, y1); y++)
                for (int x = Math.Max(0, x0); x < Math.Min(g.W, x1); x++)
                    if (g.Seen(x, y)) Cell(x, y);
        }

        static Color32 G(float f) { return TerrainMeshBuffer.Grey(f); }
        static Color32 Mul(Color32 c, float f) { return TerrainMeshBuffer.Mul(c, f); }

        static Color32 Mul(Color32 c, Color32 d)
        {
            return new Color32((byte)(c.r * d.r / 255), (byte)(c.g * d.g / 255), (byte)(c.b * d.b / 255), 255);
        }

        int S(int tile) { return a.Slice(sheet, tile); }

        static int H(int x, int y, int salt, int mod) { return Hash.Int(x, y, salt) % mod; }

        /// <summary>Centre of a cell on the floor.</summary>
        static Vector3 Centre(int x, int y, float h = 0) { return new Vector3(x + .5f, h, -(y + .5f)); }

        /// <summary>Frame of the face of cell (x,y) towards direction d; origin at its lower left corner.</summary>
        static Frame FaceFrame(int x, int y, int d)
        {
            return new Frame(Centre(x, y) + Out[d] * .5f - Right[d] * .5f, Right[d], Up, Out[d]);
        }

        /// <summary>Frame lying on the floor of a cell: X east, Y north, Z up; origin at the south west corner.</summary>
        static Frame FloorFrame(int x, int y, float h = 0)
        {
            return new Frame(new Vector3(x, h, -(y + 1)), new Vector3(1, 0, 0), new Vector3(0, 0, 1), Up);
        }

        // Reliefs are made once per picture. Known and Keep instead of a factory delegate, so that rebuilding does not allocate.
        Relief Known(long key)
        {
            Relief r;
            return reliefs.TryGetValue(key, out r) ? r : null;
        }

        Relief Keep(long key, Relief made) { return reliefs[key] = made; }

        static long Key(int kind, int a, int b = 0, int c = 0) { return ((long)kind << 48) | ((long)(a & 0xffff) << 32) | ((long)(b & 0xffff) << 16) | (uint)(c & 0xffff); }

        // ------------------------------------------------------------------------------------------------ cells

        void Cell(int x, int y)
        {
            int t = g.T(x, y);
            if (g.Pit(x, y))
            {
                Chasm(x, y);
                if (t == Tid.RegionDecoAlt) Prop(x, y, t);
            }
            else if (Tid.IsWall(t))
            {
                string other = g.Overlays.Count > 0 ? WallSheet(x, y) : null;
                if (other == null) Wall(x, y, t);
                else
                {
                    sheet = other; region = TerrainRegion.FromTiles(other);
                    Wall(x, y, t);
                    LevelChanged();
                }
            }
            else
            {
                if (Tid.IsWater(t) && !(g.Overlays.Count > 0 && Has(x, y, Look.Furniture))) WaterCell(x, y);
                else if (!HollowOverlay(x, y) && (!Hollow(t) || FloorReplaced(x, y))) Floor(x, y, t);
                if (Tid.IsDoor(t)) Door(x, y, t);
                else Prop(x, y, t);
            }
            Overlays(x, y, t);
        }

        /// <summary>Cells whose prop brings its own floor.</summary>
        static bool Hollow(int t) { return t == Tid.Exit; }

        // ------------------------------------------------------------------------------------------------ floors

        int FloorTile(int x, int y, int t)
        {
            int v = g.Variance(x, y);
            switch (t)
            {
                case Tid.Grass: case Tid.HighGrass: case Tid.FurrowedGrass: return Sheet.WithAlts(Sheet.Grass, v);
                case Tid.Embers: return Sheet.WithAlts(Sheet.Embers, v);
                case Tid.EmptySp: case Tid.StatueSp: case Tid.EntranceSp: case Tid.Alchemy: return Sheet.WithAlts(Sheet.FloorSp, v);
                case Tid.RegionDecoAlt: return Sheet.WithAlts(region == TerrainRegion.Halls ? Sheet.Floor : Sheet.FloorSp, v);
                case Tid.EmptyDeco:
                    if (g.Mining)
                        for (int d = 0; d < 4; d++)
                            if (g.T(x + DX[d], y + DY[d]) == Tid.MineBoulder && g.Level.TilesPath.Contains("gnoll"))
                                return Sheet.WithAlts(Sheet.MineFloorHeavy, v);
                    return Sheet.WithAlts(Sheet.FloorDeco, v);
                default: return Sheet.WithAlts(Sheet.Floor, v);
            }
        }

        /// <summary>1 for things that shade the floor corner next to them.</summary>
        float Tall(int x, int y)
        {
            int t = g.T(x, y);
            if (Tid.IsWall(t)) return 1f;
            if (Tid.IsDoor(t)) return .6f;
            return 0f;
        }

        float CornerLight(int x, int y, int sx, int sy)
        {
            float s = Tall(x + sx, y), d = Tall(x, y + sy), c = Tall(x + sx, y + sy);
            return 1f - .17f * s - .17f * d - .1f * c;
        }

        void Floor(int x, int y, int t)
        {
            float dim = Tid.IsDoor(t) ? .82f : 1f;
            int over = FloorOverlaySlice(x, y);
            if (over >= 0) { FloorQuad(x, y, over, FloorOverlayHeight(x, y), dim); return; }
            int tile = FloorTile(x, y, t);
            if ((t == Tid.EmptyDeco || t == Tid.Embers) && DecoFloor(x, y, tile, t)) return;
            FloorQuad(x, y, S(tile), 0, dim);
        }

        void FloorQuad(int x, int y, int slice, float h, float dim, float emit = 0)
        {
            float nw = CornerLight(x, y, -1, -1) * dim, ne = CornerLight(x, y, 1, -1) * dim,
                sw = CornerLight(x, y, -1, 1) * dim, se = CornerLight(x, y, 1, 1) * dim;
            Vector3 a0 = new Vector3(x, h, -(y + 1)), a1 = new Vector3(x, h, -y), a2 = new Vector3(x + 1, h, -y), a3 = new Vector3(x + 1, h, -(y + 1));
            // Split along the brighter diagonal so that corner shading stays symmetric.
            if (nw + se < sw + ne)
            {
                solid.Vertex(a1, Up, 0, 0, slice, G(nw), emit); solid.Vertex(a2, Up, 1, 0, slice, G(ne), emit);
                solid.Vertex(a3, Up, 1, 1, slice, G(se), emit); solid.Vertex(a0, Up, 0, 1, slice, G(sw), emit);
            }
            else
            {
                solid.Vertex(a0, Up, 0, 1, slice, G(sw), emit); solid.Vertex(a1, Up, 0, 0, slice, G(nw), emit);
                solid.Vertex(a2, Up, 1, 0, slice, G(ne), emit); solid.Vertex(a3, Up, 1, 1, slice, G(se), emit);
            }
        }

        readonly Dictionary<int, int> opaque = new Dictionary<int, int>();

        /// <summary>A copy of a sprite tile without holes, to be used as a material on solid parts.</summary>
        int Opaque(int slice)
        {
            int s;
            if (opaque.TryGetValue(slice, out s)) return s;
            var from = a.Pixels(slice);
            var px = new Color32[256];
            int r = 0, g1 = 0, b = 0, n = 0;
            foreach (var c in from) if (c.a >= 200) { r += c.r; g1 += c.g; b += c.b; n++; }
            n = Math.Max(1, n);
            var mean = new Color32((byte)(r / n), (byte)(g1 / n), (byte)(b / n), 255);
            for (int i = 0; i < 256; i++) px[i] = from[i].a >= 200 ? from[i] : mean;
            return opaque[slice] = a.Add("#opaque" + slice, px);
        }

        int Charcoal()
        {
            int s;
            if (a.TryGetNamed("#charcoal", out s)) return s;
            var px = new Color32[256];
            for (int i = 0; i < 256; i++)
            {
                int v = 24 + Hash.Int(i & 15, i >> 4, 77) % 26;
                px[i] = new Color32((byte)(v + 5), (byte)v, (byte)(v - 2), 255);
            }
            return a.Add("#charcoal", px);
        }

        static int Lum(Color32 c) { return (c.r * 3 + c.g * 6 + c.b) / 10; }

        static int Diff(Color32 a, Color32 b) { return Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b); }

        static bool Glowing(Color32 c) { return c.r > 90 && c.r > c.g * 2 && c.r > c.b * 2; }

        /// <summary>Stains, pebbles, cracks and embers get a little height from their own pixels.</summary>
        bool DecoFloor(int x, int y, int tile, int t)
        {
            int slice = S(tile);
            var r = Known(Key(1, slice)) ?? Keep(Key(1, slice), MakeDecoFloor(slice, t));
            r.Emit(solid, FloorFrame(x, y), G(.94f));
            return true;
        }

        // ------------------------------------------------------------------------------------------------ walls

        void Wall(int x, int y, int t)
        {
            if (style == WallStyle.CutLow && (t == Tid.LockedExit || t == Tid.UnlockedExit)) { PortalTower(x, y, t); return; }
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DX[d], ny = y + DY[d], n = g.T(nx, ny);
                if (Tid.IsWall(n)) continue;
                WallFace(x, y, t, d, n);
            }
            if (style != WallStyle.Vault) WallTop(x, y, t);
        }

        int WallTile(int x, int y, int t)
        {
            int v = g.Variance(x, y);
            if (t == Tid.Bookshelf) return Sheet.WithAlts(Sheet.FlatBookshelf, v);
            if (t == Tid.WallDeco) return Sheet.WithAlts(Sheet.FlatWallDeco, v);
            return Sheet.WithAlts(Sheet.FlatWall, v);
        }

        void WallFace(int x, int y, int t, int d, int neighbour)
        {
            var f = FaceFrame(x, y, d);
            float left = SideShade(x, y, d, -1), right = SideShade(x, y, d, 1);
            bool door = Tid.IsDoor(neighbour);
            int plain = S(WallTile(x, y, Tid.Wall));
            int special = door ? -1 : WallOverlaySlice(x, y, d);

            // Walls reach below the floor where they stand in water or beside a drop.
            if (Tid.IsWater(neighbour))
                solid.Rect(f, 0, -5, 16, 5, 0, new Tex(plain, 0, 0), G(.35f), G(.6f));

            if ((t == Tid.LockedExit || t == Tid.UnlockedExit) && !door) Portal(f, t, plain, left, right);
            else if (special >= 0) OverlayWall(f, special, plain, left, right);
            else if (region == TerrainRegion.Caves && t != Tid.Bookshelf) RockFace(x, y, d, t == Tid.WallDeco && !door, plain, left, right);
            else if (t == Tid.Bookshelf && !door) ShelfRelief(S(WallTile(x, y, t))).Emit(solid, f, One, .7f, left, right);
            else if (t == Tid.WallDeco && !door) DecoRelief(S(WallTile(x, y, t)), plain).Emit(solid, f, One, .68f, left, right);
            else PlainRelief(plain).Emit(solid, f, One, .68f, left, right);

            Coping(x, y, t, d, f, left, right);
            if (style == WallStyle.Vault) VaultBand(f, plain, left, right);
        }

        /// <summary>Darkens the end of a face that meets another wall at an inner corner. side is -1 for left, 1 for right.</summary>
        float SideShade(int x, int y, int d, int side)
        {
            int rx = (int)Right[d].x * side, ry = -(int)Right[d].z * side;
            return g.Wall(x + DX[d] + rx, y + DY[d] + ry) ? .78f : 1f;
        }

        bool Straight(int x, int y, int d, int side)
        {
            int rx = (int)Right[d].x * side, ry = -(int)Right[d].z * side;
            return g.Wall(x + rx, y + ry) || g.Wall(x + DX[d] + rx, y + DY[d] + ry);
        }

        void VaultBand(Frame f, int plain, float left, float right)
        {
            // Two steps, because the eye reads a single linear fade as a painted gradient.
            float mid = WallHeight * 16 + 10, top = VaultHeight * 16;
            solid.Rect(f, 0, 24, 16, 10, 0, new Tex(plain, 0, -2), G(.5f * Math.Min(1, (left + right) * .5f)), G(.84f * Math.Min(left, right)));
            // The band above fades out completely.
            int n = solid.Count;
            solid.Vertices[n - 4].Color = G(.86f * left); solid.Vertices[n - 3].Color = G(.42f * left);
            solid.Vertices[n - 2].Color = G(.42f * right); solid.Vertices[n - 1].Color = G(.86f * right);
            solid.Rect(f, 0, mid, 16, top - mid, 0, new Tex(plain, 0, 0), G(.42f), G(0));
        }

        /// <summary>Coping stones along the top of a wall; also what gives the cut walls of the diorama their outline.</summary>
        void Coping(int x, int y, int t, int d, Frame f, float left, float right)
        {
            if (region == TerrainRegion.Caves && t != Tid.Bookshelf) return;
            int slice = S(t == Tid.Bookshelf ? Sheet.RaisedShelf : Sheet.RaisedWall);
            float o = region == TerrainRegion.Halls ? 2.5f : 1f, h = 3f;
            // North and south copings own the outer corners.
            bool ends = (d & 1) == 0;
            float x0 = ends && !Straight(x, y, d, -1) ? -o : 0, x1 = 16 + (ends && !Straight(x, y, d, 1) ? o : 0);
            float b = wallPx - h;
            solid.Rect(f, x0, b, x1 - x0, h, o, new Tex(slice, x0, 0), G(.8f * left), G(left));
            // Underside and, where the wall ends, the return.
            solid.Rect(new Frame(f.P(0, b * P, 0), f.X, f.Z, -f.Y), x0, 0, x1 - x0, o, 0, new Tex(slice, x0, 2), G(.4f), G(.4f));
            if (x0 < 0) solid.Rect(new Frame(f.P(x0 * P, b * P, 0), f.Z, f.Y, -f.X), 0, 0, o, h, 0, new Tex(slice, 0, 0), G(.7f), G(.85f));
            if (x1 > 16) solid.Rect(new Frame(f.P(x1 * P, b * P, o * P), -f.Z, f.Y, f.X), 0, 0, o, h, 0, new Tex(slice, 0, 0), G(.7f), G(.85f));
            if (style != WallStyle.Vault)
                solid.Rect(new Frame(f.P(0, wallPx * P, 0), f.X, -f.Z, f.Y), x0, -o, x1 - x0, o, 0, new Tex(slice, x0, 0), One, One);
        }

        // A face with the rows of a wall picture: 16 px tile at the bottom, half of the next one above it (or only half when cut low).
        Relief.Picture WallPicture(int slice, int above)
        {
            var pic = new Relief.Picture(16, wallPx) { Seam = wallPx > 8 ? wallPx - 7 : -1 };
            if (wallPx > 16) pic.Blit(a, above, 0, 0, 0, 8, 16, 8);
            pic.Blit(a, slice, 0, wallPx - Math.Min(16, wallPx), 0, wallPx >= 16 ? 0 : 8, 16, Math.Min(16, wallPx));
            for (int i = 0; i < 4; i++) pic.Edge[i] = 0;
            return pic;
        }

        Relief PlainRelief(int slice)
        {
            return Known(Key(2, slice, wallPx)) ?? Keep(Key(2, slice, wallPx), MakePlain(slice));
        }

        // Demon halls walls are carved into columns: each pixel column stands out by its brightness.
        static void Flute(Relief.Picture pic, Color32[] tile)
        {
            for (int x = 0; x < 16; x++)
            {
                int sum = 0;
                for (int y = 0; y < 16; y++) sum += Lum(tile[y * 16 + x]);
                sum /= 16;
                float z = sum > 128 ? 2f : sum > 100 ? 1f : 0f;
                for (int y = 0; y < pic.H; y++) pic.Z[y * 16 + x] = z;
            }
        }

        Relief DecoRelief(int slice, int plain)
        {
            return Known(Key(3, slice, plain, wallPx)) ?? Keep(Key(3, slice, plain, wallPx), MakeDeco(slice, plain));
        }

        static bool Saturated(Color32 c)
        {
            int mx = Math.Max(c.r, Math.Max(c.g, c.b)), mn = Math.Min(c.r, Math.Min(c.g, c.b));
            return mx - mn > 100;
        }

        Relief ShelfRelief(int slice)
        {
            return Known(Key(4, slice, wallPx)) ?? Keep(Key(4, slice, wallPx), MakeShelf(slice));
        }

        static bool Brown(Color32 c) { return c.r > c.b + 25 && c.r >= c.g && c.g > c.b; }

        // ------------------------------------------------------------------------------------------------ natural rock

        /// <summary>How far, and which way, the rock bulges at a point on the edge between wall and open cells. Shared by all faces that
        /// touch the point, so the surface has no cracks.</summary>
        Vector3 Bulge(float px, float py, float pz, int d)
        {
            float cx = Mathf.Round(px), cz = Mathf.Round(pz);
            float dirX = Out[d].x, dirZ = Out[d].z;
            if (Math.Abs(px - cx) < .01f && Math.Abs(pz - cz) < .01f)
            {
                // A vertical cell edge: look at the four cells around it.
                int gx = (int)cx, gy = -(int)cz;
                float sx = 0, sz = 0;
                for (int k = 0; k < 4; k++)
                {
                    int ox = (k & 1) - 1, oy = (k >> 1) - 1; // cells (gx-1|gx, gy-1|gy)
                    if (g.Wall(gx + ox, gy + oy)) continue;
                    sx += ox < 0 ? -1 : 1; sz += oy < 0 ? 1 : -1;
                }
                dirX = Math.Sign(sx); dirZ = Math.Sign(sz);
            }
            int kx = (int)Mathf.Round(px * 12), ky = (int)Mathf.Round(py * 20), kz = (int)Mathf.Round(pz * 12);
            float amp = py < .01f ? .13f : py > wallH - .01f ? .03f : .15f;
            float m = .02f + amp * Hash.F(kx, ky * 31 + kz, 17);
            float yy = py < .01f || py > wallH - .01f ? 0 : .06f * Hash.S(kx, ky * 37 + kz, 29);
            return new Vector3(dirX * m, yy, dirZ * m);
        }

        static readonly float[] RockColumns = { 0, .34f, .68f, 1f };
        static readonly float[] RockRowsFull = { 0, .34f, .76f, 1.16f, 1.5f };
        static readonly float[] RockRowsCut = { 0, .25f, .5f };

        void RockFace(int x, int y, int d, bool ore, int plain, float left, float right)
        {
            var f = FaceFrame(x, y, d);
            var rows = style == WallStyle.CutLow ? RockRowsCut : RockRowsFull;
            for (int j = 0; j + 1 < rows.Length; j++)
                for (int i = 0; i < 3; i++)
                {
                    float u0 = RockColumns[i], u1 = RockColumns[i + 1], v0 = rows[j], v1 = rows[j + 1];
                    Vector3 bl = f.P(u0, v0, 0), tl = f.P(u0, v1, 0), tr = f.P(u1, v1, 0), br = f.P(u1, v0, 0);
                    bl += Bulge(bl.x, bl.y, bl.z, d); tl += Bulge(tl.x, tl.y, tl.z, d);
                    tr += Bulge(tr.x, tr.y, tr.z, d); br += Bulge(br.x, br.y, br.z, d);
                    float lo = v0 < .01f ? .62f : 1f, sl = left + (right - left) * u0, sr = left + (right - left) * u1;
                    var n1 = TerrainMeshBuffer.Normal(bl, tl, br);
                    solid.Vertex(bl, n1, u0, 1 - v0, plain, G(lo * sl)); solid.Vertex(tl, n1, u0, 1 - v1, plain, G(sl));
                    solid.Vertex(tr, n1, u1, 1 - v1, plain, G(sr)); solid.Vertex(br, n1, u1, 1 - v0, plain, G(lo * sr));
                }
            if (ore) Ore(x, y, d, f);
        }

        /// <summary>Gold veins: nuggets cut out of the ore tile and set into the bulging rock.</summary>
        void Ore(int x, int y, int d, Frame f)
        {
            int slice = S(WallTile(x, y, Tid.WallDeco));
            var r = Known(Key(5, slice, wallPx)) ?? Keep(Key(5, slice, wallPx), MakeOre(slice));
            // The vein follows the rock: each vertex moves with the average bulge of this face.
            for (int i = 0; i < r.Verts.Length; i++)
            {
                var v = r.Verts[i];
                float lift = .075f * Mathf.Min(1f, 4f * Mathf.Min(v.P.x, 1 - v.P.x) + .4f);
                solid.Vertex(f.P(v.P.x, v.P.y, v.P.z + lift), f.D(v.N.x, v.N.y, v.N.z), v.U, v.Tv, v.Slice, Mul(One, v.Shade), v.Emit);
            }
        }

        // ------------------------------------------------------------------------------------------------ wall tops

        /// <summary>
        /// The top of a wall, stitched like the 2D upper wall layer: solid rock is black and a lit rim follows every edge towards
        /// open space, including inner corners.
        /// </summary>
        void WallTop(int x, int y, int t)
        {
            const float rim = 4;
            var f = FloorFrame(x, y, wallH);
            bool n = !g.Wall(x, y - 1), e = !g.Wall(x + 1, y), s = !g.Wall(x, y + 1), w = !g.Wall(x - 1, y);
            bool wood = t == Tid.Bookshelf;
            bool deco = g.Mining && t == Tid.WallDeco;
            int across = S(wood ? Sheet.RaisedShelf : deco ? Sheet.RaisedWallDeco : Sheet.RaisedWall);
            int internalSet = wood ? Sheet.InternalWood : deco ? Sheet.InternalDeco : Sheet.InternalWall;
            int east = S(internalSet + 3), west = S(internalSet + 12);
            // The middle of a free standing shelf is wood, not rock.
            var core = wood ? G(.75f) : region == TerrainRegion.Halls ? G(.5f) : G(1f);
            int coreSlice = S(internalSet);
            float x0 = w ? rim : 0, x1 = e ? 16 - rim : 16, y0 = s ? rim : 0, y1 = n ? 16 - rim : 16;
            if (region == TerrainRegion.Caves && !wood)
            {
                RockTop(x, y, n, e, s, w, across, east, west, coreSlice);
                return;
            }
            solid.Rect(f, x0, y0, x1 - x0, y1 - y0, 0, new Tex(coreSlice, 6, 2), core, core);
            if (n) solid.Rect(f, 0, 16 - rim, 16, rim, 0, new Tex(across, 0, 0), One, One);
            if (s) solid.Rect(f, 0, 0, 16, rim, 0, new Tex(across, 0, 0), One, One);
            if (e) solid.Rect(f, 16 - rim, y0, rim, y1 - y0, 0, new Tex(east, 12, 16 - y1), One, One);
            if (w) solid.Rect(f, 0, y0, rim, y1 - y0, 0, new Tex(west, 0, 16 - y1), One, One);
            // Inner corners. Slightly above, so that they may overlap the core.
            for (int k = 0; k < 4; k++)
            {
                int sx = (k & 1) == 0 ? -1 : 1, sy = k < 2 ? -1 : 1;
                if ((sx < 0 ? w : e) || (sy < 0 ? n : s) || g.Wall(x + sx, y + sy)) continue;
                solid.Rect(f, sx < 0 ? 0 : 16 - rim, sy < 0 ? 16 - rim : 0, rim, rim, .1f, new Tex(across, 4, 0), One, One);
            }
        }

        void RockTop(int x, int y, bool n, bool e, bool s, bool w, int across, int east, int west, int core)
        {
            // Outer vertices follow the bulge of the faces below them.
            for (int cy = 0; cy < 3; cy++)
                for (int cx = 0; cx < 3; cx++)
                {
                    float[] c = RockTopLines;
                    float x0 = c[cx], x1 = c[cx + 1], z0 = c[cy], z1 = c[cy + 1]; // cy counts southwards
                    bool lit = cx == 0 && w || cx == 2 && e || cy == 0 && n || cy == 2 && s;
                    if (!lit && cx != 1 && cy != 1) lit = !g.Wall(x + cx - 1, y + cy - 1);
                    Vector3 bl = RockTopPoint(x, y, x0, z1, n, e, s, w), tl = RockTopPoint(x, y, x0, z0, n, e, s, w),
                        tr = RockTopPoint(x, y, x1, z0, n, e, s, w), br = RockTopPoint(x, y, x1, z1, n, e, s, w);
                    bool side = cy == 1 && lit;
                    int sl = !lit ? core : side ? (cx == 0 ? west : east) : across;
                    float v0 = side ? z0 : 0, v1 = side ? z1 : .25f;
                    if (!lit) { v0 = z0; v1 = z1; }
                    solid.Vertex(bl, Up, side ? x0 : x0, v1, sl, One); solid.Vertex(tl, Up, x0, v0, sl, One);
                    solid.Vertex(tr, Up, x1, v0, sl, One); solid.Vertex(br, Up, x1, v1, sl, One);
                }
        }

        static readonly float[] RockTopLines = { 0, .25f, .75f, 1f };

        Vector3 RockTopPoint(int x, int y, float fx, float fy, bool n, bool e, bool s, bool w)
        {
            var p = new Vector3(x + fx, wallH, -(y + fy));
            bool ex = fx == 0 || fx == 1, ey = fy == 0 || fy == 1;
            if (ex && ey) return p + Bulge(p.x, p.y, p.z, 0);
            // Points between the corners do not exist on the faces, so the rim edge there is only approximately flush.
            if (ex && (fx == 0 ? w : e)) return p + Out[fx == 0 ? 3 : 1] * .03f;
            if (ey && (fy == 0 ? n : s)) return p + Out[fy == 0 ? 0 : 2] * .03f;
            return p;
        }

        Relief MakeDecoFloor(int slice, int t)
        {
            var pic = new Relief.Picture(16, 16);
            pic.Blit(a, slice, 0, 0);
            var plain = a.Pixels(S(Sheet.Floor));
            for (int i = 0; i < 256; i++)
            {
                var c = pic.Px[i];
                if (t == Tid.Embers)
                {
                    if (Glowing(c)) { pic.Z[i] = 1f; pic.E[i] = .85f; }
                    else if (Lum(c) < 14)
                    {
                        // Pure black pixels would look like holes in the floor: draw them as charred lumps.
                        pic.Z[i] = (Hash.Int(i % 16 / 2, i / 32, 3) & 1) == 0 ? 1.5f : .5f;
                        pic.Slice[i] = Charcoal();
                    }
                }
                else if (region == TerrainRegion.Caves) { if (Lum(c) > 75) pic.Z[i] = Lum(c) > 120 ? 2f : 1f; }
                else if (region == TerrainRegion.Halls) { if (Glowing(c)) { pic.Z[i] = -.5f; pic.E[i] = .7f; } }
                else if (region == TerrainRegion.City) { if (Lum(c) < Lum(plain[i]) - 14 && Lum(c) < 45) pic.Z[i] = -.75f; }
                else if (region == TerrainRegion.Sewers) { if (c.r > c.b + 38 && c.g > c.b + 30) pic.Z[i] = .6f; }
            }
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            return Relief.Build(pic);
        }

        Relief MakePlain(int slice)
        {
            var pic = WallPicture(slice, slice);
            if (region == TerrainRegion.Halls) Flute(pic, a.Pixels(slice));
            return Relief.Build(pic);
        }

        Relief MakeDeco(int slice, int plain)
        {
            var pic = WallPicture(slice, plain);
            var tile = a.Pixels(plain);
            if (region == TerrainRegion.Halls) Flute(pic, tile);
            for (int i = 0; i < pic.Z.Length; i++)
            {
                if (pic.Slice[i] != slice) continue;
                var c = pic.Px[i];
                int lum = Lum(c);
                bool changed = Diff(c, tile[pic.Ty[i] * 16 + pic.Tx[i]]) > 60;
                if (region == TerrainRegion.Halls) { if (Saturated(c)) { pic.Z[i] = 1f; pic.E[i] = .55f; } }
                else if (region == TerrainRegion.City) { if (changed && lum < 130 && pic.Ty[i] < 15) pic.Z[i] = -2f; } // not the lowest row: no floor reaches in there
                else if (lum < 75) pic.Z[i] = lum < 40 ? -4f : -2.5f; // the mouth of the drain or niche
                else if (changed && pic.Tx[i] > 2 && pic.Tx[i] < 13) pic.Z[i] = 1f; // its frame
            }
            return Relief.Build(pic);
        }

        Relief MakeShelf(int slice)
        {
            var pic = WallPicture(slice, slice);
            for (int i = 0; i < pic.Z.Length; i++)
            {
                int tx = pic.Tx[i], ty = pic.Ty[i];
                var c = pic.Px[i];
                // Frame: outer columns, top board, middle and bottom shelf. Books stand back, gaps are deep.
                bool frame = tx == 0 || tx == 15 || ty == 0 || Brown(c) && (ty == 7 || ty == 8 || ty == 15 || ty == 1);
                pic.Z[i] = frame ? 1f : Lum(c) < 32 ? -3f : -1f;
            }
            return Relief.Build(pic);
        }

        Relief MakeOre(int slice)
        {
            var pic = new Relief.Picture(16, wallPx);
            pic.Blit(a, slice, 0, wallPx - 16);
            if (wallPx > 16) pic.Blit(a, slice, 0, -8, 0, 0);
            pic.HoleZ = -3;
            for (int i = 0; i < pic.Z.Length; i++)
            {
                var c = pic.Px[i];
                bool gold = pic.Z[i] > Relief.Hole && c.r > 110 && c.r > c.b + 60;
                pic.Z[i] = gold ? (Lum(c) > 170 ? 2f : 1.25f) : Relief.Hole;
                pic.E[i] = gold ? .12f : 0;
            }
            return Relief.Build(pic);
        }
    }
}
