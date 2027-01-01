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
    // Water, chasms, doors, stairs and exits.
    public sealed partial class TerrainMesher
    {
        public const float WaterLevel = -.17f;

        // ------------------------------------------------------------------------------------------------ water

        void WaterCell(int x, int y)
        {
            WaterQuad(x, y, WaterLevel);
            int mask = 0;
            bool stitch = g.T(x, y) == Tid.Water;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DX[d], ny = y + DY[d], n = g.T(nx, ny);
                if (Tid.IsWater(n) || Tid.IsWall(n) || g.Pit(nx, ny)) continue;
                if (stitch && Tid.StitchesWater(n, region)) mask |= 1 << d;
                // Bank below the neighbour's floor.
                int slice = S(FloorTile(nx, ny, n));
                var f = FaceFrame(nx, ny, (d + 2) & 3);
                solid.Rect(f, 0, -5, 16, 5, 0, new Tex(slice, 0, 11), G(.3f), G(.7f));
            }
            if (mask != 0)
            {
                // A little larger than the cell and a hair lower: otherwise bright water shines through the joint with the floor.
                const float e = .004f;
                var f = new Frame(new Vector3(x - e, -.001f, -(y + 1) - e), new Vector3(1 + 2 * e, 0, 0), new Vector3(0, 0, 1 + 2 * e), Up);
                ShoreRelief(mask).Emit(solid, f, G(.97f));
            }
        }

        void WaterQuad(int x, int y, float h)
        {
            Vector3 p = new Vector3(x, h, -(y + 1));
            // World anchored texture coordinates: the water picture covers two cells.
            water.Vertex(p, Up, x * .5f % 8, (y + 1) * .5f % 8, 0, G(CornerLight(x, y, -1, 1)));
            water.Vertex(p + new Vector3(0, 0, 1), Up, x * .5f % 8, ((y + 1) * .5f % 8) - .5f, 0, G(CornerLight(x, y, -1, -1)));
            water.Vertex(p + new Vector3(1, 0, 1), Up, (x * .5f % 8) + .5f, ((y + 1) * .5f % 8) - .5f, 0, G(CornerLight(x, y, 1, -1)));
            water.Vertex(p + new Vector3(1, 0, 0), Up, (x * .5f % 8) + .5f, (y + 1) * .5f % 8, 0, G(CornerLight(x, y, 1, 1)));
        }

        /// <summary>The ragged ground edge the 2D game draws over water, as a real bank with a wet ledge.</summary>
        Relief ShoreRelief(int mask)
        {
            int slice = S(Sheet.Water + mask);
            return Known(Key(6, slice)) ?? Keep(Key(6, slice), MakeShore(slice, mask));
        }

        // ------------------------------------------------------------------------------------------------ chasm

        void Chasm(int x, int y)
        {
            float bottom = -ChasmDepth;
            var f = FloorFrame(x, y, bottom);
            solid.Rect(f, 0, 0, 16, 16, 0, new Tex(TileAtlas.White), Black, Black);
            for (int d = 0; d < 4; d++)
            {
                int nx = x + DX[d], ny = y + DY[d];
                if (!g.Seen(nx, ny) || g.Pit(nx, ny)) continue;
                int n = g.T(nx, ny);
                var c = FaceFrame(nx, ny, (d + 2) & 3);
                string other = g.Overlays.Count > 0 ? WallSheet(nx, ny) : null;
                int rock = a.Slice(other ?? sheet, WallTile(nx, ny, Tid.Wall));
                bool wall = Tid.IsWall(n), wet = Tid.IsWater(n);
                float edge = wet ? WaterLevel : GroundEdge(nx, ny);
                float t0 = wall ? .62f : .55f;
                solid.Rect(c, 0, -16, 16, Math.Max(0, 16 + edge * 16), 0, new Tex(rock, 0, 0), G(.3f), G(t0));
                solid.Rect(c, 0, -ChasmDepth * 16, 16, ChasmDepth * 16 - 16, 0, new Tex(rock, 0, 0), G(0), G(.3f));
                if (wet) { Fall(c); continue; }
                if (wall || edge < 0) continue;
                Lip(nx, ny, n, c, d);
            }
        }

        /// <summary>Broken slabs of floor jutting over the drop.</summary>
        void Lip(int nx, int ny, int n, Frame c, int d)
        {
            int over = FloorOverlaySlice(nx, ny), slice = over >= 0 ? over : S(FloorTile(nx, ny, n));
            bool boards = n == Tid.EmptySp || n == Tid.StatueSp;
            int x0 = 0, k = 0;
            while (x0 < 16)
            {
                int w = boards ? 4 : 3 + H(nx * 4 + d, ny, 40 + k, 4);
                if (x0 + w > 14) w = 16 - x0;
                float o = boards ? 1.5f : .5f + H(nx * 4 + d, ny, 60 + k, 5) * .5f, h = boards ? 2 : 2 + H(nx * 4 + d, ny, 80 + k, 3);
                var s = c.At(x0 * P, 0, 0);
                solid.Rect(s, 0, -h, w, h, o, new Tex(slice, x0, 12), G(.55f), G(.95f));
                solid.Rect(new Frame(s.O, s.X, -s.Z, s.Y), 0, -o, w, o, 0, new Tex(slice, x0, 13), One, One);
                solid.Rect(new Frame(s.P(0, -h * P, 0), s.Z, s.Y, -s.X), 0, 0, o, h, 0, new Tex(slice, x0, 12), G(.45f), G(.7f));
                solid.Rect(new Frame(s.P(w * P, -h * P, o * P), -s.Z, s.Y, s.X), 0, 0, o, h, 0, new Tex(slice, x0, 12), G(.45f), G(.7f));
                solid.Rect(new Frame(s.P(0, -h * P, 0), s.X, s.Z, -s.Y), 0, 0, w, o, 0, new Tex(slice, x0, 12), G(.2f), G(.2f));
                x0 += w; k++;
            }
        }

        /// <summary>Water pouring over the edge.</summary>
        void Fall(Frame c)
        {
            float top = WaterLevel, o = .07f;
            Vector3 a0 = c.P(0, top, 0), a1 = c.P(1, top, 0), b0 = c.P(0, top - .12f, o), b1 = c.P(1, top - .12f, o), c0 = c.P(0, -1.9f, o), c1 = c.P(1, -1.9f, o);
            var n = c.Z;
            Color32 lit = One, dark = Black;
            water.Vertex(b0, n, 0, .06f, 0, lit, 0, 1); water.Vertex(a0, Up, 0, 0, 0, lit, 0, 1);
            water.Vertex(a1, Up, .5f, 0, 0, lit, 0, 1); water.Vertex(b1, n, .5f, .06f, 0, lit, 0, 1);
            water.Vertex(c0, n, 0, .95f, 0, dark, 0, 1); water.Vertex(b0, n, 0, .06f, 0, lit, 0, 1);
            water.Vertex(b1, n, .5f, .06f, 0, lit, 0, 1); water.Vertex(c1, n, .5f, .95f, 0, dark, 0, 1);
        }

        // ------------------------------------------------------------------------------------------------ doors

        /// <summary>True when the walls are to the west and east, so that the door faces north and south.</summary>
        bool DoorAcross(int x, int y)
        {
            int we = (g.Wall(x - 1, y) ? 1 : 0) + (g.Wall(x + 1, y) ? 1 : 0), ns = (g.Wall(x, y - 1) ? 1 : 0) + (g.Wall(x, y + 1) ? 1 : 0);
            if (we != ns) return we > ns;
            // As the 2D tiles do: a wall to the north makes it a sideways door.
            return !g.Wall(x, y - 1);
        }

        void Door(int x, int y, int t)
        {
            bool across = DoorAcross(x, y);
            var f = across ? Frame.Upright(Centre(x, y), 0) : new Frame(Centre(x, y), new Vector3(0, 0, 1), Up, new Vector3(1, 0, 0));
            int leafTile = t == Tid.CrystalDoor ? Sheet.FlatDoorCrystal : t == Tid.LockedDoor || t == Tid.HeroLockedDoor ? Sheet.FlatDoorLocked : Sheet.FlatDoor;
            int custom = DoorOverlaySlice(x, y);
            int leaf = custom >= 0 ? custom : S(leafTile);
            int frameSlice = S(t == Tid.CrystalDoor ? Sheet.FlatDoorCrystal : Sheet.FlatDoor);
            int plain = S(WallTile(x, y, Tid.Wall));
            float h = style == WallStyle.CutLow ? 11 : 16;
            float glow = t == Tid.CrystalDoor ? .35f : 0;

            // Posts, cut from the door picture's own frame.
            for (int s = -1; s <= 1; s += 2)
                solid.Box(f.At(s * 7 * P, 0, 0), 2, h, 9, new Tex(frameSlice, s < 0 ? 0 : 14, 16 - h), new Tex(frameSlice, 0, 0), G(.7f), One, false, 0, style == WallStyle.CutLow);

            var r = Leaf(leaf, custom >= 0 ? -1 : t, (int)h, glow);
            if (t == Tid.OpenDoor)
            {
                // Swung aside against the wall of the passage.
                var o = new Frame(f.P(-5.2f * P, 0, 0), -f.Z, f.Y, f.X);
                r.Emit(solid, o, One);
                r.Emit(solid, new Frame(f.P(-5.2f * P, 0, 0), f.Z, f.Y, -f.X), One);
            }
            else
            {
                if (t == Tid.CrystalDoor)
                {
                    // One sees through it into the room, as in the game.
                    Glass(r, f);
                    Glass(r, new Frame(f.O, -f.X, f.Y, -f.Z));
                }
                else
                {
                    r.Emit(solid, f, One);
                    r.Emit(solid, new Frame(f.O, -f.X, f.Y, -f.Z), One);
                }
                if (t == Tid.HeroLockedDoor)
                {
                    // Sealed by the skeleton key: a bone bar across both sides.
                    var bone = new Color32(226, 214, 180, 255);
                    for (int s = -1; s <= 1; s += 2)
                        solid.Box(new Frame(f.P(0, 3.2f * P, s * 2.4f * P), f.X, f.Y, f.Z), 13, 1.6f, 1, new Tex(TileAtlas.Noise), new Tex(TileAtlas.Noise), Mul(bone, .75f), bone, true);
                }
            }

            // Lintel and the wall above it.
            if (style == WallStyle.CutLow) return;
            for (int s = 0; s < 2; s++)
            {
                var w = s == 0 ? f : new Frame(f.O, -f.X, f.Y, -f.Z);
                solid.Rect(w, -8, 16, 16, 8, 8, new Tex(plain, 0, 8), G(.72f), One);
                int slice = S(Sheet.RaisedWall);
                if (region != TerrainRegion.Caves)
                {
                    float o = region == TerrainRegion.Halls ? 2.5f : 1;
                    solid.Rect(w, -8, 21, 16, 3, 8 + o, new Tex(slice, 0, 0), G(.8f), One);
                    solid.Rect(new Frame(w.P(-.5f, 21 * P, .5f), w.X, w.Z, -w.Y), 0, 0, 16, o, 0, new Tex(slice, 0, 2), G(.4f), G(.4f));
                }
                if (style == WallStyle.Vault) VaultBand(new Frame(w.P(-.5f, 0, .5f), w.X, w.Y, w.Z), plain, 1, 1);
            }
            solid.Rect(new Frame(f.P(-.5f, 1, -.5f), f.X, f.Z, -f.Y), 0, 0, 16, 16, 0, new Tex(plain, 0, 0), G(.38f), G(.38f));
            if (style == WallStyle.Full)
                solid.Rect(FloorFrame(x, y, wallH), 0, 0, 16, 16, 0, new Tex(S(Sheet.RaisedWall), 0, 0), One, One);
        }

        /// <summary>A leaf of crystal: clearest where the picture has its holes, and its lock a little denser than the rest.</summary>
        void Glass(Relief r, Frame f)
        {
            for (int i = 0; i < r.Verts.Length; i++)
            {
                var v = r.Verts[i];
                float z = v.P.z * 16;
                var tint = One;
                tint.a = (byte)(z < 1.2f ? 50 : z < 2 ? 105 : 140);
                blend.Vertex(f.P(v.P.x, v.P.y, v.P.z), f.D(v.N.x, v.N.y, v.N.z), v.U, v.Tv, v.Slice, TerrainMeshBuffer.Mul(tint, v.Shade), v.Emit);
            }
        }

        /// <summary>One side of a door leaf. Its frame origin is the middle of the threshold.</summary>
        Relief Leaf(int slice, int t, int h, float glow)
        {
            bool locked = t == Tid.LockedDoor || t == Tid.HeroLockedDoor || t == Tid.CrystalDoor;
            return Known(Key(7, slice, h, locked ? 1 : 0)) ?? Keep(Key(7, slice, h, locked ? 1 : 0), MakeLeaf(slice, t, h, locked, glow));
        }

        // ------------------------------------------------------------------------------------------------ boss gates

        /// <summary>The level exits set into walls: an open passage with steps, or the same passage behind bars.</summary>
        void Portal(Frame f, int t, int plain, float left, float right)
        {
            bool locked = t == Tid.LockedExit;
            if (region == TerrainRegion.Caves) Trim(f, plain);
            int slice = S(locked ? Sheet.LockedExit : Sheet.UnlockedExit);
            var open = a.Pixels(S(Sheet.UnlockedExit));
            (Known(Key(8, slice, wallPx)) ?? Keep(Key(8, slice, wallPx), MakePortal(slice, plain, locked))).Emit(solid, f, One, .8f, left, right);
            // The passage: black at the end, steps leading down into it.
            solid.Rect(f, 2, -6, 12, 20, -13, new Tex(TileAtlas.White), Black, Black);
            for (int k = 0; k < 4; k++)
            {
                float y = -1.5f * (k + 1), z = -1f - 3 * k;
                float lit = .85f - .2f * k;
                solid.Rect(new Frame(f.P(0, y * P, z * P), f.X, -f.Z, f.Y), 2, 0, 12, 3, 0, new Tex(S(Sheet.Floor), 2, 3 * k), G(lit), G(lit * .8f));
            }
        }

        /// <summary>Flat pictures between bulging rock get stone posts that cover the joints.</summary>
        void Trim(Frame f, int plain)
        {
            var post = G(.92f);
            for (int s = 0; s < 2; s++)
                solid.Box(f.At(s, 0, 0), 3, wallPx, 6, new Tex(plain, s * 5, 0), new Tex(plain), G(.6f), post);
        }

        /// <summary>In the low walls of the diorama an exit keeps its height, or nobody would recognise it.</summary>
        void PortalTower(int x, int y, int t)
        {
            int plain = S(WallTile(x, y, Tid.Wall));
            wallH = 1; wallPx = 16;
            for (int d = 0; d < 4; d++)
            {
                int n = g.T(x + DX[d], y + DY[d]);
                var f = FaceFrame(x, y, d);
                if (Tid.IsWall(n)) solid.Rect(f, 0, 8, 16, 8, 0, new Tex(plain, 0, 0), G(.7f), One);
                else if (Tid.IsDoor(n)) PlainRelief(plain).Emit(solid, f, One);
                else Portal(f, t, plain, 1, 1);
            }
            solid.Rect(FloorFrame(x, y, 1), 0, 0, 16, 16, 0, new Tex(S(Sheet.RaisedWall), 0, 0), One, One);
            solid.Rect(FloorFrame(x, y, 1.005f), 3, 3, 10, 10, 0, new Tex(TileAtlas.White), Black, Black);
            wallH = CutHeight; wallPx = 8;
        }

        // ------------------------------------------------------------------------------------------------ stairs

        /// <summary>The direction in which a stair should run: towards an adjoining wall if there is one, else as in the picture.</summary>
        int StairDir(int x, int y, bool exit)
        {
            int[] order = StairOrder;
            foreach (int d in order)
                if (g.Wall(x + DX[d], y + DY[d]) && !g.Wall(x - DX[d], y - DY[d])) return d;
            return exit ? 1 : 0;
        }

        static readonly int[] StairOrder = { 0, 3, 1, 2 };

        /// <summary>
        /// Stairs up. They rise along the north side of the cell and leave the middle free, because the hero arrives standing here.
        /// </summary>
        void StairsUp(int x, int y, int t)
        {
            if (region == TerrainRegion.Caves) { LadderUp(x, y); return; }
            int stone = S(Sheet.FlatWall);
            int back = StairDir(x, y, false);
            // Frame with +Z towards the viewer standing in the cell, the flight climbing to its left along the back edge.
            var f = new Frame(Centre(x, y) + Out[back] * .5f, -Right[back], Up, -Out[back]);
            // Worn stone of the region's walls, its treads only a little brighter than the floor.
            float wear = Mathf.Clamp(1.25f * Lum(a.Average(sheet, Sheet.Floor, 0, 0, 16, 16)) / Math.Max(1, Lum(a.Average(sheet, Sheet.FlatWall, 0, 0, 16, 16))), .5f, .7f);
            const float depth = 3f; // whoever arrives stands in the middle of the cell: nothing may be within 0.6 m of his eyes
            bool ramp = region == TerrainRegion.City;
            int steps = ramp ? 14 : 7;
            float run = 14f / steps, rise = 8f / steps; // and it stays well below them
            for (int k = 0; k < steps; k++)
            {
                float cx = 7f - run * (k + .5f), h = rise * (k + 1);
                var s = f.At(cx * P, 0, depth * .5f * P);
                // The brightest rows of the picture here are the face of a stone; the others would cut the tread up with dark joints.
                int v = 0, best = -1;
                for (int i = 0; i <= 13; i++)
                {
                    int lum = Lum(a.Average(sheet, Sheet.FlatWall, (int)(k * run), i, (int)Math.Ceiling(run), 3));
                    if (lum > best) { best = lum; v = i; }
                }
                solid.Box(s, run, h, depth, new Tex(stone, k * run, 16 - h), new Tex(stone), G(.35f), G(.65f), false, 0, false);
                solid.Rect(new Frame(s.P(0, h * P, 0), s.X, -s.Z, s.Y), -run * .5f, -depth * .5f, run, depth, 0, new Tex(stone, k * run, v), G(wear), G(wear));
                // Nosing: a slightly lighter edge that makes each step readable from the front.
                solid.Rect(s, -run * .5f, h - .6f, run, .6f, depth * .5f + .15f, new Tex(stone, k * run, v + 1), G(.8f), G(.8f));
            }
        }

        /// <summary>
        /// The ladder up. The hero arrives in front of it, so it is slender and stands as far out as the bulging rock lets it; without
        /// a wall to lean on it stands in a corner of the cell, on the south side if possible, as he arrives looking north.
        /// </summary>
        void LadderUp(int x, int y)
        {
            int d = StairDir(x, y, false);
            for (int k = 0; k < 4 && !g.Wall(x + DX[d], y + DY[d]); k++) d = StairOrder[k];
            const float half = 2.8f;
            Vector3 o, r;
            float away;
            if (g.Wall(x + DX[d], y + DY[d]))
            {
                o = Out[d]; r = Right[d];
                float rock = 0;
                foreach (float h in style == WallStyle.CutLow ? RockRowsCut : RockRowsFull)
                    for (int i = 1; i <= 2; i++)
                    {
                        var p = FaceFrame(x + DX[d], y + DY[d], (d + 2) % 4).P(RockColumns[i], h, 0);
                        rock = Math.Max(rock, -Vector3.Dot(Bulge(p.x, p.y, p.z, (d + 2) % 4), o));
                    }
                away = Mathf.Clamp(8 - rock * 16, 5.5f, 7.2f); // never within 0.6 m of his eyes
            }
            else
            {
                int c = 2;
                foreach (int k in LadderCorners)
                    if (!g.Wall(x + DX[k] + DX[(k + 1) % 4], y + DY[k] + DY[(k + 1) % 4])) { c = k; break; }
                o = (Out[c] + Out[(c + 1) % 4]) * .7071f; r = (Right[c] + Right[(c + 1) % 4]) * .7071f;
                away = 7.9f;
            }
            var f = new Frame(Centre(x, y) + o * (away * P), -r, Up, -o);
            bool cut = style == WallStyle.CutLow;
            Ladder(f, 0, cut ? 1.25f : 2.6f, half, cut ? 1.1f : .8f, cut ? .9f : .5f);
        }

        // Corner k lies between sides k and k + 1.
        static readonly int[] LadderCorners = { 2, 1, 3, 0 };

        /// <summary>Stairs down: a stone framed shaft with steps leading into the dark.</summary>
        void StairsDown(int x, int y, Tex rimTex, bool ladder)
        {
            int down = StairDir(x, y, true);
            int stone = S(Sheet.FlatWall);
            var rim = a.Average(sheet, Sheet.Exit, 0, 0, 16, 1);
            if (region != TerrainRegion.Caves) rim = Mul(a.Average(sheet, Sheet.FlatWall, 0, 0, 16, 16), .9f);
            int floor = S(Sheet.WithAlts(Sheet.Floor, g.Variance(x, y)));
            var ff = FloorFrame(x, y);
            // Rim on all sides, slightly raised.
            for (int d = 0; d < 4; d++)
            {
                var c = new Frame(Centre(x, y) + Out[d] * .5f, Right[d], Up, Out[d]);
                bool longSide = (d & 1) == 0;
                float w = longSide ? 16 : 13;
                solid.Box(c.At(0, 0, -.75f * P), w, 1, 1.5f, new Tex(TileAtlas.Noise), new Tex(TileAtlas.Noise), Mul(rim, .7f), rim);
                // Shaft walls.
                var s = new Frame(Centre(x, y) + Out[d] * (6.5f * P), -Right[d], Up, -Out[d]);
                solid.Rect(s, -6.5f, -16, 13, 16.5f, 0, new Tex(stone, 1, 0), G(.18f), G(.8f));
                solid.Rect(s, -6.5f, -34, 13, 18, 0, new Tex(stone, 1, 0), G(0), G(.18f));
            }
            solid.Rect(FloorFrame(x, y, -34 * P), 1.5f, 1.5f, 13, 13, 0, new Tex(TileAtlas.White), Black, Black);
            if (ladder)
            {
                Ladder(new Frame(Centre(x, y, -2f) + Out[down] * (5.6f * P), -Right[down], Up, -Out[down]), -2f, .45f, 4.2f, 1.6f, 1.3f);
                return;
            }
            var t = new Frame(Centre(x, y) - Out[down] * (6.5f * P), -Right[down], Up, -Out[down]);
            int steps = region == TerrainRegion.City ? 8 : 5;
            float run = 13f / steps, drop = 22f / steps;
            var tread = new Color32((byte)Math.Min(255, rim.r + 30), (byte)Math.Min(255, rim.g + 28), (byte)Math.Min(255, rim.b + 26), 255);
            for (int k = 0; k < steps; k++)
            {
                // Steps run away from the side one enters from.
                float top = -1.5f - drop * k, lit = Math.Max(.05f, 1f - k * (1f / steps) * 1.05f);
                var s = t.At(0, (top - 14) * P, -(k + .5f) * run * P);
                solid.Box(s, 13, 14, run, new Tex(stone, 0, 3), new Tex(TileAtlas.Noise, 0, k * 3), Mul(tread, lit * .1f), Mul(tread, lit * .55f), false, 0, false);
                solid.Rect(new Frame(s.P(0, 14 * P, 0), s.X, -s.Z, s.Y), -6.5f, -run * .5f, 13, run, 0, new Tex(TileAtlas.Noise, 0, k * 3), Mul(tread, lit), Mul(tread, lit));
            }
        }

        /// <summary>A ladder from one height to another. half: from its middle to a rail; rail and rung: their thickness; in pixels.</summary>
        void Ladder(Frame f, float from, float to, float half, float rail, float rung)
        {
            var wood = a.Average(sheet, Sheet.Entrance, 5, 0, 6, 16);
            wood = new Color32((byte)Math.Min(255, wood.r + 34), (byte)Math.Min(255, wood.g + 26), (byte)Math.Min(255, wood.b + 20), 255);
            float h = (to - from) * 16;
            var n = new Tex(TileAtlas.Noise);
            Color32 lo = from < 0 ? Mul(wood, .05f) : Mul(wood, .8f), hi = from < 0 ? wood : style == WallStyle.CutLow ? wood : Mul(wood, .25f);
            for (int s = -1; s <= 1; s += 2)
                solid.Box(f.At(s * half * P, 0, 0), rail, h, rail, n, n, lo, hi);
            for (float r = 2; r < h - 1; r += 3.4f)
            {
                float k = r / h;
                var c = new Color32((byte)(lo.r + (hi.r - lo.r) * k), (byte)(lo.g + (hi.g - lo.g) * k), (byte)(lo.b + (hi.b - lo.b) * k), 255);
                solid.Box(f.At(0, r * P, .2f * P), half * 2 - 1.4f, rung, rung, n, n, Mul(c, .8f), c, true);
            }
        }

        Relief MakeShore(int slice, int mask)
        {
            var pic = new Relief.Picture(16, 16) { HoleZ = -5 };
            var px = a.Pixels(slice);
            for (int i = 0; i < 256; i++)
            {
                var c = px[i];
                if (c.a < 70) continue;
                pic.Px[i] = c; pic.Slice[i] = slice; pic.Tx[i] = (byte)(i % 16); pic.Ty[i] = (byte)(i / 16);
                pic.Z[i] = c.a > 200 ? 0 : -1.75f;
            }
            for (int d = 0; d < 4; d++) pic.Edge[d] = (mask & (1 << d)) != 0 ? 0 : Relief.Hole;
            return Relief.Build(pic, 0, 0, .6f);
        }

        Relief MakeLeaf(int slice, int t, int h, bool locked, float glow)
        {
            var pic = new Relief.Picture(12, h);
            pic.Blit(a, slice, 0, 0, 2, 16 - h, 12, h);
            var closed = a.Pixels(S(Sheet.FlatDoor));
            for (int i = 0; i < pic.Z.Length; i++)
            {
                var c = pic.Px[i];
                int lum = Lum(c), tx = pic.Tx[i], ty = pic.Ty[i];
                pic.E[i] = glow * (lum > 150 ? 1.4f : 1f);
                // The lock is the part of the locked picture that the plain door does not have, minus its keyhole.
                bool body = locked && tx >= 4 && tx <= 11 && ty >= 3 && ty <= 13 && (t == Tid.CrystalDoor ? lum > 140 : Diff(c, closed[ty * 16 + tx]) > 45);
                pic.Z[i] = body ? 2.75f : tx <= 2 || tx >= 13 ? 1.5f : lum < 30 ? .9f : 1.5f;
            }
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            return Relief.Build(pic, -6, 0);
        }

        Relief MakePortal(int slice, int plain, bool locked)
        {
            var pic = WallPicture(slice, plain);
            pic.HoleZ = -13;
            for (int i = 0; i < pic.Z.Length; i++)
            {
                if (pic.Slice[i] != slice) continue;
                int tx = pic.Tx[i], ty = pic.Ty[i];
                bool inside = tx >= 2 && tx <= 13 && ty >= 2;
                if (!inside) { pic.Z[i] = 1; continue; }
                if (!locked) { pic.Z[i] = Relief.Hole; continue; }
                int lum = Lum(pic.Px[i]);
                bool plate = tx >= 5 && tx <= 10 && ty >= 5 && ty <= 11;
                pic.Z[i] = plate ? (lum < 60 ? -1.5f : 0f) : lum > 70 ? -2f : Relief.Hole;
            }
            return Relief.Build(pic, 0, 0, .6f);
        }
    }
}
