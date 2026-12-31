// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;
using AppUiHit = SPDVR.App.UiHit;
using Hand = SPDVR.App.Hand;
using HandState = SPDVR.App.HandState;
using ViewMode = SPDVR.App.ViewMode;

namespace SPDVR.UI {

/// The interface in the world: shows the regions of the game's UI surface as panels around the player, works them with
/// rays and fingers, and adds what only VR needs. Everything it decides is in the plain classes beside it; this class
/// connects them to the rig, the game state and the scene.
public sealed class UiSystem : GameSystem, IUiPicker, IVrUi {
	public override int Order => 400;

	// drawing order, within the overlay queues; the surface panels take 4000..4099
	const int QShade = 3990, QWrist = 4120, QMessage = 4200, QKeyboard = 4300, QSettings = 4320, QCard = 4330, QConnection = 4340, QWheel = 4400;
	/// The drawing order of pointers: above every panel.
	public const int QMarks = 4900;
	const float MinShare = 0.3f, WallMargin = 0.07f;

	IRig rig;
	IWorldSpace world;
	Fx.FxSettings effects;
	Transform root;

	readonly PanelLayout layout = new PanelLayout();
	readonly List<SurfacePanel> surface = new List<SurfacePanel>();
	readonly List<UiPanel> touchable = new List<UiPanel>(32);
	readonly PointerRouter router = new PointerRouter();
	readonly SurfacePointer pointer = new SurfacePointer();
	/// How far the player may turn before the panels around them come along: past the far edge of the inventory at the side,
	/// or it would flee from whoever wants to face it.
	public const float HudYawDeadZone = 70;
	/// For what appears for a moment and has to be seen: the prompt, toasts, banners, the boss. The rest of the HUD may stay
	/// far behind the look, so that one can turn to it.
	readonly LazyFollow glanceFollow = new LazyFollow();
	readonly LazyFollow hudFollow = new LazyFollow { YawDeadZone = HudYawDeadZone, DistanceDeadZone = 0.3f, Patience = 0.4f, SmoothTime = 0.35f };
	readonly LazyFollow windowFollow = new LazyFollow { YawDeadZone = 55, DistanceDeadZone = 0.45f, Patience = 0.5f, SmoothTime = 0.35f };
	readonly LazyFollow menuFollow = new LazyFollow { YawDeadZone = 75, DistanceDeadZone = 0.8f, Patience = 1.2f, SmoothTime = 0.5f };
	readonly TransitionLogic transition = new TransitionLogic();
	readonly PlayerDiff diff = new PlayerDiff();

	KeyboardPanel keyboard;
	SettingsPanel settingsPanel;
	ControlsCard card;
	ConnectionPanel connection;
	TargetPrompt prompt;
	SystemBar bar;
	WristFeedback feedback;
	WheelView wheelView;
	QuickWheel ownWheel, sharedWheel;
	HeadShade shade;
	Lobby lobby;
	readonly PointerMarks[] marks = new PointerMarks[2];

	bool layoutDirty = true, hadFront, wasConnected, everConnected, raysElsewhere, gripTaken;
	bool wheelReady;
	float searchIn;
	float windowShare = 1, saveIn = -1, checkIn = 1;
	string saved = "", settingsFile;
	int stamp;
	UiPose wristPose;
	bool wristShown;
	Vector3 head;
	float headYaw;
	GameObject starterText;

	public VrSettings Settings { get; private set; }
	/// The parts of the game's surface now shown, for tests and tools.
	public IReadOnlyList<SurfacePanel> SurfacePanels => surface;
	public SettingsPanel SettingsBoard => settingsPanel;
	public KeyboardPanel Keyboard => keyboard;
	public ControlsCard ControlsBoard => card;
	public TargetPrompt Prompt => prompt;
	public SystemBar Bar => bar;
	public Action SelfPressed { private get; set; }
	public Action RecentrePressed { private get; set; }
	void OnRecentre() { RecentrePressed?.Invoke(); Recentre(); }
	public ConnectionPanel ConnectionBoard => connection;
	public bool HandlesWheel { get; set; } = true;

	bool InDungeon => State.Connected && State.Scene.InGame && State.Scene.WorldVisible;
	bool Diorama => world != null && world.Mode == ViewMode.Diorama;

	// ---------------------------------------------------------------- set-up

	public override void Init() {
		Ctx.Provide<IUiPicker>(this);
		Ctx.Provide<IVrUi>(this);
		// 1280x800 at this density makes the game choose 4 surface pixels per game pixel: 320x200 for its layout,
		// which gives text of about one degree on our panels
		if (Ctx.Options.UiDensity == 1f && Ctx.Options.UiWidth == 1280) Ctx.Options.UiDensity = 1.5f;
		settingsFile = string.IsNullOrEmpty(Ctx.Options.Data) ? VrSettings.DefaultFile : System.IO.Path.Combine(Ctx.Options.Data, "vr-settings.json");
		Settings = VrSettings.Load(settingsFile) ?? new VrSettings();
		saved = Settings.ToJson();
		Settings.Changed.Add(ApplySettings);
		pointer.Game = Ctx.Client;

		State.RegionsChanged.Add(() => layoutDirty = true);
		Ctx.Ui.Resized.Add(OnResized);
		State.SceneChanged.Add(OnScene);
		State.LevelChanged.Add(l => { diff.Reset(); if (InDungeon) Cut(); });
		State.Reset.Add(OnReset);
		State.PlayerChanged.Add(OnPlayer);
		State.EventRaised.Add(OnEvent);
	}

	public override void Start() {
		rig = Ctx.Get<IRig>();
		world = Ctx.Get<IWorldSpace>();
		effects = Ctx.Get<Fx.FxSettings>();
		root = new GameObject("UI").transform;
		root.SetParent(rig.Root, false);

		keyboard = new KeyboardPanel(root, QKeyboard) { Haptic = Haptic };
		keyboard.Model.Send = (kind, s) => Ctx.Client.Text(kind, s);
		settingsPanel = new SettingsPanel(root, () => Settings, OnRecentre, QSettings) { Haptic = Haptic };
		connection = new ConnectionPanel(root, () => Ctx.Host.Restart(), Application.Quit, QConnection) { Haptic = Haptic };
		prompt = new TargetPrompt(root, () => Ctx.Client.TapAction("back"), QMessage) { Haptic = Haptic };
		card = new ControlsCard(root, CloseControls, QCard) { Haptic = Haptic };
		bar = new SystemBar(root, OnSelf, OpenControls, OpenSettings, OnRecentre, QWrist) { Haptic = Haptic };
		feedback = new WristFeedback(root, QWrist + 4);
		wheelView = new WheelView(root, Ctx.Textures, QWheel);
		ownWheel = new QuickWheel();
		shade = new HeadShade(rig.Camera.transform, QShade);
		lobby = new Lobby(root);
		for (int i = 0; i < 2; i++) marks[i] = new PointerMarks(root, QMarks);
		router.Haptic = Haptic;

		// one object for the controls' options: theirs if they offer one, with the values saved here
		var shared = Ctx.Get<InteractionSettings>();
		if (shared != null) Settings.Adopt(shared); else Ctx.Provide(Settings.Controls);
		ApplySettings();
		OnScene();
	}

	void Haptic(int hand, float strength, float seconds) => rig.Haptic((Hand)hand, strength * Settings.Controls.Haptics, seconds);

	// ---------------------------------------------------------------- settings

	void ApplySettings() {
		Settings.Sanitize();
		AudioListener.volume = Settings.Volume;
		if (effects != null) { effects.EdgeWarnings = Settings.Warnings; effects.Compass = Settings.Compass; }
		if (world != null && world.Mode != Settings.View) world.Mode = Settings.View;
		layout.Distance = Settings.PanelDistance;
		layout.Size = Settings.PanelSize;
		layout.LeftHanded = Settings.Controls.LeftHanded;
		layoutDirty = true;
		saveIn = 0.5f;
	}

	/// Also notices changes made elsewhere, such as the view mode by the thumbstick.
	void WatchSettings(float dt) {
		if ((checkIn -= dt) <= 0) {
			checkIn = 1;
			if (world != null) Settings.View = world.Mode;
			if (layout.LeftHanded != Settings.Controls.LeftHanded) { layout.LeftHanded = Settings.Controls.LeftHanded; layoutDirty = true; }
			int now = Settings.Stamp();
			if (saveIn < 0 && now != stamp) saveIn = 0.5f;
			stamp = now;
		}
		if (saveIn < 0 || (saveIn -= dt) > 0) return;
		saveIn = -1;
		SaveSettings();
	}

	void SaveSettings() {
		string json = Settings.ToJson();
		if (json != saved && VrSettings.Save(settingsFile, json)) saved = json;
	}

	// ---------------------------------------------------------------- the game's messages

	void OnResized() {
		foreach (var p in surface) { p.Used = false; p.Draw.Mat.mainTexture = Ctx.Ui.Texture; }
		layoutDirty = true;
	}

	void OnScene() {
		if (rig == null) return;
		router.CancelAll();
		layoutDirty = true;
		Cut();
		menuFollow.Clear();
		hudFollow.Clear();
		glanceFollow.Clear();
		windowFollow.Clear();
		if (card.Shown) { router.Forget(card); card.Show(false); } // the lobby opens it again while it is unread
		if (!InDungeon) { diff.Reset(); feedback.Clear(); }
	}

	void Cut() {
		string s = State.Scene.Name;
		// the journey between floors stays dark and quiet around the game's own loading picture
		transition.Cut(InDungeon, !InDungeon && s != "InterlevelScene");
		built = false; sinceCut = 0;
	}

	void OnReset() {
		if (rig == null) return;
		router.CancelAll();
		diff.Reset();
		layoutDirty = true;
	}

	void OnPlayer() {
		if (rig == null) return;
		say = say ?? feedback.Say;
		diff.Update(State.Player, say);
		wheelView.Invalidate();
	}
	Action<string, Color32> say;

	void OnEvent(GameEvent e) {
		if (rig == null) return;
		switch (e.Name) {
			case "descend": case "ascend": case "fall": transition.Leave(); break;
			case "pickup": feedback.Say(string.IsNullOrEmpty(e.S) ? "Picked up" : e.S, UiColors.Text); break;
		}
	}

	// ---------------------------------------------------------------- every frame

	public override void Update(float dt) {
		var cam = rig.Camera.transform;
		head = rig.Root.InverseTransformPoint(cam.position);
		headYaw = Heading(Quaternion.Inverse(rig.Root.rotation) * cam.rotation);

		Connection(dt);
		if (layoutDirty) { layoutDirty = false; Layout(); }
		Follow(dt);
		Place(dt);
		Wheel();
		Point(dt);

		transition.Update(Built(), dt);
		shade.Tick(connection.Shown ? 0 : transition.Fade);
		lobby.Visible = connection.Shown || transition.Lobby && !InDungeon;
		keyboard.Tick();
		settingsPanel.Tick();
		bar.Set(InDungeon, State.Targeting.Active);
		card.Tick(Settings.Controls.LeftHanded);
		wheelView.Tick(sharedWheel != null ? sharedWheel : ownWheel, State.Player);
		WatchSettings(dt);
	}

	bool built;
	int sinceCut; // frames; the actors skip the first, see GameSystem.WaitsForFloor
	World.ITerrain terrain;
	Actors.IActors actors;
	public bool Dark => transition.Dark;

	/// The floor stands complete for the first time since it was entered; what changes later is built in view.
	bool Built() {
		if (State.Level == null || State.Hero == null || sinceCut++ < 2) return built = false;
		terrain = terrain ?? Ctx.Get<World.ITerrain>();
		actors = actors ?? Ctx.Get<Actors.IActors>();
		return built = built || (terrain == null || terrain.Settled) && (actors == null || actors.Pending == 0);
	}

	public override void LateUpdate(float dt) {
		if (rig == null) return;
		// the hands have their final pose for this frame now
		PlaceWrist(dt);
		feedback.Tick(new UiPose(wristPose.ToParent(new Vector3(0, wristHeight + 0.012f, 0)), wristPose.Rot), wristShown, dt);
	}

	/// Heading that stays sensible when one looks straight up or down.
	static float Heading(Quaternion q) {
		Vector3 f = q * Vector3.forward;
		if (Mathf.Abs(f.y) > 0.9f) { Vector3 up = q * Vector3.up; f = f.y > 0 ? -up : up; }
		return UiPose.YawOf(f);
	}

	void Connection(float dt) {
		var host = Ctx.Host;
		if (State.Connected) everConnected = true;
		if (State.Connected != wasConnected) { wasConnected = State.Connected; OnScene(); }
		var link = host.Status == HostStatus.Crashed ? LinkState.Crashed
			: State.Connected ? LinkState.Ok
			: host.Status == HostStatus.Stopped && host.Owned && everConnected ? LinkState.Stopped
			: everConnected ? LinkState.Lost : LinkState.Starting;
		connection.Set(link, link == LinkState.Crashed ? host.Error : Ctx.Client.LastError, dt, 1.2f);
		// the plain text the app shows without a UI
		if (starterText == null && (searchIn -= dt) <= 0) {
			searchIn = 0.5f;
			var t = rig.Root.Find("Status text");
			if (t != null) { starterText = t.gameObject; foreach (var r in starterText.GetComponents<Renderer>()) r.enabled = false; }
		}
	}

	// ---------------------------------------------------------------- panels

	void Layout() {
		layout.Diorama = Diorama;
		layoutDiorama = layout.Diorama;
		layout.Choosing = State.Hints.ChoosingItem;
		if (layout.Choosing && Mathf.Abs(Mathf.DeltaAngle(headYaw, hudFollow.Yaw)) > 20) hudFollow.Clear(); // the pane comes before the eyes
		if (State.Connected) layout.Build(State.Regions, Ctx.Ui.Width, Ctx.Ui.Height, InDungeon);
		else { layout.Panels.Clear(); layout.Covers.Clear(); }

		// keep the panel objects of regions that stay; Used marks those taken in this pass
		for (int i = 0; i < surface.Count; i++) surface[i].Kept = false;
		for (int i = 0; i < layout.Panels.Count; i++) {
			var p = layout.Panels[i];
			var s = Match(p);
			s.Kept = true;
			s.Set(p, layout.Covers);
		}
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (s.Kept) continue;
			if (s.Used) router.Forget(s);
			s.Used = s.Shown = false;
			s.Draw.Visible = false;
		}
		bool front = layout.HasFront && InDungeon;
		if (front && !hadFront) { windowFollow.Clear(); windowShare = 1; }
		hadFront = front;
		pointer.Fenced = MenuOpen;
		pointer.Fence = layout.Menu;
	}
	bool layoutDiorama;

	SurfacePanel Match(in PanelPlacement p) {
		SurfacePanel free = null;
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (s.Kept) continue;
			if (s.Used && s.Place.Kind == p.Kind && s.Place.Id == p.Id) return s;
			if (!s.Used && free == null) free = s;
		}
		if (free != null) return free;
		free = new SurfacePanel(root, Ctx.Ui, pointer);
		free.Draw.Mat.mainTexture = Ctx.Ui.Texture;
		surface.Add(free);
		return free;
	}

	void Follow(float dt) {
		if (Diorama != layoutDiorama || State.Hints.ChoosingItem != layout.Choosing) layoutDirty = true;
		hudFollow.Update(headYaw, head, dt);
		glanceFollow.Update(headYaw, head, dt);
		windowFollow.Update(headYaw, head, dt);
		if (menuFollow.Update(headYaw, head, dt)) lobby.Face(menuFollow.Yaw, menuFollow.Pos);
	}

	static bool Glance(RegionKind k) => k == RegionKind.Toast || k == RegionKind.Banner || k == RegionKind.BossBar;

	/// The place windows and the client's own large panels refer to.
	LazyFollow Front => InDungeon ? windowFollow : menuFollow;

	void Place(float dt) {
		bool walls = InDungeon && !Diorama && State.Level != null;
		// all windows shrink together, or they would no longer fit into each other
		float share = 1;
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (s.Used && s.Place.Anchor == UiAnchor.Window && walls) share = Mathf.Min(share, Room(s, windowFollow, s.Place.Distance));
		}
		windowShare = Ease(windowShare, share, dt);
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (!s.Used || s.Place.Anchor == UiAnchor.Wrist) continue;
			// while the game asks for a cell our own prompt replaces its toast
			bool hidden = s.Place.Kind == RegionKind.Toast && State.Targeting.Active;
			s.Shown = !hidden;
			s.Draw.Visible = !hidden;
			if (hidden) continue;
			float at = windowShare;
			bool hud = s.Place.Anchor == UiAnchor.Hud;
			if (hud) {
				at = s.Share = Ease(s.Share, walls ? Room(s, Glance(s.Place.Kind) ? glanceFollow : hudFollow, s.Place.Distance) : 1, dt);
			}
			var f = !hud ? Front : Glance(s.Place.Kind) ? glanceFollow : hudFollow;
			s.SetPose(PanelLayout.PoseOf(s.Place, f.Yaw, f.Pos, s.Place.Distance * at), at);
			// the tags hang where the weapon is held; its blade must not hide them
			s.Draw.Over = Diorama || at < 0.999f || s.Place.Kind == RegionKind.Tag;
			float want = 1;
			// the log steps back while the wrist is held up before it
			if (s.Place.Kind == RegionKind.Log && wristShown) {
				Vector3 text = s.PointAt(new Vector2(s.Bounds.X + s.Bounds.W * 0.4f, s.Bounds.Y + s.Bounds.H * 0.5f)) - head, wrist = wristMiddle - head;
				want = PanelLayout.LogBehindWrist(Mathf.DeltaAngle(UiPose.YawOf(text), UiPose.YawOf(wrist)), UiPose.PitchOf(text) - UiPose.PitchOf(wrist));
			}
			s.Draw.Fade = Mathf.MoveTowards(s.Draw.Fade, want, dt / 0.12f);
		}

		float front = Front.Yaw;
		Vector3 eye = Front.Pos;
		if (settingsPanel.Shown) PlaceOwn(settingsPanel, front, -3, 0.72f, eye, walls);
		// in the lobby the card opens by itself, beside the menu, until it has been closed once
		if (!InDungeon && transition.Lobby && State.Connected && !Settings.ControlsRead) card.Show(true);
		if (card.Shown && InDungeon) PlaceOwn(card, front, -2, 0.8f, eye, walls);
		else if (card.Shown) PlaceOwn(card, menuFollow.Yaw + layout.SurfaceDegrees * 0.5f + 17, -2, 1.5f, menuFollow.Pos, false);
		if (connection.Shown) PlaceOwn(connection, menuFollow.Yaw, 0, 1.5f, menuFollow.Pos, false);
		var input = State.TextInput;
		if (input.Active && State.Connected) keyboard.Open(input);
		else if (keyboard.Shown) { router.Forget(keyboard); keyboard.Show(false); }
		if (keyboard.Shown) PlaceOwn(keyboard, front, -36, 0.62f, eye, walls);
		bool aiming = InDungeon && State.Targeting.Active && !layout.HasWindow;
		if (!aiming && prompt.Shown) router.Forget(prompt);
		prompt.Set(aiming, State.Targeting.Prompt, State.Targeting.MaxRange, Settings.Controls.LeftHanded);
		if (aiming) PlaceOwn(prompt, glanceFollow.Yaw, Diorama ? 5 : PromptPitch, Diorama ? 1.2f : PromptDistance, glanceFollow.Pos, walls);
		if (!InDungeon && !connection.Shown && State.Connected && layout.Panels.Count > 0) {
			var p = layout.Panels[0];
			bar.Show(!settingsPanel.Shown && transition.Lobby && !keyboard.Shown);
			bar.SetScale(0.0018f, 0);
			float down = p.Px.H * 0.5f * p.Mpp + 0.13f;
			var pose = PanelLayout.PoseOf(p, menuFollow.Yaw, menuFollow.Pos, p.Distance);
			Vector3 at = pose.ToParent(new Vector3(0, -down, -0.05f));
			bar.Place(UiPose.Facing(at, menuFollow.Pos));
		} else if (!InDungeon) bar.Show(false);
	}

	/// Over the view of the floor and whoever is aimed at, under the boss's health.
	public const float PromptPitch = 12.5f, PromptDistance = 0.95f;

	void PlaceOwn(WidgetPanel p, float yaw, float pitch, float distance, Vector3 eye, bool walls) {
		var pose = new UiPose(eye + UiPose.Dir(yaw, pitch) * distance, UiPose.Look(yaw, pitch));
		p.Over = true;
		if (walls) {
			// these are close already; only their distance is shortened, the size follows
			float share = Mathf.Max(0.55f, RoomAt(pose, p.Width * p.Sheet.Mpp * 0.5f, eye));
			if (share < 1) pose = new UiPose(eye + UiPose.Dir(yaw, pitch) * distance * share, pose.Rot);
		}
		p.Place(pose);
	}

	/// Share of its distance a panel can keep before the walls around the hero.
	float Room(SurfacePanel s, LazyFollow f, float distance) {
		var pose = PanelLayout.PoseOf(s.Place, f.Yaw, f.Pos, distance);
		var px = s.Place.Px;
		var full = new PixelSheet { Sheet = new SheetGeometry(s.Place.Radius), Ref = s.Place.Ref, Mpp = s.Place.Mpp };
		float y = px.Y + px.H * 0.5f;
		return Mathf.Max(MinShare, WallProbe.Share(State.Level, ToWorld(f.Pos), ToWorld(pose.ToParent(full.PixelPoint(px.X + px.W * 0.5f, y))),
			ToWorld(pose.ToParent(full.PixelPoint(px.X, y))), ToWorld(pose.ToParent(full.PixelPoint(px.Right, y))), world.CellSize, WallMargin));
	}
	float RoomAt(in UiPose pose, float half, Vector3 eye) =>
		WallProbe.Share(State.Level, ToWorld(eye), ToWorld(pose.Pos), ToWorld(pose.ToParent(new Vector3(-half, 0, 0))), ToWorld(pose.ToParent(new Vector3(half, 0, 0))), world.CellSize, WallMargin);
	Vector3 ToWorld(Vector3 rigPoint) => world.Root.InverseTransformPoint(rig.Root.TransformPoint(rigPoint));

	/// Quickly away from a wall, slowly back, and still when the difference does not matter.
	static float Ease(float now, float to, float dt) {
		if (to < now) return Mathf.Max(to, now - dt * 6);
		return to - now < 0.02f && to < 1 ? now : Mathf.Min(to, now + dt * 1.2f);
	}

	// ---------------------------------------------------------------- the wrist

	float wristHeight;
	Vector3 wristMiddle;

	void PlaceWrist(float dt) {
		var hand = Settings.Controls.LeftHanded ? rig.Right : rig.Left;
		int worn = Settings.Controls.LeftHanded ? 1 : 0;
		wristShown = InDungeon && hand.Tracked;
		wristHeight = 0.09f;
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (!s.Used || s.Place.Anchor != UiAnchor.Wrist) { if (s.ExcludedHand >= 0) s.ExcludedHand = -1; continue; }
			s.Shown = s.Draw.Visible = wristShown;
			s.ExcludedHand = worn;
			if (s.Place.Kind == RegionKind.Status) wristHeight = s.Place.Px.H * s.Place.Mpp;
		}
		if (InDungeon) bar.Show(wristShown && !settingsPanel.Shown && !card.Shown && !WheelOpen);
		bar.ExcludedHand = InDungeon ? worn : -1;
		if (!wristShown) return;

		Vector3 eye = rig.Root.InverseTransformPoint(rig.Camera.transform.position);
		// the anchor moves with the rig, which may have stepped or turned since the hand was read
		Vector3 at = rig.Root.InverseTransformPoint(rig.IsXR ? rig.Anchor(worn == 1 ? Hand.Right : Hand.Left).position : hand.Position);
		// above the back of the hand and a little outwards, so that neither the hand nor what it holds covers it
		float outward = worn == 0 ? -0.05f : 0.05f;
		Vector3 to = at - eye;
		float yaw = UiPose.YawOf(to);
		at += UiPose.Dir(yaw + 90, 0) * outward + new Vector3(0, 0.085f, 0);
		wristPose = UiPose.Facing(at, eye);
		wristMiddle = wristPose.Pos;
		// quieter while one looks elsewhere
		Vector3 look = Quaternion.Inverse(rig.Root.rotation) * rig.Camera.transform.forward;
		float want = Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(28, 45, Vector3.Angle(look, at - eye)));
		if (WheelOpen) want = 0; // it opens around the same hand
		for (int i = 0; i < surface.Count; i++) {
			var s = surface[i];
			if (!s.Used || s.Place.Anchor != UiAnchor.Wrist) continue;
			s.SetPose(wristPose, 1);
			var b = s.Bounds;
			if (s.Place.Kind == RegionKind.Status) wristMiddle = s.PointAt(new Vector2(b.X + b.W * 0.5f, b.Y + b.H * 0.5f));
			s.Draw.Over = true;
			s.Draw.Fade = Mathf.MoveTowards(s.Draw.Fade, want, dt * 5);
		}
		bar.SetScale(0.00042f, 0);
		bar.Place(new UiPose(wristPose.ToParent(new Vector3(0, -0.026f, 0)), wristPose.Rot));
	}

	// ---------------------------------------------------------------- hands

	UiHandInput Read(HandState h) {
		var i = new UiHandInput { Tracked = h.Tracked };
		if (!h.Tracked) return i;
		var r = rig.Root;
		var inverse = Quaternion.Inverse(r.rotation);
		i.Pos = r.InverseTransformPoint(h.Position);
		i.Rot = inverse * h.Rotation;
		i.RayPos = r.InverseTransformPoint(h.AimPosition);
		i.RayDir = (inverse * h.AimRotation * Vector3.forward).normalized;
		// without tracked controllers there is no finger to touch with
		i.Tip = rig.IsXR ? i.RayPos + i.RayDir * 0.03f : i.RayPos + new Vector3(0, 100, 0);
		i.Trigger = h.Trigger.Held;
		i.Grip = h.Grip.Held;
		i.Stick = h.Stick;
		return i;
	}

	void Point(float dt) {
		touchable.Clear();
		bool frozen = WheelOpen;
		if (connection.Shown) touchable.Add(connection);
		else if (!frozen) {
			if (settingsPanel.Shown) touchable.Add(settingsPanel);
			if (card.Shown) touchable.Add(card);
			if (keyboard.Shown) touchable.Add(keyboard);
			if (prompt.Shown) touchable.Add(prompt);
			if (bar.Shown) touchable.Add(bar);
			for (int i = 0; i < surface.Count; i++) {
				var s = surface[i];
				if (!s.Used) continue;
				s.RayElsewhere = raysElsewhere;
				touchable.Add(s);
			}
		} else router.CancelAll();
		var left = Read(rig.Left);
		var right = Read(rig.Right);
		router.Update(left, right, touchable, dt);
		CardGivesWay(Settings.Controls.LeftHanded ? right : left);
		for (int h = 0; h < 2; h++) marks[h].Tick(router.Hands[h], head, h == 0 ? left.RayPos : right.RayPos, rig.IsXR && !raysElsewhere && sharedWheel == null); // InteractionSystem draws the beams itself
	}

	void Wheel() {
		if (!wheelReady) { wheelReady = true; sharedWheel = Ctx.Get<QuickWheel>(); if (sharedWheel != null) HandlesWheel = false; }
		if (!HandlesWheel) { if (ownWheel.Open) ownWheel.Close(); return; }
		bool leftOff = !Settings.Controls.LeftHanded;
		var off = leftOff ? rig.Left : rig.Right;
		var weapon = leftOff ? rig.Right : rig.Left;
		var hand = Controller(off);
		if (!ownWheel.Open) {
			// on the tabletop both grips together move the model
			if (off.Grip.Down && InDungeon && !Modal && State.Player.Valid && !(Diorama && weapon.Grip.Held)) {
				ownWheel.Show(hand, head, State.Player.QuickSlots.Count);
				Haptic(leftOff ? 0 : 1, 0.25f, 0.02f);
			}
			return;
		}
		if (!InDungeon || Diorama && weapon.Grip.Held) { ownWheel.Close(); return; }
		if (ownWheel.Aim(hand)) Haptic(leftOff ? 0 : 1, 0.2f, 0.01f);
		int chosen = ownWheel.Selected, slots = State.Player.QuickSlots.Count;
		if (off.Trigger.Down && chosen >= 0 && chosen < slots) {
			ownWheel.Close();
			Ctx.Client.QuickSlot(chosen, true);
		} else if (!off.Grip.Held) {
			ownWheel.Close();
			if (chosen < 0) return;
			if (chosen < slots) Ctx.Client.QuickSlot(chosen, false);
			else Run(QuickWheel.Outer[chosen - slots].Action);
		}
	}

	void Run(string action) {
		if (action == QuickWheel.OpenSettings) OpenSettings();
		else if (action == QuickWheel.Recentre) Recentre();
		else if (action == QuickWheel.OpenControls) OpenControls();
		else if (action == QuickWheel.OnSelf) OnSelf();
		else if (!string.IsNullOrEmpty(action)) Ctx.Client.TapAction(action);
	}

	HandInput Controller(HandState h) {
		var i = Read(h);
		return new HandInput {
			Tracked = i.Tracked, Position = i.Pos, Rotation = i.Rot, AimOrigin = i.RayPos, AimDirection = i.RayDir, Stick = i.Stick,
			Trigger = h.TriggerValue, Grip = h.GripValue
		};
	}

	// ---------------------------------------------------------------- for the controls

	public bool WheelOpen => ownWheel != null && ownWheel.Open || sharedWheel != null && sharedWheel.Open;
	/// The game's menu for a cell, which closes when the pointer leaves it.
	bool MenuOpen => InDungeon && layout.HasMenu;
	public bool Modal => !InDungeon || layout.HasWindow || MenuOpen || settingsPanel.Shown || card.Shown || keyboard.Shown || connection.Shown;
	public bool Blocks(Hand hand) => rig == null || Modal || WheelOpen || router.Hands[(int)hand].Over != null;
	public bool UsesStick(Hand hand) => router.UsesStick((int)hand);
	public float BeamLength(Hand hand) {
		var s = router.Hands[(int)hand];
		return s.Over == null ? -1 : s.Distance;
	}

	public bool Back() {
		if (settingsPanel == null) return false;
		if (settingsPanel.Shown) { router.Forget(settingsPanel); settingsPanel.Show(false); }
		else if (card.Shown) CloseControls();
		else if (keyboard.Shown) keyboard.Model.Press(new KeyDef { Action = KeyAction.Cancel }); // the text stays in its field
		else if (MenuOpen) pointer.LeaveFence();
		else return false;
		return true;
	}

	public bool ClickOutside() {
		if (settingsPanel == null) return false;
		if (connection.Shown) return true;
		return keyboard.Shown && !settingsPanel.Shown && !card.Shown || Back();
	}

	public void OpenControls() {
		if (card.Shown) return;
		if (settingsPanel.Shown) { router.Forget(settingsPanel); settingsPanel.Show(false); }
		if (InDungeon) windowFollow.Clear();
		card.Show(true);
	}

	bool stickRested;
	/// In the dungeon the card stands where the player wants to go and holds back his steps: pushing the walking stick puts
	/// it away. A stick that was already pushed when it opened does not count.
	void CardGivesWay(in UiHandInput walking) {
		if (!card.Shown || !InDungeon) { stickRested = false; return; }
		float push = walking.Stick.magnitude;
		if (push < 0.3f) stickRested = true;
		else if (push > 0.6f && stickRested) CloseControls();
	}

	void CloseControls() {
		router.Forget(card);
		card.Show(false);
		Settings.ControlsRead = true;
	}

	void OnSelf() {
		if (SelfPressed != null) SelfPressed();
		else if (InDungeon && !Modal && State.Player.Valid) Ctx.Client.HandleCell(State.Player.Cell);
	}

	public void OpenSettings() {
		if (settingsPanel.Shown) return;
		if (card.Shown) CloseControls();
		if (InDungeon) windowFollow.Clear();
		settingsPanel.Show(true);
	}

	public void Recentre() {
		hudFollow.Clear(); glanceFollow.Clear(); windowFollow.Clear(); menuFollow.Clear();
	}

	/// For controls that send the ray's pointer events themselves; see IVrUi.
	public bool Pick(Ray ray, out AppUiHit hit) {
		hit = default;
		raysElsewhere = true;
		if (rig == null || root == null) return false;
		var r = rig.Root;
		Vector3 o = r.InverseTransformPoint(ray.origin), d = (Quaternion.Inverse(r.rotation) * ray.direction).normalized;
		UiPanel best = null;
		float distance = float.MaxValue;
		Vector2 px = default;
		int hand = (ray.origin - rig.Left.AimPosition).sqrMagnitude < (ray.origin - rig.Right.AimPosition).sqrMagnitude ? 0 : 1;
		if (WheelOpen) return false;
		var held = router.Hands[hand];
		bool finger = held.Over is SurfacePanel && (held.Poking || held.Distance == 0);
		for (int i = 0; i < touchable.Count; i++) {
			var p = touchable[i];
			if (!p.Accepts(hand) || !p.Project(o, d, out var at, out float t) || t >= distance) continue;
			if (!p.Bounds.Contains(at.x, at.y) || !p.Solid(at.x, at.y)) continue;
			best = p; distance = t; px = at;
		}
		if (best == null && !finger) return false;
		if (finger || !(best is SurfacePanel)) px = new Vector2(-1000, -1000);
		if (best == null) distance = 0.05f;
		hit = new AppUiHit { Pixel = px, Distance = distance, Point = r.TransformPoint(o + d * distance) };
		return true;
	}

	public override void Dispose() {
		if (rig == null) return;
		SaveSettings();
		foreach (var s in surface) s.Draw.Dispose();
		keyboard.Dispose(); settingsPanel.Dispose(); card.Dispose(); connection.Dispose(); prompt.Dispose(); bar.Dispose();
		feedback.Dispose(); wheelView.Dispose(); shade.Dispose(); lobby.Dispose();
		foreach (var m in marks) m.Dispose();
	}
}
}
