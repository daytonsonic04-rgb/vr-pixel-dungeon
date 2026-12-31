/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */


using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.World
{
    /// <summary>Where characters and things stand; see <see cref="TerrainView.StandHeight"/>.</summary>
    public interface ITerrain
    {
        /// <summary>Height of a cell's surface in cells, 0 for plain floor.</summary>
        float StandHeight(int cell);
        /// <summary>Lines between cells, 0 to 1.</summary>
        float Grid { set; }
        /// <summary>True when all known cells have their final geometry.</summary>
        bool Settled { get; }
    }

    /// <summary>Feeds the game state to <see cref="TerrainView"/>.</summary>
    public sealed class TerrainSystem : GameSystem, ITerrain
    {
        IWorldSpace world;
        IRig rig;
        TerrainView view;
        LevelState shown;
        TerrainTrap[] traps = new TerrainTrap[64];
        readonly List<int> gone = new List<int>();
        readonly Dictionary<int, CustomTilemap> overlays = new Dictionary<int, CustomTilemap>();
        readonly HashSet<string> warned = new HashSet<string>();

        public TerrainView View { get { return view; } }

        public override void Init()
        {
            Ctx.Provide<ITerrain>(this);
            State.Reset.Add(Forget);
            State.LevelChanged.Add(OnLevel);
            State.CellsChanged.Add(OnCells);
            State.CustomTilesChanged.Add(OnCustomTiles);
            State.TrapsChanged.Add(OnTraps);
        }

        public override void Start()
        {
            world = Ctx.Get<IWorldSpace>();
            rig = Ctx.Get<IRig>();
            view = new TerrainView(world.Root, s => App.Materials.Create(s), LoadImage);
            world.ModeChanged.Add(SetStyle);
            SetStyle();
            if (State.Level != null) OnLevel(State.Level);
        }

        public override void Dispose() { if (view != null) view.Dispose(); view = null; }

        void SetStyle() { view.Style = world.Mode == ViewMode.Diorama ? WallStyle.CutLow : WallStyle.Vault; }

        void Forget() { shown = null; overlays.Clear(); if (view != null) view.Unload(); }

        void OnLevel(LevelState l)
        {
            if (view == null) return;
            if (l == null) { Forget(); return; }
            shown = l;
            overlays.Clear();
            view.LoadLevel(new TerrainLevel
            {
                Serial = l.Serial, Depth = l.Depth, Branch = l.Branch, Width = l.Width, Height = l.Height, Entrance = l.Entrance, Exit = l.Exit,
                LevelClass = l.ClassName, TilesPath = l.TilesTexture, WaterPath = l.WaterTexture
            });
            for (int c = 0; c < l.Length; c++) Put(l, c);
            OnCustomTiles();
            OnTraps();
        }

        void OnCells(List<int> cells)
        {
            var l = State.Level;
            if (view == null || l == null || l != shown) return;
            for (int i = 0; i < cells.Count; i++) if (l.Valid(cells[i])) Put(l, cells[i]);
        }

        void Put(LevelState l, int c)
        {
            view.SetCell(c, new TerrainCell { Terrain = l.Terrain[c], Vis = (byte)l.Flags[c], Variance = l.Variance[c], Fog = l.Fog[c] });
        }

        void OnCustomTiles()
        {
            if (view == null || shown == null) return;
            gone.Clear();
            foreach (var o in overlays) if (!State.CustomTiles.ContainsKey(o.Key)) gone.Add(o.Key);
            for (int i = 0; i < gone.Count; i++) { overlays.Remove(gone[i]); view.RemoveOverlay(gone[i]); }
            foreach (var e in State.CustomTiles)
            {
                var m = e.Value;
                var t = Ctx.Textures.Get(m.TexId);
                if (t == null || t.Path == null)
                {
                    if (warned.Add(m.ClassName)) Debug.LogWarning("Custom tiles " + m.ClassName + " have no texture file");
                    continue;
                }
                overlays[e.Key] = m;
                view.SetOverlay(new TerrainOverlay
                {
                    Id = m.Id, Layer = (byte)m.Layer, ClassName = m.ClassName, TexturePath = t.Path, X = m.X, Y = m.Y, W = m.W, H = m.H,
                    Data = m.Data
                });
            }
        }

        void OnTraps()
        {
            if (view == null || shown == null) return;
            if (traps.Length < State.Traps.Count) traps = new TerrainTrap[State.Traps.Count * 2];
            int n = 0;
            for (int i = 0; i < State.Traps.Count; i++)
            {
                var t = State.Traps[i];
                if (shown.Valid(t.Cell)) traps[n++] = new TerrainTrap { Cell = t.Cell, Color = t.Color, Shape = t.Shape, Active = t.Active };
            }
            view.SetTraps(traps, n);
        }

        public override void Update(float dt)
        {
            if (view == null || shown == null) return;
            view.Tick(dt, world.Root.InverseTransformPoint(rig.Camera.transform.position));
        }

        public float StandHeight(int cell) { return view != null ? view.StandHeight(cell) : 0; }
        public float Grid { set { if (view != null) view.Grid = value; } }
        public bool Settled { get { return view != null && view.Settled; } }

        TileImage LoadImage(string path)
        {
            var t = Ctx.Textures.Load(path);
            return t.Ok ? FromTexture(t.Tex) : null;
        }

        /// <summary>Turns Unity's bottom-up pixels round.</summary>
        public static TileImage FromTexture(Texture2D t)
        {
            var raw = t.GetPixels32();
            int w = t.width, h = t.height;
            var px = new Color32[raw.Length];
            for (int y = 0; y < h; y++) System.Array.Copy(raw, (h - 1 - y) * w, px, y * w, w);
            return new TileImage(w, h, px);
        }
    }
}
