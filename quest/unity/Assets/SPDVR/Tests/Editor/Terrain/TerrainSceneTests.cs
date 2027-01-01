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
using System.IO;
using NUnit.Framework;
using SPDVR.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using Range = NUnit.Framework.RangeAttribute;

namespace SPDVR.Tests.World
{
    /// <summary>Draws terrain with the real shaders. Needs a graphics device; -nographics runs skip these.</summary>
    public sealed class TerrainStage : IDisposable
    {
        public readonly TerrainView View;
        public readonly Camera Camera;
        public readonly Transform Root;
        readonly GameObject[] made = new GameObject[3];
        readonly Light hero;
        readonly AmbientMode mode; readonly Color ambient; readonly bool fog;
        public readonly float Cell;

        public TerrainStage(float cell = 1)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics device");
            Cell = cell;
            mode = RenderSettings.ambientMode; ambient = RenderSettings.ambientLight; fog = RenderSettings.fog;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.42f, .42f, .44f); RenderSettings.fog = false;
            Root = (made[0] = new GameObject("World")).transform;
            Root.localScale = Vector3.one * cell;
            View = new TerrainView(Root, Create, TerrainFixture.Load);
            Camera = (made[1] = new GameObject("Camera")).AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = Color.black; Camera.nearClipPlane = .02f * cell; Camera.farClipPlane = 200; Camera.enabled = false;
            hero = (made[2] = new GameObject("Hero light")).AddComponent<Light>();
            hero.type = LightType.Point; hero.shadows = LightShadows.None; hero.renderMode = LightRenderMode.ForcePixel;
        }

        static Material Create(string shader)
        {
            var m = App.Materials.Create(shader);
            Assert.IsNotNull(m.shader); Assert.AreEqual(shader, m.shader.name);
            return m;
        }

        /// <summary>The lighting the Fx area sets: flat ambient, and a point light of the hero's with range 7 cells.</summary>
        public void Light(Vector3 at, float power = .85f, float radius = 7)
        {
            hero.transform.position = Root.TransformPoint(at);
            hero.color = new Color(1, .88f, .72f); hero.range = radius * Cell; hero.intensity = power * 1.1f * Cell * Cell;
        }

        public void Mood(Color c) { RenderSettings.ambientLight = c; }

        public Color32[] Shoot(Vector3 at, float yaw, float pitch, float fov, int w, int h, string save = null)
        {
            Camera.transform.position = Root.TransformPoint(at);
            Camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            Camera.fieldOfView = fov;
            var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, RenderTextureFormat.ARGB32, 24) { sRGB = true, msaaSamples = 4 });
            Camera.targetTexture = rt;
            Camera.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = old;
            Camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels32();
            if (save != null && Folder != null) { Directory.CreateDirectory(Folder); File.WriteAllBytes(Path.Combine(Folder, save + ".png"), t.EncodeToPNG()); }
            Object.DestroyImmediate(t);
            return px;
        }

        /// <summary>Set SPDVR_TERRAIN_OUT to keep the pictures.</summary>
        public static string Folder { get { return Environment.GetEnvironmentVariable("SPDVR_TERRAIN_OUT"); } }

        public static float Brightness(Color32[] px, int w, int x0, int y0, int x1, int y1)
        {
            float s = 0;
            for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { var c = px[y * w + x]; s += c.r + c.g + c.b; }
            return s / (3 * (x1 - x0) * (y1 - y0));
        }

        public void Dispose()
        {
            View.Dispose();
            foreach (var o in made) Object.DestroyImmediate(o);
            RenderSettings.ambientMode = mode; RenderSettings.ambientLight = ambient; RenderSettings.fog = fog;
        }
    }

    public sealed class TerrainSceneTests
    {
        // FAILS IF: a shader has compile errors, or is found under another name than its path.
        [Test]
        public void ShadersCompile([Values("Solid", "Cutout", "Water", "Blend")] string name)
        {
            var s = App.Materials.Find("SPDVR/Terrain/" + name);
            Assert.IsNotNull(s);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("no graphics device");
            var m = new Material(s);
            for (int k = 0; k < 4; k++)
            {
                if ((k & 1) != 0) m.EnableKeyword("_ADDITIONAL_LIGHTS"); else m.DisableKeyword("_ADDITIONAL_LIGHTS");
                if ((k & 2) != 0) m.EnableKeyword("FOG_LINEAR"); else m.DisableKeyword("FOG_LINEAR");
                UnityEditor.ShaderUtil.CompilePass(m, 0, true);
            }
            foreach (var e in UnityEditor.ShaderUtil.GetShaderMessages(s))
                Assert.AreNotEqual(UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error, e.severity, e.message + " line " + e.line);
            Assert.IsTrue(s.isSupported);
            Object.DestroyImmediate(m);
        }

        // FAILS IF: visible floor is drawn black or burnt out, explored floor is not clearly darker than visible floor but still
        // readable, or anything at all is drawn where the level is unseen.
        [Test]
        public void FogOfWarOnScreen([Range(0, 4)] int region)
        {
            using (var s = new TerrainStage())
            {
                var f = TerrainFixture.Room(region, Tid.Empty);
                for (int i = 0; i < 81; i++)
                {
                    int x = i % 9;
                    if (x == 5 || x == 4) { f.Cells[i].Vis = TerrainGrid.Discoverable | TerrainGrid.Visited; f.Cells[i].Fog = 0x99000000; }
                    if (x > 5) f.Cells[i].Vis = TerrainGrid.Discoverable;
                }
                f.Into(s.View);
                s.View.Style = WallStyle.CutLow; // high walls lean outwards in a picture from straight above
                s.View.BuildAll();
                s.Light(new Vector3(4.5f, 40, -4.5f), 0);
                var px = s.Shoot(new Vector3(4.5f, 6, -4.5f), 0, 90, 74, 256, 256, "fog" + region); // 9 cells across: 28 px each
                float seen = TerrainStage.Brightness(px, 256, 64, 80, 106, 170), visited = TerrainStage.Brightness(px, 256, 120, 80, 160, 170),
                    unseen = TerrainStage.Brightness(px, 256, 180, 10, 250, 246);
                TestContext.WriteLine("visible " + seen + " visited " + visited + " unseen " + unseen);
                Assert.That(seen, NUnit.Framework.Is.InRange(25f, 200f));
                Assert.Less(visited, seen * .75f); Assert.Greater(visited, seen * .2f);
                Assert.AreEqual(0, unseen, .01f);
            }
        }

        /// <summary>The two doors of such a room with a wall on either side.</summary>
        static TerrainFixture InWall(int region, int id)
        {
            var f = TerrainFixture.Room(region, id);
            foreach (int c in new[] { 2 * 9 + 3, 2 * 9 + 5, 3 * 9 + 2, 5 * 9 + 2 }) f.Cells[c].Terrain = (byte)Tid.Wall;
            return f;
        }

        // FAILS IF: a red wall behind a closed crystal door does not show through its leaf and its lock, from either side and in either
        // direction, or shows as if there were no door, or the leaf is not blue, or a locked door lets any of it through.
        [Test]
        public void CrystalDoorsAreSeenThrough([Values(0, 2, 4)] int region, [Values(false, true)] bool sideways, [Values(false, true)] bool behind)
        {
            using (var s = new TerrainStage())
            {
                var red = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.color = Color.red;
                red.GetComponent<Renderer>().sharedMaterial = m;
                red.transform.SetParent(s.Root, false);
                float d = behind ? -1 : 1; // the doors are in the cells 4,2 and 2,4; he looks at one from inside the room, or out of the passage
                var door = sideways ? new Vector3(2.5f, .42f, -4.5f) : new Vector3(4.5f, .42f, -2.5f);
                var way = sideways ? new Vector3(-d, 0, 0) : new Vector3(0, 0, d);
                red.transform.localPosition = door + way * .8f; red.transform.localScale = new Vector3(.9f, .9f, .9f);
                var px = new Color32[3][];
                int k = 0;
                foreach (int id in new[] { Tid.CrystalDoor, Tid.LockedDoor })
                {
                    InWall(region, id).Into(s.View); s.View.BuildAll();
                    s.Light(door - way * .8f + Vector3.up * .3f);
                    px[k++] = s.Shoot(door - way * .9f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0, 60, 256, 256, "door" + id + region + sideways + behind);
                }
                red.SetActive(false);
                InWall(region, Tid.CrystalDoor).Into(s.View); s.View.BuildAll();
                px[2] = s.Shoot(door - way * .9f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0, 60, 256, 256);
                // the left part of the leaf, and the middle with the lock
                foreach (int x in new[] { 74, 128 })
                {
                    float Red(Color32[] p) { float n = 0; for (int j = 90; j < 140; j++) for (int i = -6; i < 6; i++) n += p[j * 256 + x + i].r; return n / 600; }
                    float with = Red(px[0]), without = Red(px[2]), locked = Red(px[1]);
                    TestContext.WriteLine("at " + x + ": red " + with + ", without " + without + ", locked door " + locked);
                    Assert.Greater(with - without, 40, "nothing shines through at " + x); Assert.Less(with, 245, "no door at " + x);
                }
                var c = px[2][120 * 256 + 74];
                Assert.Greater(c.b, c.r + 10, "not blue: " + c);
                int clear = 0;
                for (int j = 90; j < 140; j++) for (int i = 70; i < 186; i++) { var p = px[1][j * 256 + i]; if (p.r > 200 && p.g < 30 && p.b < 30) clear++; }
                Assert.AreEqual(0, clear, "a locked door is seen through");
                UnityEngine.Object.DestroyImmediate(m);
            }
        }

        // FAILS IF: one pixel differs between a secret door and a wall seen by the same eyes.
        [Test]
        public void SecretDoorOnScreen([Range(0, 4)] int region)
        {
            Color32[] a, b;
            using (var s = new TerrainStage())
            {
                s.Light(new Vector3(4.5f, 1.1f, -5.5f));
                TerrainFixture.Room(region, Tid.SecretDoor).Into(s.View); s.View.BuildAll(); a = s.Shoot(new Vector3(4.5f, .82f, -5.5f), 0, 5, 75, 256, 256);
                TerrainFixture.Room(region, Tid.Wall).Into(s.View); s.View.BuildAll(); b = s.Shoot(new Vector3(4.5f, .82f, -5.5f), 0, 5, 75, 256, 256);
            }
            Assert.Greater(TerrainStage.Brightness(a, 256, 0, 0, 256, 256), 10, "the picture is empty");
            for (int i = 0; i < a.Length; i++) Assert.AreEqual(a[i], b[i], "pixel " + i % 256 + "," + i / 256);
        }

        // FAILS IF: the rim of the well under a broken floor is not about half way down the chasm, where one sees it from the edge.
        [Test]
        public void TheHiddenWellIsHalfWayDown()
        {
            var f = TerrainFixture.Room(0, Tid.Chasm);
            for (int y = 3; y <= 5; y++) for (int x = 3; x <= 5; x++) f.Cells[y * 9 + x].Terrain = (byte)Tid.Chasm;
            f.Overlays.Add(new TerrainOverlay { Id = 1, ClassName = "HiddenWell", TexturePath = "environment/custom_tiles/weak_floor.png", X = 4, Y = 4, W = 1, H = 1, Data = new short[] { 0 } });
            float Top(bool well)
            {
                var g = new TerrainGrid();
                f.Into(g);
                if (!well) g.Overlays.Clear();
                var mesher = new TerrainMesher(g, new TileAtlas(new TerrainFixture.Images()));
                mesher.LevelChanged();
                var mesh = new TerrainChunkMesh();
                mesher.Build(mesh, 0, 0, 999, 999, WallStyle.Full);
                float top = -99;
                for (int i = 0; i < mesh.Solid.Count; i++)
                {
                    var p = mesh.Solid.Vertices[i].Position - new Vector3(4.5f, 0, -4.5f);
                    if (Mathf.Abs(p.x) < .47f && Mathf.Abs(p.z) < .47f) top = Mathf.Max(top, p.y);
                }
                return top;
            }
            Assert.Less(Top(false), -2, "this check sees something else");
            Assert.That(Top(true), Is.InRange(-1.25f, -.7f));
        }

        // FAILS IF: the banners of the vault or of the city boss contain the half transparent black shadow that the 2D pictures have
        // behind the cloth (it was drawn as solid black blocks), or no banner is built at all.
        [Test]
        public void BannersHaveNoBlackBlocks([Values("s10_d17_b1", "s10_d20_b0")] string level)
        {
            const string quest = "environment/custom_tiles/city_quest.png", boss = "environment/custom_tiles/city_boss.png";
            var atlas = new TileAtlas(new TerrainFixture.Images());
            var banner = new System.Collections.Generic.HashSet<int>
                { atlas.Slice(quest, 80), atlas.Slice(quest, 81), atlas.Slice(quest, 82), atlas.Slice(boss, 55), atlas.Slice(boss, 63) };
            var g = new TerrainGrid();
            TerrainFixture.Read(level).Into(g);
            var mesher = new TerrainMesher(g, atlas);
            mesher.LevelChanged();
            var mesh = new TerrainChunkMesh();
            mesher.Build(mesh, 0, 0, 999, 999, WallStyle.Vault);
            int quads = 0;
            for (int i = 0; i + 3 < mesh.Solid.Count; i += 4)
            {
                int slice = (int)Mathf.HalfToFloat(mesh.Solid.Vertices[i].Slice);
                if (!banner.Contains(slice)) continue;
                float u = 0, v = 0;
                for (int k = 0; k < 4; k++) { u += Mathf.HalfToFloat(mesh.Solid.Vertices[i + k].U) * 4; v += Mathf.HalfToFloat(mesh.Solid.Vertices[i + k].V) * 4; }
                var c = atlas.Pixels(slice)[Mathf.Clamp((int)v, 0, 15) * 16 + Mathf.Clamp((int)u, 0, 15)];
                Assert.GreaterOrEqual(c.a, 200, "shadow in a banner at pixel " + (int)u + "," + (int)v);
                quads++;
            }
            Assert.Greater(quads, 0, "no banner");
        }

        // FAILS IF: a closed door of the vault's last room, set into a wall that runs north and south, has no leaf with the picture that the
        // same door has in the other direction (city_quest tile 146), before it is locked, or afterwards when both are open to pass.
        [Test]
        public void SidewaysDoorsOfTheLastVaultRoomAreDark()
        {
            var atlas = new TileAtlas(new TerrainFixture.Images());
            int dark = atlas.Slice("environment/custom_tiles/city_quest.png", 146);
            var g = new TerrainGrid();
            TerrainFixture.Read("s10_d17_b1").Into(g);
            Assert.AreEqual(Tid.Door, g.T(25, 11), "the entry door of this level");
            var mesher = new TerrainMesher(g, atlas);
            mesher.LevelChanged();
            foreach (int x in new[] { 25, 37 })
            {
                var mesh = new TerrainChunkMesh();
                mesher.Build(mesh, x, 11, x + 1, 12, WallStyle.Vault);
                int quads = 0;
                for (int i = 0; i + 3 < mesh.Solid.Count; i += 4) if ((int)Mathf.HalfToFloat(mesh.Solid.Vertices[i].Slice) == dark) quads++;
                Assert.Greater(quads, 0, "door at " + x);
            }
        }

        // FAILS IF: the stairs that open when Yog is defeated are only a flat, dark floor.
        [Test]
        public void YogsExitHasStairs()
        {
            var f = TerrainFixture.Read("s10_d25_b0");
            int exit = 16 + 9 * f.Level.Width; // HallsBossLevel: width / 2, ROOM_TOP + 1
            f.Cells[exit].Terrain = (byte)Tid.Exit;
            var g = new TerrainGrid();
            f.Into(g);
            var mesher = new TerrainMesher(g, new TileAtlas(new TerrainFixture.Images()));
            mesher.LevelChanged();
            var mesh = new TerrainChunkMesh();
            mesher.Build(mesh, 16, 9, 17, 10, WallStyle.Vault);
            float low = 0;
            for (int i = 0; i < mesh.Solid.Count; i++) low = Mathf.Min(low, mesh.Solid.Vertices[i].Position.y);
            Assert.Less(low, -1f);
        }

        // FAILS IF: water stands still, or a floor moves.
        // (Time stands still in edit mode, so the shader's clock is set by hand.)
        [Test]
        public void WaterMoves()
        {
            using (var s = new TerrainStage())
            {
                s.Light(new Vector3(4.5f, 2, -4.5f));
                foreach (int id in new[] { Tid.Water, Tid.Empty })
                {
                    TerrainFixture.Room(0, id).Into(s.View); s.View.BuildAll();
                    var a = s.Shoot(new Vector3(4.5f, 3, -4.5f), 0, 90, 60, 128, 128);
                    int changed = 0;
                    var old = Shader.GetGlobalVector("_TimeParameters");
                    // Drift alone moves by less than a texel; the scroll must show after one second.
                    s.View.Materials.SetMood(new TerrainMood { Sky = Vector4.one * 1.9f, Ground = Vector4.one, WaterSpeed = 37, Wind = 1 });
                    var b = s.Shoot(new Vector3(4.5f, 3, -4.5f), 0, 90, 60, 128, 128);
                    s.View.Materials.SetMood(TerrainMood.For(0));
                    for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 12) changed++;
                    TestContext.WriteLine("terrain " + id + ": " + changed + " pixels changed; time " + old);
                    if (id == Tid.Water) Assert.Greater(changed, 200); else Assert.Less(changed, a.Length / 50);
                }
            }
        }

        // FAILS IF: a settled level still allocates, rebuilds or uploads when nothing changes, or opening one door rebuilds more
        // than 4 chunks, or its result never arrives.
        [Test]
        public void SteadyStateIsQuiet()
        {
            using (var s = new TerrainStage())
            {
                var f = TerrainFixture.Read("s10_d02_b0");
                f.Into(s.View); s.View.BuildAll();
                Assert.IsTrue(s.View.Settled);
                s.View.Tick(1 / 72f, Vector3.zero);
                Assert.That(() => { for (int i = 0; i < 50; i++) s.View.Tick(1 / 72f, Vector3.zero); }, Is.Not.AllocatingGCMemory());
                int door = Array.FindIndex(f.Cells, c => c.Terrain == Tid.Door);
                Assert.Greater(door, 0);
                var cell = f.Cells[door];
                foreach (int t in new[] { Tid.OpenDoor, Tid.Door, Tid.OpenDoor })
                {
                    cell.Terrain = (byte)t;
                    s.View.SetCell(door, cell);
                    Assert.That(s.View.Builder.DirtyCount, NUnit.Framework.Is.InRange(1, 4));
                    int frames = 0;
                    while (!s.View.Settled) { s.View.Tick(1 / 72f, Vector3.zero); System.Threading.Thread.Sleep(2); Assert.Less(++frames, 500); }
                }
                // The same change once more: buffers are large enough now, so showing it must not allocate either.
                cell.Terrain = (byte)Tid.Door;
                s.View.SetCell(door, cell);
                Assert.That(() =>
                {
                    for (int i = 0; i < 500 && !s.View.Settled; i++) { s.View.Tick(1 / 72f, Vector3.zero); System.Threading.Thread.Sleep(2); }
                }, Is.Not.AllocatingGCMemory());
                Assert.IsTrue(s.View.Settled);
            }
        }

        // FAILS IF: the slowest main thread step (uploading two chunks) takes more than 3 ms on this Mac, or building a dirty chunk on
        // the thread takes more than 20 ms on average. A headset is slower; these limits only catch gross mistakes.
        [Test, Explicit("speed on the Mac says nothing about the headset")]
        public void FramesStayShort([Values("s10_d02_b0", "s10_d13_b1", "s10_d22_b0")] string level)
        {
            using (var s = new TerrainStage())
            {
                TerrainFixture.Read(level).Into(s.View); s.View.BuildAll();
                s.View.Builder.MarkAll();
                double worst = 0, build = 0; int batches = 0, built = 0, chunks = s.View.Builder.DirtyCount;
                var clock = new System.Diagnostics.Stopwatch();
                while (!s.View.Settled)
                {
                    bool wasBusy = s.View.Builder.Busy, done = wasBusy && s.View.Builder.Finished;
                    clock.Restart(); s.View.Tick(1 / 72f, Vector3.zero); worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds);
                    if (done) { batches++; }
                    if (!wasBusy || !s.View.Builder.Busy) { }
                    System.Threading.Thread.Sleep(1);
                    if (s.View.Builder.Finished && s.View.Builder.Busy && built < batches + 1) { build += s.View.Builder.LastMs; built = batches + 1; }
                }
                TestContext.WriteLine(level + ": worst frame step " + worst.ToString("0.00") + " ms, about " + (build / chunks).ToString("0.00") + " ms of thread time per chunk, "
                    + chunks + " chunks, " + s.View.Quads * 2 + " triangles, " + s.View.Draws + " draws, " + s.View.Builder.Atlas.Count + " tiles");
                Assert.Less(worst, 3); Assert.Less(build / chunks, 20);
            }
        }
    }
}
