// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Reflection;
using SPDVR.App;
using SPDVR.Fx;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Fx {

/// A stand-in for the game: a small room with two characters and effects that move as the Java classes named beside
/// them do. Drives the real FxSystem.
public sealed class FxShow : IDisposable {
	public const float Dt = 1f / 60;
	public const int TexItems = 1, TexSpecks = 2, TexEffects = 3, TexIcons = 4, TexSpells = 5, TexTextIcons = 6, TexHalo = 7, TexSolid = 100;

	public sealed class Rig : IRig {
		public bool IsXR => true;
		public Transform Root { get; set; }
		public Camera Camera { get; set; }
		public float EyeHeight => 1.7f;
		public HandState Left { get; } = new HandState();
		public HandState Right { get; } = new HandState();
		public Transform Anchor(Hand h) => Root;
		public void Haptic(Hand h, float s, float t) { }
		public bool CameraOverride { get; set; }
	}
	public sealed class Space : IWorldSpace {
		public Transform Root { get; set; }
		public ViewMode Mode { get; set; }
		public float CellSize => Root.localScale.x;
		public Signal ModeChanged { get; } = new Signal();
	}

	public readonly GameState State = new GameState();
	public readonly GameTextures Textures = new GameTextures();
	public readonly FxSystem Fx = new FxSystem();
	public readonly Rig TheRig = new Rig();
	public readonly Space World = new Space();
	readonly GameObject scene;
	readonly List<Material> materials = new List<Material>();
	readonly List<(VisualState v, float born, float life, Action<VisualState, float> step)> live = new List<(VisualState, float, float, Action<VisualState, float>)>();
	readonly Stack<VisualState> free = new Stack<VisualState>();
	readonly System.Random rnd = new System.Random(4);
	int ids = 1, solids = TexSolid;
	readonly Dictionary<uint, int> solidIds = new Dictionary<uint, int>();
	public float Now;

	static void Set(object o, string name, object value) =>
		o.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetSetMethod(true).Invoke(o, new[] { value });
	static object Call(object o, string name, params object[] a) =>
		o.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(o, a);

	public FxShow(ViewMode mode) {
		scene = new GameObject("Fx show");
		World.Root = new GameObject("World").transform;
		World.Root.SetParent(scene.transform, false);
		World.Mode = mode;
		World.Root.localScale = Vector3.one * (mode == ViewMode.FirstPerson ? 2 : 0.12f);
		TheRig.Root = scene.transform;
		var cam = new GameObject("Camera");
		cam.transform.SetParent(scene.transform, false);
		TheRig.Camera = cam.AddComponent<Camera>();
		TheRig.Camera.nearClipPlane = 0.05f; TheRig.Camera.farClipPlane = 100;
		TheRig.Camera.clearFlags = CameraClearFlags.SolidColor; TheRig.Camera.backgroundColor = new Color(0.02f, 0.02f, 0.03f);
		TheRig.Camera.enabled = false;

		foreach (var (id, path) in new[] { (TexItems, "sprites/items.png"), (TexSpecks, "effects/specks.png"), (TexEffects, "effects/effects.png"),
			(TexIcons, "interfaces/icons.png"), (TexSpells, "effects/spell_icons.png"), (TexTextIcons, "effects/text_icons.png") }) Call(Textures, "SetAsset", id, path, 0, 0);
		var halo = new Texture2D(257, 257, TextureFormat.RGBA32, false);
		Raw(TexHalo, halo);

		var l = new LevelState { Width = 14, Height = 12, ViewDistance = 8, Region = Region.Prison, Terrain = new byte[168], Flags = new CellFlags[168], Fog = new uint[168] };
		for (int i = 0; i < 168; i++) {
			int x = i % 14, y = i / 14;
			l.Terrain[i] = x == 0 || x == 13 || y <= 1 || y == 11 ? Terrain.WALL : Terrain.EMPTY;
			l.Flags[i] = CellFlags.InFov | CellFlags.Visited;
		}
		Set(State, "Level", l);
		State.Scene = new SceneInfo { Name = "GameScene", InGame = true, WorldVisible = true };
		var ctx = new GameContext(new LaunchOptions(), State, null, Textures, null, scene.transform, null);
		ctx.Provide<IRig>(TheRig); ctx.Provide<IWorldSpace>(World);
		typeof(GameSystem).GetMethod("Attach", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Fx, new object[] { ctx });
		Fx.Init(); Fx.Start();
	}

	void Raw(int id, Texture2D t) {
		t.filterMode = FilterMode.Point;
		var g = new GameTexture();
		Set(g, "Id", id); Set(g, "Width", t.width); Set(g, "Height", t.height); Set(g, "Tex", t); Set(g, "Version", 1); Set(g, "Ok", true);
		((Dictionary<int, GameTexture>)typeof(GameTextures).GetField("byId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Textures))[id] = g;
	}

	/// TextureCache.createSolid
	public int Solid(uint rgba) {
		if (solidIds.TryGetValue(rgba, out int id)) return id;
		var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
		t.SetPixels32(new[] { new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba) }); t.Apply();
		Raw(solids, t);
		solidIds[rgba] = solids;
		return solids++;
	}

	/// Floor, walls and stand-ins for characters, lit by the real lights.
	public void Build() {
		var lit = Shader.Find("Universal Render Pipeline/Lit");
		Material Mat(Color c) { var m = new Material(lit); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0); materials.Add(m); return m; }
		Material floor = Mat(new Color(0.42f, 0.4f, 0.38f)), wall = Mat(new Color(0.5f, 0.47f, 0.45f)), body = Mat(new Color(0.55f, 0.6f, 0.4f));
		void Box(Vector3 at, Vector3 size, Material m) {
			var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
			o.transform.SetParent(World.Root, false); o.transform.localPosition = at; o.transform.localScale = size;
			o.GetComponent<Renderer>().sharedMaterial = m;
		}
		var l = State.Level;
		for (int i = 0; i < l.Length; i++) {
			bool w = l.Terrain[i] == Terrain.WALL;
			Box(new Vector3(i % 14 + 0.5f, w ? 0.75f : -0.05f, -(i / 14 + 0.5f)), new Vector3(w ? 1 : 0.97f, w ? 1.5f : 0.1f, w ? 1 : 0.97f), w ? wall : floor);
		}
		foreach (var c in State.Chars) if (c != State.Hero || World.Mode == ViewMode.Diorama) Box(FxPlacer.Middle(c), new Vector3(0.45f, c.H / 16, 0.2f), body);
	}

	public CharState Char(int id, int x, int y, CharKind kind) {
		var c = new CharState { Id = id, Kind = kind, Cell = y * 14 + x, W = 12, H = 15, X = x * 16 + 8, Hp = 10, Ht = 20, Mul = 0xFFFFFFFF, Add = 0x80808080 };
		c.Y = y * 16 + 10 - c.H / 2;
		c.SmoothX = c.X; c.SmoothY = c.Y;
		State.Chars.Add(c); State.CharById[id] = c;
		if (kind == CharKind.Hero) Set(State, "Hero", c);
		State.CharAdded.Fire(c);
		return c;
	}

	public float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

	public VisualState Add(VisualLayer layer, int tex, TexFrame f, float x, float y, float w, float h, float life = 1e9f, Action<VisualState, float> step = null) {
		var v = free.Count > 0 ? free.Pop() : new VisualState();
		v.Id = ids++; v.Class = tex >= TexSolid ? VisualClass.Particle : VisualClass.Image; v.Layer = layer; v.Flags = 0; v.OwnerChar = -1;
		f.TexId = tex; v.Frame = f; v.X = v.SmoothX = x; v.Y = v.SmoothY = y; v.W = w; v.H = h; v.Angle = 0;
		v.Mul = 0xFFFFFFFF; v.Add = 0x80808080; v.Z = float.NaN; v.Text = null; v.VertexCount = 0; v.View = null;
		State.Visuals.Add(v);
		live.Add((v, Now, life, step));
		State.VisualAdded.Fire(v);
		return v;
	}
	static TexFrame F(int x, int y, int w, int h) => new TexFrame { X = (short)x, Y = (short)y, W = (short)w, H = (short)h };
	static readonly TexFrame One = F(0, 0, 1, 1);

	public static void Alpha(VisualState v, float a) { v.Mul = v.Mul & 0xFFFFFF00 | (uint)(Mathf.Clamp01(a) * 255); }

	public readonly List<Action> Emitters = new List<Action>();

	/// Set by the pictures: everything drawn in one editor frame ends up in the same picture, so only one tick may draw.
	public bool Silent;

	public void Tick() {
		Now += Dt;
		for (int i = 0; i < Emitters.Count; i++) Emitters[i]();
		for (int i = live.Count - 1; i >= 0; i--) {
			var e = live[i];
			float age = Now - e.born;
			if (age > e.life) { live.RemoveAt(i); State.Visuals.Remove(e.v); State.VisualRemoved.Fire(e.v); free.Push(e.v); continue; }
			e.step?.Invoke(e.v, age);
			e.v.SmoothX = e.v.X; e.v.SmoothY = e.v.Y;
		}
		State.Ticked.Fire();
		if (Silent) return;
		Fx.Update(Dt);
		Fx.LateUpdate(Dt);
	}

	bool Every(float seconds, int salt) => (int)((Now + salt * 0.013f) / seconds) != (int)((Now + salt * 0.013f - Dt) / seconds);

	// ---- effects

	/// BlobEmitter with FlameParticle: 0.6 s, 4 px and shrinking, upwards with 80 px/s2.
	public void Fire(int x, int y) => Emitters.Add(() => {
		if (!Every(0.03f, x)) return;
		float x0 = x * 16 + Rnd(0, 16), y0 = y * 16 + Rnd(0, 16);
		var v = Add(VisualLayer.Gas, Solid(0xEE7722FF), One, x0, y0, 4, 4, 0.6f, (o, t) => { float p = 1 - t / 0.6f; o.Y = y0 - 40 * t * t; o.W = o.H = 4 * p; Alpha(o, p > 0.8f ? (1 - p) * 5 : 1); });
		v.Flags = VisualFlags.Additive;
	});

	/// ToxicGas: Speck.TOXIC, a steam speck tinted 0x50FF60, standing for 1 to 3 s.
	public void Gas(int x, int y) => Emitters.Add(() => {
		if (!Every(0.4f, x * 7 + y)) return;
		float life = Rnd(1, 3), x0 = x * 16 + Rnd(0, 16), y0 = y * 16 + Rnd(0, 16);
		var v = Add(VisualLayer.Gas, TexSpecks, F(SpeckSheet.Steam * 7, 0, 7, 7), x0, y0, 7, 7, life, (o, t) => { float p = t / life; o.W = o.H = 7 * (1 + p); Alpha(o, p < 0.5f ? p : 1 - p); });
		v.Mul = 0x50FF6000;
	});

	/// MagicMissile.FireMissile style: an emitter flying at 200 px/s.
	public void Bolt(float x0, float y0, float x1, float y1, uint rgba) {
		float born = Now, d = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0));
		Emitters.Add(() => {
			float s = (Now - born) * 200;
			if (s > d) return;
			for (int i = 0; i < 2; i++) {
				float x = x0 + (x1 - x0) * s / d + Rnd(-2, 2), y = y0 + (y1 - y0) * s / d + Rnd(-2, 2);
				var v = Add(VisualLayer.Emitter, Solid(rgba), One, x, y, 5, 5, 0.5f, (o, t) => o.W = o.H = 5 * (1 - t / 0.5f));
				v.Flags = VisualFlags.Additive;
			}
		});
	}

	VisualState Line(TexFrame f, Vector2 a, Vector2 b, float h) {
		var d = b - a;
		var v = Add(VisualLayer.Mob, TexEffects, f, (a.x + b.x) / 2, (a.y + b.y) / 2, d.magnitude, h);
		v.Angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; v.Flags = VisualFlags.Additive;
		return v;
	}
	/// Lightning.Arc
	public void Lightning(Vector2 a, Vector2 b) {
		var m = (a + b) / 2 + new Vector2(3, -3);
		Line(F(16, 0, 16, 8), a, m, 8); Line(F(16, 0, 16, 8), m, b, 8);
	}
	/// Beam.DeathRay
	public void DeathRay(Vector2 a, Vector2 b) => Line(F(16, 16, 16, 8), a, b, 8);

	/// PrisonLevel.Torch: a halo and flames on the wall.
	public void Torch(int x, int y) {
		var v = Add(VisualLayer.LevelVisual, TexHalo, F(0, 0, 257, 257), x * 16 + 9, y * 16 + 10, 24, 24);
		v.Mul = 0xFFFFCC33; v.Flags = VisualFlags.Additive;
		Emitters.Add(() => {
			if (!Every(0.15f, x)) return;
			float x0 = x * 16 + 9 + Rnd(-1, 1), y0 = y * 16 + 10 + Rnd(-1, 1);
			Add(VisualLayer.LevelVisual, Solid(0xEE7722FF), One, x0, y0, 4, 4, 0.6f, (o, t) => { o.Y = y0 - 40 * t * t; o.W = o.H = 4 * (1 - t / 0.6f); }).Flags = VisualFlags.Additive;
		});
	}
	/// TargetedCell
	public void Danger(int x, int y) {
		var v = Add(VisualLayer.TargetedCell, TexIcons, F(0, 32, 16, 16), x * 16 + 8, y * 16 + 8, 16, 16);
		v.Mul = 0xFF0000FF;
	}
	/// ShieldHalo: alpha * -p + p
	public void Shield(CharState c) {
		var v = Add(VisualLayer.Effect, TexHalo, F(0, 0, 257, 257), c.X, c.Y, 20, 20);
		v.Mul = 0xBBAACC00; v.Add = 0x808080AA; v.OwnerChar = c.Id; v.Flags = VisualFlags.Additive | VisualFlags.FollowsChar;
	}
	/// FloatingText with its icon
	public void Number(CharState c, string s, uint rgb) {
		var v = Add(VisualLayer.Status, 0, default, c.X - 3.25f, c.Y - c.H / 2 - 2, s.Length * 5 + 6.5f, 8);
		v.Class = VisualClass.Text; v.Text = s; v.TextRgb = rgb; v.OwnerChar = c.Id;
		Add(VisualLayer.Status, TexTextIcons, F(0, 0, 7, 8), c.X - s.Length * 2.5f + 0.25f, c.Y - c.H / 2 - 2, 7, 8).OwnerChar = c.Id;
	}
	/// CharHealthIndicator: background, health
	public void Bar(CharState c, float level) {
		float y = c.Y - c.H / 2 - 2, w = c.W;
		Add(VisualLayer.HealthIndicator, Solid(0xAA0000FF), One, c.X, y, w, 1).OwnerChar = c.Id;
		Add(VisualLayer.HealthIndicator, Solid(0x00EE00FF), One, c.X - w / 2 + w * level / 2, y, w * level, 1).OwnerChar = c.Id;
	}
	public void Emote(CharState c) => Add(VisualLayer.Emoicon, TexIcons, F(16, 80, 8, 8), c.X + c.W / 2 + 3, c.Y - c.H / 2, 8, 8).OwnerChar = c.Id;
	public void Spell(CharState c) => Add(VisualLayer.Spell, TexSpells, F(16, 0, 16, 16), c.X, c.Y - c.H / 2 - 8, 16, 16).OwnerChar = c.Id;
	public void Ripple(int x, int y) => Add(VisualLayer.Ripple, TexEffects, F(0, 0, 16, 16), x * 16 + 8, y * 16 + 8, 9, 9);
	/// Flare
	public void Flare(CharState c, int rays, float radius, uint rgb) {
		var v = Add(VisualLayer.Mob, 0, default, c.X, c.Y, radius * 2, radius * 2);
		v.Class = VisualClass.Polygon; v.OwnerChar = c.Id; v.Flags = VisualFlags.Additive;
		v.VertexCount = 3 * rays; v.Vertices = new Vector2[v.VertexCount]; v.VertexColors = new uint[v.VertexCount];
		for (int i = 0; i < rays; i++) { // as VisualExport.polygon writes them
			v.Vertices[3 * i] = new Vector2(c.X, c.Y); v.VertexColors[3 * i] = rgb << 8 | 0xCC;
			for (int k = 0; k < 2; k++) { float a = (i * 2 + k) * Mathf.PI / rays; v.Vertices[3 * i + 1 + k] = new Vector2(c.X + Mathf.Cos(a) * radius, c.Y + Mathf.Sin(a) * radius); v.VertexColors[3 * i + 1 + k] = rgb << 8; }
		}
	}
	/// Chains.java: links of 6 px along the way
	public void Chain(Vector2 a, Vector2 b) {
		var d = b - a; int n = Mathf.RoundToInt(d.magnitude / 6);
		for (int i = 0; i < n; i++) { var p = a + d * ((i + 0.5f) / n); Add(VisualLayer.Mob, TexEffects, F(6, 16, 5, 6), p.x, p.y, 5, 6).Angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90; }
	}
	public void Wound(CharState c) { var v = Add(VisualLayer.Mob, TexEffects, F(16, 8, 16, 8), c.X, c.Y, 16, 8); v.Mul = 0xFF0000FF; v.OwnerChar = c.Id; }
	public void AimAt(CharState c) => Add(VisualLayer.Mob, TexIcons, F(0, 32, 16, 16), c.X, c.Y, 16, 16).OwnerChar = c.Id;
	/// Speck.HEALING: 1 s, rises 20 px/s
	public void Heal(CharState c) => Emitters.Add(() => {
		if (!Every(0.12f, 5)) return;
		float x = c.X + Rnd(-6, 6), y = c.Y + Rnd(-7, 7);
		Add(VisualLayer.Emitter, TexSpecks, F(SpeckSheet.Healing * 7, 0, 7, 7), x, y, 7, 7, 1, (o, t) => { o.Y = y - 20 * t; Alpha(o, 1 - t); }).OwnerChar = c.Id;
	});
	/// SnowParticle: 1.2 s, falls 5 to 8 px/s
	public void Snow(int x, int y) => Emitters.Add(() => {
		if (!Every(0.05f, x)) return;
		float x0 = x * 16 + Rnd(0, 16), y0 = y * 16 + Rnd(0, 16), sp = Rnd(5, 8);
		Add(VisualLayer.Gas, Solid(0xFFFFFFFF), One, x0, y0, 1.6f, 1.6f, 1.2f, (o, t) => { o.Y = y0 + sp * t; Alpha(o, Mathf.Min(t, 1.2f - t) * 3); });
	});
	public void Search(int x, int y) => Add(VisualLayer.CheckedCell, Solid(0x55AAFFFF), One, x * 16 + 8, y * 16 + 8, 12, 12).Mul = 0xFFFFFF99;

	/// MissileSprite: 240 px/s, spinning
	public VisualState Throw(CharState from, CharState to, float spin) {
		float x0 = from.X, y0 = from.Y, d = new Vector2(to.X - x0, to.Y - y0).magnitude;
		var v = Add(VisualLayer.Mob, TexItems, F(32, 16 * 9, 16, 16), x0, y0, 16, 16, d / 240, (o, t) => {
			o.X = x0 + (to.X - x0) * t * 240 / d; o.Y = y0 + (to.Y - y0) * t * 240 / d; o.Angle = t * spin; });
		return v;
	}

	public Texture2D Shot(int w, int h, Vector3 localEye, Vector3 localLook, float fov) {
		var cam = TheRig.Camera;
		Aim(localEye, localLook, fov);
		var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		cam.targetTexture = rt;
		cam.aspect = (float)w / h;
		Fx.LateUpdate(0.0001f);
		cam.Render();
		RenderTexture.active = rt;
		var t = new Texture2D(w, h, TextureFormat.RGB24, false);
		t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
		RenderTexture.active = null; cam.targetTexture = null;
		UnityEngine.Object.DestroyImmediate(rt);
		return t;
	}
	public void Aim(Vector3 localEye, Vector3 localLook, float fov) {
		var cam = TheRig.Camera.transform;
		TheRig.Camera.fieldOfView = fov;
		cam.position = World.Root.TransformPoint(localEye);
		cam.rotation = Quaternion.LookRotation(World.Root.TransformPoint(localLook) - cam.position);
	}

	public void Dispose() {
		Fx.Dispose();
		UnityEngine.Object.DestroyImmediate(scene);
		foreach (var m in materials) UnityEngine.Object.DestroyImmediate(m);
	}
}
}
