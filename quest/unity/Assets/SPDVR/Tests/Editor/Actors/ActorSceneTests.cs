// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SPDVR.Actors;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace SPDVR.Tests.Actors {

/// A small level with characters and things in it, without a running game.
sealed class Stage : IDisposable {
	public readonly GameState State = new GameState();
	public readonly GameTextures Textures = new GameTextures();
	public readonly Transform Root;
	public readonly ActorScene Scene;
	public readonly Camera Camera;
	readonly List<Object> made = new List<Object>();
	readonly Dictionary<string, int> ids = new Dictionary<string, int>();
	readonly AmbientMode mode; readonly Color ambient;
	int nextId = 100;
	public ActorViewer Viewer;

	public Stage(int w, int h, float cell = 1) {
		mode = RenderSettings.ambientMode; ambient = RenderSettings.ambientLight;
		RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.48f);
		var l = new LevelState { Width = w, Height = h, Terrain = new byte[w * h], Flags = new CellFlags[w * h], Fog = new uint[w * h] };
		for (int i = 0; i < w * h; i++) { l.Terrain[i] = 1; l.Flags[i] = CellFlags.Visited | CellFlags.InFov | CellFlags.Passable; }
		Set("Level", l);
		Root = Make("Stage").transform; Root.localScale = Vector3.one * cell;
		var floor = GameObject.CreatePrimitive(PrimitiveType.Quad); made.Add(floor);
		floor.transform.SetParent(Root, false); floor.transform.localPosition = new Vector3(w / 2f, 0, -h / 2f);
		floor.transform.localRotation = Quaternion.Euler(90, 0, 0); floor.transform.localScale = new Vector3(w, h, 1);
		var fm = new Material(Shader.Find("Universal Render Pipeline/Lit")); made.Add(fm);
		fm.color = new Color(0.36f, 0.36f, 0.33f); fm.SetFloat("_Smoothness", 0);
		floor.GetComponent<MeshRenderer>().sharedMaterial = fm;
		var sun = Make("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 0.9f; sun.color = new Color(1, 0.93f, 0.8f);
		sun.transform.rotation = Quaternion.Euler(50, 30, 0);
		Textures.Load("sprites/items.png"); Textures.Load("environment/terrain_features.png");
		Scene = new ActorScene(Textures, Root);
		Camera = Make("Camera").AddComponent<Camera>();
		Camera.clearFlags = CameraClearFlags.SolidColor; Camera.backgroundColor = new Color(0.1f, 0.11f, 0.14f); Camera.nearClipPlane = 0.02f; Camera.enabled = false;
		Viewer = new ActorViewer { Alpha = 1, FirstPerson = true, Dt = 1 / 72f };
	}

	GameObject Make(string n) { var o = new GameObject(n); made.Add(o); return o; }
	public void Set(string property, object v) => typeof(GameState).GetProperty(property).SetValue(State, v);

	public int Tex(string path) {
		if (ids.TryGetValue(path, out int id)) return id;
		var t = Textures.Load(path); // an error or warning in the log fails the test
		Assert.IsTrue(t.Ok, path);
		typeof(GameTextures).GetMethod("SetAsset", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Textures, new object[] { id = ids.Count + 1, path, t.Width, t.Height });
		return ids[path] = id;
	}

	public CharState Char(string path, int x, int y, int fx, int fy, int fw, int fh, bool flip = false) {
		var c = new CharState {
			Id = nextId++, ClassName = "Test", Kind = CharKind.Enemy, Cell = y * State.Level.Width + x, Frame = new TexFrame { TexId = Tex(path), X = (short)fx, Y = (short)fy, W = (short)fw, H = (short)fh },
			W = fw, H = fh, Hp = 10, Ht = 10, Mul = 0xFFFFFFFF, Add = 0x80808080, Flags = flip ? CharFlags.FlipH : 0
		};
		c.X = c.SmoothX = x * 16 + 8;
		c.Y = c.SmoothY = (y + 1) * 16 - fh / 2f - SpriteLooks.Raise(SpriteLooks.Key(path), fx, fh);
		State.Chars.Add(c); State.CharById[c.Id] = c;
		return c;
	}

	public VisualState Item(int x, int y, int fx, int fy, int fw, int fh, HeapType type = HeapType.Heap, string title = "thing") {
		var v = new VisualState { Id = nextId++, Layer = VisualLayer.Heap, Frame = new TexFrame { TexId = Tex("sprites/items.png"), X = (short)fx, Y = (short)fy, W = (short)fw, H = (short)fh }, W = fw, H = fh, Mul = 0xFFFFFFFF, Add = 0x80808080, OwnerChar = -1 };
		v.X = v.SmoothX = x * 16 + 8; v.Y = v.SmoothY = (y + 1) * 16 - fh / 2f - (fh < 8 ? 13 - fh : 5);
		State.Visuals.Add(v); State.VisualById[v.Id] = v;
		State.Heaps.Add(new HeapState { Cell = y * State.Level.Width + x, Type = (byte)type, VisualId = v.Id, Count = 1, Title = title });
		return v;
	}

	/// at and target in cells.
	public void Look(Vector3 at, Vector3 target, float fov) {
		Camera.transform.position = Root.TransformPoint(at);
		Camera.transform.rotation = Quaternion.LookRotation(Root.TransformPoint(target) - Camera.transform.position);
		Camera.fieldOfView = fov;
		Viewer.Eye = at;
	}

	/// Builds everything and lets the figures finish turning.
	public void Settle(int frames = 40) {
		Scene.SetHeaps(State.Heaps); Scene.SetPlants(State.Plants);
		for (int i = 0; i < frames; i++) {
			Scene.Tick(State);
			Scene.Draw(State, Viewer);
			if (i < 3) Scene.Assets.Meshes.Finish();
			Scene.DrawMarks(State, Viewer);
			Viewer.Time += Viewer.Dt;
		}
	}

	public Color32[] Render(int w, int h, string file = null) {
		var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
		Camera.targetTexture = rt;
		Camera.Render();
		RenderTexture.active = rt;
		var t = new Texture2D(w, h, TextureFormat.RGB24, false);
		t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
		RenderTexture.active = null; Camera.targetTexture = null;
		var px = t.GetPixels32();
		if (file != null) File.WriteAllBytes(file, t.EncodeToPNG());
		Object.DestroyImmediate(t); Object.DestroyImmediate(rt);
		return px;
	}

	public void Dispose() {
		Scene.Dispose();
		foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
		RenderSettings.ambientMode = mode; RenderSettings.ambientLight = ambient;
	}
}

public class ActorSceneTests {
	sealed class Sheet : ISpriteSheet {
		readonly Texture2D t;
		public Sheet(string path) { t = new Texture2D(2, 2, TextureFormat.RGBA32, false); Assert.IsTrue(t.LoadImage(AssetSource.Read(path)), path); px = t.GetPixels32(); Width = t.width; Height = t.height; Object.DestroyImmediate(t); }
		readonly Color32[] px;
		public int Width { get; } public int Height { get; } public int Version { get; set; } = 1;
		public void CopyFrame(int x, int y, int w, int h, byte[] dst) {
			for (int j = 0, i = 0; j < h; j++) for (int k = 0; k < w; k++) { var c = px[(Height - 1 - y - j) * Width + x + k]; dst[i++] = c.r; dst[i++] = c.g; dst[i++] = c.b; dst[i++] = c.a; }
		}
	}

	/// FAILS IF a mesh built on the workers differs in size from one built directly, more than the budget is uploaded in a frame,
	/// a frame is never delivered, or the memory limit is exceeded once everything is given back.
	[Test] public void CacheDeliversEverythingWithinItsBudgets() {
		var sheets = new Dictionary<string, Sheet>();
		Sheet S(string p) => sheets.TryGetValue(p, out var s) ? s : sheets[p] = new Sheet(p);
		var frames = SpriteManifest.Chars(AssetSource.RepoRoot, p => (S(p).Width, S(p).Height));
		var direct = new SpriteExtruder();
		using var cache = new SpriteMeshCache { MaxBytes = 6 << 20 };
		var held = new List<(SpriteMesh m, ManifestFrame f, ExtrudeOptions o)>();
		foreach (var f in frames) { var o = SpriteLooks.Char(SpriteLooks.Key(f.Texture), f.X, f.Y, f.W, f.H).Extrude; held.Add((cache.Acquire(S(f.Texture), f.X, f.Y, f.W, f.H, o), f, o)); }
		int before = 0, rounds = 0;
		while (cache.Pending > 0 && rounds++ < 60000) {
			cache.Pump();
			Assert.LessOrEqual(cache.Built - before, cache.UploadsPerFrame);
			if (cache.Built == before) System.Threading.Thread.Sleep(1);
			before = cache.Built;
		}
		Assert.AreEqual(0, cache.Pending, "frames that never came");
		foreach (var (m, f, o) in held) {
			Assert.IsTrue(m.Ready);
			var px = new byte[f.W * f.H * 4]; S(f.Texture).CopyFrame(f.X, f.Y, f.W, f.H, px);
			direct.Build(px, f.W, f.H, f.X, f.Y, S(f.Texture).Width, S(f.Texture).Height, o);
			Assert.AreEqual(direct.Empty, m.Mesh == null, f.Texture);
			if (m.Mesh != null) Assert.AreEqual((direct.VertexCount, direct.Triangles), (m.Mesh.vertexCount, m.Triangles), f.Texture + " " + f.X + "," + f.Y);
		}
		// asked for again while it is being built: built once, and Pending returns to 0 (20 rats that turn up together)
		int built = cache.Built; var p0 = frames[0]; S(p0.Texture).Version++;
		for (int i = 0; i < 20; i++) { cache.Acquire(S(p0.Texture), p0.X, p0.Y, p0.W, p0.H, held[0].o); cache.Pump(); }
		for (int i = 0; i < 2000 && cache.Pending > 0; i++) { cache.Pump(); System.Threading.Thread.Sleep(1); }
		Assert.AreEqual((0, built + 1), (cache.Pending, cache.Built));
		foreach (var h in held) cache.Release(h.m);
		cache.Pump();
		Assert.LessOrEqual(cache.Bytes, cache.MaxBytes);
		Assert.Greater(cache.Evicted, 0);
		// a changed texture asks for a new mesh
		var one = frames[0]; var opt = held[0].o;
		var a = cache.Acquire(S(one.Texture), one.X, one.Y, one.W, one.H, opt); S(one.Texture).Version++;
		Assert.AreNotSame(a, cache.Acquire(S(one.Texture), one.X, one.Y, one.W, one.H, opt));
	}

	/// Pixels that differ by more than 10 of 255 (the original drawings differ by up to 8): how many, and how many 2x2 blocks of them.
	static (int pixels, int blocks) Different(Color32[] a, Color32[] b, int w) {
		var bad = new bool[a.Length]; int n = 0, blocks = 0;
		for (int p = 0; p < a.Length; p++) if (bad[p] = Math.Max(Math.Abs(a[p].r - b[p].r), Math.Max(Math.Abs(a[p].g - b[p].g), Math.Abs(a[p].b - b[p].b))) > 10) n++;
		for (int p = 0; p < a.Length - w - 1; p++) if (p % w < w - 1 && bad[p] && bad[p + 1] && bad[p + w] && bad[p + w + 1]) blocks++;
		return (n, blocks);
	}

	/// FAILS IF a picture of a hidden mimic differs visibly from one of the real chest, seen from anywhere: any 2x2 block of pixels
	/// (between its peeps; column 1 is the one that peeps, 0 the stealthy one)
	/// beyond the difference of the original drawings, or more than 20 single pixels of 40000 (texel edges are rounded differently in
	/// sheets of different size). The mimic has a wound, a shield and a state that must not show.
	/// Also FAILS IF the comparison does not notice the same chest seen from 0.02 cells (4 cm) further to the side.
	[Test] public void MimicsAreChests([Values(0, 1)] int column) {
		string dir = Environment.GetEnvironmentVariable("SPDVR_ACTOR_SHEETS");
		if (dir != null) Directory.CreateDirectory(dir);
		var seen = new List<Color32[]>[3];
		for (int k = 0; k < 3; k++) {
			seen[k] = new List<Color32[]>();
			for (int kind = 0; kind < 4; kind++) using (var s = new Stage(5, 5)) {
				s.Look(new Vector3(2.9f, 0.8f, -4.2f), new Vector3(2.5f, 0.3f, -2.5f), 40);
				if (k != 1) s.Item(2, 2, 64 + 16 * kind, 32, 16, 14, HeapType.Chest);
				else { var c = s.Char("sprites/mimic.png", 2, 2, column * 16, kind * 16, 16, 16, kind == 1); c.Id = 0; /* peeps 5 s from now */ c.Anim = CharAnim.Other; c.Hp = 3; c.Shield = 2; c.States = 1 << 10; c.Flags |= CharFlags.Sleeping; }
				s.Settle();
				foreach (var eye in new[] { new Vector3(2.9f, 0.8f, -4.2f), new Vector3(0.6f, 1.4f, -2.2f), new Vector3(2.4f, 0.5f, -0.6f), new Vector3(4.4f, 2.5f, -2.9f) }) {
					var aside = k == 2 ? new Vector3(0.014f, 0, 0.014f) : Vector3.zero;
					s.Look(eye + aside, new Vector3(2.5f, 0.3f, -2.5f) + aside, 40); s.Settle(5);
					seen[k].Add(s.Render(200, 200, dir == null || k == 2 ? null : dir + $"/mimic{k}-{kind}-{seen[k].Count % 4}.png"));
				}
			}
		}
		for (int i = 0; i < seen[0].Count; i++) {
			string at = $"kind {i / 4}, view {i % 4}";
			var (pixels, blocks) = Different(seen[0][i], seen[1][i], 200);
			Assert.AreEqual(0, blocks, at); Assert.LessOrEqual(pixels, 20, at);
			Assert.Greater(Different(seen[0][i], seen[2][i], 200).blocks, 0, at + ": the comparison is blind");
		}
	}

	static CharState Rat(Stage s, int x = 2) => s.Char("sprites/rat.png", x, 2, 0, 0, 16, 15);

	/// FAILS IF a wall before a hurt rat hides any of its health bar, in first person or on the tabletop, the bar of an unhurt one shows, or of two
	/// bars in one line the farther one lies over the nearer one.
	[Test] public void HealthBarsAreAlwaysSeen([Values] bool first) {
		using var s = new Stage(9, 7);
		s.Viewer.FirstPerson = first;
		var rat = Rat(s); rat.Ht = 8; rat.Hp = 4;
		Vector3 bar = new Vector3(2.5f, 0.7f, -2.5f);
		s.Look(new Vector3(2.5f, 1, -6.5f), bar, 40); s.Settle();
		(int green, int red) Count() {
			int g = 0, r = 0;
			foreach (var c in s.Render(600, 500, Path.Combine(Application.temporaryCachePath, "bar.png"))) { if (c.g > 190 && c.r < 60 && c.b < 60) g++; if (c.r > 120 && c.g < 30 && c.b < 30) r++; }
			return (g, r);
		}
		var free = Count(); Assert.Greater(free.green, 60, "no bar"); Assert.Greater(free.red, 60);
		var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
		try {
			wall.transform.SetParent(s.Root, false); wall.transform.localPosition = new Vector3(2.5f, 1, -4); wall.transform.localScale = new Vector3(6, 6, 0.3f);
			var blocked = Count();
			Assert.AreEqual(free.green, blocked.green, 6, "behind a wall"); Assert.AreEqual(free.red, blocked.red, 6);
			rat.Hp = 8; s.Settle(2); Assert.Less(Count().green, 5, "unhurt");
		} finally { Object.DestroyImmediate(wall); }
		// the nearer one is nearly dead, so that green of the other would show through it
		var near = s.Char("sprites/rat.png", 2, 3, 0, 0, 16, 15); near.Ht = 100; near.Hp = 1; rat.Hp = 7;
		foreach (bool swap in new[] { false, true }) {
			if (swap) s.State.Chars.Reverse();
			s.Settle(); Vector3 a = s.Scene.View(near).Ground, b = s.Scene.View(rat).Ground; float up = s.Scene.View(rat).BarHeight(0), lift = s.Scene.View(near).BarHeight(0);
			Vector3 from = a + Vector3.up * lift, far = b + Vector3.up * up;
			s.Look(from + (from - far).normalized * 2, far, 30); s.Settle(2);
			var px = s.Render(600, 500); var mid = px[250 * 600 + 300];
			Assert.IsTrue(mid.r > 120 && mid.g < 40, "the farther bar lies over the nearer one: " + mid);
		}
	}

	/// FAILS IF drawing a settled scene of 20 animated figures, 10 heaps and bars allocates any memory.
	[Test] public void ASettledSceneMakesNoGarbage() {
		using var s = new Stage(24, 5);
		for (int i = 0; i < 20; i++) { var c = Rat(s, i); c.Hp = 4; c.States = (uint)(1 << i % 12); }
		for (int i = 0; i < 10; i++) s.Item(i, 4, 64, 32, 16, 14, HeapType.ForSale, "150g: chest");
		s.Look(new Vector3(10, 2, -8), new Vector3(10, 0, -2), 60);
		s.Settle();
		int frame = 0;
		void Step() {
			foreach (var c in s.State.Chars) c.Frame.X = (short)(16 * (frame / 10 % 2));
			frame++;
			s.Scene.Tick(s.State); s.Scene.Draw(s.State, s.Viewer); s.Scene.DrawMarks(s.State, s.Viewer);
			s.Viewer.Time += 0.014f;
		}
		for (int i = 0; i < 60; i++) Step();
		Assert.That(() => { for (int i = 0; i < 60; i++) Step(); }, Is.Not.AllocatingGCMemory());
	}

	/// FAILS IF feet are off the cell centre, a flying creature is on the floor, a dead one stays in the air, a lunge does not go to
	/// the enemy and back, the player's own body is in the picture in first person (even for one frame after the view jumped) or missing in the diorama.
	[Test] public void FiguresStandAndMoveWhereTheyShould() {
		using var s = new Stage(9, 5);
		s.Look(new Vector3(6.5f, 0.8f, -2.5f), new Vector3(2.5f, 0.5f, -2.5f), 60);
		var rat = Rat(s); var bat = s.Char("sprites/bat.png", 4, 1, 0, 0, 15, 15); bat.Flags |= CharFlags.Flying;
		var hero = s.Char("sprites/warrior.png", 3, 2, 0, 0, 12, 15); hero.Kind = CharKind.Hero; s.Set("Hero", hero);
		s.Settle();
		CharView V(CharState c) => s.Scene.View(c);
		Assert.Less(Vector3.Distance(V(rat).Ground, new Vector3(2.5f, 0, -2.5f)), 0.02f);
		Assert.AreEqual(0, V(rat).Body.T.localPosition.y, 0.001f);
		Assert.Greater(V(bat).Lift, 0.3f);
		Assert.IsFalse(V(hero).Hidden, "seen from elsewhere");
		rat.Anim = CharAnim.Attack; float reach = 0;
		for (int i = 0; i < 40; i++) { s.Settle(1); reach = Mathf.Max(reach, V(rat).Body.T.localPosition.x - 2.5f); }
		Assert.Greater(reach, 0.1f); Assert.AreEqual(2.5f, V(rat).Body.T.localPosition.x, 0.01f);
		bat.Flags = CharFlags.Dying; bat.Anim = CharAnim.Die; s.Settle(40); Assert.AreEqual(0, V(bat).Lift, 0.01f);
		s.Look(new Vector3(3.5f, 0.8f, -2.5f), new Vector3(2.5f, 0.5f, -2.5f), 60); s.Settle(2); Assert.IsTrue(V(hero).Hidden);
		s.Viewer.FirstPerson = false; s.Settle(2); Assert.IsFalse(V(hero).Hidden);
		// the camera jumps after the figures were posed: still right in the same frame
		s.Viewer.FirstPerson = true; s.Look(new Vector3(6.5f, 0.8f, -2.5f), Vector3.zero, 60); s.Settle(2); Assert.IsFalse(V(hero).Hidden);
		s.Viewer.Eye = new Vector3(3.5f, 0.8f, -2.5f); s.Scene.DrawMarks(s.State, s.Viewer); Assert.IsTrue(V(hero).Hidden, "for one frame inside the own body");
		s.Look(new Vector3(6.5f, 0.8f, -2.5f), Vector3.zero, 60); s.Viewer.HideOwn = true; s.Settle(2);
		Assert.IsTrue(V(hero).Hidden && V(hero).ShadowRadius == 0, "runs ahead on a short walk"); Assert.IsFalse(V(rat).Hidden);
		s.Viewer.FirstPerson = false; s.Settle(2); Assert.IsFalse(V(hero).Hidden, "gone from the tabletop"); s.Viewer.HideOwn = false;
		// falling into a chasm
		rat.Hp = 0; rat.Flags = CharFlags.Dying;
		for (int i = 0; i < 30; i++) { rat.W *= 0.93f; rat.H *= 0.93f; s.Settle(1); }
		Assert.Less(V(rat).Body.T.localPosition.y, -1); Assert.Less(Vector3.Distance(V(rat).Ground, new Vector3(2.5f, 0, -2.5f)), 0.1f);
	}

	/// FAILS IF a rat in water does not stand on the drawn water, a bat over it sinks with it, a chest or a character on a pedestal is
	/// not on its top, or a rat that walks into water drops in one frame.
	[Test] public void FeetFollowTheFloor() {
		using var s = new Stage(9, 5);
		int W(int x, int y) => y * 9 + x;
		s.Viewer.FirstPerson = false;
		s.Viewer.Floor = c => c == W(2, 2) || c == W(4, 1) ? -0.17f : c == W(6, 2) || c == W(7, 2) ? 0.25f : 0;
		s.Look(new Vector3(4.5f, 3, -8), new Vector3(4.5f, 0, -2), 60);
		var wet = Rat(s); var bat = s.Char("sprites/bat.png", 4, 1, 0, 0, 15, 15); bat.Flags |= CharFlags.Flying;
		var high = Rat(s, 6); var walker = Rat(s, 1); s.Item(7, 2, 64, 32, 16, 14, HeapType.Chest);
		s.Settle();
		float Y(CharState c) => s.Scene.View(c).Body.T.localPosition.y;
		Assert.AreEqual(-0.17f, Y(wet), 0.002f); Assert.AreEqual(0.25f, Y(high), 0.002f); Assert.Greater(Y(bat), 0.3f);
		var chest = s.Root.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && Mathf.Abs(r.bounds.center.x - 7.5f) < 0.2f && Mathf.Abs(r.bounds.center.z + 2.5f) < 0.3f && r.bounds.size.y > 0.1f).ToArray();
		Assert.IsNotEmpty(chest, "no chest"); foreach (var r in chest) Assert.GreaterOrEqual(r.bounds.min.y, 0.2f, r.name);
		walker.Cell = W(2, 2); walker.X = walker.SmoothX = 2 * 16 + 8;
		float before = Y(walker), most = 0;
		for (int i = 0; i < 40; i++) { s.Settle(1); most = Mathf.Max(most, before - Y(walker)); before = Y(walker); }
		Assert.AreEqual(-0.17f, before, 0.002f); Assert.Less(most, 0.06f, "it dropped");
	}

	/// FAILS IF the token door of the vault, first seen from two cells to the side and one in front, does not face north or south,
	/// or is not thicker on both sides than the padlock (2.75 px) of the locked door that the terrain draws in the same place.
	[Test] public void TheTokenDoorFillsItsDoorway([Values(-1, 1)] int side, [Values(-1, 1)] int front) {
		using var s = new Stage(9, 5);
		var at = new Vector3(4.5f, 0, -2.5f);
		s.Look(at + new Vector3(2 * side, 0.8f, front), at, 60);
		var door = s.Char("sprites/vault_tokens_door.png", 4, 2, 0, 0, 16, 16); door.Kind = CharKind.Neutral;
		s.Settle();
		var b = R(s.Scene.View(door).Body).bounds;
		Assert.Greater(b.size.x, 0.9f, "edge-on");
		Assert.Greater(b.max.z, at.z + 2.8f / 16); Assert.Less(b.min.z, at.z - 2.8f / 16);
		Assert.Less(b.size.z, 9f / 16, "thicker than the posts");
	}

	/// A crowded floor: 20 rats with different wounds and states, 10 chests. The rats run, which is shown by stills: only those are joined.
	static Stage Crowd() {
		var s = new Stage(24, 5);
		for (int i = 0; i < 20; i++) { var c = Rat(s, i); c.Anim = CharAnim.Run; c.Hp = 1 + i % 10; c.States = (uint)(1 << i % 12); }
		for (int i = 0; i < 10; i++) s.Item(i, 4, 64, 32, 16, 14, HeapType.Chest);
		s.Look(new Vector3(12, 9, -14), new Vector3(12, 0, -2), 70);
		s.Settle();
		return s;
	}
	static MeshRenderer R(ActorBody b) => b.Object.GetComponent<MeshRenderer>();

	/// FAILS IF equal solids do not share mesh, material and place in the drawing order (then Unity cannot join them), different
	/// ones share that place, a state shows on the wrong rat, or 30 solids of two kinds count as more than 2 draw calls.
	[Test] public void EqualSolidsAreDrawnTogether() {
		using var s = Crowd();
		var first = s.Scene.View(s.State.Chars[0]).Body;
		foreach (var c in s.State.Chars) {
			var b = s.Scene.View(c).Body;
			Assert.IsTrue(b.Visible && b.Shared, "rat " + c.Cell);
			Assert.AreSame(b.Object.GetComponent<MeshFilter>().sharedMesh, first.Object.GetComponent<MeshFilter>().sharedMesh);
			Assert.AreEqual(1, R(b).sharedMaterials.Length); Assert.AreSame(R(first).sharedMaterial, R(b).sharedMaterial);
			Assert.AreEqual(R(first).sortingOrder, R(b).sortingOrder);
		}
		Assert.IsTrue(R(first).sharedMaterial.enableInstancing); Assert.Greater(R(first).sortingOrder, 0);
		var orders = new HashSet<int>();
		foreach (var r in s.Root.GetComponentsInChildren<MeshRenderer>()) if (r.enabled && r.sortingOrder > 0) orders.Add(r.sortingOrder);
		Assert.AreEqual(2, orders.Count, "rats and chests");
		Assert.AreEqual((30, 2), (s.Scene.Solids, s.Scene.DrawCalls));
		var p = new MaterialPropertyBlock();
		s.State.Chars[3].Mul = 0x804020FF; s.Settle(2);
		R(s.Scene.View(s.State.Chars[3]).Body).GetPropertyBlock(p); Assert.AreEqual(0x40 / 255f, p.GetVector("_Mul").y, 0.01f);
		R(s.Scene.View(s.State.Chars[4]).Body).GetPropertyBlock(p); Assert.Greater(p.GetVector("_Mul").y, 0.4f, "the neighbour");
	}

	/// FAILS IF joining equal solids changes the picture, or taking the joining away changes nothing about the materials (then
	/// the comparison is blind). How many draw calls it saves is counted in the desktop player by quest/tools/shots/crowd.txt:
	/// in a batch-mode editor UnityStats and the profiler's counters stay at 0, whatever is drawn.
	[Test] public void InstancingKeepsThePicture() {
		using var s = Crowd();
		var materials = new HashSet<Material>();
		foreach (var r in s.Root.GetComponentsInChildren<MeshRenderer>()) if (r.enabled && r.sortingOrder > 0) materials.Add(r.sharedMaterial);
		Assert.IsTrue(materials.Count > 0 && materials.All(m => m.enableInstancing && m.shader.isSupported), "nothing is joined");
		var joined = s.Render(480, 300);
		foreach (var m in materials) m.enableInstancing = false;
		var apart = s.Render(480, 300);
		Assert.AreEqual(0, Different(joined, apart, 480).blocks, "the picture changed");
	}

	/// FAILS IF a figure that the 2D game draws by adding light covers what is behind it (gets darker than the scene without
	/// it anywhere), is not to be seen, or a jumping one is not over its place on the floor.
	[Test] public void FiguresOfLightAndJumps() {
		using var s = new Stage(5, 5);
		s.Viewer.FirstPerson = false;
		s.Look(new Vector3(2.5f, 1.2f, -5), new Vector3(2.5f, 0.4f, -2.5f), 40);
		s.Settle();
		var ghost = Rat(s); ghost.Additive = true; ghost.Kind = CharKind.Neutral;
		s.Settle();
		var b = s.Scene.View(ghost).Body;
		Assert.AreEqual(Matter.Light, b.Matter);
		var with = s.Render(200, 200);
		b.Show(false); var without = s.Render(200, 200); b.Show(true);
		int brighter = 0, darker = 0;
		for (int i = 0; i < with.Length; i++) {
			int d = with[i].r + with[i].g + with[i].b - without[i].r - without[i].g - without[i].b;
			if (d > 12) brighter++; if (d < -90) darker++; // its shadow on the floor is drawn in both
		}
		Assert.Greater(brighter, 300); Assert.AreEqual(0, darker);
		ghost.Additive = false; ghost.Lift = 16; ghost.Y -= 16; ghost.SmoothY -= 16; s.Settle(3);
		Assert.AreEqual(1, b.T.localPosition.y, 0.05f); Assert.Less(Vector3.Distance(s.Scene.View(ghost).Ground, new Vector3(2.5f, 0, -2.5f)), 0.05f);
	}

	/// FAILS IF the background shows through the black eyes and mouth of the sad ghost, seen in first person or on the tabletop, anything else of it
	/// takes light away, they stay when it has faded, or a hero of light (the light ally), whose sheet has black pixels too, covers anything.
	[Test] public void TheGhostsEyesAreBlack([Values(true, false)] bool first) {
		foreach (var (key, w) in new[] { ("ghost", 14), ("warrior", 12) }) {
			using var s = new Stage(5, 5);
			s.Viewer.FirstPerson = first;
			s.Camera.backgroundColor = new Color(0.5f, 0.5f, 0.5f);
			var c = s.Char("sprites/" + key + ".png", 2, 2, 0, 0, w, 15); c.Additive = true;
			s.Look(new Vector3(2.5f, 0.75f, -4), new Vector3(2.5f, 0.6f, -2.5f), 40); s.Settle();
			var b = s.Scene.View(c).Body; Assert.AreEqual(Matter.Light, b.Matter);
			(int black, int darker) Count() {
				var with = s.Render(200, 200); b.Show(false); var without = s.Render(200, 200); b.Show(true);
				int black = 0, darker = 0;
				for (int i = 0; i < with.Length; i++) {
					int now = with[i].r + with[i].g + with[i].b, d = now - without[i].r - without[i].g - without[i].b;
					if (now < 30 && d < -90) black++; else if (d < -90) darker++;
				}
				return (black, darker);
			}
			var (black, darker) = Count();
			if (key == "ghost") { Assert.Greater(black, 60, "eyes and mouth"); Assert.Less(darker, black, "only their smoothed edges"); }
			else Assert.AreEqual((0, 0), (black, darker), key);
			c.Mul = 0xFFFFFF00; s.Settle(3); // wholly faded
			Assert.AreEqual((0, 0), Count(), key + " faded");
		}
	}

	/// FAILS IF a shader of the solids has an error, or a variant that the Quest uses (Vulkan, multiview, instanced, with moving parts or neither) does
	/// not compile, or the materials that keep the instanced variants in the player are missing.
	[Test] public void ShadersCompileForQuest() {
		foreach (var name in new[] { "Body", "Ghost", "Marks", "Shadows" }) {
			var shader = Resources.Load<Shader>("Shaders/Actors/" + name); Assert.NotNull(shader, name);
			foreach (var m in UnityEditor.ShaderUtil.GetShaderMessages(shader)) Assert.AreNotEqual(UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error, m.severity, name + ": " + m.message + " line " + m.line);
			var sub = UnityEditor.ShaderUtil.GetShaderData(shader).GetSubshader(0);
			for (int p = 0; p < sub.PassCount; p++) foreach (bool instanced in new[] { false, true }) foreach (bool parts in new[] { false, true }) foreach (var stage in new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment }) {
				if (instanced && (parts || name != "Body") || parts && name != "Body" && name != "Ghost") continue;
				var keys = new List<string> { "STEREO_MULTIVIEW_ON", "FOG_LINEAR" };
				if (instanced) keys.Add("INSTANCING_ON");
				if (parts) keys.Add("_PARTS");
				var r = sub.GetPass(p).CompileVariant(stage, keys.ToArray(), UnityEditor.Rendering.ShaderCompilerPlatform.Vulkan, UnityEditor.BuildTarget.Android);
				Assert.IsTrue(r.Success, $"{name} pass {p} {stage} instanced {instanced} parts {parts}: " + string.Join(" ", r.Messages.Select(m => m.message + " (line " + m.line + ")")));
			}
		}
		foreach (var path in new[] { "Shaders/Actors/BodyInstanced", "Shaders/Fx/FxInstancedVariants" }) {
			var m = Resources.Load<Material>(path); Assert.NotNull(m, path); Assert.IsTrue(m.enableInstancing, path);
			Assert.AreEqual(path.Contains("Actors") ? "SPDVR/Actors/Body" : "SPDVR/Fx/FxInstanced", m.shader.name);
		}
	}

	// ---------------------------------------------------------------- pictures

	/// Pictures for the eye. They are only made when $SPDVR_ACTOR_SHEETS names a folder. Wrong would be: anything missing, pink,
	/// black, floating or sunk into the floor; faces that cannot be told; a weapon beside the hand; prices or bars that cannot be read.
	/// FAILS IF a figure that should be visible has no solid.
	[Test] public void ContactSheets() {
		string dir = Environment.GetEnvironmentVariable("SPDVR_ACTOR_SHEETS");
		if (string.IsNullOrEmpty(dir)) Assert.Ignore("no $SPDVR_ACTOR_SHEETS");
		Directory.CreateDirectory(dir);
		var sizes = new GameTextures();
		var first = new List<ManifestFrame>(); var seen = new HashSet<string>();
		foreach (var f in SpriteManifest.Chars(AssetSource.RepoRoot, p => { var t = sizes.Load(p); return (t.Width, t.Height); })) if (seen.Add(f.Texture)) first.Add(f);
		int columns = 11, rows = (first.Count + columns - 1) / columns;

		foreach (bool person in new[] { false, true }) using (var s = new Stage(columns * 2, rows * 2 + 1)) {
			s.Viewer.FirstPerson = person;
			for (int i = 0; i < first.Count; i++) { var f = first[i]; s.Char(f.Texture, i % columns * 2, i / columns * 2 + 1, f.X, f.Y, f.W, f.H, i % 2 == 1).Hp = i % 3 == 0 ? 6 : 10; }
			s.Look(new Vector3(columns, 9, -rows * 2 - 7), new Vector3(columns, 0, -rows - 0.8f), 50); s.Settle();
			for (int i = 0; i < first.Count; i++) if (!s.Scene.View(s.State.Chars[i]).Body.HasMesh) Debug.LogWarning("empty first frame: " + first[i].Texture);
			s.Render(1800, 1300, dir + (person ? "/cast-person.png" : "/cast-diorama.png"));
			if (!person) { s.Look(new Vector3(columns, 9, 8), new Vector3(columns, 0, -rows - 0.8f), 50); s.Settle(); s.Render(1800, 1300, dir + "/cast-north.png"); }
			Debug.Log("cast order: " + string.Join(" ", first.Select(f => Path.GetFileNameWithoutExtension(f.Texture))));
			Debug.Log($"cast: {s.Scene.Solids} solids, {s.Scene.Triangles} triangles");
		}
		// what a player standing in a cell sees: eyes at 0.82 cells
		using (var s = new Stage(13, 13)) {
			string[] near = { "rat", "gnoll", "crab", "skeleton", "bat", "goo", "spinner", "eye", "dm300", "mimic", "ghost", "sheep" };
			for (int i = 0; i < near.Length; i++) {
				var f = first.First(x => x.Texture == "sprites/" + near[i] + ".png"); float a = i * Mathf.PI * 2 / near.Length;
				s.Char(f.Texture, Mathf.RoundToInt(6 + 3 * Mathf.Sin(a)), Mathf.RoundToInt(6 - 3 * Mathf.Cos(a)), f.X, f.Y, f.W, f.H, i % 2 == 1);
			}
			for (int q = 0; q < 4; q++) { s.Look(new Vector3(6.5f, 0.82f, -6.5f), new Vector3(6.5f + 3 * Mathf.Sin(q * Mathf.PI / 2), 0.5f, -6.5f + 3 * Mathf.Cos(q * Mathf.PI / 2)), 80); s.Settle(); s.Render(1100, 900, dir + "/eyes" + q + ".png"); }
		}
		using (var s = new Stage(16, 4)) { // states
			for (int i = 0; i < 14; i++) { var f = first.First(x => x.Texture == "sprites/gnoll.png"); var c = s.Char(f.Texture, i + 1, 1, f.X, f.Y, f.W, f.H); c.States = 1u << i; c.Hp = 1 + i * 9 / 14; c.Shield = i == 10 ? 6 : 0; if (i == 2) c.Mul = 0xFFFFFF66; if (i == 7) c.Mul = 0x666666FF; if (i == 13) { c.Mul = 0xFFFFFF80; c.Flags = CharFlags.Dying; } if (i == 4) { c.Mul = 0x666666FF; c.Add = 0xBFD8E580; } /* as effects/IceBlock */ }
			s.Look(new Vector3(8, 1.4f, -7), new Vector3(8, 0.45f, -1.5f), 65); s.Settle(); s.Render(1800, 600, dir + "/states.png");
		}
		foreach (bool person in new[] { true, false }) using (var s = new Stage(9, 6)) { // heaps, a shop, plants
			s.Viewer.FirstPerson = person;
			var type = HeapType.Heap;
			for (int i = 0; i < 8; i++, type++) { int c = HeapView.Container((byte)type); var f = c >= 0 ? HeapView.ContainerFrame(c) : new TexFrame { X = 0, Y = 16 * 22, W = 12, H = 14 }; s.Item(i, 1, f.X, f.Y, f.W, f.H, type, type == HeapType.ForSale ? "50g: potion" : "thing"); }
			var goods = SpriteManifest.Items(AssetSource.RepoRoot).Where(f => f.Texture == "sprites/items.png" && (f.Y / 16 == 7 || f.Y / 16 == 11 || f.Y / 16 == 19)).ToList();
			for (int i = 0; i < 8; i++) { var f = goods[i * goods.Count / 8]; s.Item(i, 3, f.X, f.Y, f.W, f.H, HeapType.ForSale, (37 * (i + 1) * (i % 3 == 0 ? 27 : 1)) + "g: " + f.Name); }
			for (int i = 0; i < 9; i++) s.State.Plants.Add(new PlantState { Cell = 4 * 9 + i, Image = i, ClassName = "Plant" });
			s.Look(person ? new Vector3(4.5f, 1.4f, -7.6f) : new Vector3(4.5f, 5, -9), new Vector3(4.5f, 0.1f, -3), 62); s.Settle(); s.Render(1500, 900, dir + (person ? "/things-person.png" : "/things-diorama.png"));
		}
		using (var s = new Stage(4, 4)) { // every weapon in a row of fists: thumb up, knuckles towards the right
			var hands = new List<GameObject>(); var items = new List<HeldItem>();
			var weapons = SpriteManifest.Items(AssetSource.RepoRoot).Where(f => f.Texture == "sprites/items.png" && (f.Y / 16 >= 6 && f.Y / 16 <= 8 || f.X == 64 && f.Y == 29 * 16 || f.X == 0 && (f.Y == 144 || f.Y == 13 * 16))).ToList();
			var sheet = s.Scene.Assets.Sheet(s.Textures.Get(s.Tex("sprites/items.png")));
			for (int round = 0; round < 3; round++) for (int i = 0; i < weapons.Count; i++) {
				if (round == 0) {
					var hand = GameObject.CreatePrimitive(PrimitiveType.Cube); hands.Add(hand);
					var pivot = new GameObject("hand"); hands.Add(pivot);
					pivot.transform.position = new Vector3(i % 11 * 1.3f + 20, 10 - i / 11 * 2.1f, 0);
					pivot.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
					hand.transform.SetParent(pivot.transform, false); hand.transform.localScale = new Vector3(0.03f, 0.08f, 0.1f);
					items.Add(new HeldItem(s.Scene.Assets, "held"));
				}
				var w = weapons[i];
				items[i].Draw(new ItemIcon { Has = true, Frame = new TexFrame { X = (short)w.X, Y = (short)w.Y, W = (short)w.W, H = (short)w.H } }, sheet, hands[i * 2 + 1].transform, true, true, 0.01f);
				s.Scene.Assets.Meshes.Finish();
			}
			foreach (var i in items) Assert.IsTrue(i.Body.HasMesh);
			s.Camera.transform.position = new Vector3(26.5f, 7, -14); s.Camera.transform.rotation = Quaternion.identity; s.Camera.fieldOfView = 36;
			s.Render(1800, 1000, dir + "/held.png");
			foreach (var i in items) i.Dispose(); foreach (var h in hands) Object.DestroyImmediate(h);
		}
	}
}
}
