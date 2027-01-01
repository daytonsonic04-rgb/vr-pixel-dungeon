// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using NUnit.Framework;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;
using T = SPDVR.Net.Terrain;

namespace SPDVR.Tests.Interaction {

public class PickingTests {
	static Pick Look(InteractionWorld w, Vector3 from, Vector3 to, bool hero = false) => CellPicker.Cast(w, from, (to - from).normalized, hero);
	static Vector3 Eye(InteractionWorld w) => w.HeroPosition + new Vector3(0, 0.75f, 0);

	// FAILS IF: a character does not win over the heap under it or the floor behind it, a heap does not win over its
	// floor, or either is still picked when a wall or closed door stands between.
	[Test] public void Priority() {
		var w = Maps.Make("#########", "#@..e...#", "#..h....#", "#+#######", "#..e.h..#", "#########");
		int mob = Maps.Cell(w, 4, 1);
		w.Heaps.Add(new PickHeap { Cell = mob });
		var p = Look(w, Eye(w), w.Centre(mob) + new Vector3(0, 0.1f, 0));
		Assert.AreEqual((PickKind.Char, mob, 10), (p.Kind, p.Cell, p.CharId));
		p = Look(w, Eye(w), w.Centre(Maps.Cell(w, 3, 2)));
		Assert.AreEqual((PickKind.Heap, Maps.Cell(w, 3, 2)), (p.Kind, p.Cell));
		p = Look(w, Eye(w), w.Centre(Maps.Cell(w, 3, 4)) + new Vector3(0, 0.5f, 0));
		Assert.AreNotEqual(PickKind.Char, p.Kind, "through the wall");
		p = Look(w, Eye(w), w.Centre(Maps.Cell(w, 1, 3)) + new Vector3(0, 0.5f, 0));
		Assert.AreEqual((PickKind.Door, Maps.Cell(w, 1, 3)), (p.Kind, p.Cell));
		// the floor right beside a mob's feet: the game would attack, so it must be announced as the mob
		w.Heaps.Clear();
		p = Look(w, w.Centre(mob) + new Vector3(0.45f, 3, 0.45f), w.Centre(mob) + new Vector3(0.45f, 0, 0.45f));
		Assert.AreEqual(PickKind.Char, p.Kind);
	}

	// FAILS IF: with a statue, barrel or the like between, the floor, an item, a creature or the foot of a wall behind it cannot be pointed at; or
	// without that it can; or the thing itself cannot be pointed at any more, at its foot or with nothing but a wall or the unknown behind it; or
	// what one uses (pot, well, barricade, rock and crystal to mine, a closed door) or a wall lets the ray through.
	[Test] public void SceneryDoesNotStopTheRay() {
		Pick To(InteractionWorld w, Vector3 at, bool past) => CellPicker.Cast(w, Eye(w), (at - Eye(w)).normalized, false, past);
		foreach (byte t in new[] { T.STATUE, T.STATUE_SP, T.REGION_DECO, T.REGION_DECO_ALT, T.CUSTOM_DECO, T.CUSTOM_DECO_WTR, T.ALCHEMY, T.WELL, T.BARRICADE, T.MINE_BOULDER, T.MINE_CRYSTAL, T.DOOR, T.WALL }) {
			bool scenery = System.Array.IndexOf(new[] { T.STATUE, T.STATUE_SP, T.REGION_DECO, T.REGION_DECO_ALT, T.CUSTOM_DECO, T.CUSTOM_DECO_WTR }, t) >= 0;
			var w = Maps.Make("#########", "#@......#", "#########");
			int thing = Maps.Cell(w, 2, 1), behind = Maps.Cell(w, 3, 1), last = Maps.Cell(w, 7, 1);
			Maps.Set(w, thing, t); w.Flags[thing] &= ~CellFlags.Passable;
			// just over its foot: the ray passes through the thing itself
			var low = w.Centre(behind) + new Vector3(-0.35f, 0, 0);
			if (w.BlockHeight(thing) > 0.4f) Assert.AreEqual(thing, To(w, low, false).Cell, "terrain " + t + ": this check sees nothing");
			var p = To(w, low, true);
			if (scenery) Assert.AreEqual((PickKind.Floor, behind), (p.Kind, p.Cell), "terrain " + t); else if (w.BlockHeight(thing) > 0.4f) Assert.AreEqual(thing, p.Cell, "terrain " + t);
			if (!scenery) continue;
			p = To(w, w.Centre(thing), true); Assert.AreEqual((PickKind.Object, thing), (p.Kind, p.Cell), "its foot, terrain " + t);
			w.Heaps.Add(new PickHeap { Cell = behind });
			p = To(w, w.Centre(behind), true); Assert.AreEqual((PickKind.Heap, behind), (p.Kind, p.Cell), "terrain " + t);
			w.Heaps.Clear(); Maps.Add(w, 10, behind, CharKind.Enemy);
			p = To(w, w.Centre(behind) + new Vector3(0, 0.2f, 0), true); Assert.AreEqual((PickKind.Char, 10), (p.Kind, p.CharId), "terrain " + t);
			w.Chars.Clear();
			for (int x = 3; x <= 7; x++) w.Flags[Maps.Cell(w, x, 1)] = CellFlags.None;
			Assert.AreEqual(To(w, low, false).Cell, To(w, low, true).Cell, "the unknown, terrain " + t);
			for (int x = 3; x <= 7; x++) Maps.Set(w, Maps.Cell(w, x, 1), T.WALL);
			Assert.AreEqual(To(w, low, false).Cell, To(w, low, true).Cell, "a wall, terrain " + t);
		}
	}

	// FAILS IF: over water, which lies lower, the cell under the ray's end on the drawn surface is not the one picked; the
	// bank in front of it is not met; or a heap on a pedestal is not hit where it is drawn, or is still hit on the floor.
	[Test] public void WaterIsLowAndPedestalsAreHigh() {
		var w = Maps.Make("########", "#@.....#", "#......#", "########");
		int water = Maps.Cell(w, 4, 1), stand = Maps.Cell(w, 5, 2);
		w.Floor = c => c == water ? -0.17f : c == stand ? 0.25f : 0;
		var far = w.Centre(water) + new Vector3(0.4f, -0.17f, 0);
		var p = Look(w, Eye(w), far);
		Assert.AreEqual((PickKind.Floor, water), (p.Kind, p.Cell)); Assert.Less((p.Point - far).magnitude, 0.01f);
		p = Look(w, w.Centre(water) + new Vector3(0, 0.6f, 0), w.Centre(water) + new Vector3(0.6f, -0.17f, 0));
		Assert.AreEqual((PickKind.Floor, water + 1), (p.Kind, p.Cell), "the bank");
		Assert.AreEqual(0.5f, p.Point.x - w.Centre(water).x, 0.01f);
		w.Heaps.Add(new PickHeap { Cell = stand });
		Vector3 level = new Vector3(0, 0.35f, 0);
		p = Look(w, w.Centre(Maps.Cell(w, 1, 2)) + level, w.Centre(stand) + level);
		Assert.AreEqual((PickKind.Heap, stand), (p.Kind, p.Cell));
	}

	// FAILS IF: a ray that is already below the floor when it reaches the model from outside (the empty space beside or before
	// the tabletop) picks any cell; or one from outside over the edge does not pick the wall there.
	[Test] public void NothingIsPickedUnderTheModel() {
		var w = Maps.Make("########", "#@.....#", "#......#", "########");
		w.WallHeight = 0.5f;
		foreach (float x in new[] { 0.5f, 2.5f, 4.3f }) foreach (float deep in new[] { 0.1f, 0.5f, 1.5f }) foreach (float row in new[] { 3.5f, 1.5f }) {
			var edge = new Vector3(x, -deep, -4); // the south side of the model
			var p = Look(w, edge + new Vector3(0, 2, -2 - row), edge);
			Assert.IsFalse(p.Hit, $"x {x}, {deep} under the edge: {p.Kind} {p.Cell}");
		}
		var top = Look(w, new Vector3(2.5f, 2, -6), new Vector3(2.5f, 0.4f, -3.9f));
		Assert.AreEqual(Maps.Cell(w, 2, 3), top.Cell);
	}

	// FAILS IF: of two mobs in line the farther is picked, or a mob in clear view cannot be picked past the edge of a nearer one.
	[Test] public void NearestOfSeveral() {
		var w = Maps.Make("##########", "#@.e.e...#", "#........#", "##########");
		Assert.AreEqual(10, Look(w, Eye(w), w.Centre(Maps.Cell(w, 5, 1)) + new Vector3(0, 0.6f, 0)).CharId);
		var from = Eye(w) + new Vector3(0, 0, -1.4f);
		Assert.AreEqual(11, Look(w, from, w.Centre(Maps.Cell(w, 5, 1)) + new Vector3(0, 0.5f, 0)).CharId);
	}

	// FAILS IF: pointing at an unseen cell says anything but Unknown, or the answer depends on what is really there.
	[Test] public void UnseenCellsTellNothing() {
		var w = Maps.Make("#######", "#@.????", "#..????", "#######");
		foreach (byte t in new[] { T.WALL, T.EMPTY, T.LOCKED_DOOR, T.ALCHEMY }) {
			for (int i = 0; i < w.Flags.Length; i++) if (!w.Known(i)) w.Terrain[i] = t;
			var p = Look(w, Eye(w), w.Centre(Maps.Cell(w, 5, 1)));
			Assert.AreEqual((PickKind.Unknown, Maps.Cell(w, 5, 1)), (p.Kind, p.Cell), "terrain " + t);
		}
	}

	// FAILS IF: on random maps and rays the grid walk disagrees with a brute-force march along the ray about the first
	// thing hit (except within 2 cm of an edge, where the march itself is not exact).
	[Test] public void AgreesWithBruteForce() {
		var r = new System.Random(3);
		int compared = 0;
		for (int n = 0; n < 4000; n++) {
			var w = RandomMap(r, 12, 9);
			var o = new Vector3((float)r.NextDouble() * 12, 0.1f + (float)r.NextDouble() * 2.5f, -(float)r.NextDouble() * 9);
			var d = new Vector3((float)r.NextDouble() * 2 - 1, (float)r.NextDouble() * 1.6f - 1.3f, (float)r.NextDouble() * 2 - 1).normalized;
			int start = w.CellAt(o);
			if (w.BlockHeight(start) > o.y) continue; // begins inside something
			var p = CellPicker.CastTerrain(w, o, d);
			const float step = 0.004f;
			int cell = -1; float at = 0; bool unsure = false;
			for (float t = 0; t < 30; t += step) {
				Vector3 q = o + d * t;
				int c = w.CellAt(q);
				if (q.y <= 0) { cell = c; at = t; break; }
				if (c < 0) { if (q.x < -1 || q.z > 1 || q.x > 13 || q.z < -10) break; continue; }
				float half = 0.5f - InteractionWorld.Inset(w.Terrain[c]);
				Vector3 off = q - w.Centre(c);
				float ox = Mathf.Abs(off.x), oz = Mathf.Abs(off.z), h = w.BlockHeight(c);
				if (h > 0 && q.y < h && ox < half && oz < half) { cell = c; at = t; break; }
			}
			if (cell >= 0) {
				Vector3 q = o + d * at, off = q - w.Centre(cell);
				unsure = Mathf.Abs(at - p.Distance) < 0.02f || Mathf.Min(0.5f - Mathf.Abs(off.x), 0.5f - Mathf.Abs(off.z)) < 0.02f;
			}
			if (cell < 0 && !p.Hit) { compared++; continue; }
			if (cell == p.Cell && Mathf.Abs(at - p.Distance) < 0.03f) { compared++; continue; }
			float ex = Mathf.Min(p.Point.x, 12 - p.Point.x), ez = Mathf.Min(-p.Point.z, 9 + p.Point.z);
			if (p.Hit) { // cutting off a corner
				Vector3 e = p.Point - w.Centre(p.Cell);
				if (Mathf.Min(Mathf.Abs(e.x), Mathf.Abs(e.z)) > 0.48f - InteractionWorld.Inset(w.Terrain[p.Cell])) unsure = true;
			}
			if (p.Hit && p.Point.y > 0 && w.BlockHeight(p.Cell) - p.Point.y < 0.02f) unsure = true; // just under a top edge
			if (unsure || cell < 0 && Mathf.Min(ex, ez) < 0.02f) continue;
			Assert.Fail($"map {n}: march {cell} at {at}, picker {p.Kind} {p.Cell} at {p.Distance}; from {o} towards {d}");
		}
		Assert.Greater(compared, 2500, "too few cases compared to mean anything");
	}

	static InteractionWorld RandomMap(System.Random r, int width, int height) {
		var rows = new string[height];
		for (int y = 0; y < height; y++) {
			var s = new char[width];
			for (int x = 0; x < width; x++) { int k = r.Next(20); s[x] = k < 4 ? '#' : k == 4 ? '+' : k == 5 ? 'S' : k == 6 ? 'A' : k == 7 ? '\'' : '.'; }
			rows[y] = new string(s);
		}
		return Maps.Make(rows);
	}

	// FAILS IF: a ray that trembles over the line between two cells changes the target back and forth, or a clear move
	// to the next cell is ignored.
	[Test] public void HoverHoldsStill() {
		var w = Maps.Make("#######", "#@....#", "#######");
		var t = new HoverTracker();
		int changes = 0, last = -1;
		for (int i = 0; i < 100; i++) {
			float x = 4 + (i % 2 == 0 ? -0.04f : 0.04f);
			t.Add(w, CellPicker.Cast(w, new Vector3(x, 2, -1.5f), new Vector3(0, -1, 0), false), i / 72f);
			if (last >= 0 && t.Current.Cell != last) changes++;
			last = t.Current.Cell;
		}
		Assert.AreEqual(0, changes);
		t.Add(w, CellPicker.Cast(w, new Vector3(4.5f, 2, -1.5f), new Vector3(0, -1, 0), false), 2);
		t.Add(w, CellPicker.Cast(w, new Vector3(3.5f, 2, -1.5f), new Vector3(0, -1, 0), false), 2.02f);
		Assert.AreEqual(Maps.Cell(w, 3, 1), t.Current.Cell);
	}

	// FAILS IF: the path hint runs through walls, unseen cells or bystanders, does not end at the target, or shows a way
	// where none is known.
	[Test] public void PathHintIsPlausible() {
		var w = Maps.Make("#######", "#@#...#", "#.#.#.#", "#.n.#.#", "#...#.#", "####??#", "#.....#", "#######");
		var path = new PathHint();
		int goal = Maps.Cell(w, 5, 4);
		path.Update(w, w.HeroCell, goal);
		Assert.IsNotEmpty(path.Cells);
		int at = w.HeroCell;
		foreach (int c in path.Cells) {
			Assert.IsTrue(w.Adjacent(at, c) && w.Known(c) && w.Passable(c) && w.CharAt(c) < 0, "step to " + c);
			at = c;
		}
		Assert.AreEqual(goal, at);
		path.Update(w, w.HeroCell, Maps.Cell(w, 3, 6));
		Assert.IsEmpty(path.Cells);
	}

	// FAILS IF: in the tabletop view, whose blocks are cut to 0.5, an aimed flight ends in another cell than in first person;
	// it does not end in a closed door or before a locked or crystal door, statue, alchemy pot or barricade; or an open door,
	// well, pedestal or unlocked exit stops it.
	[Test] public void AimStopsAtTheSameCellInBothViews() {
		var w = Maps.Make("#######", "#@....#", "#######");
		int block = Maps.Cell(w, 3, 1), target = Maps.Cell(w, 5, 1);
		var wrong = new System.Text.StringBuilder();
		foreach (float height in new[] { Coords.WallHeight, 0.5f }) {
			w.WallHeight = height;
			foreach (var (name, t, end) in new[] {
				("door", T.DOOR, block), ("locked door", T.LOCKED_DOOR, block - 1), ("crystal door", T.CRYSTAL_DOOR, block - 1),
				("statue", T.STATUE, block - 1), ("alchemy pot", T.ALCHEMY, block - 1), ("barricade", T.BARRICADE, block - 1),
				("open door", T.OPEN_DOOR, target), ("well", T.WELL, target), ("empty well", T.EMPTY_WELL, target),
				("pedestal", T.PEDESTAL, target), ("unlocked exit", T.UNLOCKED_EXIT, target) }) {
				Maps.Set(w, block, t);
				int stop = AimTrace.Stop(w, w.HeroCell, target);
				if (stop != end) wrong.Append($"{name} at height {height}: {stop}, not {end}; ");
			}
		}
		Assert.IsEmpty(wrong.ToString());
	}
}
}
