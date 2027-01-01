// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using SPDVR.UI;
using UnityEngine;
using UnityEngine.TestTools;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using Terrain = SPDVR.Terrain;

namespace SPDVR.Tests.UI {

/// The real UiSystem on a real connection to a small host inside the test, rendered with URP. Pictures go to
/// quest/unity/Logs/ui-shots. Needs a graphics device: do not run with -nographics.
public class UiSceneTests {
	// ---------------------------------------------------------------- the stand-ins

	sealed class Host : IDisposable {
		readonly TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
		TcpClient client;
		readonly ByteWriter w = new ByteWriter(1 << 20);
		uint tick;
		public readonly List<string> Got = new List<string>();
		public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
		byte[] inbox = new byte[0];

		public Host() { listener.Start(); }
		public void Accept() { client = listener.AcceptTcpClient(); client.NoDelay = true; }
		public void Drop() { client.Close(); listener.Stop(); }
		public Host Add(byte type, Action<ByteWriter> body) { w.Begin(type); body(w); w.End(); return this; }
		public void Tick() {
			w.Begin(Msg.TickEnd).U32(++tick).F32(1 / 60f); w.End();
			client.GetStream().Write(w.Data, 0, w.Length);
			w.Clear();
		}
		/// Reads what the client sent, as "type:payload in short".
		public void Read() {
			var s = client.GetStream();
			var b = new byte[65536];
			while (s.DataAvailable) { int n = s.Read(b, 0, b.Length); int o = inbox.Length; Array.Resize(ref inbox, o + n); Buffer.BlockCopy(b, 0, inbox, o, n); }
			int at = 0;
			while (inbox.Length - at >= 4) {
				int len = BitConverter.ToInt32(inbox, at);
				if (inbox.Length - at - 4 < len) break;
				int p = at + 5, type = inbox[at + 4];
				if (type == Msg.CPointer) Got.Add((PointerPhase)inbox[p] + " " + Mathf.RoundToInt(BitConverter.ToSingle(inbox, p + 3)) + "," + Mathf.RoundToInt(BitConverter.ToSingle(inbox, p + 7)));
				else if (type == Msg.CHandleCell) Got.Add("Cell " + BitConverter.ToInt32(inbox, p));
				else if (type == Msg.CQuickSlot) Got.Add("Slot " + inbox[p] + " " + inbox[p + 1]);
				else if (type == Msg.CText) Got.Add((TextKind)inbox[p] + ":" + System.Text.Encoding.UTF8.GetString(inbox, p + 3, BitConverter.ToUInt16(inbox, p + 1)));
				else if (type == Msg.CGameAction) Got.Add("Action " + System.Text.Encoding.UTF8.GetString(inbox, p + 2, BitConverter.ToUInt16(inbox, p)) + " " + inbox[at + 3 + len]);
				at += 4 + len;
			}
			var rest = new byte[inbox.Length - at];
			Buffer.BlockCopy(inbox, at, rest, 0, rest.Length);
			inbox = rest;
		}
		public void Dispose() { client?.Close(); listener.Stop(); }
	}

	sealed class Rig : IRig {
		public bool IsXR => true;
		public Transform Root { get; }
		public Camera Camera { get; }
		public float EyeHeight => Camera.transform.localPosition.y;
		public HandState Left { get; } = new HandState();
		public HandState Right { get; } = new HandState();
		readonly Transform[] anchors = new Transform[2];
		public Transform Anchor(Hand hand) => anchors[(int)hand];
		public void Haptic(Hand hand, float strength, float seconds) { }
		public bool CameraOverride { get; set; }
		public Rig(Transform parent) {
			Root = new GameObject("Rig").transform;
			Root.SetParent(parent, false);
			Root.localPosition = new Vector3(5, 0, -5); // the middle of cell 2,2
			Root.localRotation = Quaternion.Euler(0, 90, 0);
			var o = new GameObject("Head");
			o.transform.SetParent(Root, false);
			o.transform.localPosition = new Vector3(0, 1.65f, 0);
			Camera = o.AddComponent<Camera>();
			Camera.clearFlags = CameraClearFlags.SolidColor;
			Camera.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
			Camera.nearClipPlane = 0.05f;
			Camera.fieldOfView = 80;
			Camera.aspect = 1400f / 1100;
			Camera.enabled = false;
			for (int i = 0; i < 2; i++) { anchors[i] = new GameObject((Hand)i + " hand").transform; anchors[i].SetParent(Root, false); }
			Left.Tracked = Right.Tracked = true;
			Hold(Left, new Vector3(-0.3f, 0.9f, 0.1f), new Vector3(0, -1, 0.2f));
			Hold(Right, new Vector3(0.3f, 0.9f, 0.1f), new Vector3(0, -1, 0.2f));
		}
		/// Position and pointing direction in rig space.
		public void Hold(HandState h, Vector3 at, Vector3 dir) {
			h.Position = h.AimPosition = Root.TransformPoint(at);
			h.Rotation = h.AimRotation = Root.rotation * Quaternion.LookRotation(dir);
			anchors[h == Left ? 0 : 1].SetPositionAndRotation(h.Position, h.Rotation);
		}
	}

	sealed class Space : IWorldSpace {
		public Transform Root { get; }
		public ViewMode Mode { get; set; }
		public float CellSize => Root.localScale.x;
		public Signal ModeChanged { get; } = new Signal();
		public Space(Transform parent) { Root = new GameObject("World").transform; Root.SetParent(parent, false); Root.localScale = Vector3.one * 2; }
	}

	const int SW = 1280, SH = 800;
	static readonly Color32 Mark = new Color32(255, 0, 255, 255);

	GameObject scene;
	Host host;
	Rig rig;
	Space space;
	GameContext ctx;
	UiSystem ui;
	SPDVR.Fx.FxSettings effects;
	string data, shots;
	Color32[] picture;
	readonly List<Vector2Int> marks = new List<Vector2Int>();
	Texture2D shot;

	[SetUp] public void Up() {
		shots = Path.Combine(Application.dataPath, "../Logs/ui-shots");
		Directory.CreateDirectory(shots);
		data = Path.Combine(Application.temporaryCachePath, "ui-test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(data);
		scene = new GameObject("UI test");
		host = new Host();
		rig = new Rig(scene.transform);
		space = new Space(scene.transform);
		var options = new LaunchOptions { Data = data };
		var state = new GameState(); var textures = new GameTextures(); var surface = new UiSurface();
		ctx = new GameContext(options, state, new BridgeClient(state, textures, surface), textures, surface, scene.transform, new HostLauncher(options));
		ctx.Provide<IRig>(rig);
		ctx.Provide<IWorldSpace>(space);
		ctx.Provide(effects = new SPDVR.Fx.FxSettings());
		ui = new UiSystem();
		typeof(GameSystem).GetMethod("Attach", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { ctx });
		ui.Init();
		ui.Start();
		ctx.Client.Connect(host.Port, "");
		host.Accept();
		host.Add(Msg.HelloAck, w => w.U16(1).Str("test").Bool(true));
		foreach (string s in new[] { "interfaces/status_pane.png", "interfaces/menu_pane.png", "interfaces/toolbar.png", "interfaces/chrome.png", "sprites/items.png" })
			Assert.IsTrue(ctx.Textures.Load(s).Ok, s);
		picture = new Color32[SW * SH];
		marks.Clear();
	}

	[TearDown] public void Down() {
		ui.Dispose();
		ctx.Client.Dispose();
		ctx.Ui.Dispose();
		host.Dispose();
		Object.DestroyImmediate(scene);
		if (shot != null) Object.DestroyImmediate(shot);
		Directory.Delete(data, true);
	}

	/// Sends the tick and runs frames until it has arrived, then a few more.
	void Run(int frames = 1, bool tick = true) {
		if (tick) {
			int before = ctx.Client.TicksApplied;
			host.Tick();
			var until = DateTime.Now.AddSeconds(10);
			while (ctx.Client.TicksApplied == before) { ctx.Client.Pump(); Thread.Sleep(2); if (DateTime.Now > until) Assert.Fail("the tick did not arrive"); }
		}
		for (int i = 0; i < frames; i++) { ctx.Client.Pump(); ui.Update(1 / 72f); ui.LateUpdate(1 / 72f); }
	}

	// ---------------------------------------------------------------- pictures

	void Fill(int x, int y, int w, int h, Color32 c) {
		for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) if ((uint)i < SW && (uint)j < SH) picture[j * SW + i] = c;
	}

	/// A frame of the game's own art, four times enlarged, premultiplied.
	void Art(string path, int fx, int fy, int fw, int fh, int x, int y, int w = 0, int h = 0) {
		var t = ctx.Textures.Load(path);
		var c = new Color32[fw * fh];
		t.CopyFrame(new TexFrame { X = (short)fx, Y = (short)fy, W = (short)fw, H = (short)fh }, c);
		if (w == 0) { w = fw * 4; h = fh * 4; }
		for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) {
			// nine-patch of 6 px margins when stretched
			int sx = Stretch(i / 4, w / 4, fw), sy = Stretch(j / 4, h / 4, fh);
			var p = c[sy * fw + sx];
			if (p.a == 0 || (uint)(x + i) >= SW || (uint)(y + j) >= SH) continue;
			picture[(y + j) * SW + x + i] = new Color32((byte)(p.r * p.a / 255), (byte)(p.g * p.a / 255), (byte)(p.b * p.a / 255), p.a);
		}
	}
	static int Stretch(int i, int size, int from) => size == from ? i : i < 6 ? i : i >= size - 6 ? from - (size - i) : 6 + (i - 6) % (from - 12);

	/// Text as large as the game draws it: 6 game px = 24 surface px, in the same font.
	void Words(params (string text, int x, int y, int size)[] lines) {
		var o = new GameObject("Painter");
		o.transform.position = new Vector3(0, -5000, 0);
		var cam = o.AddComponent<Camera>();
		cam.orthographic = true; cam.orthographicSize = SH / 2f; cam.aspect = SW / (float)SH;
		cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear;
		cam.nearClipPlane = 0.1f; cam.farClipPlane = 20; cam.enabled = false;
		var mesh = new UiMesh();
		var sheet = new PixelSheet { Ref = new Vector2(SW / 2f, SH / 2f), Mpp = 1 };
		for (int n = 0; n < 3; n++) { mesh.Clear(); foreach (var l in lines) mesh.Text(sheet, l.text, l.x, l.y, l.size, Color.white, UiMesh.Align.Left, 0, 10); }
		var d = new UiDrawable("Words", o.transform, UiAssets.WidgetMaterial(1), 4000);
		d.Mat.mainTexture = UiAssets.Font.material.mainTexture;
		mesh.Apply(d.Mesh);
		var t = Render(cam, SW, SH);
		var c = t.GetPixels32();
		for (int y = 0; y < SH; y++) for (int x = 0; x < SW; x++) {
			var p = c[(SH - 1 - y) * SW + x];
			if (p.r > 40) picture[y * SW + x] = p.r > 200 ? new Color32(255, 255, 255, 255) : new Color32(p.r, p.g, p.b, 255);
		}
		d.Dispose();
		Object.DestroyImmediate(o);
	}

	Texture2D Render(Camera cam, int w, int h) {
		var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
		cam.targetTexture = rt;
		cam.Render();
		cam.targetTexture = null;
		var old = RenderTexture.active;
		RenderTexture.active = rt;
		if (shot != null) Object.DestroyImmediate(shot);
		shot = new Texture2D(w, h, TextureFormat.RGBA32, false);
		shot.ReadPixels(new Rect(0, 0, w, h), 0, 0);
		shot.Apply();
		RenderTexture.active = old;
		rt.Release();
		Object.DestroyImmediate(rt);
		return shot;
	}

	void Shoot(string name, float pitch = 0, float yaw = 0, float fov = 80) {
		rig.Camera.fieldOfView = fov;
		rig.Camera.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
		var t = Render(rig.Camera, 1400, 1100);
		File.WriteAllBytes(Path.Combine(shots, name + ".png"), t.EncodeToPNG());
	}

	/// How many different colours the last picture has within that object's bounds.
	int ColoursOf(string name) {
		var o = GameObject.Find(name);
		Assert.IsNotNull(o, name);
		var b = o.GetComponent<Renderer>().bounds;
		rig.Camera.aspect = shot.width / (float)shot.height;
		Vector3 a = rig.Camera.WorldToViewportPoint(b.min), c = rig.Camera.WorldToViewportPoint(b.max);
		var size = new Vector3(shot.width, shot.height, 0);
		a.Scale(size); c.Scale(size);
		var found = new HashSet<int>();
		for (int y = (int)Mathf.Min(a.y, c.y); y <= Mathf.Max(a.y, c.y); y++) for (int x = (int)Mathf.Min(a.x, c.x); x <= Mathf.Max(a.x, c.x); x++) {
			Color32 k = shot.GetPixel(x, y);
			found.Add(k.r >> 4 << 8 | k.g >> 4 << 4 | k.b >> 4);
		}
		return found.Count;
	}

	void MarkAt(int x, int y) { Fill(x - 7, y - 7, 14, 14, Mark); marks.Add(new Vector2Int(x, y)); }

	/// Every mark on a shown panel must be magenta where the panel says it is. Returns how many were in the picture.
	readonly HashSet<Vector2Int> seenMarks = new HashSet<Vector2Int>();
	int CheckMarks(RegionKind except = RegionKind.Full) {
		int seen = 0;
		foreach (var m in marks)
			foreach (var p in ui.SurfacePanels) {
				if (!p.Used || !p.Shown || except != RegionKind.Full && p.Place.Kind == except || !p.Bounds.Contains(m.x, m.y)) continue;
				bool covered = false;
				foreach (var o in ui.SurfacePanels) covered |= o != p && o.Used && o.Place.Order > p.Place.Order && o.Place.Anchor == UiAnchor.Window && o.Bounds.Contains(m.x, m.y);
				if (covered) continue;
				var s = rig.Camera.WorldToScreenPoint(rig.Root.TransformPoint(p.PointAt(m)), Camera.MonoOrStereoscopicEye.Mono);
				float k = 1400f / rig.Camera.pixelWidth, k2 = 1100f / rig.Camera.pixelHeight;
				int x = Mathf.RoundToInt(s.x * k), y = Mathf.RoundToInt(s.y * k2);
				if (s.z < 0 || x < 0 || y < 0 || x >= 1400 || y >= 1100) continue;
				var c = shot.GetPixel(x, y);
				Assert.IsTrue(c.r > 0.6f && c.g < 0.35f && c.b > 0.6f, p.Place.Kind + " " + p.Place.Id + ": mark " + m + " is " + c + " at " + x + "," + y);
				seen++; seenMarks.Add(m);
			}
		return seen;
	}

	// ---------------------------------------------------------------- the game's side

	void SendPicture() => host.Add(Msg.UiFrame, w => {
		w.U16(SW).U16(SH).U16(0).U16(0).U16(SW).U16(SH).U8(0).U32(SW * SH * 4);
		var b = new byte[SW * SH * 4];
		for (int i = 0; i < picture.Length; i++) { var c = picture[i]; b[4 * i] = c.r; b[4 * i + 1] = c.g; b[4 * i + 2] = c.b; b[4 * i + 3] = c.a; }
		w.Bytes(b, 0, b.Length);
	});

	void SendRegions(params (RegionKind kind, int id, int x, int y, int w, int h)[] r) => host.Add(Msg.Regions, w => {
		w.U8(r.Length);
		foreach (var q in r) w.U8((int)q.kind).I32(q.id).U16(q.x).U16(q.y).U16(q.w).U16(q.h).Str(q.kind.ToString());
	});

	void SendScene(string name, bool inGame) => host.Add(Msg.Scene, w => w.Str(name).Bool(inGame).Bool(inGame));

	/// A room of 5x5 cells with walls around; the hero in its middle, or right before the wall in the east.
	void SendLevel(int heroX = 2) {
		const int n = 5;
		host.Add(Msg.Level, w => w.I32(1).I32(1).I32(0).U8(0).Str("SewerLevel").U16(n).U16(n).Str("environment/tiles_sewers.png").Str("environment/water0.png").U8(0).I32(8).I32(7).I32(8));
		host.Add(Msg.Cells, w => {
			w.U32(n * n);
			for (int i = 0; i < n * n; i++) {
				bool wall = i % n == 0 || i % n == n - 1 || i / n == 0 || i / n == n - 1;
				w.I32(i).U8(wall ? Terrain.WALL : Terrain.EMPTY).U8(5).U8(0).U16(0).U16(0).U16(0).U32(0);
			}
		});
		host.Add(Msg.Chars, w => {
			w.U16(1).I32(1).I32(1).Bool(true).Str("Hero").U8(0).I32(2 * n + heroX).I32(0).U16(0).U16(0).U16(12).U16(15);
			w.F32(heroX * 16 + 8).F32(2 * 16 + 8).F32(12).F32(15).U8(0).U8(0).U32(0xFFFFFFFF).U32(0x80808080).I32(20).I32(20).I32(0).U32(0);
		});
		rig.Root.localPosition = new Vector3(heroX * 2 + 1, 0, -5);
	}

	void SendPlayer(int hp, int gold = 0, int usedUp = 2) {
		host.Add(Msg.Texture, w => w.I32(9).U8(0).Str("sprites/items.png").U16(256).U16(512));
		host.Add(Msg.Player, w => {
			w.I32(hp).I32(20).I32(0).I32(1).I32(3).I32(10).I32(10).I32(gold).I32(0).I32(1).I32(12).Bool(true).Bool(false).U8(0).F32(0).I32(8);
			for (int i = 0; i < 4; i++) w.Bool(false).I32(0).U16(0).U16(0).U16(0).U16(0).Str("");
			w.U8(6);
			for (int i = 0; i < 6; i++) w.Bool(i < 4).I32(9).U16(16 * i).U16(16 * 22).U16(16).U16(16).I32(i == 1 ? 3 : i == usedUp ? 0 : 1).Bool(i != usedUp).Str(i == 1 ? "3" : i == 2 ? "2/3" : i == usedUp ? "0" : "").U32(0xFFFFFFFF).Str(i == 2 ? "+2" : "").U32(0xFF44FF44).I32(i == 0 ? 9 : -1).U16(0).U16(16 * 22).U16(7).U16(7).Str(i < 4 ? new[] { "Potion of healing", "Throwing stones", "Wand of magic missile", "Cloth armor" }[i] : "");
			w.U8(0).I32(-1);
		});
	}

	static readonly (RegionKind, int, int, int, int, int)[] Hud = {
		(RegionKind.Status, 1, 0, 0, 350, 152), (RegionKind.Menu, 2, 1150, 0, 130, 90), (RegionKind.Toolbar, 3, 280, 696, 720, 104),
		(RegionKind.Log, 4, 0, 590, 540, 100), (RegionKind.Tag, 5, 1184, 596, 96, 96), (RegionKind.BossBar, 8, 480, 28, 260, 64) };

	void PaintHud() {
		Art("interfaces/status_pane.png", 0, 0, 82, 38, 0, 0);
		Art("interfaces/status_pane.png", 0, 40, 50, 4, 120, 8);
		Art("interfaces/menu_pane.png", 0, 0, 32, 20, 1152, 0);
		for (int i = 0; i < 7; i++) Art("interfaces/toolbar.png", 88, 0, 18, 24, 290 + i * 74, 700);
		for (int i = 0; i < 2; i++) Art("interfaces/toolbar.png", 24 + i * 20, 0, 20, 26, 820 + i * 84, 696);
		Fill(1184, 596, 96, 96, new Color32(120, 60, 40, 255));
		Fill(480, 28, 260, 64, new Color32(70, 60, 50, 255));
		Words(("You see a marsupial rat nearby. It has not noticed you.", 6, 620, 24), ("You found a potion of healing!", 6, 660, 24), ("20/20", 128, 16, 12));
		MarkAt(60, 60); MarkAt(1200, 40); MarkAt(640, 760); MarkAt(24, 680); MarkAt(1230, 640); MarkAt(600, 60);
	}

	void EnterDungeon(int heroX = 2, params (RegionKind, int, int, int, int, int)[] windows) {
		SendScene("GameScene", true);
		SendLevel(heroX);
		SendPlayer(20);
		SendPicture();
		var all = new List<(RegionKind, int, int, int, int, int)>(Hud);
		all.AddRange(windows);
		SendRegions(all.ToArray());
		Run(80);
	}

	GameObject Block(Vector3 rigPoint, Vector3 size, Color c) {
		var o = GameObject.CreatePrimitive(PrimitiveType.Cube);
		o.transform.SetParent(rig.Root, false);
		o.transform.localPosition = rigPoint;
		o.transform.localScale = size;
		var m = Materials.Create("SPDVR/Unlit", "block");
		o.GetComponent<MeshRenderer>().sharedMaterial = m;
		var mesh = Object.Instantiate(o.GetComponent<MeshFilter>().sharedMesh);
		var colors = new Color[mesh.vertexCount];
		for (int i = 0; i < colors.Length; i++) colors[i] = c;
		mesh.colors = colors;
		o.GetComponent<MeshFilter>().sharedMesh = mesh;
		return o;
	}

	// ---------------------------------------------------------------- tests

	// FAILS IF: a mark on any HUD panel is not where the pointer code expects it, fewer than 12 marks are seen in the four
	// views, or one of them in none.
	// Picture hud-*.png would be wrong with: mirrored or upside-down art, text that cannot be read, panels over each other.
	[Test] public void HudIsWhereItIsTouched() {
		PaintHud();
		rig.Hold(rig.Left, new Vector3(-0.16f, 1.38f, 0.36f), Vector3.forward);
		EnterDungeon();
		Shoot("hud-ahead");
		int n = CheckMarks(RegionKind.Log); // it fades behind the raised wrist
		rig.Camera.transform.localRotation = Quaternion.Euler(10, -34, 0); Run(40, false);
		Shoot("hud-wrist", 10, -34);
		n += CheckMarks(RegionKind.Log);
		rig.Camera.transform.localRotation = Quaternion.identity;
		rig.Hold(rig.Left, new Vector3(-0.3f, 0.9f, 0.1f), new Vector3(0, -1, 0.2f));
		rig.Camera.transform.localRotation = Quaternion.Euler(12, 0, 0); Run(60, false); // what is fixed in the view comes along
		Shoot("hud-lowered", 12);
		n += CheckMarks();
		rig.Camera.transform.localRotation = Quaternion.Euler(32, 0, 0); Run(60, false);
		Shoot("hud-down", 32);
		n += CheckMarks();
		Assert.GreaterOrEqual(n, 12);
		Assert.AreEqual(marks.Count, seenMarks.Count, "marks that no view showed");
	}

	// FAILS IF: a mark on either of two stacked windows is not where the pointer code expects it, the HUD behind shows
	// window pixels, anything of the dungeon (high grass) 30 cm before the window hides a part of it, or a click there does not reach the
	// game at the aimed pixel within 3 px.
	[Test] public void WindowsStackAndTakeClicks() {
		PaintHud();
		Art("interfaces/chrome.png", 0, 0, 20, 20, 340, 60, 600, 680);
		Art("interfaces/chrome.png", 0, 0, 20, 20, 440, 300, 480, 280);
		Words(("Backpack", 540, 100, 36), ("Potion of healing", 460, 340, 32), ("This elixir will instantly return", 470, 400, 24), ("you to full health.", 470, 432, 24));
		marks.Clear();
		MarkAt(380, 100); MarkAt(900, 700); MarkAt(480, 540); MarkAt(880, 340);
		EnterDungeon(2, (RegionKind.Window, 20, 340, 60, 600, 680), (RegionKind.Window, 21, 440, 300, 480, 280));
		Shoot("windows");
		Assert.AreEqual(4, CheckMarks());
		foreach (var p in ui.SurfacePanels) if (p.Used && p.Shown && p.Place.Anchor == UiAnchor.Hud) Assert.IsFalse(p.Bounds.Overlaps(new PxRect(340, 60, 600, 680)), p.Place.Kind.ToString());

		var top = Find(RegionKind.Window, 21);
		Vector3 aim = top.PointAt(new Vector2(700, 520)), eye = new Vector3(0, 1.65f, 0);
		var grass = Block(aim + (eye - aim).normalized * 0.3f, new Vector3(3, 3, 0.04f), Color.green);
		Shoot("windows-grass");
		Assert.AreEqual(4, CheckMarks(), "behind the grass");
		Assert.IsTrue(shot.GetPixel(40, 550).g > 0.6f, "this check sees nothing: no grass");
		Object.DestroyImmediate(grass);

		var from = new Vector3(0.25f, 1.2f, 0.15f);
		rig.Hold(rig.Right, from, aim - from);
		Run(20, false);
		rig.Right.Trigger.Set(true, 0.01f); Run(5, false);
		rig.Right.Trigger.Set(false, 0.01f); Run(5, false);
		Thread.Sleep(100);
		host.Read();
		var clicks = host.Got.FindAll(g => g.StartsWith("Down") || g.StartsWith("Up") || g.StartsWith("Move"));
		Assert.AreEqual(2, clicks.Count, string.Join(" ", clicks));
		var at = clicks[0].Split(' ')[1].Split(',');
		Assert.AreEqual(700, int.Parse(at[0]), 3); Assert.AreEqual(520, int.Parse(at[1]), 3);
		Assert.IsTrue(clicks[1].StartsWith("Up"));
	}

	SurfacePanel Find(RegionKind k, int id) { foreach (var p in ui.SurfacePanels) if (p.Used && p.Place.Kind == k && p.Place.Id == id) return p; throw new Exception("no " + k); }

	// FAILS IF: with a wall or grass 25 cm before the eyes the direction circles or their pictures are hidden, a mark on the hot bar, the log, the boss's health, a tag or the bag is hidden, or
	// the mini map is not exactly the picture that it is without.
	[Test] public void NothingHidesTheDisplay() {
		PaintHud();
		marks.Clear(); MarkAt(640, 760); MarkAt(24, 680); MarkAt(1230, 640); MarkAt(600, 60); MarkAt(560, 480); MarkAt(1100, 560);
		EnterDungeon(3, (RegionKind.InventoryPane, 30, 532, 472, 560, 200));
		rig.Hold(rig.Left, new Vector3(-0.3f, 0.9f, 0.1f), new Vector3(0, -1, 0.2f));
		host.Add(Msg.Texture, w => w.I32(9).U8(0).Str("sprites/items.png").U16(256).U16(512));
		host.Add(Msg.Sight, w => w.U16(1).I32(7).I32(14).U8(3).I32(9).U16(16).U16(16 * 22).U16(16).U16(16).Str("marsupial rat"));
		rig.Camera.transform.localRotation = Quaternion.Euler(12, 0, 0); Run(60);
		Shoot("display-free", 12);
		Assert.Greater(ColoursOf("Pictures"), 6, "no circle: this check sees nothing");
		int free = CheckMarks();
		Assert.Greater(free, 3);
		var map = ui.Map; var before = new List<Color32>();
		for (int i = 0; i < 25; i++) before.Add(OnMap(map.At(i % 5, i / 5)));
		Block(new Vector3(0, 1.5f, 0.3f), new Vector3(6, 6, 0.1f), Color.green);
		Shoot("display-wall", 12);
		Assert.IsTrue(shot.GetPixel(700, 560).g > 0.6f, "this check sees nothing: no wall");
		Assert.AreEqual(free, CheckMarks());
		Assert.Greater(ColoursOf("Pictures"), 6, "the circle is hidden");
		for (int i = 0; i < 25; i++) { Color32 a = before[i], b = OnMap(map.At(i % 5, i / 5)); Assert.Less(Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b), 12, "mini map, cell " + i); }
	}

	// FAILS IF: with a wall 1 m before the eyes a mark on the window is hidden, the window stands behind the wall, or
	// it looks more than 1 percent smaller or larger than without the wall.
	[Test] public void WindowsStayBeforeWalls() {
		Art("interfaces/chrome.png", 0, 0, 20, 20, 340, 60, 600, 680);
		MarkAt(380, 100); MarkAt(900, 700); MarkAt(640, 400);
		EnterDungeon(3, (RegionKind.Window, 20, 340, 60, 600, 680));
		Block(new Vector3(0, 1.5f, 1.05f), new Vector3(6, 3, 0.1f), new Color(0.3f, 0.2f, 0.2f)); // the wall's face at 1 m
		Shoot("wall");
		Assert.AreEqual(3, CheckMarks());
		var p = Find(RegionKind.Window, 20);
		var eye = new Vector3(0, 1.65f, 0);
		Assert.Less(p.PointAt(new Vector2(640, 400)).z, 1f);
		float angle = Vector3.Angle(p.PointAt(new Vector2(340, 400)) - eye, p.PointAt(new Vector2(940, 400)) - eye);
		space.Mode = ViewMode.Diorama; // no walls there
		Run(150, false);
		Assert.Greater(p.PointAt(new Vector2(640, 400)).z, 1.2f);
		Assert.AreEqual(angle, Vector3.Angle(p.PointAt(new Vector2(340, 400)) - eye, p.PointAt(new Vector2(940, 400)) - eye), angle * 0.01f);
	}

	// FAILS IF: in the start menu, on a loading screen or at the alchemy pot a turn by 45 degrees to the right does not bring the menu and the room 45 degrees to the left at once,
	// the menu comes back by itself from there, or is not before him again after he has turned his back to it. Or one in the dungeon moves anything.
	[Test] public void TurningInMenus([Values("TitleScene", "AlchemyScene", "InterlevelScene")] string scene) {
		SendScene(scene, false); SendPicture(); SendRegions((RegionKind.Full, 0, 0, 0, SW, SH)); Run(80);
		var p = Find(RegionKind.Full, 0);
		float Off() => Mathf.DeltaAngle(0, YawOf(p));
		float room = GameObject.Find("Lobby")?.transform.localEulerAngles.y ?? 0;
		Assert.AreEqual(0, Off(), 1);
		ui.TurnInMenu(45); Run(2); Assert.AreEqual(-45, Off(), 1);
		if (GameObject.Find("Lobby") != null) Assert.AreEqual(-45, Mathf.DeltaAngle(room, GameObject.Find("Lobby").transform.localEulerAngles.y), 1);
		Run(200); Assert.AreEqual(-45, Off(), 1, "it came back");
		ui.TurnInMenu(-45); Run(2); Assert.AreEqual(0, Off(), 1);
		ui.TurnInMenu(135); Run(400); Assert.Less(Mathf.Abs(Off()), 5, "behind him for good");
	}

	// FAILS IF: a loading screen that comes while he looks anywhere in the dungeon, also after turns with the stick, is not before him at once;
	// or if it stays behind him when he turns his back to it.
	[Test] public void LoadingScreensComeBeforeHim([Values(0, 90, 180, -135)] int looks) {
		EnterDungeon();
		rig.Root.Rotate(0, 90, 0);
		rig.Camera.transform.localRotation = Quaternion.Euler(0, looks, 0); Run(30, false);
		SendScene("InterlevelScene", false); SendPicture(); SendRegions((RegionKind.Full, 0, 0, 0, SW, SH)); Run(5);
		float Off(float from) => Mathf.Abs(Mathf.DeltaAngle(from, YawOf(Find(RegionKind.Full, 0))));
		Assert.Less(Off(looks), 2, "not before him");
		rig.Camera.transform.localRotation = Quaternion.Euler(0, looks + 180, 0); Run(400, false);
		Assert.Less(Off(looks + 180), 5, "behind him for good");
	}

	// FAILS IF: the menu panel's marks are misplaced, or the lobby is missing (the corners of the picture stay black).
	// Picture lobby*.png would be wrong with: holes in the walls, inside-out boxes, no torches, a panel sunk into stone.
	[Test] public void MenuHangsInTheLobby() {
		Fill(0, 0, SW, SH, new Color32(20, 24, 30, 255));
		Art("interfaces/chrome.png", 0, 0, 20, 20, 400, 420, 480, 88);
		Words(("Shattered Pixel Dungeon", 400, 200, 48), ("Enter the Dungeon", 480, 465, 36));
		MarkAt(40, 40); MarkAt(1240, 760); MarkAt(640, 600);
		SendScene("TitleScene", false);
		SendPicture();
		SendRegions((RegionKind.Full, 0, 0, 0, SW, SH));
		Run(80);
		Shoot("lobby");
		Assert.AreEqual(3, CheckMarks());
		float light = 0;
		foreach (var q in new[] { new Vector2Int(60, 60), new Vector2Int(1340, 60), new Vector2Int(60, 1040), new Vector2Int(1340, 1040) }) light += shot.GetPixel(q.x, q.y).maxColorComponent;
		Assert.Greater(light, 0.1f, "no lobby");
		Shoot("lobby-side", 5, 110);
	}

	// FAILS IF: a key does not reach the game as its character, or the board or keyboard is not in view.
	// Pictures keyboard.png, settings.png would be wrong with: missing glyphs, labels outside their buttons, clipped rows.
	[Test] public void KeyboardAndSettings() {
		Art("interfaces/chrome.png", 0, 0, 20, 20, 340, 100, 600, 300);
		EnterDungeon(2, (RegionKind.Window, 20, 340, 100, 600, 300));
		host.Add(Msg.TextInput, w => w.Bool(true).Bool(false).Str("ABC").U16(20));
		Run(30);
		Assert.IsTrue(ui.Keyboard.Shown);
		Shoot("keyboard", 22);
		var k = ui.Keyboard;
		int key = -1;
		for (int i = 0; i < k.Count; i++) if (k.IsButton(i) && k.TextOf(i) == "q") key = i;
		Assert.GreaterOrEqual(key, 0);
		var r = k.RectOf(key);
		Vector3 aim = k.PointAt(new Vector2(r.X + r.W / 2, r.Y + r.H / 2)), from = new Vector3(0.2f, 1.25f, 0.05f);
		rig.Hold(rig.Right, from, aim - from);
		Run(20, false);
		rig.Right.Trigger.Set(true, 0.01f); Run(3, false); rig.Right.Trigger.Set(false, 0.01f); Run(3, false);
		Thread.Sleep(100);
		host.Read();
		CollectionAssert.Contains(host.Got, "Insert:q");
		k.Model.Press(new KeyDef { Action = KeyAction.Accents });
		k.Model.Press(new KeyDef { Action = KeyAction.Shift });
		Run(3, false);
		Shoot("keyboard-accents", 30, 0, 50);
		host.Add(Msg.TextInput, w => w.Bool(false).Bool(false).Str("").U16(0));
		ui.OpenSettings();
		Run(10);
		Assert.IsFalse(ui.Keyboard.Shown);
		Shoot("settings", 0, 0, 60);
	}

	/// Opens the wheel of the controls, which are not here.
	QuickWheel Wheel(bool open) {
		var wheel = ctx.Get<QuickWheel>();
		if (wheel == null) ctx.Provide(wheel = new QuickWheel());
		if (open) wheel.ShowItems(new HandInput { AimOrigin = new Vector3(0.2f, 1.4f, 0.1f), AimDirection = Vector3.forward }, new Vector3(0, 1.65f, 0), Quaternion.identity, 6); else wheel.Close();
		return wheel;
	}

	// FAILS IF: one of the four items is not drawn in its slot (fewer than 5 colours there) or an empty slot has one, the
	// log stays visible through the wrist's panel held before it, or damage and a
	// pickup leave no text on the wrist. Pictures wheel.png, wrist.png would be wrong with: icons missing, cut or upside
	// down, no red "-7" over the status.
	// FAILS IF: an item one has is drawn in the wheel with any tint or see-through, or one that is used up (while the wheel is open) is not
	// faded like in the original's slots, a count, the charges, the upgrades or the small picture of a known potion is missing, or has colours of its own; or it is faded still when there is some again.
	void ItemsAreVividUntilUsedUp() {
		Color32 Of(int i) { var m = GameObject.Find("Icon " + i).GetComponent<MeshFilter>().sharedMesh; return m.colors32[0]; }
		// the numbers: "3", "2/3" and "+2", each letter five times (with its edge), and the small picture on the potion alone
		SendPlayer(20, 0, -1); Run(3);
		Assert.AreEqual(5 * 4 * ("3".Length + "2/3".Length + "+2".Length) + 4 * "Tilt to an item".Length, GameObject.Find("Slot text").GetComponent<MeshFilter>().sharedMesh.vertexCount, "numbers");
		for (int i = 0; i < 6; i++) Assert.AreEqual(i == 0, GameObject.Find("Mark " + i).GetComponent<Renderer>().enabled, "small picture " + i);
		foreach (int out_ in new[] { 0, 1, -1 }) {
			SendPlayer(20, 0, out_); Run(3);
			for (int i = 0; i < 4; i++) { var c = Of(i); Assert.AreEqual((255, 255, 255), ((int)c.r, (int)c.g, (int)c.b)); if (i == out_) Assert.Less(c.a, 80, "used up " + i); else Assert.AreEqual(255, c.a, "one has " + i); }
		}
	}

	[Test] public void WheelAndWrist() {
		PaintHud();
		EnterDungeon();
		rig.Hold(rig.Left, new Vector3(-0.16f, 1.46f, 0.25f), new Vector3(0, 0.1f, 1));
		Run(12, false);
		Assert.Less(Find(RegionKind.Log, 4).Draw.Fade, 0.2f, "the log behind the wrist");
		Wheel(true); Run(3, false);
		Assert.IsTrue(ui.WheelOpen);
		Shoot("wheel", 8, 8, 70);
		for (int i = 0; i < 4; i++) Assert.GreaterOrEqual(ColoursOf("Icon " + i), 5, "the item in slot " + i);
		Assert.IsFalse(GameObject.Find("Icon 4")?.GetComponent<Renderer>().enabled ?? false, "an item in an empty slot");
		ItemsAreVividUntilUsedUp();
		Wheel(false);
		Assert.IsFalse(ui.WheelOpen);
		SendPlayer(13, 25);
		host.Add(Msg.Event, w => w.Str("pickup").I32(0).I32(0).Str("Potion of healing"));
		Run(12);
		Shoot("wrist", 12, -20, 50);
	}

	// FAILS IF: the view is not black right after a change of floor, not clear 1.5 s later, or a broken connection is
	// not explained after 2 s. Picture lost.png would be wrong with: text outside the board, no buttons.
	[Test] public void FadesAndLostConnection() {
		PaintHud();
		EnterDungeon();
		rig.Camera.backgroundColor = Color.white;
		host.Add(Msg.Regions, w => w.U8(0));
		Run(5);
		Shoot("fade-clear");
		Assert.Greater(shot.GetPixel(700, 550).r, 0.9f);
		SendScene("InterlevelScene", false); Run(1);
		SendScene("GameScene", true); SendLevel(); Run(1);
		Shoot("fade-black");
		Assert.Less(shot.GetPixel(700, 550).r, 0.05f);
		Run(108, false);
		Shoot("fade-after");
		Assert.Greater(shot.GetPixel(700, 550).r, 0.9f);
		host.Drop();
		var until = DateTime.Now.AddSeconds(5);
		while (ctx.State.Connected && DateTime.Now < until) { ctx.Client.Pump(); Thread.Sleep(5); }
		Assert.IsFalse(ctx.State.Connected);
		Run(150, false);
		Assert.IsTrue(ui.ConnectionBoard.Shown);
		Shoot("lost");
	}

	// FAILS IF: any of 144 quiet frames of the UI, with the HUD, a window and a hovering ray, allocates managed memory.
	[Test] public void QuietFramesAreCheap() {
		PaintHud();
		EnterDungeon(2, (RegionKind.Window, 20, 440, 160, 400, 380));
		var aim = Find(RegionKind.Window, 20).PointAt(new Vector2(600, 300));
		var from = new Vector3(0.25f, 1.2f, 0.15f);
		rig.Hold(rig.Right, from, aim - from);
		Run(200, false);
		TestDelegate frames = () => { for (int i = 0; i < 144; i++) { ui.Update(1 / 72f); ui.LateUpdate(1 / 72f); } };
		frames(); // compiled before it counts
		Assert.That(frames, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));
	}

	/// Presses a button of one of our panels as a ray would.
	static void Click(WidgetPanel p, string label) {
		for (int i = 0; i < p.Count; i++) {
			if (!p.IsButton(i) || p.TextOf(i) != label) continue;
			var r = p.RectOf(i);
			var at = new Vector2(r.X + r.W / 2, r.Y + r.H / 2);
			p.OnDown(1, at, false); p.OnUp(1, at);
			return;
		}
		Assert.Fail("no button " + label);
	}

	// FAILS IF: the card with the controls is not open in the lobby of a new player, comes back after it was closed, is
	// not opened by its button on the wrist, or lets the world have clicks; the small menu is not on the wrist or is
	// hidden by a blade held before it; the question for a target is missing, lower than the eyes, or its Cancel sends
	// anything but "back"; the wrist's "On myself" does not click the hero's cell; or Back does not put away, in this
	// order, the card, the keyboard and the menu at a cell, or claims to when nothing is open.
	// Pictures card-lobby.png, card.png, aiming.png, blade.png would be wrong with: text cut or running into the next
	// column, the card over the menu's buttons, the question over the floor, the blade before journal or menu button.
	[Test] public void CardQuestionAndBack() {
		PaintHud();
		SendScene("TitleScene", false); SendPicture(); SendRegions((RegionKind.Full, 0, 0, 0, SW, SH));
		Run(80);
		Assert.IsTrue(ui.ControlsBoard.Shown, "lobby");
		Shoot("card-lobby", 0, 30, 100);
		Click(ui.ControlsBoard, "Close"); Run(5);
		Assert.IsFalse(ui.ControlsBoard.Shown);

		rig.Hold(rig.Left, new Vector3(-0.16f, 1.38f, 0.36f), Vector3.forward);
		EnterDungeon();
		Assert.IsFalse(ui.ControlsBoard.Shown);
		Assert.IsFalse(ui.Back(), "nothing is open");
		var menu = Find(RegionKind.Menu, 2);
		Assert.AreEqual(UiAnchor.Wrist, menu.Place.Anchor);
		Vector3 eye = new Vector3(0, 1.65f, 0), middle = menu.PointAt(new Vector2(1200, 40));
		var blade = Block(Vector3.Lerp(eye, middle, 0.7f), new Vector3(0.03f, 0.3f, 0.01f), Color.green);
		rig.Camera.transform.localRotation = Quaternion.Euler(12, -34, 0); Run(40, false); // the wrist is dimmer until one looks at it
		Shoot("blade", 12, -34, 50);
		CheckMarks(RegionKind.Log);
		Object.DestroyImmediate(blade);
		Click(ui.Bar, "Controls"); Run(5);
		Assert.IsTrue(ui.ControlsBoard.Shown && ui.Modal);
		Shoot("card", 0, 0, 60);
		Assert.IsTrue(ui.Back()); Run(3);
		Assert.IsFalse(ui.ControlsBoard.Shown);

		host.Got.Clear();
		host.Add(Msg.Targeting, w => w.Bool(true).Str("Choose a location to throw").I32(8));
		Run(10);
		Assert.IsTrue(ui.Prompt.Shown);
		Assert.Greater(ui.Prompt.PointAt(new Vector2(300, ui.Prompt.Height)).y, eye.y);
		Shoot("aiming");
		Click(ui.Bar, "On myself"); Click(ui.Prompt, "Cancel"); Run(3);
		Thread.Sleep(100); host.Read();
		Assert.IsTrue(host.Got.Exists(g => g.StartsWith("Cell " + (2 * 5 + 2))), string.Join(" ", host.Got));
		Assert.IsTrue(host.Got.Exists(g => g.Contains("back")), string.Join(" ", host.Got));
		host.Add(Msg.Targeting, w => w.Bool(false).Str("").I32(0));

		host.Got.Clear();
		host.Add(Msg.TextInput, w => w.Bool(true).Bool(false).Str("ABC").U16(20));
		Run(5);
		Assert.IsTrue(ui.ClickOutside(), "a click beside the keyboard");
		Assert.IsTrue(ui.Back()); Run(2);
		Thread.Sleep(100); host.Read();
		Assert.AreEqual(1, host.Got.FindAll(g => g.StartsWith("Cancel")).Count, string.Join(" ", host.Got));
		host.Add(Msg.TextInput, w => w.Bool(false).Bool(false).Str("").U16(0));
		SendRegions((RegionKind.Status, 1, 0, 0, 350, 152), (RegionKind.Other, 40, 600, 380, 200, 260));
		Run(5);
		Assert.IsFalse(ui.Modal, "other buttons are not a menu");
		host.Add(Msg.Regions, w => w.U8(1).U8((int)RegionKind.Other).I32(41).U16(600).U16(380).U16(200).U16(260).Str("RightClickMenu"));
		Run(5);
		Assert.IsTrue(ui.Modal);
		host.Got.Clear();
		Assert.IsTrue(ui.ClickOutside()); Run(2);
		Thread.Sleep(100); host.Read();
		Assert.IsTrue(host.Got.Exists(g => g.StartsWith("Hover")), string.Join(" ", host.Got));
	}

	// FAILS IF: the card with the controls, never closed in the lobby, is open on any frame in the dungeon after the hero has
	// entered it, or holds back the controls there; its button on the wrist does not open it; pushing the walking stick does
	// not put it away, or a stick that was pushed before it opened does; or it is not back in the lobby while never closed.
	[Test] public void TheCardStaysOutOfTheDungeon() {
		void Lobby() { SendScene("TitleScene", false); SendPicture(); SendRegions((RegionKind.Full, 0, 0, 0, SW, SH)); Run(60); }
		PaintHud();
		Lobby();
		Assert.IsTrue(ui.ControlsBoard.Shown, "lobby");
		SendScene("InterlevelScene", false); Run(10);
		Assert.IsFalse(ui.ControlsBoard.Shown, "on the way");
		rig.Hold(rig.Left, new Vector3(-0.16f, 1.38f, 0.36f), Vector3.forward);
		SendScene("GameScene", true); SendLevel(); SendPlayer(20); SendRegions(Hud);
		Run(1);
		for (int i = 0; i < 100; i++) { Assert.IsFalse(ui.ControlsBoard.Shown || ui.Modal, "frame " + i); Run(1, false); }
		Lobby();
		Assert.IsTrue(ui.ControlsBoard.Shown, "still unread");

		EnterDungeon();
		rig.Left.Stick = new Vector2(0, 1); Run(2, false);
		Click(ui.Bar, "Controls"); Run(20, false);
		Assert.IsTrue(ui.ControlsBoard.Shown, "closed by a stick that was pushed before");
		rig.Left.Stick = Vector2.zero; Run(3, false);
		rig.Right.Stick = new Vector2(1, 0); Run(3, false); rig.Right.Stick = Vector2.zero;
		Assert.IsTrue(ui.ControlsBoard.Shown, "turning is no reason");
		rig.Left.Stick = new Vector2(0, 1); Run(2, false);
		Assert.IsFalse(ui.ControlsBoard.Shown || ui.Modal, "in the way of a step");
		rig.Left.Stick = Vector2.zero; Run(2, false);
		Click(ui.Bar, "Controls"); Run(2, false);
		Assert.IsTrue(ui.ControlsBoard.Shown, "opens again");
	}

	// FAILS IF: losing health makes the UI cover the view, which FxScreen already colours red, or the cover is missing at a
	// change of floor.
	[Test] public void DamageIsNotDrawnTwice() {
		PaintHud();
		EnterDungeon();
		var cover = GameObject.Find("Head shade").GetComponent<Renderer>();
		Assert.IsFalse(cover.enabled, "still fading");
		SendPlayer(8); Run(1);
		for (int i = 0; i < 10; i++) { Assert.IsFalse(cover.enabled, "frame " + i); Run(1, false); }
		SendScene("InterlevelScene", false); Run(1);
		Assert.IsTrue(cover.enabled, "this check sees nothing");
	}

	// FAILS IF: an icon is not drawn, or not in the direction of its thing, also after the head turned, the rig turned by 45
	// degrees or the player leaned; the ray at it, or at 1.5 radii from its middle, does not block the dungeon, or its click gives
	// another cell; the ray at 1.75 radii does; a circle at the side of the view stops the ray or is clicked; an icon that can be
	// seen or a circle lies before or behind a panel of the HUD; the other hand can press; the game gets a click of its own beside
	// CellPressed, or none when nobody listens; a frame in which all move makes garbage; or the ring stays in a window, in the
	// tabletop view, while a wheel is open, or when it is switched off.
	[Test] public void DirectionIconsLeadToTheirCells() {
		PaintHud();
		EnterDungeon(2, (RegionKind.InventoryPane, 30, 532, 472, 748, 328));
		int pressed = -1;
		ui.CellPressed = c => pressed = c;
		host.Add(Msg.Texture, w => w.I32(9).U8(0).Str("sprites/items.png").U16(256).U16(512));
		host.Add(Msg.Sight, w => w.U16(1).I32(7).I32(13).U8(3).I32(9).U16(16).U16(16 * 22).U16(16).U16(16).Str("marsupial rat"));
		// the rig faces east: cell 13 (3,2) is ahead, 6 (1,1) behind to the left, 18 (3,3) at 45 degrees to the right
		var ways = new[] { 6, 18 };
		host.Add(Msg.Ways, w => {
			w.U8(2);
			foreach (int c in ways) w.I32(c).U8(c == 6 ? 0 : 1).I32(9).U16(32).U16(16 * 22).U16(16).U16(16).Str("Stairs " + c);
		});
		Run(60);
		var d = ui.Directions;
		Assert.IsTrue(d.Shown);
		DirectionRing.Slot Of(int cell) => d.Ring.Slots.Find(s => s.Thing.Cell == cell);
		Assert.AreEqual((3, 1, 1), (d.Ring.Slots.Count, d.Ring.Count[0], d.Ring.Count[1]));
		Shoot("directions", 20);
		Assert.Greater(ColoursOf("Pictures"), 6, "no pictures");
		void Turn(float yaw, int frames = 60) { rig.Camera.transform.localRotation = Quaternion.Euler(0, yaw, 0); Run(frames, false); }
		void Leads(int cell, string when) {
			Vector3 eye = rig.Camera.transform.position, to = new Vector3(cell % 5 * 2 + 1, 0, -(cell / 5 * 2 + 1)) - eye, at = rig.Root.TransformPoint(d.PointOf(Of(cell))) - eye;
			Assert.AreEqual(0, Mathf.DeltaAngle(UiPose.YawOf(to), UiPose.YawOf(at)), 1, when + ": cell " + cell);
			Assert.IsTrue(d.CanBeHit(Of(cell)), when);
		}
		Leads(13, "ahead");
		Turn(45); Leads(18, "the head at 45");
		Turn(-135); Leads(6, "the head at -135"); Assert.AreEqual(2, d.Ring.Count[0] + d.Ring.Count[1]);
		Turn(0);
		rig.Root.Rotate(0, 45, 0); Run(1, false); // a snap turn: in the next frame everything stands right
		Assert.AreEqual(0, Mathf.DeltaAngle(0, d.Ring.Slots.Find(s => s.Thing.Cell == 18).X - 135), 0.5f);
		Run(60, false); Leads(18, "the rig turned");
		rig.Root.Rotate(0, -45, 0);
		rig.Camera.transform.localPosition += new Vector3(0.12f, 0, 0.05f); Run(90, false); Leads(13, "leaning");
		rig.Camera.transform.localPosition -= new Vector3(0.12f, 0, 0.05f); Run(90, false);

		for (int yaw = -65; yaw <= 65; yaw += 13) {
			Turn(yaw, 150); // the circles have gone round the bag
			var eye = new Vector3(0, 1.65f, 0);
			foreach (var p in ui.SurfacePanels) {
				if (!p.Used || !p.Shown || p.Place.Anchor != UiAnchor.Hud || p.Draw.Fade < 0.1f) continue;
				foreach (var s in d.Ring.Slots) {
					if (!d.CanBeHit(s) && s.Clumped < 1) continue;
					float r = DirectionIcons.Radius * (s.Out ? DirectionRing.ClumpSize : 1);
					for (int k = 0; k < 8; k++) {
						var v = d.PointOf(s) - eye;
						v = UiPose.Dir(UiPose.YawOf(v) + r * Mathf.Cos(k * 0.785f) / 0.8f, UiPose.PitchOf(v) + r * Mathf.Sin(k * 0.785f));
						Assert.IsFalse(p.Project(eye, v, out var px, out _) && p.Bounds.Contains(px.x, px.y), s.Thing.Name + " at the " + p.Place.Kind + ", head at " + yaw + ": yaw " + s.Yaw + " lift " + s.Lift + " clumped " + s.Clumped + " out " + s.Out + " low " + d.Ring.Low[0] + d.Ring.Low[1] + " lifts " + d.Ring.LiftOf(0) + "/" + d.Ring.LiftOf(1) + " at " + UiPose.PitchOf(d.PointOf(s) - eye) + " covers " + string.Join(" ", d.Covers) + " bar " + d.Bar);
					}
				}
			}
			// the places of the outermost column, also those that nothing fills now
			float low = UiPose.PitchOf(d.PointOf(d.Ring.Slots[0]) - eye) - d.Ring.Slots[0].Lift;
			for (int h = 0; h < 2; h++) for (int i = 0; i < 3 && d.Ring.Count[h] > 0; i++) for (int k = 0; k < 8; k++) {
				DirectionRing.PlaceOf(i, out float inwards, out float up);
				float r = DirectionIcons.Radius * DirectionRing.ClumpSize, side = h == 0 ? -1 : 1;
				var v = UiPose.Dir(yaw + side * (DirectionRing.ClumpOuter - inwards) + r * Mathf.Cos(k * 0.785f) / 0.8f, low + d.Ring.LiftOf(h) + up + r * Mathf.Sin(k * 0.785f));
				foreach (var p in ui.SurfacePanels)
					if (p.Used && p.Shown && p.Place.Anchor == UiAnchor.Hud && p.Draw.Fade >= 0.1f) Assert.IsFalse(p.Project(eye, v, out var px, out _) && p.Bounds.Contains(px.x, px.y), "place " + i + " of side " + h + " at the " + p.Place.Kind + ", head at " + yaw);
			}
			if (yaw == 39) Shoot("directions-pane", 20, yaw);
		}

		var from = new Vector3(0.25f, 1.2f, 0.15f);
		void Aim(int cell, float off = 0) {
			Vector3 way = d.PointOf(Of(cell)) - new Vector3(0, 1.65f, 0);
			Vector3 at = d.PointOf(Of(cell)) + UiPose.Dir(UiPose.YawOf(way) + 90, 0) * (way.magnitude * off * DirectionIcons.Radius * Mathf.Deg2Rad);
			rig.Hold(rig.Right, from, at - from); Run(5, false);
		}
		void Click(HandState h) { h.Trigger.Set(true, 0.01f); Run(1, false); h.Trigger.Set(false, 0.01f); Run(3, false); }
		host.Read(); host.Got.Clear();
		foreach (var (cell, yaw) in new[] { (6, -135), (13, 0), (18, 45) }) {
			Turn(yaw);
			from = Quaternion.Euler(0, yaw, 0) * new Vector3(0.25f, 1.2f, 0.15f);
			Aim(cell);
			Assert.IsTrue(ui.Blocks(Hand.Right), "the trigger also clicks the dungeon");
			if (cell == 13) { Shoot("directions-hover", 30); Turn(yaw); Aim(cell); } // the picture was taken looking down
			pressed = -1; Click(rig.Right); Assert.AreEqual(cell, pressed);
			Aim(cell, 1.5f); Assert.IsTrue(ui.Blocks(Hand.Right), "the area is too small");
			Aim(cell, -1.75f); Assert.IsFalse(ui.Blocks(Hand.Right), "beside it");
		}
		Turn(0);
		from = new Vector3(0.25f, 1.2f, 0.15f);
		pressed = -1;
		foreach (int cell in new[] { 6, 18 }) { Assert.AreEqual(1, Of(cell).Clumped); Aim(cell);
			Vector3 dir = (d.PointOf(Of(cell)) - from).normalized;
			Assert.IsFalse(d.Project(from, dir, out _, out _), "a circle stops the ray");
			// a panel that the ray meets on its own may stop it
			string by = ""; foreach (var p in ui.SurfacePanels) if (p.Used && p.Shown && p.Project(from, dir, out var px, out _) && p.Solid(px.x, px.y)) by += p.Place.Kind + " ";
			if (by == "") Assert.IsFalse(ui.Blocks(Hand.Right), "something unseen stops the ray at circle " + cell);
			Click(rig.Right);
		}
		var other = new Vector3(-0.25f, 1.2f, 0.15f);
		rig.Hold(rig.Left, other, d.PointOf(Of(13)) - other); Run(5, false); Click(rig.Left);
		Assert.AreEqual(-1, pressed);
		rig.Hold(rig.Left, new Vector3(-0.3f, 0.9f, 0.1f), new Vector3(0, -1, 0.2f));
		Thread.Sleep(50); host.Read();
		Assert.IsFalse(host.Got.Exists(g => g.StartsWith("Cell")), "clicked twice");
		ui.CellPressed = null;
		Aim(13); Click(rig.Right); Thread.Sleep(50); host.Read();
		Assert.Contains("Cell 13", host.Got);

		rig.Hold(rig.Right, from, Vector3.up); Run(60, false);
		float turn = 0;
		void Frame() { turn += 3; d.Finder.Collect(ctx.State, new Vector3(2.5f, 0.8f, -2.5f), turn); d.Tick(new Vector3(0, 1.65f, 0), turn, 90, -40, 1 / 72f, Quaternion.identity); } // all move, in and out of the clumps
		for (int i = 0; i < 250; i++) Frame();
		Assert.That(() => { for (int i = 0; i < 120; i++) Frame(); }, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));

		space.Mode = ViewMode.Diorama; Run(3, false); Assert.IsFalse(d.Shown, "in the tabletop view");
		space.Mode = ViewMode.FirstPerson; Run(3, false); Assert.IsTrue(d.Shown);
		ui.Settings.Directions = false; Run(3, false); Assert.IsFalse(d.Shown, "switched off");
		ui.Settings.Directions = true; Run(3, false); Assert.IsTrue(d.Shown);
		Wheel(true); Run(3, false);
		Assert.IsTrue(ui.WheelOpen); Assert.IsFalse(d.Shown, "while a wheel is open");
		Wheel(false); Run(3, false);
		SendRegions((RegionKind.Window, 20, 340, 60, 600, 680)); Run(10); Assert.IsFalse(d.Shown, "in a window");
	}

	static float YawOf(SurfacePanel p) => UiPose.YawOf(p.PointAt(p.Place.Ref) - new Vector3(0, 1.65f, 0));
	void Face(float yaw) => rig.Camera.transform.localRotation = Quaternion.Euler(0, yaw, 0);

	// FAILS IF: on any frame, from the first after loading and whichever way the player then looks or leans, the hot bar, the bag or
	// the log is not shown or is elsewhere in the view than before, or is drawn elsewhere than it is touched.
	[Test] public void TheDisplayIsFixedInTheView() {
		PaintHud();
		Face(120);
		EnterDungeon(2, (RegionKind.InventoryPane, 30, 720, 555, 560, 245));
		SendScene("GameScene", true); SendLevel(); Run(1);
		var kinds = new[] { (RegionKind.Toolbar, 3), (RegionKind.InventoryPane, 30), (RegionKind.Log, 4) };
		Vector3 InView((RegionKind, int) k) {
			var p = Find(k.Item1, k.Item2); var cam = rig.Camera.transform;
			Assert.IsTrue(p.Shown && p.Draw.Visible, k.Item1.ToString());
			Assert.Less((rig.Root.TransformPoint(p.Pose.Pos) - p.Draw.T.position).magnitude, 0.001f); Assert.Less(Quaternion.Angle(rig.Root.rotation * p.Pose.Rot, p.Draw.T.rotation), 0.1f);
			return cam.InverseTransformPoint(p.Draw.T.position);
		}
		var first = System.Array.ConvertAll(kinds, InView);
		void Fixed(string when) { for (int i = 0; i < kinds.Length; i++) Assert.Less((first[i] - InView(kinds[i])).magnitude, 0.001f, kinds[i].Item1 + " " + when); }
		for (int i = 0; i < 400; i++) { Face(186 + 170 * Mathf.Sin(i * 0.05f)); Run(1, false); Fixed("frame " + i); }
		rig.Camera.transform.localRotation = Quaternion.Euler(35, 20, 10); Run(1, false); Fixed("looking down");
		rig.Camera.transform.localPosition += new Vector3(0.2f, -0.3f, 0.1f); Run(1, false); Fixed("leaning");
	}

	// FAILS IF: with more things out of view than there are circles, whichever way the head points, a circle that is shown or its
	// distance lies over the hot bar, or over the log, the bag or a tag.
	[Test] public void ManyCirclesLeaveTheHotBarFree([Values(false, true)] bool full, [Values(0, 15, 28)] int down) {
		PaintHud();
		if (full) EnterDungeon(2, (RegionKind.InventoryPane, 30, 720, 555, 560, 245)); else EnterDungeon();
		host.Add(Msg.Texture, w => w.I32(9).U8(0).Str("sprites/items.png").U16(256).U16(512));
		host.Add(Msg.Sight, w => { w.U16(16); for (int i = 0; i < 16; i++) w.I32(100 + i).I32(new[] { 6, 11, 16, 7, 17, 8, 18, 13 }[i % 8]).U8(3).I32(9).U16(16).U16(16 * 22).U16(16).U16(16).Str("rat " + i); });
		Run(60);
		var d = ui.Directions; var eye = new Vector3(0, 1.65f, 0);
		int most = 0;
		Assert.Less(d.Crowd, 0.75f, "sixteen are as large as one");
		Face(-180); Run(400, false); // the panels have come along
		for (int yaw = -180; yaw <= 180; yaw += down == 0 ? 9 : 27) {
			rig.Camera.transform.localRotation = Quaternion.Euler(down, yaw, 0); Run(250, false);
			foreach (var s in d.Ring.Slots) {
				if (!s.Out || s.Clumped < 1 || s.Alpha < 0.5f) continue;
				most = Mathf.Max(most, d.Ring.Count[s.Side]);
				float r = DirectionIcons.Radius * DirectionRing.ClumpSize;
				var mid = d.PointOf(s) - eye;
				for (int k = 0; k < 9; k++) {
					var v = UiPose.Dir(UiPose.YawOf(mid) + (k == 8 ? 0 : r * Mathf.Cos(k * 0.785f) / 0.8f), UiPose.PitchOf(mid) + (k == 8 ? -DirectionIcons.Below * DirectionRing.ClumpSize : r * Mathf.Sin(k * 0.785f)));
					foreach (var p in ui.SurfacePanels)
						if (p.Used && p.Shown && p.Place.Anchor == UiAnchor.Hud) Assert.IsFalse(p.Project(eye, v, out var px, out _) && p.Bounds.Contains(px.x, px.y), s.Thing.Name + " over the " + p.Place.Kind + ", head at " + yaw + ", panels at " + YawOf(p) + ", circle " + UiPose.YawOf(mid) + "/" + UiPose.PitchOf(mid) + ", lift " + d.Ring.LiftOf(s.Side) + ", " + d.Ring.Count[s.Side] + " there");
				}
			}
		}
		Assert.GreaterOrEqual(most, 6, "this check sees too little");
	}

	// FAILS IF: a window moves while the player looks up to 85 degrees aside, or does not come along when he has turned his back.
	[Test] public void AWindowStaysWhereItOpened() {
		EnterDungeon(2, (RegionKind.Window, 20, 340, 60, 600, 680));
		var p = Find(RegionKind.Window, 20);
		float at = YawOf(p);
		foreach (float yaw in new[] { 40f, 85, -85 }) { Face(yaw); Run(80, false); Assert.AreEqual(at, YawOf(p), 0.1f, "looking to " + yaw); }
		Face(150); Run(200, false);
		Assert.Less(Mathf.Abs(Mathf.DeltaAngle(150, YawOf(p))), 3);
	}

	// FAILS IF: the hero may not walk while the game's menu, its settings or our settings are open, or may with nothing open, with
	// any other window, also one over the menu, with the card or while the game asks for a cell.
	[Test] public void OnlyTheMenuLetsHimWalk() {
		EnterDungeon();
		void Open(params string[] names) { host.Add(Msg.Regions, w => { w.U8(names.Length); for (int i = 0; i < names.Length; i++) w.U8((int)RegionKind.Window).I32(50 + i).U16(440).U16(200).U16(400).U16(400).Str(names[i]); }); Run(3); }
		Assert.IsFalse(ui.MayWalk, "nothing is open");
		foreach (string n in new[] { "WndGame", "WndSettings" }) { Open(n); Assert.IsTrue(ui.MayWalk && ui.Modal, n); }
		foreach (string n in new[] { "WndBag", "WndUseItem", "WndMessage", "WndOptions" }) { Open(n); Assert.IsFalse(ui.MayWalk, n); }
		Open("WndGame", "WndOptions"); Assert.IsFalse(ui.MayWalk, "a question over the menu");
		Open("WndGame"); host.Add(Msg.Targeting, w => w.Bool(true).Str("Where?").I32(8)); Run(2); Assert.IsFalse(ui.MayWalk, "aiming");
		host.Add(Msg.Targeting, w => w.Bool(false).Str("").I32(0)); Open();
		ui.OpenSettings(); Run(2, false); Assert.IsTrue(ui.MayWalk, "our settings");
		Assert.IsTrue(ui.Back()); ui.OpenControls(); Run(2, false); Assert.IsFalse(ui.MayWalk, "the card");
	}

	/// A point of the mini map's board, 0..100 from its upper left corner, in the last picture.
	Color32 OnMap(Vector2 p) {
		var t = GameObject.Find("Mini map").transform;
		float mpp = ui.Map.Mpp;
		rig.Camera.aspect = shot.width / (float)shot.height;
		Vector3 v = rig.Camera.WorldToViewportPoint(t.TransformPoint(new Vector3((p.x - 50) * mpp, (50 - p.y) * mpp, 0)));
		Assert.IsTrue(v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1, "out of view");
		return shot.GetPixel((int)(v.x * shot.width), (int)(v.y * shot.height));
	}

	// FAILS IF: the mini map is not in the view, or moves in it when the head turns or leans; the arrow is not on the hero's cell or does
	// not point where he faces, clockwise from north; a spot of it has not the colour that the original's tiles have there, an unknown
	// cell shows, or one that becomes known does not; a creature is not on it in its own picture; a level head has it over or under the boss's health, the question, tags, log, bag, bar or an icon; or it is there with a
	// window, a wheel or the tabletop, or after it was switched off. Or a frame in which he turns makes garbage.
	[Test] public void TheMiniMap() {
		PaintHud();
		EnterDungeon(3, (RegionKind.InventoryPane, 30, 532, 472, 748, 328));
		var map = ui.Map;
		Assert.IsTrue(map.Shown);
		Assert.AreEqual(new RectInt(0, 0, 5, 5), map.Known);
		var level = ctx.State.Level;
		for (int i = 0; i < 25; i++) {
			level.Flags[i] |= CellFlags.Discoverable;
			if (Terrain.IsWall(level.Terrain[i])) level.RaisedTile[i] = 145; // one of the walls seen from above
		}
		level.Flags[1 * 5 + 1] = CellFlags.None; map.CustomChanged(); // the rig faces east
		void Alike(int x, int y, string what) {
			for (int k = 1; k < 16; k += 3) {
				Color32 is_ = OnMap(map.At(x + (k + 0.5f) / 16 - 0.5f, y + (k + 0.5f) / 16 - 0.5f)), ought = map.Floor.Tex.GetPixel(x * 16 + k, map.Floor.Tex.height - 1 - y * 16 - k);
				Assert.IsTrue(Mathf.Abs(is_.r - ought.r) < 14 && Mathf.Abs(is_.g - ought.g) < 14 && Mathf.Abs(is_.b - ought.b) < 14, what + ", pixel " + k + ": " + is_ + " for " + ought);
			}
		}
		Vector3 place = GameObject.Find("Mini map").transform.localPosition;
		foreach (int yaw in new[] { 0, -90, 45, 150 }) {
			rig.Camera.transform.localRotation = Quaternion.Euler(yaw == 45 ? 20 : 0, yaw, 0); Run(2, false);
			Render(rig.Camera, 2800, 2200);
			if (yaw == 0) File.WriteAllBytes(Path.Combine(shots, "mini-map.png"), shot.EncodeToPNG());
			float facing = (90 + yaw) * Mathf.Deg2Rad;
			Assert.AreEqual(0, Mathf.DeltaAngle(map.Arrow, 90 + yaw), 0.1f);
			Vector2 at = map.At(3, 2), way = new Vector2(Mathf.Sin(facing), -Mathf.Cos(facing)) * 2.85f;
			bool Green(Vector2 p) { var c = OnMap(p); return c.g > 170 && c.r < 150 && c.b < 170; }
			Assert.IsTrue(Green(at) && Green(at + way * 0.65f), "no arrow to " + yaw);
			Assert.IsFalse(Green(at - way * 0.58f), "it points backwards, " + yaw);
			Alike(0, 4, "a wall"); Alike(1, 3, "the floor");
			Assert.Less(OnMap(map.At(1, 1)).r, 30, "an unknown cell");
			Assert.AreEqual(place, GameObject.Find("Mini map").transform.localPosition);
			Assert.AreSame(rig.Camera.transform, GameObject.Find("Mini map").transform.parent);
		}
		Assert.AreEqual(0, ((Color32)map.Floor.Tex.GetPixel(24, 56)).a, "an unknown cell");
		level.Flags[6] = CellFlags.Mapped | CellFlags.Discoverable; map.Changed(new List<int> { 6 }); Face(0); Run(60, false); Render(rig.Camera, 2800, 2200);
		Alike(1, 1, "a cell that became known");
		Assert.Greater(((Color32)map.Floor.Tex.GetPixel(24, 56)).b, 20, "a cell that became known is black");
		TestDelegate turn = () => { for (int i = 0; i < 90; i++) { map.Work(ctx.State); map.Tick(ctx.State, i * 4); } };
		turn(); Assert.That(turn, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not));

		// yaw and pitch of what hangs there with the head level
		host.Add(Msg.Targeting, w => w.Bool(true).Str("Choose a location to throw").I32(8)); Run(40);
		const float half = MiniMap.Degrees / 2;
		var box = new PxRect(MiniMap.Yaw - half - 0.7f, MiniMap.Pitch - half, 2 * half + 1.4f, 2 * half);
		Vector3 eye = new Vector3(0, 1.65f, 0);
		void Apart(string what, params Vector3[] corners) {
			float x0 = 999, x1 = -999, y0 = 999, y1 = -999;
			foreach (var c in corners) { float x = UiPose.YawOf(c - eye), y = UiPose.PitchOf(c - eye); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); }
			Assert.IsFalse(box.Overlaps(new PxRect(x0, y0, x1 - x0, y1 - y0)), what + " " + x0 + ".." + x1 + ", " + y0 + ".." + y1);
		}
		foreach (var p in ui.SurfacePanels) {
			if (!p.Used || !p.Shown || p.Place.Anchor != UiAnchor.Hud) continue;
			var b = p.Bounds;
			Apart(p.Place.Kind.ToString(), p.PointAt(new Vector2(b.X, b.Y)), p.PointAt(new Vector2(b.Right, b.Y)), p.PointAt(new Vector2(b.X, b.Bottom)), p.PointAt(new Vector2(b.Right, b.Bottom)));
		}
		Assert.IsTrue(ui.Prompt.Shown);
		Apart("the question", ui.Prompt.PointAt(Vector2.zero), ui.Prompt.PointAt(new Vector2(ui.Prompt.Width, 0)), ui.Prompt.PointAt(new Vector2(ui.Prompt.Width, ui.Prompt.Height)));
		host.Add(Msg.Targeting, w => w.Bool(false).Str("").I32(0)); Run(3);

		space.Mode = ViewMode.Diorama; Run(3, false); Assert.IsFalse(map.Shown, "in the tabletop view");
		space.Mode = ViewMode.FirstPerson; Run(3, false); Assert.IsTrue(map.Shown);
		ui.Settings.MiniMap = false; Run(3, false); Assert.IsFalse(map.Shown, "switched off");
		ui.Settings.MiniMap = true; Run(3, false); Assert.IsTrue(map.Shown);
		Wheel(true); Run(3, false);
		Assert.IsTrue(ui.WheelOpen); Assert.IsFalse(map.Shown, "while a wheel is open");
		Wheel(false); Run(3, false);
		SendRegions((RegionKind.Window, 20, 340, 60, 600, 680)); Run(5); Assert.IsFalse(map.Shown, "before a window");
	}

	// FAILS IF: on a small or a large floor an enemy that the game shows, near or far, in the light or in a cell that is only remembered,
	// leaves fewer than 30 dots of its picture on the map, or those away from its cell, or is still there once the game shows it no more.
	[Test] public void EnemiesInSightAreOnTheMap([Values(12, 48)] int size) {
		PaintHud(); EnterDungeon(3);
		var map = new MiniMap(rig.Camera.transform, ctx.Textures, 3965);
		try {
			ui.Settings.MiniMap = false; Run(3, false);
			host.Add(Msg.Texture, w => w.I32(77).U8(0).Str("sprites/rat.png").U16(256).U16(32)); Run(60);
			Assert.IsNotNull(ctx.Textures.Get(77)?.Tex, "no picture of the rat: this check sees nothing");
			int w = size, h = size;
			var s = new GameState { Level = new LevelState { Width = w, Height = h, TilesTexture = "environment/tiles_sewers.png", WaterTexture = "environment/water0.png", Terrain = new byte[w * h], Flags = new CellFlags[w * h], BaseTile = new short[w * h], RaisedTile = new short[w * h], FeatureTile = new short[w * h], Fog = new uint[w * h] }, Hero = new CharState { Cell = 0 } };
			for (int i = 0; i < w * h; i++) { s.Level.Terrain[i] = Terrain.EMPTY; s.Level.Flags[i] = CellFlags.Visited | CellFlags.Passable; s.Level.Fog[i] = 0xC0000000; }
			for (int i = 0; i < 40; i++) map.Work(s);
			s.Chars.Add(s.Hero);
			Color32[] Shot() { map.Tick(s, 0); Run(1, false); map.Tick(s, 0); rig.Camera.fieldOfView = 80; rig.Camera.transform.localRotation = Quaternion.identity; return Render(rig.Camera, 1400, 1100).GetPixels32(); }
			var empty = Shot();
			foreach (var (x, y) in new[] { (6, 5), (size - 2, size - 2) }) {
				var rat = new CharState { Id = 5, Kind = CharKind.Enemy, Cell = y * w + x, Frame = new TexFrame { TexId = 77, X = 0, Y = 0, W = 16, H = 15 }, W = 16, H = 15, SmoothX = x * 16 + 8, SmoothY = y * 16 + 8, Hp = 8, Ht = 8, Mul = 0xFFFFFFFF, Add = 0x80808080 };
				s.Chars.Add(rat);
				var with = Shot(); int changed = 0; Vector2 mid = Vector2.zero;
				for (int i = 0; i < with.Length; i++) if (Mathf.Abs(with[i].r - empty[i].r) + Mathf.Abs(with[i].g - empty[i].g) + Mathf.Abs(with[i].b - empty[i].b) > 60) { changed++; mid += new Vector2(i % 1400, i / 1400); }
				File.WriteAllBytes(Path.Combine(shots, "map-enemy-" + size + ".png"), shot.EncodeToPNG());
				Assert.Greater(changed, 30, "not to be seen at " + x + "," + y);
				Vector2 at = map.At(x, y); var place = rig.Camera.WorldToViewportPoint(GameObject.Find("Mini map grass").transform.parent.TransformPoint(UiPose.Dir(MiniMap.Yaw, MiniMap.Pitch) * MiniMap.Distance + UiPose.Look(MiniMap.Yaw, MiniMap.Pitch) * new Vector3((at.x - 50) * map.Mpp, (50 - at.y) * map.Mpp, 0)));
				Assert.Less((mid / changed - new Vector2(place.x * 1400, place.y * 1100)).magnitude, 30, "elsewhere than its cell");
				s.Chars.Remove(rat);
				var gone = Shot(); changed = 0;
				for (int i = 0; i < gone.Length; i++) if (Mathf.Abs(gone[i].g - empty[i].g) > 30) changed++;
				Assert.Less(changed, 5, "still there");
			}
		} finally { map.Dispose(); }
	}

	// FAILS IF: on a large floor, wide or high, known in full or in a corner, a known cell lies outside the board.
	[Test] public void TheWholeKnownFloorFitsOnTheMap() {
		var map = new MiniMap(rig.Camera.transform, ctx.Textures, 3960);
		try {
			foreach (var (w, h, known) in new[] { (60, 32, 60), (32, 60, 60), (48, 48, 7), (20, 20, 1) }) {
				var s = new GameState { Level = new LevelState { Width = w, Height = h, TilesTexture = "environment/tiles_sewers.png", WaterTexture = "environment/water0.png", Terrain = new byte[w * h], Flags = new CellFlags[w * h], BaseTile = new short[w * h], RaisedTile = new short[w * h], FeatureTile = new short[w * h], Fog = new uint[w * h] }, Hero = new CharState { Cell = 0 } };
				for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { s.Level.Terrain[x + y * w] = Terrain.EMPTY; if (x < known && y < known) s.Level.Flags[x + y * w] = CellFlags.Visited | CellFlags.Passable; }
				for (int i = 0; i < 40; i++) map.Work(s);
				map.Tick(s, 0);
				Assert.AreEqual(new RectInt(0, 0, Mathf.Min(w, known), Mathf.Min(h, known)), map.Known);
				Vector2 a = map.At(-0.5f, -0.5f), b = map.At(map.Known.width - 0.5f, map.Known.height - 0.5f);
				Assert.IsTrue(a.x >= 1.9f && a.y >= 1.9f && b.x <= 98.1f && b.y <= 98.1f, w + "x" + h + ": " + a + b);
			}
		} finally { map.Dispose(); }
	}

	// FAILS IF: switching the danger arrows or the compass off on the board does not reach the effects; a changed setting is not in the file after a second, a new start does not read it back, or a damaged
	// file stops the UI from starting or gives values out of range.
	[Test] public void SettingsSurvive() {
		string file = Path.Combine(data, "vr-settings.json");
		SendScene("TitleScene", false);
		Run(2);
		Assert.AreEqual((true, true), (effects.EdgeWarnings, effects.Compass));
		Assert.IsFalse(effects.EnemyArrows, "the icons show the enemies");
		for (int row = 0; row < SettingsPanel.RowCount; row++) ui.SettingsBoard.Step(row, 1);
		Run(100, false);
		Assert.AreEqual((false, false), (effects.EdgeWarnings, effects.Compass), "the board does not reach the effects");
		Assert.IsTrue(effects.EnemyArrows, "without the icons nothing shows the enemies");
		string now = ui.Settings.ToJson();
		var back = VrSettings.Load(file);
		Assert.IsNotNull(back);
		Assert.AreEqual(now, back.ToJson());
		Assert.AreNotEqual(new VrSettings().ToJson(), now);
		Assert.AreEqual(ViewMode.Diorama, space.Mode);
		File.WriteAllText(file, "{\"PanelSize\": 99, \"Controls\": {\"Vignette\": -4}}");
		back = VrSettings.Load(file);
		Assert.AreEqual(1.5f, back.PanelSize); Assert.AreEqual(0, back.Controls.Vignette); Assert.AreEqual(1.3f, back.PanelDistance);
		File.WriteAllText(file, "{\"PanelSi");
		LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("VR settings unreadable"));
		Assert.IsNull(VrSettings.Load(file));
		AudioListener.volume = 1;
	}

	/// The characters in the font file itself: Unity quietly borrows missing ones from fonts the headset may not have.
	static HashSet<int> Characters(byte[] d) {
		int U16(int at) => d[at] << 8 | d[at + 1];
		int U32(int at) => U16(at) << 16 | U16(at + 2);
		var have = new HashSet<int>();
		for (int t = 0; t < U16(4); t++) {
			if (U32(12 + 16 * t) != 0x636D6170) continue; // cmap
			int o = U32(12 + 16 * t + 8);
			for (int i = 0; i < U16(o + 2); i++) {
				int p = o + U32(o + 8 + 8 * i);
				if (U16(p) != 4) continue;
				int n = U16(p + 6), ends = p + 14, starts = ends + n + 2, deltas = starts + n, offsets = deltas + n;
				for (int j = 0; j < n; j += 2)
					for (int c = U16(starts + j); c <= U16(ends + j) && c < 0xFFFF; c++) {
						int offset = U16(offsets + j);
						int glyph = offset == 0 ? c + U16(deltas + j) & 0xFFFF : U16(offsets + j + offset + 2 * (c - U16(starts + j)));
						if (glyph != 0) have.Add(c);
					}
			}
		}
		return have;
	}

	// FAILS IF: the font lacks a character the keyboard can type.
	[Test] public void FontHasEveryKey() {
		var k = new KeyboardModel();
		k.Begin("", false, 0);
		var rows = new List<List<KeyDef>>();
		string missing = "";
		var have = Characters(File.ReadAllBytes(Path.Combine(Application.dataPath, "SPDVR/Resources/UI/spdvr_pixel_font.ttf")));
		foreach (var page in new[] { KeyAction.Letters, KeyAction.Symbols, KeyAction.Accents })
			for (int i = 0; i < 2; i++) {
				k.Press(new KeyDef { Action = i == 0 ? page : KeyAction.Shift });
				k.Rows(rows);
				foreach (var r in rows) foreach (var d in r) foreach (char c in d.Label) if (!have.Contains(c)) missing += c;
			}
		Assert.AreEqual("", missing);
		Assert.IsFalse(have.Contains(0x1E9E), "this check finds nothing: the font has no capital sharp s");
		Assert.AreEqual("spdvr_pixel_font", UiAssets.Font.name, "the fallback font is in use");
	}
}
}
