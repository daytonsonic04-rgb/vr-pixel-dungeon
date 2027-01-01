// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SPDVR.Rig.Interaction {

/// The control scheme of DESIGN.md inside the client: feeds hands, game state and UI to the InteractionController and
/// puts rig and world root where the ViewRig wants them.
///
/// Offers InteractionSettings and QuickWheel through the GameContext, for the UI to edit and to draw.
public sealed class InteractionSystem : GameSystem, IInputSource {
	/// After the UI, which decides first whether a trigger was meant for a panel. One press never does two things.
	public override int Order => 410;
	public override bool WaitsForFloor => true;

	readonly InteractionSettings settings = new InteractionSettings();
	readonly InputFrame frame = new InputFrame();
	readonly InteractionWorld world = new InteractionWorld();
	InteractionController controls;
	InteractionVisuals visuals;
	IRig rig;
	IWorldSpace space;
	UI.IVrUi vrUi;
	IUiControls ui;
	IGameHints hints;
	World.ITerrain terrain;
	Actors.IActors actors;
	ViewMode wanted;
	bool applying, gotView;
	float clock, frameTime; // seconds, unscaled
	int origin, originSettles;

	public InteractionController Controls => controls;

	public override void Init() {
		controls = new InteractionController(Ctx.Client, this, settings);
		Ctx.Provide(settings);
		Ctx.Provide(controls.Wheel);
		Ctx.Provide(controls);
		Ctx.Provide<IGameHints>(new ProtocolHints(State));
		State.EventRaised.Add(e => controls.Haptics.OnGameEvent(e.Name, e.A, e.B, State.Player.Ht));
	}

	public override void Start() {
		rig = Ctx.Get<IRig>();
		space = Ctx.Get<IWorldSpace>();
		vrUi = Ctx.Get<UI.IVrUi>();
		hints = Ctx.Get<IGameHints>();
		actors = Ctx.Get<Actors.IActors>();
		terrain = Ctx.Get<World.ITerrain>();
		if (terrain != null) world.Floor = terrain.StandHeight;
		if (space is World.WorldSpace own) own.Driven = true;
		if (vrUi != null) {
			vrUi.SelfPressed = controls.AskSelf;
			vrUi.CellPressed = controls.AskCell;
			vrUi.RecentrePressed = RecentreView;
			// normally the UI has taken over our object by now; if not, copy its values
			if (vrUi.Settings != null && vrUi.Settings.Controls != settings) vrUi.Settings.Adopt(settings);
			ui = new PanelControls(vrUi);
		} else ui = new PickerControls(Ctx.Get<IUiPicker>(), Ctx.Client, rig, settings);
		origin = QuestDisplay.OriginMoves;
		wanted = space.Mode;
		// the settings board, a screenshot script and the stick can all change the mode
		space.ModeChanged.Add(() => { if (!applying) wanted = space.Mode; });
		visuals = new InteractionVisuals(rig, space, Ctx.Scene);
	}

	public override void Dispose() { visuals?.Dispose(); }

	public void Vibrate(Hand hand, float strength, float seconds) => rig?.Haptic(hand, strength, seconds);

	// ---- input

	/// Fills the frame from the rig, in its own space.
	public void Read(InputFrame f) {
		f.Clear();
		f.Time = clock;
		f.DeltaTime = Mathf.Min(frameTime, 0.1f);
		Transform root = rig.Root, head = rig.Camera.transform;
		f.HeadPosition = root.InverseTransformPoint(head.position);
		f.HeadRotation = Quaternion.Inverse(root.rotation) * head.rotation;
		Read(ref f.Left, rig.Left, root);
		Read(ref f.Right, rig.Right, root);
		if (rig is PlayerRig own) { f.Left.Stick = own.Tilt(Hand.Left); f.Right.Stick = own.Tilt(Hand.Right); }
		f.Menu = rig.Left.Menu.Held;
		if (rig.IsXR) return;

		// the desktop's hands are fixed to the head: looking around with the mouse is not a sword stroke
		f.Left.Position = f.HeadPosition + new Vector3(-0.25f, -0.3f, 0.45f);
		f.Right.Position = f.HeadPosition + new Vector3(0.25f, -0.3f, 0.45f);
		f.Left.Rotation = f.Right.Rotation = Quaternion.identity;
		// the mouse aims for both hands
		f.Left.AimOrigin = f.Right.AimOrigin; f.Left.AimDirection = f.Right.AimDirection;
		if (settings.LeftHanded) { var swap = f.Left; f.Left = f.Right; f.Right = swap; } // the keys keep their meaning
		Keyboard keys = Keyboard.current;
		if (keys == null) return;
		if (State.TextInput.Active) { // someone is typing
			f.Left.Primary = f.Left.Secondary = f.Right.Primary = f.Left.StickClick = f.Right.StickClick = false;
			f.Left.Stick = f.Right.Stick = Vector2.zero;
			f.Left.Grip = f.Right.Grip = 0;
			return;
		}
		for (int i = 0; i < 6; i++) if (keys[Key.Digit1 + i].wasPressedThisFrame) f.ShortcutSlot = i;
		if (keys.jKey.wasPressedThisFrame) f.Shortcut = "journal";
		else if (keys.hKey.wasPressedThisFrame) f.Shortcut = "hero_info";
		else if (keys.tKey.wasPressedThisFrame) f.Shortcut = "tag_attack";
		else if (keys.cKey.wasPressedThisFrame) f.Shortcut = "tag_loot";
		else if (keys.rKey.wasPressedThisFrame) f.Shortcut = "tag_resume";
		else if (keys.bKey.wasPressedThisFrame) f.Shortcut = "tag_action";
		else if (keys.nKey.wasPressedThisFrame) f.Shortcut = "cycle";
		else if (keys.oKey.wasPressedThisFrame) f.Shortcut = QuickWheel.OpenSettings;
	}

	static void Read(ref HandInput h, HandState s, Transform root) {
		h.Tracked = s.Tracked;
		h.Position = root.InverseTransformPoint(s.Position);
		h.Rotation = Quaternion.Inverse(root.rotation) * s.Rotation;
		h.AimOrigin = root.InverseTransformPoint(s.AimPosition);
		h.AimDirection = root.InverseTransformDirection(s.AimRotation * Vector3.forward);
		h.Stick = s.Stick;
		h.Trigger = s.Trigger.Held ? 1 : 0; // the rig has debounced them already
		h.Grip = s.GripValue > 0 ? s.GripValue : s.Grip.Held ? 1 : 0; // examining asks for a firmer squeeze than the rig's own
		h.Primary = s.Primary.Held; h.Secondary = s.Secondary.Held; h.StickClick = s.StickClick.Held;
	}

	// ---- game state

	const string Disguise = "Chest"; // the class name the bridge sends for a hidden mimic

	void Refresh() {
		var s = State;
		var w = world;
		var p = s.Player;
		var level = s.Level;
		w.InGame = s.Connected && s.Scene.InGame && s.Scene.WorldVisible && level != null && p.Valid && level.Valid(p.Cell);
		w.GameWindow = false;
		for (int i = 0; i < s.Regions.Count; i++) if (s.Regions[i].Kind == RegionKind.Window) { w.GameWindow = true; break; }
		w.Dark = w.InGame && vrUi != null && vrUi.Dark;
		w.WindowOpen = w.GameWindow || w.Dark || vrUi != null && w.InGame && vrUi.Modal;
		w.MayWalk = w.WindowOpen && !w.Dark && vrUi != null && vrUi.MayWalk;
		w.Tick = s.Tick;
		w.Chars.Clear(); w.Heaps.Clear();
		w.WandAsks = s.WandAsks >= 0;
		w.Targeting = s.Targeting.Active; w.Prompt = s.Targeting.Prompt ?? ""; w.MaxRange = s.Targeting.MaxRange;
		w.Aim = hints != null ? hints.Aim : AimKind.Unknown;
		w.ChoosingItem = hints != null && hints.ChoosingItem;
		w.Attackable.Clear();
		w.AttackableKnown = hints != null && hints.Attackable(w.Attackable);
		if (!w.InGame) return;

		w.ClickedCell = Ctx.Client.ClickedCell; w.Clicks = Ctx.Client.Clicks;
		w.Ready = p.Ready; w.Resting = p.Resting; w.Alive = p.Hp > 0;
		w.LevelSerial = level.Serial; w.Width = level.Width; w.Height = level.Height;
		w.Terrain = level.Terrain; w.Flags = level.Flags;
		// the model's walls are cut low; at eye level they count in full, also while the view changes over
		w.WallHeight = controls.Rig.Mode == ViewMode.Diorama && !controls.Rig.Travelling ? World.TerrainMesher.CutHeight : Coords.WallHeight;
		w.Mining = level.ClassName == "MiningLevel";
		// its picture on the item sheet (ItemSpriteSheet.PICKAXE); names are translated
		w.PickaxeInHand = p.Weapon.Has && p.Weapon.Frame.X / 16 == 4 && p.Weapon.Frame.Y / 16 == 29;
		w.HeroCell = p.Cell; w.HeroHp = p.Hp; w.AttackTargetCell = p.AttackTargetCell;
		w.QuickSlotCount = p.QuickSlots.Count > 0 ? p.QuickSlots.Count : 6;
		w.HeroId = s.Hero != null ? s.Hero.Id : -1;
		w.HeroPosition = s.Hero != null ? InteractionWorld.FootOf(s.Hero.SmoothX, s.Hero.SmoothY + s.Hero.Lift, s.Hero.H) : w.Centre(p.Cell);
		// raised by a pedestal, but not lowered by water: eyes that sink and rise at every puddle make people ill
		w.HeroPosition.y = Mathf.Max(0, w.FloorAt(p.Cell));
		for (int i = 0; i < s.Chars.Count; i++) {
			var c = s.Chars[i];
			if (c.Has(CharFlags.Dying) || !level.Valid(c.Cell)) continue;
			// a mimic that still passes for a chest is a chest: nothing in how it is picked, marked or framed may differ
			if (c.ClassName == Disguise && c.Id != w.HeroId) { w.Heaps.Add(new PickHeap { Cell = c.Cell, Type = (byte)Actors.HeapType.Chest }); continue; }
			Vector3 foot;
			if (actors != null && actors.TryGetPlace(c.Id, out var place)) foot = place.Ground + new Vector3(0, place.Lift, 0);
			else {
				foot = InteractionWorld.FootOf(c.SmoothX, c.SmoothY + c.Lift, c.H);
				foot.y = c.Lift / 16f + (c.Has(CharFlags.Flying) ? 0.25f + Mathf.Max(0, w.FloorAt(c.Cell)) : w.FloorAt(c.Cell));
			}
			w.Chars.Add(new PickChar { Id = c.Id, Cell = c.Cell, Kind = c.Kind, Foot = foot, Width = c.W / 16f, Height = c.H / 16f, Spire = c.ClassName == "CrystalSpire" });
		}
		for (int i = 0; i < s.Heaps.Count; i++) w.Heaps.Add(new PickHeap { Cell = s.Heaps[i].Cell, Type = s.Heaps[i].Type });
	}

	// ---- every frame

	public override void Update(float dt) {
		clock += dt; frameTime = dt;
		Read(frame);
		Refresh();
		WatchOrigin();
		if (ui is PickerControls picker) picker.Update(world);
		SyncView();
		controls.Tick(frame, world, ui);
		Apply();
		Draw();
	}

	void RecentreView() { if (world.InGame) controls.Rig.Recentre(frame.HeadPosition, frame.HeadRotation, settings); }

	/// The headset moved the origin of the room (the Meta button was held): what is placed by it is placed anew, once the
	/// poses are in the new space. That may be reported several times for one press; doing it again does no harm.
	void WatchOrigin() {
		if (origin != QuestDisplay.OriginMoves) { origin = QuestDisplay.OriginMoves; originSettles = 2; return; }
		if (originSettles == 0 || --originSettles > 0) return;
		RecentreView();
		ui.Recentre();
	}

	/// The mode can be asked for from three sides; the ViewRig carries it out behind a short fade.
	void SyncView() {
		if (vrUi != null && !gotView) { gotView = true; wanted = vrUi.Settings.View; }
		if (vrUi != null) controls.Rig.ExtraHeight = vrUi.Settings.Height;
		if (world.InGame && controls.Rig.TargetMode != wanted)
			controls.Rig.ToggleMode(frame.Time, frame.HeadPosition, frame.HeadRotation, settings);
	}

	void Apply() {
		if (!world.InGame) {
			rig.Root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
			return;
		}
		var view = controls.Rig;
		if (view.TargetMode != wanted) { // the stick was clicked
			wanted = view.TargetMode;
			if (vrUi != null && vrUi.Settings.View != wanted) { vrUi.Settings.View = wanted; vrUi.Settings.Changed.Fire(); }
		}
		if (space.Mode != view.Mode && !view.Travelling) { applying = true; space.Mode = view.Mode; applying = false; }
		var p = view.Pose;
		rig.Root.SetPositionAndRotation(p.RigPosition, Quaternion.Euler(0, p.RigYaw, 0));
		space.Root.SetPositionAndRotation(p.RootPosition, Quaternion.Euler(0, p.RootYaw, 0));
		space.Root.localScale = Vector3.one * p.RootScale;
	}

	void Draw() {
		var v = controls.View;
		var pose = controls.Rig.Pose;
		visuals.Through = world.InGame && controls.Rig.Mode == ViewMode.FirstPerson && State.FadingNear();
		visuals.DrawMarks(v, world, controls.Rig.Mode == ViewMode.FirstPerson);
		Hand weapon = settings.LeftHanded ? Hand.Left : Hand.Right, other = settings.LeftHanded ? Hand.Right : Hand.Left;
		HandState hand = weapon == Hand.Left ? rig.Left : rig.Right, off = weapon == Hand.Left ? rig.Right : rig.Left;
		Beam(weapon, hand, v.RayVisible, rig.Root.TransformPoint(v.RayStart), rig.Root.TransformPoint(v.RayEnd),
			!v.Asking ? Mark.None : v.Examining ? Mark.Examine : Mark.Target);
		// the other hand's ray only shows on panels, where it works too
		Beam(other, off, false, Vector3.zero, Vector3.zero);
		visuals.DrawAim(v, world, pose, rig.Root.TransformPoint(weapon == Hand.Left ? frame.Left.Position : frame.Right.Position), pose.RootScale);
		visuals.DrawShade(world.InGame ? controls.Rig.Fade : 0, world.InGame ? controls.Rig.Vignette : 0);
	}

	void Beam(Hand h, HandState s, bool wantedOn, Vector3 from, Vector3 to, Mark tint = Mark.None) {
		float panel = vrUi != null ? vrUi.BeamLength(h) : (ui as PickerControls)?.Length(h) ?? -1;
		bool on = rig.IsXR && s.Tracked && (wantedOn || panel >= 0 && !controls.Wheel.Open);
		bool toPanel = on && (panel >= 0 || !wantedOn);
		if (toPanel) {
			from = rig.Root.TransformPoint(h == Hand.Left ? frame.Left.AimOrigin : frame.Right.AimOrigin);
			Vector3 d = rig.Root.TransformDirection(h == Hand.Left ? frame.Left.AimDirection : frame.Right.AimDirection);
			to = from + d * panel;
			tint = Mark.None;
		}
		visuals.DrawBeam(h, s, on, from, to, tint, toPanel);
	}

	// ---- UI

	sealed class PanelControls : IUiControls {
		readonly UI.IVrUi ui;
		public PanelControls(UI.IVrUi ui) { this.ui = ui; }
		public bool Blocks(Hand hand) => ui.Blocks(hand);
		public bool OnPanel(Hand hand) => ui.BeamLength(hand) >= 0;
		public bool UsesStick(Hand hand) => ui.UsesStick(hand);
		public void TurnInMenu(float degrees) => ui.TurnInMenu(degrees);
		public bool Back() => ui.Back();
		public bool ClickOutside() => ui.ClickOutside();
		public void OpenControls() => ui.OpenControls();
		public void OpenSettings() => ui.OpenSettings();
		public void Recentre() => ui.Recentre();
	}

	/// Works a UI that only knows where a ray meets it (a plain IUiPicker): one ray, press, drag, scroll.
	sealed class PickerControls : IUiControls {
		readonly IUiPicker picker;
		readonly IGameInput game;
		readonly IRig rig;
		readonly InteractionSettings settings;
		bool pressed, over;
		Vector2 last;
		float length = -1;

		public PickerControls(IUiPicker picker, IGameInput game, IRig rig, InteractionSettings settings) {
			this.picker = picker; this.game = game; this.rig = rig; this.settings = settings;
		}
		Hand Weapon => settings.LeftHanded && rig.IsXR ? Hand.Left : Hand.Right;
		public void Update(InteractionWorld w) {
			HandState hand = Weapon == Hand.Left ? rig.Left : rig.Right;
			UiHit hit = default;
			over = picker != null && hand.Tracked && picker.Pick(hand.Ray, out hit);
			length = over ? hit.Distance : -1;
			if (over) {
				bool moved = (hit.Pixel - last).sqrMagnitude > 0.5f;
				last = hit.Pixel;
				if (hand.Trigger.Down) { pressed = true; game.Pointer(PointerPhase.Down, last.x, last.y); }
				else if (moved && !hand.Trigger.Up) game.Pointer(pressed ? PointerPhase.Move : PointerPhase.Hover, last.x, last.y);
				if (Mathf.Abs(hand.Stick.y) > 0.4f) game.Scroll(last.x, last.y, -hand.Stick.y * 9 * Time.unscaledDeltaTime);
			}
			if (pressed && !hand.Trigger.Held) { pressed = false; game.Pointer(PointerPhase.Up, last.x, last.y); }
		}
		public float Length(Hand hand) => hand == Weapon ? length : -1;
		public bool Blocks(Hand hand) => hand == Weapon && (over || pressed);
		public bool UsesStick(Hand hand) => hand == Weapon && over;
		public void TurnInMenu(float degrees) { }
		public bool OnPanel(Hand hand) => Blocks(hand);
		public bool Back() => false;
		public bool ClickOutside() => false;
		public void OpenControls() { }
		public void OpenSettings() { }
		public void Recentre() { }
	}
}
}
