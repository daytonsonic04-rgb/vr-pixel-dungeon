// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;
using T = SPDVR.Net.Terrain;

namespace SPDVR.Tests.Interaction {

/// Levels drawn as text. # wall, . floor, + closed door, ' open door, L locked door, A alchemy pot, S statue, ^ trap,
/// ~ chasm, > stairs down, ? a cell not seen yet (a wall underneath), h heap, e enemy, n neutral, @ hero.
public static class Maps {
	public static InteractionWorld Make(params string[] rows) {
		var w = new InteractionWorld { Width = rows[0].Length, Height = rows.Length, InGame = true, Ready = true, HeroId = 1, HeroHp = 20, Tick = 100, LevelSerial = 1 };
		w.Terrain = new byte[w.Width * w.Height]; w.Flags = new CellFlags[w.Terrain.Length];
		int id = 10;
		for (int y = 0; y < w.Height; y++)
			for (int x = 0; x < w.Width; x++) {
				int c = x + y * w.Width;
				char k = rows[y][x];
				Set(w, c, k == '#' || k == '?' ? T.WALL : k == '+' ? T.DOOR : k == '\'' ? T.OPEN_DOOR : k == 'L' ? T.LOCKED_DOOR : k == 'A' ? T.ALCHEMY
					: k == 'S' ? T.STATUE : k == '^' ? T.TRAP : k == '~' ? T.CHASM : k == '>' ? T.EXIT : T.EMPTY);
				if (k == '?') w.Flags[c] = CellFlags.None;
				if (k == 'h') w.Heaps.Add(new PickHeap { Cell = c });
				if (k == 'e') Add(w, id++, c, CharKind.Enemy);
				if (k == 'n') Add(w, id++, c, CharKind.Neutral);
				if (k == '@') { w.HeroCell = c; w.HeroPosition = w.Centre(c); }
			}
		return w;
	}
	public static void Set(InteractionWorld w, int c, byte t) {
		w.Terrain[c] = t;
		bool solid = t == T.WALL || t == T.LOCKED_DOOR || t == T.ALCHEMY || t == T.STATUE;
		w.Flags[c] = CellFlags.Visited | (solid || t == T.CHASM || t == T.TRAP ? 0 : CellFlags.Passable)
			| (t == T.WALL || t == T.DOOR || t == T.LOCKED_DOOR ? CellFlags.LosBlocking : 0) | (t == T.CHASM ? CellFlags.Pit : 0);
	}
	public static void Add(InteractionWorld w, int id, int cell, CharKind kind) =>
		w.Chars.Add(new PickChar { Id = id, Cell = cell, Kind = kind, Foot = w.Centre(cell), Width = 0.75f, Height = 0.95f });
	public static int Cell(InteractionWorld w, int x, int y) => x + y * w.Width;
}

/// Hands and head moved by a script. 72 frames per second, with the tremor and tracking noise of a real hand.
public sealed class Player : IInputSource {
	public const float Dt = 1f / 72;
	public readonly InputFrame F = new InputFrame();
	readonly System.Random random = new System.Random(5);
	public float Noise = 0.0008f; // metres
	public Vector3 Head = new Vector3(0, 1.65f, 0), RightHand = new Vector3(0.2f, 1.25f, 0.35f), LeftHand = new Vector3(-0.2f, 1.2f, 0.35f);
	public float HeadYaw, HeadPitch;
	/// No controller is tracked, as while the headset's own menu is open.
	public bool Blind;
	/// The right controller alone is lost or asleep.
	public bool RightLost;
	/// Weapon rotation, and where both rays point, as pitch down and yaw in tracking space.
	public Quaternion Grip = Quaternion.identity;
	public Vector3 AimRight = new Vector3(0, -0.6f, 0.8f), AimLeft = new Vector3(0, 0, 1);
	public readonly List<(Hand hand, float strength, float seconds)> Pulses = new List<(Hand, float, float)>();

	public Player() { F.Time = 10; F.DeltaTime = Dt; }
	float N() => (float)(random.NextDouble() * 2 - 1) * Noise;
	Vector3 Jitter(Vector3 v) => v + new Vector3(N(), N(), N());
	public void Read(InputFrame f) { Next(); }
	public void Vibrate(Hand hand, float strength, float seconds) => Pulses.Add((hand, strength, seconds));

	/// The next frame. Buttons in F keep their values.
	public InputFrame Next() {
		F.Time += Dt;
		F.HeadPosition = Jitter(Head);
		F.HeadRotation = Geo.Euler(HeadPitch, HeadYaw);
		F.Left.Tracked = !Blind; F.Right.Tracked = !Blind && !RightLost;
		F.Right.Position = Jitter(RightHand); F.Left.Position = Jitter(LeftHand);
		F.Right.Rotation = F.Left.Rotation = Grip;
		F.Right.AimOrigin = F.Right.Position; F.Left.AimOrigin = F.Left.Position;
		F.Right.AimDirection = AimRight.normalized; F.Left.AimDirection = AimLeft.normalized;
		return F;
	}

	/// A movement of the arm from one point to another as people make it: the speed rises and falls smoothly
	/// (minimum jerk); its peak is 1.875 times the mean.
	public static float Ease(float t) => t * t * t * (10 + t * (6 * t - 15));
}

/// Stands in for the original game behind the bridge. It answers late, as the real one does: input takes two ticks to
/// arrive and its effects two more to be seen.
public sealed class FakeGame : IGameInput {
	public struct Call { public float Time; public string Kind, Name; public int A, B; public bool OwnReady, SeenReady, Window, Targeting; public int SeenHero; }
	public readonly List<Call> Calls = new List<Call>();
	public readonly InteractionWorld Seen;
	public float Now;

	// the game's own state
	public int Hero;
	public float BusyUntil = -1;
	public bool Window, Targeting, Examining, Resting;
	/// The window that is open is the menu or the settings.
	public bool Menu;
	public readonly List<int> Route = new List<int>();
	public float StepTime = 0.1f, AttackTime = 0.35f;
	public Action<Call> OnCall;
	Vector3 heroAt;
	readonly Queue<(float due, Action act)> inbox = new Queue<(float, Action)>();
	readonly Queue<(float due, Action act)> outbox = new Queue<(float, Action)>();
	const float Lag = 2f / 60;

	public FakeGame(InteractionWorld w) { Seen = w; Hero = w.HeroCell; heroAt = w.HeroPosition; }
	public bool OwnReady => BusyUntil < 0;

	void Note(string kind, int a = 0, int b = 0, string name = "") {
		var c = new Call { Time = Now, Kind = kind, A = a, B = b, Name = name, OwnReady = OwnReady, SeenReady = Seen.Ready, Window = Seen.WindowOpen, Targeting = Seen.Targeting, SeenHero = Seen.HeroCell };
		Calls.Add(c);
		OnCall?.Invoke(c);
	}
	void Later(Action a) => inbox.Enqueue((Now + Lag, a));

	public void HandleCell(int cell, int button = 0) { Note("cell", cell, button); Later(() => DoCell(cell, button)); }
	public void Step(int dx, int dy) { Note("step", dx, dy); Later(() => { if (OwnReady && (!Window || Menu)) Go(Hero + dx + dy * Seen.Width); }); }
	/// Held keys: the original opens the inventory when its key is let go, or the quick bag after half a second.
	public void GameAction(string name, bool pressed) {
		if (pressed) { Note("action", 0, 1, name); Held.Add(name); } else { Note("release", 0, 0, name); Held.Remove(name); }
		Later(() => {
			if (name != "inventory") { if (pressed) DoAction(name); return; }
			if (pressed) { if (Window) Window = false; else if (OwnReady) bagDown = Now; }
			else if (bagDown >= 0) { bagDown = -1; Window = true; }
		});
	}
	public readonly List<string> Held = new List<string>();
	public bool QuickBag;
	float bagDown = -1;
	public void TapAction(string name) { Note("action", 0, 0, name); Later(() => DoAction(name)); }
	public void QuickSlot(int slot, bool longPress = false) { Note("slot", slot, longPress ? 1 : 0); Later(() => { if (!OwnReady || Window) return; if (longPress) Window = true; else if (Targeting && !Examining && slot == lastSlot) { Targeting = false; AutoAimed++; BusyUntil = Now + 0.4f; } else if (Targeting) Targeting = Examining = false; else { Targeting = true; lastSlot = slot; } }); }
	public void PickUp() { Note("pickup"); Later(() => { if (OwnReady && !Window) { Seen.Heaps.RemoveAll(h => h.Cell == Hero); BusyUntil = Now + 0.2f; } }); }
	public void Pointer(PointerPhase phase, float x, float y, int pointer = 0, int button = 0) => Note("pointer", (int)phase, button);
	public void Scroll(float x, float y, float amount) => Note("scroll");
	public void Text(TextKind kind, string text = "") { }
	public void Lifecycle(LifecycleOp op) { }
	public void UiSize(int w, int h, float density) { }
	public void DebugCommand(string command) { }

	void Stop() { Route.Clear(); Targeting = Examining = Resting = false; }
	/// Uses of a slot while it is being aimed: the original then takes the last target. While anything else waits for a cell
	/// it only ends that and uses nothing (QuickSlotButton.onClick: !GameScene.cancel()).
	public int AutoAimed;
	int lastSlot = -1;
	/// As the original: a click while he is busy, wherever it is, stops him.
	void DoCell(int cell, int button) {
		if (cell < 0) return; // so does the bridge
		if (!OwnReady || Window) { Stop(); return; }
		if (button == 1) { Window = true; return; }
		if (Targeting) { Targeting = false; if (Examining) { Examining = false; Window = true; } else BusyUntil = Now + 0.4f; return; }
		if (Seen.CharAt(cell) >= 0 && Seen.Adjacent(cell, Hero)) { BusyUntil = Now + AttackTime; return; }
		if (!Seen.Passable(cell)) return;
		// walks straight; enough for the timing
		int c = Hero;
		for (int i = 0; i < 60 && c != cell; i++) {
			int n = c + Math.Sign(cell % Seen.Width - c % Seen.Width) + Math.Sign(cell / Seen.Width - c / Seen.Width) * Seen.Width;
			if (!Seen.Passable(n) || Seen.CharAt(n) >= 0) break;
			Route.Add(c = n);
		}
		if (Route.Count > 0) NextStep();
	}
	void Go(int cell) {
		if (Targeting) { Targeting = Examining = false; return; }
		if (Seen.CharAt(cell) >= 0) { BusyUntil = Now + AttackTime; return; }
		if (!Seen.Passable(cell)) return;
		Route.Add(cell); NextStep();
	}
	void NextStep() { Hero = Route[0]; Route.RemoveAt(0); BusyUntil = Now + StepTime; }
	void DoAction(string name) {
		if (Window) { if (name == "back" || name == "wait" || name == "inventory") Window = false; return; }
		if (name == "back") { if (Targeting || Route.Count > 0 || Resting) Stop(); else Window = true; return; } // no way, no rest: the menu
		if (!OwnReady) return;
		switch (name) {
			case "wait": BusyUntil = Now + 0.02f; break;
			case "rest": Resting = true; BusyUntil = Now + 5; break;
			case "examine": if (Examining) { Examining = Targeting = false; BusyUntil = Now + 0.5f; } else Examining = Targeting = true; break;
			case "inventory": case "inventory_selector": case "journal": case "hero_info": case "quickslot_selector": Window = true; break;
			default: BusyUntil = Now + 0.1f; break;
		}
	}

	/// One client frame.
	public void Advance(float now) {
		Now = now;
		while (inbox.Count > 0 && inbox.Peek().due <= now) inbox.Dequeue().act();
		if (bagDown >= 0 && now - bagDown >= 0.5f) { bagDown = -1; Window = QuickBag = true; }
		// an interrupted rest ends at once
		if (!OwnReady && (now >= BusyUntil || !Resting && BusyUntil - now > 1)) {
			Resting = false;
			if (Route.Count > 0) NextStep(); else BusyUntil = -1;
		}
		Vector3 target = Seen.Centre(Hero);
		heroAt = Vector3.MoveTowards(heroAt, target, 1.4142f / StepTime * Player.Dt);
		bool ready = OwnReady, window = Window, menu = Window && Menu, aiming = Targeting, resting = Resting;
		int hero = Hero;
		Vector3 at = heroAt;
		outbox.Enqueue((now + Lag, () => {
			Seen.Ready = ready; Seen.WindowOpen = Seen.GameWindow = window; Seen.MayWalk = menu; Seen.Targeting = aiming; Seen.Resting = resting;
			at.y = Mathf.Max(0, Seen.FloorAt(hero)); // as InteractionSystem.Refresh does
			Seen.HeroCell = hero; Seen.HeroPosition = at; Seen.Tick++;
		}));
		while (outbox.Count > 0 && outbox.Peek().due <= now) outbox.Dequeue().act();
	}

	public int Count(Predicate<Call> p) => Calls.FindAll(p).Count;
	/// Calls that make the hero do something or open something for him.
	public bool Acts(Call c) => c.Kind == "step" || c.Kind == "pickup" || c.Kind == "slot" || c.Kind == "cell" && c.A != Seen.InertCell()
		|| c.Kind == "action" && c.Name != "back" && c.Name != "cycle" && c.Name != "hero_info" && c.Name != "journal";
}

/// Panels that are where the test says.
public sealed class FakeUi : IUiControls {
	public bool BlocksRight, BlocksLeft, Stick, OwnPanel;
	public int Settings, Recentred, Cards;
	/// By default a hand is only blocked because it is on a panel.
	public bool ModalOnly;
	public bool Blocks(Hand hand) => hand == Hand.Right ? BlocksRight : BlocksLeft;
	public bool OnPanel(Hand hand) => !ModalOnly && Blocks(hand);
	public bool UsesStick(Hand hand) => Stick;
	public float Turned;
	public void TurnInMenu(float degrees) { Turned += degrees; }
	public bool ClickOutside() => Back();
	public void OpenControls() { Cards++; OwnPanel = true; }
	public bool Back() { bool b = OwnPanel; OwnPanel = false; return b; }
	public void OpenSettings() { Settings++; OwnPanel = true; }
	public void Recentre() { Recentred++; }
}

/// Player, controls and game wired together.
public sealed class Session {
	public readonly Player P = new Player();
	public readonly FakeUi Ui = new FakeUi();
	public readonly InteractionSettings Settings = new InteractionSettings();
	public readonly FakeGame Game;
	public readonly InteractionController C;
	public InteractionWorld W => Game.Seen;

	public Session(params string[] rows) {
		Game = new FakeGame(Maps.Make(rows));
		C = new InteractionController(Game, P, Settings);
		Run(0.5f);
		Game.Calls.Clear();
	}
	public void Frame() { P.Next(); Game.Advance(P.F.Time); C.Tick(P.F, W, Ui); }
	public void Run(float seconds, Action<float> each = null) {
		int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Player.Dt));
		for (int i = 0; i < n; i++) { each?.Invoke((i + 1f) / n); Frame(); }
	}
	/// Points the right ray at a point of the level, in cells.
	public void AimAt(Vector3 local) => P.AimRight = C.Rig.Pose.WorldToTracking(C.Rig.Pose.RootToWorld(local)) - P.RightHand;
	public void AimAtCell(int x, int y, float height = 0) { AimAt(W.Centre(Maps.Cell(W, x, y)) + new Vector3(0, height, 0)); }
	public void PullTrigger(float seconds = 0.12f) { P.F.Right.Trigger = 1; Run(seconds); P.F.Right.Trigger = 0; Run(0.05f); }
	/// Moves the right hand along a path with the speed profile of an arm. Returns to the start slowly.
	public void Move(Vector3 from, Vector3 to, float seconds, bool back = true) {
		Vector3 rest = P.RightHand;
		Run(0.35f, t => P.RightHand = Vector3.Lerp(rest, from, Player.Ease(t)));
		Run(0.1f);
		Run(seconds, t => P.RightHand = Vector3.Lerp(from, to, Player.Ease(t)));
		Run(0.15f);
		if (back) Run(0.6f, t => P.RightHand = Vector3.Lerp(to, rest, Player.Ease(t)));
	}
	public string Log() {
		var s = new System.Text.StringBuilder();
		foreach (var c in Game.Calls) s.Append($"{c.Time:0.00} {c.Kind} {c.Name} {c.A} {c.B}; ");
		return s.ToString();
	}
}
}
