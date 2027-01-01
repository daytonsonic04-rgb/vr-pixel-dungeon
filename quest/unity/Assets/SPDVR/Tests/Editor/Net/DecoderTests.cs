// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SPDVR.Tests.Net {

public unsafe class DecoderTests {
	GameState state;
	UiSurface ui;
	StateDecoder decoder;

	[SetUp] public void Make() {
		state = new GameState();
		ui = new UiSurface();
		decoder = new StateDecoder(state, new GameTextures(), ui);
	}
	[TearDown] public void Drop() { ui.Dispose(); }

	void Feed(ByteWriter w) {
		fixed (byte* p = w.Data)
			for (int at = 0; at < w.Length;) {
				int n = *(int*)(p + at);
				decoder.Apply(p[at + 4], p + at + 5, n - 1);
				at += 4 + n;
			}
		decoder.Dispatch();
		w.Clear();
	}

	[Test] public void LevelAndCells() {
		var w = new ByteWriter().Hello().Scene("GameScene", true).Level(9, 5, 4);
		w.Begin(Msg.Cells).U32(2).Cell(7, Terrain.DOOR, 0x05).Cell(19, Terrain.WATER, 0x50).End();
		LevelState announced = null;
		int changed = 0;
		state.LevelChanged.Add(l => { announced = l; Assert.AreEqual(Terrain.DOOR, l.Terrain[7], "the cells must be in place"); });
		state.CellsChanged.Add(c => changed += c.Count);
		Feed(w.TickEnd(41));
		Assert.AreEqual("4.0.4", state.GameVersion);
		Assert.AreEqual(41, state.Tick);
		Assert.AreSame(state.Level, announced);
		Assert.AreEqual(2, changed);
		var l = state.Level;
		Assert.AreEqual((9, 3, 5, 4, 8, 5, 17), (l.Serial, l.Depth, l.Width, l.Height, l.ViewDistance, l.Entrance, l.Exit));
		Assert.AreEqual("environment/water0.png", l.WaterTexture);
		Assert.AreEqual(CellFlags.Visited | CellFlags.InFov, l.Flags[7]);
		Assert.AreEqual((12, -1, 77, 0x80112233u), ((int)l.BaseTile[7], (int)l.RaisedTile[7], (int)l.Variance[7], l.Fog[7]));
		Assert.AreEqual(Terrain.WALL, l.Terrain[0], "cells not sent yet are solid");
		Assert.IsFalse(l.Known(0));
	}

	[Test] public void CharactersKeepTheirInstanceAndName() {
		var added = new List<int>();
		var removed = new List<int>();
		state.CharAdded.Add(c => added.Add(c.Id));
		state.CharRemoved.Add(c => removed.Add(c.Id));
		var w = new ByteWriter();
		w.Begin(Msg.Chars).U16(2).Char(1, 0, "Hero", 0, 6, 24, 24).Char(8, 1, "Rat", 1, 7, 40, 24).End();
		Feed(w.TickEnd(1));
		var rat = state.CharById[8];
		Assert.AreEqual("Rat", rat.ClassName);
		Assert.AreSame(state.CharById[1], state.Hero);
		Assert.AreEqual((20, 25, 3, 5u), (rat.Hp, rat.Ht, rat.Shield, rat.States));

		w.Begin(Msg.Chars).U16(1).Char(8, 1, null, 1, 8, 48, 24).End();
		w.Begin(Msg.CharExtra).U16(2).I32(8).F32(6.5f).U8(1).I32(999).F32(1).U8(0).End();
		Feed(w.TickEnd(2));
		Assert.AreEqual((6.5f, true), (rat.Lift, rat.Additive));
		Assert.AreSame(rat, state.CharById[8]);
		Assert.AreEqual("Rat", rat.ClassName, "the name is only sent once");
		CollectionAssert.AreEqual(new[] { 1, 8 }, added);
		CollectionAssert.AreEqual(new[] { 1 }, removed);
		Assert.IsNull(state.Hero);
		Assert.AreEqual(1, state.Chars.Count);
	}

	static ByteWriter HintsMessage(ByteWriter w, byte aim, bool choosing, bool amulet, params int[] who) {
		w.Begin(Msg.Hints).U8(aim).Bool(choosing).Bool(amulet).U16(who.Length);
		foreach (int id in who) w.I32(id);
		w.End();
		return w;
	}

	// FAILS IF: hints are "known" before the first message or after a new connection, a field or an id is read wrongly, a
	// second message leaves ids of the first behind, or a message cut short changes anything or stops what follows it.
	[Test] public void HintsOfTheGame() {
		var w = new ByteWriter();
		Feed(w.Hello().TickEnd(1));
		Assert.IsFalse(state.Hints.Known);
		Feed(HintsMessage(w, 2, true, true, 7, 0x01020304).TickEnd(2));
		var h = state.Hints;
		Assert.AreEqual((true, 2, true, true), (h.Known, (int)h.Aim, h.ChoosingItem, h.AmuletHeld));
		CollectionAssert.AreEqual(new[] { 7, 0x01020304 }, h.Attackable);
		Feed(HintsMessage(w, 1, false, false, 9).TickEnd(3));
		Assert.AreEqual((1, false, false), ((int)h.Aim, h.ChoosingItem, h.AmuletHeld));
		CollectionAssert.AreEqual(new[] { 9 }, h.Attackable);
		LogAssert.Expect(LogType.Error, new Regex("hints cut short"));
		w.Begin(Msg.Hints).U8(3).Bool(true).Bool(true).U16(2).I32(5).End();
		Feed(w.TickEnd(4));
		Assert.AreEqual((4, 1, false, false), ((int)state.Tick, (int)h.Aim, h.ChoosingItem, h.AmuletHeld));
		CollectionAssert.AreEqual(new[] { 9 }, h.Attackable);
		decoder.ResetState();
		Assert.IsFalse(state.Hints.Known); Assert.AreEqual(0, state.Hints.Attackable.Count);
	}

	// FAILS IF: a field or bit of Sight or Ways is read wrongly, a second message leaves entries of the first behind, one cut
	// short changes anything or stops what follows, or a new level or connection keeps what belonged to the old one.
	[Test] public void SightAndWays() {
		var w = new ByteWriter();
		ByteWriter Rat(byte bits) => w.I32(7).I32(12).U8(bits).I32(3).U16(1).U16(2).U16(16).U16(15).Str("marsupial rat");
		void Both() {
			w.Begin(Msg.Sight).U16(2); Rat(1).I32(8).I32(13).U8(4).I32(4).U16(5).U16(6).U16(14).U16(13).Str("chest").End();
			w.Begin(Msg.Ways).U8(1).I32(20).U8(1).I32(9).U16(32).U16(16).U16(16).U16(16).Str("Exit").End();
		}
		Both();
		Feed(w.TickEnd(1));
		var s = state.Sights[0]; var c = state.Sights[1]; var d = state.Ways[0];
		Assert.AreEqual((7, 12, true, false, false, "marsupial rat", "3:1,2 16x15"), (s.Id, s.Cell, s.Sees, s.Noticed, s.Chest, s.Name, s.Frame.ToString()));
		Assert.AreEqual((8, 13, false, false, true, "chest", "4:5,6 14x13"), (c.Id, c.Cell, c.Sees, c.Noticed, c.Chest, c.Name, c.Frame.ToString()));
		Assert.AreEqual((20, 1, "Exit", "9:32,16 16x16"), (d.Cell, (int)d.Kind, d.Name, d.Frame.ToString()));
		Assert.IsFalse(s.Sensed || c.Sensed);
		w.Begin(Msg.Sight).U16(1); Rat(10).End();
		Feed(w.TickEnd(2));
		Assert.AreEqual((1, false, true, true), (state.Sights.Count, state.Sights[0].Sees, state.Sights[0].Noticed, state.Sights[0].Sensed));
		LogAssert.Expect(LogType.Error, new Regex("."));
		w.Begin(Msg.Sight).U16(2); Rat(1).End();
		Feed(w.TickEnd(3));
		Assert.AreEqual((3, 1, false), ((int)state.Tick, state.Sights.Count, state.Sights[0].Sees));
		Feed(w.Level(2, 5, 5).TickEnd(4));
		Assert.AreEqual((0, 0), (state.Sights.Count, state.Ways.Count), "a new level");
		Both(); Feed(w.TickEnd(5));
		decoder.ResetState();
		Assert.AreEqual((0, 0), (state.Sights.Count, state.Ways.Count), "a new connection");
	}

	[Test] public void MovementIsSmoothedButTeleportsAreNot() {
		var w = new ByteWriter();
		w.Begin(Msg.Chars).U16(1).Char(8, 1, "Rat", 1, 7, 40, 24).End();
		Feed(w.TickEnd(1));
		w.Begin(Msg.Chars).U16(1).Char(8, 1, null, 1, 8, 44, 24).End();
		Feed(w.TickEnd(2));
		var rat = state.CharById[8];
		state.Smooth(1 / 120f);
		Assert.AreEqual(42, rat.SmoothX, 0.01f);
		state.Smooth(1 / 120f);
		Assert.AreEqual(44, rat.SmoothX, 0.01f);
		w.Begin(Msg.Chars).U16(1).Char(8, 1, null, 1, 30, 300, 24).End();
		Feed(w.TickEnd(3));
		state.Smooth(0.001f);
		Assert.AreEqual(300, rat.SmoothX, 0.01f);
	}

	[Test] public void VisualsOfEveryClass() {
		var w = new ByteWriter();
		w.Begin(Msg.Visuals).U16(3).Visual(1, 0, 10, 20).Visual(2, 2, 30, 40).Str("-7").U32(0xFF0000)
			.Visual(3, 3, 0, 0).U8(3).F32(1).F32(2).U32(0x11223344).F32(3).F32(4).U32(5).F32(5).F32(6).U32(6).End();
		Feed(w.TickEnd(1));
		Assert.AreEqual(3, state.Visuals.Count);
		var v = state.VisualById[1];
		Assert.AreEqual((VisualLayer.Effect, VisualFlags.Additive, -1, 9), (v.Layer, v.Flags, v.OwnerChar, v.Frame.TexId));
		Assert.IsTrue(float.IsNaN(v.Z));
		Assert.AreEqual("-7", state.VisualById[2].Text);
		var fan = state.VisualById[3];
		Assert.AreEqual(3, fan.VertexCount);
		Assert.AreEqual(new Vector2(3, 4), fan.Vertices[1]);
		Assert.AreEqual(0x11223344u, fan.VertexColors[0]);
		int gone = 0;
		state.VisualRemoved.Add(_ => gone++);
		w.Begin(Msg.Visuals).U16(1).Visual(2, 2, 30, 38).Str("-7").U32(0xFF0000).End();
		Feed(w.TickEnd(2));
		Assert.AreEqual(2, gone);
		Assert.AreEqual(2, state.Visuals[0].Id);
	}

	[Test] public void PlayerRegionsAndTheRest() {
		var w = new ByteWriter();
		w.Begin(Msg.Player).I32(18).I32(20).I32(1).I32(2).I32(5).I32(15).I32(10).I32(123).I32(4).I32(3).I32(6).Bool(true).Bool(false).U8(1).F32(0.25f).I32(2);
		for (int i = 0; i < 4; i++) w.Bool(i == 0).I32(3).U16(16).U16(0).U16(16).U16(16).Str(i == 0 ? "worn shortsword" : "");
		w.U8(1).Bool(true).I32(3).U16(0).U16(0).U16(16).U16(16).I32(5).Bool(true).Str("5").U32(0xFFFF8800).Str("+2").U32(0xFF44FF44).I32(3).U16(8).U16(0).U16(7).U16(7).Str("throwing stone");
		w.U8(1).U16(7).U32(0xFFFFFFFF).F32(0.5f).Str("Hungry");
		w.I32(-1).End();
		w.Begin(Msg.Regions).U8(2).U8(1).I32(1).U16(0).U16(0).U16(128).U16(40).Str("StatusPane")
			.U8(7).I32(2).U16(100).U16(20).U16(200).U16(300).Str("WndBag").End();
		w.Begin(Msg.Heaps).U16(1).I32(12).U8(0).I32(55).U8(2).Str("potion").End();
		w.Begin(Msg.Traps).U16(1).I32(13).U8(1).U8(2).Bool(true).Str("fire trap").End();
		w.Begin(Msg.Plants).U16(1).I32(14).I32(3).Str("Firebloom").End();
		w.Begin(Msg.Targeting).Bool(true).Str("Choose a target").I32(6).End();
		w.Begin(Msg.TextInput).Bool(true).Bool(false).Str("seed").U16(20).End();
		w.Begin(Msg.CustomTiles).U8(0).I32(4).U8(2).Str("Arena").I32(3).U16(1).U16(2).U16(2).U16(1).U16(9).U16(-1).End();
		w.Begin(Msg.Log).Str("You see a rat").U32(0xFFFF0000).End();
		w.Begin(Msg.Sound).Str("sounds/hit.mp3").F32(1).F32(1.1f).F32(0).I32(8).End();
		w.Begin(Msg.Event).Str("heroHurt").I32(4).I32(0).Str("").End();
		w.Begin(Msg.Music).U8(0).Str("music/sewers_1.ogg").Bool(true).F32(0.5f).End();
		var order = new List<string>();
		state.PlayerChanged.Add(() => order.Add("player"));
		state.LogAdded.Add(l => order.Add(l.Text));
		state.SoundPlayed.Add(s => order.Add(s.Asset + s.Cell));
		state.EventRaised.Add(e => order.Add(e.Name + e.A));
		state.MusicCommand.Add(m => order.Add(m.Asset));
		state.Ticked.Add(() => order.Add("tick"));
		Feed(w.TickEnd(1));
		CollectionAssert.AreEqual(new[] { "player", "You see a rat", "sounds/hit.mp38", "heroHurt4", "music/sewers_1.ogg", "tick" }, order);
		var p = state.Player;
		Assert.AreEqual((18, 20, 123, 6, true, 0.25f, -1), (p.Hp, p.Ht, p.Gold, p.Cell, p.Ready, p.Hunger, p.AttackTargetCell));
		Assert.AreEqual("worn shortsword", p.Weapon.Name);
		Assert.IsFalse(p.Misc.Has);
		Assert.AreEqual((5, "5", 0xFFFF8800u, "+2", 0xFF44FF44u, 7, "throwing stone"), (p.QuickSlots[0].Quantity, p.QuickSlots[0].Status, p.QuickSlots[0].StatusColor, p.QuickSlots[0].Level, p.QuickSlots[0].LevelColor, (int)p.QuickSlots[0].Icon.W, p.QuickSlots[0].Name));
		Assert.AreEqual("Hungry", p.Buffs[0].Name);
		Assert.AreEqual(1, state.RegionAt(150, 50));
		Assert.AreEqual("WndBag", state.Regions[1].ClassName);
		Assert.AreEqual((12, 55, 2), (state.Heaps[0].Cell, state.Heaps[0].VisualId, state.Heaps[0].Count));
		Assert.IsTrue(state.Traps[0].Active);
		Assert.AreEqual("Firebloom", state.Plants[0].ClassName);
		Assert.AreEqual(6, state.Targeting.MaxRange);
		Assert.AreEqual(20, state.TextInput.MaxLength);
		CollectionAssert.AreEqual(new short[] { 9, -1 }, state.CustomTiles[4].Data);
	}

	[Test] public void RawTexturesAreTurnedUpright() {
		var w = new ByteWriter();
		w.Begin(Msg.Texture).I32(77).U8(1).U16(1).U16(2).U32(0xFF0000FF).U32(0xFFFF0000).End(); // red above blue
		GameTexture seen = null;
		state.TextureChanged.Add(t => seen = t);
		Feed(w.TickEnd(1));
		Assert.AreEqual(77, seen.Id);
		var top = new Color32[1];
		seen.CopyFrame(new TexFrame { X = 0, Y = 0, W = 1, H = 1 }, top);
		Assert.AreEqual(new Color32(255, 0, 0, 255), top[0]);
		Assert.AreEqual(new Color32(255, 0, 0, 255), seen.Tex.GetPixels32()[1], "the top row is the last one in Unity");
		Assert.AreEqual(new Vector4(0, 0.5f, 1, 1), seen.UvRect(0, 0, 1, 1));
	}

	[Test] public void ATruncatedMessageIsReportedAndSkipped() {
		var w = new ByteWriter();
		w.Begin(Msg.Player).I32(18).End();
		w.Begin(Msg.Cells).U32(1).Cell(1, 1, 1).End(); // no level yet
		w.Begin(250).U8(1).End();                        // unknown: skipped silently
		w.Scene("TitleScene", false);
		LogAssert.Expect(LogType.Error, new Regex("message 13 .*too short"));
		LogAssert.Expect(LogType.Error, new Regex("message 6 .*without a level"));
		Feed(w.TickEnd(1));
		Assert.AreEqual("TitleScene", state.Scene.Name);
		Assert.AreEqual(2, decoder.BadMessages);
	}

	[Test] public void ASteadyStateTickDoesNotAllocate() {
		var w = new ByteWriter().Level(1, 32, 32);
		Feed(w.TickEnd(1));
		void Tick(uint t) {
			w.Begin(Msg.Visuals).U16(200);
			for (int i = 0; i < 200; i++) w.Visual(1000 + i + (int)(t % 3), 0, i, t % 5);
			w.End();
			w.Begin(Msg.Chars).U16(20);
			for (int i = 0; i < 20; i++) w.Char(i, 0, null, i == 0 ? 0 : 1, i, i * 16, t % 7);
			w.End();
			w.Begin(Msg.Log).Str("You see a rat").U32(1).End();
			Feed(w.TickEnd(t));
			state.Smooth(0.01f);
		}
		for (uint t = 2; t < 12; t++) Tick(t);
		for (int i = 0; i < GameState.LogLimit; i++) state.Log.Add(default);
		uint next = 12;
		Tick(next++);
		Assert.That(() => Tick(next++), Is.Not.AllocatingGCMemory());
	}
}
}
