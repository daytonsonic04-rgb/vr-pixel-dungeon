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
    /// <summary>
    /// The dungeon in the scene. Takes plain data, keeps the chunk meshes, the fog of war and the textures up to date.
    /// Everything is parented to the given root, whose local space is 1 unit per cell. Main thread only.
    /// </summary>
    public sealed class TerrainView : IDisposable
    {
        public readonly TerrainBuilder Builder = new TerrainBuilder();
        public readonly TerrainFogMap Fog = new TerrainFogMap();
        public readonly TerrainMaterials Materials;

        readonly TerrainTextures textures;
        readonly Func<string, TileImage> load;
        readonly Transform holder;
        readonly int layer;
        TerrainChunk[] chunks = new TerrainChunk[0];
        Texture2D fogTexture, waterTexture;
        string waterPath;
        WallStyle style = WallStyle.Vault;
        bool texturesNew = true, loaded, reported;

        /// <summary>Uploads per frame while the level is on screen; more while it is still appearing.</summary>
        const int UploadsPerFrame = 2;
        int nextUpload;

        /// <param name="create">Makes a material from a shader name.</param>
        /// <param name="load">Loads an original texture by asset path, or returns null if there is none.</param>
        public TerrainView(Transform root, Func<string, Material> create, Func<string, TileImage> load, int layer = 0)
        {
            this.load = load;
            this.layer = layer;
            holder = new GameObject("Terrain") { hideFlags = HideFlags.DontSave }.transform;
            holder.SetParent(root, false);
            Materials = new TerrainMaterials(create);
            textures = new TerrainTextures(Builder.Atlas);
        }

        /// <summary>True when nothing waits to be built or shown.</summary>
        public bool Settled { get { return Builder.DirtyCount == 0 && !Builder.Busy; } }

        public int Quads { get { int n = 0; foreach (var c in chunks) if (c != null) n += c.Quads; return n; } }
        public int Draws { get { int n = 0; foreach (var c in chunks) if (c != null) n += c.Submeshes; return n; } }

        public WallStyle Style
        {
            get { return style; }
            set { if (style == value) return; style = value; Builder.MarkAll(); }
        }

        /// <summary>Lines between the cells of the floor, 0 (off) to 1; the game's "visual grid" setting.</summary>
        public float Grid { set { Materials.SetGrid(value); } }

        // ------------------------------------------------------------------------------------------------ input

        /// <summary>
        /// A new level, all cells unseen. When it is the level already shown (the game resends it when a boss changes the map),
        /// the old geometry stays until the new one is ready.
        /// </summary>
        public void LoadLevel(TerrainLevel level)
        {
            var old = Builder.Live.Level;
            bool same = loaded && old.Depth == level.Depth && old.Branch == level.Branch && old.Width == level.Width && old.Height == level.Height;
            Finish();
            Builder.Reset(level);
            int n = Builder.ChunksX * Builder.ChunksY;
            if (chunks.Length < n) Array.Resize(ref chunks, n);
            if (same) Builder.MarkAll();
            else foreach (var c in chunks) if (c != null) c.Hide();
            Need("environment/terrain_features.png");
            Need(level.TilesPath);
            Fog.Reset(level.Width, level.Height);
            if (fogTexture == null || fogTexture.width != Fog.TexW || fogTexture.height != Fog.TexH)
            {
                TerrainTextures.Destroy(fogTexture);
                fogTexture = new Texture2D(Fog.TexW, Fog.TexH, TextureFormat.RG16, false, true)
                {
                    name = "Fog of war", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
                };
                Materials.SetFog(fogTexture, level.Width, level.Height);
            }
            if (waterPath != level.WaterPath && !string.IsNullOrEmpty(level.WaterPath))
            {
                var img = load(level.WaterPath);
                if (img != null)
                {
                    TerrainTextures.Destroy(waterTexture);
                    Materials.SetWater(waterTexture = TerrainTextures.Repeating(img, level.WaterPath));
                    waterPath = level.WaterPath;
                }
            }
            Materials.SetMood(TerrainMood.For(Builder.Live.Region));
            fresh = !same;
            loaded = true;
        }

        bool fresh; // the level has not been drawn yet: fog appears at once

        public void Unload()
        {
            Finish();
            loaded = false;
            Builder.Reset(new TerrainLevel());
            foreach (var c in chunks) if (c != null) c.Hide();
        }

        public void SetCell(int cell, TerrainCell c)
        {
            Builder.SetCell(cell, c);
            Fog.Set(cell, c.Vis, c.Fog, fresh);
        }

        public void SetTraps(TerrainTrap[] list, int count) { Builder.SetTraps(list, count); }

        public void SetOverlay(TerrainOverlay o) { Need(o.TexturePath); Builder.SetOverlay(o); }

        public void RemoveOverlay(int id) { Builder.RemoveOverlay(id); }

        /// <summary>
        /// Height of the surface somebody or something on a cell stands on, in cells: pedestals are raised, water is low.
        /// </summary>
        public float StandHeight(int cell)
        {
            var g = Builder.Live;
            if (!loaded || cell < 0 || cell >= g.W * g.H) return 0;
            int t = g.T(cell % g.W, cell / g.W);
            return t == Tid.Pedestal ? .25f : t == Tid.Alchemy ? .8f : Tid.IsWater(t) ? TerrainMesher.WaterLevel : 0;
        }

        // ------------------------------------------------------------------------------------------------ frame

        /// <summary>Call once per frame. The viewer's position in cells decides what is built first.</summary>
        public void Tick(float dt, Vector3 viewer)
        {
            if (!loaded) return;
            if (Fog.Tick(dt)) { fogTexture.SetPixelData(Fog.Texels, 0); fogTexture.Apply(false, false); }
            fresh = false;
            if (Builder.Busy) { if (Builder.Finished) Show(UploadsPerFrame); }
            if (!Builder.Busy) Builder.Begin(viewer.x, -viewer.z, style, false);
        }

        /// <summary>Builds everything that is waiting, now. For tests, pictures and while a loading screen covers the view.</summary>
        public void BuildAll()
        {
            if (!loaded) return;
            Finish();
            for (int guard = 0; Builder.DirtyCount > 0 && guard < 10000; guard++)
            {
                Builder.Begin(0, 0, style, true);
                Show(int.MaxValue);
            }
            if (Fog.Tick(10)) { fogTexture.SetPixelData(Fog.Texels, 0); fogTexture.Apply(false, false); }
        }

        void Finish()
        {
            if (!Builder.Busy) return;
            Builder.Join();
            Show(int.MaxValue);
        }

        // Moves finished chunks to the GPU, a few per frame.
        void Show(int most)
        {
            if (Builder.Error != null && !reported)
            {
                reported = true; // once: a broken cell would repeat it with every rebuild
                Debug.LogException(Builder.Error);
            }
            if (Builder.Outdated) { End(false); return; }
            if (Builder.Images.Missing.Count > 0)
            {
                foreach (var path in Builder.Images.Missing) Need(path);
                Builder.Images.Missing.Clear();
                End(true);
                return;
            }
            if (textures.Upload() || texturesNew) { Materials.SetTextures(textures); texturesNew = false; }
            for (int n = 0; nextUpload < Builder.Count && n < most; n++, nextUpload++)
            {
                int c = Builder.ChunkAt(nextUpload);
                if (chunks[c] == null) chunks[c] = new TerrainChunk(holder, layer);
                chunks[c].Fill(Builder.MeshAt(nextUpload), Materials);
            }
            if (nextUpload >= Builder.Count) End(false);
        }

        void End(bool again) { nextUpload = 0; Builder.End(again); }

        void Need(string path)
        {
            if (string.IsNullOrEmpty(path) || Builder.Images.Has(path)) return;
            // The builder thread reads the dictionary, so it must rest while it changes.
            if (Builder.Busy) Builder.Join();
            var img = load(path);
            if (img == null) Debug.LogWarning("Terrain picture not available: " + path);
            Builder.Images.Put(path, img);
        }

        public void Dispose()
        {
            Builder.Dispose();
            foreach (var c in chunks) if (c != null) c.Dispose();
            chunks = new TerrainChunk[0];
            textures.Dispose();
            Materials.Dispose();
            TerrainTextures.Destroy(fogTexture);
            TerrainTextures.Destroy(waterTexture);
            TerrainTextures.Destroy(holder.gameObject);
        }
    }
}
