// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.Tests.Interaction {

/// Movements are synthesised: arm movements with the bell-shaped speed that human reaching has, plus tracking noise.
/// They are not recordings of real players.
public class GestureTests {
	/// Feeds a path of the right hand and counts the blows. The path gives position and weapon direction at a time.
	static List<Swing> Count(float seconds, Func<float, (Vector3 pos, Quaternion rot)> path, Func<float, Vector3> head = null, float fps = 72, int seed = 1) {
		var d = new SwingDetector();
		var r = new System.Random(seed);
		var found = new List<Swing>();
		float N() => (float)(r.NextDouble() * 2 - 1) * 0.0015f;
		for (int i = 0; i < seconds * fps; i++) {
			float t = i / fps;
			var (p, q) = path(t);
			var hand = new HandInput { Tracked = true, Position = p + new Vector3(N(), N(), N()), Rotation = q };
			if (d.Update(hand, head != null ? head(t) : new Vector3(0, 1.65f, 0), 5 + t, 1.6f, out var s)) found.Add(s);
		}
		return found;
	}
	static readonly Quaternion Ahead = Geo.Euler(-20, 0);
	static float Phase(float t, float start, float length) => Player.Ease(Mathf.Clamp01((t - start) / length));

	static readonly object[] blows = {
		new object[] { "slash from the right", new Vector3(0.55f, 1.4f, 0.25f), new Vector3(-0.35f, 1.2f, 0.45f), 60f, -30f, 0.28f },
		new object[] { "backhand", new Vector3(-0.35f, 1.2f, 0.35f), new Vector3(0.5f, 1.35f, 0.4f), -50f, 30f, 0.3f },
		new object[] { "chop from above", new Vector3(0.15f, 1.85f, 0.2f), new Vector3(0.1f, 1.05f, 0.6f), 0f, 0f, 0.3f },
		new object[] { "thrust", new Vector3(0.2f, 1.25f, 0.15f), new Vector3(0.1f, 1.35f, 0.7f), 0f, 0f, 0.25f },
		new object[] { "lazy slash", new Vector3(0.45f, 1.35f, 0.3f), new Vector3(-0.25f, 1.2f, 0.45f), 40f, -20f, 0.45f },
	};
	// FAILS IF: any of these ordinary blows is not recognised exactly once, or points more than 60 degrees away from
	// straight ahead, where the target stands; at 72, 90 or 120 Hz.
	[TestCaseSource(nameof(blows))] public void BlowsCountOnce(string name, Vector3 from, Vector3 to, float yaw0, float yaw1, float seconds) {
		foreach (float fps in new[] { 72f, 90f, 120f })
			for (int seed = 0; seed < 10; seed++) {
				var s = Count(1.5f, t => {
					float k = Phase(t, 0.4f, seconds);
					return (Vector3.Lerp(from, to, k), Geo.Euler(-20, Mathf.Lerp(yaw0, yaw1, k)));
				}, null, fps, seed);
				Assert.AreEqual(1, s.Count, $"{name} at {fps} Hz");
				Assert.Less(Mathf.Abs(Geo.Heading(s[0].Direction)), 60, name);
			}
	}

	static readonly object[] idle = {
		N("hand at rest", 4, t => (new Vector3(0.2f, 1.2f, 0.35f), Ahead)),
		N("waving hello", 5, t => (new Vector3(0.3f + 0.14f * Mathf.Sin(t * 2 * Mathf.PI * 2.4f), 1.7f, 0.3f), Geo.Euler(-80, 0))),
		N("waving hello, slowly and wide", 5, t => (new Vector3(0.3f + 0.17f * Mathf.Sin(t * 2 * Mathf.PI * 1.7f), 1.7f, 0.32f), Geo.Euler(-80, 0))),
		N("talking with the hands", 8, t => (new Vector3(0.2f + 0.1f * Mathf.Sin(t * 5), 1.2f + 0.09f * Mathf.Sin(t * 6.3f), 0.35f + 0.06f * Mathf.Sin(t * 4.1f)), Geo.Euler(-20 + 10 * Mathf.Sin(t * 5), 0))),
		N("fidgeting with the wrist", 5, t => (new Vector3(0.2f, 1.15f, 0.35f), Geo.Euler(-20, 18 * Mathf.Sin(t * 2 * Mathf.PI * 2.5f)))),
		N("arms swinging while walking", 5, t => (new Vector3(0.28f, 0.95f, 0.22f * Mathf.Sin(t * 2 * Mathf.PI)), Geo.Euler(50, 0))),
		N("lowering the arm", 2, t => (Vector3.Lerp(new Vector3(0.2f, 1.25f, 0.35f), new Vector3(0.3f, 0.75f, 0.05f), Phase(t, 0.5f, 0.35f)), Geo.Euler(30 + 40 * Phase(t, 0.5f, 0.35f), 0))),
		N("raising the hand to point", 2, t => (Vector3.Lerp(new Vector3(0.28f, 0.8f, 0.1f), new Vector3(0.2f, 1.3f, 0.4f), Phase(t, 0.5f, 0.55f)), Geo.Euler(50 - 60 * Phase(t, 0.5f, 0.55f), 0))),
		N("adjusting the headset", 2, t => (Vector3.Lerp(new Vector3(0.25f, 1.1f, 0.25f), new Vector3(0.12f, 1.68f, 0.05f), Phase(t, 0.5f, 0.4f)), Geo.Euler(-80, -60))),
	};
	static object[] N(string name, float seconds, Func<float, (Vector3, Quaternion)> path) => new object[] { name, seconds, path };
	// FAILS IF: any of these movements, which are not meant as an attack, counts as a blow.
	[TestCaseSource(nameof(idle))] public void IdleMovementIsIgnored(string name, float seconds, Func<float, (Vector3, Quaternion)> path) {
		for (int seed = 0; seed < 10; seed++) Assert.IsEmpty(Count(seconds, path, null, 72, seed), name);
	}

	// FAILS IF: ducking, stepping or tracking glitches (a jump, a dropout) are taken for a blow.
	[Test] public void BodyAndTrackingAreNotBlows() {
		var hand = new Vector3(0.2f, 1.2f, 0.35f);
		Vector3 Lunge(float t) => new Vector3(0, 0, 1) * (0.5f * Phase(t, 0.5f, 0.35f));
		Assert.IsEmpty(Count(2, t => (hand + Lunge(t), Ahead), t => new Vector3(0, 1.65f, 0) + Lunge(t)), "stepping forward");
		Assert.IsEmpty(Count(2, t => (hand + (t > 0.7f ? new Vector3(-0.5f, 0, 0.2f) : Vector3.zero), Ahead)), "jump of the tracking");
		var d = new SwingDetector();
		for (int i = 0; i < 100; i++) {
			var h = new HandInput { Tracked = i < 40 || i > 50, Position = hand + (i > 50 ? new Vector3(-0.6f, 0, 0.1f) : Vector3.zero), Rotation = Ahead };
			Assert.IsFalse(d.Update(h, new Vector3(0, 1.65f, 0), i / 72f, 1.6f, out _), "dropout");
		}
	}

	// FAILS IF: a fight of alternating slashes, two a second, gives more blows than strokes, or fewer than four in five.
	[Test] public void CombosCountEveryStroke() {
		Vector3 a = new Vector3(0.5f, 1.4f, 0.3f), b = new Vector3(-0.35f, 1.2f, 0.4f);
		const int strokes = 10;
		var s = Count(strokes * 0.55f + 0.5f, t => {
			int n = Mathf.Min((int)(t / 0.55f), strokes - 1);
			float k = Player.Ease(Mathf.Clamp01((t - n * 0.55f) / 0.32f));
			if (n % 2 == 1) k = 1 - k;
			return (Vector3.Lerp(a, b, k), Geo.Euler(-15, Mathf.Lerp(50, -30, k)));
		});
		Assert.LessOrEqual(s.Count, strokes);
		Assert.GreaterOrEqual(s.Count, 8);
	}

	// FAILS IF: a blow hits an enemy more than 60 degrees aside, one that is not adjacent, or a neutral; or if of two
	// enemies in reach not the one in the direction of the blow is hit.
	[Test] public void BlowFindsItsTarget() {
		var w = Maps.Make("#######", "#..e..#", "#n.@.e#", "#.....#", "#..e..#", "#######");
		Vector3 eye = w.HeroPosition, north = new Vector3(0, 0, 1), east = new Vector3(1, 0, 0), west = -east;
		Assert.AreEqual(Maps.Cell(w, 3, 1), w.Chars[SwingDetector.Target(w, eye, north, north)].Cell);
		Assert.AreEqual(-1, SwingDetector.Target(w, eye, east, east), "two cells away");
		Assert.AreEqual(-1, SwingDetector.Target(w, eye, -north, -north), "two cells away");
		w.AttackTargetCell = Maps.Cell(w, 5, 2); // a spear reaches it, says the game
		Assert.AreEqual(Maps.Cell(w, 5, 2), w.Chars[SwingDetector.Target(w, eye, east, east)].Cell);
		Maps.Add(w, 50, Maps.Cell(w, 2, 2), SPDVR.Net.CharKind.Neutral);
		Assert.AreEqual(-1, SwingDetector.Target(w, eye, west, west), "a neutral");
		Maps.Add(w, 51, Maps.Cell(w, 4, 1), SPDVR.Net.CharKind.Enemy);
		Assert.AreEqual(51, w.Chars[SwingDetector.Target(w, eye, Geo.RotateYaw(north, 40), north)].Id);
	}

	// FAILS IF: once the game lists whom the hero can attack, a blow hits someone who is not listed (charmed, or unseen),
	// misses a listed one two cells away, hits a neutral or an ally that is listed, or prefers the farther of two in line.
	[Test] public void TheGameSaysWhoCanBeHit() {
		var w = Maps.Make("#######", "#..e..#", "#..e..#", "#n.@..#", "#..n..#", "#######");
		Vector3 eye = w.HeroPosition, north = new Vector3(0, 0, 1);
		int far = w.Chars[0].Id, near = w.Chars[1].Id;
		w.AttackableKnown = true;
		Assert.AreEqual(-1, SwingDetector.Target(w, eye, north, north), "nobody is listed");
		w.Attackable.Add(far);
		Assert.AreEqual(far, w.Chars[SwingDetector.Target(w, eye, north, north)].Id);
		w.Attackable.Add(near);
		Assert.AreEqual(near, w.Chars[SwingDetector.Target(w, eye, north, north)].Id);
		w.Attackable.Add(w.Chars[3].Id);
		Assert.AreEqual(SPDVR.Net.CharKind.Neutral, w.Chars[3].Kind);
		Assert.AreEqual(-1, SwingDetector.Target(w, eye, -north, -north), "a neutral");
	}

	// FAILS IF: the stick does not step in the pushed direction relative to the view, for any of 8 directions and 16 headings.
	[Test] public void StepsAreHeadRelative() {
		for (int look = 0; look < 16; look++)
			for (int push = 0; push < 8; push++) {
				var w = Maps.Make("#####", "#...#", "#.@.#", "#...#", "#####");
				var s = new StickStepper();
				Vector3 v = Geo.RotateYaw(new Vector3(0, 0, 1), push * 45f);
				float heading = look * 22.5f - 180 + 5; // not exactly between two directions
				bool stepped = false; int dx = 0, dy = 0;
				for (int i = 0; i < 20 && !stepped; i++) stepped = s.Update(w, new Vector2(v.x, v.z), heading, 1 + i / 72f, 0.25f, true, out dx, out dy);
				Vector3 want = Geo.RotateYaw(v, heading);
				Assert.IsTrue(stepped);
				Assert.Less(Vector3.Angle(want, new Vector3(dx, 0, -dy)), 22.6f, $"looking {heading}, pushing {push * 45}: {dx},{dy}");
			}
	}
}
}
