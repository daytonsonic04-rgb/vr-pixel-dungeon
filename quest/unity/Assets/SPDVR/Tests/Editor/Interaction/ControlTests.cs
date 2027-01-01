// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.Tests.Interaction {

/// The whole mapping from hands to protocol messages, against a stand-in game that answers late.
public class ControlTests {
	static readonly string[] room = { "###########", "#.........#", "#.........#", "#....@....#", "#.........#", "#.........#", "###########" };
	/// With solid rock around, as the original's levels have it.
	static string[] Padded(string[] rows) {
		var all = new List<string>(rows); all.Insert(0, new string('#', rows[0].Length));
		return all.ToArray();
	}
	static readonly string[] foe = { "###########", "#.........#", "#....e....#", "#....@....#", "#.........#", "#.........#", "###########" };

	// FAILS IF: a click on the floor does not send exactly one left click on that cell, or holding the trigger for two
	// seconds, wherever the ray wanders, sends more.
	[Test] public void ClickIsOneAction() {
		var s = new Session(room);
		s.AimAtCell(3, 1);
		s.Run(0.2f);
		s.P.F.Right.Trigger = 1;
		s.Run(1, t => s.AimAtCell(3 + (int)(t * 4), 1));
		s.Run(1);
		s.P.F.Right.Trigger = 0;
		s.Run(0.5f);
		Assert.AreEqual(1, s.Game.Calls.Count, s.Log());
		Assert.AreEqual(("cell", Maps.Cell(s.W, 3, 1), 0), (s.Game.Calls[0].Kind, s.Game.Calls[0].A, s.Game.Calls[0].B));
	}

	// FAILS IF: the jerk of pulling the trigger (4 degrees within 40 ms) changes the cell that is clicked.
	[Test] public void TriggerJerkDoesNotMiss() {
		var s = new Session(room);
		s.AimAtCell(5, 1);
		s.Run(0.3f);
		Vector3 aimed = s.P.AimRight.normalized;
		s.Run(0.04f, t => s.P.AimRight = aimed + new Vector3(0, -0.07f * t, 0));
		s.PullTrigger();
		Assert.AreEqual(Maps.Cell(s.W, 5, 1), s.Game.Calls[0].A, s.Log());
	}

	// FAILS IF: a click at a wall sends the hero anywhere but to its foot, or a click at the wall beside the hero acts on
	// the hero's own cell (which would take stairs).
	[Test] public void WallsMeanTheFloorBeforeThem() {
		var s = new Session("#######", "#.....#", "#..@..#", "#######");
		s.AimAt(s.W.Centre(Maps.Cell(s.W, 1, 0)) + new Vector3(0, 1.2f, 0));
		s.Run(0.2f); s.PullTrigger();
		Assert.AreEqual(1, s.Game.Calls.Count, s.Log());
		Assert.AreEqual(1, s.Game.Calls[0].A / s.W.Width);
		s = new Session("#######", "#.....#", "#..@..#", "#######");
		s.AimAt(s.W.Centre(Maps.Cell(s.W, 3, 3)) + new Vector3(0, 1f, 0));
		s.Run(0.2f); s.PullTrigger();
		Assert.IsEmpty(s.Game.Calls, s.Log());
	}

	// FAILS IF: holding the stick does not walk the hero on, sends a step before the last one was answered, sends steps
	// faster than the setting allows, repeats against a wall, or goes on when an enemy comes into view.
	[Test] public void HeldStickWalks() {
		var s = new Session("################", "#@.............#", "################");
		s.P.HeadYaw = 90;
		s.Run(0.1f);
		s.P.F.Left.Stick = new Vector2(0.02f, 0.98f);
		s.Run(2);
		int steps = s.Game.Calls.Count;
		Assert.That(steps, Is.InRange(6, 9), s.Log());
		Assert.AreEqual(steps, s.Game.Count(c => c.Kind == "step" && c.A == 1 && c.B == 0), s.Log());
		Assert.AreEqual(1 + steps, s.W.HeroCell % s.W.Width);
		for (int i = 1; i < steps; i++) Assert.GreaterOrEqual(s.Game.Calls[i].Time - s.Game.Calls[i - 1].Time, s.Settings.StepRepeat - 0.001f);
		Maps.Add(s.W, 77, Maps.Cell(s.W, 14, 1), SPDVR.Net.CharKind.Enemy);
		s.Run(1);
		Assert.LessOrEqual(s.Game.Calls.Count, steps + 1, "ran on towards an enemy");
		s.P.F.Left.Stick = Vector2.zero; s.Run(0.2f);
		s.P.F.Left.Stick = new Vector2(0, -1);
		s.Run(6);
		Assert.AreEqual(1, s.W.HeroCell % s.W.Width);
		Assert.AreEqual(1, s.Game.Count(c => c.Kind == "step" && c.SeenHero == s.W.HeroCell && c.A == -1), "bumping: " + s.Log());
	}

	// FAILS IF: a slash at an adjacent enemy does not attack its cell exactly once; the same slash acts with a window
	// open, with nobody there, in the diorama, while aiming, or with the option off; or slashing with the trigger pulled
	// along gives more than one action.
	[Test] public void SwingAttacks() {
		Vector3 a = new Vector3(0.5f, 1.4f, 0.3f), b = new Vector3(-0.35f, 1.2f, 0.45f);
		var s = new Session(foe);
		s.Move(a, b, 0.3f);
		Assert.AreEqual(1, s.Game.Calls.Count, s.Log());
		Assert.AreEqual(("cell", Maps.Cell(s.W, 5, 2)), (s.Game.Calls[0].Kind, s.Game.Calls[0].A));
		s.Game.Calls.Clear(); s.Game.Window = true; s.Run(0.2f); s.Move(a, b, 0.3f);
		Assert.IsEmpty(s.Game.Calls, "window: " + s.Log());
		s.Game.Window = false; s.Game.Targeting = true; s.Run(0.2f); s.Move(a, b, 0.3f);
		Assert.IsEmpty(s.Game.Calls, "aiming: " + s.Log());
		s.Game.Targeting = false; s.Settings.SwingToAttack = false; s.Run(0.2f); s.Move(a, b, 0.3f);
		Assert.IsEmpty(s.Game.Calls, "off: " + s.Log());
		s.Settings.SwingToAttack = true;
		s.C.Rig.ToggleMode(s.P.F.Time, s.P.Head, s.P.F.HeadRotation, s.Settings); s.Run(0.6f); s.Move(a, b, 0.3f);
		Assert.IsEmpty(s.Game.Calls, "diorama: " + s.Log());
		s = new Session(room); s.Move(a, b, 0.3f);
		Assert.IsEmpty(s.Game.Calls, "nobody: " + s.Log());

		s = new Session(foe); s.AimAtCell(5, 2, 0.4f);
		Vector3 rest = s.P.RightHand;
		s.Run(0.4f, t => s.P.RightHand = Vector3.Lerp(rest, a, t)); s.Run(0.2f);
		s.AimAtCell(5, 2, 0.4f); s.Run(0.2f);
		s.Run(0.3f, t => { s.P.RightHand = Vector3.Lerp(a, b, Player.Ease(t)); s.P.F.Right.Trigger = t > 0.3f && t < 0.9f ? 1 : 0; });
		s.P.F.Right.Trigger = 0; s.Run(1);
		Assert.AreEqual(1, s.Game.Count(s.Game.Acts), "trigger and blow: " + s.Log());
	}

	// FAILS IF: with the weapon hand's grip held since 1 s before a blow, or pressed in the middle of it, the blow does not
	// attack the adjacent enemy's cell exactly once, for either hand; a blow with the grip press that picked something up
	// sends anything more, or the next one after letting go does not attack; or a blow with the grip held acts in the diorama.
	[Test] public void SwingAttacksWhileGripping([Values(false, true)] bool left) {
		Vector3 Side(float x, float y, float z) => new Vector3(left ? -x : x, y, z);
		Vector3 a = Side(0.5f, 1.4f, 0.3f), b = Side(-0.35f, 1.2f, 0.45f);
		Session Start() { var n = new Session(foe); n.Settings.LeftHanded = left; n.Run(0.3f); return n; }
		void Grip(Session s, bool on) { if (left) s.P.F.Left.Grip = on ? 1 : 0; else s.P.F.Right.Grip = on ? 1 : 0; }
		void Hand(Session s, Vector3 to, float seconds, System.Action<float> each = null) {
			Vector3 from = left ? s.P.LeftHand : s.P.RightHand;
			s.Run(seconds, t => { Vector3 p = Vector3.Lerp(from, to, Player.Ease(t)); if (left) s.P.LeftHand = p; else s.P.RightHand = p; each?.Invoke(t); });
		}
		void Blow(Session s, System.Action<float> each = null) { Hand(s, a, 1.5f); s.Run(0.5f); Hand(s, b, 0.3f, each); s.Run(0.6f); } // raised slowly: a fast way back is a blow too
		void OneAttack(Session s, string when) {
			Assert.AreEqual(1, s.Game.Calls.Count, when + ": " + s.Log());
			Assert.AreEqual(("cell", Maps.Cell(s.W, 5, 2), 0), (s.Game.Calls[0].Kind, s.Game.Calls[0].A, s.Game.Calls[0].B), when);
			s.Game.Calls.Clear();
		}
		var s1 = Start(); Grip(s1, true); Blow(s1); OneAttack(s1, "held before");
		Blow(s1); OneAttack(s1, "still held, second blow");
		var s2 = Start(); Blow(s2, t => { if (t > 0.3f) Grip(s2, true); }); OneAttack(s2, "pressed during the blow");

		var s3 = Start(); s3.W.Heaps.Add(new PickHeap { Cell = s3.W.HeroCell });
		Hand(s3, Side(0.2f, 0.4f, 0.3f), 0.6f); s3.Run(0.3f); Grip(s3, true); s3.Run(0.3f);
		Assert.AreEqual((1, "pickup"), (s3.Game.Calls.Count, s3.Game.Calls.Count > 0 ? s3.Game.Calls[0].Kind : ""), s3.Log());
		s3.Game.Calls.Clear(); Blow(s3);
		Assert.IsEmpty(s3.Game.Calls, "the grip that picked up: " + s3.Log());
		Grip(s3, false); s3.Run(0.2f); Blow(s3); OneAttack(s3, "after letting go");

		var s4 = Start(); s4.C.Rig.ToggleMode(s4.P.F.Time, s4.P.Head, s4.P.F.HeadRotation, s4.Settings); s4.Run(0.6f);
		Assert.AreEqual(ViewMode.Diorama, s4.C.Rig.Mode);
		Grip(s4, true); Blow(s4);
		Assert.IsEmpty(s4.Game.Calls, "diorama: " + s4.Log());
	}

	// FAILS IF: a blow struck 0.1 to 0.2 s before the hero is ready again is lost, acts before he is ready, or acts
	// twice; or one struck 0.7 s too early still acts.
	[Test] public void EarlyBlowWaitsBriefly() {
		foreach (float early in new[] { 0.12f, 0.7f }) {
			var s = new Session(foe);
			Vector3 a = new Vector3(0.5f, 1.4f, 0.3f), b = new Vector3(-0.35f, 1.2f, 0.45f), rest = s.P.RightHand;
			s.Run(0.4f, t => s.P.RightHand = Vector3.Lerp(rest, a, t)); s.Run(0.2f);
			s.Game.BusyUntil = s.P.F.Time + 0.16f + early; // the blow is recognised about 0.15 s after it begins
			s.Run(0.3f, t => s.P.RightHand = Vector3.Lerp(a, b, Player.Ease(t)));
			s.Run(1.5f);
			Assert.AreEqual(early < 0.5f ? 1 : 0, s.Game.Calls.Count, early + ": " + s.Log());
			if (early < 0.5f) Assert.IsTrue(s.Game.Calls[0].SeenReady);
		}
	}

	// FAILS IF: while aiming, letting go of the trigger does not send exactly the aimed cell, the throwing motion does
	// not send the cell that was aimed at before the arm moved, a throw over the shoulder sends anything, or B does
	// not cancel.
	[Test] public void ThrowingAndZapping() {
		int cell(Session s) => Maps.Cell(s.W, 7, 1);
		Session Aim() {
			var s = new Session(room);
			s.Game.Targeting = true; s.AimAtCell(7, 1); s.Run(0.3f);
			s.P.F.Right.Trigger = 1; s.Run(0.4f);
			Assert.IsEmpty(s.Game.Calls, "acted on the press");
			Assert.IsTrue(s.C.View.Aiming && s.C.View.AimHeld && s.C.View.AimCell == cell(s));
			return s;
		}
		var t1 = Aim(); t1.P.F.Right.Trigger = 0; t1.Run(0.5f);
		Assert.AreEqual((1, cell(t1)), (t1.Game.Calls.Count, t1.Game.Calls[0].A), "ray: " + t1.Log());

		void Throw(Session s, Vector3 way) {
			Vector3 from = s.P.RightHand, aim = s.P.AimRight.normalized;
			s.Run(0.25f, t => { // back, then forward with a wild ray, letting go near the fastest moment
				s.P.RightHand = from + way * Player.Ease(t);
				s.P.AimRight = Geo.RotateYaw(aim, 50 * t) + new Vector3(0, -0.8f * t, 0);
				s.P.F.Right.Trigger = t < 0.6f ? 1 : 0;
			});
			s.Run(0.5f);
		}
		var t2 = Aim(); Throw(t2, new Vector3(0.25f, 0, 0.55f));
		Assert.AreEqual((1, cell(t2)), (t2.Game.Calls.Count, t2.Game.Calls[0].A), "throw: " + t2.Log());
		var t3 = Aim(); Throw(t3, new Vector3(0, 0.1f, -0.6f));
		Assert.IsEmpty(t3.Game.Calls, "backwards: " + t3.Log());
		var t4 = Aim(); t4.P.F.Right.Secondary = true; t4.Run(0.1f); t4.P.F.Right.Secondary = false; t4.Run(0.1f); t4.P.F.Right.Trigger = 0; t4.Run(0.3f);
		Assert.AreEqual((1, "back"), (t4.Game.Calls.Count, t4.Game.Calls[0].Name), "cancel: " + t4.Log());
		Assert.IsFalse(t4.Game.Targeting || t4.Game.Window);
	}

	// FAILS IF: gripping with the hand near the floor in the hero's cell does not pick up the heap there exactly once,
	// or it does so with the hand at the hip, with no heap, or by opening the wheel as well.
	[Test] public void PicksUpByHand() {
		var s = new Session(room);
		var heap = new PickHeap { Cell = s.W.HeroCell };
		void Grip(bool left) { if (left) s.P.F.Left.Grip = 1; else s.P.F.Right.Grip = 1; s.Run(0.3f); s.P.F.Left.Grip = s.P.F.Right.Grip = 0; s.Run(0.3f); }
		s.AimAtCell(3, 1);
		s.P.RightHand = new Vector3(0.2f, 0.4f, 0.3f); s.Run(0.3f); Grip(false);
		Assert.IsEmpty(s.Game.Calls, "no heap: " + s.Log());
		s.W.Heaps.Add(heap); s.P.RightHand = new Vector3(0.2f, 1.1f, 0.3f); s.AimAtCell(3, 1); s.Run(0.3f); Grip(false);
		Assert.IsEmpty(s.Game.Calls, "hip height: " + s.Log());
		s.P.RightHand = new Vector3(0.2f, 0.4f, 0.3f); s.Run(0.3f); Grip(false);
		Assert.AreEqual((1, "pickup"), (s.Game.Calls.Count, s.Game.Calls[0].Kind), s.Log());
		s.W.Heaps.Add(heap); s.Game.Calls.Clear(); s.P.LeftHand = new Vector3(-0.1f, 0.4f, 0.2f); s.Run(0.3f); Grip(true);
		Assert.AreEqual((1, "pickup"), (s.Game.Calls.Count, s.Game.Calls[0].Kind), s.Log());
	}

	// FAILS IF: on a pedestal, where the player stands 0.25 cells higher, either hand at the height that picks up on plain
	// floor does not pick up, or a hand at the hip does. (The weapon hand's ray starts inside the heap here and helps it.)
	[Test] public void PicksUpByHandOnAPedestal([Values(false, true)] bool left) {
		var s = new Session(room);
		s.W.Floor = c => c == s.W.HeroCell ? 0.25f : 0;
		s.W.Heaps.Add(new PickHeap { Cell = s.W.HeroCell });
		void Grip(float height) {
			if (left) s.P.LeftHand = new Vector3(-0.1f, height, 0.2f); else s.P.RightHand = new Vector3(0.2f, height, 0.3f);
			s.P.AimRight = new Vector3(0, 0.3f, 1); s.Run(1);
			if (left) s.P.F.Left.Grip = 1; else s.P.F.Right.Grip = 1;
			s.Run(0.3f); s.P.F.Left.Grip = s.P.F.Right.Grip = 0; s.Run(0.3f);
		}
		Grip(1.1f);
		Assert.IsEmpty(s.Game.Calls, "hip height: " + s.Log());
		Grip(0.4f);
		Assert.AreEqual((1, "pickup"), (s.Game.Calls.Count, s.Game.Calls.Count > 0 ? s.Game.Calls[0].Kind : ""), s.Log());
	}

	// FAILS IF: with a slot chosen on the wheel and A held, losing both controllers at once sends anything, then or later.
	[Test] public void LosingBothControllersUsesNothing() {
		var s = new Session(room);
		s.P.F.Left.Grip = 1; s.Run(0.1f);
		Vector3 p = s.C.Wheel.Centre + s.C.Wheel.Rotation * new Vector3(0, 0.09f, 0);
		s.P.AimLeft = p - s.P.LeftHand; s.Run(0.2f);
		Assert.AreEqual(0, s.C.Wheel.Selected);
		s.P.F.Right.Primary = true; s.Run(0.1f);
		// what the input system reports when a system window takes the focus: all at rest and nothing tracked
		s.P.F.Left.Grip = 0; s.P.F.Right.Primary = false; s.P.Blind = true; s.Run(0.5f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Assert.IsFalse(s.C.Wheel.Open);
		s.P.Blind = false; s.Run(0.5f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
	}

	// FAILS IF: any slot or outer entry of the wheel cannot be chosen with the ray, any slot not with the stick, letting
	// go in the middle does something, or the hero steps because the stick was used on the wheel.
	[Test] public void WheelReachesEverything() {
		for (int k = -1; k < 6 + QuickWheel.Outer.Length + 6; k++) {
			var s = new Session(room);
			bool stick = k >= 6 + QuickWheel.Outer.Length;
			int slot = stick ? k - 6 - QuickWheel.Outer.Length : k;
			s.P.F.Left.Grip = 1; s.Run(0.1f);
			Assert.IsTrue(s.C.Wheel.Open);
			Vector2 at = k < 0 ? Vector2.zero : slot < 6 ? QuickWheel.Place(slot, 6, 0.09f) : QuickWheel.Place(slot - 6, QuickWheel.Outer.Length, 0.18f);
			if (stick) s.P.F.Left.Stick = at.normalized;
			else {
				Vector3 p = s.C.Wheel.Centre + s.C.Wheel.Rotation * new Vector3(at.x, at.y, 0);
				s.P.AimLeft = p - s.P.LeftHand;
			}
			s.Run(0.2f);
			Assert.AreEqual(k < 0 ? -1 : slot, s.C.Wheel.Selected);
			s.P.F.Left.Grip = 0; s.Run(0.5f);
			if (k < 0) Assert.IsEmpty(s.Game.Calls, s.Log());
			else if (slot < 6) Assert.AreEqual((1, "slot", slot), (s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A), s.Log());
			else {
				string want = QuickWheel.Outer[slot - 6].Action;
				if (want == QuickWheel.OpenSettings) Assert.AreEqual(1, s.Ui.Settings);
				else if (want == QuickWheel.OpenControls) Assert.AreEqual(1, s.Ui.Cards);
				else if (want == QuickWheel.OnSelf) Assert.AreEqual((1, "cell", s.W.HeroCell), (s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A), s.Log());
				else if (want == QuickWheel.Recentre) Assert.AreEqual(1, s.Ui.Recentred);
				else Assert.AreEqual((1, want), (s.Game.Calls.Count, s.Game.Calls[0].Name), s.Log());
			}
		}
	}

	delegate void Do(Session s);
	static void Tap(Session s, System.Action<bool> set, float seconds = 0.1f) { set(true); s.Run(seconds); set(false); s.Run(0.5f); }

	// FAILS IF: an action of the original's SPDAction.java has no gesture here and is not listed as belonging to the
	// original's own panels; or a listed gesture sends anything else than what is written beside it.
	[Test] public void EveryActionIsReachable() {
		var gestures = new Dictionary<string, (Do act, string expected)> {
			["wait"] = (s => Tap(s, b => s.P.F.Right.Primary = b), "wait"),
			["examine"] = (s => Tap(s, b => s.P.F.Right.StickClick = b), "examine"),
			["search"] = (s => Tap(s, b => s.P.F.Right.Primary = b, 0.7f), "examine,examine"),
			["inventory"] = (s => Tap(s, b => s.P.F.Left.Primary = b), "inventory"),
			["rest"] = (s => Tap(s, b => s.P.F.Left.Secondary = b), "rest"),
			["back"] = (s => Tap(s, b => s.P.F.Menu = b), "back"),
		};
		foreach (var g in gestures) {
			var s = new Session(room);
			g.Value.act(s);
			var names = s.Game.Calls.FindAll(c => c.Kind != "release").ConvertAll(c => c.Name);
			Assert.AreEqual(g.Value.expected, string.Join(",", names), g.Key);
		}
		var known = new HashSet<string>(gestures.Keys) { "none",
			"inventory_selector", "quickslot_selector",                       // must not be sent: ThePickersThatTrapAreNeverSent
			"n", "ne", "e", "se", "s", "sw", "w", "nw",                       // the stick: HeldStickWalks, StepsAreHeadRelative
			"left_click", "right_click", "middle_click",                      // the triggers; middle only repeats left
			"bag_1", "bag_2", "bag_3", "bag_4", "bag_5",                      // tabs of the bag window, clicked there
			"zoom_in", "zoom_out" };                                          // the 2D camera; the diorama has its own zoom
		for (int i = 1; i <= 6; i++) known.Add("quickslot_" + i);            // the wheel's inner ring
		foreach (var e in QuickWheel.Outer) known.Add(e.Action);              // WheelReachesEverything
		string dir = System.Environment.GetEnvironmentVariable("SPDVR_REPO") ?? Directory.GetCurrentDirectory();
		const string java = "core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/SPDAction.java";
		while (dir != null && !File.Exists(Path.Combine(dir, java))) dir = Path.GetDirectoryName(dir);
		Assert.IsNotNull(dir, "SPDAction.java not found");
		int found = 0;
		foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(dir, java)), "new SPDAction\\(\"(\\w+)\"\\)")) {
			found++;
			Assert.IsTrue(known.Contains(m.Groups[1].Value), "no way to do " + m.Groups[1].Value);
		}
		Assert.Greater(found, 30);
	}

	// FAILS IF: stopping a walk or a rest with trigger, B or stick does not stop it or does anything else (the stick may
	// step afterwards; the trigger sends the cell it points at, or the inert one when it points at nothing); or, when the hero just finishes a step or an attack by himself, opens the menu or moves him.
	[Test] public void InterruptingIsSafe() {
		foreach (string how in new[] { "trigger", "trigger at nothing", "b", "stick" })
			foreach (bool rest in new[] { false, true }) {
				var s = new Session("################", "################", "#@.............#", "################");
				s.Game.StepTime = 0.3f;
				s.Game.HandleCell(Maps.Cell(s.W, 14, 2));
				if (rest) { s.Game.Route.Clear(); s = new Session(Padded(room)); s.Game.TapAction("rest"); }
				s.Run(0.7f); s.Game.Calls.Clear();
				Assert.IsFalse(s.W.Ready);
				if (how == "trigger at nothing") { s.P.AimRight = new Vector3(0, 1, 0.1f); s.Run(0.2f); }
				bool click = how == "trigger";
				int pointed = s.C.View.Cell;
				if (how.StartsWith("trigger")) s.PullTrigger(); else if (how == "b") Tap(s, b => s.P.F.Right.Secondary = b);
				else { s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.1f); s.P.F.Left.Stick = Vector2.zero; }
				Assert.AreEqual(("cell", click ? pointed : s.W.InertCell()), (s.Game.Calls[0].Kind, s.Game.Calls[0].A), how + ": " + s.Log());
				s.Run(0.6f);
				Assert.IsTrue(s.W.Ready, how + " did not stop it");
				Assert.IsFalse(s.W.WindowOpen);
				Assert.LessOrEqual(s.Game.Count(s.Game.Acts), how == "stick" || click ? 1 : 0, s.Log());
			}
		for (int late = -8; late <= 8; late++) {
			var race = new Session(Padded(foe));
			race.Game.BusyUntil = race.P.F.Time + 0.5f + late * Player.Dt;
			race.Run(0.45f);
			int at = race.Game.Hero;
			Tap(race, b => race.P.F.Right.Secondary = b);
			Assert.IsFalse(race.Game.Window, "menu, " + late);
			Assert.AreEqual(at, race.Game.Hero);
			Assert.AreEqual(0, race.Game.Count(race.Game.Acts));
		}
		var idle = new Session(room);
		Tap(idle, b => idle.P.F.Right.Secondary = b);
		Assert.AreEqual(0, idle.Game.Count(c => c.Name == "back"), "B with nothing to go back from");
	}

	// FAILS IF: a trigger pulled on a panel also acts in the dungeon, now or when it is let go outside the panel, or the
	// stick that scrolls a panel also steps or, pushed up or down, turns.
	[Test] public void PanelsKeepTheirInput() {
		var s = new Session(room);
		s.AimAtCell(3, 1); s.Ui.BlocksRight = s.Ui.BlocksLeft = true; s.Ui.Stick = true; s.Run(0.2f);
		float yaw = s.C.Rig.Pose.RigYaw;
		s.P.F.Right.Trigger = s.P.F.Left.Trigger = 1; s.P.F.Left.Stick = new Vector2(1, 0); s.P.F.Right.Stick = new Vector2(0, 1); s.Run(0.2f);
		s.Ui.BlocksRight = s.Ui.BlocksLeft = false; s.Run(0.2f);
		s.P.F.Right.Trigger = s.P.F.Left.Trigger = 0; s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Assert.AreEqual(yaw, s.C.Rig.Pose.RigYaw);
	}

	// FAILS IF: with no window open and the weapon hand on the inventory pane, which scrolls, a sideways push does not turn
	// once per push (snap) or not at all (smooth); a push up or down, straight or slanted, turns or zooms the model; or,
	// with a window open, a sideways push on the panel turns.
	[Test] public void TurningBesideTheInventoryPane([Values(false, true)] bool left, [Values(TurnMode.Snap, TurnMode.Smooth)] TurnMode mode) {
		var s = new Session(room);
		s.Settings.LeftHanded = left; s.Settings.Turn = mode;
		s.Ui.BlocksRight = !left; s.Ui.BlocksLeft = left; s.Ui.Stick = true; s.Run(0.3f);
		float Turned(float x, float y) {
			float Yaw() => s.C.Rig.Pose.RigYaw - s.C.Rig.Pose.RootYaw; // the head turns in the dungeon, the model on the table
			float yaw = Yaw();
			void Set(Vector2 v) { if (left) s.P.F.Left.Stick = v; else s.P.F.Right.Stick = v; }
			Set(new Vector2(x, y)); s.Run(0.4f); Set(Vector2.zero); s.Run(0.2f);
			return Mathf.Abs(Geo.AngleTo(yaw, Yaw()));
		}
		foreach (float x in new[] { 1f, 1f, -1f }) // the second push: the first one was let go
			if (mode == TurnMode.Snap) Assert.AreEqual(s.Settings.SnapDegrees, Turned(x, 0.2f), 0.01f, "sideways " + x); else Assert.Greater(Turned(x, 0.2f), 5, "sideways " + x);
		foreach (float y in new[] { 1f, -1f }) { Assert.AreEqual(0, Turned(0, y), 0.01f, "scrolling"); Assert.AreEqual(0, Turned(0.6f, 0.75f * y), 0.01f, "slanted scrolling"); }

		s.Game.Window = true; s.Run(0.3f);
		Assert.AreEqual(0, Turned(1, 0), 0.01f, "on a window");
		s.Game.Window = false; s.Run(0.3f);

		s.C.Rig.ToggleMode(s.P.F.Time, s.P.F.HeadPosition, s.P.F.HeadRotation, s.Settings); s.Run(1);
		Assert.AreEqual(ViewMode.Diorama, s.C.Rig.Mode);
		float scale = s.C.Rig.Pose.RootScale;
		foreach (float y in new[] { 1f, 1f, -1f }) { Turned(0, y); Assert.AreEqual(scale, s.C.Rig.Pose.RootScale, 1e-6f, "zoomed while scrolling"); }
		Assert.Greater(Turned(1, 0), 5, "the model");
		s.Ui.Stick = false; Turned(0, 1);
		Assert.AreNotEqual(scale, s.C.Rig.Pose.RootScale, "zoom beside the pane");
	}

	// FAILS IF: the cell clicked to stop the hero is walkable or touches anything walkable that was seen (the original
	// would lead him there), on random maps.
	[Test] public void StopCellLeadsNowhere() {
		var r = new System.Random(9);
		int found = 0;
		for (int n = 0; n < 500; n++) {
			var rows = new string[7];
			for (int y = 0; y < 7; y++) { var k = new char[7]; for (int x = 0; x < 7; x++) k[x] = "####?.'"[r.Next(7)]; rows[y] = new string(k); }
			var w = Maps.Make(rows);
			w.HeroCell = 24;
			int c = w.InertCell();
			if (c < 0) continue;
			found++;
			for (int o = 0; o < 49; o++)
				if (o == c || w.Adjacent(o, c)) Assert.IsTrue(o != 24 && rows[o / 7][o % 7] != '.' && rows[o / 7][o % 7] != '\'', string.Join("\n", rows) + " " + c);
		}
		Assert.Greater(found, 100);
	}

	// FAILS IF: with the hands swapped the mirrored gestures send anything different from the right-handed ones, or a
	// button held during the change acts.
	[Test] public void LeftHandedIsAMirror() {
		string Play(bool left) {
			var s = new Session(foe);
			s.P.F.Right.Primary = true; s.Run(0.1f);
			s.Settings.LeftHanded = left; s.Run(0.1f);
			s.P.F.Right.Primary = false; s.Run(0.6f);
			s.Game.Calls.Clear();
			void Set(bool weapon, System.Action<bool, Session> on) { on(left ? !weapon : weapon, s); }
			foreach (bool weapon in new[] { true, false })
				for (int k = 0; k < 5; k++) {
					int key = k;
					void Key(bool right, Session x, bool down) {
						ref HandInput h = ref right ? ref x.P.F.Right : ref x.P.F.Left;
						if (key == 0) h.Primary = down; else if (key == 1) h.Secondary = down; else if (key == 2) h.StickClick = down;
						else if (key == 3) h.Stick = down ? new Vector2(0, -1) : Vector2.zero; else h.Trigger = down ? 1 : 0;
					}
					s.P.AimRight = s.P.AimLeft = new Vector3(0, -0.6f, 0.8f); s.P.LeftHand = s.P.RightHand;
					Set(weapon, (r, x) => Key(r, x, true)); s.Run(0.12f);
					Set(weapon, (r, x) => Key(r, x, false)); s.Run(0.7f);
					s.Game.Window = s.Game.Targeting = s.Game.Examining = false; s.Game.Resting = false; s.Run(0.5f);
				}
			var log = new System.Text.StringBuilder();
			foreach (var c in s.Game.Calls) log.Append(c.Kind + c.Name + c.A + "/" + c.B + " ");
			return log.ToString();
		}
		string right = Play(false);
		Assert.Greater(right.Split(' ').Length, 6, right);
		Assert.AreEqual(right, Play(true));
	}

	// ---------------------------------------------------------------- COVERAGE.md: controls that could lock a player out

	// FAILS IF: a trigger pulled at a cell does not send exactly that cell at once, although the hero seems busy, the last
	// action is unanswered or he rests; or the other trigger does not send it as a right click.
	[Test] public void ClicksAreNeverHeldBack([Values("busy", "unanswered", "resting")] string when, [Values(0, 1)] int button) {
		var s = new Session(room);
		s.AimAtCell(7, 1); s.Run(0.3f);
		if (when == "busy") { s.Game.BusyUntil = s.P.F.Time + 0.9f; s.Run(0.3f); }
		else if (when == "resting") { s.Game.TapAction("rest"); s.Run(0.3f); }
		else { Tap(s, b => s.P.F.Right.Primary = b, 0.05f); s.C.Gate.Sent(s.W, s.P.F.Time); }
		s.Game.Calls.Clear();
		Assert.IsFalse(s.C.Gate.Open(s.W), "the case is not what it says");
		if (button == 0) s.P.F.Right.Trigger = 1; else s.P.F.Left.Trigger = 1;
		s.Frame();
		Assert.AreEqual((1, "cell", Maps.Cell(s.W, 7, 1), button), (s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A, s.Game.Calls[0].B), s.Log());
	}

	// FAILS IF: the hero's own cell cannot be chosen while aiming by the ray at the disc under him, by the wrist's button
	// or, with someone broad right beside him, at all; the disc is not shown then, or is shown when there is no use for
	// it; or the button acts while a window is open.
	[Test] public void OnesOwnCellCanBeChosen() {
		var s = new Session(room);
		int own = s.W.HeroCell;
		s.P.AimRight = new Vector3(0, 0.2f, 1); s.Run(0.3f);
		Assert.AreEqual(0, s.C.View.Self);
		s.Game.Targeting = true; s.Run(0.3f);
		Assert.AreEqual(1, s.C.View.Self);
		Maps.Add(s.W, 60, own + 1, SPDVR.Net.CharKind.Enemy);
		var beside = s.W.Chars[s.W.Chars.Count - 1]; beside.Width = 1.8f; s.W.Chars[s.W.Chars.Count - 1] = beside;
		s.AimAt(s.W.Centre(own) + new Vector3(0.15f, 0, 0)); s.Run(0.3f);
		Assert.AreEqual((2, own), ((int)s.C.View.Self, s.C.View.AimCell));
		s.PullTrigger(); s.Run(0.3f);
		Assert.AreEqual((1, "cell", own), (s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A), s.Log());
		Assert.IsFalse(s.Game.Targeting);
		s = new Session(room); s.Game.Targeting = true; s.Run(0.3f); s.C.AskSelf(); s.Run(0.3f);
		Assert.AreEqual((1, "cell", own), (s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A), "wrist: " + s.Log());
		s = new Session(room); s.Game.Window = true; s.Run(0.3f); s.C.AskSelf(); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, "behind a window: " + s.Log());
	}

	// FAILS IF: aiming begins without a pulse in both hands, View.Asking is not set, or, for any way of giving up, the
	// game still aims half a second later, a window opened, or the stick does not step again after it.
	[Test] public void AimingIsNoTrap([Values("b", "menu", "stick", "a", "x", "y", "b while pulling")] string how) {
		var s = new Session(room);
		s.P.Pulses.Clear();
		s.Game.QuickSlot(0); s.Run(0.4f);
		Assert.IsTrue(s.W.Targeting && s.C.View.Asking);
		Assert.IsTrue(s.P.Pulses.Exists(p => p.hand == Hand.Left) && s.P.Pulses.Exists(p => p.hand == Hand.Right));
		if (how == "b while pulling") { s.AimAtCell(7, 1); s.Run(0.2f); s.P.F.Right.Trigger = 1; s.Run(0.2f); }
		if (how == "stick") { s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.1f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.4f); }
		else Tap(s, b => {
			if (how == "menu") s.P.F.Menu = b; else if (how == "a") s.P.F.Right.Primary = b; else if (how == "x") s.P.F.Left.Primary = b;
			else if (how == "y") s.P.F.Left.Secondary = b; else s.P.F.Right.Secondary = b;
		});
		s.P.F.Right.Trigger = 0; s.Run(0.3f);
		Assert.IsFalse(s.Game.Targeting || s.W.Targeting, s.Log());
		Assert.IsFalse(s.Game.Window, s.Log());
		s.Game.Calls.Clear();
		s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.2f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.2f);
		Assert.AreEqual(1, s.Game.Count(c => c.Kind == "step"), s.Log());
	}

	// FAILS IF: any entry of the wheel, or X pressed for 0.1 to 3 s, sends one of the original's radial menus, which
	// cannot be left without a mouse; or X held does not open the quick bag, or leaves its key down.
	[Test] public void ThePickersThatTrapAreNeverSent() {
		foreach (var e in QuickWheel.Outer) Assert.IsFalse(e.Action.EndsWith("_selector"), e.Label);
		foreach (float held in new[] { 0.1f, 0.4f, 0.6f, 3f }) {
			var s = new Session(room);
			Tap(s, b => s.P.F.Left.Primary = b, held);
			Assert.AreEqual(0, s.Game.Count(c => c.Name.EndsWith("_selector")), s.Log());
			Assert.IsTrue(s.Game.Window);
			Assert.AreEqual(held > 0.5f, s.Game.QuickBag, held + " s");
			Assert.IsEmpty(s.Game.Held);
		}
		var swap = new Session(room);
		swap.P.F.Left.Primary = true; swap.Run(0.1f); swap.Settings.LeftHanded = true; swap.Run(0.1f);
		Assert.IsEmpty(swap.Game.Held, "changing hands left the key down");
	}

	// FAILS IF: A held for 0.5 to 10 s sends anything but the two presses of examine that search, or ever a wait that is
	// held down, which the original takes for resting until healed.
	[Test] public void HoldingAOnlySearches() {
		foreach (float held in new[] { 0.5f, 2f, 10f }) {
			var s = new Session(room);
			Tap(s, b => s.P.F.Right.Primary = b, held);
			Assert.AreEqual("examine,examine", string.Join(",", s.Game.Calls.ConvertAll(c => c.Name)), held + " s");
			Assert.IsFalse(s.Game.Resting);
		}
	}

	static Session Mine(bool pickaxe) {
		var s = new Session("#######", "#######", "#######", "#..@..#", "#.....#", "#######");
		s.W.Mining = true; s.W.PickaxeInHand = pickaxe;
		return s;
	}
	static readonly Vector3 slashFrom = new Vector3(0.5f, 1.4f, 0.3f), slashTo = new Vector3(-0.35f, 1.2f, 0.45f);

	// FAILS IF: rock, ore, crystal or boulder of the mine is not marked as minable, the outermost cells are, or the mark's
	// colour is within 90 (of 441) of another mark's; or a blow at the rock ahead with the pickaxe does not send its cell
	// once; or one sends anything with another weapon, outside the mine, with only the border ahead, or hits rock while
	// an enemy stands there.
	[Test] public void ThePickaxeMines() {
		var s = Mine(true);
		int rock = Maps.Cell(s.W, 3, 2);
		foreach (byte t in new[] { SPDVR.Net.Terrain.WALL, SPDVR.Net.Terrain.WALL_DECO, SPDVR.Net.Terrain.MINE_CRYSTAL, SPDVR.Net.Terrain.MINE_BOULDER }) {
			s.W.Terrain[rock] = t;
			s.AimAtCell(3, 2, 0.5f); s.Run(0.3f);
			Assert.AreEqual((Mark.Mine, rock), (s.C.View.Mark, s.C.View.Cell), "terrain " + t);
		}
		for (int x = 0; x < s.W.Width; x++) Assert.IsFalse(s.W.Mineable(Maps.Cell(s.W, x, 0)) || s.W.Mineable(Maps.Cell(s.W, x, 5)));
		foreach (Mark m in System.Enum.GetValues(typeof(Mark))) {
			if (m == Mark.Mine) continue;
			Color32 a = MarkColors.Of(m), b = MarkColors.Of(Mark.Mine);
			Assert.Greater(new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude, 90, m.ToString());
		}
		s.W.Terrain[rock] = SPDVR.Net.Terrain.WALL;
		s.Move(slashFrom, slashTo, 0.3f);
		Assert.AreEqual((1, "cell", rock), (s.Game.Calls.Count, s.Game.Calls.Count > 0 ? s.Game.Calls[0].Kind : "", s.Game.Calls.Count > 0 ? s.Game.Calls[0].A : -1), s.Log());
		s = Mine(false); s.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(s.Game.Calls, "a sword: " + s.Log());
		s = Mine(true); s.W.Mining = false; s.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(s.Game.Calls, "elsewhere: " + s.Log());
		s = new Session("#######", "#..@..#", "#.....#", "#######"); s.W.Mining = s.W.PickaxeInHand = true;
		s.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(s.Game.Calls, "the border: " + s.Log());
		s = Mine(true); Maps.Set(s.W, rock, SPDVR.Net.Terrain.EMPTY); Maps.Add(s.W, 70, rock, SPDVR.Net.CharKind.Enemy);
		s.Move(slashFrom, slashTo, 0.3f);
		Assert.AreEqual((1, rock), (s.Game.Calls.Count, s.Game.Calls[0].A), "the enemy first: " + s.Log());
	}

	// FAILS IF: a blow with the pickaxe at the crystal spire ahead, a neutral character that the game's list of attackable ones
	// may or may not hold, does not send its cell once; or one sends anything with a sword, outside the mine, from two cells
	// away, or at another neutral character.
	[Test] public void ThePickaxeStrikesTheSpire() {
		Session Start(bool pickaxe, int y, bool spire) {
			var n = Mine(pickaxe);
			int at = Maps.Cell(n.W, 3, y);
			Maps.Set(n.W, Maps.Cell(n.W, 3, 2), SPDVR.Net.Terrain.EMPTY); Maps.Set(n.W, at, SPDVR.Net.Terrain.EMPTY);
			Maps.Add(n.W, 70, at, SPDVR.Net.CharKind.Neutral);
			var c = n.W.Chars[n.W.Chars.Count - 1]; c.Spire = spire; n.W.Chars[n.W.Chars.Count - 1] = c;
			// no rock beside it that could be dug instead
			foreach (int x in new[] { 2, 4 }) Maps.Set(n.W, Maps.Cell(n.W, x, 2), SPDVR.Net.Terrain.EMPTY);
			return n;
		}
		foreach (bool known in new[] { false, true }) {
			var s = Start(true, 2, true); s.W.AttackableKnown = known;
			s.Move(slashFrom, slashTo, 0.3f);
			Assert.AreEqual((1, "cell", Maps.Cell(s.W, 3, 2)), (s.Game.Calls.Count, s.Game.Calls.Count > 0 ? s.Game.Calls[0].Kind : "", s.Game.Calls.Count > 0 ? s.Game.Calls[0].A : -1), s.Log());
		}
		var o = Start(false, 2, true); o.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(o.Game.Calls, "a sword: " + o.Log());
		o = Start(true, 2, true); o.W.Mining = false; o.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(o.Game.Calls, "elsewhere: " + o.Log());
		o = Start(true, 1, true); o.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(o.Game.Calls, "too far: " + o.Log());
		o = Start(true, 2, false); o.Move(slashFrom, slashTo, 0.3f); Assert.IsEmpty(o.Game.Calls, "someone else: " + o.Log());
	}

	// FAILS IF: choosing the same slot again 0.1 s after the game began to aim does not reach the game, which would then
	// take the last target.
	[Test] public void SecondUseAimsByItself() {
		var s = new Session(room);
		void Use() { s.P.F.Left.Stick = new Vector2(0, 1); s.P.F.Left.Grip = 1; s.Run(0.06f); s.P.F.Left.Grip = 0; s.Run(0.03f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.07f); }
		Use();
		Assert.IsTrue(s.W.Targeting, s.Log());
		Use(); s.Run(0.2f);
		Assert.AreEqual((2, 1), (s.Game.Count(c => c.Kind == "slot"), s.Game.AutoAimed), s.Log());
	}

	// FAILS IF: a trigger pulled beside an open window does not send exactly one "back"; one on the window, or within
	// 0.2 s of its opening, sends anything; one that closed a panel of ours also reaches the game; or, while the inventory
	// pane waits for an item, B or a trigger beside it does not send "back" once, or B sends it without that.
	[Test] public void ClicksBesideCloseWindows() {
		Session Open() { var x = new Session(room); x.Ui.ModalOnly = x.Ui.BlocksRight = true; x.AimAtCell(3, 1); x.Game.Window = true; x.Run(0.6f); return x; }
		var s = Open(); s.PullTrigger(); s.Run(0.3f);
		Assert.AreEqual((1, "back"), (s.Game.Calls.Count, s.Game.Calls[0].Name), s.Log());
		Assert.IsFalse(s.Game.Window);
		s = Open(); s.Ui.ModalOnly = false; s.PullTrigger(); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, "on it: " + s.Log());
		s = new Session(room); s.Ui.ModalOnly = s.Ui.BlocksRight = true; s.Game.Window = true; s.Run(0.15f); s.PullTrigger(); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, "just opened: " + s.Log());
		s = Open(); s.Ui.OwnPanel = true; s.PullTrigger(); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, "ours: " + s.Log());
		Assert.IsFalse(s.Ui.OwnPanel);
		foreach (bool choosing in new[] { true, false })
			foreach (bool b in new[] { true, false }) {
				s = new Session(room); s.AimAtCell(3, 1); s.W.ChoosingItem = choosing; s.Run(0.3f);
				if (b) Tap(s, d => s.P.F.Right.Secondary = d); else s.PullTrigger();
				Assert.AreEqual(choosing ? 1 : 0, s.Game.Count(c => c.Name == "back"), s.Log());
				Assert.AreEqual(choosing || b ? 0 : 1, s.Game.Count(c => c.Kind == "cell"), s.Log());
			}
	}

	// FAILS IF: an ability of the weapon that asks for its target is not aimed by a blow at an enemy the game lists, or a
	// blow answers while something is thrown or examined.
	[Test] public void ABlowAimsWeaponAbilities() {
		foreach (AimKind kind in new[] { AimKind.Melee, AimKind.Throw, AimKind.Zap, AimKind.Unknown }) {
			var s = new Session(foe);
			s.W.AttackableKnown = true; s.W.Attackable.Add(10); s.W.Aim = kind;
			s.Game.Targeting = true; s.Run(0.4f);
			s.Move(slashFrom, slashTo, 0.3f);
			Assert.AreEqual(kind == AimKind.Melee ? 1 : 0, s.Game.Count(c => c.Kind == "cell" && c.A == Maps.Cell(s.W, 5, 2)), kind + ": " + s.Log());
			Assert.AreEqual(kind == AimKind.Melee ? 1 : 0, s.Game.Calls.Count, kind + ": " + s.Log());
		}
	}

	// FAILS IF: a row of the controls card, for either hand, names a button that does not do what the row stands for, a
	// row has no check here, or a button of the controller that acts is missing from the card.
	[Test] public void TheCardTellsTheTruth([Values(false, true)] bool left) {
		var used = new HashSet<string>();
		foreach (var row in SPDVR.UI.ControlsText.Rows(left)) {
			var s = new Session(room);
			if (left) { s.Settings.LeftHanded = true; var r = s.P.RightHand; s.P.RightHand = s.P.LeftHand; s.P.LeftHand = r; }
			var down = new Vector3(0, -0.6f, 0.8f);
			s.P.AimRight = s.P.AimLeft = down; s.Run(0.5f); s.Game.Calls.Clear();
			string name = row.Button;
			bool held = name.EndsWith(" held");
			float time = held ? 0.7f : 0.1f;
			// the words on the card, translated into the physical control
			bool rightSide = name.StartsWith("Right");
			void Press(bool on) {
				ref HandInput h = ref rightSide ? ref s.P.F.Right : ref s.P.F.Left;
				string k = name.Replace(" held", "");
				if (k == "A") s.P.F.Right.Primary = on; else if (k == "B") s.P.F.Right.Secondary = on; else if (k == "X") s.P.F.Left.Primary = on;
				else if (k == "Y") s.P.F.Left.Secondary = on; else if (k == "Menu button") s.P.F.Menu = on; else if (k.EndsWith(" trigger")) h.Trigger = on ? 1 : 0; else if (k.EndsWith(" grip")) h.Grip = on ? 1 : 0;
				else if (k.EndsWith(" stick pressed")) h.StickClick = on; else if (k.EndsWith(" stick")) h.Stick = on ? new Vector2(row.Id == "turn" ? 1 : 0, row.Id == "turn" ? 0 : 1) : Vector2.zero;
				else Assert.Fail("not a control: " + name);
			}
			used.Add(name);
			string Names() => string.Join(",", s.Game.Calls.FindAll(c => c.Kind != "release").ConvertAll(c => c.Kind == "action" ? c.Name : c.Kind + c.B));
			switch (row.Id) {
				case "click": Tap(s, Press, time); Assert.AreEqual("cell0", Names(), name); break;
				case "menu": Tap(s, Press, time); Assert.AreEqual("cell1", Names(), name); break;
				case "aim":
					s.Game.Targeting = true; s.Run(0.3f); Press(true); s.Run(time); Assert.IsTrue(s.C.View.AimHeld); Assert.IsEmpty(s.Game.Calls);
					Press(false); s.Run(0.3f); Assert.AreEqual("cell0", Names(), name); break;
				case "cancel": s.Game.Targeting = true; s.Run(0.3f); Tap(s, Press, time); Assert.AreEqual("back", Names(), name); break;
				case "game": Tap(s, Press, time); Assert.AreEqual("back", Names(), name); Assert.IsTrue(s.Game.Window, "the game's menu"); break;
				case "wait": Tap(s, Press, time); Assert.AreEqual("wait", Names(), name); break;
				case "search": Tap(s, Press, time); Assert.AreEqual("examine,examine", Names(), name); break;
				case "examine": Tap(s, Press, time); Assert.AreEqual("examine", Names(), name); break;
				case "inventory": Tap(s, Press, time); Assert.AreEqual("inventory", Names(), name); Assert.IsFalse(s.Game.QuickBag); break;
				case "bag": Tap(s, Press, time); Assert.IsTrue(s.Game.QuickBag, name); break;
				case "rest": Tap(s, Press, time); Assert.AreEqual("rest", Names(), name); break;
				case "step": Tap(s, Press, time); StringAssert.StartsWith("step", Names(), name); break;
				case "turn": { float yaw = s.C.Rig.Pose.RigYaw; Tap(s, Press, time); Assert.AreNotEqual(yaw, s.C.Rig.Pose.RigYaw, name); Assert.IsEmpty(s.Game.Calls); break; }
				case "zoom": {
					s.C.Rig.ToggleMode(s.P.F.Time, s.P.F.HeadPosition, s.P.F.HeadRotation, s.Settings); s.Run(1);
					float size = s.C.Rig.Pose.RootScale; Tap(s, Press, time); Assert.Greater(s.C.Rig.Pose.RootScale, size, name); Assert.IsEmpty(s.Game.Calls); break;
				}
				case "view": Tap(s, Press, time); s.Run(0.5f); Assert.AreEqual(ViewMode.Diorama, s.C.Rig.Mode, name); break;
				case "wheel": Press(true); s.Run(time); Assert.IsTrue(s.C.Wheel.Open, name); break;
				case "assign":
					StringAssert.StartsWith(left ? "Right trigger" : "Left trigger", name);
					if (left) { s.P.F.Right.Grip = 1; s.P.F.Right.Stick = new Vector2(0, 1); } else { s.P.F.Left.Grip = 1; s.P.F.Left.Stick = new Vector2(0, 1); }
					s.Run(0.2f); if (left) s.P.F.Right.Trigger = 1; else s.P.F.Left.Trigger = 1;
					s.Run(0.2f); Assert.AreEqual("slot1", Names(), name); break;
				case "swing":
					Maps.Add(s.W, 80, Maps.Cell(s.W, 5, 2), SPDVR.Net.CharKind.Enemy);
					var rest = left ? s.P.LeftHand : s.P.RightHand;
					void Hand(Vector3 p) { if (left) s.P.LeftHand = p; else s.P.RightHand = p; }
					s.Run(0.4f, t => Hand(Vector3.Lerp(rest, slashFrom, t))); s.Run(0.2f); s.Run(0.3f, t => Hand(Vector3.Lerp(slashFrom, slashTo, Player.Ease(t)))); s.Run(0.3f);
					Assert.AreEqual("cell0", Names(), name); Assert.AreEqual(Maps.Cell(s.W, 5, 2), s.Game.Calls[0].A); break;
				case "pickup":
					s.W.Heaps.Add(new PickHeap { Cell = s.W.HeroCell }); s.P.RightHand = s.P.LeftHand = new Vector3(0, 0.4f, 0.25f); s.Run(0.3f);
					s.P.F.Right.Grip = 1; s.Run(0.2f); s.P.F.Right.Grip = 0; s.Run(0.2f); Assert.AreEqual("pickup0", Names(), name); break;
				case "self": s.C.AskSelf(); s.Run(0.2f); Assert.AreEqual(s.W.HeroCell, s.Game.Calls[0].A, name); break;
				default: Assert.Fail("no check for the row " + row.Id); break;
			}
		}
		foreach (string k in new[] { "A", "B", "X", "Y", "Menu button" }) Assert.IsTrue(used.Contains(k), "the card does not tell about " + k);
		foreach (string side in new[] { "Left", "Right" }) foreach (string k in new[] { " trigger", " stick", " stick pressed" }) Assert.IsTrue(used.Contains(side + k), side + k);
	}

	// FAILS IF: in four minutes of random button mashing, stick pushing, arm waving and windows opening by themselves,
	// even one action is sent while a window is open, the hero is busy or the last action is unanswered (clicks with a
	// trigger or the wheel aside, which only a window holds back); or two actions in one frame; or more actions than there were
	// gestures (presses, releases, blows; held-stick steps aside), or more clicks than changes of triggers and grips.
	[Test] public void MashingNeverBreaksTheTurn([Values(1, 2, 3)] int seed) {
		var s = new Session("############", "#..e....h..#", "#.....^....#", "#...@..e...#", "#..n.....L.#", "#.....>....#", "############");
		var r = new System.Random(seed);
		s.W.Heaps.Add(new PickHeap { Cell = s.W.HeroCell });
		float lastAct = -10; bool sawBusy = true; int perFrame = 0, lastHero = -1, acts = 0, gestures = 0, steps = 0, clicks = 0, pulls = 0; bool pulled = false, let = false, lastAiming = false;
		s.Game.OnCall = c => {
			if (!s.Game.Acts(c) || c.Window && c.Name == "inventory") return; // the bag's button also closes the bag
			string what = $"{c.Time:0.00} {c.Kind} {c.Name} {c.A}";
			Assert.IsFalse(c.Window, "window open: " + what);
			Assert.IsFalse(c.Name.EndsWith("_selector"), what);
			if (c.Kind == "cell" && (pulled || let && c.A == c.SeenHero)) { // let: "On myself" on the wheel is a click too
				 clicks++; lastAct = c.Time; sawBusy = false; lastHero = c.SeenHero; lastAiming = c.Targeting; return; }
			Assert.IsTrue(c.SeenReady, "hero busy: " + what);
			bool search = c.Name == "examine" && s.Game.Calls.Count > 1 && s.Game.Calls[s.Game.Calls.Count - 2].Name == "examine"
				&& s.Game.Calls[s.Game.Calls.Count - 2].Time == c.Time; // searching is the one action that takes two presses
			if (search) return;
			Assert.AreEqual(1, ++perFrame, "two in one frame: " + what);
			Assert.IsTrue(sawBusy || c.SeenHero != lastHero || c.Time - lastAct >= ActionGate.NoReaction - 0.001f, "unanswered: " + what);
			lastAct = c.Time; sawBusy = false; lastHero = c.SeenHero; lastAiming = c.Targeting;
			if (c.Kind == "step") steps++; else acts++;
		};
		Vector3 rest = s.P.RightHand, from = rest, to = rest; float moveT = 1, moveTime = 1;
		bool Flip(bool held) { bool now = r.NextDouble() < (held ? 0.08 : 0.008) ? !held : held; if (now != held) gestures++; return now; }
		for (int i = 0; i < 72 * 240; i++) {
			var f = s.P.F;
			float rightWas = f.Right.Trigger, leftWas = f.Left.Trigger, gripsWere = f.Left.Grip + 2 * f.Right.Grip;
			f.Right.Trigger = Flip(f.Right.Trigger > 0) ? 1 : 0; f.Left.Trigger = Flip(f.Left.Trigger > 0) ? 1 : 0;
			pulled = rightWas != f.Right.Trigger || leftWas != f.Left.Trigger;
			if (rightWas != f.Right.Trigger) pulls++;
			if (leftWas != f.Left.Trigger) pulls++;
			f.Right.Grip = Flip(f.Right.Grip > 0) ? 1 : 0; f.Left.Grip = Flip(f.Left.Grip > 0) ? 1 : 0;
			let = gripsWere != f.Left.Grip + 2 * f.Right.Grip;
			if (let) pulls++;
			f.Right.Primary = Flip(f.Right.Primary); f.Right.Secondary = Flip(f.Right.Secondary); f.Left.Primary = Flip(f.Left.Primary);
			f.Left.Secondary = Flip(f.Left.Secondary); f.Right.StickClick = Flip(f.Right.StickClick); f.Left.StickClick = Flip(f.Left.StickClick);
			f.Menu = Flip(f.Menu);
			if (r.Next(40) == 0) f.Left.Stick = r.Next(2) == 0 ? Vector2.zero : new Vector2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1);
			if (r.Next(60) == 0) f.Right.Stick = r.Next(2) == 0 ? Vector2.zero : new Vector2((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 2 - 1);
			if (r.Next(30) == 0) { s.P.AimRight = new Vector3((float)r.NextDouble() * 2 - 1, -(float)r.NextDouble(), 0.6f); s.P.AimLeft = new Vector3((float)r.NextDouble() - 0.5f, (float)r.NextDouble() - 0.5f, 1); }
			moveT += Player.Dt / moveTime;
			if (moveT >= 1) {
				from = s.P.RightHand; moveT = 0; moveTime = 0.2f + (float)r.NextDouble() * 0.6f; gestures++;
				to = new Vector3((float)r.NextDouble() * 1.2f - 0.6f, 0.4f + (float)r.NextDouble() * 1.4f, 0.1f + (float)r.NextDouble() * 0.6f);
			}
			s.P.RightHand = Vector3.Lerp(from, to, Player.Ease(moveT));
			s.P.HeadYaw += (float)r.NextDouble() * 4 - 2;
			if (r.Next(500) == 0) s.Game.Window = true;
			if (s.Game.Window && r.Next(150) == 0) s.Game.Window = false;
			if (r.Next(700) == 0) s.Ui.BlocksRight = !s.Ui.BlocksRight;
			if (r.Next(900) == 0) s.Settings.LeftHanded = !s.Settings.LeftHanded;
			perFrame = 0;
			s.Frame();
			if (!s.W.Ready || s.W.Targeting != lastAiming) sawBusy = true; // asking for a cell is an answer too
		}
		Assert.LessOrEqual(acts, gestures);
		Assert.LessOrEqual(clicks, pulls);
		Assert.Greater(clicks, 20);
		Assert.Greater(acts, 100, "hardly anything happened: the test proves nothing");
		Assert.Greater(steps, 20);
	}

	// FAILS IF: anything reaches the game when the headset's menu takes the controllers away (untracked, all buttons read as
	// let go) while a slot of the wheel is chosen, A is held for less than a search, or the trigger is held to aim; when
	// they come back with the button still down; or when it is let go then. Or if afterwards a new press does nothing.
	[Test] public void LosingTheControllersUsesNothing([Values("wheel", "a", "trigger")] string what) {
		var s = new Session(room);
		void Press(bool on) {
			if (what == "wheel") { s.P.F.Left.Grip = on ? 1 : 0; s.P.F.Left.Stick = on ? new Vector2(0, 1) : Vector2.zero; }
			else if (what == "a") s.P.F.Right.Primary = on;
			else s.P.F.Right.Trigger = on ? 1 : 0;
		}
		if (what == "trigger") { s.Game.Targeting = true; s.AimAtCell(5, 1); s.Run(0.3f); }
		Press(true); s.Run(0.25f);
		if (what == "wheel") Assert.GreaterOrEqual(s.C.Wheel.Selected, 0, "nothing is chosen: the test proves nothing");
		if (what == "trigger") Assert.IsTrue(s.C.View.AimHeld, "does not aim: the test proves nothing");
		Assert.IsEmpty(s.Game.Calls, s.Log());
		s.P.Blind = true; Press(false); s.Run(0.5f);
		Assert.IsEmpty(s.Game.Calls, "lost: " + s.Log());
		Assert.IsFalse(s.C.Wheel.Open);
		s.P.Blind = false; Press(true); s.Run(0.25f);
		Press(false); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, "back: " + s.Log());
		Press(true); s.Run(0.25f); Press(false); s.Run(0.3f);
		Assert.AreEqual(1, s.Game.Calls.Count, "a new press: " + s.Log());
	}
}
}
