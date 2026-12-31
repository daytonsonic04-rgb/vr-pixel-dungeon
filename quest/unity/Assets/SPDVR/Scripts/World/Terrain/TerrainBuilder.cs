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
using System.Threading;

namespace SPDVR.World
{
    /// <summary>Images the main thread has loaded. The builder thread only looks them up and notes what is missing.</summary>
    public sealed class TerrainImages : ITileImages
    {
        readonly Dictionary<string, TileImage> images = new Dictionary<string, TileImage>();
        readonly List<string> missing = new List<string>();

        public TileImage Get(string path)
        {
            TileImage i;
            if (images.TryGetValue(path, out i)) return i;
            if (!missing.Contains(path)) missing.Add(path);
            return null;
        }

        public bool Has(string path) { return images.ContainsKey(path); }

        /// <summary>A null image is remembered as unavailable and not asked for again.</summary>
        public void Put(string path, TileImage image) { images[path] = image; }

        /// <summary>Paths that were asked for and not found since the last call. Only while no batch is running.</summary>
        public List<string> Missing { get { return missing; } }
    }

    /// <summary>
    /// Turns the changing level into chunk geometry on a thread of its own, so that opening a door never costs a frame. The main
    /// thread changes <see cref="Live"/> freely; a batch works on a copy taken when it starts. No Unity objects in here.
    /// Main thread: Begin, wait until Finished, use Results, End.
    /// </summary>
    public sealed class TerrainBuilder : IDisposable
    {
        public const int ChunkSize = 12, MaxBatch = 4;

        public readonly TerrainGrid Live = new TerrainGrid();
        public readonly TerrainImages Images = new TerrainImages();
        public readonly TileAtlas Atlas;

        readonly TerrainGrid copy = new TerrainGrid();
        readonly TerrainMesher mesher;
        readonly TerrainChunkMesh[] meshes = new TerrainChunkMesh[MaxBatch];
        readonly int[] chunk = new int[MaxBatch];
        readonly AutoResetEvent go = new AutoResetEvent(false), done = new AutoResetEvent(false);
        Thread thread;
        volatile bool finished = true, stop;
        int count;
        WallStyle style;
        bool copyIsNew = true, overlaysChanged = true, trapsChanged = true;
        Exception error;

        bool[] dirty = new bool[0];
        int dirtyCount;
        public int ChunksX { get; private set; }
        public int ChunksY { get; private set; }
        public int DirtyCount { get { return dirtyCount; } }

        /// <summary>True between Begin and End.</summary>
        public bool Busy { get; private set; }
        public bool Finished { get { return finished; } }
        public int Count { get { return count; } }
        public int ChunkAt(int i) { return chunk[i]; }
        public TerrainChunkMesh MeshAt(int i) { return meshes[i]; }
        /// <summary>What went wrong in the last batch, or null.</summary>
        public Exception Error { get { return error; } }
        /// <summary>Milliseconds the last batch took.</summary>
        public double LastMs { get; private set; }

        public TerrainBuilder()
        {
            Atlas = new TileAtlas(Images);
            mesher = new TerrainMesher(copy, Atlas);
            for (int i = 0; i < MaxBatch; i++) meshes[i] = new TerrainChunkMesh();
        }

        // ------------------------------------------------------------------------------------------------ changes

        public void Reset(TerrainLevel level)
        {
            Live.Reset(level);
            ChunksX = (level.Width + ChunkSize - 1) / ChunkSize;
            ChunksY = (level.Height + ChunkSize - 1) / ChunkSize;
            int n = ChunksX * ChunksY;
            if (dirty.Length != n) dirty = new bool[n]; else Array.Clear(dirty, 0, n);
            dirtyCount = 0;
            copyIsNew = overlaysChanged = trapsChanged = true;
        }

        /// <summary>Takes over a cell; marks what has to be rebuilt if it looks different now.</summary>
        public void SetCell(int cell, TerrainCell c)
        {
            var old = Live.Cells[cell];
            Live.Cells[cell] = c;
            bool seen = TerrainGrid.IsSeen(c.Vis);
            if (seen == TerrainGrid.IsSeen(old.Vis) && (!seen || c.Terrain == old.Terrain && c.Variance == old.Variance)) return;
            Mark(cell % Live.W, cell / Live.W);
        }

        /// <summary>The look of a cell depends on its eight neighbours too.</summary>
        public void Mark(int x, int y) { Mark(x, y, x, y); }

        public void Mark(int x0, int y0, int x1, int y1)
        {
            x0 = Math.Max(0, x0 - 1) / ChunkSize; y0 = Math.Max(0, y0 - 1) / ChunkSize;
            x1 = Math.Min(Live.W - 1, x1 + 1) / ChunkSize; y1 = Math.Min(Live.H - 1, y1 + 1) / ChunkSize;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    MarkChunk(y * ChunksX + x);
        }

        void MarkChunk(int c)
        {
            if (dirty[c]) return;
            dirty[c] = true; dirtyCount++;
        }

        public void MarkAll() { for (int i = 0; i < dirty.Length; i++) MarkChunk(i); }

        public bool IsDirty(int c) { return dirty[c]; }

        public void SetTraps(TerrainTrap[] list, int n)
        {
            // Compare first: the message is resent whole when one trap goes off.
            for (int i = 0; i < n; i++)
            {
                TerrainTrap old;
                if (!Live.Trap(list[i].Cell, out old) || old.Active != list[i].Active || old.Color != list[i].Color || old.Shape != list[i].Shape)
                    Mark(list[i].Cell % Live.W, list[i].Cell / Live.W);
            }
            Live.MarkMissingTraps(list, n, this);
            Live.SetTraps(list, n);
            trapsChanged = true;
        }

        /// <summary>Adds a tilemap or replaces the one with the same id. Order of ids is drawing order.</summary>
        public void SetOverlay(TerrainOverlay o)
        {
            int i = Live.Overlays.FindIndex(e => e.Id == o.Id);
            if (i >= 0)
            {
                var old = Live.Overlays[i];
                if (Same(old, o)) return;
                Mark(old.X, old.Y, old.X + old.W - 1, old.Y + old.H - 1);
                Live.Overlays[i] = o;
            }
            else
            {
                int at = 0;
                while (at < Live.Overlays.Count && Live.Overlays[at].Id < o.Id) at++;
                Live.Overlays.Insert(at, o);
            }
            Mark(o.X, o.Y, o.X + o.W - 1, o.Y + o.H - 1);
            overlaysChanged = true;
        }

        static bool Same(TerrainOverlay a, TerrainOverlay b)
        {
            if (a.X != b.X || a.Y != b.Y || a.W != b.W || a.H != b.H || a.Layer != b.Layer || a.TexturePath != b.TexturePath
                || a.ClassName != b.ClassName || a.Alpha != b.Alpha || a.Data.Length != b.Data.Length) return false;
            for (int i = 0; i < a.Data.Length; i++) if (a.Data[i] != b.Data[i]) return false;
            return true;
        }

        public void RemoveOverlay(int id)
        {
            int i = Live.Overlays.FindIndex(e => e.Id == id);
            if (i < 0) return;
            var old = Live.Overlays[i];
            Live.Overlays.RemoveAt(i);
            Mark(old.X, old.Y, old.X + old.W - 1, old.Y + old.H - 1);
            overlaysChanged = true;
        }

        // ------------------------------------------------------------------------------------------------ building

        /// <summary>Starts on the dirty chunks nearest to a point given in cells. Wait: build here and now.</summary>
        public bool Begin(float nearX, float nearY, WallStyle wallStyle, bool wait)
        {
            if (Busy || dirtyCount == 0) return false;
            count = 0;
            while (count < MaxBatch && dirtyCount > 0)
            {
                int best = -1; float bestD = float.MaxValue;
                for (int i = 0; i < dirty.Length; i++)
                {
                    if (!dirty[i]) continue;
                    float dx = (i % ChunksX + .5f) * ChunkSize - nearX, dy = (i / ChunksX + .5f) * ChunkSize - nearY, d = dx * dx + dy * dy;
                    if (d < bestD) { bestD = d; best = i; }
                }
                dirty[best] = false; dirtyCount--;
                chunk[count++] = best;
            }
            style = wallStyle;
            TakeCopy();
            Busy = true;
            error = null;
            finished = false;
            if (wait) { Work(); finished = true; return true; }
            if (thread == null)
            {
                thread = new Thread(Loop) { IsBackground = true, Name = "Terrain builder", Priority = ThreadPriority.BelowNormal };
                thread.Start();
            }
            go.Set();
            return true;
        }

        void TakeCopy()
        {
            if (copyIsNew) { copy.Reset(Live.Level); mesher.LevelChanged(); }
            Array.Copy(Live.Cells, copy.Cells, Live.W * Live.H);
            if (copyIsNew || trapsChanged) copy.CopyTraps(Live);
            if (copyIsNew || overlaysChanged) { copy.Overlays.Clear(); copy.Overlays.AddRange(Live.Overlays); }
            copyIsNew = overlaysChanged = trapsChanged = false;
        }

        void Loop()
        {
            while (true)
            {
                go.WaitOne();
                if (stop) return;
                Work();
                finished = true;
                done.Set();
            }
        }

        readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();

        void Work()
        {
            clock.Restart();
            for (int i = 0; i < count; i++)
            {
                int x = chunk[i] % ChunksX * ChunkSize, y = chunk[i] / ChunksX * ChunkSize;
                try { mesher.Build(meshes[i], x, y, x + ChunkSize, y + ChunkSize, style); }
                catch (Exception e) { error = e; mesher.LevelChanged(); }
            }
            try { Atlas.Prepare(); } catch (Exception e) { error = e; }
            LastMs = clock.Elapsed.TotalMilliseconds;
        }

        /// <summary>Blocks until the running batch is finished; End must still be called.</summary>
        public void Join() { while (Busy && !finished) done.WaitOne(100); }

        /// <summary>
        /// Releases the results. If a picture was missing the batch is worthless: it is marked for building again, and the caller
        /// loads what <see cref="TerrainImages.Missing"/> lists.
        /// </summary>
        public void End(bool again)
        {
            if (again && !copyIsNew) for (int i = 0; i < count; i++) MarkChunk(chunk[i]);
            Busy = false;
            count = 0;
        }

        /// <summary>True when the level was replaced after the running batch began, so its results must be thrown away.</summary>
        public bool Outdated { get { return copyIsNew; } }

        public void Dispose()
        {
            Join();
            stop = true;
            go.Set();
            if (thread != null) thread.Join(1000);
            thread = null;
        }
    }
}
