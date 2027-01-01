// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;
using Object = UnityEngine.Object;
using T = SPDVR.Net.Terrain;

namespace SPDVR.Tests.Interaction {

/// The real InteractionSystem between a hand-driven rig and a real connection, rendered with URP. The pictures are
/// also saved to Logs/interaction-shots. Needs a graphics device: do not run with -nographics.
public class InteractionSceneTests {
	const int N = 9, W = 900, H = 900;
	const float Dt = 1 / 72f;

	sealed class TestRig : IRig {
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
		public Vector3 LeftAt = new Vector3(-0.2f, 1.2f, 0.35f), RightAt = new Vector3(0.2f, 1.2f, 0.35f);
		public Vector3 LeftAim = new Vector3(0, -1, 0.3f), RightAim = new Vector3(0, -0.6f, 0.8f);
		public TestRig(Transform parent) {
			Root = new GameObject("Rig").transform;
			Root.SetParent(parent, false);
			for (int i = 0; i < 2; i++) { anchors[i] = new GameObject("hand").transform; anchors[i].SetParent(Root, false); }
			var o = new GameObject("Head");
			o.transform.SetParent(Root, false);
			o.transform.localPosition = new Vector3(0, 1.65f, 0);
			o.transform.localRotation = Quaternion.Euler(35, 0, 0);
			Camera = o.AddComponent<Camera>();
			Camera.clearFlags = CameraClearFlags.SolidColor;
			Camera.backgroundColor = new Color(0.5f, 0.5f, 0.5f);
			Camera.nearClipPlane = 0.05f;
			Camera.fieldOfView = 90; Camera.aspect = 1;
			Camera.enabled = false;
			Pose();
		}
		/// The hands in world space, as the real rig gives them: with the rig where the last frame left it.
		public void Pose() {
			Set(Left, 0, LeftAt, LeftAim); Set(Right, 1, RightAt, RightAim);
		}
		void Set(HandState h, int i, Vector3 at, Vector3 aim) {
			h.Tracked = true;
			anchors[i].localPosition = at;
			h.Position = h.AimPosition = Root.TransformPoint(at);
			h.Rotation = Root.rotation;
			h.AimRotation = Root.rotation * Quaternion.LookRotation(aim);
		}
	}

	sealed class Space : IWorldSpace {
		ViewMode mode;
		public Transform Root { get; }
		public ViewMode Mode { get => mode; set { if (mode == value) return; mode = value; ModeChanged.Fire(); } }
		public float CellSize => mode == ViewMode.FirstPerson ? 2 : 0.12f;
		public Signal ModeChanged { get; } = new Signal();
		public Space(Transform parent) { Root = new GameObject("World").transform; Root.SetParent(parent, false); }
	}

	GameObject scene;
	TcpListener listener;
	TcpClient socket;
	readonly ByteWriter outgoing = new ByteWriter(1 << 16);
	byte[] inbox;
	readonly List<string> got = new List<string>();
	/// Set by a test: what stands on the second character's cell instead of the rat, a real chest or a mimic posing as one.
	bool chest, mimic;
	uint tick;
	TestRig rig;
	Space space;
	GameContext ctx;
	InteractionSystem system;
	readonly List<GameSystem> systems = new List<GameSystem>();
	Texture2D shot;
	string data;
	int heroX = 4, heroY = 6;

	void Up(bool withUi) {
		scene = new GameObject("Interaction test");
		data = Path.Combine(Application.temporaryCachePath, "interaction-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(data);
		rig = new TestRig(scene.transform);
		space = new Space(scene.transform);
		inbox = new byte[0]; got.Clear(); tick = 0; systems.Clear(); heroX = 4; heroY = 6; chest = mimic = false;
		var options = new LaunchOptions { Data = data };
		var state = new GameState(); var textures = new GameTextures(); var surface = new UiSurface();
		ctx = new GameContext(options, state, new BridgeClient(state, textures, surface), textures, surface, scene.transform, new HostLauncher(options));
		ctx.Provide<IRig>(rig); ctx.Provide<IWorldSpace>(space);
		if (withUi) systems.Add(new SPDVR.UI.UiSystem());
		systems.Add(system = new InteractionSystem());
		foreach (var s in systems) typeof(GameSystem).GetMethod("Attach", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(s, new object[] { ctx });
		foreach (var s in systems) s.Init();
		foreach (var s in systems) s.Start();
		listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		ctx.Client.Connect(((IPEndPoint)listener.LocalEndpoint).Port, "");
		socket = listener.AcceptTcpClient();
		socket.NoDelay = true;
		Add(Msg.HelloAck, w => w.U16(1).Str("test").Bool(true));
		Add(Msg.Scene, w => w.Str("GameScene").Bool(true).Bool(true));
		Add(Msg.Level, w => w.I32(1).I32(1).I32(0).U8(0).Str("SewerLevel").U16(N).U16(N).Str("environment/tiles_sewers.png").Str("environment/water0.png").U8(0).I32(8).I32(7).I32(8));
		Add(Msg.Cells, w => {
			w.U32(N * N);
			for (int i = 0; i < N * N; i++) {
				bool wall = i % N == 0 || i % N == N - 1 || i / N == 0 || i / N == N - 1;
				w.I32(i).U8(wall ? T.WALL : T.EMPTY).U8((int)(CellFlags.Visited | CellFlags.InFov | (wall ? CellFlags.LosBlocking : CellFlags.Passable))).U8(0).U16(0).U16(0).U16(0).U32(0);
			}
		});
		Things();
		Run(80);
		got.Clear();
	}

	[TearDown] public void Down() {
		if (scene == null) return;
		for (int i = systems.Count - 1; i >= 0; i--) systems[i].Dispose();
		ctx.Client.Dispose(); ctx.Ui.Dispose();
		socket?.Close(); listener.Stop();
		Object.DestroyImmediate(scene);
		if (shot != null) Object.DestroyImmediate(shot);
		Directory.Delete(data, true);
	}

	void Add(byte type, Action<ByteWriter> body) { outgoing.Begin(type); body(outgoing); outgoing.End(); }

	SPDVR.UI.WidgetPanel WristBar => (SPDVR.UI.WidgetPanel)typeof(SPDVR.UI.UiSystem).GetField("bar", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ctx.Get<SPDVR.UI.IVrUi>());

	/// FAILS IF: while the view glides after a step, the ray starts over 5 mm from where it did on the hand, or the wrist's
	/// buttons move over 5 mm against the wrist.
	void RideAlong() {
		LineRenderer ray = null;
		foreach (var l in scene.GetComponentsInChildren<LineRenderer>(true)) if (l.name == "Right ray") ray = l;
		rig.LeftAt = new Vector3(-0.15f, 1.35f, 0.4f); Run(40);
		Assert.IsTrue(ray.enabled && WristBar.Shown, "ray and wrist");
		Vector3 Start() => ray.transform.TransformPoint(ray.GetPosition(0)) - rig.Anchor(Hand.Right).position;
		Vector3 Bar() => WristBar.PointAt(new Vector2(0, 0)) - rig.LeftAt;
		Vector3 start = Start(), bar = Bar(), root = rig.Root.position;
		heroY--; Things();
		float worst = 0, gone = 0;
		Run(60, () => { worst = Mathf.Max(worst, (Start() - start).magnitude, (Bar() - bar).magnitude); gone = (rig.Root.position - root).magnitude; });
		Assert.AreEqual(2, gone, 0.05f, "the view follows a step of 2 m");
		Assert.Less(worst, 0.005f, "metres apart");
		heroY++; Things(); Run(60);
	}

	/// FAILS IF: after the player has walked 0.4 m through the room, "Recentre" on the wrist does not bring the middle of the
	/// hero's cell back under his head.
	void PressRecentre() {
		var head = rig.Camera.transform;
		head.localPosition += new Vector3(0.4f, 0, 0); Run(30);
		float Off() { Vector3 d = space.Root.InverseTransformPoint(head.position) - new Vector3(heroX + 0.5f, 0, -heroY - 0.5f); d.y = 0; return d.magnitude; }
		Assert.Greater(Off(), 0.15f);
		int at = -1;
		for (int i = 0; i < WristBar.Count; i++) if (WristBar.IsButton(i) && WristBar.TextOf(i) == "Recentre") at = i;
		var r = WristBar.RectOf(at);
		rig.RightAim = WristBar.PointAt(new Vector2(r.X + r.W * 0.5f, r.Y + r.H * 0.5f)) - rig.RightAt; Run(5);
		rig.Right.Trigger.Set(true, Dt); Run(5); rig.Right.Trigger.Set(false, Dt); Run(30);
		Assert.Less(Off(), 0.03f, "cells from the middle");
		head.localPosition -= new Vector3(0.4f, 0, 0); rig.RightAim = new Vector3(0, -0.6f, 0.8f); Run(5);
		ctx.Get<SPDVR.UI.IVrUi>().Recentre(); system.Controls.Rig.Recentre(head.localPosition, head.localRotation, new InteractionSettings()); Run(30);
	}

	/// The hero, who is ready, and an enemy two cells north and one east of his first place.
	void Things() {
		Add(Msg.Chars, w => {
			w.U16(chest ? 1 : 2);
			for (int i = 0; i < (chest ? 1 : 2); i++) {
				int x = i == 0 ? heroX : 5, y = i == 0 ? heroY : 4;
				w.I32(1 + i).I32(1 + i).Bool(true).Str(i == 0 ? "Hero" : mimic ? "Chest" : "Rat").U8((int)(i == 0 ? CharKind.Hero : mimic ? CharKind.Neutral : CharKind.Enemy)).I32(y * N + x).I32(0).U16(0).U16(0).U16(12).U16(15);
				w.F32(x * 16 + 8).F32(y * 16 + 2.5f).F32(12).F32(15).U8(0).U8(0).U32(0xFFFFFFFF).U32(0x80808080).I32(20).I32(20).I32(0).U32(0);
			}
		});
		Add(Msg.Heaps, w => { w.U16(chest ? 1 : 0); if (chest) w.I32(4 * N + 5).U8((int)SPDVR.Actors.HeapType.Chest).I32(-1).U8(1).Str("chest"); });
		Add(Msg.Player, w => {
			w.I32(20).I32(20).I32(0).I32(1).I32(3).I32(10).I32(10).I32(0).I32(0).I32(1).I32(heroY * N + heroX).Bool(true).Bool(false).U8(0).F32(0).I32(8);
			for (int i = 0; i < 4; i++) w.Bool(false).I32(0).U16(0).U16(0).U16(0).U16(0).Str("");
			w.U8(6);
			for (int i = 0; i < 6; i++) w.Bool(false).I32(0).U16(0).U16(0).U16(0).U16(0).I32(1).Bool(true).Str("").U32(0).Str("").U32(0).I32(-1).U16(0).U16(0).U16(0).U16(0).Str("");
			w.U8(0).I32(-1);
		});
	}

	void Tick() {
		int before = ctx.Client.TicksApplied;
		outgoing.Begin(Msg.TickEnd).U32(++tick).F32(1 / 60f); outgoing.End();
		socket.GetStream().Write(outgoing.Data, 0, outgoing.Length);
		outgoing.Clear();
		var until = DateTime.Now.AddSeconds(10);
		while (ctx.Client.TicksApplied == before) { ctx.Client.Pump(); Thread.Sleep(1); if (DateTime.Now > until) Assert.Fail("the tick did not arrive"); }
	}

	void Run(int frames, Action each = null) {
		var smooth = typeof(GameState).GetMethod("Smooth", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		for (int i = 0; i < frames; i++) {
			Tick();
			smooth.Invoke(ctx.State, new object[] { Dt });
			rig.Pose();
			foreach (var s in systems) s.Update(Dt);
			foreach (var s in systems) s.LateUpdate(Dt);
			Edges(rig.Left); Edges(rig.Right);
			each?.Invoke();
		}
		Thread.Sleep(20);
		Receive();
	}
	/// The real rig sets each button every frame; here a button keeps its state until a test changes it.
	static void Edges(HandState h) {
		h.Trigger.Set(h.Trigger.Held, Dt); h.Grip.Set(h.Grip.Held, Dt); h.Primary.Set(h.Primary.Held, Dt);
		h.Secondary.Set(h.Secondary.Held, Dt); h.StickClick.Set(h.StickClick.Held, Dt); h.Menu.Set(h.Menu.Held, Dt);
	}

	void Receive() {
		var s = socket.GetStream();
		var b = new byte[65536];
		while (s.DataAvailable) { int n = s.Read(b, 0, b.Length), o = inbox.Length; Array.Resize(ref inbox, o + n); Buffer.BlockCopy(b, 0, inbox, o, n); }
		int at = 0;
		while (inbox.Length - at >= 4) {
			int len = BitConverter.ToInt32(inbox, at);
			if (inbox.Length - at - 4 < len) break;
			int p = at + 5, type = inbox[at + 4];
			if (type == Msg.CHandleCell) got.Add("cell " + BitConverter.ToInt32(inbox, p) + " " + inbox[p + 4]);
			else if (type == Msg.CStep) got.Add("step " + (sbyte)inbox[p] + " " + (sbyte)inbox[p + 1]);
			else if (type == Msg.CScroll) got.Add("scroll");
			else if (type == Msg.CQuickSlot) got.Add("slot " + inbox[p] + " " + inbox[p + 1]);
			else if (type == Msg.CGameAction && inbox[at + 3 + len] != 0) got.Add("action " + Encoding.UTF8.GetString(inbox, p + 2, BitConverter.ToUInt16(inbox, p)));
			at += 4 + len;
		}
		var rest = new byte[inbox.Length - at];
		Buffer.BlockCopy(inbox, at, rest, 0, rest.Length);
		inbox = rest;
	}
	string Sent => string.Join(", ", got);

	void Aim(int x, int y, float up = 0) =>
		rig.RightAim = rig.Root.InverseTransformPoint(space.Root.TransformPoint(new Vector3(x + 0.5f, up, -y - 0.5f))) - rig.RightAt;

	Texture2D Shoot(string name) {
		var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		rig.Camera.targetTexture = rt;
		rig.Camera.Render();
		rig.Camera.targetTexture = null;
		var old = RenderTexture.active;
		RenderTexture.active = rt;
		if (shot != null) Object.DestroyImmediate(shot);
		shot = new Texture2D(W, H, TextureFormat.RGBA32, false);
		shot.ReadPixels(new Rect(0, 0, W, H), 0, 0);
		shot.Apply();
		RenderTexture.active = old;
		rt.Release();
		Object.DestroyImmediate(rt);
		string dir = Path.Combine(Application.dataPath, "../Logs/interaction-shots");
		Directory.CreateDirectory(dir);
		File.WriteAllBytes(Path.Combine(dir, name + ".png"), shot.EncodeToPNG());
		return shot;
	}
	/// Colour where a point of the level appears in the last picture.
	Color At(Vector3 local) {
		Vector3 v = rig.Camera.WorldToViewportPoint(space.Root.TransformPoint(local));
		Assert.IsTrue(v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1, "not in the picture: " + local);
		return shot.GetPixel((int)(v.x * W), (int)(v.y * H));
	}

	// FAILS IF: a shader is missing, has a compile error or is not supported here.
	[Test] public void ShadersCompile() {
		foreach (string n in new[] { "SPDVR/InteractionOverlay", "SPDVR/InteractionShade" }) {
			var s = Materials.Find(n);
			Assert.IsNotNull(s, n);
			Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(s), n);
			Assert.IsTrue(s.isSupported, n);
		}
	}

	// FAILS IF: the player is not at the hero; the enemy's cell is not outlined in red at its corner; the way to a cell
	// has no dots; the ray is not visible; or the trigger sends something else than one click on the marked cell.
	[Test] public void MarksAndClicks() {
		Up(false);
		Assert.Less((rig.Root.position - new Vector3(9, 0, -13)).magnitude, 0.05f, "rig at " + rig.Root.position);
		Aim(5, 4, 0.4f); Run(30); Aim(5, 4, 0.4f); Run(20);
		Assert.AreEqual(Mark.Attack, system.Controls.View.Mark);
		Shoot("attack");
		Color c = At(new Vector3(5.5f - 0.44f, 0.03f, -4.5f - 0.44f));
		Assert.IsTrue(c.r > 0.75f && c.g < 0.45f && c.b < 0.45f, "corner of the cell: " + c);
		rig.Right.Trigger.Set(true, Dt); Run(8); rig.Right.Trigger.Set(false, Dt); Run(20);
		Assert.AreEqual("cell " + (4 * N + 5) + " " + InteractionController.Pointed, Sent);

		Aim(2, 3); Run(40); Aim(2, 3); Run(20);
		Assert.AreEqual(Mark.Move, system.Controls.View.Mark);
		var path = system.Controls.View.Path;
		Assert.Greater(path.Count, 1);
		Shoot("move");
		int dots = 0;
		for (int i = 0; i < path.Count - 1; i++) if (At(new Vector3(path[i] % N + 0.5f, 0.03f, -(path[i] / N) - 0.5f)).r > 0.6f) dots++;
		Assert.GreaterOrEqual(dots, path.Count - 2, "dots of the way"); // the ray may cross one
		Vector3 near = rig.Root.TransformPoint(rig.RightAt + rig.RightAim.normalized * 0.4f);
		Vector3 v = rig.Camera.WorldToViewportPoint(near);
		float best = 0;
		for (int dx = -4; dx <= 4; dx++) best = Mathf.Max(best, shot.GetPixel((int)(v.x * W) + dx, (int)(v.y * H)).r);
		Assert.Greater(best, 0.6f, "the ray");
	}

	// FAILS IF: while the view glides the picture's corners do not get darker or its middle does, or
	// the picture gets see-through; at the turn of a mode
	// change anything is still visible; or afterwards the level is not a model in front of the player.
	[Test] public void DarknessAndModes() {
		Up(false);
		Aim(4, 7); Run(20);
		heroY = 5;
		Things();
		float edge = 0;
		for (int i = 0; i < 30 && edge < 0.6f; i++) { Run(1); edge = system.Controls.Rig.Vignette; }
		Assert.GreaterOrEqual(edge, 0.6f, "hardly moved");
		Shoot("glide");
		Color corner = shot.GetPixel(4, H - 5), middle = shot.GetPixel(W / 2, H / 2);
		Assert.Less(corner.r, 0.15f, "corner");
		foreach (var p in shot.GetPixels32()) Assert.AreEqual(255, p.a, "the picture became transparent");
		Assert.Greater(middle.r, 0.4f, "middle");
		Run(72);
		Shoot("still");
		Assert.Greater(shot.GetPixel(4, H - 5).r, 0.4f, "still dark after moving");

		rig.Left.StickClick.Set(true, Dt); Run(4); rig.Left.StickClick.Set(false, Dt);
		float darkest = 0;
		for (int i = 0; i < 40 && system.Controls.Rig.Mode == ViewMode.FirstPerson; i++) Run(1);
		darkest = system.Controls.Rig.Fade;
		Shoot("cut");
		foreach (var p in shot.GetPixels32()) Assert.Less(p.r + p.g + p.b, 60, "visible at the cut, fade " + darkest);
		Run(60);
		Assert.AreEqual(ViewMode.Diorama, space.Mode);
		Aim(5, 5); Run(40); Aim(5, 5); Run(10);
		Shoot("diorama");
		Assert.AreEqual(1f / N, space.Root.localScale.x, 0.001f, "all of the room, a metre wide");
		Vector3 hero = rig.Camera.transform.parent.InverseTransformPoint(space.Root.TransformPoint(new Vector3(4.5f, 0, -5.5f)));
		Assert.That(hero.z, Is.InRange(0.3f, 0.8f)); Assert.That(hero.y, Is.InRange(0.7f, 1.35f));
		Assert.AreEqual(5 * N + 5, system.Controls.View.Cell);
		Assert.Greater(At(new Vector3(5.5f - 0.44f, 0.03f, -5.5f - 0.44f)).r, 0.6f, "mark on the model");
	}

	void Hints(AimKind aim, bool choosing, params int[] who) =>
		Add(Msg.Hints, w => { w.U8((int)aim).Bool(choosing).Bool(false).U16(who.Length); foreach (int id in who) w.I32(id); });
	void Ask(string prompt) => Add(Msg.Targeting, w => w.Bool(prompt != null).Str(prompt ?? "").I32(-1));

	/// The striking hand from above the shoulder down towards the enemy, in a fifth of a second.
	void Blow() {
		Vector3 rest = rig.RightAt, d = rig.Root.InverseTransformPoint(space.Root.TransformPoint(new Vector3(5.5f, 0, -4.5f)));
		d.y = 0; d.Normalize();
		Vector3 from = new Vector3(0, 1.8f, 0) + d * 0.1f, to = new Vector3(0, 1.1f, 0) + d * 0.65f;
		for (int i = 1; i <= 30; i++) { rig.RightAt = Vector3.Lerp(rest, from, Player.Ease(i / 30f)); Run(1); }
		for (int i = 1; i <= 14; i++) { rig.RightAt = Vector3.Lerp(from, to, Player.Ease(i / 14f)); Run(1); }
		Run(12);
		for (int i = 1; i <= 40; i++) { rig.RightAt = Vector3.Lerp(to, rest, Player.Ease(i / 40f)); Run(1); }
	}

	// FAILS IF: before the first hints message the arc is not chosen by the prompt as until now, a blow at an enemy two
	// cells away is sent; or after it the game's word does not win over the prompt (arc and beam), the enemy it calls
	// attackable at that distance is not struck, or is still struck once the game takes it back.
	[Test] public void TheGamesHintsReplaceGuessing() {
		Up(false);
		Aim(5, 4, 0.4f);
		Ask("Choose direction to zap"); Run(40); Aim(5, 4, 0.4f); Run(10);
		Assert.AreEqual((true, false), (system.Controls.View.Aiming, system.Controls.View.AimArc), "inferred beam");
		Ask("Throw it where?"); Run(5);
		Assert.IsTrue(system.Controls.View.AimArc, "inferred arc");
		Ask(null); Run(10); got.Clear();
		Blow();
		Assert.IsEmpty(got, "struck at two cells: " + Sent);

		Hints(AimKind.Zap, false); Ask("Throw it where?"); Run(5);
		Assert.IsFalse(system.Controls.View.AimArc, "the game said beam");
		Hints(AimKind.Throw, false); Ask("Choose direction to zap"); Run(5);
		Assert.IsTrue(system.Controls.View.AimArc, "the game said throw");
		Hints(AimKind.Unknown, false, 2); Ask(null); Run(10); got.Clear();
		Blow();
		Assert.AreEqual("cell " + (4 * N + 5) + " 0", Sent, "a spear reaches two cells");
		Hints(AimKind.Unknown, false); Run(5); got.Clear();
		Blow();
		Assert.IsEmpty(got, "struck although the game said no");
		// the inventory pane waits for an item: B ends the choice, and only then
		Hints(AimKind.Unknown, true); Run(5);
		rig.Right.Secondary.Set(true, Dt); Run(5); rig.Right.Secondary.Set(false, Dt); Run(30);
		Assert.AreEqual("action back", Sent);
	}

	// FAILS IF: pointing at a mimic that still passes for a chest gives another mark, another picture (more than noise) or
	// another click than a real chest there; or the comparison cannot tell a chest from an enemy.
	[Test] public void AMimicIsPointedAtLikeAChest() {
		var seen = new Color32[3][]; var marks = new Mark[3]; var sent = new string[3];
		for (int k = 0; k < 3; k++) {
			Up(false);
			chest = k == 0; mimic = k == 1;
			Things(); Aim(5, 4, 0.2f); Run(40); Aim(5, 4, 0.2f); Run(30);
			marks[k] = system.Controls.View.Mark;
			seen[k] = Shoot("chest-" + k).GetPixels32();
			got.Clear();
			rig.Right.Trigger.Set(true, Dt); Run(8); rig.Right.Trigger.Set(false, Dt); Run(20);
			sent[k] = Sent;
			if (k < 2) Down();
		}
		int Different(Color32[] a, Color32[] b) { int n = 0; for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 40) n++; return n; }
		Assert.AreEqual((Mark.Loot, Mark.Loot, Mark.Attack), (marks[0], marks[1], marks[2]));
		Assert.AreEqual(sent[0], sent[1]);
		Assert.LessOrEqual(Different(seen[0], seen[1]), 20);
		Assert.Greater(Different(seen[0], seen[2]), 200, "blind");
	}

	// FAILS IF: together with the real UI the left grip does not wait, the
	// settings board does not stop the buttons or does not let him walk, the ray to it is hidden behind it, or B does not close it, or the view chosen on the board is not taken.
	[Test] public void WorksWithTheRealUi() {
		Up(true);
		var ui = ctx.Get<SPDVR.UI.IVrUi>();
		RideAlong();
		PressRecentre();
		got.Clear();
		Assert.AreSame(system.Controls.Wheel, ctx.Get<QuickWheel>());
		rig.LeftAim = new Vector3(0, 0, 1); Run(5);
		rig.Left.Grip.Set(true, Dt); Run(8); rig.Left.Grip.Set(false, Dt); Run(20);
		Assert.AreEqual("action rest", Sent);

		got.Clear(); ui.OpenSettings(); Run(10);
		rig.Left.Stick = new Vector2(0, 1); Run(30); rig.Left.Stick = Vector2.zero; Run(5);
		StringAssert.StartsWith("step 0 -1", Sent, "the menu is no reason to stand still");
		got.Clear(); rig.Left.Grip.Set(true, Dt); Run(5); rig.Left.Grip.Set(false, Dt); Run(10);
		Assert.IsEmpty(got, "waited behind the board: " + Sent);
		var board = ((SPDVR.UI.UiSystem)ui).SettingsBoard;
		rig.RightAim = board.PointAt(new Vector2(board.Width * 0.5f, board.Height * 0.3f)) - rig.RightAt;
		Quaternion before = rig.Camera.transform.localRotation;
		rig.Camera.transform.localRotation = Quaternion.LookRotation(board.PointAt(new Vector2(board.Width * 0.5f, board.Height * 0.5f)) - rig.Camera.transform.localPosition);
		Run(10);
		Shoot("ray-on-board");
		int crossed = 0;
		for (int i = 0; i < 8; i++) { // the last third of the ray lies before the board
			Vector3 q = rig.Camera.WorldToViewportPoint(rig.Root.TransformPoint(rig.RightAt + rig.RightAim * (0.66f + 0.04f * i)));
			float most = 0, around = 1;
			for (int dx = -6; dx <= 6; dx++) { float g = shot.GetPixel((int)(q.x * W) + dx, (int)(q.y * H)).b; most = Mathf.Max(most, g); around = Mathf.Min(around, g); }
			if (most - around > 0.15f) crossed++;
		}
		Assert.GreaterOrEqual(crossed, 6, "the ray before the board");
		rig.Camera.transform.localRotation = before;
		rig.Right.Secondary.Set(true, Dt); Run(5); rig.Right.Secondary.Set(false, Dt); Run(10);
		Assert.IsFalse(ui.Modal);
		Assert.IsEmpty(got, "the game got a button meant for the board: " + Sent);
		rig.Left.Stick = new Vector2(0, 1); Run(15); rig.Left.Stick = Vector2.zero; Run(5);
		Assert.AreEqual("step 0 -1", got.Count > 0 ? got[0] : "nothing");

		ui.Settings.View = ViewMode.Diorama; ui.Settings.Changed.Fire();
		Run(80);
		Assert.AreEqual(ViewMode.Diorama, system.Controls.Rig.Mode);
		Assert.AreEqual(ViewMode.Diorama, space.Mode);
	}

	/// One part of the game's surface of 1280x800, and the hand's ray on the middle of it.
	void PointAtRegion(Hand hand, RegionKind kind, int x, int y, int w, int h) {
		Add(Msg.UiFrame, o => o.U16(1280).U16(800).U16(0).U16(0).U16(1).U16(1).U8(0).U32(4).U32(0xFF000000));
		Add(Msg.Regions, o => o.U8(1).U8((int)kind).I32(5).U16(x).U16(y).U16(w).U16(h).Str(kind.ToString()));
		Run(60);
		var ui = (SPDVR.UI.UiSystem)ctx.Get<SPDVR.UI.IVrUi>();
		SPDVR.UI.SurfacePanel panel = null;
		foreach (var p in ui.SurfacePanels) if (p.Used && p.Place.Kind == kind) panel = p;
		Assert.IsNotNull(panel, "no " + kind);
		Vector3 to = panel.PointAt(new Vector2(x + w * 0.5f, y + h * 0.5f));
		if (hand == Hand.Left) rig.LeftAim = to - rig.LeftAt; else rig.RightAim = to - rig.RightAt;
		Run(10);
		Assert.GreaterOrEqual(ui.BeamLength(hand), 0, "the ray is not on the " + kind + ": the test proves nothing");
		got.Clear();
	}

	// FAILS IF: with the left ray on a game window a push of the left stick sends a step, or the window does not take the
	// stick; or, with no window and the left ray on the inventory pane, that push does not send the step north as the
	// first message (a scroll counts as one); or with the right ray on the pane the right stick does not turn.
	[Test] public void WalksWhileTheOffHandPointsAtTheInventoryPane() {
		Up(true);
		var ui = ctx.Get<SPDVR.UI.IVrUi>();
		PointAtRegion(Hand.Left, RegionKind.Window, 340, 100, 600, 600);
		Assert.IsTrue(ui.UsesStick(Hand.Left), "a window scrolls");
		rig.Left.Stick = new Vector2(0, 1); Run(30); rig.Left.Stick = Vector2.zero; Run(5);
		foreach (string m in got) Assert.IsFalse(m.StartsWith("step"), "walked behind a window: " + Sent);

		PointAtRegion(Hand.Left, RegionKind.InventoryPane, 720, 555, 560, 245);
		rig.Left.Stick = new Vector2(0, 1); Run(15); rig.Left.Stick = Vector2.zero; Run(5);
		Assert.AreEqual("step 0 -1", got.Count > 0 ? got[0] : "nothing", "sent: " + Sent);
		CollectionAssert.DoesNotContain(got, "scroll");

		rig.LeftAim = new Vector3(0, -1, 0.3f);
		PointAtRegion(Hand.Right, RegionKind.InventoryPane, 720, 555, 560, 245);
		float yaw = rig.Root.eulerAngles.y;
		rig.Right.Stick = new Vector2(1, 0); Run(5); rig.Right.Stick = Vector2.zero; Run(5);
		Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, rig.Root.eulerAngles.y)), 10, "did not turn");
	}

	// FAILS IF: together with the real UI, with the right ray on the inventory pane, the right stick pressed once, then tilted to the
	// lower right does not use the third slot once, the UI does not know of the wheel, or the pane scrolls or the view turns
	// meanwhile; or if the wheel drawn is not the one without the outer ring (its board is narrower than 0.36 m), or is not
	// before the camera.
	[Test] public void TheItemWheelWorksWithTheRealUi() {
		Up(true);
		var ui = ctx.Get<SPDVR.UI.IVrUi>();
		PointAtRegion(Hand.Right, RegionKind.InventoryPane, 720, 555, 560, 245);
		float yaw = rig.Root.eulerAngles.y;
		rig.Right.StickClick.Set(true, Dt); Run(5); rig.Right.StickClick.Set(false, Dt); Run(20);
		Assert.IsTrue(ui.WheelOpen);
		rig.Right.Stick = new Vector2(0.866f, -0.5f); Run(15);
		var board = scene.transform.GetComponentsInChildren<MeshRenderer>();
		MeshRenderer slots = System.Array.Find(board, r => r.name == "Slots");
		Assert.IsNotNull(slots, "nothing is drawn");
		Assert.That(slots.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, Is.InRange(0.2f, 0.36f));
		Vector3 v = rig.Camera.WorldToViewportPoint(slots.bounds.center);
		Assert.IsTrue(v.z > 0.4f && v.x > 0.2f && v.x < 0.8f && v.y > 0.2f && v.y < 0.8f, "in view: " + v);
		rig.Right.Stick = Vector2.zero; Run(20);
		Assert.AreEqual("slot 2 0", Sent);
		Assert.AreEqual(yaw, rig.Root.eulerAngles.y, 0.01f);
		Assert.IsFalse(ui.WheelOpen);
	}

	// FAILS IF: a direction icon pressed in the real UI does not reach the controls: the enemy's cell has to be sent once, as
	// pointed at, which the UI's own click would not say; or it sends anything behind the settings board.
	[Test] public void ADirectionIconReachesTheControls() {
		Up(true);
		var ui = (SPDVR.UI.UiSystem)ctx.Get<SPDVR.UI.IVrUi>();
		var press = typeof(SPDVR.UI.UiSystem).GetMethod("OnCell", BindingFlags.Instance | BindingFlags.NonPublic);
		press.Invoke(ui, new object[] { 4 * N + 5 }); Run(20);
		Assert.AreEqual("cell " + (4 * N + 5) + " " + InteractionController.Pointed, Sent);
		got.Clear(); ui.OpenSettings(); Run(5);
		press.Invoke(ui, new object[] { 4 * N + 5 }); Run(20);
		Assert.IsEmpty(got, Sent);
	}

	// FAILS IF: the stick that panels scroll by is not at rest while it is pressed in and, after that, until it was back in the
	// middle; does not work again then; or the tilt that the item wheel reads is not the real one all the while.
	[Test] public void APressedStickScrollsNothing() {
		var real = new SPDVR.Rig.PlayerRig();
		var rest = typeof(SPDVR.Rig.PlayerRig).GetMethod("RestPressed", BindingFlags.Instance | BindingFlags.NonPublic);
		foreach ((float y, bool pressed, float seen) in new[] { (1f, false, 1f), (1f, true, 0f), (0f, true, 0f), (1f, true, 0f), (1f, false, 0f), (0.6f, false, 0f), (0.1f, false, 0.1f), (1f, false, 1f) }) {
			real.Right.StickClick.Set(pressed, Dt); real.Right.Stick = new Vector2(0, y);
			rest.Invoke(real, new object[] { Hand.Right, real.Right });
			Assert.AreEqual((seen, y), (real.Right.Stick.y, real.Tilt(Hand.Right).y), y + " " + pressed);
		}
	}

	static void Click(SPDVR.UI.WidgetPanel p, string label) {
		for (int i = 0; i < p.Count; i++) {
			if (!p.IsButton(i) || p.TextOf(i) != label) continue;
			var r = p.RectOf(i);
			var at = new Vector2(r.X + r.W / 2, r.Y + r.H / 2);
			p.OnDown(1, at, false); p.OnUp(1, at);
			return;
		}
		Assert.Fail("no button " + label);
	}

	// FAILS IF: while the right ray rests on a button at the left wrist the left grip does not wait; the left trigger, which asks for the cell the right hand points at, sends something although that is a
	// button; or it does not ask for the enemy's cell as soon as the right hand points there.
	[Test] public void TheLeftHandWorksWhileTheRightPointsAtTheWrist() {
		Up(true);
		var ui = ctx.Get<SPDVR.UI.IVrUi>();
		rig.LeftAt = new Vector3(-0.15f, 1.35f, 0.4f); rig.LeftAim = new Vector3(0, 0, 1); Run(40);
		var r = WristBar.RectOf(0);
		rig.RightAim = WristBar.PointAt(new Vector2(r.X + r.W * 0.5f, r.Y + r.H * 0.5f)) - rig.RightAt; Run(20);
		Assert.GreaterOrEqual(ui.BeamLength(Hand.Right), 0, "the ray is not on the button: the test proves nothing");
		got.Clear();
		rig.Left.Trigger.Set(true, Dt); Run(8); rig.Left.Trigger.Set(false, Dt); Run(20);
		Assert.IsEmpty(got, "a button is no cell: " + Sent);
		rig.Left.Grip.Set(true, Dt); Run(8); rig.Left.Grip.Set(false, Dt); Run(20);
		Assert.AreEqual("action rest", Sent, "the left grip");
		Aim(5, 4, 0.4f); Run(40); Aim(5, 4, 0.4f); Run(20);
		got.Clear();
		rig.Left.Trigger.Set(true, Dt); Run(8); rig.Left.Trigger.Set(false, Dt); Run(20);
		Assert.AreEqual("cell " + (4 * N + 5) + " 1", Sent);
	}

	// FAILS IF: on any frame of a step or of a snap turn, with hands and head at rest, the panel at the wrist moves more
	// than 1 mm against the hand's anchor, or the ray starts more than 1 mm from the hand or points more than 0.1 degrees
	// away from where the hand aims; or the rig did not move by more than 2 cm in a frame and turn, so that nothing was tested.
	[Test] public void NothingLeavesTheHandOnTheWay() {
		Up(true);
		var bar = ((SPDVR.UI.UiSystem)ctx.Get<SPDVR.UI.IVrUi>()).Bar.Go.transform;
		var ray = rig.Anchor(Hand.Right).GetComponentInChildren<LineRenderer>();
		rig.RightAim = new Vector3(0, -1, 0.5f);
		Run(40);
		Assert.IsTrue(ray.enabled);
		Vector3 rest = rig.Anchor(Hand.Left).InverseTransformPoint(bar.position), before = rig.Root.position;
		float yaw = rig.Root.eulerAngles.y, fastest = 0, worstPanel = 0, worstRay = 0, worstAngle = 0;
		void Check() {
			fastest = Mathf.Max(fastest, (rig.Root.position - before).magnitude);
			before = rig.Root.position;
			worstPanel = Mathf.Max(worstPanel, (rig.Anchor(Hand.Left).InverseTransformPoint(bar.position) - rest).magnitude);
			Vector3 a = ray.transform.TransformPoint(ray.GetPosition(0)), b = ray.transform.TransformPoint(ray.GetPosition(1));
			worstRay = Mathf.Max(worstRay, (a - rig.Anchor(Hand.Right).position).magnitude);
			worstAngle = Mathf.Max(worstAngle, Vector3.Angle(b - a, rig.Root.TransformDirection(rig.RightAim)));
		}
		heroY = 5; Things();
		Run(40, Check);
		Assert.Greater(fastest, 0.02f, "hardly moved: the test proves nothing");
		rig.Right.Stick = new Vector2(1, 0); Run(5, Check); rig.Right.Stick = Vector2.zero; Run(5, Check);
		Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, rig.Root.eulerAngles.y)), 10, "did not turn: the test proves nothing");
		Assert.Less(worstPanel, 0.001f, "the panel at the wrist");
		Assert.Less(worstRay, 0.001f, "the start of the ray");
		Assert.Less(worstAngle, 0.1f, "the direction of the ray");
	}

	// FAILS IF: with the player half a metre beside the hero, a Recentre button (at the wrist, on the settings board) or the
	// headset's own recentring, reported three times, does not bring the hero's cell under the head within 5 mm.
	[Test] public void EveryRecentreBringsThePlayerBack() {
		Up(true);
		var ui = (SPDVR.UI.UiSystem)ctx.Get<SPDVR.UI.IVrUi>();
		var hero = new Vector3(9, 0, -13);
		float Away() { Vector3 d = rig.Camera.transform.position - hero; d.y = 0; return d.magnitude; }
		Vector3 head = rig.Camera.transform.localPosition;
		float side = 0.5f;
		foreach (string how in new[] { "wrist", "board", "headset" }) {
			rig.Camera.transform.localPosition = head + new Vector3(side, 0, 0); side = -side;
			Run(5);
			Assert.Greater(Away(), 0.4f, "already there: the test proves nothing");
			if (how == "wrist") Click(ui.Bar, "Recentre");
			else if (how == "board") { ui.OpenSettings(); Run(2); Click(ui.SettingsBoard, "Recentre"); }
			else for (int i = 0; i < 3; i++) { SPDVR.Rig.QuestDisplay.OriginMoved(null); Run(1); }
			Run(5);
			Assert.Less(Away(), 0.005f, how);
			ui.Back();
		}
	}
}
}
