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
    // The game's custom tilemaps. They are flat pictures drawn in perspective, so each kind is recognised by its texture and tile
    // index and given a form; anything not listed becomes a floor picture, a decal or a wall picture, whichever fits its cell.
    public sealed partial class TerrainMesher
    {
        enum Look : byte
        {
            Default, Ignore, CarpetUnder, Fence, FenceDown, Wires, PylonBase, CityStatue, HallsStatue, ThroneStatue, Throne, Pedestal,
            StairFlight, TablePart, Furniture, RatStatue, Pillow, WeakFloor, Candles, Pool, Shaft, Barrier, Banner, Gold, Block, DoorFloor,
            Goo, LadderFloor, TrapFade,
        }

        const string Custom = "environment/custom_tiles/";
        const string CarpetTex = Custom + "carpet.png", CavesBossTex = Custom + "caves_boss.png", CityBossTex = Custom + "city_boss.png",
            HallsTex = Custom + "halls_special.png", CityQuestTex = Custom + "city_quest.png", CavesQuestTex = Custom + "caves_quest.png",
            PrisonQuestTex = Custom + "prison_quest.png", RatTex = Custom + "rat_king_room.png", WeakTex = Custom + "weak_floor.png",
            SewerTex = Custom + "sewer_boss.png";
        const string CityTiles = "environment/tiles_city.png", HallsTiles = "environment/tiles_halls.png";

        static Look LookOf(string tex, int i)
        {
            int c = i & 15, r = i >> 4;
            switch (tex)
            {
                case CarpetTex: return i >= 80 ? Look.CarpetUnder : Look.Default;
                case CavesBossTex:
                    if (i >= 40 && i <= 44) return Look.Fence;
                    if (i >= 32 && i <= 36) return Look.FenceDown;
                    if (i == 37) return Look.Wires;
                    if (i == 38) return Look.PylonBase;
                    if (i == 17 || i == 19) return Look.CityStatue;
                    return Look.Default;
                case CityBossTex:
                    if (i >= 32 && i < 63 && (i & 7) != 7) return Look.StairFlight;
                    if (i == 124) return Look.CityStatue;
                    if (i == 125) return Look.HallsStatue;
                    if (i == 71 || i == 79 || i == 87 || i == 95) return Look.ThroneStatue;
                    if (i == 114) return Look.Throne;
                    if (i == 108 || i == 101) return Look.Pedestal;
                    if (i == 55 || i == 63) return Look.Banner;
                    if (i == 126 || i == 127) return Look.Ignore; // the feet of the pillars, which have real ones here
                    return Look.Default;
                case HallsTex:
                    if (i >= 42 && i <= 47 || i >= 50 && i <= 55 || i == 27 || i == 31) return Look.Candles;
                    if (i >= 37 && i <= 39) return Look.Pool;
                    return Look.Default;
                case CityQuestTex:
                    if (c < 5 && r < 5) return Look.Shaft;
                    if (c >= 5 && c <= 7 && r >= 1 && r <= 3) return Look.Barrier;
                    if (i >= 80 && i <= 82) return Look.Banner;
                    if (i == 83 || i == 84) return Look.Ignore;
                    if (i >= 96 && i <= 100 || i >= 112 && i <= 114) return Look.Gold;
                    if (i == 115) return Look.Block;
                    if (c < 4 && r >= 9 && r <= 12) return Look.DoorFloor;
                    return Look.Default;
                case CavesQuestTex:
                    if (i == 0 || i == 1 || i == 2 || i == 3) return Look.Ignore;
                    if (i == 7 || i >= 16 && i <= 18) return Look.Furniture;
                    if (i == 9) return Look.LadderFloor;
                    if (i == 20 || i == 21) return Look.Pedestal;
                    return Look.Default;
                case PrisonQuestTex:
                    if (i == 0 || i == 16) return Look.TablePart;
                    if (i == 4) return Look.Ignore;
                    return Look.Default;
                case RatTex: return i == 0 ? Look.RatStatue : i == 3 ? Look.Pillow : Look.Ignore;
                case WeakTex: return Look.WeakFloor;
                case SewerTex: return i <= 8 ? Look.Goo : Look.Default;
                case Features: return Look.TrapFade;
                default: return Look.Default;
            }
        }

        struct Traits { public bool Solid, Shadow, WallPicture; public float NonBlack; }

        readonly Dictionary<int, Traits> traits = new Dictionary<int, Traits>();

        Traits TraitsOf(int slice)
        {
            Traits t;
            if (traits.TryGetValue(slice, out t)) return t;
            var px = a.Pixels(slice);
            int solidPx = 0, lower = 0, visible = 0, black = 0;
            for (int i = 0; i < 256; i++)
            {
                if (px[i].a > 200) { solidPx++; if (i >= 64) lower++; }
                if (px[i].a < 16) continue;
                visible++;
                if (Lum(px[i]) < 12) black++;
            }
            t.Solid = solidPx >= 254;
            t.Shadow = visible > 0 && black >= visible * .97f;
            t.WallPicture = lower >= 186 && !t.Shadow;
            t.NonBlack = (visible - black) / 256f;
            traits[slice] = t;
            return t;
        }

        /// <summary>The topmost tile of a layer over a cell that has the given look; -1 if none.</summary>
        int Find(int x, int y, int layer, Look look, out TerrainOverlay from)
        {
            for (int i = g.Overlays.Count - 1; i >= 0; i--)
            {
                var o = g.Overlays[i];
                if (o.Layer != layer) continue;
                int d = o.At(x, y);
                if (d >= 0 && LookOf(o.TexturePath, d) == look) { from = o; return d; }
            }
            from = null;
            return -1;
        }

        bool Has(int x, int y, Look look)
        {
            TerrainOverlay o;
            return Find(x, y, 0, look, out o) >= 0 || Find(x, y, 1, look, out o) >= 0;
        }

        // ------------------------------------------------------------------------------------------------ floors

        /// <summary>Slice of the picture that replaces a floor tile, or -1.</summary>
        int FloorOverlaySlice(int x, int y)
        {
            for (int i = g.Overlays.Count - 1; i >= 0; i--)
            {
                var o = g.Overlays[i];
                if (o.Layer != 0) continue;
                int d = o.At(x, y);
                if (d < 0) continue;
                switch (LookOf(o.TexturePath, d))
                {
                    case Look.Default:
                        int s = a.Slice(o.TexturePath, d);
                        if (TraitsOf(s).Solid) return s;
                        break;
                    case Look.CarpetUnder:
                        // The picture has furniture painted on it; use the plain carpet that belongs in this place.
                        int cx = x - o.X, cy = y - o.Y;
                        int k = 48 + (cy == 0 ? 1 : 0) + (cx == o.W - 1 ? 2 : 0) + (cy == o.H - 1 ? 4 : 0) + (cx == 0 ? 8 : 0);
                        return a.Slice(CarpetTex, k);
                    case Look.ThroneStatue:
                        return a.Slice(CarpetTex, d == 71 || d == 87 ? 61 : 55);
                    case Look.Throne: return a.Slice(CarpetTex, 48);
                    case Look.CityStatue: return a.Slice(CityTiles, Sheet.WithAlts(Sheet.Floor, g.Variance(x, y)));
                    case Look.HallsStatue: return a.Slice(CityBossTex, 98);
                    case Look.Pedestal: if (d == 101) return a.Slice(CityBossTex, 98); if (o.TexturePath == CavesQuestTex) return S(Sheet.FloorSp); break;
                    case Look.Furniture: case Look.LadderFloor: return S(Sheet.FloorSp);
                    case Look.DoorFloor: return a.Slice(CityQuestTex, 145);
                    case Look.Block: return S(Sheet.FloorSp);
                }
            }
            return -1;
        }

        /// <summary>Index of the last floor picture that hides everything drawn before it, or -1.</summary>
        int TopSolid(int x, int y)
        {
            for (int i = g.Overlays.Count - 1; i >= 0; i--)
            {
                var o = g.Overlays[i];
                int d = o.Layer == 0 ? o.At(x, y) : -1;
                if (d < 0) continue;
                var look = LookOf(o.TexturePath, d);
                if (look == Look.Shaft || look == Look.StairFlight) return i;
                if (look != Look.Ignore && TraitsOf(a.Slice(o.TexturePath, d)).Solid) return i;
            }
            return -1;
        }

        /// <summary>Cells whose overlay is a hole or a stair and brings its own ground.</summary>
        bool HollowOverlay(int x, int y)
        {
            if (g.Overlays.Count == 0) return false;
            TerrainOverlay o;
            return Find(x, y, 0, Look.StairFlight, out o) >= 0 || Find(x, y, 0, Look.Shaft, out o) >= 0;
        }

        float FloorOverlayHeight(int x, int y) { return 0; }

        /// <summary>True when a picture covers the cell, so that no stairs or shaft should be cut into the floor.</summary>
        bool FloorReplaced(int x, int y)
        {
            if (g.Overlays.Count == 0) return false;
            // Where Yog's defeat opens the way down, the picture has only dark floor and leaves the stairs to its wall layer.
            if (g.T(x, y) == Tid.Exit && g.Level.LevelClass == "HallsBossLevel") return false;
            TerrainOverlay o;
            if (Find(x, y, 0, Look.CarpetUnder, out o) >= 0 || Find(x, y, 0, Look.LadderFloor, out o) >= 0) return false;
            return HollowOverlay(x, y) || TopSolid(x, y) >= 0;
        }

        // ------------------------------------------------------------------------------------------------ walls

        /// <summary>Tileset that the wall of a cell belongs to when a boss level mixes two regions; null for the level's own.</summary>
        string WallSheet(int x, int y)
        {
            for (int i = 0; i < g.Overlays.Count; i++)
            {
                var o = g.Overlays[i];
                if (o.Layer != 0) continue;
                int d = o.At(x, y);
                if (d < 0) continue;
                if (o.TexturePath == CavesBossTex && (d == 13 || d == 8 || d == 12)) return CityTiles;
                if (o.TexturePath == CityBossTex && d >= 110 && d <= 119) return HallsTiles;
            }
            return null;
        }

        int WallOverlaySlice(int x, int y, int d)
        {
            if (d != 2 || g.Overlays.Count == 0) return -1;
            for (int i = g.Overlays.Count - 1; i >= 0; i--)
            {
                var o = g.Overlays[i];
                if (o.Layer != 0) continue;
                int t = o.At(x, y);
                if (t < 0 || LookOf(o.TexturePath, t) != Look.Default || o.TexturePath == CityBossTex) continue;
                if (o.TexturePath == CavesBossTex && t == 13) continue;
                if (o.TexturePath == HallsTex && (t == 40 || t == 41 || t == 11)) continue;
                int s = a.Slice(o.TexturePath, t);
                if (TraitsOf(s).WallPicture) return s;
            }
            return -1;
        }

        /// <summary>The 2D wall pictures show the face in rows 4 to 15; the rest of the height is plain wall.</summary>
        void OverlayWall(Frame f, int slice, int plain, float left, float right)
        {
            if (region == TerrainRegion.Caves) Trim(f, plain);
            (Known(Key(20, slice, plain, wallPx)) ?? Keep(Key(20, slice, plain, wallPx), MakeOverlayWall(slice, plain))).Emit(solid, f, One, .7f, left, right);
        }

        // ------------------------------------------------------------------------------------------------ doors

        int DoorOverlaySlice(int x, int y)
        {
            for (int i = g.Overlays.Count - 1; i >= 0; i--)
            {
                var o = g.Overlays[i];
                if (o.TexturePath != CityQuestTex) continue;
                int d = o.At(x, y), up = o.At(x, y - 1);
                if (o.Layer == 0 && d >= 144 && (d & 15) >= 2 && (d & 15) <= 3 && d < 192) return a.Slice(CityQuestTex, 144 + (d & 15));
                if (o.Layer == 2 && up >= 208 && up <= 210) return a.Slice(CityQuestTex, up == 208 ? 146 : up - 63);
            }
            return -1;
        }

        // ------------------------------------------------------------------------------------------------ things

        /// <summary>Furniture that a custom tilemap puts in place of the terrain's own. Returns true if it was drawn here.</summary>
        bool PropOverlay(int x, int y)
        {
            if (g.Overlays.Count == 0) return false;
            TerrainOverlay o;
            int d;
            if (Has(x, y, Look.CityStatue) || Has(x, y, Look.ThroneStatue)) { Figure(x, y, 3, CityTiles); return true; }
            if (Has(x, y, Look.HallsStatue)) { Figure(x, y, 4, HallsTiles); return true; }
            if ((d = Find(x, y, 0, Look.Pedestal, out o)) >= 0)
            {
                Plinth(x, y, a.Slice(o.TexturePath, d), 4, o.TexturePath == CavesQuestTex ? 15 : 14);
                return true;
            }
            if (Find(x, y, 0, Look.Block, out o) >= 0) { Plinth(x, y, a.Slice(CityQuestTex, 115), 5, 14); return true; }
            return false;
        }

        void Figure(int x, int y, int fromRegion, string tiles)
        {
            // On the throne side of the city boss level the statues face the aisle.
            float turn = g.Level.LevelClass == "CityBossLevel" && y > 21 ? (x > 7 ? -60 : 60) : 0;
            SpriteFigure(10, a.Slice(Features, 136 + 16 * fromRegion), a.Slice(tiles, Sheet.StatueOver), 5)
                .Emit(solid, Frame.Upright(Centre(x, y), turn), G(.86f), .8f);
        }

        /// <summary>A block whose picture shows its top in the upper rows and its front in the lowest ones.</summary>
        void Plinth(int x, int y, int slice, float h, float size)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            float inset = (16 - size) * .5f;
            solid.Box(f, size, h, size, new Tex(slice, inset, 16 - h), new Tex(slice), G(.65f), One, false, 0, false);
            solid.Rect(new Frame(f.P(0, h * P, 0), f.X, -f.Z, f.Y), -size * .5f, -size * .5f, size, size, 0, new Tex(slice, inset, 0), One, One);
            Unstretch(size, slice);
        }

        void Decal(int x, int y, int slice, float h, Color32 c, float emit = 0)
        {
            Vector3 p = new Vector3(x, h, -(y + 1));
            blend.Vertex(p, Up, 0, 1, slice, c, emit); blend.Vertex(p + new Vector3(0, 0, 1), Up, 0, 0, slice, c, emit);
            blend.Vertex(p + new Vector3(1, 0, 1), Up, 1, 0, slice, c, emit); blend.Vertex(p + new Vector3(1, 0, 0), Up, 1, 1, slice, c, emit);
        }

        /// <summary>Everything the custom tilemaps add on top of the finished cell.</summary>
        void Overlays(int x, int y, int t)
        {
            if (g.Overlays.Count == 0) return;
            bool wall = Tid.IsWall(t), pit = g.Pit(x, y);
            float level = Tid.IsWater(t) ? WaterLevel : 0;
            int step = 0, covered = TopSolid(x, y);
            for (int i = 0; i < g.Overlays.Count; i++)
            {
                var o = g.Overlays[i];
                int d = o.At(x, y);
                if (d < 0 || o.Layer == 0 && i < covered) continue;
                var look = LookOf(o.TexturePath, d);
                if (look == Look.Banner) { Banner(x, y, o, d, wall); continue; }
                if (wall || look == Look.Ignore) continue;
                int s = a.Slice(o.TexturePath, d);
                var tr = TraitsOf(s);
                var c = new Color32(255, 255, 255, (byte)Mathf.Clamp((int)(o.Alpha * 255), 0, 255));
                float h = level + .002f + .0015f * step++; // nearly flush, or the floor shows between a carpet's edge and its middle; the shader's Offset keeps the order
                if (o.Layer == 2)
                {
                    // Of the upper layer only the soft shadows mean anything without the 2D perspective.
                    if (tr.Shadow && !pit && look == Look.Default && !FlightAt(x, y)) Decal(x, y, s, h, c);
                    continue;
                }
                switch (look)
                {
                    case Look.Default:
                        if (tr.Solid && !pit) break; // already the floor
                        if (tr.Shadow) { if (!pit) Decal(x, y, s, h, c); break; }
                        if (o.Layer == 1) break;
                        if (pit) { if (tr.NonBlack > .06f) Ledge(x, y, s); }
                        else Decal(x, y, s, h, c);
                        break;
                    case Look.Goo: case Look.TrapFade: Decal(x, y, s, h, c); break;
                    case Look.Fence: Fence(x, y, s); break;
                    case Look.FenceDown: Raised(x, y, s, 21, 1.5f, 40, 0, false); break;
                    case Look.Wires: Raised(x, y, s, 22, 1.5f, 70, 0, false); break;
                    case Look.PylonBase: Raised(x, y, s, 23, 5f, 60, 0, false); break;
                    case Look.StairFlight: Flight(x, y, s, d / 8 - 4); break;
                    case Look.Throne: Throne(x, y); break;
                    case Look.TablePart: Table(x, y, s, d); break;
                    case Look.Furniture: Smithy(x, y, s, d); break;
                    case Look.RatStatue: RatStatue(x, y); break;
                    case Look.Pillow: Pillow(x, y, s); break;
                    case Look.WeakFloor: WeakFloor(x, y); break;
                    case Look.Candles: Raised(x, y, s, 24, 4f, 105, .9f, true); break;
                    case Look.Pool: Pool(x, y, s); break;
                    case Look.Shaft: ShaftPart(x, y, s); break;
                    case Look.Gold: Gold(x, y, s); break;
                    case Look.Barrier:
                        for (int k = 0; k < 3; k++)
                            Decal(x, y, s, .03f + .16f * k, new Color32(255, 255, 255, (byte)(150 - 45 * k)), 1f);
                        break;
                }
            }
        }

        bool FlightAt(int x, int y)
        {
            TerrainOverlay o;
            return Find(x, y, 0, Look.StairFlight, out o) >= 0;
        }

        /// <summary>Height at which a cliff beside a cell begins: 0, or the lowest step of a sinking stair.</summary>
        float GroundEdge(int x, int y)
        {
            if (g.Overlays.Count == 0) return 0;
            TerrainOverlay o;
            int d = Find(x, y, 0, Look.StairFlight, out o);
            return d < 0 ? 0 : -(8 - d / 8) * StepsPerCell * StepDrop;
        }

        const int StepsPerCell = 3;
        const float StepDrop = .13f;

        /// <summary>Bright pixels of a floor picture stand up; optional glow for flames.</summary>
        void Raised(int x, int y, int slice, int kind, float height, int threshold, float glow, bool wholeTile)
        {
            // An opaque picture is the floor of its cell and lies flush with its neighbours; others lie on top of the floor.
            bool flush = TraitsOf(slice).Solid;
            (Known(Key(kind, slice)) ?? Keep(Key(kind, slice), MakeRaised(slice, height, threshold, glow, wholeTile || flush)))
                .Emit(solid, FloorFrame(x, y, flush ? 0 : .006f), One);
        }

        void Ledge(int x, int y, int slice)
        {
            (Known(Key(25, slice)) ?? Keep(Key(25, slice), MakeLedge(slice))).Emit(solid, FloorFrame(x, y), One);
        }

        void ShaftPart(int x, int y, int slice)
        {
            (Known(Key(26, slice)) ?? Keep(Key(26, slice), MakeShaft(slice))).Emit(solid, FloorFrame(x, y), One);
            // Corners of the picture are transparent: the carpet below shows through them.
            if (!TraitsOf(slice).Solid)
            {
                int under = FloorOverlaySlice(x, y);
                FloorQuad(x, y, under >= 0 ? under : S(FloorTile(x, y, g.T(x, y))), -.004f, 1f);
            }
        }

        void Gold(int x, int y, int slice)
        {
            (Known(Key(27, slice)) ?? Keep(Key(27, slice), MakeGold(slice))).Emit(solid, FloorFrame(x, y, .006f), One);
        }

        void Pool(int x, int y, int slice)
        {
            (Known(Key(28, slice)) ?? Keep(Key(28, slice), MakePool(slice))).Emit(solid, FloorFrame(x, y, .006f), One);
        }

        /// <summary>The great stairs of the city boss: the picture's rows darken northwards, and so the steps sink.</summary>
        void Flight(int x, int y, int slice, int row)
        {
            const int n = StepsPerCell;
            const float drop = StepDrop;
            for (int k = 0; k < n; k++)
            {
                // k counts from the south edge; the southern row is the top of the flight.
                int below = (3 - row) * n + k + 1;
                float h = -below * drop, z0 = -(y + 1) + k / (float)n, z1 = z0 + 1f / n;
                float v0 = 1 - (k + 1) / (float)n, v1 = 1 - k / (float)n;
                float lit = Math.Max(.12f, 1f - .068f * below);
                Color32 near = G(lit * .62f), far = G(lit), edge = Mul(new Color32(150, 104, 90, 255), lit);
                solid.Vertex(new Vector3(x, h, z0), Up, 0, v1, slice, near); solid.Vertex(new Vector3(x, h, z1), Up, 0, v0, slice, far);
                solid.Vertex(new Vector3(x + 1, h, z1), Up, 1, v0, slice, far); solid.Vertex(new Vector3(x + 1, h, z0), Up, 1, v1, slice, near);
                // A worn edge, without which steps seen from their top are invisible.
                Vector3 e = new Vector3(x, h + .004f, z1 - .07f);
                solid.Vertex(e, Up, 0, .1f, TileAtlas.Noise, edge); solid.Vertex(e + new Vector3(0, 0, .07f), Up, 0, 0, TileAtlas.Noise, edge);
                solid.Vertex(e + new Vector3(1, 0, .07f), Up, 1, 0, TileAtlas.Noise, edge); solid.Vertex(e + new Vector3(1, 0, 0), Up, 1, .1f, TileAtlas.Noise, edge);
                // Riser below the previous step, seen when looking back up.
                var c = new Vector3(0, 0, 1);
                solid.Vertex(new Vector3(x + 1, h, z0), c, 1, v1, slice, G(.55f)); solid.Vertex(new Vector3(x + 1, h + drop, z0), c, 1, v1 - .1f, slice, G(.7f));
                solid.Vertex(new Vector3(x, h + drop, z0), c, 0, v1 - .1f, slice, G(.7f)); solid.Vertex(new Vector3(x, h, z0), c, 0, v1, slice, G(.55f));
            }
        }

        void Fence(int x, int y, int slice)
        {
            var r = Known(Key(29, slice)) ?? Keep(Key(29, slice), MakeFence(slice));
            var f = Frame.Upright(Centre(x, y), 0);
            r.Emit(solid, f, One, .7f);
            r.Emit(solid, new Frame(f.O, -f.X, f.Y, -f.Z), One, .7f);
        }

        void Banner(int x, int y, TerrainOverlay o, int d, bool wall)
        {
            // The upper half hangs on the wall cell; the lower half is drawn on the floor cell south of it in 2D.
            if (!wall || d == 63 || d == 82) return;
            if (Tid.IsWall(g.T(x, y + 1)) || Tid.IsDoor(g.T(x, y + 1))) return;
            int top = a.Slice(o.TexturePath, d), tail = a.Slice(o.TexturePath, o.TexturePath == CityBossTex ? 63 : 82);
            bool low = style == WallStyle.CutLow;
            (Known(Key(30, top, tail)) ?? Keep(Key(30, top, tail), MakeBanner(top, tail))).Emit(solid, FaceFrame(x, y, 2).At(0, (low ? -9 : 1) * P, 0), One);
        }

        void Throne(int x, int y)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            var stone = new Color32(214, 190, 180, 255);
            var blue = new Color32(70, 84, 108, 255);
            var gold = new Color32(236, 180, 44, 255);
            var n = new Tex(TileAtlas.Noise);
            solid.Box(f, 15, 2, 15, n, n, Mul(blue, .6f), blue);
            solid.Box(f.At(0, 2 * P, -4.6f * P), 13, 20, 3, n, n, Mul(blue, .6f), blue);
            solid.Box(f.At(0, 2 * P, 0), 10, 5, 9, n, n, Mul(blue, .55f), Mul(blue, 1.35f));
            for (int s = -1; s <= 1; s += 2)
            {
                solid.Box(f.At(s * 6 * P, 2 * P, -.5f * P), 2.4f, 9, 12, n, n, Mul(stone, .6f), stone);
                solid.Box(f.At(s * 6.6f * P, 2 * P, -4.6f * P), 2.2f, 22, 3.6f, n, n, Mul(stone, .6f), stone);
                solid.Box(f.At(s * 6.6f * P, 24 * P, -4.6f * P), 1.4f, 2, 1.4f, n, n, gold, gold);
            }
            solid.Box(f.At(0, 22 * P, -4.6f * P), 7, 2, 2.4f, n, n, Mul(gold, .7f), gold);
            solid.Box(f.At(0, 3.5f * P, 4.6f * P), 8, 1.2f, .6f, n, n, gold, gold);
        }

        void Table(int x, int y, int slice, int d)
        {
            // Two cells: tile 0 is the far half, tile 16 the near half with its front edge.
            const float h = 9;
            bool near = d == 16;
            var f = Frame.Upright(Centre(x, y), 0);
            float depth = near ? 14 : 16, zoff = near ? -1 : 0;
            var t = f.At(0, (h - 2) * P, zoff * P);
            solid.Box(t, 15, 2, depth, new Tex(slice, 0, near ? 9 : 0), new Tex(slice, .5f, 0), G(.7f), G(.95f), true, 0, false);
            solid.Rect(new Frame(t.P(0, 2 * P, 0), t.X, -t.Z, t.Y), -7.5f, -depth * .5f, 15, depth, 0, new Tex(slice, .5f, 0), One, One);
            if (near) Unstretch(depth, slice);
            for (int s = -1; s <= 1; s += 2)
                solid.Box(f.At(s * 6 * P, 0, (near ? 4.5f : -6) * P), 2, h - 2, 2, new Tex(slice, 0, 2), new Tex(slice), G(.4f), G(.6f), false, 0, false);
        }

        /// <summary>The troll blacksmith's furnace, coal bin and water trough.</summary>
        void Smithy(int x, int y, int slice, int d)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            var metal = S(Sheet.FloorSp);
            var steel = new Color32(156, 142, 140, 255);
            var n = new Tex(TileAtlas.Noise);
            if (d == 7)
            {
                // The furnace is two tiles tall in 2D: grill (tile 3) above, fire box (tile 7) below.
                int grill = a.Slice(CavesQuestTex, 3);
                solid.Box(f, 15, 17, 13, new Tex(metal), new Tex(metal), G(.6f), One);
                solid.Rect(f, -7, 0, 14, 14, 6.6f, new Tex(slice, 1, 2), One, One);
                solid.Rect(new Frame(f.P(0, 17.1f * P, 0), f.X, -f.Z, f.Y), -7, -6, 14, 9, 0, new Tex(grill, 1, 7), One, One);
                solid.Rect(f, -4, 6, 8, 3, 6.8f, new Tex(slice, 4, 6), One, One, .95f);
                solid.Box(f.At(0, 17 * P, -3.5f * P), 6, 16, 5, new Tex(metal), new Tex(metal), G(.8f), style == WallStyle.Vault ? G(.3f) : One);
                return;
            }
            // Open bins: four sides and a content level.
            bool wet = d == 18;
            float h = 7, w = d == 18 ? 13 : 16, x0 = d == 18 ? 1.5f : 0;
            var b = f.At(x0 * P, 0, 0);
            bool openE = d != 16, openW = d != 17; // the coal bin spans two cells
            solid.Box(b.At(0, 0, 5.6f * P), w, h, 1.6f, new Tex(slice, 0, 9), n, G(.7f), steel);
            solid.Box(b.At(0, 0, -5.6f * P), w, h, 1.6f, new Tex(slice, 0, 9), n, G(.7f), steel);
            if (openE) solid.Box(b.At((w * .5f - .8f) * P, 0, 0), 1.6f, h, 9.6f, new Tex(slice, 0, 9), n, G(.7f), steel);
            if (openW) solid.Box(b.At((-w * .5f + .8f) * P, 0, 0), 1.6f, h, 9.6f, new Tex(slice, 0, 9), n, G(.7f), steel);
            var top = new Frame(b.P(0, (wet ? 5 : 5.5f) * P, 0), b.X, -b.Z, b.Y);
            if (!wet) { solid.Rect(top, -w * .5f, -5, w, 10, 0, new Tex(slice, 0, 3), One, One); return; }
            float lx = -5 * P, rx = 5 * P, lz = -5 * P, hz = 5 * P;
            water.Vertex(top.P(lx, lz, 0), Up, 0, .3f, 0, One); water.Vertex(top.P(lx, hz, 0), Up, 0, 0, 0, One);
            water.Vertex(top.P(rx, hz, 0), Up, .3f, 0, 0, One); water.Vertex(top.P(rx, lz, 0), Up, .3f, .3f, 0, One);
        }

        void RatStatue(int x, int y)
        {
            SpriteFigure(31, a.Slice(RatTex, 1), a.Slice(RatTex, 2), 5).Emit(solid, Frame.Upright(Centre(x, y), 0), G(.86f), .8f);
        }

        void Pillow(int x, int y, int slice)
        {
            var f = Frame.Upright(Centre(x, y), 0);
            var side = a.Average(RatTex, 3, 2, 10, 12, 5);
            var n = new Tex(TileAtlas.Noise);
            solid.Ring(f, 12, 6.6f, 0, 7.4f, 1.6f, n, 2, Mul(side, .6f), Mul(side, .85f));
            solid.Ring(f, 12, 7.4f, 1.6f, 6, 3.6f, n, 2, Mul(side, .85f), side);
            solid.Ring(f, 12, 6, 3.6f, 3, 4.2f, n, 2, side, Mul(side, 1.1f));
            solid.Disc(f, 12, 6.4f, 3.7f, new Tex(slice), One);
        }

        /// <summary>The well that the 2D game shows far below a broken floor: a real one, on a pillar half way down, where one sees it from the edge.</summary>
        void WeakFloor(int x, int y)
        {
            int from = solid.Count, wet = water.Count;
            Well(x, y, true);
            for (int i = from; i < solid.Count; i++) Sink(ref solid.Vertices[i]);
            for (int i = wet; i < water.Count; i++) Sink(ref water.Vertices[i]);
            int stone = S(Sheet.FlatWall);
            solid.Box(Frame.Upright(Centre(x, y, -ChasmDepth), 0), 14, WellDepth * 16, 14, new Tex(stone, 1, 0), new Tex(stone), G(.15f), G(.5f));
        }

        const float WellDepth = ChasmDepth / 2;
        static void Sink(ref TerrainVertex v)
        {
            v.Position.y -= WellDepth;
            v.Color = Mul(v.Color, .7f);
        }

        Relief MakeOverlayWall(int slice, int plain)
        {
            var pic = new Relief.Picture(16, wallPx) { Seam = wallPx > 8 ? wallPx - 7 : -1 };
            for (int k = 0; k < 4; k++) pic.Edge[k] = 0;
            if (wallPx > 12) pic.Blit(a, plain, 0, 0, 0, 4, 16, wallPx - 12);
            int rows = Math.Min(12, wallPx);
            pic.Blit(a, slice, 0, wallPx - rows, 0, 16 - rows, 16, rows);
            for (int i = 0; i < pic.Z.Length; i++)
            {
                if (pic.Z[i] <= Relief.Hole) { pic.Slice[i] = plain; pic.Z[i] = 0; pic.Tx[i] = (byte)(i % 16); pic.Ty[i] = (byte)((i / 16 + 4) & 15); }
                if (pic.Slice[i] != slice) continue;
                if (Saturated(pic.Px[i])) { pic.Z[i] = .75f; pic.E[i] = region == TerrainRegion.Halls ? .5f : 0; }
                else if (region != TerrainRegion.Caves && Lum(pic.Px[i]) < 45) pic.Z[i] = -2.5f;
            }
            return Relief.Build(pic);
        }

        Relief MakeRaised(int slice, float height, int threshold, float glow, bool wholeTile)
        {
            var pic = new Relief.Picture(16, 16) { HoleZ = 0 };
            pic.Blit(a, slice, 0, 0);
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            for (int i = 0; i < 256; i++)
            {
                if (pic.Z[i] <= Relief.Hole) continue;
                var c = pic.Px[i];
                bool up = Lum(c) > threshold, flame = c.r > 200 && c.g > 170 && c.b < 160;
                pic.Z[i] = up ? (flame ? height + 1.5f : height) : wholeTile ? 0 : .5f;
                if (flame) pic.E[i] = glow;
            }
            return Relief.Build(pic);
        }

        Relief MakeLedge(int slice)
        {
            var pic = new Relief.Picture(16, 16) { HoleZ = -9 };
            pic.Blit(a, slice, 0, 0);
            for (int i = 0; i < 256; i++) if (Lum(pic.Px[i]) < 12) pic.Z[i] = Relief.Hole;
            return Relief.Build(pic, 0, 0, .55f);
        }

        Relief MakeShaft(int slice)
        {
            var pic = new Relief.Picture(16, 16) { HoleZ = -20 };
            pic.Blit(a, slice, 0, 0);
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            for (int i = 0; i < 256; i++)
            {
                var c = pic.Px[i];
                if (pic.Z[i] <= Relief.Hole) { pic.Z[i] = Relief.Hole; continue; }
                // The black well and the shaded inner wall painted above it.
                if (Lum(c) < 12) pic.Z[i] = -20;
                else if (c.r > 150 && c.r > c.b + 60) pic.Z[i] = 1.5f; // gold rim
            }
            return Relief.Build(pic, 0, 0, .7f);
        }

        Relief MakeGold(int slice)
        {
            var pic = new Relief.Picture(16, 16);
            pic.Blit(a, slice, 0, 0);
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            // Heaped coins: height by how much gold lies around a pixel.
            var gold = new bool[256];
            for (int i = 0; i < 256; i++) gold[i] = pic.Px[i].r > 100 && pic.Px[i].r > pic.Px[i].b + 70 && pic.Px[i].g > pic.Px[i].b + 45;
            for (int i = 0; i < 256; i++)
            {
                if (!gold[i] || pic.Z[i] <= Relief.Hole) continue;
                int n = 0;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int px = i % 16 + dx, py = i / 16 + dy;
                        if (px >= 0 && py >= 0 && px < 16 && py < 16 && gold[py * 16 + px]) n++;
                    }
                pic.Z[i] = n > 20 ? 3.5f : n > 14 ? 2.5f : n > 8 ? 1.5f : .75f;
                pic.E[i] = .15f;
            }
            return Relief.Build(pic);
        }

        Relief MakePool(int slice)
        {
            var pic = new Relief.Picture(16, 16);
            pic.Blit(a, slice, 0, 0);
            for (int e = 0; e < 4; e++) pic.Edge[e] = 0;
            for (int i = 0; i < 256; i++)
            {
                var c = pic.Px[i];
                if (c.r > 70 && c.g < 40) { pic.Z[i] = c.r > 170 ? .75f : -.5f; pic.E[i] = c.r > 170 ? .9f : .5f; }
            }
            return Relief.Build(pic);
        }

        Relief MakeFence(int slice)
        {
            var pic = new Relief.Picture(16, 16);
            pic.Blit(a, slice, 0, 0);
            var px = a.Pixels(slice);
            for (int i = 0; i < 256; i++)
            {
                int lum = Lum(px[i]);
                // Bars, the top rail and the lock plate stay; the dark gaps are open.
                pic.Z[i] = i / 16 < 3 && lum > 60 ? 1.75f : lum > 88 ? 1f : Relief.Hole;
            }
            pic.HoleZ = 0;
            return Relief.Build(pic, -8, 0);
        }

        Relief MakeBanner(int top, int tail)
        {
            var pic = new Relief.Picture(16, 20);
            pic.Blit(a, top, 0, 0);
            pic.Blit(a, tail, 0, 16, 0, 0, 16, 4);
            for (int i = 0; i < pic.Z.Length; i++)
                if (pic.Px[i].a < 200 && Lum(pic.Px[i]) < 12) pic.Z[i] = Relief.Hole; // the shadow painted behind the cloth, seen through its tears
                else if (pic.Z[i] > Relief.Hole) pic.Z[i] = 1.25f + (pic.Px[i].g > 90 ? .75f : (pic.Tx[i] / 2 & 1) * .4f);
            return Relief.Build(pic);
        }
    }
}
