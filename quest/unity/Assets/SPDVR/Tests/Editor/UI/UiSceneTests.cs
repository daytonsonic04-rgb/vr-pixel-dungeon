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

	void SendPlayer(int hp, int gold = 0) {
		host.Add(Msg.Texture, w => w.I32(9).U8(0).Str("sprites/items.png").U16(256).U16(512));
		host.Add(Msg.Player, w => {
			w.I32(hp).I32(20).I32(0).I32(1).I32(3).I32(10).I32(10).I32(gold).I32(0).I32(1).I32(12).Bool(true).Bool(false).U8(0).F32(0).I32(8);
			for (int i = 0; i < 4; i++) w.Bool(false).I32(0).U16(0).U16(0).U16(0).U16(0).Str("");
			w.U8(6);
			for (int i = 0; i < 6; i++) w.Bool(i < 4).I32(9).U16(16 * i).U16(16 * 22).U16(16).U16(16).I32(i == 1 ? 3 : 1).Bool(i != 2).Str(i < 4 ? new[] { "Potion of healing", "Throwing stones", "Wand of magic missile", "Cloth armor" }[i] : "");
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
		Run(30, false);
		Shoot("hud-lowered", 12);
		n += CheckMarks();
		Shoot("hud-down", 32);
		n += CheckMarks();
		Assert.GreaterOrEqual(n, 12);
		Assert.AreEqual(marks.Count, seenMarks.Count, "marks that no view showed");
	}

	// FAILS IF: a mark on either of two stacked windows is not where the pointer code expects it, the HUD behind shows
	// window pixels, a solid thing 30 cm before the window (a hand) is painted over, or a click there does not reach the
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
		var hand = Block(aim + (eye - aim).normalized * 0.3f, Vector3.one * 0.04f, Color.green);
		Shoot("windows-hand");
		var s = rig.Camera.WorldToViewportPoint(hand.transform.position);
		var c = shot.GetPixel((int)(s.x * 1400), (int)(s.y * 1100));
		Assert.IsTrue(c.g > 0.6f && c.r < 0.4f, "the hand is covered: " + c);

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

	// FAILS IF: one of the four items is not drawn in its slot (fewer than 5 colours there) or an empty slot has one, the
	// log stays visible through the wrist's panel held before it, a
	// grip and release on the first slot does not use it, trigger does not long-press it, or damage and a
	// pickup leave no text on the wrist. Pictures wheel.png, wrist.png would be wrong with: icons missing, cut or upside
	// down, labels over each other, no red "-7" over the status.
	[Test] public void WheelAndWrist() {
		PaintHud();
		EnterDungeon();
		var at = new Vector3(-0.12f, 1.35f, 0.25f);
		rig.Hold(rig.Left, at, new Vector3(0, 0.1f, 1));
		Run(5, false);
		rig.Left.Grip.Set(true, 0.01f); Run(1, false); rig.Left.Grip.Set(true, 0.01f);
		Run(3, false);
		Assert.IsTrue(ui.WheelOpen);
		rig.Left.Stick = new Vector2(0, 1); Run(3, false);
		Shoot("wheel", 8, -8, 55);
		for (int i = 0; i < 4; i++) Assert.GreaterOrEqual(ColoursOf("Icon " + i), 5, "the item in slot " + i);
		Assert.IsFalse(GameObject.Find("Icon 4")?.GetComponent<Renderer>().enabled ?? false, "an item in an empty slot");
		Run(12, false);
		Assert.Less(Find(RegionKind.Log, 4).Draw.Fade, 0.2f, "the log behind the wrist");
		rig.Left.Grip.Set(false, 0.01f); Run(1, false); rig.Left.Grip.Set(false, 0.01f);
		Assert.IsFalse(ui.WheelOpen);
		rig.Left.Stick = Vector2.zero;
		SendPlayer(13, 25);
		host.Add(Msg.Event, w => w.Str("pickup").I32(0).I32(0).Str("Potion of healing"));
		Run(12);
		Shoot("wrist", 12, -20, 50);
		Thread.Sleep(100);
		host.Read();
		CollectionAssert.Contains(host.Got, "Slot 0 0");
		rig.Left.Grip.Set(true, 0.01f); Run(1, false); rig.Left.Grip.Set(true, 0.01f);
		rig.Left.Stick = new Vector2(0, 1); Run(2, false);
		rig.Left.Trigger.Set(true, 0.01f); Run(1, false);
		Thread.Sleep(100);
		host.Read();
		CollectionAssert.Contains(host.Got, "Slot 0 1");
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

	// FAILS IF: switching the danger arrows or the compass off on the board does not reach the effects; a changed setting is not in the file after a second, a new start does not read it back, or a damaged
	// file stops the UI from starting or gives values out of range.
	[Test] public void SettingsSurvive() {
		string file = Path.Combine(data, "vr-settings.json");
		SendScene("TitleScene", false);
		Run(2);
		Assert.AreEqual((true, true), (effects.EdgeWarnings, effects.Compass));
		for (int row = 0; row < SettingsPanel.RowCount; row++) ui.SettingsBoard.Step(row, 1);
		Run(100, false);
		Assert.AreEqual((false, false), (effects.EdgeWarnings, effects.Compass), "the board does not reach the effects");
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
