// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Net;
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

	// FAILS IF: the trigger pulled on an enemy does not say that it was pointed at, so that the game cannot ask about the wand in
	// the hand; or one pulled on a friend does. (Blows and the floor: the tests below want plain clicks there.)
	[Test] public void OnlyTheTriggerAtAnEnemyAsksAboutTheWand([Values(CharKind.Enemy, CharKind.Neutral, CharKind.Ally)] CharKind kind) {
		var s = new Session(foe);
		for (int i = 0; i < s.W.Chars.Count; i++) { var c = s.W.Chars[i]; if (c.Id != s.W.HeroId) { c.Kind = kind; s.W.Chars[i] = c; } }
		s.AimAtCell(5, 2, 0.4f); s.Run(0.3f); s.PullTrigger();
		Assert.AreEqual((1, "cell", Maps.Cell(s.W, 5, 2), kind == CharKind.Enemy ? InteractionController.Pointed : 0),
			(s.Game.Calls.Count, s.Game.Calls[0].Kind, s.Game.Calls[0].A, s.Game.Calls[0].B), s.Log());
	}

	// FAILS IF: B, while the wand waits for the second pull, opens the menu, does nothing, or clicks anywhere near the hero.
	[Test] public void BackEndsTheQuestionOfTheWand() {
		var s = new Session(foe);
		s.W.WandAsks = true; s.Run(0.2f);
		s.P.F.Right.Secondary = true; s.Run(0.1f); s.P.F.Right.Secondary = false; s.Run(0.2f);
		Assert.AreEqual(1, s.Game.Calls.Count, s.Log());
		int inert = s.W.InertCell();
		Assert.AreEqual(inert >= 0 ? ("cell", inert, 0) : ("action", 0, 0), (s.Game.Calls[0].Kind, s.Game.Calls[0].A, s.Game.Calls[0].B), s.Log());
	}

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

	// FAILS IF: a blow does not attack the adjacent enemy's cell exactly once, for either hand, with the grip closed since 1 s
	// (which examines: that must have ended first, or the game would examine the enemy), closed 0.15 or 0.05 s before the
	// blow, in the middle of it or 0.1 s after it; if any but the first two examines at all; if something is still being
	// examined at the end; if the second blow with the grip still held does not attack; or if a blow with the grip held
	// attacks in the diorama.
	[Test] public void SwingAttacksWhileGripping([Values(false, true)] bool left) {
		Vector3 Side(float x, float y, float z) => new Vector3(left ? -x : x, y, z);
		Vector3 a = Side(0.5f, 1.4f, 0.3f), b = Side(-0.35f, 1.2f, 0.45f);
		Session Start() { var n = new Session(foe); n.Settings.LeftHanded = left; n.Run(0.3f); n.Game.Calls.Clear(); return n; }
		void Grip(Session s, bool on) { if (left) s.P.F.Left.Grip = on ? 1 : 0; else s.P.F.Right.Grip = on ? 1 : 0; }
		void Hand(Session s, Vector3 to, float seconds, System.Action<float> each = null) {
			Vector3 from = left ? s.P.LeftHand : s.P.RightHand;
			s.Run(seconds, t => { Vector3 p = Vector3.Lerp(from, to, Player.Ease(t)); if (left) s.P.LeftHand = p; else s.P.RightHand = p; each?.Invoke(t); });
		}
		void Blow(Session s, System.Action<float> each = null) { Hand(s, b, 0.3f, each); s.Run(0.8f); }
		void OneAttack(Session s, string when, bool mayExamine) {
			Assert.AreEqual(1, s.Game.Count(c => c.Kind == "cell"), when + ": " + s.Log());
			Assert.IsTrue(s.Game.Calls.Exists(c => c.Kind == "cell" && c.A == Maps.Cell(s.W, 5, 2) && c.B == 0 && !c.Targeting), when + ": " + s.Log());
			if (!mayExamine) Assert.AreEqual(1, s.Game.Calls.Count, when + ": " + s.Log());
			Assert.IsFalse(s.Game.Targeting || s.Game.Window, when + " leaves it examining: " + s.Log());
			s.Game.Calls.Clear();
		}
		foreach (float before in new[] { 1f, 0.15f, 0.05f }) {
			var s1 = Start(); Hand(s1, a, 1.5f); s1.Run(0.5f); Grip(s1, true); s1.Run(before); Blow(s1); OneAttack(s1, before + " s before", before > 0.1f);
			Hand(s1, a, 1.5f); s1.Run(0.5f); Blow(s1); OneAttack(s1, "still held, second blow", false);
		}
		var s2 = Start(); Hand(s2, a, 1.5f); s2.Run(0.5f); Blow(s2, t => { if (t > 0.3f) Grip(s2, true); }); OneAttack(s2, "closed during the blow", false);
		var s3 = Start(); Hand(s3, a, 1.5f); s3.Run(0.5f); Hand(s3, b, 0.3f); s3.Run(0.1f); Grip(s3, true); s3.Run(0.8f); OneAttack(s3, "closed after the blow", false);

		var s4 = Start(); s4.C.Rig.ToggleMode(s4.P.F.Time, s4.P.Head, s4.P.F.HeadRotation, s4.Settings); s4.Run(0.6f);
		Assert.AreEqual(ViewMode.Diorama, s4.C.Rig.Mode);
		Grip(s4, true); Hand(s4, a, 1.5f); Blow(s4);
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

	// FAILS IF: the trigger, pointed at one's own feet with something lying there, on plain floor or a pedestal and with either
	// hand, does not send exactly one click on the hero's cell, for which Hero.handle picks up; or if a grip
	// that closes near the floor picks anything up, or the other one does not wait.
	[Test] public void TheTriggerPicksUpAndTheGripsDoNot([Values(false, true)] bool left, [Values(0f, 0.25f)] float pedestal) {
		var s = new Session(room);
		s.Settings.LeftHanded = left;
		s.W.Floor = c => c == s.W.HeroCell ? pedestal : 0;
		s.W.Heaps.Add(new PickHeap { Cell = s.W.HeroCell }); s.Run(1);
		ref HandInput weapon = ref left ? ref s.P.F.Left : ref s.P.F.Right;
		ref HandInput off = ref left ? ref s.P.F.Right : ref s.P.F.Left;
		Vector3 feet = s.C.Rig.Pose.WorldToTracking(s.C.Rig.Pose.RootToWorld(s.W.Ground(s.W.HeroCell) + new Vector3(0.1f, 0, 0.1f)));
		s.P.AimRight = feet - s.P.RightHand; s.P.AimLeft = feet - s.P.LeftHand; s.Run(0.3f);
		weapon.Trigger = 1; s.Run(0.1f); weapon.Trigger = 0; s.Run(0.3f);
		Assert.AreEqual((1, "cell", s.W.HeroCell, 0), (s.Game.Calls.Count, s.Game.Calls.Count > 0 ? s.Game.Calls[0].Kind : "", s.Game.Calls[0].A, s.Game.Calls[0].B), s.Log());
		s.Game.Calls.Clear();
		s.P.RightHand = new Vector3(0.2f, 0.4f, 0.3f); s.P.LeftHand = new Vector3(-0.1f, 0.4f, 0.2f); s.Run(0.6f);
		off.Grip = 1; s.Run(0.1f); off.Grip = 0; s.Run(0.3f);
		Assert.AreEqual("rest", Names(s), "near the floor"); s.Game.Calls.Clear();
		weapon.Grip = 1; s.Run(0.3f); weapon.Grip = 0; s.Run(0.3f);
		Assert.AreEqual(0, s.Game.Count(c => c.Kind == "pickup" || c.Name == "tag_loot"), s.Log());
	}

	// ---------------------------------------------------------------- examining with the weapon hand's grip

	static void Grip(Session s, float value, float seconds = 0) { if (s.Settings.LeftHanded) s.P.F.Left.Grip = value; else s.P.F.Right.Grip = value; if (seconds > 0) s.Run(seconds); }
	static string Names(Session s) => string.Join(",", s.Game.Calls.ConvertAll(c => c.Kind == "action" ? c.Name : c.Kind + c.A + "/" + c.B));

	// FAILS IF: a squeeze, short or held for 2 s, does not send "examine" once; the next one does not end it with one "back"; or
	// a hand that holds the controller loosely (0.65 of the way, trembling) sends anything.
	[Test] public void TheGripExamines([Values(false, true)] bool left, [Values(0.06f, 2f)] float held) {
		var s = new Session(room); s.Settings.LeftHanded = left; s.Run(0.3f); s.Game.Calls.Clear();
		for (int i = 0; i < 40; i++) Grip(s, i % 2 == 0 ? 0.65f : 0.2f, 0.05f);
		Assert.IsEmpty(s.Game.Calls, "held loosely: " + s.Log());
		Grip(s, 0, 0.1f);
		Grip(s, 1, held); Grip(s, 0, 0.4f);
		Assert.AreEqual("examine", Names(s));
		Assert.IsTrue(s.C.View.Examining);
		Grip(s, 1, held); Grip(s, 0, 0.4f);
		Assert.AreEqual("examine,back", Names(s));
		Assert.IsFalse(s.Game.Targeting || s.Game.Window);
	}

	// FAILS IF: a squeeze sends anything while an item is aimed (throwing closes the hand), with the trigger held or not, while
	// a window is open or the wheel is; or, while he walks, does anything but stop him.
	[Test] public void ASqueezeAtTheWrongMomentIsNothing([Values("aiming", "throwing", "window", "wheel", "walking")] string when) {
		var s = new Session("################", "################", "#@.............#", "################");
		if (when == "aiming" || when == "throwing") s.Game.Targeting = true;
		if (when == "window") s.Game.Window = true;
		if (when == "wheel") { s.Run(0.3f); Press(s, true); s.Run(0.1f); Press(s, false); }
		if (when == "walking") { s.Game.StepTime = 0.3f; s.Game.HandleCell(Maps.Cell(s.W, 14, 2)); }
		s.Run(0.7f); s.Game.Calls.Clear();
		if (when == "throwing") { s.P.F.Right.Trigger = 1; s.Run(0.2f); }
		Grip(s, 1, 0.3f); Grip(s, 0, 0.3f);
		if (when == "walking") Assert.AreEqual("cell" + s.W.InertCell() + "/0", Names(s)); else Assert.IsEmpty(s.Game.Calls, s.Log());
		if (when == "aiming" || when == "throwing") Assert.IsTrue(s.Game.Targeting);
	}

	// FAILS IF: on the tabletop a quick squeeze of a still hand does not send "examine" once, and only when it is let go, moves
	// the model, or a second one does not end it; or one that is held for 0.5 s, moves 6 cm or is joined by the other grip sends
	// anything, or the moving ones do not take the model along.
	[Test] public void OnTheTabletopAQuickSqueezeExamines([Values(false, true)] bool left) {
		Session Start() {
			var n = new Session(room); n.Settings.LeftHanded = left; n.Run(0.3f);
			n.C.Rig.ToggleMode(n.P.F.Time, n.P.Head, n.P.F.HeadRotation, n.Settings); n.Run(1); n.Game.Calls.Clear();
			Assert.AreEqual(ViewMode.Diorama, n.C.Rig.Mode);
			return n;
		}
		var s = Start(); Vector3 at = s.C.Rig.Pose.RootPosition;
		Grip(s, 1, 0.12f); Assert.IsEmpty(s.Game.Calls, "before it was let go: " + s.Log());
		Grip(s, 0, 0.4f); Assert.AreEqual("examine", Names(s));
		Assert.Less((s.C.Rig.Pose.RootPosition - at).magnitude, 1e-4f, "the model moved");
		Grip(s, 1, 0.12f); Grip(s, 0, 0.4f); Assert.AreEqual("examine,back", Names(s));

		s = Start(); Grip(s, 1, 0.5f); Grip(s, 0, 0.4f); Assert.IsEmpty(s.Game.Calls, "held: " + s.Log());
		foreach (float time in new[] { 0.15f, 1f }) {
			s = Start(); at = s.C.Rig.Pose.RootPosition;
			Vector3 from = left ? s.P.LeftHand : s.P.RightHand;
			Grip(s, 1); s.Run(time, t => { Vector3 p = from + new Vector3(0.06f * t, 0, 0); if (left) s.P.LeftHand = p; else s.P.RightHand = p; }); Grip(s, 0, 0.4f);
			Assert.IsEmpty(s.Game.Calls, "dragged: " + s.Log());
			Assert.Greater(s.C.Rig.Pose.RootPosition.x - at.x, 0.03f, "the model stayed, " + time + " s");
		}
		s = Start(); float size = s.C.Rig.Pose.RootScale;
		Grip(s, 1, 0.03f); if (left) s.P.F.Right.Grip = 1; else s.P.F.Left.Grip = 1;
		Vector3 r = s.P.RightHand; s.Run(0.12f, t => s.P.RightHand = r + new Vector3(0.1f * t, 0, 0));
		Grip(s, 0); s.P.F.Left.Grip = s.P.F.Right.Grip = 0; s.Run(0.4f);
		Assert.IsEmpty(s.Game.Calls, "both hands: " + s.Log());
		Assert.Greater(s.C.Rig.Pose.RootScale, size, "both hands did not stretch it");
	}

	// ---------------------------------------------------------------- the quickslots on the weapon hand's stick

	static void Press(Session s, bool on) { if (s.Settings.LeftHanded) s.P.F.Left.StickClick = on; else s.P.F.Right.StickClick = on; }
	static void Tilt(Session s, Vector2 v) { if (s.Settings.LeftHanded) s.P.F.Left.Stick = v; else s.P.F.Right.Stick = v; }
	static Vector2 Toward(float degrees, float push = 1) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * push; }
	static Session Armed(bool left = false, params string[] rows) { var s = new Session(rows.Length > 0 ? rows : room); s.Settings.LeftHanded = left; s.Run(0.3f); s.Game.Calls.Clear(); return s; }

	// FAILS IF: for either hand, a tilt anywhere within 24 degrees of a slot's middle does not choose that slot, clockwise from the
	// top, and letting the stick go back does not use it exactly once (a plain use, not an assignment), whether the press was let go
	// before or is still held; or something is sent before that, the view turns, or the wheel stays open.
	[Test] public void TheStickUsesEachSlot([Values(false, true)] bool left, [Values(false, true)] bool heldIn) {
		for (int slot = 0; slot < 6; slot++)
			foreach (float off in new[] { -24f, 0, 24f }) {
				var s = Armed(left);
				float yaw = s.C.Rig.Pose.RigYaw;
				Press(s, true); s.Run(0.1f);
				if (!heldIn) { Press(s, false); s.Run(1); }
				Assert.IsTrue(s.C.Wheel.Open);
				Tilt(s, Toward(slot * 60 + off)); s.Run(0.2f);
				Assert.AreEqual(slot, s.C.Wheel.Selected);
				Assert.IsEmpty(s.Game.Calls, "while it is tilted: " + s.Log());
				Tilt(s, Vector2.zero); s.Run(0.3f); Press(s, false); s.Run(0.3f);
				Assert.AreEqual("slot" + slot + "/0", Names(s));
				Assert.AreEqual(yaw, s.C.Rig.Pose.RigYaw, 0.01f, "turned");
				Assert.IsFalse(s.C.Wheel.Open);
			}
	}

	// FAILS IF: a stick that passes through the middle for 14 or 28 ms on its way to another slot uses the first one, or the second
	// is not used once when the stick is let go; or a slot is used only after more than 0.15 s.
	[Test] public void PassingTheMiddleUsesNothing([Values(1, 2)] int frames) {
		var s = Armed();
		Press(s, true); s.Run(0.1f); Press(s, false); Tilt(s, Toward(120)); s.Run(0.2f);
		Tilt(s, Vector2.zero); for (int i = 0; i < frames; i++) s.Frame();
		Tilt(s, Toward(300)); s.Run(0.2f);
		Assert.IsEmpty(s.Game.Calls, "early: " + s.Log());
		Assert.AreEqual(5, s.C.Wheel.Selected);
		Tilt(s, Vector2.zero); s.Run(0.15f);
		Assert.AreEqual("slot5/0", Names(s));
	}

	// FAILS IF: anything is sent when the stick is pressed without a tilt, short or long, or together with a push that was there
	// already; or the wheel does not stay open then, or another press does not close it. If it opens in the middle of a turn of
	// 0.3 s, or while a window is open or a throw is being aimed. Or if, tilted, it sends anything or stays open
	// when B or the menu button is pressed, a window opens, the controllers are lost, or only that one is.
	[Test] public void TheStickUsesNothingByAccident([Values("short", "long", "pushed", "turning", "b", "menu", "window comes", "lost", "one lost", "window", "aiming")] string how) {
		var s = Armed();
		if (how == "window") { s.Game.Window = true; s.Run(0.3f); }
		if (how == "aiming") { s.Game.Targeting = true; s.AimAtCell(7, 1); s.Run(0.3f); s.P.F.Right.Trigger = 1; s.Run(0.2f); }
		if (how == "pushed" || how == "turning") { Tilt(s, Toward(90)); s.Run(how == "pushed" ? 0.1f : 0.3f); }
		Press(s, true); s.Run(how == "short" ? 0.05f : 0.3f); Press(s, false); s.Run(0.2f);
		bool refused = how == "window" || how == "aiming" || how == "turning", stays = how == "short" || how == "long" || how == "pushed";
		Assert.AreEqual(!refused, s.C.Wheel.Open, "the wheel");
		if (stays) {
			Tilt(s, Vector2.zero); s.Run(1); Assert.IsTrue(s.C.Wheel.Open, "gone by itself");
			Press(s, true); s.Run(0.1f); Press(s, false); s.Run(0.3f);
		} else if (how != "turning") { Tilt(s, Toward(60)); s.Run(0.2f); if (!refused) Assert.AreEqual(1, s.C.Wheel.Selected); }
		if (how == "b") Tap(s, b => s.P.F.Right.Secondary = b);
		if (how == "menu") Tap(s, b => s.P.F.Menu = b);
		if (how == "window comes") { s.Game.Window = true; s.Run(0.3f); s.Game.Window = false; s.Run(0.3f); }
		if (how == "lost") { s.P.Blind = true; Tilt(s, Vector2.zero); s.Run(0.3f); s.P.Blind = false; s.Run(0.3f); }
		if (how == "one lost") { var f = s.P.Next(); f.Right.Tracked = false; f.Right.Stick = Vector2.zero; s.Game.Advance(f.Time); s.C.Tick(f, s.W, s.Ui); s.Run(0.3f); }
		Tilt(s, Vector2.zero); s.Run(0.3f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Assert.IsFalse(s.C.Wheel.Open);
	}

	// FAILS IF: with the menu or the settings open the walking stick does not step, or the other one does not turn, also when the
	// hands point at the window; or a step closes it, or anything else gets through (a wait, a slot, a blow). Or if any other window lets a step through.
	[Test] public void TheMenuLetsHimWalk([Values(false, true)] bool menu, [Values(false, true)] bool onIt) {
		var s = Armed();
		s.Game.Menu = menu; s.Game.Window = true; s.Ui.BlocksRight = s.Ui.BlocksLeft = s.Ui.Stick = onIt; s.Run(0.3f);
		int cell = s.W.HeroCell; float yaw = s.C.Rig.Pose.RigYaw;
		s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.1f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.5f);
		Assert.AreEqual(menu, s.W.HeroCell != cell, s.Log());
		Assert.AreEqual(menu ? 1 : 0, s.Game.Count(c => c.Kind == "step"), s.Log());
		Tilt(s, new Vector2(1, 0)); s.Run(0.2f); Tilt(s, Vector2.zero); s.Run(0.2f);
		Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, s.C.Rig.Pose.RigYaw)), 10, "did not turn");
		Press(s, true); s.Run(0.1f); Press(s, false); Tilt(s, Toward(60)); s.Run(0.2f); Tilt(s, Vector2.zero); s.Run(0.2f);
		Assert.AreEqual(menu ? 1 : 0, s.Game.Calls.Count, s.Log());
		Assert.IsTrue(s.Game.Window);
	}

	// FAILS IF: while the item wheel is open the other grip or trigger does anything.
	[Test] public void TheOtherHandLeavesTheItemWheelAlone() {
		var s = Armed();
		Press(s, true); s.Run(0.1f); Tilt(s, Toward(60)); s.Run(0.1f);
		s.P.F.Left.Grip = 1; s.Run(0.2f); s.P.F.Left.Trigger = 1; s.Run(0.2f);
		Assert.IsTrue(s.C.Wheel.Open && s.C.Wheel.Selected == 1);
		s.P.F.Left.Grip = s.P.F.Left.Trigger = 0; s.Run(0.2f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Press(s, false); Tilt(s, Vector2.zero); s.Run(0.3f);
		Assert.AreEqual("slot1/0", Names(s));
	}

	// FAILS IF: with the stick pressed in, a tilt turns the view (snap or smooth) or zooms the model; it does before
	// the wheel was closed and the stick back in the middle; or it does not after that.
	[Test] public void APressedStickDoesNotTurn([Values(TurnMode.Snap, TurnMode.Smooth)] TurnMode mode, [Values(false, true)] bool table) {
		var s = Armed(); s.Settings.Turn = mode;
		if (table) { s.C.Rig.ToggleMode(s.P.F.Time, s.P.Head, s.P.F.HeadRotation, s.Settings); s.Run(1); }
		(float, float, float) View() => (s.C.Rig.Pose.RigYaw, s.C.Rig.Pose.RootYaw, s.C.Rig.Pose.RootScale);
		var before = View();
		Press(s, true); s.Run(0.1f);
		foreach (float a in new[] { 90f, 0f, 270f, 180f }) { Tilt(s, Toward(a)); s.Run(0.2f); Assert.AreEqual(before, View(), "pressed in, " + a); }
		Press(s, false);
		foreach (float a in new[] { 180f, 90f }) { Tilt(s, Toward(a)); s.Run(0.3f); Assert.AreEqual(before, View(), "still tilted, " + a); }
		Tilt(s, Vector2.zero); s.Run(0.3f); Assert.IsFalse(s.C.Wheel.Open);
		if (s.W.Targeting) Tap(s, b => s.P.F.Right.Secondary = b);
		Tilt(s, Toward(90)); s.Run(0.2f);
		Assert.AreNotEqual(before, View(), "never turns again");
	}

	// FAILS IF: pressed while he walks or rests, it does not stop him with one harmless click, or does not open; if what is let go
	// while he is busy is sent all the same; or if it is not sent once he is ready.
	[Test] public void TheStickWhileTheHeroIsBusy([Values(false, true)] bool rest) {
		var s = Armed(false, "################", "################", "#@.............#", "################");
		if (rest) { s = Armed(false, Padded(room)); s.Game.TapAction("rest"); } else { s.Game.StepTime = 0.3f; s.Game.HandleCell(Maps.Cell(s.W, 14, 2)); }
		s.Run(0.7f); s.Game.Calls.Clear();
		Press(s, true); s.Run(0.05f); Tilt(s, Toward(0)); s.Run(0.5f);
		Assert.AreEqual("cell" + s.W.InertCell() + "/0", Names(s));
		Assert.IsTrue(s.W.Ready, "did not stop");
		Press(s, false); Tilt(s, Vector2.zero); s.Run(0.15f);
		Assert.AreEqual(2, s.Game.Calls.Count, s.Log());
		Assert.AreEqual(("slot", 0), (s.Game.Calls[1].Kind, s.Game.Calls[1].A));
		Tilt(s, Vector2.zero);

		s = Armed(); Press(s, true); s.Run(0.05f); Tilt(s, Toward(0)); s.Run(0.1f);
		s.Game.BusyUntil = s.P.F.Time + 0.5f; s.Run(0.2f); Press(s, false); Tilt(s, Vector2.zero); s.Run(0.15f);
		Assert.IsEmpty(s.Game.Calls, "busy: " + s.Log());
	}

	// FAILS IF: an item that asks for a target after the wheel, also in the middle of examining, is not aimed by pointing and
	// thrown by one pull of the trigger at the cell pointed at, or counts as examining.
	[Test] public void AnItemFromTheStickIsAimedAndThrown([Values(false, true)] bool examining) {
		var s = Armed();
		if (examining) { Grip(s, 1, 0.2f); Grip(s, 0, 0.3f); Assert.IsTrue(s.C.View.Examining); s.Game.Calls.Clear(); }
		Press(s, true); s.Run(0.05f); Tilt(s, Toward(60)); s.Run(0.1f); Press(s, false); Tilt(s, Vector2.zero); s.Run(0.4f);
		Assert.AreEqual(examining ? "back,slot1/0" : "slot1/0", Names(s));
		s.Game.Calls.RemoveAll(c => c.Name == "back");
		s.AimAtCell(7, 1); s.Run(0.3f);
		Assert.IsTrue(s.C.View.Aiming && !s.C.View.Examining);
		s.PullTrigger(); s.Run(0.2f);
		Assert.AreEqual("slot1/0,cell" + Maps.Cell(s.W, 7, 1) + "/0", Names(s));
	}

	// FAILS IF: another slot, chosen on the wheel while an item is aimed, does not end that and is then used once (the original
	// would only end it); if the same slot does not reach the game at once; or if B, pressed right after the choice, leaves
	// anything aimed or opens the menu.
	[Test] public void AnotherItemReplacesTheAimedOne([Values("other", "same", "b")] string what) {
		var s = Armed();
		void Use(int slot) {
			Press(s, true); s.Run(0.05f); Tilt(s, Toward(slot * 60)); s.Run(0.1f); Press(s, false); Tilt(s, Vector2.zero); s.Run(0.08f);
		}
		Use(1); s.Run(0.4f); Assert.IsTrue(s.W.Targeting); s.Game.Calls.Clear();
		Use(what == "same" ? 1 : 4);
		if (what == "b") Tap(s, b => s.P.F.Right.Secondary = b); else s.Run(0.4f);
		if (what == "same") { Assert.AreEqual("slot1/0", Names(s)); Assert.AreEqual(1, s.Game.AutoAimed); return; }
		if (what == "other") { Assert.AreEqual("back,slot4/0", Names(s)); Assert.IsTrue(s.Game.Targeting); }
		else Assert.IsFalse(s.Game.Targeting || s.Game.Window, s.Log());
	}

	// FAILS IF: a press that gives way for 14 or 28 ms closes the wheel it has just opened, in the middle or tilted, uses
	// anything, or opens it again when it has just closed it.
	[Test] public void AWobblingPressUsesNothingEarly([Values(1, 2)] int frames) {
		var s = Armed();
		void Wobble() { Press(s, false); for (int i = 0; i < frames; i++) s.Frame(); Press(s, true); s.Run(0.2f); }
		Press(s, true); s.Run(0.1f); Wobble(); Assert.IsTrue(s.C.Wheel.Open);
		Tilt(s, Toward(60)); s.Run(0.1f); Wobble(); Assert.IsTrue(s.C.Wheel.Open);
		Assert.IsEmpty(s.Game.Calls, "early: " + s.Log());
		Press(s, false); Tilt(s, Vector2.zero); s.Run(0.3f);
		Assert.AreEqual("slot1/0", Names(s));
		s = Armed();
		Press(s, true); s.Run(0.1f); Press(s, false); s.Run(0.3f); Press(s, true); s.Run(0.1f);
		Assert.IsFalse(s.C.Wheel.Open); Wobble(); Assert.IsFalse(s.C.Wheel.Open, "open again");
		Assert.IsEmpty(s.Game.Calls, s.Log());
	}

	// FAILS IF: on the tabletop both grips closing together, at the same speed and so the other one's lighter threshold first,
	// rest instead of stretching the model, or send anything when they open again; or if the other one alone does not rest.
	[Test] public void BothGripsTogetherMoveTheModel([Values(false, true)] bool left) {
		var s = Armed(left);
		s.C.Rig.ToggleMode(s.P.F.Time, s.P.Head, s.P.F.HeadRotation, s.Settings); s.Run(1);
		float size = s.C.Rig.Pose.RootScale;
		s.Run(0.1f, t => s.P.F.Left.Grip = s.P.F.Right.Grip = t);
		Vector3 r = s.P.RightHand, l = s.P.LeftHand;
		s.Run(0.5f, t => { s.P.RightHand = r + new Vector3(0.12f * t, 0, 0); s.P.LeftHand = l - new Vector3(0.12f * t, 0, 0); });
		Assert.IsFalse(s.C.Wheel.Open, "the wheel");
		Assert.Greater(s.C.Rig.Pose.RootScale, size * 1.2f, "did not stretch");
		s.Run(0.1f, t => s.P.F.Left.Grip = s.P.F.Right.Grip = 1 - t); s.Run(0.4f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Tap(s, b => { if (left) s.P.F.Right.Grip = b ? 1 : 0; else s.P.F.Left.Grip = b ? 1 : 0; });
		Assert.AreEqual("rest", Names(s), "that one alone");
	}

	// FAILS IF: a grip that holds the model while the view changes to the dungeon examines there, then or when it opens; or the
	// next squeeze does not.
	[Test] public void AGripHeldWhileTheViewChangesIsNoSqueeze() {
		var s = Armed();
		s.C.Rig.ToggleMode(s.P.F.Time, s.P.Head, s.P.F.HeadRotation, s.Settings); s.Run(1);
		Grip(s, 1, 0.5f);
		s.C.Rig.ToggleMode(s.P.F.Time, s.P.Head, s.P.F.HeadRotation, s.Settings); s.Run(1);
		Assert.AreEqual(ViewMode.FirstPerson, s.C.Rig.Mode);
		Grip(s, 0, 0.3f);
		Assert.IsEmpty(s.Game.Calls, s.Log());
		Grip(s, 1, 0.3f); Assert.AreEqual("examine", Names(s));
	}

	// FAILS IF: the weapon hand's controller alone is lost and comes back, with its grip or stick still pressed, and that counts
	// as a new press: it must not end the examination or open the wheel. Or if a new press afterwards does nothing.
	[Test] public void AControllerThatComesBackPressesNothing([Values("grip", "stick")] string what) {
		var s = Armed();
		if (what == "grip") Grip(s, 1, 0.5f); else { Press(s, true); s.Run(0.3f); }
		s.Game.Calls.Clear();
		s.P.RightLost = true; Grip(s, 0); Press(s, false); s.Run(0.4f);
		s.P.RightLost = false; if (what == "grip") Grip(s, 1); else Press(s, true);
		s.Run(0.5f);
		Assert.IsEmpty(s.Game.Calls, s.Log()); Assert.IsFalse(s.C.Wheel.Open);
		Grip(s, 0); Press(s, false); s.Run(0.3f);
		if (what == "grip") { Grip(s, 1, 0.3f); Assert.AreEqual("back", Names(s)); } else { Press(s, true); s.Run(0.1f); Assert.IsTrue(s.C.Wheel.Open); }
	}

	// FAILS IF: a game that answers a squeeze only after 1 s is not seen to examine, so that another squeeze cannot end it.
	[Test] public void ASlowGameIsStillExamined() {
		var s = Armed();
		Grip(s, 1);
		for (int i = 0; i < 72; i++) { s.P.Next(); s.C.Tick(s.P.F, s.W, s.Ui); } // the game stands still
		Grip(s, 0, 0.3f);
		Assert.IsTrue(s.C.View.Examining, s.Log());
		Grip(s, 1, 0.3f); Assert.IsFalse(s.Game.Targeting, s.Log());
	}

	// FAILS IF: wherever hand and head point, the item wheel's middle is more than 24 degrees from where the player looks, nearer than
	// 0.5 m or farther than 0.8 m, or its face is turned more than 1 degree away from the eyes; or, pointed at something 10
	// degrees beside the middle of the view, it is more than 2 degrees from there.
	[Test] public void TheItemWheelOpensInView() {
		foreach (float headYaw in new[] { 0f, 170f }) foreach (float headPitch in new[] { -30f, 0f, 45f })
			foreach (Vector3 way in new[] { new Vector3(0, 0, 1), new Vector3(0, -1, 0.1f), new Vector3(1, 0, 0), new Vector3(0, 0, -1), new Vector3(0, 1, 0), new Vector3(-1, -1, 0.2f) }) {
				var s = Armed(); s.P.HeadYaw = headYaw; s.P.HeadPitch = headPitch; s.P.AimRight = way;
				s.P.RightHand = s.P.Head + Geo.RotateYaw(new Vector3(0.2f, -0.4f, 0.35f), headYaw); s.Run(0.3f);
				Press(s, true); s.Run(0.05f);
				Vector3 to = s.C.Wheel.Centre - s.P.Head, gaze = s.P.F.HeadRotation * Vector3.forward;
				string what = headYaw + " " + headPitch + " " + way;
				Assert.Less(Vector3.Angle(gaze, to), 24, what);
				Assert.That(to.magnitude, Is.InRange(0.5f, 0.8f), what);
				Assert.Less(Vector3.Angle(s.C.Wheel.Rotation * Vector3.forward, to), 1, what);
			}
		var p = Armed(); Vector3 there = Geo.Euler(0, 10) * new Vector3(0, 0, 0.65f);
		p.P.AimRight = p.P.Head + there - p.P.RightHand; p.P.RightHand = p.P.Head + there - p.P.AimRight.normalized * QuickWheel.Distance; p.Run(0.3f); Press(p, true); p.Run(0.05f);
		Assert.Less(Vector3.Angle(there, p.C.Wheel.Centre - p.P.Head), 2, "not where the hand points");
	}

	// ---------------------------------------------------------------- the direction icons

	// FAILS IF: AskCell sends anything else than the trigger pulled at that cell does (an enemy, so that a wand asks; the
	// floor; a target for what is aimed; while he is busy), or sends it twice; or sends anything behind a window, outside
	// the level, or later for what was pressed behind a window.
	[Test] public void AnIconIsAClickOnItsCell([Values("enemy", "floor", "aiming", "busy")] string what) {
		string Play(bool icon) {
			var s = new Session(foe);
			int x = what == "enemy" ? 5 : 7, y = what == "enemy" ? 2 : 4;
			s.AimAtCell(x, y, what == "enemy" ? 0.4f : 0);
			if (what == "aiming") s.Game.Targeting = true;
			if (what == "busy") s.Game.BusyUntil = s.P.F.Time + 0.8f;
			s.Run(0.4f); s.Game.Calls.Clear();
			if (icon) { s.P.AimRight = new Vector3(0, 1, 0.1f); s.C.AskCell(Maps.Cell(s.W, x, y)); s.Run(0.2f); } else s.PullTrigger();
			s.Run(0.5f);
			return Names(s);
		}
		string trigger = Play(false);
		StringAssert.StartsWith("cell", trigger);
		Assert.AreEqual(trigger, Play(true));
		var w = new Session(foe); w.Game.Window = true; w.Run(0.3f); w.C.AskCell(Maps.Cell(w.W, 7, 4)); w.Run(0.2f); w.Game.Window = false; w.Run(0.5f);
		Assert.IsEmpty(w.Game.Calls, "behind a window: " + w.Log());
		w.C.AskCell(-1); w.Run(0.1f); w.C.AskCell(100000); w.Run(0.2f);
		Assert.IsEmpty(w.Game.Calls, "no such cell: " + w.Log());
	}

	delegate void Do(Session s);
	static void Tap(Session s, System.Action<bool> set, float seconds = 0.1f) { set(true); s.Run(seconds); set(false); s.Run(0.5f); }

	// FAILS IF: an action of the original's SPDAction.java has no gesture here and is not listed as belonging to the
	// original's own panels; or a listed gesture sends anything else than what is written beside it.
	[Test] public void EveryActionIsReachable() {
		var gestures = new Dictionary<string, (Do act, string expected)> {
			["wait"] = (s => Tap(s, b => s.P.F.Right.Primary = b), "wait"),
			["rest"] = (s => Tap(s, b => s.P.F.Left.Grip = b ? 1 : 0), "rest"),
			["look"] = (s => Tap(s, b => s.P.F.Left.Secondary = b), "examine"),
			["examine"] = (s => Tap(s, b => s.P.F.Right.Grip = b ? 1 : 0), "examine"),
			["search"] = (s => Tap(s, b => s.P.F.Left.Secondary = b, 0.7f), "examine,examine"),
			["inventory"] = (s => Tap(s, b => s.P.F.Left.Primary = b), "inventory"),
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
		for (int i = 1; i <= 6; i++) known.Add("quickslot_" + i);            // the item wheel
		known.UnionWith(new[] { "tag_attack", "tag_action", "tag_loot", "tag_resume", "cycle", // the original's buttons in view; the next foe is a click on him
			"wait_or_pickup",                                                 // the trigger at one's feet, and the wait
			"hero_info", "journal" });                                        // the portrait and the button at the wrist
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

	// FAILS IF: an enemy round a wall's corner, diagonal from him or two cells off with a weapon that reaches that far, or when he throws,
	// is not hit by pointing straight at it with the hand before or in the corner. Or one that he cannot strike is clicked through the wall.
	[Test] public void StrikesPastACorner([Values("blade", "reach", "throw", "out of reach")] string how, [Values(0.2f, 0.4f, 0.65f)] float aside) {
		bool far = how == "reach" || how == "throw";
		var s = new Session(far ? new[] { "#####", "#..e#", "#..##", "#.@##", "#####" } : new[] { "#####", "#...#", "#..e#", "#.@##", "#####" });
		int enemy = s.W.Chars.Find(c => c.Kind == CharKind.Enemy).Cell;
		s.W.AttackableKnown = true;
		if (how == "blade" || how == "reach") s.W.Attackable.Add(s.W.Chars.Find(c => c.Kind == CharKind.Enemy).Id);
		if (how == "throw") s.Game.Targeting = true;
		s.Run(0.3f);
		Vector3 hand = s.W.Centre(s.W.HeroCell) + new Vector3(aside, 0.6f, 0), to = s.W.Centre(enemy) + new Vector3(0, 0.45f, 0);
		s.P.RightHand = s.C.Rig.Pose.WorldToTracking(s.C.Rig.Pose.RootToWorld(hand));
		s.AimAt(to); s.Run(0.4f);
		if (aside < 0.5f) Assert.AreNotEqual(PickKind.Char, CellPicker.Cast(s.W, hand, (to - hand).normalized, false).Kind, "no wall in the way: this proves nothing");
		s.Game.Calls.Clear(); s.PullTrigger(); s.Run(0.2f);
		Assert.AreEqual(how != "out of reach", s.Game.Calls.Exists(c => c.Kind == "cell" && c.A == enemy), s.Log());
	}

	// FAILS IF: with no window open and the weapon hand on the inventory pane, which scrolls, a sideways push does not turn
	// once per push (snap) or not at all (smooth); a push up or down, straight or slanted, turns or zooms the model; or,
	// with a window open or in a menu without a dungeon, a sideways push on it does not turn.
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
		Assert.Greater(Turned(1, 0), 5, "on a window"); Assert.AreEqual(0, Turned(0.6f, 0.75f), 0.01f, "slanted scrolling of a window");
		s.Game.Window = false; s.W.InGame = false; // the start menu, alchemy: no dungeon around him
		float before = s.Ui.Turned; Turned(-1, 0.1f); Turned(0.1f, 1);
		if (mode == TurnMode.Snap) Assert.AreEqual(-s.Settings.SnapDegrees, s.Ui.Turned - before, 0.01f, "in a menu"); else Assert.Less(s.Ui.Turned - before, -5, "in a menu");
		s.W.InGame = true; s.Run(0.3f);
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
			s.P.F.Left.Grip = 1; s.Run(0.1f);
			s.Settings.LeftHanded = left; s.Run(0.1f);
			s.P.F.Left.Grip = 0; s.Run(0.6f);
			s.Game.Resting = false; s.Run(0.5f); // right-handed that grip rested
			s.Game.Calls.Clear();
			void Set(bool weapon, System.Action<bool, Session> on) { on(left ? !weapon : weapon, s); }
			foreach (bool weapon in new[] { true, false })
				for (int k = 0; k < 7; k++) {
					int key = k;
					void Key(bool right, Session x, bool down) {
						ref HandInput h = ref right ? ref x.P.F.Right : ref x.P.F.Left;
						if (key == 0) h.Primary = down; else if (key == 1) h.Secondary = down; else if (key == 2) h.StickClick = down; else if (key == 5) h.Grip = down ? 1 : 0;
						else if (key == 6) { h.StickClick = down; h.Stick = Vector2.zero; } // tilted below
						else if (key == 3) h.Stick = down ? new Vector2(0, -1) : Vector2.zero; else h.Trigger = down ? 1 : 0;
					}
					s.P.AimRight = s.P.AimLeft = new Vector3(0, -0.6f, 0.8f); s.P.LeftHand = s.P.RightHand;
					Set(weapon, (r, x) => Key(r, x, true)); s.Run(0.12f);
					if (key == 6) { Set(weapon, (r, x) => { ref HandInput h = ref r ? ref x.P.F.Right : ref x.P.F.Left; h.Stick = new Vector2(0, 1); }); s.Run(0.12f); }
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
		else { Tap(s, b => s.P.F.Left.Grip = b ? 1 : 0, 0.05f); s.C.Gate.Sent(s.W, s.P.F.Time); }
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
	[Test] public void AimingIsNoTrap([Values("b", "menu", "stick", "grip", "a", "x", "y", "b while pulling")] string how) {
		var s = new Session(room);
		s.P.Pulses.Clear();
		s.Game.QuickSlot(0); s.Run(0.4f);
		Assert.IsTrue(s.W.Targeting && s.C.View.Asking);
		Assert.IsTrue(s.P.Pulses.Exists(p => p.hand == Hand.Left) && s.P.Pulses.Exists(p => p.hand == Hand.Right));
		if (how == "b while pulling") { s.AimAtCell(7, 1); s.Run(0.2f); s.P.F.Right.Trigger = 1; s.Run(0.2f); }
		if (how == "stick") { s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.1f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.4f); }
		else Tap(s, b => {
			if (how == "menu") s.P.F.Menu = b; else if (how == "grip") s.P.F.Left.Grip = b ? 1 : 0; else if (how == "x") s.P.F.Left.Primary = b; else if (how == "a") s.P.F.Right.Primary = b;
			else if (how == "y") s.P.F.Left.Secondary = b; else s.P.F.Right.Secondary = b;
		});
		s.P.F.Right.Trigger = 0; s.Run(0.3f);
		Assert.IsFalse(s.Game.Targeting || s.W.Targeting, s.Log());
		Assert.IsFalse(s.Game.Window, s.Log());
		s.Game.Calls.Clear();
		s.P.F.Left.Stick = new Vector2(0, 1); s.Run(0.2f); s.P.F.Left.Stick = Vector2.zero; s.Run(0.2f);
		Assert.AreEqual(1, s.Game.Count(c => c.Kind == "step"), s.Log());
	}

	// FAILS IF: X pressed for 0.1 to 3 s, sends one of the original's radial menus, which
	// cannot be left without a mouse; or X held does not open the quick bag, or leaves its key down.
	[Test] public void ThePickersThatTrapAreNeverSent() {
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

	// FAILS IF: A, pressed for 0.1 to 10 s, sends anything but one wait of one turn; the other hand's grip, squeezed for as long, sends anything but one long wait; Y pressed for as long sends anything
	// but one examine, or from 0.5 s on the two that search; or a second press of Y does not end examining.
	[Test] public void TheGripRestsAndYLooks() {
		foreach (float held in new[] { 0.1f, 0.5f, 2f, 10f }) {
			var s = new Session(room);
			Tap(s, b => s.P.F.Left.Grip = b ? 1 : 0, held);
			Assert.AreEqual("rest", Names(s), held + " s");
			Assert.IsTrue(s.Game.Resting || held > 4);
			s = new Session(room);
			Tap(s, b => s.P.F.Right.Primary = b, held);
			Assert.AreEqual("wait", Names(s), held + " s"); Assert.IsFalse(s.Game.Resting);
			s = new Session(room);
			Tap(s, b => s.P.F.Left.Secondary = b, held);
			Assert.AreEqual(held < 0.45f ? "examine" : "examine,examine", Names(s), held + " s");
			if (held > 0.45f) continue;
			Assert.IsTrue(s.Game.Targeting); s.Game.Calls.Clear();
			Tap(s, b => s.P.F.Left.Secondary = b);
			Assert.IsFalse(s.Game.Targeting, s.Log());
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
		void Use() { Press(s, true); s.Run(0.04f); Tilt(s, Toward(0)); s.Run(0.06f); Press(s, false); Tilt(s, Vector2.zero); s.Run(0.16f); }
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
				case "look": Tap(s, Press, time); Assert.AreEqual("examine", Names(), name); break;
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
				case "swing":
					Maps.Add(s.W, 80, Maps.Cell(s.W, 5, 2), SPDVR.Net.CharKind.Enemy);
					var rest = left ? s.P.LeftHand : s.P.RightHand;
					void Hand(Vector3 p) { if (left) s.P.LeftHand = p; else s.P.RightHand = p; }
					s.Run(0.4f, t => Hand(Vector3.Lerp(rest, slashFrom, t))); s.Run(0.2f); s.Run(0.3f, t => Hand(Vector3.Lerp(slashFrom, slashTo, Player.Ease(t)))); s.Run(0.3f);
					Assert.AreEqual("cell0", Names(), name); Assert.AreEqual(Maps.Cell(s.W, 5, 2), s.Game.Calls[0].A); break;
				case "zap": { // whether there is a wand the game knows (test-bridge.sh wands); here only that it is told of the pointing
					StringAssert.StartsWith(left ? "Left trigger" : "Right trigger", name);
					Maps.Add(s.W, 80, Maps.Cell(s.W, 5, 2), CharKind.Enemy);
					Vector3 foeAt = s.C.Rig.Pose.WorldToTracking(s.C.Rig.Pose.RootToWorld(s.W.Centre(Maps.Cell(s.W, 5, 2)) + new Vector3(0, 0.4f, 0)));
					if (left) s.P.AimLeft = foeAt - s.P.LeftHand; else s.P.AimRight = foeAt - s.P.RightHand;
					s.Run(0.3f); if (left) s.P.F.Left.Trigger = 1; else s.P.F.Right.Trigger = 1;
					s.Run(0.1f); if (left) s.P.F.Left.Trigger = 0; else s.P.F.Right.Trigger = 0;
					s.Run(0.2f); Assert.AreEqual("cell" + InteractionController.Pointed, Names(), name); Assert.AreEqual(Maps.Cell(s.W, 5, 2), s.Game.Calls[0].A); break;
				}
				case "pickup": {
					StringAssert.StartsWith(left ? "Left trigger" : "Right trigger", name);
					s.W.Heaps.Add(new PickHeap { Cell = s.W.HeroCell });
					Vector3 feet = s.C.Rig.Pose.WorldToTracking(s.C.Rig.Pose.RootToWorld(s.W.Centre(s.W.HeroCell)));
					s.P.AimRight = feet - s.P.RightHand; s.P.AimLeft = feet - s.P.LeftHand; s.Run(0.3f);
					if (left) s.P.F.Left.Trigger = 1; else s.P.F.Right.Trigger = 1;
					s.Run(0.1f); s.P.F.Left.Trigger = s.P.F.Right.Trigger = 0; s.Run(0.2f); Assert.AreEqual("cell0", Names(), name); Assert.AreEqual(s.W.HeroCell, s.Game.Calls[0].A); break;
				}
				case "items": Press(true); s.Run(0.1f); Press(false); Tilt(s, Toward(60)); s.Run(0.1f); Tilt(s, Vector2.zero); s.Run(0.3f); Assert.AreEqual("slot0", Names(), name); Assert.AreEqual(1, s.Game.Calls[0].A); break;
				case "self": s.C.AskSelf(); s.Run(0.2f); Assert.AreEqual(s.W.HeroCell, s.Game.Calls[0].A, name); break;
				default: Assert.Fail("no check for the row " + row.Id); break;
			}
		}
		foreach (string k in new[] { "A", "X", "B", "Y", left ? "B held" : "Y held", "Menu button" }) Assert.IsTrue(used.Contains(k), "the card does not tell about " + k);
		foreach (string side in new[] { "Left", "Right" }) foreach (string k in new[] { " trigger", " stick", " stick pressed", " grip" }) Assert.IsTrue(used.Contains(side + k), side + k);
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
			if (c.Kind == "cell" && (pulled || let && c.A == c.SeenHero)) {
				 clicks++; lastAct = c.Time; sawBusy = false; lastHero = c.SeenHero; lastAiming = c.Targeting; return; }
			Assert.IsTrue(c.SeenReady, "hero busy: " + what);
			bool search = c.Name == "examine" && s.Game.Calls.Count > 1 && s.Game.Calls[s.Game.Calls.Count - 2].Name == "examine"
				&& s.Game.Calls[s.Game.Calls.Count - 2].Time == c.Time; // searching is the one action that takes two presses
			if (search) return;
			Assert.AreEqual(1, ++perFrame, "two in one frame: " + what);
			Assert.IsTrue(sawBusy || c.SeenHero != lastHero || c.Targeting != lastAiming || c.Time - lastAct >= ActionGate.NoReaction - 0.001f, "unanswered: " + what);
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
	// let go) while a slot of the wheel is chosen, the other grip is held for less than a moment, or the trigger is held to aim; when
	// they come back with the button still down; or when it is let go then. Or if afterwards a new press does nothing.
	[Test] public void LosingTheControllersUsesNothing([Values("wheel", "grip", "trigger")] string what) {
		var s = new Session(room);
		void Press(bool on) {
			if (what == "wheel") { ControlTests.Press(s, on); if (on) s.Run(0.05f); Tilt(s, on ? Toward(0) : Vector2.zero); }
			else if (what == "grip") s.P.F.Left.Grip = on ? 1 : 0;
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
