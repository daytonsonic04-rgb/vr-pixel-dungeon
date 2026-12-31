// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Logic of the audio area. Runs in Unity's test runner and, in seconds, with ../Fx/Offline~/run.sh.
// FAILS IF: any assertion below fails; the comment over each test says what that would mean for the player.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SPDVR.Audio;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Audio {

public class AudioLogicTests {
	const float Dt = 1f / 60;
	static MusicCue Cue(MusicOp op, string asset = "music/sewers_1.ogg", float volume = 1, bool loop = false) =>
		new MusicCue { Op = op, Asset = asset, Volume = volume, Loop = loop };

	/// FAILS IF a file of the game is missing from the list (it would hitch or stay silent) or the list names one that is not there.
	[Test] public void TheListIsComplete() {
		string root = Environment.GetEnvironmentVariable("SPDVR_REPO");
		if (string.IsNullOrEmpty(root)) root = AssetRoot();
		foreach (var (folder, list) in new[] { ("sounds", SoundList.Sounds), ("music", SoundList.Music) }) {
			var files = Directory.GetFiles(Path.Combine(root, "core/src/main/assets", folder)).Select(f => folder + "/" + Path.GetFileName(f)).Where(f => f.EndsWith(".mp3") || f.EndsWith(".ogg"));
			CollectionAssert.AreEquivalent(files.ToList(), list);
		}
	}
	static string AssetRoot() {
		var d = new DirectoryInfo(Directory.GetCurrentDirectory());
		while (d != null && !Directory.Exists(Path.Combine(d.FullName, "core/src/main/assets"))) d = d.Parent;
		return d?.FullName ?? "";
	}

	/// FAILS IF ten equal hits at once would drown everything, or an important sound finds no voice.
	[Test] public void VoicesAreShared() {
		var a = new VoiceAllocator(8);
		int played = 0;
		for (int i = 0; i < 10; i++) if (a.Take("hit", 1, 0.5f, 1) >= 0) played++;
		Assert.That(played, Is.InRange(1, 2), "the same sound in the same instant");
		a.Clear();
		var used = new HashSet<int>();
		for (int i = 0; i < 10; i++) used.Add(a.Take("hit", 1 + i * 0.05f, 2, 1));
		Assert.LessOrEqual(used.Count, VoiceAllocator.PerSound); Assert.IsFalse(used.Contains(-1));
		a.Clear();
		for (int i = 0; i < 8; i++) a.Take("s" + i, 1, i == 3 ? 0.6f : 5, i == 3 ? 0.1f : 1);
		Assert.AreEqual(3, a.Take("boss", 1.5f, 2, 1), "the quiet sound that is nearly over must give way");
		Assert.AreEqual(8, a.Playing(1.5f));
		Assert.AreEqual(-1, a.Take("drip", 1.5f, 1, 0.1f, true), "ambience must never cut off a sound");
		Assert.GreaterOrEqual(a.Take("drip", 9, 1, 0.1f, true), 0, "ambience plays when there is room");
	}

	/// FAILS IF the fade to tense music would jump, music starts again after a reconnection, or a pause loses the place.
	[Test] public void MusicFollowsTheGame() {
		var m = new MusicModel();
		m.Apply(Cue(MusicOp.Play, volume: 0.8f), false);
		Assert.AreEqual(1, m.Start); Assert.AreEqual(0.8f, m.Volume, 1e-4, "starts at its volume");
		for (int i = 0; i < 60; i++) m.Update(Dt);
		Assert.AreEqual(1, m.Elapsed, 0.01f);
		// Music.fadeOut: one volume order per game frame down to nothing
		float last = m.Volume, step = 0;
		for (int i = 60; i >= 0; i--) { m.Apply(Cue(MusicOp.Volume, volume: 0.8f * i / 60), true); m.Update(Dt); step = Math.Max(step, Math.Abs(m.Volume - last)); Assert.LessOrEqual(m.Volume, last + 1e-5); last = m.Volume; }
		Assert.Less(step, 0.03f, "steps in the fade");
		for (int i = 0; i < 30; i++) m.Update(Dt);
		Assert.AreEqual(0, m.Volume);
		m.Apply(Cue(MusicOp.Play, "music/sewers_tense.ogg", 1, true), true);
		Assert.AreEqual(2, m.Start); Assert.IsTrue(m.Loop); Assert.AreEqual(1, m.Volume);
		for (int i = 0; i < 60; i++) m.Update(Dt);
		m.Apply(Cue(MusicOp.Pause), true);
		float at = m.Elapsed; for (int i = 0; i < 60; i++) m.Update(Dt);
		Assert.AreEqual(at, m.Elapsed, "time stands still in a pause"); Assert.IsTrue(m.Paused);
		m.Apply(Cue(MusicOp.Resume, "music/sewers_tense.ogg", 1, true), true); Assert.IsFalse(m.Paused);
		m.Apply(Cue(MusicOp.Play, "music/sewers_tense.ogg", 1, true), true);
		Assert.AreEqual(2, m.Start, "the same track after a reconnection plays on");
		m.Apply(Cue(MusicOp.Play, "music/sewers_tense.ogg", 1), false);
		Assert.AreEqual(3, m.Start, "the same track again after its end starts anew");
		m.Apply(Cue(MusicOp.Stop, ""), true);
		for (int i = 0; i < 12; i++) m.Update(Dt);
		Assert.AreEqual("", m.Asset, "stopped");
		m.Apply(Cue(MusicOp.Play, volume: 0), false);
		Assert.AreEqual("music/sewers_1.ogg", m.Asset); Assert.AreEqual(0, m.Volume);
		m.Apply(Cue(MusicOp.Stop, ""), true); for (int i = 0; i < 12; i++) m.Update(Dt);
		Assert.AreEqual("", m.Asset, "a silent track must stop as well");
	}

	/// FAILS IF the boss music of a region would only be loaded when the boss is there.
	[Test] public void NeighbouringTracksAreFetched() {
		var l = new List<string>();
		MusicModel.Siblings("music/caves_2.ogg", l);
		CollectionAssert.AreEquivalent(new[] { "music/caves_1.ogg", "music/caves_3.ogg", "music/caves_tense.ogg", "music/caves_boss.ogg", "music/caves_boss_finale.ogg" }, l);
	}

	/// FAILS IF ambience gives away water the hero cannot see, plays although sounds are off, or is louder than a whisper.
	[Test] public void AmbienceIsHonestAndQuiet() {
		var level = new LevelState { Width = 9, Height = 9, Terrain = new byte[81], Flags = new CellFlags[81], Fog = new uint[81] };
		for (int i = 0; i < 81; i++) level.Flags[i] = CellFlags.Water;
		var none = new List<VisualState>();
		var a = new Ambience();
		var ear = new Vector3(4.5f, 0.8f, -4.5f);
		int cues = 0;
		void Run() { cues = 0; for (int i = 0; i < 60 * 120; i++) if (a.Update(Dt, level, none, ear, 1, out var c)) { cues++; Assert.IsTrue(level.Visible(c.Cell)); Assert.LessOrEqual(c.Volume, 0.2f); } }
		a.Heard(1); Run();
		Assert.AreEqual(0, cues, "nothing is in view");
		for (int i = 0; i < 81; i++) level.Flags[i] |= CellFlags.InFov;
		Run(); Assert.That(cues, Is.InRange(8, 32), "drips in two minutes");
		a = new Ambience(); Run(); Assert.AreEqual(0, cues, "sounds are off as far as we know");
	}
}
}
