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
    /// <summary>The atlas on the GPU: a texture array of tiles and one of their normals, both with full mip chains.</summary>
    public sealed class TerrainTextures : IDisposable
    {
        const int Size = TileAtlas.Size, Levels = TerrainMips.Levels;

        readonly TileAtlas atlas;
        public Texture2DArray Tiles { get; private set; }
        public Texture2DArray Normals { get; private set; }

        public TerrainTextures(TileAtlas atlas) { this.atlas = atlas; Allocate(256); }

        void Allocate(int slices)
        {
            Tiles = Make("Terrain tiles", slices, false);
            Normals = Make("Terrain normals", slices, true);
        }

        static Texture2DArray Make(string name, int slices, bool linear)
        {
            return new Texture2DArray(Size, Size, slices, TextureFormat.RGBA32, Levels, linear)
            {
                name = name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, anisoLevel = 1, hideFlags = HideFlags.DontSave
            };
        }

        /// <summary>Uploads tiles added since the last call. True when the texture objects were replaced by larger ones.</summary>
        public bool Upload()
        {
            if (atlas.FirstDirty >= atlas.Count) return false;
            bool grown = false;
            if (atlas.Count > Tiles.depth)
            {
                int n = Tiles.depth;
                while (n < atlas.Count) n *= 2;
                Dispose();
                Allocate(Mathf.Min(n, TileAtlas.Capacity));
                atlas.FirstDirty = 0;
                grown = true;
            }
            for (int s = atlas.FirstDirty; s < atlas.Count; s++)
            {
                var chain = atlas.Chain(s);
                for (int l = 0; l < Levels; l++)
                {
                    Tiles.SetPixelData(chain.Tiles[l], l, s);
                    Normals.SetPixelData(chain.Normals[l], l, s);
                }
            }
            atlas.FirstDirty = atlas.Count;
            Tiles.Apply(false, false);
            Normals.Apply(false, false);
            return grown;
        }

        /// <summary>A repeating picture with mip maps whose v runs down, for water.</summary>
        public static Texture2D Repeating(TileImage img, string name)
        {
            int levels = 1;
            while (img.Width >> levels > 0 && img.Height >> levels > 0) levels++;
            var t = new Texture2D(img.Width, img.Height, TextureFormat.RGBA32, levels, false)
            {
                name = name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave
            };
            var px = img.Pixels;
            t.SetPixelData(px, 0);
            if (img.Width == img.Height)
                for (int l = 1, size = img.Width; l < levels; l++, size /= 2) { px = TerrainMips.Half(px, size); t.SetPixelData(px, l); }
            t.Apply(img.Width != img.Height, true);
            return t;
        }

        public void Dispose()
        {
            Destroy(Tiles); Destroy(Normals);
            Tiles = null; Normals = null;
        }

        public static void Destroy(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
