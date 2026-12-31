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
using NUnit.Framework;
using SPDVR.World;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Range = NUnit.Framework.RangeAttribute;

namespace SPDVR.Tests.World
{
    public sealed class TerrainLogicTests
    {
        static readonly TileAtlas atlas = new TileAtlas(new TerrainFixture.Images());

        static TerrainMeshBuffer[] All(TerrainChunkMesh m) { return new[] { m.Solid, m.Cutout, m.Blend, m.Water }; }

        static TerrainChunkMesh Mesh(TerrainFixture f, WallStyle style, int x0 = 0, int y0 = 0, int x1 = 999, int y1 = 999)
        {
            var g = new TerrainGrid();
            f.Into(g);
            var m = new TerrainMesher(g, atlas);
            m.LevelChanged();
            var c = new TerrainChunkMesh();
            m.Build(c, x0, y0, x1, y1, style);
            return c;
        }

        static float Un(ushort h)
        {
            return Mathf.HalfToFloat(h);
        }

        static string Difference(TerrainChunkMesh a, TerrainChunkMesh b)
        {
            var p = All(a); var q = All(b);
            for (int k = 0; k < 4; k++)
            {
                if (p[k].Count != q[k].Count) return "buffer " + k + ": " + p[k].Count + " and " + q[k].Count + " vertices";
                for (int i = 0; i < p[k].Count; i++)
                {
                    var v = p[k].Vertices[i]; var w = q[k].Vertices[i];
                    if (v.Position != w.Position || v.Slice != w.Slice || v.U != w.U || v.V != w.V || v.Nx != w.Nx || v.Ny != w.Ny || v.Nz != w.Nz
                        || v.Emit != w.Emit || v.Sway != w.Sway || !v.Color.Equals(w.Color)) return "buffer " + k + ", vertex " + i + " at " + v.Position;
                }
            }
            return null;
        }

        static void AssertSound(TerrainChunkMesh m, int w, int h, string what)
        {
            var bufs = All(m);
            for (int k = 0; k < 4; k++)
            {
                Assert.AreEqual(0, bufs[k].Count % 4, what + ": unfinished quad");
                for (int i = 0; i < bufs[k].Count; i++)
                {
                    var v = bufs[k].Vertices[i]; var p = v.Position;
                    Assert.IsTrue(p.x > -1.01f && p.x < w + 1.01f && p.z < 1.01f && p.z > -h - 1.01f && p.y > -6 && p.y < 4, what + ": vertex at " + p);
                    float s = Un(v.Slice), l = v.Nx * v.Nx + v.Ny * v.Ny + v.Nz * v.Nz;
                    Assert.IsTrue(s == Mathf.Floor(s) && s >= 0 && s < atlas.Count, what + ": slice " + s);
                    Assert.IsTrue(l > 110 * 110 && l < 132 * 132, what + ": normal length " + Mathf.Sqrt(l) / 127);
                }
            }
        }

        // FAILS IF: a terrain id makes the mesher throw, gives broken vertices, or looks exactly like plain floor (or plain wall, for
        // wall-like ids) in any region and wall style. Exempt from the last part are only the ids that must look the same.
        [Test]
        public void EveryTerrainHasItsOwnForm([Range(0, 4)] int region, [Values] WallStyle style)
        {
            var floor = Mesh(TerrainFixture.Room(region, Tid.Empty), style); var wall = Mesh(TerrainFixture.Room(region, Tid.Wall), style);
            var same = new List<int>();
            for (int id = 0; id < Tid.Count; id++)
            {
                string what = "terrain " + id + " region " + region + " " + style;
                var m = Mesh(TerrainFixture.Room(region, id), style);
                AssertSound(m, 9, 9, what);
                if (Difference(m, floor) == null || Difference(m, wall) == null) same.Add(id);
            }
            // Empty and wall themselves, what the game hides, and "custom" terrain whose look comes from a tilemap on top.
            CollectionAssert.AreEquivalent(new[] { Tid.Empty, Tid.Wall, Tid.SecretDoor, Tid.SecretTrap, Tid.CustomDeco, Tid.CustomDecoEmpty }, same);
        }

        // FAILS IF: at the entrance, where the hero arrives, anything above his ankles comes within 0.6 m (0.3 cells) of the middle of the
        // cell; stairs rise above 1 m; or, without a wall beside it, the cave ladder stands in the middle third of the view north.
        [Test]
        public void TheEntranceLeavesTheViewFree([Range(0, 4)] int region, [Values(-1, 0, 1, 2, 3)] int wall, [Values] WallStyle style)
        {
            for (int salt = 0; salt < 8; salt++)
            {
                var f = TerrainFixture.Room(region, Tid.Entrance, salt);
                // Another place in the level each time, as the shape of the rock depends on it.
                int cx = 3 + salt % 3, cy = 3 + salt / 3;
                f.Cells[4 * 9 + 4].Terrain = (byte)Tid.Empty; f.Cells[cy * 9 + cx].Terrain = (byte)Tid.Entrance;
                if (wall >= 0) f.Cells[(cy + new[] { -1, 0, 1, 0 }[wall]) * 9 + cx + new[] { 0, 1, 0, -1 }[wall]].Terrain = (byte)Tid.Wall;
                else if (cx != 4 || cy != 4) continue;
                var b = Mesh(f, style, cx, cy, cx + 1, cy + 1).Solid;
                int seen = 0;
                for (int q = 0; q < b.Count; q += 4)
                    for (int i = 0; i <= 8; i++)
                        for (int k = 0; k <= 8; k++)
                        {
                            Vector3 lo = Vector3.Lerp(b.Vertices[q].Position, b.Vertices[q + 3].Position, i / 8f), hi = Vector3.Lerp(b.Vertices[q + 1].Position, b.Vertices[q + 2].Position, i / 8f);
                            var p = Vector3.Lerp(lo, hi, k / 8f) - new Vector3(cx + .5f, 0, -cy - .5f);
                            if (p.y < .1f) continue;
                            seen++;
                            Assert.Greater(new Vector2(p.x, p.z).magnitude, .3f, "too close at " + p + ", salt " + salt);
                            if (region != TerrainRegion.Caves) Assert.LessOrEqual(p.y, .501f, "too high at " + p);
                            else if (wall < 0) Assert.IsFalse(p.z > 0 && Mathf.Abs(p.x) < .28f * p.z, "in the view at " + p);
                        }
                Assert.Greater(seen, 0, "no stairs or ladder");
            }
        }

        // FAILS IF: any vertex of a secret door differs from a wall's, or of a hidden trap from the floor's: the player could see it.
        [Test]
        public void SecretsLookLikeTheirDisguise([Range(0, 4)] int region, [Values] WallStyle style)
        {
            for (int salt = 0; salt < 6; salt++)
            {
                Assert.IsNull(Difference(Mesh(TerrainFixture.Room(region, Tid.SecretDoor, salt), style), Mesh(TerrainFixture.Room(region, Tid.Wall, salt), style)));
                Assert.IsNull(Difference(Mesh(TerrainFixture.Room(region, Tid.SecretTrap, salt), style), Mesh(TerrainFixture.Room(region, Tid.Empty, salt), style)));
            }
        }

        // FAILS IF: the geometry changes with the contents of cells the player has not seen, or anything is drawn on such cells
        // beyond the thin overlap of neighbours.
        [Test]
        public void UnseenCellsLeakNothing([Values("s10_d02_b0", "s10_d12_b0", "s10_d22_b0")] string level, [Values] WallStyle style)
        {
            var a = TerrainFixture.Read(level); var b = TerrainFixture.Read(level);
            int w = a.Level.Width, hx = a.Hero % w, hy = a.Hero / w, hidden = 0;
            for (int i = 0; i < a.Cells.Length; i++)
            {
                int dx = i % w - hx, dy = i / w - hy;
                if (dx * dx + dy * dy < 50) continue;
                a.Cells[i].Vis = b.Cells[i].Vis = TerrainGrid.Discoverable;
                b.Cells[i].Terrain = (byte)(Hash.Int(i, 1, 2) % Tid.Count);
                b.Cells[i].Variance = (byte)(i % 100);
                hidden++;
            }
            Assert.Greater(hidden, 100);
            var m = Mesh(a, style);
            Assert.Greater(m.Solid.Count, 100);
            Assert.IsNull(Difference(m, Mesh(b, style)));
            foreach (var buf in All(m))
                for (int i = 0; i < buf.Count; i++)
                {
                    var p = buf.Vertices[i].Position;
                    float d = Mathf.Sqrt((p.x - hx - .5f) * (p.x - hx - .5f) + (-p.z - hy - .5f) * (-p.z - hy - .5f));
                    Assert.Less(d, 9.3f, "drawn far outside the seen area: " + p);
                }
        }

        // FAILS IF: a plain floor cell of a level from the original generator shows another tile than the 2D game does.
        [Test]
        public void FloorTilesAreThoseOfTheOriginal([ValueSource(typeof(TerrainFixture), nameof(TerrainFixture.Files))] string level)
        {
            var f = TerrainFixture.Read(level);
            int w = f.Level.Width, compared = 0;
            for (int c = 0; c < f.Cells.Length; c++)
            {
                int t = f.Cells[c].Terrain;
                if (f.Cells[c].Vis == 0 || t != Tid.Empty && t != Tid.Grass && t != Tid.EmptySp || f.Base[c] < 0) continue;
                bool covered = false;
                foreach (var o in f.Overlays) covered |= o.At(c % w, c / w) >= 0;
                if (covered) continue;
                var m = Mesh(f, WallStyle.CutLow, c % w, c / w, c % w + 1, c / w + 1).Solid;
                int want = atlas.Slice(f.Level.TilesPath, f.Base[c]), floor = -1;
                for (int i = 0; i < m.Count && floor < 0; i += 4)
                    if (m.Vertices[i].Ny == 127 && m.Vertices[i].Position.y == 0 && m.Vertices[i + 2].Position.y == 0) floor = (int)Un(m.Vertices[i].Slice);
                Assert.AreEqual(want, floor, "cell " + c % w + "," + c / w + " terrain " + t + " tile " + f.Base[c]);
                compared++;
            }
            if (f.Overlays.Count == 0) Assert.Greater(compared, 20);
        }

        static ulong HashOf(TerrainChunkMesh m)
        {
            ulong h = 1469598103934665603UL;
            foreach (var b in All(m))
            {
                h = (h ^ (uint)b.Count) * 1099511628211UL;
                for (int i = 0; i < b.Count; i++)
                {
                    var v = b.Vertices[i];
                    h = (h ^ (uint)BitConverter.SingleToInt32Bits(v.Position.x)) * 1099511628211UL;
                    h = (h ^ (uint)BitConverter.SingleToInt32Bits(v.Position.y)) * 1099511628211UL;
                    h = (h ^ (uint)BitConverter.SingleToInt32Bits(v.Position.z)) * 1099511628211UL;
                    h = (h ^ ((ulong)v.Slice << 48 | (ulong)v.U << 32 | (ulong)v.V << 16 | v.Sway)) * 1099511628211UL;
                    h = (h ^ ((ulong)v.Color.r << 24 | (ulong)v.Color.g << 16 | (ulong)v.Color.b << 8 | (byte)v.Emit)) * 1099511628211UL;
                }
            }
            return h;
        }

        // FAILS IF: after any of 60 random changes (cells seen, terrain changed, traps gone off, overlays set and removed) a chunk that
        // was not rebuilt differs from a rebuild of everything, that is, if marking misses a chunk. Also if every chunk is rebuilt
        // for single cells, which would make the first check meaningless.
        [Test]
        public void OnlyDirtyChunksNeedRebuilding([Values("s10_d02_b0", "s10_d07_b0", "s10_d13_b1", "s10_d20_b0", "s10_d22_b0")] string level, [Values(WallStyle.Vault, WallStyle.CutLow)] WallStyle style)
        {
            var f = TerrainFixture.Read(level);
            var b = new TerrainBuilder();
            foreach (var name in TerrainFixture.Regions) b.Images.Put("environment/tiles_" + name + ".png", TerrainFixture.Load("environment/tiles_" + name + ".png"));
            b.Images.Put("environment/terrain_features.png", TerrainFixture.Load("environment/terrain_features.png"));
            b.Images.Put(f.Level.TilesPath, TerrainFixture.Load(f.Level.TilesPath));
            foreach (var o in f.Overlays) b.Images.Put(o.TexturePath, TerrainFixture.Load(o.TexturePath));
            b.Images.Put("environment/custom_tiles/carpet.png", TerrainFixture.Load("environment/custom_tiles/carpet.png"));
            b.Reset(f.Level);
            for (int i = 0; i < f.Cells.Length; i++)
            {
                var c = f.Cells[i];
                if (Hash.Int(i, 7, 7) % 3 == 0) c.Vis = TerrainGrid.Discoverable;
                b.SetCell(i, c);
            }
            foreach (var o in f.Overlays) b.SetOverlay(o);
            b.SetTraps(f.Traps.ToArray(), f.Traps.Count);
            int chunks = b.ChunksX * b.ChunksY, rebuilt = 0, steps = 60;
            var hash = new ulong[chunks];
            for (int i = 0; i < chunks; i++) hash[i] = HashOf(new TerrainChunkMesh()); // chunks nobody has seen are never built
            Rebuild(b, style, hash);
            var random = new System.Random(5);
            for (int s = 0; s < steps; s++)
            {
                int c = random.Next(f.Cells.Length);
                for (int guard = 0; f.Cells[c].Vis == 0 && guard < 5000; guard++) c = random.Next(f.Cells.Length);
                var cell = b.Live.Cells[c];
                switch (s % 5)
                {
                    case 0: cell.Vis = TerrainFixture.Seen; b.SetCell(c, cell); break;
                    case 1: cell.Vis = TerrainFixture.Seen; cell.Terrain = (byte)random.Next(Tid.Count); b.SetCell(c, cell); break;
                    case 2: cell.Terrain = (byte)(cell.Terrain == Tid.Door ? Tid.OpenDoor : Tid.Door); b.SetCell(c, cell); break;
                    case 3:
                        var traps = new[] { new TerrainTrap { Cell = c, Color = (byte)(s % 8), Shape = (byte)(s % 7), Active = s % 2 == 0 } };
                        b.SetTraps(traps, 1); break;
                    default:
                        if (f.Overlays.Count > 0) { var o = f.Overlays[random.Next(f.Overlays.Count)]; if (s % 2 == 0) b.RemoveOverlay(o.Id); else b.SetOverlay(o); }
                        break;
                }
                rebuilt += b.DirtyCount;
                Rebuild(b, style, hash);
                var all = new ulong[chunks];
                b.MarkAll();
                Rebuild(b, style, all);
                for (int i = 0; i < chunks; i++) Assert.AreEqual(all[i], hash[i], "step " + s + " (kind " + s % 5 + ", cell " + c % f.Level.Width + "," + c / f.Level.Width + "), chunk " + i);
            }
            if (f.Overlays.Count == 0) Assert.Less(rebuilt, steps * 3);
            b.Dispose();
        }

        static void Rebuild(TerrainBuilder b, WallStyle style, ulong[] hash)
        {
            while (b.DirtyCount > 0)
            {
                Assert.IsTrue(b.Begin(0, 0, style, true));
                Assert.IsNull(b.Error, b.Error == null ? "" : b.Error.ToString());
                CollectionAssert.IsEmpty(b.Images.Missing);
                for (int i = 0; i < b.Count; i++) hash[b.ChunkAt(i)] = HashOf(b.MeshAt(i));
                b.End(false);
            }
        }

        // FAILS IF: the builder thread's result differs from building on the main thread, or it does not finish in 20 s.
        [Test]
        public void ThreadGivesTheSameGeometry()
        {
            var f = TerrainFixture.Read("s10_d17_b0");
            var hashes = new ulong[2][];
            for (int k = 0; k < 2; k++)
            {
                var b = new TerrainBuilder();
                b.Images.Put("environment/terrain_features.png", TerrainFixture.Load("environment/terrain_features.png"));
                b.Images.Put(f.Level.TilesPath, TerrainFixture.Load(f.Level.TilesPath));
                b.Reset(f.Level);
                for (int i = 0; i < f.Cells.Length; i++) b.SetCell(i, f.Cells[i]);
                hashes[k] = new ulong[b.ChunksX * b.ChunksY];
                if (k == 0) Rebuild(b, WallStyle.Vault, hashes[k]);
                else
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    while (b.DirtyCount > 0)
                    {
                        b.Begin(0, 0, WallStyle.Vault, false);
                        while (!b.Finished) { Assert.Less(clock.ElapsedMilliseconds, 20000); System.Threading.Thread.Sleep(0); }
                        for (int i = 0; i < b.Count; i++) hashes[k][b.ChunkAt(i)] = HashOf(b.MeshAt(i));
                        b.End(false);
                    }
                }
                b.Dispose();
            }
            CollectionAssert.AreEqual(hashes[0], hashes[1]);
        }

        // FAILS IF: a whole, fully explored level needs more than 200,000 triangles (half of DESIGN.md's budget, the rest is for actors,
        // effects and UI) or more than 100 draws even without culling, or a chunk does not fit 16-bit indices.
        [Test]
        public void WholeLevelsFitTheBudget([ValueSource(typeof(TerrainFixture), nameof(TerrainFixture.Files))] string level, [Values(WallStyle.Vault, WallStyle.CutLow)] WallStyle style)
        {
            var f = TerrainFixture.Read(level);
            int quads = 0, draws = 0, most = 0;
            for (int y = 0; y < f.Level.Height; y += TerrainBuilder.ChunkSize)
                for (int x = 0; x < f.Level.Width; x += TerrainBuilder.ChunkSize)
                {
                    var m = Mesh(f, style, x, y, x + TerrainBuilder.ChunkSize, y + TerrainBuilder.ChunkSize);
                    AssertSound(m, f.Level.Width, f.Level.Height, level);
                    foreach (var b in All(m)) { quads += b.Count / 4; if (b.Count > 0) draws++; most = Math.Max(most, b.Count); }
                }
            TestContext.WriteLine(level + " " + style + ": " + quads * 2 + " triangles, " + draws + " draws, largest buffer " + most + " vertices");
            Assert.Greater(quads, 300);
            Assert.Less(quads * 2, 200000);
            Assert.LessOrEqual(draws, 100);
            Assert.Less(most, 65536);
        }

        // FAILS IF: rebuilding a chunk that was built before allocates managed memory (hitches from garbage collection).
        [Test]
        public void RebuildingAllocatesNothing([Values("s10_d02_b0", "s10_d07_b0", "s10_d13_b1", "s10_d18_b0", "s10_d20_b0", "s10_d22_b0")] string level)
        {
            var g = new TerrainGrid();
            TerrainFixture.Read(level).Into(g);
            var m = new TerrainMesher(g, atlas); m.LevelChanged();
            var c = new TerrainChunkMesh();
            m.Build(c, 0, 0, 999, 999, WallStyle.Vault); m.Build(c, 0, 0, 999, 999, WallStyle.CutLow);
            Assert.That(() => m.Build(c, 0, 0, 999, 999, WallStyle.Vault), Is.Not.AllocatingGCMemory());
            Assert.That(() => m.Build(c, 0, 0, 999, 999, WallStyle.CutLow), Is.Not.AllocatingGCMemory());
        }

        static byte At(TerrainFogMap f, int tx, int ty, int channel = 0) { return f.Texels[(ty * f.TexW + tx) * 2 + channel]; }

        // FAILS IF: light reaches the border of an unseen cell, a visible cell is not fully bright, the dimming does not follow the
        // 2D game's alpha, mapped cells are not blue, or a change does not fade over several frames and then stop uploading.
        [Test]
        public void FogOfWarHidesAndFades()
        {
            var f = new TerrainFogMap();
            f.Reset(4, 3);
            const int D = TerrainGrid.Discoverable;
            f.Set(4, D | TerrainGrid.Visited | TerrainGrid.InFov, 0, true);
            f.Set(5, D | TerrainGrid.Visited, 0x77000000, true);
            f.Set(6, D | TerrainGrid.Mapped, 0x99193366, true);
            f.Set(7, TerrainGrid.Visited | TerrainGrid.InFov, 0, true); // not discoverable: the game never shows it
            Assert.IsTrue(f.Tick(.01f));
            Assert.AreEqual(255, At(f, 1, 3)); Assert.AreEqual(136, At(f, 3, 3)); Assert.AreEqual(102, At(f, 5, 3)); Assert.AreEqual(0, At(f, 7, 3));
            Assert.AreEqual(0, At(f, 1, 3, 1)); Assert.AreEqual(255, At(f, 5, 3, 1));
            Assert.AreEqual(136, At(f, 2, 3), "border of visible and visited takes the darker one");
            for (int x = 0; x < f.TexW; x++) { Assert.AreEqual(0, At(f, x, 2)); Assert.AreEqual(0, At(f, x, 4)); }
            Assert.IsFalse(f.Tick(.01f), "nothing changed, nothing to upload");
            f.Set(5, D | TerrainGrid.Visited | TerrainGrid.InFov, 0, false);
            Assert.IsTrue(f.Tick(1 / 72f));
            int first = At(f, 3, 3), frames = 1;
            Assert.Greater(first, 136); Assert.Less(first, 200);
            while (f.Fading) { Assert.IsTrue(f.Tick(1 / 72f)); Assert.Less(++frames, 40); }
            Assert.AreEqual(255, At(f, 3, 3));
            Assert.Greater(frames, 4);
            Assert.IsFalse(f.Tick(1 / 72f));
        }

        // Soft shadows inside a picture keep their own dark colour and may pass it on.
        static int Faintest(Color32[] px)
        {
            int d = 999;
            foreach (var c in px) if (c.a > 0) d = Math.Min(d, c.r + c.g + c.b);
            return d;
        }

        // FAILS IF: a smaller mip level loses or gains more than an eighth of the solid area of a cut out picture, or transparent
        // texels keep a colour that is not from the picture (dark outlines).
        [Test]
        public void SmallerPicturesKeepTheirShape([Range(0, 4)] int region)
        {
            string sheet = "environment/tiles_" + TerrainFixture.Regions[region] + ".png";
            foreach (int tile in new[] { Sheet.HighGrassOver, Sheet.FlatHighGrass, Sheet.RegionDecoOver })
            {
                var px = atlas.Tile(sheet, tile);
                var chain = TerrainMips.Chain(px, 16, TerrainMips.Levels);
                int solid = 0; int darkest = 999;
                foreach (var c in px) if (c.a >= 128) { solid++; darkest = Math.Min(darkest, c.r + c.g + c.b); }
                if (solid == 0 || solid == 256) continue;
                for (int i = 0; i < 256; i++) if (px[i].a == 0) Assert.GreaterOrEqual(chain[0][i].r + chain[0][i].g + chain[0][i].b, Math.Min(darkest, Faintest(px)) - 6);
                for (int l = 1; l < 3; l++)
                {
                    int n = 0;
                    foreach (var c in chain[l]) if (c.a >= 128) n++;
                    Assert.AreEqual(solid / 256f, n / (float)chain[l].Length, .13f, "tile " + tile + " level " + l);
                }
            }
        }
    }
}
