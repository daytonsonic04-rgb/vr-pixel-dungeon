// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// How the pointed-at cell is marked.
public enum Mark : byte { None, Move, Attack, Interact, Loot, Danger, Blocked, Target, Examine, Unknown, Mine }

/// What the controls need to know about, and ask of, the UI panels. Hands are named by side.
public interface IUiControls {
	/// The hand points at or touches a panel, or presses one: its trigger is not for the world.
	bool Blocks(Hand hand);
	/// The hand points at or touches a panel. Unlike Blocks it does not tell whether one is open elsewhere.
	bool OnPanel(Hand hand);
	/// The hand's stick scrolls a panel.
	bool UsesStick(Hand hand);
	/// Closes a panel of the VR client itself, or a menu that the game would not close. False when there was none.
	bool Back();
	/// The trigger was pulled beside all panels. True when that closed one of those named at Back, or when one is open
	/// that must not be closed by accident; the dungeon does not get the click then.
	bool ClickOutside();
	void OpenSettings();
	void OpenControls();
	/// Puts the panels in front of where the player looks now.
	void Recentre();
}

/// What the drawing side shows. Written by the controller once per frame.
public sealed class InteractionView {
	/// The pointing ray in tracking space. Hidden while the hand is not tracked or busy with something else.
	public bool RayVisible;
	public Vector3 RayStart, RayEnd;

	public Mark Mark;
	/// Cell to mark, or -1, and the character to outline, or -1.
	public int Cell = -1, CharId = -1;
	/// Cells of the likely way, only for marks that make the hero walk.
	public List<int> Path;

	/// Aiming an item or spell. The preview runs from the hand to AimCell, or stops early at AimStop.
	public bool Aiming, AimArc, AimHeld;
	public int AimCell = -1, AimStop = -1;
	public string Prompt = "";

	public bool Examining;
	/// The game waits for a cell. Rays show it even when they point at nothing.
	public bool Asking;
	/// The disc under the player for his own cell: 0 hidden, 1 offered, 2 pointed at.
	public byte Self;
}

/// Maps what the player does to what the original understands. It holds every rule about when something may happen:
/// one gesture causes at most one action, and nothing acts on the dungeon while a window is open, the hero is busy or
/// the answer to the last action is still on its way. Clicks on cells are the exception: they are always sent, because
/// what we know of the hero may be old, and the original itself turns a click at the wrong moment into "stop".
/// It knows neither the engine's scene nor the device.
public sealed class InteractionController {
	const float SearchHold = 0.45f, RecentreHold = 0.6f;
	const float WindowSettle = 0.3f; // a window that has just opened is not closed by a click meant for the dungeon
	const float SwingLatch = 0.25f, SwingTriggerGap = 0.4f;
	const float ThrowWindUp = 0.13f; // s
	const float TurnEngage = 0.7f, TurnRelease = 0.4f;
	const float PickupReach = 0.65f; // m
	enum Press { None, Aim, Done }

	readonly IGameInput game;
	readonly InteractionSettings settings;
	public readonly Haptics Haptics;
	public readonly ViewRig Rig = new ViewRig();
	public readonly QuickWheel Wheel = new QuickWheel();
	public readonly InteractionView View = new InteractionView();
	public readonly ActionGate Gate = new ActionGate();
	readonly StickStepper stepper = new StickStepper();
	readonly SwingDetector swings = new SwingDetector();
	readonly ThrowDetector thrower = new ThrowDetector();
	readonly HoverTracker hover = new HoverTracker();
	readonly PathHint path = new PathHint();

	AnalogButton trigger, offTrigger, grip, offGrip;
	Button primary, secondary, stick, offPrimary, offSecondary, offStick, menu;
	Press press;
	bool turned, twoHandGrab, lastLeftHanded, wasInGame, wasTargeting, blind;
	float lastSwing = -10;
	int locked = -1;                     // cell aimed at while the trigger is held
	int latchedChar = -1, latchedRock = -1;
	bool bagKey, selfAsked;
	bool gripPicked;                     // this press of the weapon hand's grip picked something up: no blow until it is let go
	float windowSince = -1;
	float latchedAt = -10;
	bool examine;
	float examineAsked = -10;
	Vector3 aim;                         // filtered pointing direction, tracking space
	Pick lastHover;
	Hand weapon = Hand.Right, other = Hand.Left;

	public InteractionController(IGameInput game, IInputSource source, InteractionSettings settings) {
		this.game = game; this.settings = settings;
		Haptics = new Haptics(source, settings);
		View.Path = path.Cells;
		lastLeftHanded = settings.LeftHanded;
	}

	/// Forgets half-done gestures. Whatever is held now does nothing until it is let go.
	public void ResetGestures() {
		press = trigger.State.Held ? Press.Done : Press.None;
		trigger.State.Swallow(); offTrigger.State.Swallow(); grip.State.Swallow(); offGrip.State.Swallow();
		primary.Swallow(); secondary.Swallow(); stick.Swallow(); menu.Swallow();
		offPrimary.Swallow(); offSecondary.Swallow(); offStick.Swallow();
		stepper.RequireRelease();
		swings.Reset(); thrower.Reset(); hover.Clear(); path.Clear();
		Wheel.Close(); Rig.EndGrab();
		latchedChar = latchedRock = -1; locked = -1; twoHandGrab = false; selfAsked = false; gripPicked = false;
	}

	/// The button for the hero's own cell, on a panel, was pressed. Carried out with the next Tick.
	public void AskSelf() { selfAsked = true; }

	public void Tick(InputFrame f, InteractionWorld w, IUiControls ui) {
		float now = f.Time;
		weapon = settings.LeftHanded ? Hand.Left : Hand.Right;
		other = settings.LeftHanded ? Hand.Right : Hand.Left;
		HandInput hand = settings.LeftHanded ? f.Left : f.Right, off = settings.LeftHanded ? f.Right : f.Left;
		trigger.Update(hand.Trigger, now); grip.Update(hand.Grip, now);
		offTrigger.Update(off.Trigger, now); offGrip.Update(off.Grip, now);
		primary.Update(hand.Primary, now); secondary.Update(hand.Secondary, now); stick.Update(hand.StickClick, now);
		offPrimary.Update(off.Primary, now); offSecondary.Update(off.Secondary, now); offStick.Update(off.StickClick, now);
		menu.Update(f.Menu, now);
		Haptics.Update(now);
		Gate.Update(w, now);

		if (settings.LeftHanded != lastLeftHanded) { lastLeftHanded = settings.LeftHanded; ResetGestures(); }
		if (w.InGame != wasInGame) { wasInGame = w.InGame; ResetGestures(); Gate.Reset(); }
		// the focus is lost or both controllers sleep: nobody let go of anything, so nothing may be used or sent. Nor when
		// they come back: what is still held then was pressed before
		bool nowBlind = !hand.Tracked && !off.Tracked;
		if (nowBlind != blind) { blind = nowBlind; ResetGestures(); }
		if (w.Targeting && !wasTargeting) { stepper.RequireRelease(); latchedChar = latchedRock = -1; Haptics.Both(Pulse.Select); }
		wasTargeting = w.Targeting;
		if (examine && !w.Targeting && now - examineAsked > 0.6f) examine = false;
		if (w.WindowOpen) { Wheel.Close(); latchedChar = latchedRock = -1; if (windowSince < 0) windowSince = now; } else windowSince = -1;

		if (w.InGame) Rig.Update(w, settings, f.HeadPosition, f.HeadRotation, now, f.DeltaTime);
		if (Rig.Travelling) Rig.TrackHead(f.HeadPosition, f.HeadRotation);

		Vector3 eye = Rig.Pose.TrackingToRoot(f.HeadPosition);
		float heading = Rig.Pose.HeadingToRoot(Geo.Heading(f.HeadRotation));
		Point(f, w, ui, hand);

		if (selfAsked) { selfAsked = false; ClickSelf(w, now); }
		BackAndMenu(w, ui, now);
		Grips(f, w, ui, hand, off, now);
		Triggers(w, ui, hand, eye, now);
		Buttons(f, w, ui, now);
		Sticks(f, w, ui, hand, off, heading, now);
		Swinging(f, w, hand, eye, heading, now);
		Shortcuts(f, w, ui, now);
		Publish(w, hand);
	}

	// ---- sending

	/// Sends something that the hero has to be ready for. False, with a dull tick, when this is not the moment.
	bool MayAct(InteractionWorld w, bool weaponHand = true) {
		if (Gate.Open(w)) return true;
		Haptics.Play(Pulse.Refused, weaponHand);
		return false;
	}
	void Sent(InteractionWorld w, float now) { Gate.Sent(w, now); latchedChar = latchedRock = -1; }

	/// Tells the game to stop what it does or selects. While the hero is busy the original takes a click on any cell
	/// for that; the one sent here also does nothing if he became ready in the meantime. "back" would then, or during
	/// an attack, open the menu, so it is only used to leave a selection.
	void Interrupt(InteractionWorld w) {
		int cell = w.Targeting ? -1 : w.InertCell();
		if (cell >= 0) game.HandleCell(cell); else game.TapAction("back");
		examine = false; latchedChar = latchedRock = -1;
		Haptics.Play(Pulse.Select, true);
	}
	/// Stops walking, resting or searching. True when there was something to stop.
	bool Stopped(InteractionWorld w, float now) {
		if (!Gate.Interruptible(w, now)) return false;
		Interrupt(w);
		return true;
	}

	/// A click on a cell, sent whatever we think of the hero's readiness; see the class comment.
	void Click(InteractionWorld w, int cell, float now) {
		Haptics.Play(w.Ready ? Pulse.Action : Pulse.Select, true);
		game.HandleCell(cell);
		examine = false;
		Sent(w, now);
	}

	/// The hero's own cell: stairs and things underfoot, or himself as the target of what is being aimed.
	void ClickSelf(InteractionWorld w, float now) {
		if (!w.InGame || w.WindowOpen || !w.Valid(w.HeroCell)) return;
		if (press == Press.Aim) press = Press.Done;
		Click(w, w.HeroCell, now);
	}

	// ---- pointing

	/// Casts the ray into the level, unless it is for a panel.
	void Point(InputFrame f, InteractionWorld w, IUiControls ui, in HandInput hand) {
		View.RayVisible = false;
		if (!hand.Tracked) { hover.Clear(); aim = Vector3.zero; return; }
		// steady the ray: slow at rest against shaking, immediate when the hand moves on purpose
		Vector3 d = hand.AimDirection;
		if (aim == Vector3.zero) aim = d;
		float gap = (d - aim).magnitude;
		aim = Vector3.Lerp(aim, d, 1 - Mathf.Exp(-f.DeltaTime * (14 + 900 * gap))).normalized;
		Vector3 from = hand.AimOrigin;
		View.RayStart = from; View.RayEnd = from + aim * 3;
		if (Wheel.Open) { hover.Clear(); return; }
		View.RayVisible = true;
		if (!w.InGame || w.WindowOpen || press != Press.Aim && ui.Blocks(weapon)) { hover.Clear(); return; }

		Vector3 origin = Rig.Pose.TrackingToRoot(from), dir = Rig.Pose.DirToRoot(aim);
		if (Rig.Mode == ViewMode.FirstPerson && w.BlocksHead(Mathf.FloorToInt(origin.x), Mathf.FloorToInt(-origin.z))
			&& origin.y < w.WallHeight)
			origin = Rig.Pose.TrackingToRoot(f.HeadPosition); // a hand pushed into a wall must not reach behind it
		Pick p = CellPicker.Cast(w, origin, dir, Rig.Mode == ViewMode.Diorama);
		hover.Add(w, p, f.Time);
		Pick c = hover.Current;
		View.RayEnd = Rig.Pose.WorldToTracking(Rig.Pose.RootToWorld(p.Point));
		if (!c.SameTarget(lastHover) && (c.Kind == PickKind.Char || c.Kind == PickKind.Heap || c.Kind == PickKind.Object))
			Haptics.Play(Pulse.Hover, true);
		lastHover = c;
	}

	/// The cell an ordinary click on this pick means, or -1.
	static int ClickCell(InteractionWorld w, in Pick p) {
		if (!p.Hit) return -1;
		if (p.Kind != PickKind.Wall) return p.Cell;
		// the foot of the wall; but never the hero's own cell, where a click takes the stairs or picks things up
		return w.Valid(p.Front) && p.Front != w.HeroCell && p.Front != p.Cell && w.Known(p.Front) ? p.Front : -1;
	}

	// ---- buttons

	void BackAndMenu(InteractionWorld w, IUiControls ui, float now) {
		if (menu.Down) {
			if (Wheel.Open) { Wheel.Close(); offGrip.State.Used = true; }
			else if (!ui.Back()) { game.TapAction("back"); examine = false; }
			Haptics.Play(Pulse.Select, settings.LeftHanded);
		}
		if (!secondary.Down) return;
		if (Wheel.Open) { Wheel.Close(); offGrip.State.Used = true; return; }
		if (ui.Back()) { Haptics.Play(Pulse.Select, true); return; }
		if (w.Dark && !w.GameWindow) { Haptics.Play(Pulse.Refused, true); return; } // "back" would open the game's menu
		if (!w.InGame || w.WindowOpen) { game.TapAction("back"); Haptics.Play(Pulse.Select, true); return; }
		if (w.Targeting) {
			if (press == Press.Aim) press = Press.Done;
			Interrupt(w);
			return;
		}
		if (w.ChoosingItem) { game.TapAction("back"); Haptics.Play(Pulse.Select, true); return; }
		if (Stopped(w, now)) return;
		Haptics.Play(Pulse.Refused, true);
	}

	void Buttons(InputFrame f, InteractionWorld w, IUiControls ui, float now) {
		bool playing = w.InGame && !w.WindowOpen && !Wheel.Open && press != Press.Aim;

		// wait or, held, search
		if (primary.Down && playing && w.Targeting && !examine) { primary.Used = true; Interrupt(w); }
		if (primary.Down && !primary.Used && (!playing || Stopped(w, now))) primary.Used = true;
		if (!primary.Used && primary.HeldFor(now) >= SearchHold) {
			primary.Used = true;
			if (playing && MayAct(w)) {
				// the first press starts examining, the next one searches, as in the original
				if (!w.Targeting) game.TapAction("examine");
				game.TapAction("examine");
				examine = false;
				Sent(w, now); Haptics.Play(Pulse.Action, true);
			}
		}
		if (primary.Up && !primary.Used) {
			primary.Used = true;
			if (w.Targeting) Interrupt(w);
			else if (playing && MayAct(w)) { game.TapAction("wait"); Sent(w, now); Haptics.Play(Pulse.Select, true); }
		}

		// inventory or, held, the quick bag: the game itself tells them apart by how long its key is down
		if (offPrimary.Down) {
			if (w.InGame && w.GameWindow) game.TapAction("inventory"); // closes an open bag
			else if (!playing || Stopped(w, now)) { }
			else if (w.Targeting) Interrupt(w);
			else if (MayAct(w, false)) { game.GameAction("inventory", true); bagKey = true; Sent(w, now); Haptics.Play(Pulse.Select, false); }
		} else if (bagKey && !offPrimary.Held) { game.GameAction("inventory", false); bagKey = false; }

		// rest until healed
		if (offSecondary.Down && playing && !Stopped(w, now)) {
			if (w.Targeting) Interrupt(w);
			else if (MayAct(w, false)) { game.TapAction("rest"); Sent(w, now); Haptics.Play(Pulse.Select, false); }
		}

		// examine
		if (stick.Down && playing && !Stopped(w, now)) {
			if (w.Targeting) Interrupt(w);
			else if (MayAct(w)) {
				game.TapAction("examine");
				examine = true; examineAsked = now;
				Sent(w, now); Haptics.Play(Pulse.Select, true);
			}
		}

		// view mode or, held, recentre
		if (!offStick.Used && offStick.HeldFor(now) >= RecentreHold) {
			offStick.Used = true;
			Rig.Recentre(f.HeadPosition, f.HeadRotation, settings);
			ui.Recentre();
			Haptics.Play(Pulse.Select, false);
		}
		if (offStick.Up && !offStick.Used) {
			offStick.Used = true;
			if (w.InGame) { Rig.ToggleMode(now, f.HeadPosition, f.HeadRotation, settings); swings.Reset(); Haptics.Play(Pulse.Select, false); }
		}
	}

	// ---- triggers

	void Triggers(InteractionWorld w, IUiControls ui, in HandInput hand, Vector3 eye, float now) {
		if (press == Press.Aim && (!w.Targeting || w.WindowOpen || !w.InGame)) press = Press.Done;
		if (trigger.State.Down) {
			locked = -1;
			press = Press.Done;
			if (Wheel.Open || !w.InGame || ui.OnPanel(weapon)) { }
			else if (ui.ClickOutside()) Haptics.Play(Pulse.Select, true);
			else if (w.GameWindow) { // as in the original, a click beside a window closes it
				if (now - windowSince >= WindowSettle) { game.TapAction("back"); Haptics.Play(Pulse.Select, true); }
			} else if (w.WindowOpen || ui.Blocks(weapon)) { }
			else if (w.ChoosingItem) { game.TapAction("back"); Haptics.Play(Pulse.Select, true); } // beside the pane: no choice
			else if (w.Targeting) {
				press = Press.Aim;
				thrower.Reset();
				Pick p = hover.BeforeTrigger(w, now);
				locked = p.Hit ? p.Cell : -1;
			} else if (now - lastSwing < SwingTriggerGap) { } // the finger tightened during a blow
			else {
				int cell = ClickCell(w, hover.BeforeTrigger(w, now));
				if (cell >= 0) Click(w, cell, now);
				else if (!w.Ready) Interrupt(w);
				else Haptics.Play(Pulse.Refused, true);
			}
		}

		if (press == Press.Aim) {
			bool wasMoving = thrower.Moving;
			thrower.Update(hand, now);
			if (thrower.Moving && !wasMoving) { // the ray had begun to sweep before the arm was fast enough to notice
				Pick p = hover.Ago(now, ThrowWindUp);
				if (p.Hit) locked = p.Cell;
			} else if (trigger.State.Held && !thrower.Moving && hover.Current.Hit) locked = hover.Current.Cell;
		}
		if (trigger.State.Up) {
			if (press == Press.Aim) {
				int cell;
				if (!examine && thrower.Released(now, out Vector3 velocity))
					cell = ThrowDetector.Target(w, eye, Rig.Pose.DirToRoot(velocity), locked, w.MaxRange);
				else if (thrower.Moving) cell = locked;
				else { Pick p = hover.BeforeTrigger(w, now); cell = p.Hit ? p.Cell : -1; }
				if (cell < 0) Haptics.Play(Pulse.Refused, true);
				else Click(w, cell, now);
			}
			press = Press.None;
			locked = -1;
		}

		// the other trigger is the right mouse button for the cell the ray points at
		if (offTrigger.State.Down) {
			if (Wheel.Open) {
				if (Wheel.Selected >= 0 && Wheel.Selected < w.QuickSlotCount && MayAct(w, false)) {
					game.QuickSlot(Wheel.Selected, true);
					Sent(w, now);
				}
				Wheel.Close(); offGrip.State.Used = true;
			} else if (w.InGame && !w.WindowOpen && !ui.Blocks(other) && !w.Targeting && press == Press.None) {
				Pick p = hover.BeforeTrigger(w, now);
				if (p.Hit && p.Kind != PickKind.Unknown) {
					game.HandleCell(p.Cell, 1);
					Sent(w, now); Haptics.Play(Pulse.Select, false);
				}
			}
		}
	}

	// ---- grips: pick up, wheel, moving the model

	bool HeapInReach(InteractionWorld w, in HandInput hand, float reach) {
		if (!hand.Tracked || Rig.Mode != ViewMode.FirstPerson || !w.Valid(w.HeroCell) || !w.HeapAt(w.HeroCell)) return false;
		// a pedestal raises the player as well; water does not lower him (see HeroPosition)
		Vector3 ground = w.Centre(w.HeroCell);
		ground.y = Mathf.Max(0, w.FloorAt(w.HeroCell));
		Vector3 p = Rig.Pose.TrackingToWorld(hand.Position) - Rig.Pose.RootToWorld(ground);
		// things lie on the floor; reaching down past the knee is enough, so that nobody has to kneel
		return Geo.Flat(p).magnitude < reach && p.y < 0.75f;
	}

	void PickUp(InteractionWorld w, bool weaponHand, float now) {
		if (!MayAct(w, weaponHand)) return;
		game.PickUp();
		if (weaponHand) gripPicked = true;
		Sent(w, now); Haptics.Play(Pulse.Action, weaponHand);
	}

	void Grips(InputFrame f, InteractionWorld w, IUiControls ui, in HandInput hand, in HandInput off, float now) {
		bool playing = w.InGame && !w.WindowOpen;
		bool diorama = Rig.Mode == ViewMode.Diorama;

		if (!grip.State.Held) gripPicked = false;
		if (grip.State.Down) {
			if (!playing || Wheel.Open) grip.State.Used = true;
			else if (!diorama) {
				grip.State.Used = true;
				Pick at = hover.Current;
				if (!w.Targeting && press == Press.None
					&& (HeapInReach(w, hand, PickupReach) || at.Kind == PickKind.Heap && at.Cell == w.HeroCell))
					PickUp(w, true, now);
			}
		}
		if (offGrip.State.Down) {
			if (!playing) offGrip.State.Used = true;
			else if (diorama && grip.State.Held && !grip.State.Used) twoHandGrab = true;
			else if (!w.Targeting && HeapInReach(w, off, PickupReach * 0.75f)) { offGrip.State.Used = true; PickUp(w, false, now); }
			else if (off.Tracked && press != Press.Aim) {
				Wheel.Show(off, f.HeadPosition, w.QuickSlotCount);
				Haptics.Play(Pulse.Select, false);
			}
		}
		if (!offGrip.State.Held) twoHandGrab = false;

		if (diorama && playing && grip.State.Held && !grip.State.Used && hand.Tracked)
			Rig.Grab(hand.Position, twoHandGrab && off.Tracked, off.Position);
		else if (Rig.Grabbing) Rig.EndGrab();

		if (Wheel.Open) {
			if (Wheel.Aim(off) && Wheel.Selected >= 0) Haptics.Play(Pulse.Hover, false);
			if (!offGrip.State.Held) {
				int pick = Wheel.Selected;
				Wheel.Close();
				if (pick >= 0 && playing) UseWheel(f, w, ui, pick, now);
			}
		}
	}

	void UseWheel(InputFrame f, InteractionWorld w, IUiControls ui, int pick, float now) {
		if (pick < w.QuickSlotCount) {
			if (!MayAct(w, false)) return;
			game.QuickSlot(pick);
			Sent(w, now); Haptics.Play(Pulse.Action, false);
			return;
		}
		QuickWheel.Entry e = QuickWheel.Outer[pick - w.QuickSlotCount];
		if (e.Action == QuickWheel.OpenSettings) { ui.OpenSettings(); return; }
		if (e.Action == QuickWheel.OpenControls) { ui.OpenControls(); return; }
		if (e.Action == QuickWheel.OnSelf) { ClickSelf(w, now); return; }
		if (e.Action == QuickWheel.Recentre) { Rig.Recentre(f.HeadPosition, f.HeadRotation, settings); ui.Recentre(); return; }
		if (e.NeedsReady && !MayAct(w, false)) return;
		game.TapAction(e.Action);
		if (e.NeedsReady) Sent(w, now);
		Haptics.Play(Pulse.Select, false);
	}

	// ---- sticks

	void Sticks(InputFrame f, InteractionWorld w, IUiControls ui, in HandInput hand, in HandInput off, float heading, float now) {
		// stepping
		if (!w.InGame || w.WindowOpen || Wheel.Open || press == Press.Aim || ui.UsesStick(other)) stepper.RequireRelease();
		bool may = Gate.Open(w) && !w.Targeting && !Wheel.Open && !Rig.Travelling;
		Vector2 move = off.Tracked ? off.Stick : Vector2.zero;
		bool step = stepper.Update(w, move, heading, now, settings.StepRepeat, may, out int dx, out int dy);
		if (stepper.Pushed) {
			if (w.Targeting) { Interrupt(w); stepper.RequireRelease(); step = false; }
			else if (!w.Ready && Gate.BusyFor(now) > 0.3f) Stopped(w, now); // takes over from walking or resting
		}
		if (step && may) { game.Step(dx, dy); Sent(w, now); }

		// turning, and zooming the model. A resting hand often points at the inventory pane: without a window
		// a sideways push there still turns.
		bool scrolls = ui.UsesStick(weapon);
		Vector2 s = hand.Tracked && !(scrolls && w.WindowOpen) ? hand.Stick : Vector2.zero;
		float ax = Mathf.Abs(s.x), ay = Mathf.Abs(s.y);
		bool sideways = ax > ay;
		if (w.InGame && sideways) {
			if (settings.Turn == TurnMode.Smooth && Rig.Mode == ViewMode.FirstPerson) {
				if (ax > 0.25f)
					Rig.Turn(Mathf.Sign(s.x) * (ax - 0.25f) / 0.75f * settings.SmoothTurnSpeed * f.DeltaTime, f.HeadPosition, true);
			} else if (!turned && ax >= TurnEngage) {
				turned = true;
				Rig.Turn(Mathf.Sign(s.x) * settings.SnapDegrees, f.HeadPosition, false);
			}
		}
		if (ax < TurnRelease) turned = false;
		if (ay > 0.3f && !sideways && !scrolls && w.InGame && !w.WindowOpen)
			Rig.Zoom(Mathf.Exp(Mathf.Sign(s.y) * (ay - 0.3f) / 0.7f * 1.6f * f.DeltaTime));
	}

	// ---- swinging the weapon

	void Swinging(InputFrame f, InteractionWorld w, in HandInput hand, Vector3 eye, float heading, float now) {
		bool blow = swings.Update(hand, f.HeadPosition, now, settings.SwingSpeed, out Swing swing);
		// an ability of the weapon asks for its target: the blow itself may answer
		bool ability = w.Targeting && w.Aim == AimKind.Melee && !examine;
		bool allowed = settings.SwingToAttack && w.InGame && w.Alive && !w.WindowOpen && (!w.Targeting || ability) && !Wheel.Open
			&& Rig.Mode == ViewMode.FirstPerson && press == Press.None && !trigger.State.Held && !gripPicked
			&& now - trigger.State.Since > SwingTriggerGap;
		if (!allowed) { latchedChar = latchedRock = -1; return; }
		if (blow) {
			Vector3 look = Geo.RotateYaw(new Vector3(0, 0, 1), heading), way = Rig.Pose.DirToRoot(swing.Direction);
			int i = SwingDetector.Target(w, eye, way, look), rock = i >= 0 || ability ? -1 : SwingDetector.Rock(w, eye, way, look);
			if (i >= 0 || rock >= 0) { latchedChar = i >= 0 ? w.Chars[i].Id : -1; latchedRock = rock; latchedAt = lastSwing = now; }
		}
		if (latchedChar < 0 && latchedRock < 0) return;
		// a blow that lands while the hero is still finishing the last one waits a moment for its turn
		if (now - latchedAt > SwingLatch) { latchedChar = latchedRock = -1; return; }
		if (!Gate.Open(w)) return;
		int cell = w.Mineable(latchedRock) && w.Adjacent(latchedRock, w.HeroCell) ? latchedRock : -1;
		for (int i = 0; i < w.Chars.Count; i++)
			if (w.Chars[i].Id == latchedChar && w.CanAttack(w.Chars[i])) cell = w.Chars[i].Cell;
		latchedChar = latchedRock = -1;
		if (cell < 0) return;
		game.HandleCell(cell);
		Sent(w, now); Haptics.Play(Pulse.SwingHit, true);
	}

	// ---- keys of a desktop

	void Shortcuts(InputFrame f, InteractionWorld w, IUiControls ui, float now) {
		bool playing = w.InGame && !w.WindowOpen;
		if (f.ShortcutSlot >= 0 && playing && MayAct(w)) { game.QuickSlot(f.ShortcutSlot); Sent(w, now); }
		if (string.IsNullOrEmpty(f.Shortcut)) return;
		if (f.Shortcut == QuickWheel.OpenSettings) { ui.OpenSettings(); return; }
		if (!playing) { game.TapAction(f.Shortcut); return; } // windows and other scenes know what to do with their keys
		if (Stopped(w, now) || !MayAct(w)) return;
		game.TapAction(f.Shortcut);
		Sent(w, now);
	}

	// ---- output

	void Publish(InteractionWorld w, in HandInput hand) {
		InteractionView v = View;
		v.Mark = Mark.None; v.Cell = v.CharId = v.AimCell = v.AimStop = -1;
		v.Aiming = v.AimHeld = false;
		v.Examining = examine && w.Targeting;
		v.Asking = w.InGame && w.Targeting && !w.WindowOpen;
		v.Prompt = w.Targeting ? w.Prompt : "";
		v.Self = 0;
		Pick p = hover.Current;
		if (!w.InGame || w.WindowOpen || !hand.Tracked) { path.Clear(); return; }

		if (Rig.Mode == ViewMode.FirstPerson && w.Valid(w.HeroCell)) {
			bool on = p.Hit && p.Cell == w.HeroCell;
			v.Self = (byte)(on ? 2 : w.Targeting || w.HeapAt(w.HeroCell) || w.StairsAt(w.HeroCell) ? 1 : 0);
		}

		if (w.Targeting) {
			path.Clear();
			int cell = press == Press.Aim ? locked : p.Hit ? p.Cell : -1;
			if (cell < 0) return;
			v.Cell = cell;
			if (v.Examining) { v.Mark = w.Known(cell) ? Mark.Examine : Mark.Unknown; return; }
			v.Aiming = true; v.AimHeld = press == Press.Aim; v.AimArc = w.Aim == AimKind.Unknown ? !IsBeam(w.Prompt) : w.Aim == AimKind.Throw;
			v.AimCell = cell; v.AimStop = AimTrace.Stop(w, w.HeroCell, cell);
			int far = Mathf.Max(Mathf.Abs(cell % w.Width - w.HeroCell % w.Width), Mathf.Abs(cell / w.Width - w.HeroCell / w.Width));
			v.Mark = v.AimStop != cell || w.MaxRange > 0 && far > w.MaxRange ? Mark.Blocked : Mark.Target;
			int c = w.CharAt(v.AimStop);
			if (c >= 0) v.CharId = w.Chars[c].Id;
			return;
		}

		int target = ClickCell(w, p);
		if (target < 0) { path.Clear(); return; }
		v.Cell = target; v.CharId = p.CharId;
		v.Mark = MarkFor(w, p, target);
		if (v.Mark == Mark.Unknown) { path.Clear(); return; }
		path.Update(w, w.HeroCell, target);
		if (v.Mark == Mark.Move && target != w.HeroCell && path.Cells.Count == 0) v.Mark = Mark.Blocked;
	}

	static Mark MarkFor(InteractionWorld w, in Pick p, int cell) {
		if (!w.Known(cell)) return Mark.Unknown;
		if (p.Kind == PickKind.Char && p.CharId != w.HeroId) {
			for (int i = 0; i < w.Chars.Count; i++)
				if (w.Chars[i].Id == p.CharId) return w.Chars[i].Kind == CharKind.Enemy ? Mark.Attack : Mark.Interact;
		}
		if (w.Mineable(cell)) return Mark.Mine;
		if (p.Kind == PickKind.Heap || w.HeapAt(cell)) return Mark.Loot;
		byte t = w.Terrain[cell];
		if (t == Net.Terrain.TRAP || (w.Flags[cell] & CellFlags.Pit) != 0) return Mark.Danger;
		if (p.Kind == PickKind.Object || t == Net.Terrain.ENTRANCE || t == Net.Terrain.ENTRANCE_SP || t == Net.Terrain.EXIT
			|| t == Net.Terrain.UNLOCKED_EXIT || t == Net.Terrain.LOCKED_DOOR || t == Net.Terrain.CRYSTAL_DOOR || t == Net.Terrain.HERO_LKD_DR)
			return Mark.Interact;
		return Mark.Move;
	}

	/// While the game does not say it (IGameHints): wands ask where to zap, thrown things where to throw. Only the drawing of the preview depends on it, so a
	/// translation that is not recognised merely shows an arc.
	static bool IsBeam(string prompt) =>
		!string.IsNullOrEmpty(prompt) && prompt.IndexOf("zap", System.StringComparison.OrdinalIgnoreCase) >= 0;
}
}
