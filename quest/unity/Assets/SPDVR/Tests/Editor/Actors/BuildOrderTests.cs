// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using NUnit.Framework;
using SPDVR.Actors;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Actors {

/// What is there first when the solids are built slowly, as on the headset.
public class BuildOrderTests {
	/// A skeleton in view whose body is there, while nothing else has been delivered.
	static (Stage s, CharState c, CharView v) Fresh() {
		var s = new Stage(5, 5); var meshes = s.Scene.Assets.Meshes;
		s.Look(new Vector3(2.5f, 0.8f, -4.5f), new Vector3(2.5f, 0.5f, -2.5f), 60);
		// another one was here long ago: of it only the posed body is left
		var look = SpriteLooks.Char("skeleton", 0, 0, 12, 15); look.Extrude.Rigged = true;
		meshes.Acquire(s.Scene.Assets.Sheet(s.Textures.Get(s.Tex("sprites/skeleton.png"))), look.RestX, look.RestY, 12, 15, look.Extrude); meshes.Finish();
		meshes.UploadsPerFrame = 0; // the builders are late
		var c = s.Char("sprites/skeleton.png", 2, 2, 0, 0, 12, 15); c.Anim = CharAnim.Idle;
		Step(s);
		var v = s.Scene.View(c); Assert.IsNotNull(v.Body.Rig);
		return (s, c, v);
	}
	static void Step(Stage s) { s.Scene.Tick(s.State); s.Scene.Draw(s.State, s.Viewer); }

	static Vector4[] Parts(CharView v) { var p = new MaterialPropertyBlock(); v.Body.Object.GetComponent<MeshRenderer>().GetPropertyBlock(p); return p.GetVectorArray("_Parts"); }

	/// How far its parts are from rest, in cells and turns.
	static float FromRest(CharView v) {
		var now = Parts(v); float most = 0;
		for (int i = 0; i < v.Body.Rig.Count; i++) {
			if (v.Body.Rig.Bones[i].Hidden) continue;
			most = Mathf.Max(most, Mathf.Max((now[i * 3] - new Vector4(1, 0, 0, 0)).magnitude, Mathf.Max((now[i * 3 + 1] - new Vector4(0, 1, 0, 0)).magnitude, (now[i * 3 + 2] - new Vector4(0, 0, 1, 0)).magnitude)));
		}
		return most;
	}

	/// FAILS IF a new floor waits for pictures that may never be shown: those needed now or soon are not counted apart from the rest, are not done
	/// before it, or the count does not return to 0.
	[Test] public void AFloorWaitsOnlyForWhatIsNeeded() {
		using var s = new Stage(5, 5); var meshes = s.Scene.Assets.Meshes; var sheet = s.Scene.Assets.Sheet(s.Textures.Get(s.Tex("sprites/skeleton.png")));
		var options = SpriteLooks.Char("skeleton", 0, 0, 12, 15).Extrude;
		for (int i = 3; i < 15; i++) meshes.Ahead(sheet, i * 12, 0, 12, 15, options);
		Assert.AreEqual((12, 0), (meshes.Pending, meshes.Awaited));
		meshes.Acquire(sheet, 0, 0, 12, 15, options); meshes.Ahead(sheet, 12, 0, 12, 15, options, Need.Soon);
		meshes.Ahead(sheet, 14 * 12, 0, 12, 15, options, Need.Soon); meshes.Acquire(sheet, 14 * 12, 0, 12, 15, options); // asked for twice, counted once
		Assert.AreEqual((14, 3), (meshes.Pending, meshes.Awaited));
		meshes.UploadsPerFrame = 1; int left = -1;
		for (int i = 0; i < 5000 && meshes.Pending > 0; i++) { meshes.Pump(); if (meshes.Awaited == 0 && left < 0) left = meshes.Pending; System.Threading.Thread.Sleep(1); }
		Assert.Greater(left, 3, "the rest was done first"); Assert.AreEqual((0, 0), (meshes.Pending, meshes.Awaited));
	}

	/// FAILS IF a creature that runs before its run frames are built shows anything but its body at rest once the pose of before has faded (0.1 s): the pose
	/// of its idle, moving or frozen; if it does not show the run as soon as that is there; or if the test is blind: at no time of its idle it is away from rest.
	[Test] public void ARunnerWithoutItsFramesIsAtRest() {
		var (s, c, v) = Fresh();
		using (s) {
			float idle = 0;
			for (int i = 0; i < 72 * 4; i++) { Step(s); idle = Mathf.Max(idle, FromRest(v)); }
			Assert.Greater(idle, 0.5f, "its skull whirls");
			for (int i = 0; i < 72 * 4 && FromRest(v) < 0.5f; i++) Step(s); // begins to run in the middle of that
			c.Anim = CharAnim.Run;
			for (int i = 0; i < 60; i++) {
				c.Frame.X = (short)((4 + i / 5 % 6) * 12); Step(s);
				Assert.IsNotNull(v.Body.Rig, "the run is there already: the test is blind");
				if (i > 8) Assert.Less(FromRest(v), 1e-3f, "frame " + i);
			}
			s.Scene.Assets.Meshes.UploadsPerFrame = 6; s.Scene.Assets.Meshes.Finish();
			Step(s); Assert.IsNull(v.Body.Rig); Assert.IsTrue(v.Body.Visible);
		}
	}

	/// FAILS IF a creature that comes into view running, its picture changing faster than the solids are built, is not to be seen as soon as the first of
	/// those that the game showed is there, but only when the builders have caught up with it.
	[Test] public void ARunnerIsSeenAsSoonAsAnythingOfItIsThere() {
		using var s = new Stage(5, 5); var meshes = s.Scene.Assets.Meshes;
		s.Look(new Vector3(2.5f, 0.8f, -4.5f), new Vector3(2.5f, 0.5f, -2.5f), 60);
		var c = s.Char("sprites/skeleton.png", 2, 2, 48, 0, 12, 15); c.Anim = CharAnim.Run;
		meshes.UploadsPerFrame = 0;
		for (int i = 0; i < 6; i++) { c.Frame.X = (short)((4 + i) * 12); Step(s); }
		Thread.Sleep(500); meshes.UploadsPerFrame = 1;
		for (int i = 0; i < 3; i++) Step(s);
		Assert.IsFalse(s.Scene.View(c).Body.Shown == null, "after " + meshes.Built + " were built"); Assert.IsTrue(s.Scene.View(c).Body.Visible); Assert.IsNull(s.Scene.View(c).Body.Rig);
		meshes.UploadsPerFrame = 6; meshes.Finish(); Step(s);
		Assert.AreEqual(9 * 12, s.Scene.View(c).Body.Shown.Key.X, "and then what the game shows now");
	}

	/// FAILS IF the run or the first picture of dying of a creature that has just come into view is delivered after pictures that may never be needed.
	[Test] public void TheRunIsBuiltFirst() {
		var (s, c, v) = Fresh();
		using (s) {
			var meshes = s.Scene.Assets.Meshes;
			meshes.UploadsPerFrame = 1;
			var order = new List<int>(); var all = Enumerable.Range(0, 17).ToDictionary(i => i, i => (SpriteMesh)null);
			var found = (System.Collections.IDictionary)typeof(SpriteMeshCache).GetField("entries", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(meshes);
			foreach (SpriteMesh m in found.Values) if (!m.Key.Options.Rigged && m.Key.Y == 0 && m.Key.W == 12) all[m.Key.X / 12] = m; // asking for them would make them urgent
			Assert.IsTrue(all.Values.All(m => m != null), "the whole row was ordered");
			for (int n = 0; n < 5000 && order.Count < 17; n++) {
				foreach (var k in all) if (k.Value.Ready && !order.Contains(k.Key)) order.Add(k.Key);
				meshes.Pump(); Thread.Sleep(1);
			}
			CollectionAssert.AreEquivalent(new[] { 4, 5, 6, 7, 8, 9, 10 }, order.Take(7), string.Join(" ", order));
		}
	}

	/// FAILS IF what should be on the screen waits for more than the two solids that the workers have begun, though many that are only built ahead were ordered before.
	[Test] public void WhatIsOnTheScreenIsNotDelayed() {
		using var s = new Stage(3, 3); using var meshes = new SpriteMeshCache { UploadsPerFrame = 0 };
		var sheet = s.Scene.Assets.Sheet(s.Textures.Load("sprites/skeleton.png"));
		ExtrudeOptions O(int column, int row) => SpriteLooks.Char("skeleton", column * 12, row * 15, 12, 15).Extrude;
		for (int i = 0; i < 17; i++) meshes.Ahead(sheet, i * 12, 0, 12, 15, O(i, 0), i < 8 ? Need.Perhaps : Need.Soon);
		meshes.Pump(); // as many as there is room for are with the workers now
		var late = meshes.Acquire(sheet, 9 * 12, 0, 12, 15, O(9, 0)); var news = meshes.Acquire(sheet, 0, 0, 12, 15, new ExtrudeOptions { DepthScale = 1, MaxHalf = 5 });
		meshes.Pump();
		for (int i = 0; i < 5000 && (int)typeof(SpriteMeshCache).GetProperty("Pending").GetValue(meshes) > 0; i++) {
			meshes.UploadsPerFrame = 1; meshes.Pump();
			if (late.Ready && news.Ready) break;
			if (meshes.Built == 0) Thread.Sleep(1);
			else Thread.Sleep(3);
		}
		Assert.IsTrue(late.Ready && news.Ready); Assert.LessOrEqual(meshes.Built, 2 + 2 + 2, "two that were begun, these two, two that were taken meanwhile");
	}

	/// FAILS IF the memory limit is exceeded by what was only built ahead, or the run goes before what perhaps is never needed.
	[Test] public void ShortMemoryKeepsTheRun() {
		using var s = new Stage(3, 3); using var meshes = new SpriteMeshCache();
		var sheet = s.Scene.Assets.Sheet(s.Textures.Load("sprites/skeleton.png"));
		ExtrudeOptions O(int column) => SpriteLooks.Char("skeleton", column * 12, 0, 12, 15).Extrude;
		foreach (int i in BuildOrder.Of("skeleton")) meshes.Ahead(sheet, i * 12, 0, 12, 15, O(i), Need.Soon);
		meshes.Finish(); int run = meshes.Bytes; meshes.MaxBytes = run + run / 4;
		for (int i = 0; i < 17; i++) meshes.Ahead(sheet, i * 12, 0, 12, 15, O(i));
		meshes.Finish();
		Assert.LessOrEqual(meshes.Bytes, meshes.MaxBytes); Assert.Greater(meshes.Evicted, 0);
		int built = meshes.Built;
		foreach (int i in BuildOrder.Of("skeleton")) Assert.IsTrue(meshes.Acquire(sheet, i * 12, 0, 12, 15, O(i)).Ready, "column " + i);
		Assert.AreEqual(built, meshes.Built);
	}

	/// FAILS IF a sprite class of the original runs, or begins to die, with a picture that BuildOrder does not name for its sheet.
	[Test] public void TheOrderIsThatOfTheOriginal() {
		string java = AssetSource.RepoRoot + "/core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/";
		var assets = Regex.Matches(File.ReadAllText(java + "Assets.java"), @"String\s+(\w+)\s*=\s*""(sprites/[^""]+)""").Cast<Match>().ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value);
		using var s = new Stage(3, 3);
		var wrong = new List<string>(); int classes = 0;
		foreach (var f in Directory.GetFiles(java + "sprites", "*.java")) {
			string src = Regex.Replace(File.ReadAllText(f), @"//[^\n]*|/\*[\s\S]*?\*/", ""), name = Path.GetFileNameWithoutExtension(f);
			var tex = Regex.Match(src, @"texture\(\s*Assets\.Sprites\.(\w+)"); var film = Regex.Match(src, @"new TextureFilm\(\s*\w+,\s*(\d+)");
			if (!tex.Success || !film.Success || name == "ItemSprite" || !Regex.IsMatch(src, @"\brun\s*=")) continue;
			string path = assets[tex.Groups[1].Value], key = SpriteLooks.Key(path); int columns = s.Textures.Load(path).Width / int.Parse(film.Groups[1].Value);
			List<int> Columns(string anim) {
				var m = Regex.Match(src, @"\b" + anim + @"\.frames\(\s*\w+\s*,([^;]*)\)");
				// "c+3": c is the first frame of another row
				return m.Success ? m.Groups[1].Value.Split(',').Select(x => Regex.Matches(x, @"\b\d+\b").Cast<Match>().Sum(n => int.Parse(n.Value)) % columns).Distinct().ToList() : null;
			}
			var run = Columns("run"); var die = Columns("die");
			if (run == null) continue; // the same as its idle
			classes++;
			var want = new List<int>(run);
			if (die != null) foreach (int d in die) { want.Add(d); if (d > 1 && !run.Contains(d)) break; }
			var have = BuildOrder.Of(key); int all = want.Distinct().Count();
			if (have.Length > 0 ? want.Any(x => !have.Contains(x)) || have.Length > all + 2 : want.Any(x => x >= all)) wrong.Add($"{name} ({key}): {string.Join(" ", want.Distinct())}, not {string.Join(" ", have)}");
		}
		Assert.Greater(classes, 50); Assert.IsEmpty(wrong, string.Join("\n", wrong));
	}
}
}
