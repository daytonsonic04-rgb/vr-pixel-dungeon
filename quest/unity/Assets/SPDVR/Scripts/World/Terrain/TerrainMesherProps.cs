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
    // Everything that stands on the floor.
    public sealed partial class TerrainMesher
    {
        void Prop(int x, int y, int t)
        {
            switch (t)
            {
                case Tid.Grass: Tufts(x, y); break;
                case Tid.HighGrass: TallGrass(x, y); break;
                case Tid.FurrowedGrass: TrampledGrass(x, y); break;
                case Tid.Entrance: case Tid.EntranceSp: if (!FloorReplaced(x, y)) StairsUp(x, y, t); break;
                case Tid.Exit: if (!FloorReplaced(x, y)) StairsDown(x, y, default(Tex), region == TerrainRegion.Caves); break;
                case Tid.Well: case Tid.EmptyWell: Well(x, y, t == Tid.Well); break;
                case Tid.Pedestal: Pedestal(x, y); break;
                case Tid.Barricade: Barricade(x, y); break;
                case Tid.Statue: case Tid.StatueSp: Statue(x, y, t); break;
                case Tid.Alchemy: AlchemyPot(x, y); break;
                case Tid.RegionDeco: case Tid.RegionDecoAlt: RegionDeco(x, y, t); break;
                case Tid.MineCrystal: Crystals(x, y); break;
                case Tid.MineBoulder: Boulder(x, y); break;
            }
            TerrainTrap trap;
            if (g.Trap(y * g.W + x, out trap)) Trap(x, y, trap);
        }

        // ------------------------------------------------------------------------------------------------ traps

        /// <summary>A trap plate: its coloured parts stand out of a dark setting and glow faintly while it is armed.</summary>
        void Trap(int x, int y, TerrainTrap trap)
        {
            int slice = a.Slice(Features, (trap.Active ? trap.Color : 8) + trap.Shape * 16);
            bool active = trap.Active;
            (Known(Key(9, slice)) ?? Keep(Key(9, slice), MakeTrap(slice, active))).Emit(solid, FloorFrame(x, y), One);
        }

        // ------------------------------------------------------------------------------------------------ plants

        /// <summary>An upright double sided card. Texture rows v0 to v1 of a slice; wind acts with the height above the floor.</summary>
        void Card(Vector3 foot, float degrees, float lean, float w, float h, float y0, int slice, float u, float v0, float v1, Color32 bottom, Color32 top, float sway)
        {
            var f = Frame.Upright(foot, degrees).Tilt(lean, 0);
            float x = w * .5f * P, a0 = y0 * P, a1 = (y0 + h) * P;
            // Lit like the ground they grow from: a sideways normal would flicker as one walks past.
            Vector3 n = Up;
            cutout.Vertex(f.P(-x, a0, 0), n, u * P, v1 * P, slice, bottom, 0, sway * a0);
            cutout.Vertex(f.P(-x, a1, 0), n, u * P, v0 * P, slice, top, 0, sway * a1);
            cutout.Vertex(f.P(x, a1, 0), n, (u + w) * P, v0 * P, slice, top, 0, sway * a1);
            cutout.Vertex(f.P(x, a0, 0), n, (u + w) * P, v1 * P, slice, bottom, 0, sway * a0);
        }

        void Tufts(int x, int y)
        {
            int n = 2 + H(x, y, 5, 3);
            for (int k = 0; k < n; k++)
            {
                bool alt = H(x, y, 9 + k, 2) == 0;
                int over = S(alt ? Sheet.HighGrassOverAlt : Sheet.HighGrassOver);
                float h = 4 + H(x, y, 20 + k, 3);
                var at = Centre(x, y) + new Vector3(Hash.S(x, y, 30 + k) * .34f, 0, Hash.S(x, y, 40 + k) * .34f);
                float turn = H(x, y, 50 + k, 180);
                Card(at, turn, 0, 8, h, 0, over, H(x, y, 60 + k, 2) * 8, 9, 16, G(.62f), G(.95f), .06f);
                Card(at, turn + 80, 0, 8, h, 0, over, H(x, y, 70 + k, 2) * 8, 9, 16, G(.62f), G(.95f), .06f);
            }
        }

        void TallGrass(int x, int y)
        {
            for (int k = 0; k < 6; k++)
            {
                bool alt = ((k + H(x, y, 11, 2)) & 1) == 0;
                int low = a.Slice(Features, 128 + 16 * region + (alt ? 1 : 0)), top = S(alt ? Sheet.HighGrassOverAlt : Sheet.HighGrassOver);
                float turn = k < 3 ? Hash.S(x, y, 80 + k) * 14 : 90 + Hash.S(x, y, 80 + k) * 14;
                float off = (k % 3 - 1) * .32f + Hash.S(x, y, 90 + k) * .06f;
                var at = Centre(x, y) + (k < 3 ? new Vector3(0, 0, off) : new Vector3(off, 0, 0));
                float lean = Hash.S(x, y, 100 + k) * 5, u = H(x, y, 110 + k, 4) * 4;
                float shade = .82f + .16f * Hash.F(x, y, 120 + k);
                // Shorter in the diorama, where it would hide whoever stands behind it.
                float h = style == WallStyle.CutLow ? 8 : 14, h2 = style == WallStyle.CutLow ? 5 : 7;
                Card(at, turn, lean, 16, h, 0, low, u, 2, 16, G(.45f * shade), G(.9f * shade), .11f);
                Card(at, turn, lean, 16, h2, h, top, u, 9, 16, G(.9f * shade), G(shade), .11f);
            }
        }

        /// <summary>Grass someone walked through: grey, short and pressed outwards.</summary>
        void TrampledGrass(int x, int y)
        {
            for (int k = 0; k < 7; k++)
            {
                bool alt = (k & 1) == 0, inner = k >= 5;
                int low = a.Slice(Features, 130 + 16 * region + (alt ? 1 : 0));
                float turn = k * 72 + (inner ? 60 * k : 0) + Hash.S(x, y, 130 + k) * 20, r = inner ? .07f : .26f + .08f * Hash.F(x, y, 140 + k), an = turn * Mathf.PI / 180f;
                // Upright() faces (sin, 0, -cos): step out that way and lean the same way.
                var at = Centre(x, y) + new Vector3((float)Math.Sin(an), 0, -(float)Math.Cos(an)) * r;
                Card(at, turn, 28 + H(x, y, 150 + k, 20), 12, 9, 0, low, H(x, y, 160 + k, 4) * 4, 7, 16, G(.5f), G(.88f), .05f);
            }
        }

        // ------------------------------------------------------------------------------------------------ furniture

        /// <summary>Statues are the region's sprite rounded into a figure, standing on a plinth.</summary>
        void Statue(int x, int y, int t)
        {
            if (PropOverlay(x, y)) return;
            int low = a.Slice(Features, 136 + 16 * region), top = S(Sheet.StatueOver);
            SpriteFigure(10, low, top, 5).Emit(solid, Frame.Upright(Centre(x, y), 0), G(.86f), .8f);
        }

        Relief SpriteFigure(int kind, int low, int top, float depth)
        {
            return Known(Key(kind, low, top)) ?? Keep(Key(kind, low, top), MakeFigure(low, top, depth));
        }

        /// <summary>A round object taken from a sprite: the outline of each pixel row becomes a ring textured with that row.</summary>
        float Turned(int low, int top, Frame f, int sides, int skipTopRows, float scale, Color32 tint, out float topRadius)
        {
            // Collect rows from the bottom up.
            int n = 0;
            for (int r = 31; r >= 0; r--)
            {
                int slice = r < 16 ? top : low;
                if (slice < 0) continue;
                var px = a.Pixels(slice);
                int l = 16, rr = -1;
                for (int c = 0; c < 16; c++) if (px[(r & 15) * 16 + c].a >= 128) { l = Math.Min(l, c); rr = c; }
                if (rr < 0) { if (n > 0) break; continue; }
                rowSlice[n] = slice; rowV[n] = r & 15; rowW[n] = (rr - l + 1) * .5f; n++;
            }
            // The lowest rows curve inwards only because the sprites are drawn from slightly above.
            float widest = 0;
            for (int i = Math.Min(n - 1, n / 3); i >= 0; i--) { widest = Math.Max(widest, rowW[i]); rowW[i] = Math.Max(rowW[i], widest * .93f); }
            n = Math.Max(1, n - skipTopRows);
            float y = 0;
            for (int i = 0; i < n;)
            {
                int j = i + 1;
                while (j < n && rowSlice[j] == rowSlice[i] && Math.Abs(rowW[j] - rowW[i]) < .6f) j++;
                float w0 = rowW[i] * scale, w1 = rowW[Math.Min(j, n - 1)] * scale;
                if (Math.Abs(w1 - w0) > 2.5f) w1 = w0;
                solid.Ring(f, sides, w0, y, w1, y + (j - i), new Tex(rowSlice[i], 0, rowV[j - 1]), j - i, Mul(tint, i == 0 ? .75f : 1f), tint);
                y += j - i;
                i = j;
            }
            topRadius = rowW[n - 1] * scale;
            return y;
        }

        readonly int[] rowSlice = new int[32], rowV = new int[32];
        readonly float[] rowW = new float[32];

        void Pedestal(int x, int y)
        {
            int slice = S(Sheet.Pedestal);
            if (PropOverlay(x, y)) return;
            var f = Frame.Upright(Centre(x, y), 0);
            // Top picture rows 0..11, front rows 12..15.
            solid.Box(f, 15, 1.5f, 15, new Tex(slice, 0, 14.5f), new Tex(slice, 0, 0), G(.6f), G(.85f));
            solid.Box(f.At(0, 1.5f * P, 0), 13, 2.5f, 13, new Tex(slice, 1.5f, 12), new Tex(slice, 0, 0), G(.75f), One, false, 0, false);
            solid.Rect(new Frame(f.P(0, 4 * P, 0), f.X, -f.Z, f.Y), -6.5f, -6.5f, 13, 13, 0, new Tex(slice, 1.5f, 0), One, One);
            Unstretch(13, slice);
        }

        /// <summary>The last quad is 13 px deep but its picture only has 11.5 rows of top; squeeze the coordinates to fit.</summary>
        void Unstretch(float size, int slice)
        {
            int n = solid.Count;
            ushort top = TerrainVertex.Half(.02f), bottom = TerrainVertex.Half(11.6f * P);
            solid.Vertices[n - 4].V = bottom; solid.Vertices[n - 3].V = top; solid.Vertices[n - 2].V = top; solid.Vertices[n - 1].V = bottom;
        }

        void Well(int x, int y, bool full)
        {
            var stone = a.Average(sheet, full ? Sheet.Well : Sheet.EmptyWell, 1, 1, 13, 2);
            int brick = S(Sheet.FlatWall);
            var f = Frame.Upright(Centre(x, y), 0);
            var n = new Tex(TileAtlas.Noise);
            // An octagonal parapet: outside, top, inside.
            const float ro = 7.4f, ri = 5.2f, h = 6;
            solid.Ring(f, 8, ro, 0, ro - .3f, h - 1.5f, new Tex(brick, 0, 4), h - 1.5f, G(.55f), G(.85f));
            solid.Ring(f, 8, ro + .3f, h - 1.5f, ro + .3f, h, n, 1.5f, Mul(stone, .8f), stone);
            solid.Ring(f, 8, ro + .3f, h, ri, h, n, 3, stone, Mul(stone, .92f));
            // Inside faces look inwards: swap the winding by going around the other way.
            for (int k = 0; k < 8; k++)
            {
                double a0 = Math.PI * 2 * (k - .5) / 8, a1 = Math.PI * 2 * (k + .5) / 8;
                Vector3 p0 = f.P((float)Math.Sin(a0) * ri * P, 0, (float)Math.Cos(a0) * ri * P), p1 = f.P((float)Math.Sin(a1) * ri * P, 0, (float)Math.Cos(a1) * ri * P);
                var top = Up * (h * P);
                var low = Up * (.4f * P);
                solid.Quad(p1 + low, p1 + top, p0 + top, p0 + low, brick, 2, 0, 6, h, full ? G(.4f) : Black, G(.75f));
            }
            if (full) WaterDisc(f, ri, 3.2f);
            else solid.Disc(f, 8, ri, .4f, new Tex(TileAtlas.White), Black);
        }

        void WaterDisc(Frame f, float r, float h)
        {
            int from = water.Count;
            water.Disc(f, 8, r, h, new Tex(0), One);
            for (int i = from; i < water.Count; i++)
            {
                // Disc coordinates are per 16 px tile; water covers 32.
                var p = water.Vertices[i].Position;
                water.Vertices[i].U = TerrainVertex.Half((p.x - f.O.x) * .5f + .5f);
                water.Vertices[i].V = TerrainVertex.Half((p.z - f.O.z) * -.5f + .5f);
            }
        }

        void AlchemyPot(int x, int y)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            int low = a.Slice(Features, 135 + 16 * region);
            var clay = a.Average(sheet, Sheet.FlatAlchemy, 3, 11, 10, 3);
            var rim = a.Average(sheet, Sheet.AlchemyOver, 0, 12, 16, 4);
            var lip = new Color32((byte)Math.Min(255, rim.r + 40), (byte)Math.Min(255, rim.g + 40), (byte)Math.Min(255, rim.b + 40), 255);
            var n = new Tex(TileAtlas.Noise);
            Color32 dark = Mul(clay, .6f), light = new Color32((byte)Math.Min(255, clay.r + 45), (byte)Math.Min(255, clay.g + 40), (byte)Math.Min(255, clay.b + 35), 255);
            for (int k = 0; k < 3; k++)
            {
                double an = Math.PI * 2 * k / 3;
                solid.Box(f.At((float)Math.Sin(an) * 4 * P, 0, (float)Math.Cos(an) * 4 * P), 2, 3, 2, n, n, G(.25f), G(.4f), false, 0, false);
            }
            // Coals under it.
            solid.Disc(f, 8, 5, .3f, new Tex(S(Sheet.Embers)), One, .5f);
            solid.Ring(f, 12, 3.5f, 1.8f, 6, 4, n, 3, dark, Mul(clay, .85f));
            solid.Ring(f, 12, 6, 4, 6.8f, 7, n, 3, Mul(clay, .85f), clay);
            solid.Ring(f, 12, 6.8f, 7, 5.8f, 10, n, 3, clay, light);
            solid.Ring(f, 12, 5.8f, 10, 6.8f, 11, n, 1, Mul(lip, .7f), lip);
            solid.Ring(f, 12, 6.8f, 11, 6.8f, 12, n, 1, lip, lip);
            solid.Ring(f, 12, 6.8f, 12, 5.4f, 12, n, 2, lip, Mul(lip, .85f));
            for (int k = 0; k < 12; k++)
            {
                double a0 = Math.PI * 2 * (k - .5) / 12, a1 = Math.PI * 2 * (k + .5) / 12;
                Vector3 p0 = f.P((float)Math.Sin(a0) * 5.4f * P, 0, (float)Math.Cos(a0) * 5.4f * P), p1 = f.P((float)Math.Sin(a1) * 5.4f * P, 0, (float)Math.Cos(a1) * 5.4f * P);
                solid.Quad(p1 + Up * (9 * P), p1 + Up * (12 * P), p0 + Up * (12 * P), p0 + Up * (9 * P), TileAtlas.Noise, 0, 0, 3, 3, dark, clay);
            }
            WaterDisc(f, 5.5f, 10);
        }

        void Barricade(int x, int y)
        {
            int dark = Opaque(a.Slice(Features, 134 + 16 * region)), light = Opaque(S(Sheet.BarricadeOver));
            var f = Frame.Upright(Centre(x, y), DoorAcross(x, y) ? 0 : 90);
            var end = new Tex(light, 2, 10);
            Color32 lo = G(.72f), hi = One;
            // Posts, boards nailed across both sides and one brace over everything.
            for (int k = 0; k < 4; k++)
            {
                float h = 15 + H(x, y, 200 + k, 5);
                solid.Box(f.At((-6 + 4 * k) * P, -.5f * P, 0).Tilt(Hash.S(x, y, 220 + k) * 4, Hash.S(x, y, 230 + k) * 3), 3, h, 2, new Tex(light, k * 4, 9), end, lo, hi);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < 3; k++)
                    solid.Box(f.At(0, (1.5f + 4.6f * k) * P, side * 1.9f * P).Tilt(0, Hash.S(x, y, 240 + k + 5 * side) * 6), 15.6f, 3, 1.6f,
                        new Tex(k == 0 ? dark : light, 0, k == 0 ? 2 : 13), end, lo, hi, true);
                solid.Box(f.At(side * -.5f * P, 6.2f * P, side * 3.2f * P).Tilt(0, side * 40), 15, 2.4f, 1.4f, new Tex(light, 0, 9), end, G(.85f), hi, true);
            }
        }

        // ------------------------------------------------------------------------------------------------ region decorations

        void RegionDeco(int x, int y, int t)
        {
            if (PropOverlay(x, y)) return;
            switch (region)
            {
                case TerrainRegion.Sewers: Barrel(x, y); break;
                case TerrainRegion.Prison: Cage(x, y, t == Tid.RegionDecoAlt); break;
                case TerrainRegion.Caves: Gantry(x, y); break;
                case TerrainRegion.City: Brazier(x, y); break;
                default: Rubble(x, y); break;
            }
        }

        void Barrel(int x, int y)
        {
            var f = Frame.Upright(Centre(x, y), H(x, y, 300, 45));
            float r;
            float h = Turned(a.Slice(Features, 137), S(Sheet.RegionDecoOver), f, 12, 3, 1f, One, out r);
            var lid = a.Average(sheet, Sheet.FlatRegionDeco, 5, 1, 6, 3);
            solid.Disc(f, 12, r + .3f, h - .1f, new Tex(S(Sheet.FloorSp), 0, 0), G(.9f));
            var iron = Mul(lid, .55f);
            solid.Ring(f, 12, r + .3f, h - 1.2f, r + .3f, h, new Tex(TileAtlas.Noise), 1, iron, Mul(iron, 1.4f));
            solid.Ring(f, 12, r + .3f, h, r - 1, h, new Tex(TileAtlas.Noise), 1, Mul(iron, 1.4f), Mul(iron, 1.2f));
        }

        void Brazier(int x, int y)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            var pale = a.Average(sheet, Sheet.FlatRegionDeco, 4, 2, 8, 3);
            float r;
            float h = Turned(a.Slice(Features, 137 + 16 * region), S(Sheet.RegionDecoOver), f, 8, 5, 1f, One, out r);
            solid.Disc(f, 8, r - .9f, h, new Tex(TileAtlas.Noise), Mul(new Color32(120, 255, 170, 255), .8f), .45f);
            solid.Ring(f, 8, r + .6f, h - 1, r + .6f, h + .5f, new Tex(TileAtlas.Noise), 1.5f, Mul(pale, .85f), pale);
            solid.Ring(f, 8, r + .6f, h + .5f, r - 1.6f, h - .2f, new Tex(TileAtlas.Noise), 2, pale, Mul(pale, .8f));
        }

        void Cage(int x, int y, bool hanging)
        {
            var iron = new Color32(150, 146, 150, 255);
            var n = new Tex(TileAtlas.Noise);
            float lift = hanging ? -.25f : 0;
            var f = Frame.Upright(Centre(x, y, lift), hanging ? H(x, y, 310, 40) - 20 : 0);
            Color32 lo = Mul(iron, .55f), hi = iron;
            const float r = 5.6f, h = 15;
            // Base plate and hoops.
            solid.Ring(f, 12, r + .8f, 0, r + .8f, 1.4f, n, 1.4f, lo, hi);
            solid.Disc(f, 12, r + .8f, 1.4f, n, Mul(iron, .7f));
            if (hanging)
                solid.Disc(new Frame(f.O, f.X, -f.Y, -f.Z), 12, r + .8f, 0, n, Mul(iron, .35f));
            for (int k = 0; k < 2; k++)
            {
                float y0 = k == 0 ? 8 : h - 1;
                solid.Ring(f, 12, r + .5f, y0, r + .5f, y0 + 1.2f, n, 1.2f, lo, hi);
                solid.Ring(f, 12, r + .5f, y0 + 1.2f, r - .6f, y0 + 1.2f, n, 1, hi, hi);
            }
            for (int k = 0; k < 12; k++)
            {
                double an = Math.PI * 2 * k / 12;
                var bar = new Frame(f.P((float)Math.Sin(an) * r * P, 1.4f * P, (float)Math.Cos(an) * r * P), f.X, f.Y, f.Z);
                solid.Box(bar, 1, h - 2, 1, n, n, lo, hi, false, 0, false);
            }
            // Domed top.
            for (int k = 0; k < 6; k++)
            {
                var s = Frame.Upright(f.P(0, h * P, 0), k * 60);
                Vector3 p0 = s.P(0, 0, r * P), p1 = s.P(0, 2.6f * P, r * .62f * P), p2 = s.P(0, 3.6f * P, 0), wd = s.X * (.6f * P);
                solid.Quad(p0 - wd, p1 - wd, p1 + wd, p0 + wd, TileAtlas.Noise, 0, 0, 1, 4, hi, hi);
                solid.Quad(p1 - wd, p2 - wd, p2 + wd, p1 + wd, TileAtlas.Noise, 0, 0, 1, 4, hi, hi);
            }
            if (!hanging) { solid.Box(f.At(0, (h + 3.2f) * P, 0), 1.6f, 2, 1.6f, n, n, lo, hi); return; }
            // Chain up into the dark.
            float top = style == WallStyle.Vault ? VaultHeight * 16 : style == WallStyle.Full ? 40 : 30;
            for (float c = h + 3.4f; c < top; c += 2.6f)
            {
                float fade = 1f - .85f * (c - h) / (top - h);
                bool odd = ((int)(c / 2.6f) & 1) == 0;
                solid.Box(f.At(0, c * P, 0), odd ? 2 : .8f, 3, odd ? .8f : 2, n, n, Mul(iron, fade), Mul(iron, fade), false, 0, false);
            }
        }

        /// <summary>Riveted scaffolding that joins up with its neighbours, with mine cart rails along the top.</summary>
        void Gantry(int x, int y)
        {
            int plate = S(Sheet.RegionDecoOver), metal = S(Sheet.FloorSp);
            float h = style == WallStyle.CutLow ? 14 : 21;
            var f = Frame.Upright(Centre(x, y), 0);
            var tint = G(.95f);
            var steel = new Color32(168, 166, 172, 255);
            bool[] open = gantryOpen;
            for (int d = 0; d < 4; d++) open[d] = !GantryJoins(g.T(x + DX[d], y + DY[d]));
            // Deck.
            solid.Rect(FloorFrame(x, y, h * P), 0, 0, 16, 16, 0, new Tex(plate), One, One);
            solid.Rect(new Frame(new Vector3(x, (h - 2.5f) * P, -y), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, -1, 0)), 0, 0, 16, 16, 0, new Tex(metal), G(.35f), G(.35f));
            var n = new Tex(TileAtlas.Noise);
            for (int d = 0; d < 4; d++)
            {
                if (!open[d]) continue;
                var s = new Frame(Centre(x, y) + Out[d] * .5f, Right[d], Up, Out[d]);
                solid.Rect(s, -8, h - 2.5f, 16, 2.5f, 0, new Tex(metal, 0, 0), G(.7f), G(1f));
                if (Tid.IsDoor(g.T(x + DX[d], y + DY[d]))) continue;
                // Cross braces, a little inside.
                float len = (float)Math.Sqrt(13 * 13 + (h - 4) * (h - 4)), ang = (float)(Math.Atan2(h - 4, 13) * 180 / Math.PI);
                for (int k = 0; k < 2; k++)
                {
                    var b = s.At(0, (h - 2.5f) * .5f * P, (-1.4f - .9f * k) * P).Tilt(0, k == 0 ? ang : -ang).At(0, -.8f * P, 0);
                    solid.Box(b, len, 1.7f, .9f, n, n, Mul(steel, .52f), Mul(steel, .66f), true);
                }
            }
            for (int k = 0; k < 4; k++)
            {
                // Posts stand at the corners of the whole structure.
                int d0 = k, d1 = (k + 1) & 3;
                if (!open[d0] && !open[d1]) continue;
                Vector3 at = Centre(x, y) + (Out[d0] + Out[d1]) * (6.9f * P);
                solid.Box(Frame.Upright(at, 0), 2.2f, h - 2.5f, 2.2f, n, n, Mul(steel, .42f), Mul(steel, .7f), false, 0, false);
            }
            // Rails follow the longer direction.
            bool ew = (open[1] ? 0 : 1) + (open[3] ? 0 : 1) >= (open[0] ? 0 : 1) + (open[2] ? 0 : 1);
            var rf = ew ? f : Frame.Upright(Centre(x, y), 90);
            for (int k = 0; k < 4; k++)
                solid.Box(rf.At((-6 + 4 * k) * P, h * P, 0), 1.6f, .6f, 11, new Tex(S(Sheet.FloorSp)), new Tex(TileAtlas.Noise), new Color32(60, 44, 34, 255), new Color32(92, 68, 50, 255));
            for (int s = -1; s <= 1; s += 2)
                solid.Box(rf.At(0, (h + .6f) * P, s * 3.6f * P), 16, 1.2f, 1, n, n, Mul(steel, .7f), steel);
        }

        readonly bool[] gantryOpen = new bool[4];

        static bool GantryJoins(int t) { return t == Tid.RegionDeco || t == Tid.RegionDecoAlt || t != Tid.Unknown && Tid.IsWall(t); }

        /// <summary>A broken slab with a sunken dark face, and what fell off it.</summary>
        void Rubble(int x, int y)
        {
            int low = a.Slice(Features, 137 + 16 * region), top = S(Sheet.RegionDecoOver), stone = S(Sheet.FlatWall);
            float turn = Hash.S(x, y, 400) * 28;
            (Known(Key(11, low, top)) ?? Keep(Key(11, low, top), MakeRubble(low, top))).Emit(solid, Frame.Upright(Centre(x, y), turn).Tilt(-6, 0), One, .7f);
            for (int k = 0; k < 5; k++)
            {
                float s = 1.3f + 1.5f * Hash.F(x, y, 410 + k);
                double an = Hash.F(x, y, 420 + k) * Math.PI * 2;
                float r = 5f + Hash.F(x, y, 430 + k) * 2f;
                solid.Box(Frame.Upright(Centre(x, y) + new Vector3((float)Math.Sin(an) * r * P, -.3f * P, (float)Math.Cos(an) * r * P), H(x, y, 435 + k, 90))
                    .Tilt(20 * Hash.S(x, y, 440 + k), 20 * Hash.S(x, y, 450 + k)), s * 1.4f, s, s, new Tex(stone, k * 3, k), new Tex(stone, k, 2), G(.6f), G(.85f));
            }
        }

        // ------------------------------------------------------------------------------------------------ mines

        static readonly Color32[] CrystalTint = { new Color32(96, 168, 255, 255), new Color32(74, 226, 66, 255), new Color32(255, 128, 32, 255) };
        static readonly Color32[] CrystalTip = { new Color32(206, 232, 255, 255), new Color32(186, 255, 130, 255), new Color32(255, 214, 120, 255) };

        void Crystals(int x, int y)
        {
            // DungeonTileSheet: under 16.7 and 33.3 red, 50 and 66.7 green, else blue.
            int v = g.Variance(x, y), c = v < 33.3f ? 2 : v < 66.7f ? 1 : 0;
            int n = 5 + H(x, y, 500, 3);
            for (int k = 0; k < n; k++)
            {
                float around = 360f * k / (n - 1) + Hash.S(x, y, 510 + k) * 22;
                bool main = k == 0;
                float lean = main ? 4 : 18 + 16 * Hash.F(x, y, 520 + k), dist = main ? 0 : 3.4f + 1.6f * Hash.F(x, y, 530 + k);
                float r = main ? 3.4f : 1.5f + 1.3f * Hash.F(x, y, 540 + k), h = main ? 16 + H(x, y, 550, 4) : 6 + 7 * Hash.F(x, y, 560 + k);
                double an = around * Math.PI / 180;
                // Upright() faces (sin, 0, -cos); leaning about X tips towards the facing side.
                var f = Frame.Upright(Centre(x, y) + new Vector3((float)Math.Sin(an), 0, -(float)Math.Cos(an)) * (dist * P), around).Tilt(lean, 0);
                Color32 body = CrystalTint[c], tip = CrystalTip[c];
                float shade = .8f + .2f * Hash.F(x, y, 570 + k);
                solid.Ring(f, 6, r * .8f, -1, r, h * .72f, new Tex(TileAtlas.Noise, k), h * .72f, Mul(body, .45f * shade), Mul(body, shade), .3f);
                solid.Ring(f, 6, r, h * .72f, 0, h, new Tex(TileAtlas.Noise, k), 4, Mul(body, shade), tip, .45f);
            }
        }

        void Boulder(int x, int y)
        {
            int rock = S(Sheet.FlatWall);
            Rock(Centre(x, y), 7.2f, 12.5f, H(x, y, 600, 9999), rock, .95f);
            for (int k = 0; k < 3; k++)
            {
                double an = Hash.F(x, y, 610 + k) * Math.PI * 2;
                Rock(Centre(x, y) + new Vector3((float)Math.Sin(an), 0, (float)Math.Cos(an)) * (6.6f * P), 1.6f + 1.2f * Hash.F(x, y, 620 + k), 2.4f, H(x, y, 630 + k, 9999), rock, .85f);
            }
        }

        readonly Vector3[] rockPts = new Vector3[5 * 9];

        /// <summary>A lumpy faceted stone resting on the ground.</summary>
        void Rock(Vector3 at, float r, float h, int seed, int slice, float tint)
        {
            const int seg = 8, rings = 4;
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float t = j / (float)rings;
                    float rr = r * (float)Math.Sqrt(Math.Max(0, 1 - t * t)) * (1f + .16f * Hash.S(i % seg, j, seed));
                    double an = Math.PI * 2 * (i + .5f * (j & 1)) / seg;
                    float yy = h * t * (j == rings ? 1 : 1f + .12f * Hash.S(i % seg, j, seed + 7)) - (j == 0 ? .5f : 0);
                    rockPts[j * 9 + i] = at + new Vector3((float)Math.Sin(an) * rr * P, yy * P, -(float)Math.Cos(an) * rr * P);
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    float lo = tint * (j == 0 ? .55f : .85f + .15f * Hash.F(i, j, seed)), hi = tint * (.85f + .15f * Hash.F(i, j, seed));
                    solid.Quad(rockPts[j * 9 + i], rockPts[j * 9 + 9 + i], rockPts[j * 9 + 10 + i], rockPts[j * 9 + 1 + i], slice,
                        i * 5, 12 - j * 4, i * 5 + 5, 16 - j * 4, G(lo), G(hi));
                }
        }

        Relief MakeTrap(int slice, bool active)
        {
            var pic = new Relief.Picture(16, 16) { HoleZ = 0 };
            pic.Blit(a, slice, 0, 0);
            for (int i = 0; i < 256; i++)
            {
                if (pic.Z[i] <= Relief.Hole) continue;
                int mx = Math.Max(pic.Px[i].r, Math.Max(pic.Px[i].g, pic.Px[i].b));
                pic.Z[i] = mx > 95 ? 1.25f : .5f;
                pic.E[i] = active && mx > 95 ? .4f : 0;
            }
            return Relief.Build(pic, 0, 0, .7f);
        }

        Relief MakeFigure(int low, int top, float depth)
        {
            var pic = new Relief.Picture(16, 32);
            if (top >= 0) pic.Blit(a, top, 0, 0);
            pic.Blit(a, low, 0, 16);
            return Relief.Inflate(pic, depth);
        }

        Relief MakeRubble(int low, int top)
        {
            var pic = new Relief.Picture(16, 32);
            pic.Blit(a, top, 0, 0);
            pic.Blit(a, low, 0, 16);
            return Relief.Inflate(pic, 2.5f, 78);
        }
    }
}
