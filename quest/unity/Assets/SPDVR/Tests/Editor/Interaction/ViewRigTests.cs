// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.Tests.Interaction {

public class ViewRigTests {
	const float Dt = 1f / 72;
	static readonly Quaternion Level = new Quaternion(0, 0, 0, 1);

	// FAILS IF: a seated player who says so inside the dungeon does not see it from standing height, or keeps that height
	// after choosing standing again.
	[Test] public void SeatedCountsAtOnce() {
		var w = Maps.Make("#####", "#...#", "#...#", "#...#", "#####");
		w.HeroCell = Maps.Cell(w, 2, 2); w.HeroPosition = w.Centre(w.HeroCell);
		var v = new ViewRig(); var set = new InteractionSettings(); var head = new Vector3(0, 1.15f, 0);
		float time = 0;
		float Eyes(bool seated) { set.Seated = seated; for (int i = 0; i < 100; i++) v.Update(w, set, head, Level, time += Dt, Dt); return HeadCell(v, head).y * 2; }
		Assert.AreEqual(1.15f, Eyes(false), 0.02f);
		Assert.AreEqual(1.6f, Eyes(true), 0.08f);
		Assert.AreEqual(1.15f, Eyes(false), 0.02f);
	}

	// FAILS IF: on a walk of 1 to 20 cells, straight or round a corner, the hero counts as to be seen though the view never goes black,
	// or not from the first frame on though it does; or still does when he has arrived; or a walk to nowhere does.
	[Test] public void TheHeroIsOnlySeenOnWaysThatGoBlack([Values(0.1f, 0.107f, 0.16f, 0.3f)] float step, [Values] bool corner) {
		int shown = 0, hidden = 0, missed = 0;
		for (int length = 1; length <= 20; length++) {
			var w = corner ? Maps.Make("############", "#@.........#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "##########.#", "############")
				: Maps.Make("#######################", "#@....................#", "#######################");
			if (corner && length > 18) break;
			var way = new System.Collections.Generic.List<int>();
			for (int i = 1; i <= length; i++) way.Add(corner && i > 8 ? Maps.Cell(w, 10, i - 7) : Maps.Cell(w, 1 + i, 1));
			var v = new ViewRig(); var s = new InteractionSettings(); var head = new Vector3(0, 1.6f, 0); float time = 1;
			for (int i = 0; i < 100; i++) v.Update(w, s, head, Level, time += Dt, Dt);
			w.ClickedCell = way[length - 1]; w.Clicks++;
			bool black = false, first = false, always = true; int at = 0;
			for (int i = 0; i < 700; i++) {
				if (at < way.Count) {
					var to = w.Centre(way[at]); w.HeroPosition = Vector3.MoveTowards(w.HeroPosition, to, (w.HeroPosition - to).magnitude > 0 ? Dt / step * (way[at] % w.Width != Mathf.FloorToInt(w.HeroPosition.x) && way[at] / w.Width != Mathf.FloorToInt(-w.HeroPosition.z) ? 1.414f : 1) : 0);
					if (w.HeroPosition == to) w.HeroCell = way[at++];
				}
				v.Update(w, s, head, Level, time += Dt, Dt);
				if (i == 0) first = v.LongWay;
				if (v.Fade >= 1) black = true;
				if (at < way.Count) always &= v.LongWay == first;
			}
			// the lengths at the limit may be taken for short ones; never the other way round
			if (first) { Assert.IsTrue(black, $"{length} cells: seen, and it never went black"); shown++; }
			else { hidden++; if (black) missed++; }
			TestContext.WriteLine($"{length}: shown {first} black {black}");
			Assert.IsTrue(always, $"{length} cells: changed on the way");
			Assert.IsFalse(v.LongWay, "after the arrival");
		}
		if (step < 0.11f) Assert.LessOrEqual(missed, 1, "it went black and he was not seen");
		Assert.Greater(shown, 5); Assert.Greater(hidden, 2);
		var closed = Maps.Make("#######", "#@.#..#", "#######"); var rig = new ViewRig(); var set = new InteractionSettings();
		rig.Update(closed, set, Vector3.up, Level, 1, Dt); closed.ClickedCell = Maps.Cell(closed, 5, 1); closed.Clicks++; rig.Update(closed, set, Vector3.up, Level, 1.1f, Dt);
		Assert.IsFalse(rig.LongWay, "no way there");
	}

	/// Head position in cells of the level.
	static Vector3 HeadCell(ViewRig v, Vector3 head) => v.Pose.TrackingToRoot(head);

	// FAILS IF: on random maps, with the hero walking and the player wandering up to 2 m through the room and turning,
	// the eyes are ever inside or behind a wall, a closed door or an unseen cell while the view is not black.
	[Test] public void HeadStaysOutOfWalls([Values] MoveMode mode) {
		var r = new System.Random(11);
		int frames = 0, lit = 0, pressed = 0;
		for (int n = 0; n < 60; n++) {
			var rows = new string[9];
			for (int y = 0; y < 9; y++) {
				var s = new char[9];
				for (int x = 0; x < 9; x++) { int k = r.Next(10); s[x] = x == 0 || y == 0 || x == 8 || y == 8 || k < 3 ? '#' : k == 3 ? '?' : '.'; }
				rows[y] = new string(s);
			}
			var w = Maps.Make(rows);
			for (int i = 0; i < w.Flags.Length; i++) if (!w.Known(i)) w.Terrain[i] = SPDVR.Net.Terrain.EMPTY; // unseen, whatever it is
			int hero = Maps.Cell(w, 4, 4);
			Maps.Set(w, hero, SPDVR.Net.Terrain.EMPTY);
			w.HeroCell = hero; w.HeroPosition = w.Centre(hero);
			var v = new ViewRig();
			var set = new InteractionSettings { Move = mode };
			Vector3 head = new Vector3(0, 1.6f, 0), to = head;
			int target = hero; float time = 1;
			for (int i = 0; i < 1200; i++) {
				time += Dt;
				if (i % 90 == 0) to = new Vector3((float)r.NextDouble() * 4 - 2, 1.6f, (float)r.NextDouble() * 4 - 2);
				head = Vector3.MoveTowards(head, to, 1.5f * Dt);
				if (i % 35 == 34) {
					int next = hero + r.Next(3) - 1 + (r.Next(3) - 1) * w.Width;
					if (w.Known(next) && w.Passable(next)) target = next;
				}
				w.HeroPosition = Vector3.MoveTowards(w.HeroPosition, w.Centre(target), 10 * Dt);
				if (w.HeroPosition == w.Centre(target)) hero = target;
				if (i % 100 == 99) v.Turn(45, head, false);
				v.Update(w, set, head, Level, time, Dt);
				frames++;
				if (v.Fade > 0.99f) continue;
				lit++;
				Vector3 at = HeadCell(v, head);
				Vector3 free = at - w.HeroPosition;
				if (Geo.Flat(free).magnitude > 0.3f) pressed++;
				int x = Mathf.FloorToInt(at.x), y = Mathf.FloorToInt(-at.z);
				int c = x + y * w.Width;
				Assert.IsTrue(w.Known(c) && w.Terrain[c] == SPDVR.Net.Terrain.EMPTY, $"map {n} frame {i}: head at {at}, hero at {w.HeroPosition}\n" + string.Join("\n", rows));
				Assert.Less(Geo.Flat(free).magnitude, 5, "left behind");
			}
		}
		Assert.Greater(lit, frames / 3, "nearly always black: the test saw nothing");
		Assert.Greater(pressed, lit / 20, "the head was never pushed against its limit");
	}

	// FAILS IF: a snap turn moves the eyes by more than 1 mm, turns by something other than 45 degrees, or the play
	// space is left with a different offset after eight of them.
	[Test] public void TurnsAboutTheHead() {
		var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(0, 1.7f, 0);
		v.Update(w, s, head, Level, 1, Dt);
		head = new Vector3(0.6f, 1.7f, -0.5f);
		v.Update(w, s, head, Level, 1 + Dt, Dt);
		Vector3 before = v.Pose.TrackingToWorld(head);
		float yaw = v.Pose.RigYaw;
		for (int i = 1; i <= 8; i++) {
			v.Turn(45, head, false);
			Assert.Less((v.Pose.TrackingToWorld(head) - before).magnitude, 0.001f);
			Assert.Less(Mathf.Abs(Geo.AngleTo(yaw + 45 * i, v.Pose.RigYaw)), 0.01f);
		}
	}

	// FAILS IF: gliding is faster than 12.1 m/s, jumps, goes on after the hero has stopped, runs without darkened edges,
	// or a walk of 8 cells is shown in full motion. In blink mode: the view slides while it can be seen, or the player
	// is not back in the light at the hero within a second.
	[Test] public void MovingIsComfortable([Values(MoveMode.Glide, MoveMode.Blink)] MoveMode mode, [Values(1, 8)] int cells) {
		var w = Maps.Make("############", "#@.........#", "############");
		var v = new ViewRig(); var s = new InteractionSettings { Move = mode };
		Vector3 head = new Vector3(0, 1.6f, 0), last = default;
		float time = 1, darkest = 0, edge = 0, lastFade = 0;
		for (int i = 0; i < 40; i++) v.Update(w, s, head, Level, time += Dt, Dt);
		Vector3 goal = w.HeroPosition + new Vector3(cells, 0, 0);
		int still = 0;
		for (int i = 0; i < 144; i++) {
			last = v.Pose.RigPosition; lastFade = v.Fade;
			w.HeroPosition = Vector3.MoveTowards(w.HeroPosition, goal, 10 * Dt);
			v.Update(w, s, head, Level, time += Dt, Dt);
			float speed = (v.Pose.RigPosition - last).magnitude / Dt;
			if (v.Fade < 0.99f && lastFade < 0.99f) {
				Assert.Less(speed, mode == MoveMode.Blink ? 0.01f : 12.1f);
				if (cells > 1 && i > 40) Assert.Less(speed, 0.01f, "still moving in the light after a long walk began");
			}
			darkest = Mathf.Max(darkest, v.Fade); edge = Mathf.Max(edge, v.Vignette);
			still = speed < 0.001f ? still + 1 : 0;
		}
		Assert.Greater(still, 36, "does not come to rest");
		Assert.Less((HeadCell(v, head) - goal).magnitude, 1, "not at the hero");
		Assert.Less(Geo.Flat(HeadCell(v, head) - goal).magnitude, 0.02f);
		Assert.Less(v.Fade, 0.01f);
		if (mode == MoveMode.Glide && cells == 1) { Assert.Greater(edge, 0.3f); Assert.Less(darkest, 0.01f); }
		else Assert.Greater(darkest, 0.99f);
	}

	// FAILS IF: holding the stick in blink mode makes the view go black more than 2 times a second (flicker).
	[Test] public void BlinksDoNotFlicker() {
		var row = "#@" + new string('.', 30) + "#";
		var wall = new string('#', row.Length);
		var w = Maps.Make(wall, row, wall);
		var v = new ViewRig(); var s = new InteractionSettings { Move = MoveMode.Blink };
		Vector3 head = new Vector3(0, 1.6f, 0), goal = w.HeroPosition;
		float time = 1; int blinks = 0; bool dark = true;
		for (int i = 0; i < 72 * 5; i++) {
			if (i % 18 == 0) goal += new Vector3(1, 0, 0);
			w.HeroPosition = Vector3.MoveTowards(w.HeroPosition, goal, 10 * Dt);
			v.Update(w, s, head, Level, time += Dt, Dt);
			if (!dark && v.Fade > 0.9f) { dark = true; blinks++; }
			if (v.Fade < 0.5f) dark = false;
		}
		Assert.LessOrEqual(blinks, 10);
		Assert.Greater(blinks, 2, "it never blinked");
	}

	// FAILS IF: changing to the diorama and back changes which way the player faces in the level by more than a degree,
	// the hero is not in front of the player on the table, or anything moves before the view is black.
	[Test] public void ModesKeepTheDirection() {
		var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(0.3f, 1.6f, 0.2f);
		Quaternion look = Geo.Euler(10, 70);
		float time = 1;
		void Run(int n) { for (int i = 0; i < n; i++) v.Update(w, s, head, look, time += Dt, Dt); }
		Run(40);
		v.Turn(135, head, false);
		Run(2);
		float before = v.Pose.HeadingToRoot(Geo.Heading(look));
		foreach (var mode in new[] { ViewMode.Diorama, ViewMode.FirstPerson }) {
			var pose = v.Pose;
			v.ToggleMode(time, head, look, s);
			for (int i = 0; i < 40; i++) {
				bool dark = v.Fade > 0.9f;
				Run(1);
				if (v.Mode != mode) { Assert.AreEqual(pose.RootScale, v.Pose.RootScale); continue; }
				if (pose.RootScale != v.Pose.RootScale) { Assert.IsTrue(dark || v.Fade > 0.8f, "cut in the light"); pose = v.Pose; }
			}
			Assert.AreEqual(mode, v.Mode);
			Assert.Less(v.Fade, 0.01f);
			Assert.Less(Mathf.Abs(Geo.AngleTo(before, v.Pose.HeadingToRoot(Geo.Heading(look)))), 1);
			if (mode != ViewMode.Diorama) continue;
			Vector3 hero = v.Pose.RootToWorld(w.HeroPosition) - v.Pose.TrackingToWorld(head);
			Assert.Less(Mathf.Abs(Geo.AngleTo(Geo.Heading(hero), Geo.Heading(look) + v.Pose.RigYaw)), 1);
			Assert.That(Geo.Flat(hero).magnitude, Is.InRange(0.4f, 0.7f));
			Assert.That(hero.y, Is.InRange(-0.8f, -0.3f));
		}
	}

	// FAILS IF: in the diorama the level slips more than 5 mm under the hand that drags it, pulling two hands apart to
	// twice the distance does not double the size, turning them by 90 degrees does not turn it by 90, or it leaves the
	// allowed sizes.
	[Test] public void GrabbingHoldsOn() {
		var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(0, 1.6f, 0);
		float time = 1;
		void Run(int n) { for (int i = 0; i < n; i++) v.Update(w, s, head, Level, time += Dt, Dt); }
		Run(40); v.ToggleMode(time, head, Level, s); Run(40);
		Vector3 a = new Vector3(0.1f, 1.1f, 0.5f), b = new Vector3(-0.1f, 1.1f, 0.5f);
		v.Grab(a, false, b);
		Vector3 held = Geo.Flat(v.Pose.WorldToRoot(a));
		for (int i = 0; i < 60; i++) {
			a += new Vector3(0.004f, 0.001f, -0.002f);
			v.Grab(a, false, b); Run(1);
			Assert.Less((Geo.Flat(v.Pose.WorldToRoot(a)) - held).magnitude * v.Pose.RootScale, 0.005f);
		}
		v.EndGrab();
		a = new Vector3(0.1f, 1.1f, 0.5f); b = new Vector3(-0.1f, 1.1f, 0.5f);
		float size = v.Pose.RootScale, yaw = v.Pose.RootYaw;
		v.Grab(a, true, b);
		for (int i = 1; i <= 60; i++) {
			Vector3 arm = Geo.RotateYaw(new Vector3(0.1f + 0.1f * i / 60, 0, 0), 90f * i / 60);
			v.Grab(new Vector3(0, 1.1f, 0.5f) + arm, true, new Vector3(0, 1.1f, 0.5f) - arm); Run(1);
		}
		Assert.That(v.Pose.RootScale / size, Is.InRange(1.95f, 2.05f));
		Assert.That(Geo.AngleTo(yaw, v.Pose.RootYaw), Is.InRange(88f, 92f));
		for (int i = 0; i < 100; i++) v.Zoom(1.2f);
		Assert.LessOrEqual(v.Pose.RootScale, ViewRig.MaxDioramaScale);
		for (int i = 0; i < 200; i++) v.Zoom(0.8f);
		Assert.GreaterOrEqual(v.Pose.RootScale, ViewRig.MinDioramaScale);
	}

	// FAILS IF: with the headset's floor anywhere from 1.6 m too high to 0.8 m too low the model does not open 0.55 m below
	// the eyes and within reach, also after Recentre and wherever in the room the player stands; or a hand can drag it up
	// to the eyes.
	[Test] public void TheTableIsPlacedFromTheEyes([Values(0f, 0.3f, 0.8f, 1.15f, 1.6f, 2.4f)] float eyes) {
		var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(1.2f, eyes, -0.9f);
		float time = 1;
		void Run(int n) { for (int i = 0; i < n; i++) v.Update(w, s, head, Level, time += Dt, Dt); }
		void Check(string when) {
			Vector3 hero = v.Pose.RootToWorld(w.HeroPosition) - v.Pose.TrackingToWorld(head);
			Assert.AreEqual(-0.55f, hero.y, 0.01f, when); Assert.That(Geo.Flat(hero).magnitude, Is.InRange(0.4f, 0.7f), when);
		}
		Run(40); v.ToggleMode(time, head, Level, s); Run(40); Check("opened");
		head += new Vector3(-0.7f, 0.1f, 0.5f); Run(1); v.Recentre(head, Level, s); Run(40); Check("recentred");
		Vector3 a = head + new Vector3(0.1f, -0.5f, 0.4f);
		v.Grab(a, false, a);
		for (int i = 0; i < 100; i++) { a.y += 0.02f; v.Grab(a, false, a); Run(1); }
		Assert.Less(v.Pose.RootToWorld(w.HeroPosition).y, head.y - 0.1f, "dragged into the face");
	}

	// FAILS IF: a floor of 60 x 60 cells cannot be zoomed out to a metre; a known floor opens as large as a first room, or a
	// first room smaller than before (0.12); the player's own zoom is lost by leaving the tabletop or by the next floor, or
	// Recentre does not undo it.
	[Test] public void TheWholeFloorCanBeSeen() {
		var rows = new string[60];
		for (int y = 0; y < 60; y++) rows[y] = y == 0 || y == 59 ? new string('#', 60) : "#" + new string('.', 58) + "#";
		rows[30] = "#" + new string('.', 29) + "@" + new string('.', 28) + "#";
		var big = Maps.Make(rows); var small = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var s = new InteractionSettings();
		Vector3 head = new Vector3(0, 1.6f, 0);
		float time = 1;
		void Run(ViewRig r, InteractionWorld w, int n) { for (int i = 0; i < n; i++) r.Update(w, s, head, Level, time += Dt, Dt); }
		var v = new ViewRig(); Run(v, small, 40); v.ToggleMode(time, head, Level, s); Run(v, small, 40);
		Assert.AreEqual(0.12f, v.Pose.RootScale, 1e-4f, "a first room");
		v = new ViewRig(); Run(v, big, 40); v.ToggleMode(time, head, Level, s); Run(v, big, 40);
		float open = v.Pose.RootScale;
		Assert.LessOrEqual(open, 0.04f, "a known floor");
		for (int i = 0; i < 200; i++) v.Zoom(0.9f);
		Assert.LessOrEqual(v.Pose.RootScale * 60, 1f);
		v.Zoom(1.3f); float own = v.Pose.RootScale;
		v.ToggleMode(time, head, Level, s); Run(v, big, 60); v.ToggleMode(time, head, Level, s); Run(v, big, 60);
		Assert.AreEqual(own, v.Pose.RootScale, 1e-5f, "after leaving");
		big.LevelSerial++; Run(v, big, 60);
		Assert.AreEqual(own, v.Pose.RootScale, 1e-5f, "on the next floor");
		v.Recentre(head, Level, s); Run(v, big, 1);
		Assert.AreEqual(open, v.Pose.RootScale, 1e-5f, "recentred");
	}

	// FAILS IF: with the hero in a corner of a known floor any part of it opens further than 0.75 m (its corners) from the
	// middle of the model; the hero is further away than that after zooming in or walking to the other end; or a model
	// dragged aside by hand springs back when the hero steps.
	[Test] public void TheModelIsCentred() {
		var rows = new string[50];
		for (int y = 0; y < 50; y++) rows[y] = y == 0 || y == 49 ? new string('#', 50) : "#" + new string('.', 48) + "#";
		rows[1] = "#@" + new string('.', 47) + "#";
		var w = Maps.Make(rows); var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(0.4f, 1.6f, 0.1f), middle = Geo.Flat(head) + new Vector3(0, 0, 0.55f);
		float time = 1;
		void Run(int n) { for (int i = 0; i < n; i++) v.Update(w, s, head, Level, time += Dt, Dt); }
		float Off(Vector3 level) => Geo.Flat(v.Pose.RootToWorld(level) - middle).magnitude;
		Run(40); v.ToggleMode(time, head, Level, s); Run(60);
		foreach (var corner in new[] { new Vector3(0, 0, 0), new Vector3(50, 0, 0), new Vector3(0, 0, -50), new Vector3(50, 0, -50) }) Assert.Less(Off(corner), 0.75f, "opened " + corner);
		for (int i = 0; i < 40; i++) { v.Zoom(1.1f); Run(3); }
		Run(60); Assert.Less(Off(w.HeroPosition), 0.75f, "zoomed in");
		for (int i = 0; i < 470; i++) { w.HeroPosition += new Vector3(0.1f, 0, -0.1f); Run(1); }
		Run(60); Assert.Less(Off(w.HeroPosition), 0.75f, "at the other end");
		Vector3 a = new Vector3(0.4f, 1.1f, 0.6f); v.Grab(a, false, a);
		for (int i = 0; i < 30; i++) { a.x -= 0.02f; v.Grab(a, false, a); Run(1); }
		v.EndGrab(); Run(60);
		float x = v.Pose.RootToWorld(w.HeroPosition).x; w.HeroPosition += new Vector3(-1, 0, 0); Run(60);
		Assert.AreEqual(x, v.Pose.RootToWorld(w.HeroPosition).x, 0.01f, "sprang back");
	}

	// FAILS IF: a player whose eyes are at 1.15 m does not get standing height (1.6 m) when he chooses "Seated" in the
	// middle of a level, does not get his own height back with "Standing", the eyes jump without darkness, the darkness
	// stays, or the height follows every nod of a seated head. In the diorama: if the choice darkens the view or is lost.
	[Test] public void SeatedWorksAtOnce() {
		var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
		var v = new ViewRig(); var s = new InteractionSettings();
		Vector3 head = new Vector3(0, 1.15f, 0);
		float time = 1;
		void Run(int n) { for (int i = 0; i < n; i++) v.Update(w, s, head, Level, time += Dt, Dt); }
		float Eyes() => v.Pose.TrackingToWorld(head).y;
		Run(60);
		Assert.AreEqual(1.15f, Eyes(), 0.01f); Assert.AreEqual(0, v.Fade);
		s.Seated = true; Run(1);
		Assert.AreEqual(1.6f, Eyes(), 0.01f, "seated");
		Assert.Greater(v.Fade, 0.5f, "a jump of the eyes in plain view");
		Run(30); Assert.AreEqual(0, v.Fade, "stays dark");
		head.y = 1.05f; Run(5);
		Assert.AreEqual(1.5f, Eyes(), 0.01f, "bending down");
		head.y = 1.15f; s.Seated = false; Run(1);
		Assert.AreEqual(1.15f, Eyes(), 0.01f, "standing");
		Run(30); v.ToggleMode(time, head, Level, s); Run(60);
		Assert.AreEqual(ViewMode.Diorama, v.Mode); Assert.AreEqual(0, v.Fade);
		s.Seated = true; Run(1);
		Assert.AreEqual(0, v.Fade, "nothing moves on the tabletop");
		v.ToggleMode(time, head, Level, s); Run(60);
		Assert.AreEqual(1.6f, Eyes(), 0.01f, "after the tabletop");
	}
}
}
