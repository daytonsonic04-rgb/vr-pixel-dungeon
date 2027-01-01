// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Logic of the effects, without drawing. Runs in Unity's test runner and, in seconds, with Offline~/run.sh.
// FAILS IF: any assertion below fails; the comment over each test says what that would mean for the player.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Fx;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Fx {

public class FxLogicTests {
	const float Dt = 1f / 60;

	/// A 12 x 12 room: walls all round and row 0..1, floor inside, a pit at (8,8).
	static LevelState Room() {
		var l = new LevelState { Width = 12, Height = 12, ViewDistance = 8, Terrain = new byte[144], Flags = new CellFlags[144], Fog = new uint[144] };
		for (int i = 0; i < 144; i++) {
			int x = i % 12, y = i / 12;
			bool wall = x == 0 || y <= 1 || x == 11 || y == 11;
			l.Terrain[i] = wall ? Terrain.WALL : Terrain.EMPTY;
			l.Flags[i] = CellFlags.InFov | CellFlags.Visited;
		}
		l.Terrain[8 * 12 + 8] = Terrain.CHASM;
		return l;
	}

	static CharState Char(int id, int x, int y, CharKind kind = CharKind.Enemy) {
		// CharSprite.worldToCamera: centred, lower edge 6 px above that of the cell
		var c = new CharState { Id = id, Kind = kind, Cell = y * 12 + x, W = 12, H = 15, X = x * 16 + 8 };
		c.Y = y * 16 + 16 - 6 - c.H / 2;
		c.SmoothX = c.X; c.SmoothY = c.Y;
		return c;
	}

	static FxPlacer Placer(LevelState l, FxView v, params CharState[] chars) {
		var p = new FxPlacer { View = v };
		var map = new Dictionary<int, CharState>();
		CharState hero = null;
		foreach (var c in chars) { map[c.Id] = c; if (c.Kind == CharKind.Hero) hero = c; }
		p.SetWorld(l, new List<CharState>(chars), map, hero);
		return p;
	}

	static readonly FxView Above = new FxView { Head = new Vector3(5, 6, -12), Forward = new Vector3(0, -0.7f, 0.7f), CellMetres = 0.12f };

	static VisualState Visual(float x, float y, VisualLayer layer, float size = 4) => new VisualState {
		Id = 1, Class = VisualClass.Particle, Layer = layer, OwnerChar = -1, X = x, Y = y, SmoothX = x, SmoothY = y, W = size, H = size,
		Mul = 0xFFFFFFFF, Add = 0x80808080, Z = float.NaN };

	static void Move(VisualState v, float x, float y) { v.X = v.SmoothX = x; v.Y = v.SmoothY = y; }

	static MotionStyle StyleOf(float vx, float vy, float ax, float ay) {
		var t = new FxTrack();
		float x = 80, y = 80;
		var v = Visual(x, y, VisualLayer.Emitter);
		t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, 7);
		for (int i = 0; i < 4; i++) {
			vx += ax * Dt; vy += ay * Dt; x += vx * Dt; y += vy * Dt;
			Move(v, x, y);
			Assert.IsFalse(t.Advance(v, Dt), "a steady particle was taken for a new one");
		}
		return FxTrack.Classify(t.Vx, t.Vy, t.Ax, t.Ay);
	}

	/// FAILS IF a flame, blood drop or snowflake would slide over the floor, or wind and gathering sparks climb into the air.
	[Test] public void MotionIsReadAsHeightOrDepth() {
		Assert.AreEqual(MotionStyle.Vertical, StyleOf(0, 0, 0, -80), "flame");                 // FlameParticle
		Assert.AreEqual(MotionStyle.Vertical, StyleOf(30, -40, 0, 100), "blood and splashes");  // Splash, BloodParticle.burst
		Assert.AreEqual(MotionStyle.Vertical, StyleOf(0, 6, 0, 0), "snow");                     // SnowParticle
		Assert.AreEqual(MotionStyle.Vertical, StyleOf(2, -20, 0, 0), "rising elmo");
		Assert.AreEqual(MotionStyle.Vertical, StyleOf(0, 0, 0, 0), "standing web");
		Assert.AreEqual(MotionStyle.Planar, StyleOf(12, 5, 6, 2), "wind");                      // WindParticle
		Assert.AreEqual(MotionStyle.Planar, StyleOf(-60, 40, 0, 0), "sparks that gather sideways");
	}

	/// FAILS IF a recycled particle would streak across the room (jump missed), or if normal motion restarts a particle.
	[Test] public void RecycledParticlesAreNoticed() {
		var v = Visual(40, 40, VisualLayer.Emitter);
		var t = new FxTrack();
		t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, 1);
		for (int i = 1; i < 10; i++) { Move(v, 40 + i * 1.5f, 40 - i * 0.5f); v.W = 4 - i * 0.3f; Assert.IsFalse(t.Advance(v, Dt), "step " + i); }
		Move(v, 90, 70); v.W = 4;
		Assert.IsTrue(t.Advance(v, Dt), "jump across the room");
		// a slow frame: three ticks' way in one
		t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, 2);
		Move(v, 91, 70); t.Advance(v, Dt); Move(v, 92, 70); t.Advance(v, Dt);
		Move(v, 95, 70);
		Assert.IsFalse(t.Advance(v, Dt * 3), "a slow frame was taken for a new particle");
	}

	/// FAILS IF effects in cells that the 2D game covers with fog could be seen, or effects above the fog were hidden.
	[Test] public void FogHidesWhatTheGameHides() {
		var l = Room();
		int dark = 5 * 12 + 5;
		l.Fog[dark] = 0xFF000000;
		var p = Placer(l, Above, Char(3, 5, 5));
		foreach (var layer in new[] { VisualLayer.Emitter, VisualLayer.Gas, VisualLayer.FloorEmitter, VisualLayer.Effect, VisualLayer.LevelVisual, VisualLayer.LevelWallVisual }) {
			var v = Visual(5 * 16 + 1.5f, 5 * 16 + 1.5f, layer);
			var t = new FxTrack();
			t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, 1);
			p.Begin(v, t, false);
			Assert.AreEqual(0, p.Fog(v, t), 1e-4, layer.ToString());
			Move(v, 5 * 16 + 1.5f, 5 * 16 - 9); // it rises on the 2D screen into the next, visible cell: still the dark cell's
			Assert.AreEqual(0, p.Fog(v, t), 1e-4, layer + " after rising");
		}
		var s = Visual(88, 88, VisualLayer.Spell);
		var st = new FxTrack();
		st.Begin(s, new FxIdentity { Kind = FxKind.SpellIcon }, 1);
		Assert.AreEqual(1, p.Fog(s, st), "above the fog");
		l.Fog[dark] = 0x80000000;
		var g = Visual(88, 88, VisualLayer.Gas); var gt = new FxTrack();
		gt.Begin(g, new FxIdentity { Kind = FxKind.Speck, Sub = SpeckSheet.Steam }, 1); p.Begin(g, gt, false);
		Assert.AreEqual(0.5f, p.Fog(g, gt), 0.01f, "half fog");
	}

	/// FAILS IF a wall torch would hang inside the wall, in mid-air or on a side nobody can see.
	[Test] public void WallThingsStickToAVisibleFace() {
		var l = Room();
		var p = Placer(l, Above);
		var v = Visual(5 * 16 + 9, 1 * 16 + 10, VisualLayer.LevelVisual); // Torch in SewerLevel/PrisonLevel: tile centre +1,+2
		var t = new FxTrack();
		t.Begin(v, new FxIdentity { Kind = FxKind.Halo }, 1);
		p.Begin(v, t, false);
		var at = p.Place(v, t);
		Assert.AreEqual(FxAnchor.Wall, t.Anchor);
		Assert.AreEqual(-2 - 0.05f, at.z, 0.02f, "south face of row 1");
		Assert.AreEqual(5.56f, at.x, 0.01f);
		Assert.That(at.y, Is.InRange(0.3f, 0.9f), "lower half of the tile, lower half of the wall");
		// left wall: only its east side is open
		var w = Visual(8, 5 * 16 + 4, VisualLayer.LevelVisual);
		t.Begin(w, new FxIdentity { Kind = FxKind.Halo }, 2); p.Begin(w, t, false);
		at = p.Place(w, t);
		Assert.AreEqual(1.05f, at.x, 0.02f, "east face of the left wall");
	}

	/// FAILS IF things on a character float beside it, below the floor or far above its head.
	[Test] public void BodyEffectsStayOnTheBody() {
		var c = Char(3, 6, 6);
		var p = Placer(Room(), Above, c);
		var middle = FxPlacer.Middle(c);
		Assert.AreEqual(6.5f, middle.x, 1e-3); Assert.AreEqual(-6.5f, middle.z, 0.02f, "a character stands in the middle of its cell");
		for (uint seed = 1; seed < 40; seed++) {
			var v = Visual(c.X + 5, c.Y - 6, VisualLayer.Emitter);
			v.OwnerChar = 3;
			var t = new FxTrack();
			t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, seed * 7919); p.Begin(v, t, false);
			var at = p.Place(v, t);
			Assert.AreEqual(5 / 16f, new Vector2(at.x - middle.x, at.z - middle.z).magnitude, 0.01f);
			Assert.That(at.y, Is.InRange(0.6f, 1f));
		}
	}

	/// FAILS IF magic bolts are not recognised (they would crawl over the floor), or a burning cell is taken for one.
	[Test] public void BoltsAreRecognisedAndFiresAreNot() {
		var rnd = new System.Random(5);
		var f = new TrailFinder();
		float sx = 3 * 16 + 8, sy = 4 * 16 + 1.6f, dirX = 0.8f, dirY = 0.6f, travelled = 0, next = 0;
		int born = 0, found = 0;
		for (float time = 0; time < 0.4f; time += Dt) {
			f.Tick(Dt);
			travelled = 200 * time;
			while (next <= time) {
				float x = sx + dirX * travelled + rnd.Next(-2, 3), y = sy + dirY * travelled + rnd.Next(-2, 3);
				born++;
				if (f.Born(x, y, TrailFinder.RaisedCentre(x, y) || born < 3)) found++;
				next += 0.015f;
			}
		}
		Assert.GreaterOrEqual(found, born * 0.8f, found + " of " + born + " particles of a bolt");
		f = new TrailFinder();
		found = born = 0;
		for (int i = 0; i < 600; i++) {
			f.Tick(Dt);
			if (i % 2 == 0) { float x = 80 + (float)rnd.NextDouble() * 16, y = 80 + (float)rnd.NextDouble() * 16; born++; if (f.Born(x, y, TrailFinder.RaisedCentre(x, y))) found++; }
		}
		Assert.LessOrEqual(found, born * 0.15f, found + " of " + born + " flames of a standing fire");
	}

	/// FAILS IF a thrown weapon would start away from the hand, dive into the floor, hit the ceiling or miss body height.
	[Test] public void ThrownThingsFlyFromTheHandToTheTarget() {
		var hero = Char(1, 2, 6, CharKind.Hero); var foe = Char(2, 8, 6);
		foreach (float spin in new[] { 0f, 720f, 2160f }) {
			var view = new FxView { FirstPerson = true, Head = new Vector3(2.5f, 0.85f, -6.5f), Forward = new Vector3(1, 0, 0), HasHand = true, Hand = new Vector3(2.7f, 0.6f, -6.7f), CellMetres = 2 };
			var p = Placer(Room(), view, hero, foe);
			var v = Visual(hero.X, hero.Y, VisualLayer.Mob, 16);
			var t = new FxTrack();
			t.Begin(v, new FxIdentity { Kind = FxKind.Item }, 9); p.Begin(v, t, false);
			Move(v, hero.X + 4, hero.Y); v.Angle = spin * Dt; t.Advance(v, Dt);
			p.BeginProjectile(t);
			Move(v, hero.X, hero.Y);
			Assert.Less((p.Place(v, t) - view.Hand).magnitude, 0.05f, "start");
			for (float s = 0; s <= 96; s += 4) {
				Move(v, hero.X + s, hero.Y);
				var at = p.Place(v, t);
				Assert.That(at.y, Is.InRange(0.3f, 1.4f), "height after " + s + " px, spin " + spin);
			}
			Move(v, foe.X, foe.Y);
			Assert.Less((p.Place(v, t) - FxPlacer.Middle(foe)).magnitude, 0.2f, "end");
		}
	}

	/// FAILS IF who throws a thing or is its target sees the flat picture edge-on (less than a fifth of its face), or a dart
	/// does not point along its way.
	[Test] public void ThrownThingsAreSeenFromBehindAndBefore() {
		foreach (float spin in new[] { 0f, 720f }) foreach (float turn in new[] { 0f, 40f, 90f, 200f }) {
			var dir = FxMath.Yaw(turn) * new Vector3(1, 0, 0);
			var t = new FxTrack { PathDir = new Vector2(dir.x, -dir.z), AngularSpeed = spin, Age = 0.1f };
			foreach (float along in new[] { -1.5f, 1.5f }) { // behind it, before it
				var at = new Vector3(5, 0.55f, -5); var head = at + dir * along + new Vector3(0, 0.3f, 0);
				var q = FxPlacer.Flight(t, at, head);
				Assert.Greater(Math.Abs(Vector3.Dot(q * new Vector3(0, 0, 1), (at - head).normalized)), 0.19f, "spin " + spin + " turn " + turn + " along " + along);
				if (spin == 0) Assert.Greater(Vector3.Dot(q * new Vector3(0.7071f, 0.7071f, 0), dir), 0.99f, "the tip");
			}
		}
	}

	/// FAILS IF a number sinks into a creature that walks on, drifts away from it, falls to the floor when it dies, or is
	/// taken for that of a neighbour because the creature is still on its way.
	[Test] public void NumbersStayOverTheirCreature() {
		var c = Char(3, 5, 5); var other = Char(4, 5, 7);
		var p = Placer(Room(), Above, c, other);
		c.Y += 16; c.SmoothY += 16; // it steps from (5,6) to (5,5), and the game shows the word over (5,5)
		float head = 5 * 16 + 10 - c.H;
		var v = Visual(5 * 16 + 8, head - 3, VisualLayer.Status); v.Class = VisualClass.Text;
		var t = new FxTrack();
		t.Begin(v, new FxIdentity { Kind = FxKind.Text }, 1); p.Begin(v, t, false);
		Assert.AreEqual(3, t.Owner);
		float start = p.PlaceUpright(v, t).y;
		Assert.AreEqual((c.H + 3) / 16, start, 0.01f, "over its head");
		c.Y -= 16; c.SmoothY -= 16; Move(v, v.X, v.Y - 8);
		var at = p.PlaceUpright(v, t);
		Assert.AreEqual(start + 0.5f, at.y, 0.01f, "half a cell higher after its step"); Assert.AreEqual(-5.5f, at.z, 0.02f);
		c.X += 16; c.SmoothX += 16;
		Assert.AreEqual(0, p.SideOffset(v, t), 0.01f, "beside it"); at = p.PlaceUpright(v, t);
		p.SetWorld(Room(), new List<CharState> { other }, new Dictionary<int, CharState> { [4] = other }, null);
		Assert.Less((p.PlaceUpright(v, t) - at).magnitude, 1e-3, "the creature is gone");
		// struck by a stone while it stood in (5,6); in the same tick it began to walk to (5,5) (numbers of the real game)
		c = Char(3, 5, 5); c.Y += 8; c.SmoothY = c.Y;
		p = Placer(Room(), Above, c, other);
		foreach (float h in new[] { 6.67f, 8f }) { // the number and its icon
			v = Visual(5 * 16 + 5, 6 * 16 + 10 - c.H - 7.4f + h / 2, VisualLayer.Status, h);
			t.Begin(v, new FxIdentity { Kind = FxKind.StatusIcon }, 1); p.Begin(v, t, false);
			Assert.AreEqual(3, t.Owner, "whose number");
			Assert.AreEqual((c.H + 7.4f - h / 2) / 16, p.PlaceUpright(v, t).y, 0.01f, "over the head from the first moment");
		}
	}

	/// FAILS IF beams and bolts would not end on the bodies they join.
	[Test] public void BoltsJoinBodies() {
		var a = Char(1, 2, 6); var b = Char(2, 8, 6);
		var p = Placer(Room(), Above, a, b);
		Assert.Less((p.EndPoint(b.X + 2, b.Y - 3) - FxPlacer.Middle(b)).magnitude, 1e-3);
		var free = p.EndPoint(5 * 16 + 8, 4 * 16 + 1.6f); // a raised tile centre
		Assert.AreEqual(-4.5f, free.z, 0.02f);
	}

	/// FAILS IF the lightning of the DM-100 does not start at its eye (DM100Sprite.zap: 1 px beside and 6 or 8 px above its middle), or any
	/// other bolt does not start in the middle of who casts it.
	[Test] public void LightningStartsAtTheEye() {
		var a = Char(1, 2, 6); var b = Char(2, 8, 6);
		var p = Placer(Room(), Above, a, b);
		foreach (int up in new[] { 6, 8 }) {
			var s = p.StartPoint(a.X + 1, a.Y - up) - FxPlacer.Middle(a);
			Assert.AreEqual(0, s.x, 1e-3); Assert.AreEqual(0, s.z, 1e-3);
			Assert.AreEqual(up / 16f, s.y, 0.07f);
		}
		Assert.Less((p.StartPoint(a.X, a.Y) - FxPlacer.Middle(a)).magnitude, 1e-3);
	}

	/// FAILS IF a flash could be brighter than 35 % or come more than three times in a second: a risk for some players.
	[Test] public void FlashesAreSoftAndRare() {
		var f = new FlashModel();
		int shown = 0; float top = 0;
		for (int i = 0; i < 180; i++) { if (f.Flash(0xFFFFFFFF)) shown++; f.Update(Dt); top = Math.Max(top, f.Alpha); }
		Assert.LessOrEqual(shown, 9, "in three seconds"); Assert.GreaterOrEqual(shown, 6);
		Assert.LessOrEqual(top, 0.35f); Assert.Greater(top, 0.2f);
		for (int i = 0; i < 60; i++) f.Update(Dt);
		Assert.AreEqual(0, f.Alpha, 1e-4, "it must end");
		Assert.IsTrue(f.Flash(0x400000)); // a light wound: quarter red, no alpha
		f.Update(0.05f);
		Assert.Greater(f.Color.r, 0.99f); Assert.Less(f.Alpha, 0.2f, "a scratch must not flash like a deadly blow");
	}

	/// FAILS IF a flash that covers is taken for one that adds light or the other way round, a dark one is lost (MonkEnergy),
	/// or a flash that the original does not show either, flash(0, false) of YogFist, darkens the view.
	[Test] public void FlashesAddLightOrCover() {
		var hints = new InferredFxHints(new GameState());
		Assert.IsTrue(hints.FlashAddsLight(new GameEvent { Name = "flash", A = -1, B = 1 }));
		Assert.IsFalse(hints.FlashAddsLight(new GameEvent { Name = "flash", A = -1, B = 0 }));
		var f = new FlashModel();
		Assert.IsTrue(f.Flash(0x88000000, false)); f.Update(0.05f);
		Assert.IsFalse(f.AddsLight); Assert.AreEqual(0, f.Color.r); Assert.That(f.Alpha, Is.InRange(0.2f, 0.35f));
		f = new FlashModel();
		Assert.IsFalse(f.Flash(0, false)); Assert.IsFalse(f.Flash(0x88000000, true)); f.Update(0.05f); Assert.AreEqual(0, f.Alpha);
		Assert.IsTrue(f.Flash(0xFFFFFF)); Assert.IsTrue(f.AddsLight);
	}

	static BuffState Buff(int icon, uint tint = 0xFFFFFFFF) => new BuffState { Icon = (short)icon, Tint = tint, Name = "buff" };

	/// FAILS IF blindness, vertigo, roots, charm, hex or slow cannot be felt in first person, a harmless buff with the icon of
	/// Slow (an hourglass) is felt as Slow, or two of the six feel the same.
	[Test] public void BuffsAreFelt() {
		var icons = new[] { (16, HeroEffect.Blind), (33, HeroEffect.Vertigo), (11, HeroEffect.Rooted), (21, HeroEffect.Charmed), (47, HeroEffect.Hexed), (7, HeroEffect.Slowed) };
		var looks = new HashSet<string>();
		foreach (var (icon, effect) in icons) {
			uint e = HeroFeel.Effects(0, new List<BuffState> { Buff(5), Buff(icon, icon == 7 ? 0xFF5433FF : 0xFFFFFFFF) });
			Assert.AreEqual(1u << (int)effect, e, effect.ToString());
			var f = new HeroFeel();
			for (int i = 0; i < 30; i++) f.Update(Dt, e);
			Assert.Greater(f.Edge.a, 0.25f, effect + ": the edge of view"); Assert.Less(f.HandMul.g, 0.8f, effect + ": the hands");
			Assert.IsTrue(looks.Add(f.Style + " " + f.Edge), effect + " looks like another");
			for (int i = 0; i < 30; i++) f.Update(Dt, 0);
			Assert.AreEqual(0, f.Edge.a, 1e-4, effect + " must end"); Assert.AreEqual(1, f.HandMul.g, 1e-4);
		}
		Assert.AreEqual(0, HeroFeel.Effects(0, new List<BuffState> { Buff(7), Buff(7, 0xFFFF00FF), Buff(7, 0xFF8000FF) }), "haste is not slowness");
	}

	/// FAILS IF one of several effects at once is never shown, or the edge of view jumps by more than a tenth in a frame.
	[Test] public void EffectsTakeTurns() {
		var f = new HeroFeel();
		uint all = 1u << (int)HeroEffect.Burning | 1u << (int)HeroEffect.Blind | 1u << (int)HeroEffect.Slowed;
		uint seen = 0; float last = 0;
		for (int i = 0; i < 60 * 10; i++) {
			f.Update(Dt, all);
			if (f.Strength > 0.99f) seen |= 1u << f.Shown;
			Assert.LessOrEqual(Math.Abs(f.Strength - last), 0.1f); last = f.Strength;
		}
		Assert.AreEqual(all, seen);
	}

	/// The player stands in (6,6) and looks north.
	static readonly FxView Inside = new FxView { FirstPerson = true, Head = new Vector3(6.5f, 0.8f, -6.5f), Forward = new Vector3(0, 0, 1), CellMetres = 2 };

	/// FAILS IF danger beside or behind the player has no arrow at that side, one for something in view appears, an enemy
	/// hides a cell about to be struck, or the arrow stays when the danger is over.
	[Test] public void DangerBehindHasAnArrow() {
		var a = new EdgeArrows();
		void Frames(Action add) { for (int i = 0; i < 40; i++) { a.Begin(); add?.Invoke(); a.End(Dt); } }
		Frames(() => a.Add(Inside, new Vector3(6.5f, 0.5f, -3.5f), GuideKind.Danger, 1));
		Assert.AreEqual((0f, 0f), (a.Sides[0].Alpha, a.Sides[1].Alpha), "in view");
		Frames(() => a.Add(Inside, new Vector3(9.5f, 0.5f, -6.5f), GuideKind.Enemy, 0.8f));
		Assert.AreEqual((0f, 0.8f, GuideKind.Enemy), (a.Sides[0].Alpha, a.Sides[1].Alpha, a.Sides[1].Kind), "to the right");
		Assert.AreEqual(0, a.Sides[1].Behind, 0.01f);
		Frames(() => { a.Add(Inside, new Vector3(6.2f, 0, -7.5f), GuideKind.Danger, 0.7f); a.Add(Inside, new Vector3(5.5f, 0.5f, -7), GuideKind.Enemy, 1); });
		Assert.AreEqual((GuideKind.Danger, 0f), (a.Sides[0].Kind, a.Sides[1].Alpha), "behind, a little to the left");
		Assert.Greater(a.Sides[0].Behind, 0.7f);
		Frames(null);
		Assert.AreEqual((0f, GuideKind.None), (a.Sides[0].Alpha, a.Sides[0].Kind));
	}

	/// FAILS IF the compass gives away a way that the player has not found (in view alone does not count, as in
	/// Compass.update), points into the mine or vault, or does not turn to the entrance with the Amulet.
	[Test] public void CompassRevealsNothing() {
		var l = Room(); l.Exit = l.Entrance = -1;
		var tiles = new Dictionary<int, CustomTilemap>();
		int down = 3 * 12 + 3, side = 5 * 12 + 9, up = 9 * 12 + 2, hero = 6 * 12 + 6;
		l.Terrain[down] = l.Terrain[side] = Terrain.EXIT; l.Terrain[up] = Terrain.ENTRANCE;
		l.Flags[down] = l.Flags[side] = l.Flags[up] = CellFlags.InFov;
		Assert.AreEqual(-1, WayFinder.Find(l, tiles, false, hero), "unknown"); Assert.AreEqual(-1, WayFinder.Find(l, tiles, true, hero), "unknown");
		l.Exit = down; Assert.AreEqual(-1, WayFinder.Find(l, tiles, false, hero), "told by the level but not found"); l.Exit = -1;
		tiles[1] = new CustomTilemap { Id = 1, ClassName = "QuestEntrance", X = 8, Y = 4, W = 3, H = 3 };
		l.Flags[side] |= CellFlags.Visited;
		Assert.AreEqual(-1, WayFinder.Find(l, tiles, false, hero), "the way into the mine");
		l.Flags[down] |= CellFlags.Mapped; l.Flags[up] |= CellFlags.Visited;
		Assert.AreEqual(down, WayFinder.Find(l, tiles, false, hero)); Assert.AreEqual(up, WayFinder.Find(l, tiles, true, hero));
		l.Branch = 1; Assert.AreEqual(-1, WayFinder.Find(l, tiles, false, hero), "a side floor has no way down");
		var s = new GameState(); var hints = new InferredFxHints(s);
		Assert.IsFalse(hints.AmuletHeld); s.Player.Buffs.Add(Buff(59)); Assert.IsTrue(hints.AmuletHeld);
		// the game's own word, once it comes, wins both ways: with the Amulet the buff only comes with the first step up
		s.Hints.Known = true; Assert.IsFalse(hints.AmuletHeld); s.Player.Buffs.Clear(); s.Hints.AmuletHeld = true; Assert.IsTrue(hints.AmuletHeld);
		s.Hints.Clear(); Assert.IsFalse(hints.AmuletHeld);
	}

	/// FAILS IF the pointer to what the game looks at is missing, never ends, points at the hero, or at an unknown cell.
	[Test] public void FocusIsPointedAtForAMoment() {
		var s = new GameState(); var hero = Char(1, 2, 6, CharKind.Hero); var hawk = Char(2, 8, 6, CharKind.Ally);
		s.CharById[1] = hero; s.CharById[2] = hawk; typeof(GameState).GetProperty("Hero").SetValue(s, hero);
		var l = Room(); l.Flags[5 * 12 + 5] = 0; typeof(GameState).GetProperty("Level").SetValue(s, l);
		var f = new FocusModel();
		int Shown() { int n = 0; for (int i = 0; i < 600; i++) if (f.Update(s, Dt, out var at, out float alpha)) { n++; Assert.Greater(at.y, 0.5f); Assert.LessOrEqual(alpha, 1); } return n; }
		f.Set(2, -1); Assert.That(Shown(), Is.InRange(140, 152), "two and a half seconds");
		f.Set(1, -1); Assert.AreEqual(0, Shown(), "the hero");
		f.Set(-1, 5 * 12 + 5); Assert.AreEqual(0, Shown(), "unknown cell");
		f.Set(-1, 5 * 12 + 6); Assert.Greater(Shown(), 100);
		var hints = new InferredFxHints(s);
		Assert.IsFalse(hints.Focus(new GameEvent { Name = "shake", A = 1 }, out _, out _)); Assert.IsFalse(hints.SendsFocus);
		Assert.IsTrue(hints.Focus(new GameEvent { Name = "focus", A = 2, B = -1 }, out int who, out int cell)); Assert.AreEqual((2, -1, true), (who, cell, hints.SendsFocus));
	}

	/// FAILS IF the shadow or an effect at the feet of a jumping character leaves its place on the floor, or the body stays down.
	[Test] public void JumpsRiseOverTheirPlace() {
		var c = Char(1, 5, 6);
		FxPlacer.Ground(c, out float x, out float y); var middle = FxPlacer.Middle(c);
		c.Lift = 12; c.Y -= 12; c.SmoothY -= 12; // as the game draws it
		FxPlacer.Ground(c, out float x2, out float y2);
		Assert.AreEqual(x, x2, 1e-4); Assert.AreEqual(y, y2, 1e-3);
		var above = FxPlacer.Middle(c) - middle;
		Assert.AreEqual(0.75f, above.y, 1e-3); Assert.AreEqual(0, above.z, 1e-3);
	}

	/// FAILS IF the shake would move the world by more than 4 mm, or never end.
	[Test] public void ShakeIsTiny() {
		var s = new ShakeModel();
		s.Shake(50, 1);
		float most = 0;
		for (int i = 0; i < 90; i++) { s.Update(Dt, i * Dt); most = Math.Max(most, s.Offset.magnitude); }
		Assert.LessOrEqual(most, 0.004f); Assert.Greater(most, 0.001f);
		Assert.AreEqual(0, s.Offset.magnitude, 1e-6);
	}

	/// FAILS IF more lights than the budget shine, a light jumps in brightness, or lamps swap places while nothing changes.
	[Test] public void LightsDoNotPop() {
		var c = new LightChooser();
		var rnd = new System.Random(3);
		var last = new float[LightChooser.Slots]; var where = new Vector3[LightChooser.Slots];
		for (int i = 0; i < 400; i++) {
			c.Begin();
			var order = new List<int> { 0, 1, 2, 3, 4, 5 };
			while (order.Count > 0) { // six torches in a changing order, all about as good
				int k = rnd.Next(order.Count); int n = order[k]; order.RemoveAt(k);
				c.Add(new Vector3(n * 2.5f, 1, 0), new Vector3(1, 0.7f, 0.4f), 1 + 0.1f * (float)rnd.NextDouble(), 5);
			}
			c.Choose(new Vector3(6.2f, 1, 3), Dt);
			for (int s = 0; s < LightChooser.Slots; s++) {
				var l = c.Lights[s];
				Assert.LessOrEqual(Math.Abs(l.Power - last[s]), 0.2f, "jump in frame " + i);
				if (i > 60) Assert.Less((l.Pos - where[s]).magnitude, 0.5f, "light " + s + " moved in frame " + i);
				last[s] = l.Power; where[s] = l.Pos;
			}
		}
		foreach (float p in last) Assert.Greater(p, 0.3f, "all lights in use");
		for (int i = 0; i < 60; i++) { c.Begin(); c.Choose(Vector3.zero, Dt); }
		foreach (var l in c.Lights) Assert.AreEqual(0, l.Power, 1e-3, "the torches are gone");
	}

	/// FAILS IF tints would come out in another colour than in the 2D game (texture * mul + add).
	[Test] public void ColoursMatchTheGame() {
		Assert.AreEqual(0xEE7722FF, FxColor.OnWhite(0xFFFFFFFF, 0x80808080, new Color32(0xEE, 0x77, 0x22, 255)));
		Assert.AreEqual(0x80402080u, FxColor.OnWhite(0x80402080, 0x80808080, new Color32(255, 255, 255, 255)));
		Assert.AreEqual(0xFF0000FFu, FxColor.OnWhite(0x000000FF, 0xFF808080, new Color32(255, 255, 255, 255)), "colour by addition");
	}

	/// FAILS IF first-person fog could hide what stands within the hero's sight.
	/// Numbers as the bridge sends them; the second line is what it would send with the centre put right.
	/// FAILS IF: number and icon overlap by more than the half pixel of the game, or stand apart.
	[TestCase(132.67f, 12.5f, 133.17f, true)]
	[TestCase(135.92f, 12.5f, 133.17f, true)]
	[TestCase(100, 26.5f, 93.5f, true)]
	[TestCase(100, 12.5f, 106, false)]
	[TestCase(100, 26.5f, 113, false)]
	public void ANumberStandsBesideItsIcon(float x, float w, float icon, bool iconLeft) {
		float at = x + FxMath.BesideIcon(x, w, icon, 7), half = (w - 6.5f) / 2;
		float gap = iconLeft ? at - half - (icon + 3.5f) : icon - 3.5f - (at + half);
		Assert.AreEqual(-0.5f, gap, 0.02f);
	}

	[Test] public void AirNeverHidesWhatTheHeroSees() {
		foreach (Region r in Enum.GetValues(typeof(Region)))
			for (int feeling = 0; feeling < 8; feeling++)
				for (int see = 1; see <= 10; see++) {
					var m = FxMood.For(r, feeling, see);
					Assert.Greater(m.FogStart, see, r + " " + feeling);
					Assert.Greater(Math.Max(m.Ambient.r, Math.Max(m.Ambient.g, m.Ambient.b)), 0.2f, "too dark to play: " + r + " " + feeling);
				}
	}
}
}
