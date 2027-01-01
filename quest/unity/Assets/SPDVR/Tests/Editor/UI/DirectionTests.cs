// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SPDVR.Net;
using SPDVR.UI;
using UnityEngine;

namespace SPDVR.Tests.UI {

/// What the direction icons show and where. Without a scene, also run by Offline~/run.sh.
public class DirectionTests {
	const int N = 21;
	const float Dt = 1 / 72f;
	static readonly Vector3 Eye = new Vector3(10.5f, 0.8f, -10.5f); // cell 10,10; heading 0 is north, up on the map

	static int At(int x, int y) => x + y * N;
	static TexFrame Frame(int tex, int x = 0) => new TexFrame { TexId = tex, X = (short)x, W = 16, H = 16 };

	static GameState Floor(CellFlags all = CellFlags.InFov | CellFlags.Visited) {
		var s = new GameState { Level = new LevelState { Serial = 1, Width = N, Height = N, Terrain = new byte[N * N], Flags = new CellFlags[N * N] } };
		for (int i = 0; i < N * N; i++) s.Level.Flags[i] = all;
		s.Hero = new CharState { Id = 1, Kind = CharKind.Hero, Cell = At(10, 10) };
		return s;
	}
	static void Heap(GameState s, int cell, TexFrame f, string name, uint mul = 0xFFFFFFFF) {
		int id = 1000 + s.Heaps.Count;
		s.VisualById[id] = new VisualState { Id = id, Frame = f, Mul = mul };
		s.Heaps.Add(new HeapState { Cell = cell, VisualId = id, Count = 1, Title = name });
	}
	static SightState Enemy(int id, int cell, bool sees = false, bool noticed = false) => new SightState { Id = id, Cell = cell, Sees = sees, Noticed = noticed, Frame = Frame(5), Name = "rat " + id };

	static DirectionThing Thing(long key, float bearing, float distance = 5, DirectionClass c = DirectionClass.Thing) =>
		new DirectionThing { Key = key, Bearing = bearing, Distance = distance, Class = c, Cell = (int)key, Frame = Frame(1), Name = "" };

	/// Nothing closer than the icons are wide, in any tier of the ring.
	static void NoOverlap(DirectionRing r, string when) {
		for (int i = 0; i < r.Slots.Count; i++) for (int k = 0; k < i; k++) {
			var a = r.Slots[i]; var b = r.Slots[k];
			if (a.Tier == b.Tier) Assert.GreaterOrEqual(Mathf.Abs(LazyFollow.Wrap(a.X - b.X)), DirectionRing.StepOf(a.Tier) - 0.02f, when + ": " + a.Thing.Key + " over " + b.Thing.Key);
		}
	}
	static DirectionRing.Slot Of(DirectionRing r, long key) => r.Slots.Find(s => s.Thing.Key == key);
	// FAILS IF: a body that fades in the next cell is not noticed (the hot bar vanishes behind it), or solid, far or the hero's own ones are.
	[Test] public void FadingBodiesNearbyAreNoticed() {
		var s = new GameState { Level = new LevelState { Width = 32, Height = 32 } };
		var hero = new CharState { Cell = 10 * 32 + 10, Mul = 0xffffff40 };
		var other = new CharState { Cell = 11 * 32 + 10, Mul = 0xffffffff };
		s.Hero = hero; s.Chars.Add(hero); s.Chars.Add(other);
		Assert.IsFalse(s.FadingNear());
		other.Mul = 0xffffff80; Assert.IsTrue(s.FadingNear());
		other.Mul = 0xffffff00; Assert.IsTrue(s.FadingNear());
		other.Cell = 10 * 32 + 14; Assert.IsFalse(s.FadingNear());
	}

	static void Run(DirectionRing r, List<DirectionThing> things, float head, int frames = 150) { for (int i = 0; i < frames; i++) r.Update(things, head, Dt); }

	// FAILS IF: a bearing is not that of the thing (north 0, east 90, south 180, west -90), the blocks are not counted as the
	// game does, or what lies in the hero's own cell is not before the player.
	[Test] public void BearingsAndBlocks() {
		var s = Floor(); var f = new DirectionFinder();
		foreach (var (x, y) in new[] { (10, 5), (15, 10), (10, 15), (5, 10), (10, 10), (13, 11), (12, 12) }) Heap(s, At(x, y), Frame(1), "coins");
		f.Collect(s, Eye, 77);
		var want = new[] { 0f, 90, 180, -90, 77 };
		for (int i = 0; i < 5; i++) Assert.AreEqual(0, LazyFollow.Wrap(f.Things[i].Bearing - want[i]), 0.01f, "thing " + i);
		Assert.IsTrue(f.Things[4].Here && !f.Things[0].Here);
		Assert.AreEqual("5 5 5 5 0 3 2", string.Join(" ", f.Things.ConvertAll(t => t.Steps)));
	}

	// FAILS IF: anything that is for sale has an icon, or what lies beside it on the same floor has none.
	[Test] public void GoodsOfAShopHaveNoIcon() {
		var s = Floor(); var f = new DirectionFinder();
		for (int i = 0; i < 6; i++) { Heap(s, At(6 + i, 5), Frame(1), "thing " + i); var h = s.Heaps[i]; h.Type = (byte)(i < 5 ? 1 : 0); s.Heaps[i] = h; }
		f.Collect(s, Eye, 0);
		Assert.AreEqual(1, f.Things.Count(t => t.Class == DirectionClass.Thing)); Assert.AreEqual("thing 5", f.Things.First(t => t.Class == DirectionClass.Thing).Name);
	}

	// FAILS IF: a chest of any kind, a tomb or a skeleton has no icon with its distance, in view or at the edge.
	[Test] public void EveryChestHasAnIcon() {
		var s = Floor(); var f = new DirectionFinder(); var r = new DirectionRing();
		for (int type = 2; type <= 7; type++) { Heap(s, At(6 + type, 5), Frame(1, 16 * type), "chest " + type); var h = s.Heaps[type - 2]; h.Type = (byte)type; s.Heaps[type - 2] = h; }
		foreach (float head in new[] { 0f, 180 }) {
			f.Collect(s, Eye, head); Run(r, f.Things, head);
			for (int type = 2; type <= 7; type++) {
				var slot = r.Slots.Find(t => t.Thing.Cell == At(6 + type, 5));
				Assert.IsNotNull(slot, "type " + type);
				Assert.AreEqual((1f, 5, head > 0), (slot.Alpha, slot.Thing.Steps, slot.Out), "type " + type);
			}
		}
	}

	// FAILS IF: an enemy that sees the hero is not orange-red, one in view that has not noticed him not fainter, or one
	// elsewhere, an item or a stair not white.
	[Test] public void Colours() {
		var s = Floor(); var f = new DirectionFinder();
		s.Level.Flags[At(3, 3)] = CellFlags.Visited;
		s.Sights.Add(Enemy(1, At(10, 8), true, true));
		s.Sights.Add(Enemy(2, At(11, 8)));           // asleep
		s.Sights.Add(Enemy(3, At(12, 8), true));     // wanders by
		s.Sights.Add(Enemy(4, At(3, 3), false, true)); // behind a wall, hunts him
		var sensed = Enemy(5, At(13, 8), false, true); sensed.Sensed = true; // the same by mind vision, for which the game lights its cell
		s.Sights.Add(sensed);
		s.Ways.Add(new WayState { Cell = At(1, 1), Kind = 1, Frame = Frame(2), Name = "Exit" });
		Heap(s, At(4, 4), Frame(1), "coins");
		f.Collect(s, Eye, 0);
		DirectionTone Of(int cell) => f.Things.Find(t => t.Cell == cell).Tone;
		Assert.AreEqual((DirectionTone.Sees, DirectionTone.Unaware, DirectionTone.Unaware, DirectionTone.Plain), (Of(At(10, 8)), Of(At(11, 8)), Of(At(12, 8)), Of(At(3, 3))));
		Assert.AreEqual((DirectionTone.Plain, DirectionTone.Plain, DirectionTone.Plain), (Of(At(1, 1)), Of(At(4, 4)), Of(At(13, 8))));
	}

	// FAILS IF: anything but key and cell differs between a disguised mimic and a chest, also in the order in which they get
	// places; or one of them stays white and the other does not when out of view.
	[Test] public void AMimicIsAChest() {
		foreach (var flags in new[] { CellFlags.InFov | CellFlags.Visited, CellFlags.Visited }) {
			var s = Floor(flags); var f = new DirectionFinder();
			Heap(s, At(8, 8), Frame(1, 32), "chest");
			s.Sights.Add(new SightState { Id = 77, Cell = At(12, 8), Chest = true, Frame = Frame(1, 32), Name = "chest" });
			f.Collect(s, Eye, 0);
			Assert.AreEqual(2, f.Things.Count);
			var a = f.Things[0]; var b = f.Things[1];
			Assert.AreEqual((a.Class, a.Tone, a.Name, a.Frame, a.Distance, a.Steps, a.Here), (b.Class, b.Tone, b.Name, b.Frame, b.Distance, b.Steps, b.Here));
			Assert.AreEqual(a.Key - a.Cell, b.Key - b.Cell, "the key tells them apart");
		}
	}

	// FAILS IF: a character the game does not tell as seen, a hidden heap, or anything on an unknown cell has an icon.
	[Test] public void NothingUnseenIsShown() {
		var s = Floor(); var f = new DirectionFinder();
		var rat = new CharState { Id = 5, Kind = CharKind.Enemy, Cell = At(9, 9), Mul = 0xFFFFFFFF };
		s.Chars.Add(rat); s.CharById[5] = rat;
		Heap(s, At(8, 8), Frame(1), "coins", 0xFFFFFF30);
		s.Level.Flags[At(2, 2)] = 0;
		s.Ways.Add(new WayState { Cell = At(2, 2), Kind = 1, Frame = Frame(2), Name = "Exit" });
		s.Sights.Add(Enemy(6, At(2, 2)));
		f.Collect(s, Eye, 0);
		Assert.IsEmpty(f.Things);
	}

	// FAILS IF: an enemy that went out of sight loses its icon or keeps its colour; its icon follows it unseen; it stays when
	// the player stands where it was and it is gone, when it died, or on another floor.
	[Test] public void EnemiesAreRememberedWhereTheyWere() {
		var s = Floor(); var f = new DirectionFinder();
		s.Sights.Add(Enemy(1, At(15, 10), true, true));
		f.Collect(s, Eye, 0);
		s.Sights.Clear();
		for (int i = 0; i < N * N; i++) s.Level.Flags[i] = CellFlags.Visited;
		f.Collect(s, Eye, 0);
		Assert.AreEqual((1, At(15, 10), DirectionTone.Plain), (f.Things.Count, f.Things[0].Cell, f.Things[0].Tone));
		s.Level.Flags[At(15, 10)] |= CellFlags.InFov;
		for (int i = 0; i < DirectionFinder.GoneFrames; i++) f.Collect(s, new Vector3(14.5f, 0.8f, -10.5f), 0);
		Assert.IsEmpty(f.Things, "it is not there any more");

		s.Sights.Add(Enemy(2, At(15, 10)));
		var c = new CharState { Id = 2, Kind = CharKind.Enemy, Cell = At(15, 10) };
		s.CharById[2] = c;
		f.Collect(s, Eye, 0); Assert.AreEqual(1, f.Things.Count);
		c.Flags = CharFlags.Dying; s.Sights.Clear();
		f.Collect(s, Eye, 0); Assert.IsEmpty(f.Things, "dead");
		s.CharById.Clear();
		f.Collect(s, Eye, 0); Assert.IsEmpty(f.Things, "dead and gone");

		s.Sights.Add(Enemy(3, At(15, 10)));
		f.Collect(s, Eye, 0); Assert.AreEqual(1, f.Things.Count);
		s.Sights.Clear(); s.Level = Floor().Level;
		f.Collect(s, Eye, 0); Assert.IsEmpty(f.Things, "another floor");
	}

	// FAILS IF: an enemy that vanished in plain view, or whose cell was out of view and is in view again, keeps its icon; or one
	// that may have walked round a corner, or that the hero left behind, loses it.
	[Test] public void GhostsAreForgotten() {
		var s = Floor(); var f = new DirectionFinder();
		void Look(int frames = DirectionFinder.GoneFrames) { for (int i = 0; i < frames; i++) f.Collect(s, Eye, 0); }
		s.Sights.Add(Enemy(1, At(15, 10))); f.Collect(s, Eye, 0);
		s.Sights.Clear(); Look();
		Assert.IsEmpty(f.Things, "nowhere to go from there");
		s.Level.Flags[At(16, 10)] = CellFlags.Visited; // the corner
		for (int i = 0; i < N * N; i++) s.Level.Terrain[i] = SPDVR.Terrain.EMPTY;
		s.Sights.Add(Enemy(2, At(15, 10))); f.Collect(s, Eye, 0);
		s.Sights.Clear(); Look();
		Assert.AreEqual(1, f.Things.Count, "it may be round the corner");
		s.Level.Flags[At(15, 10)] = CellFlags.Visited; f.Collect(s, Eye, 0);
		Assert.AreEqual(1, f.Things.Count);
		s.Level.Flags[At(15, 10)] |= CellFlags.InFov; Look();
		Assert.IsEmpty(f.Things, "one sees that it is not there");
		// the hero leaves the room: that he does not see it any more is told ten frames before its cell goes dark
		s.Sights.Add(Enemy(3, At(15, 10))); Look(1);
		s.Sights.Clear(); Look(10);
		for (int i = 0; i < N * N; i++) s.Level.Flags[i] = CellFlags.Visited;
		Look();
		Assert.AreEqual(1, f.Things.Count, "left behind");
	}

	// FAILS IF: a ghost or an ally has no icon, one with the colour of an enemy, or loses it out of view; one that turns into an enemy, or the other
	// way round, has two or the wrong one; or before the things on the floor it does not come first at the side of the view.
	[Test] public void FriendsHaveIcons() {
		var s = Floor(); var f = new DirectionFinder();
		void Is(int id, CharKind k) { var c = new CharState { Id = id, Kind = k }; s.Chars.Add(c); s.CharById[id] = c; }
		SightState Friend(int id, int cell) { var x = Enemy(id, cell); x.Friend = true; return x; }
		Is(5, CharKind.Neutral); Is(6, CharKind.Ally); s.Sights.Add(Friend(5, At(15, 10))); s.Sights.Add(Friend(6, At(5, 10)));
		f.Collect(s, Eye, 0);
		Assert.AreEqual(2, f.Things.Count); foreach (var t in f.Things) Assert.AreEqual((DirectionClass.Friend, DirectionTone.Plain), (t.Class, t.Tone));
		s.Sights.Clear(); for (int i = 0; i < N * N; i++) s.Level.Flags[i] = CellFlags.Visited;
		s.CharById.Clear(); for (int i = 0; i < 60; i++) f.Collect(s, Eye, 0);
		Assert.AreEqual(2, f.Things.Count, "out of view");
		s.Level.Flags[At(15, 10)] |= CellFlags.InFov; Is(5, CharKind.Enemy); s.Sights.Add(Enemy(5, At(15, 10), true, true)); f.Collect(s, Eye, 0);
		Assert.AreEqual(1, f.Things.FindAll(t => t.Cell == At(15, 10)).Count); Assert.AreEqual((DirectionClass.Enemy, DirectionTone.Sees), (f.Things.Find(t => t.Cell == At(15, 10)).Class, f.Things.Find(t => t.Cell == At(15, 10)).Tone));
		var r = new DirectionRing(); Run(r, new List<DirectionThing> { Thing(1, 120, 2), Thing(2, 125, 9, DirectionClass.Friend) }, 0);
		Assert.AreEqual(0, Of(r, 2).Index);
	}

	// FAILS IF: an icon with room around it does not stand at the bearing of its thing with its arrow up, whatever the head does;
	// or after a step that changes the bearing by 50 degrees.
	[Test] public void EachStandsWhereItsThingIs() {
		var r = new DirectionRing();
		var things = new List<DirectionThing> { Thing(1, 0), Thing(2, 90), Thing(3, 179), Thing(4, -100) };
		foreach (float head in new[] { 0f, 45, 90, 180, -135, 0 }) {
			Run(r, things, head);
			foreach (var t in things) {
				var s = Of(r, t.Key);
				Assert.AreEqual(0, LazyFollow.Wrap(s.X - t.Bearing), 0.35f, "head at " + head);
				float rel = LazyFollow.Wrap(t.Bearing - head);
				if (Mathf.Abs(rel) > 30) continue;
				Assert.AreEqual(rel, s.Yaw, 0.35f); Assert.AreEqual(0, s.Arrow, 1);
				Assert.AreEqual((0f, 0f, false), (s.Lift, s.Clumped, s.Out));
			}
		}
		things[0] = Thing(1, 50); Run(r, things, 50);
		Assert.AreEqual(0, Of(r, 1).Yaw, 0.35f, "after a step");
	}

	// FAILS IF: in any frame of 150 random floors, while the player turns and walks, an icon is missing, there twice or over
	// another; one stands more than 14 degrees off although there is room in the three tiers; or two of a tier that are more
	// than 7 degrees apart stand in the wrong order.
	[Test] public void EverythingIsThereAndNothingOverlaps() {
		var random = new System.Random(5);
		for (int run = 0; run < 150; run++) {
			var r = new DirectionRing(); var things = new List<DirectionThing>();
			int n = run % 10 == 0 ? 120 : random.Next(1, 60), wide = run % 3 == 0 && n < 14 ? 8 : 180;
			for (int i = 0; i < n; i++) things.Add(Thing(i, random.Next(-wide, wide + 1), random.Next(1, 20), (DirectionClass)random.Next(0, 4)));
			for (int k = 0; k < 90; k++) {
				float walk = k < 40 ? 0.5f : 0;
				for (int i = 0; i < n; i++) { var t = things[i]; t.Bearing = LazyFollow.Wrap(t.Bearing + walk * (i % 3 - 1) + (float)random.NextDouble() - 0.5f); things[i] = t; }
				r.Update(things, k * 4, Dt);
				NoOverlap(r, "run " + run + " frame " + k);
				var keys = new HashSet<long>(); foreach (var s in r.Slots) Assert.IsTrue(keys.Add(s.Thing.Key));
				Assert.AreEqual(n, keys.Count, "run " + run + ": icons");
			}
			for (int i = 0; i < 200; i++) r.Update(things, 0, Dt);
			foreach (var a in r.Slots) {
				if (n < 60) Assert.LessOrEqual(Mathf.Abs(LazyFollow.Wrap(a.X - a.Thing.Bearing)), 14, "run " + run + " with " + n);
				foreach (var b in r.Slots) {
					float apart = LazyFollow.Wrap(b.Thing.Bearing - a.Thing.Bearing);
					if (a.Tier == b.Tier && apart > 7 && apart < 90) Assert.Greater(LazyFollow.Wrap(b.X - a.X), 0, "run " + run + ": order");
				}
			}
		}
	}

	// FAILS IF: of 12 things in one direction a stair or an enemy is not in the lowest tier, or there a farther item stands below
	// a nearer one.
	[Test] public void TheNearestAreLowest() {
		var r = new DirectionRing(); var things = new List<DirectionThing>();
		for (int i = 0; i < 10; i++) things.Add(Thing(i, i - 5, 1 + 2 * i));
		things.Add(Thing(20, 2, 40, DirectionClass.Way)); things.Add(Thing(21, -2, 30, DirectionClass.Enemy));
		Run(r, things, 0);
		Assert.AreEqual((0, 0), (Of(r, 20).Tier, Of(r, 21).Tier));
		for (int i = 1; i < 10; i++) Assert.GreaterOrEqual(Of(r, i).Tier, Of(r, i - 1).Tier, "thing " + i);
		Assert.Greater(Of(r, 9).Tier, 0, "this check sees nothing");
	}

	// FAILS IF: while the head trembles, with things in the same direction, equally far, straight behind and at the edge of view,
	// an icon changes its tier, its side or its neighbours, goes into or out of a clump, or moves more than a degree on the ring.
	[Test] public void StandsStill() {
		var random = new System.Random(3);
		var r = new DirectionRing(); var first = new List<DirectionThing>();
		for (int i = 0; i < 14; i++) first.Add(Thing(i, i < 9 ? 10 : -160 + 35 * i, 4));
		first.Add(Thing(20, 180)); first.Add(Thing(21, 32)); first.Add(Thing(22, -32)); first.Add(Thing(23, -16)); first.Add(Thing(24, 178));
		var things = new List<DirectionThing>(first);
		Run(r, things, 0, 300);
		string Now() { string t = ""; var l = new List<DirectionRing.Slot>(r.Slots); l.Sort((a, b) => a.Tier != b.Tier ? a.Tier - b.Tier : a.X.CompareTo(b.X)); foreach (var s in l) t += s.Thing.Key + (s.Out ? s.Side == 0 ? "l" : "r" : "") + " "; return t; }
		string order = Now(); var xs = new List<float>(); foreach (var s in r.Slots) xs.Add(s.X);
		for (int k = 0; k < 600; k++) {
			for (int i = 0; i < things.Count; i++) {
				var t = first[i];
				t.Bearing = LazyFollow.Wrap(t.Bearing + (float)random.NextDouble() - 0.5f); t.Distance += (float)random.NextDouble() * 0.4f - 0.2f;
				things[i] = t;
			}
			r.Update(things, (float)random.NextDouble() * 2 - 1, Dt);
			if (k % 20 == 0) Assert.AreEqual(order.Length, Now().Length);
			for (int i = 0; i < xs.Count; i++) Assert.AreEqual(0, LazyFollow.Wrap(xs[i] - r.Slots[i].X), 1, "frame " + k + ", icon " + i);
		}
		Assert.AreEqual(order, Now());
	}

	// FAILS IF: the icon under the ray moves while others come, go and push, or those do not appear meanwhile; or a hand that rests
	// on it for four seconds still keeps it from its place.
	[Test] public void HoldsStillUnderTheRay() {
		var r = new DirectionRing(); var things = new List<DirectionThing> { Thing(1, -4), Thing(2, 0), Thing(3, 4) };
		Run(r, things, 0);
		float x = Of(r, 2).X; int tier = Of(r, 2).Tier;
		things[1] = Thing(2, 6); things.Add(Thing(4, 1, 1)); things.Add(Thing(5, 2, 1, DirectionClass.Enemy)); things.RemoveAt(0);
		for (int i = 0; i < 100; i++) { r.Update(things, 0, Dt, 2); Assert.AreEqual((x, tier), (Of(r, 2).X, Of(r, 2).Tier)); NoOverlap(r, "frame " + i); }
		Assert.AreEqual(4, r.Slots.Count); Assert.AreEqual(1, Of(r, 5).Alpha);
		var alone = new DirectionRing(); things = new List<DirectionThing> { Thing(1, 0) };
		Run(alone, things, 0); things[0] = Thing(1, 9);
		for (int i = 0; i < 180; i++) alone.Update(things, 0, Dt, 1);
		Assert.AreEqual(0, Of(alone, 1).X, 0.35f);
		for (int i = 0; i < 110; i++) alone.Update(things, 0, Dt, 1);
		Assert.AreEqual(9, Of(alone, 1).X, 0.35f);
	}

	/// Five crabs before the player, and things among and around them.
	static List<DirectionThing> Crabs() {
		var l = new List<DirectionThing>();
		for (int i = 0; i < 5; i++) { var t = Thing(i, -20 + 10 * i, 3 + i % 2, DirectionClass.Enemy); t.Tone = DirectionTone.Sees; l.Add(t); }
		l.Add(Thing(10, -12, 2)); l.Add(Thing(11, 3, 1)); l.Add(Thing(12, 16, 5)); // coins, a potion, a key
		l.Add(Thing(13, 130, 4)); l.Add(Thing(14, 170, 6));                        // a sword and a chest elsewhere
		return l;
	}

	// FAILS IF: after a turn of 135 degrees to the right the five crabs are not the first five circles on the left, before the
	// items, not all eight are there, the distance of one lies over the circle of another, an arrow does not point to its thing, the icons that are in view
	// now are not at their bearings; or turning back does not put all of them where they were.
	[Test] public void CrabsGatherAtTheLeft() {
		var r = new DirectionRing(); var things = Crabs();
		Run(r, things, 0);
		Assert.AreEqual((0, 2), (r.Count[0], r.Count[1]), "before");
		var before = new Dictionary<long, float>(); foreach (var s in r.Slots) before[s.Thing.Key] = s.Yaw;
		for (int i = 0; i < 90; i++) r.Update(things, i * 1.5f, Dt);
		Run(r, things, 135);
		Assert.AreEqual((8, 1), (r.Count[0], r.Count[1])); // the chest, 35 degrees to the right, is just out of view
		var left = r.Slots.FindAll(s => s.Out && s.Side == 0);
		left.Sort((a, b) => a.Index - b.Index);
		for (int i = 0; i < 8; i++) {
			var s = left[i];
			Assert.AreEqual((i, i < 5 ? DirectionClass.Enemy : DirectionClass.Thing), (s.Index, s.Thing.Class));
			Assert.AreEqual((1f, 1f), (s.Alpha, s.Clumped));
			Assert.AreEqual(0, LazyFollow.Wrap(s.Arrow - (s.Thing.Bearing - 135)), 0.5f, "arrow");
			Assert.That(s.Yaw, NUnit.Framework.Is.InRange(-36f, -16f));
			for (int k = 0; k < i; k++) Assert.GreaterOrEqual(new Vector2((s.Yaw - left[k].Yaw) * DirectionRing.ClumpCos, s.Lift - left[k].Lift).magnitude, 2 * 1.6f * DirectionRing.ClumpSize, "circles overlap");
			foreach (var o in left) if (o != s) {
				float z = DirectionRing.ClumpSize, across = Mathf.Abs(o.Yaw - s.Yaw) * DirectionRing.ClumpCos - DirectionIcons.NumberWidth(12) / 2 * z, along = Mathf.Abs(o.Lift - s.Lift + DirectionIcons.NumberAt * z) - DirectionIcons.NumberH / 2 * z;
				Assert.Greater(new Vector2(Mathf.Max(0, across), Mathf.Max(0, along)).magnitude, 1.6f * z, "a distance over a circle");
			}
		}
		Assert.AreEqual(-5, Of(r, 13).Yaw, 0.4f);
		for (int i = 90; i >= 0; i--) r.Update(things, i * 1.5f, Dt);
		Run(r, things, 0);
		foreach (var s in r.Slots) Assert.AreEqual(before[s.Thing.Key], s.Yaw, 0.7f, "turned back: " + s.Thing.Key);
	}

	// FAILS IF: while the head turns to and fro at 135 degrees a second, an icon is missing or doubled, or jumps: moves in the view
	// by more than the head did and what the way into the clump takes (40 degrees in 0.3 s, eased).
	[Test] public void TheWayIntoTheClumpIsSmooth() {
		var r = new DirectionRing(); var things = Crabs(); things.RemoveRange(8, 2); // none that goes round the back
		Run(r, things, 0);
		var last = new Dictionary<long, Vector2>();
		for (int k = 0; k < 4 * 72; k++) {
			float head = 67.5f * (1 - Mathf.Cos(k / 72f * Mathf.PI));
			r.Update(things, head, Dt);
			Assert.AreEqual(things.Count, r.Slots.Count);
			foreach (var s in r.Slots) {
				var at = new Vector2(s.Yaw, s.Lift);
				if (last.TryGetValue(s.Thing.Key, out var was)) Assert.LessOrEqual((at - was).magnitude, 3 + 3.5f, "frame " + k + ": " + s.Thing.Key + " at " + at + " was at " + was);
				last[s.Thing.Key] = at;
				Assert.Greater(s.Alpha, 0.99f);
			}
		}
	}

	// FAILS IF: a thing behind the player changes sides before it is clearly on the other one, or never does.
	[Test] public void SidesAreKeptAtTheBack() {
		var r = new DirectionRing(); var things = new List<DirectionThing> { Thing(1, 180) };
		Run(r, things, 2);
		int side = Of(r, 1).Side, flips = 0, now = side;
		for (int k = 0; k < 400; k++) { r.Update(things, 10 * Mathf.Sin(k * 0.3f), Dt); if (Of(r, 1).Side != now) { now = Of(r, 1).Side; flips++; } }
		Assert.AreEqual(0, flips);
		Run(r, things, side == 1 ? -30 : 30); Assert.AreEqual(1 - side, Of(r, 1).Side);
	}

	// FAILS IF: the distance is not written as blocks with an m; or it changes when the head turns and the icon goes to the edge.
	[Test] public void TheDistanceIsTheSameAtTheEdge() {
		Assert.AreEqual("1m 5m 12m", DirectionIcons.Number(1) + " " + DirectionIcons.Number(5) + " " + DirectionIcons.Number(12));
		var s = Floor(); var f = new DirectionFinder(); var r = new DirectionRing();
		Heap(s, At(10, 5), Frame(1), "coins"); Heap(s, At(11, 7), Frame(1), "coins");
		foreach (float head in new[] { 0f, 120, -120 }) {
			f.Collect(s, Eye, head); Run(r, f.Things, head);
			Assert.AreEqual(head != 0, r.Slots[0].Out);
			Assert.AreEqual((5, 3), (r.Slots[0].Thing.Steps, r.Slots[1].Thing.Steps), "head at " + head);
		}
	}

	// FAILS IF: of 30 things behind not exactly the 13 circles there is room for are seen, or a nearer one is left out for a farther one.
	[Test] public void TheNearestHaveTheCircles() {
		var r = new DirectionRing(); var things = new List<DirectionThing>();
		for (int i = 0; i < 30; i++) things.Add(Thing(i, -60 - 3 * i, 30 - i));
		Run(r, things, 0);
		Assert.AreEqual((30, 13), (r.Count[0], r.Slots.FindAll(s => s.Alpha > 0).Count));
		foreach (var s in r.Slots) Assert.AreEqual(s.Thing.Key >= 17, s.Alpha > 0, "thing " + s.Thing.Key);
	}

	// FAILS IF: an enemy that notices the hero behind his back does not pulse, or never stops; or all do when the icons come back
	// after a window.
	[Test] public void NoticingCatchesTheEye() {
		var r = new DirectionRing(); var things = new List<DirectionThing> { Thing(1, 120, 5, DirectionClass.Enemy) };
		Run(r, things, 0); Assert.AreEqual(0, Of(r, 1).Pulse);
		var t = things[0]; t.Tone = DirectionTone.Sees; things[0] = t;
		r.Update(things, 0, Dt); Assert.Greater(Of(r, 1).Pulse, 0.9f);
		Run(r, things, 0); Assert.AreEqual(0, Of(r, 1).Pulse);
		r.Clear(); r.Update(things, 0, Dt); Assert.AreEqual(0, Of(r, 1).Pulse);
	}
}
}
