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
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.World
{
    /// <summary>The mesh and renderer of a square of cells. One submesh per material that is really used.</summary>
    public sealed class TerrainChunk
    {
        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4),
        };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        readonly GameObject go;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        int vertexRoom;
        bool wide;

        public int Quads { get; private set; }
        public int Submeshes { get; private set; }
        public Mesh Mesh { get { return mesh; } }

        public TerrainChunk(Transform parent, int layer)
        {
            go = new GameObject("Terrain chunk") { hideFlags = HideFlags.DontSave, layer = layer };
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Terrain chunk", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            renderer.enabled = false;
        }

        public void Hide() { renderer.enabled = false; Quads = Submeshes = 0; }

        public void Fill(TerrainChunkMesh m, TerrainMaterials materials)
        {
            int total = m.Solid.Count + m.Cutout.Count + m.Blend.Count + m.Water.Count;
            if (total == 0) { Hide(); return; }
            if (total > vertexRoom)
            {
                vertexRoom = (total + total / 4 + 3) & ~3;
                wide = vertexRoom > 65535;
                mesh.SetVertexBufferParams(vertexRoom, Layout);
                Indices(vertexRoom / 4);
            }
            Vector3 lo = new Vector3(1e9f, 1e9f, 1e9f), hi = -lo;
            int at = 0, part = 0, mask = 0;
            for (int k = 0; k < 4; k++)
            {
                var b = Buffer(m, k);
                if (b.Count == 0) continue;
                mesh.SetVertexBufferData(b.Vertices, 0, at, b.Count, 0, Quiet);
                Vector3 lo1 = new Vector3(1e9f, 1e9f, 1e9f), hi1 = -lo1;
                for (int i = 0; i < b.Count; i++)
                {
                    var p = b.Vertices[i].Position;
                    if (p.x < lo1.x) lo1.x = p.x; if (p.y < lo1.y) lo1.y = p.y; if (p.z < lo1.z) lo1.z = p.z;
                    if (p.x > hi1.x) hi1.x = p.x; if (p.y > hi1.y) hi1.y = p.y; if (p.z > hi1.z) hi1.z = p.z;
                }
                lo = Vector3.Min(lo, lo1); hi = Vector3.Max(hi, hi1);
                parts[part++] = new SubMeshDescriptor(at / 4 * 6, b.Count / 4 * 6)
                {
                    baseVertex = 0, firstVertex = at, vertexCount = b.Count, bounds = new Bounds((lo1 + hi1) * .5f, hi1 - lo1)
                };
                mask |= 1 << k;
                at += b.Count;
            }
            mesh.SetSubMeshes(parts, 0, part, Quiet);
            mesh.bounds = new Bounds((lo + hi) * .5f, hi - lo);
            renderer.sharedMaterials = materials.Set(mask);
            renderer.enabled = true;
            Quads = total / 4;
            Submeshes = part;
        }

        static readonly SubMeshDescriptor[] parts = new SubMeshDescriptor[4];

        static TerrainMeshBuffer Buffer(TerrainChunkMesh m, int k) { return k == 0 ? m.Solid : k == 1 ? m.Cutout : k == 2 ? m.Water : m.Blend; }

        // The same pattern for every quad, so it is written only when the mesh grows; submeshes are ranges of it.
        void Indices(int quads)
        {
            mesh.SetIndexBufferParams(quads * 6, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
            if (wide)
            {
                var idx = new NativeArray<int>(quads * 6, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                for (int q = 0, i = 0; q < quads; q++) for (int k = 0; k < 6; k++) idx[i++] = q * 4 + Corner(k);
                mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet);
                idx.Dispose();
            }
            else
            {
                var idx = new NativeArray<ushort>(quads * 6, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
                for (int q = 0, i = 0; q < quads; q++) for (int k = 0; k < 6; k++) idx[i++] = (ushort)(q * 4 + Corner(k));
                mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet);
                idx.Dispose();
            }
        }

        static int Corner(int k) { return k < 3 ? k : k == 3 ? 0 : k - 2; }

        public void Dispose() { TerrainTextures.Destroy(mesh); TerrainTextures.Destroy(go); }
    }

    /// <summary>The four materials all chunks share, and the arrays a renderer needs for every combination of them.</summary>
    public sealed class TerrainMaterials
    {
        public readonly Material Solid, Cutout, Water, Blend;
        readonly Material[][] sets = new Material[16][];

        static readonly int IdTiles = Shader.PropertyToID("_Tiles"), IdNormals = Shader.PropertyToID("_Normals"), IdFog = Shader.PropertyToID("_FogMap"),
            IdFogScale = Shader.PropertyToID("_FogScale"), IdWater = Shader.PropertyToID("_WaterMap"), IdLook = Shader.PropertyToID("_Look"),
            IdSky = Shader.PropertyToID("_Sky"), IdGround = Shader.PropertyToID("_Ground"), IdGrid = Shader.PropertyToID("_Grid");

        public TerrainMaterials(Func<string, Material> create)
        {
            Solid = create("SPDVR/Terrain/Solid"); Cutout = create("SPDVR/Terrain/Cutout");
            Water = create("SPDVR/Terrain/Water"); Blend = create("SPDVR/Terrain/Blend");
        }

        Material At(int k) { return k == 0 ? Solid : k == 1 ? Cutout : k == 2 ? Water : Blend; }

        public Material[] Set(int mask)
        {
            if (sets[mask] != null) return sets[mask];
            int n = 0;
            for (int k = 0; k < 4; k++) n += mask >> k & 1;
            var m = new Material[n];
            for (int k = 0, i = 0; k < 4; k++) if ((mask >> k & 1) != 0) m[i++] = At(k);
            return sets[mask] = m;
        }

        public void SetTextures(TerrainTextures t)
        {
            for (int k = 0; k < 4; k++) { At(k).SetTexture(IdTiles, t.Tiles); At(k).SetTexture(IdNormals, t.Normals); }
        }

        /// <summary>The fog map and how to get from cells to its texture coordinates.</summary>
        public void SetFog(Texture map, int w, int h)
        {
            // A texel's centre is (index + .5) / size and index = 2 * cells.
            var v = new Vector4(2f / (2 * w + 1), -2f / (2 * h + 1), .5f / (2 * w + 1), .5f / (2 * h + 1));
            for (int k = 0; k < 4; k++) { At(k).SetTexture(IdFog, map); At(k).SetVector(IdFogScale, v); }
        }

        public void SetWater(Texture t) { Water.SetTexture(IdWater, t); }

        public void SetMood(in TerrainMood m)
        {
            for (int k = 0; k < 4; k++)
            {
                At(k).SetVector(IdSky, m.Sky); At(k).SetVector(IdGround, m.Ground);
                At(k).SetVector(IdLook, new Vector4(m.LavaGlow, m.WaterSpeed, m.Wind, 0));
            }
        }

        public void SetGrid(float strength) { Solid.SetFloat(IdGrid, strength); }

        public void Dispose() { for (int k = 0; k < 4; k++) TerrainTextures.Destroy(At(k)); }
    }

    /// <summary>How a region answers to the light: tints for what faces up and down, multiplied with the scene's ambient light.</summary>
    public struct TerrainMood
    {
        public Vector4 Sky, Ground;
        public float LavaGlow, WaterSpeed, Wind;

        public static TerrainMood For(int region)
        {
            var m = new TerrainMood { WaterSpeed = 1, Wind = 1 };
            switch (region)
            {
                case TerrainRegion.Sewers: m.Sky = V(1.9f, 1.95f, 1.8f); m.Ground = V(1f, 1.1f, 1f); break;
                case TerrainRegion.Prison: m.Sky = V(1.8f, 1.8f, 1.9f); m.Ground = V(.95f, .95f, 1.1f); m.Wind = .7f; break;
                case TerrainRegion.Caves: m.Sky = V(1.9f, 1.85f, 1.8f); m.Ground = V(1.1f, 1f, .95f); break;
                case TerrainRegion.City: m.Sky = V(1.75f, 1.75f, 1.75f); m.Ground = V(1f, .97f, 1f); break;
                default: m.Sky = V(1.8f, 1.7f, 1.7f); m.Ground = V(1.5f, .9f, .8f); m.LavaGlow = 1; m.WaterSpeed = .6f; break;
            }
            return m;
        }

        static Vector4 V(float r, float g, float b) { return new Vector4(r, g, b, 0); }
    }
}
