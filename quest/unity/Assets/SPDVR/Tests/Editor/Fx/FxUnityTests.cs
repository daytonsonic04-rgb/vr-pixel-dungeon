// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
// Effects and sound inside Unity: shaders, drawing, budgets, audio files.
// FAILS IF: any assertion below fails; the comment over each test states its own condition.
using System.Collections;
using System.IO;
using NUnit.Framework;
using SPDVR.App;
using SPDVR.Audio;
using SPDVR.Net;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Alloc = UnityEngine.TestTools.Constraints.Is;

namespace SPDVR.Tests.Fx {

public class FxUnityTests {
	static readonly string[] Names = { "FxInstanced", "FxMesh", "FxScreen" };

	/// FAILS IF an effect shader has an error, or a variant that the Quest uses (Vulkan, multiview) does not compile.
	[Test] public void ShadersCompileForQuest() {
		foreach (var name in Names) {
			var s = Resources.Load<Shader>("Shaders/Fx/" + name);
			Assert.NotNull(s, name);
			foreach (var m in ShaderUtil.GetShaderMessages(s)) Assert.AreNotEqual(ShaderCompilerMessageSeverity.Error, m.severity, name + ": " + m.message + " line " + m.line);
			var pass = ShaderUtil.GetShaderData(s).GetSubshader(0).GetPass(0);
			var looks = name == "FxInstanced" ? new[] { "_FX_PICTURE", "_FX_SOLID", "_FX_CUTOUT", "_FX_GLOW", "_FX_PUFF", "_FX_BUBBLE", "_FX_BEAM", "_FX_CURTAIN", "_FX_RING" }
				: name == "FxMesh" ? new[] { "_FX_FONT", "" } : new[] { "" };
			foreach (var look in looks) {
				var keys = new System.Collections.Generic.List<string> { "STEREO_MULTIVIEW_ON", "FOG_LINEAR" };
				if (name == "FxInstanced") keys.Add("PROCEDURAL_INSTANCING_ON");
				if (look != "") keys.Add(look);
				foreach (var stage in new[] { ShaderType.Vertex, ShaderType.Fragment }) {
					var r = pass.CompileVariant(stage, keys.ToArray(), ShaderCompilerPlatform.Vulkan, BuildTarget.Android);
					string why = "";
					foreach (var m in r.Messages) why += m.message + " (line " + m.line + ") ";
					Assert.IsTrue(r.Success, name + " " + look + " " + stage + ": " + why);
				}
			}
		}
	}

	static FxShow Busy(ViewMode mode) {
		var s = new FxShow(mode);
		var hero = s.Char(1, 6, 9, CharKind.Hero);
		var foe = s.Char(2, 6, 4, CharKind.Enemy);
		var other = s.Char(3, 9, 5, CharKind.Enemy);
		var friend = s.Char(4, 3, 5, CharKind.Ally);
		s.Fire(10, 3); s.Fire(11, 3); s.Fire(11, 4);
		for (int x = 1; x < 4; x++) for (int y = 2; y < 4; y++) s.Gas(x, y);
		s.Torch(4, 1); s.Torch(9, 1);
		s.Danger(7, 6); s.Danger(8, 6); s.Danger(8, 7);
		s.Shield(friend); s.Bar(foe, 0.5f); s.Bar(other, 0.9f); s.Number(foe, "12", 0xFF8800); s.Emote(other); s.Spell(friend);
		s.Lightning(new Vector2(hero.X, hero.Y), new Vector2(foe.X, foe.Y));
		s.DeathRay(new Vector2(friend.X, friend.Y), new Vector2(foe.X, foe.Y));
		s.Flare(other, 7, 16, 0xFFFF00);
		s.Ripple(5, 7);
		return s;
	}

	/// FAILS IF drawing effects in a steady scene creates garbage: the headset would stutter whenever it is collected.
	[Test] public void NoGarbagePerFrame() {
		using (var s = Busy(ViewMode.FirstPerson)) {
			s.Aim(new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.6f, -4.5f), 90);
			s.Emitters.Clear();
			for (int i = 0; i < 40; i++) { float x = 20 + i * 4; s.Add(VisualLayer.Emitter, s.Solid(0xEE7722FF), new TexFrame { W = 1, H = 1 }, x, 60, 4, 4); }
			for (int i = 0; i < 300; i++) s.Tick();
			var state = s.State; var fx = s.Fx;
			Assert.That(() => { for (int i = 0; i < 20; i++) { state.Ticked.Fire(); fx.Update(FxShow.Dt); fx.LateUpdate(FxShow.Dt); } }, Alloc.Not.AllocatingGCMemory());
		}
	}

	/// FAILS IF effects alone take more than 40 of the 150 draw calls or more than 4 lights, with 900 visuals.
	[Test] public void StaysInTheBudget() {
		using (var s = Busy(ViewMode.FirstPerson)) {
			s.Aim(new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.6f, -4.5f), 90);
			for (int i = 0; i < 700; i++) { float x = 20 + i % 28 * 6, y = 40 + i / 28 * 4; s.Add(VisualLayer.Gas, s.Solid(0x4488EEFF), new TexFrame { W = 1, H = 1 }, x, y, 4, 4).Flags = VisualFlags.Additive; }
			for (int i = 0; i < 180; i++) s.Tick();
			TestContext.WriteLine(s.State.Visuals.Count + " visuals, " + s.Fx.Instances + " instances, " + s.Fx.DrawCalls + " draw calls, " + s.Fx.ActiveLights + " lights");
			Assert.Greater(s.State.Visuals.Count, 750); Assert.Greater(s.Fx.Instances, 700);
			Assert.LessOrEqual(s.Fx.DrawCalls, 40); Assert.LessOrEqual(s.Fx.ActiveLights, 4);
		}
	}

	static void Save(FxShow s, string name, Vector3 eye, Vector3 look, float fov) {
		var t = s.Shot(1200, 900, eye, look, fov);
		string dir = System.Environment.GetEnvironmentVariable("SPDVR_FX_SHOTS");
		if (!string.IsNullOrEmpty(dir)) { Directory.CreateDirectory(dir); File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); }
		int pink = 0;
		foreach (var c in t.GetPixels32()) if (c.r > 230 && c.g < 25 && c.b > 230) pink++;
		Object.DestroyImmediate(t);
		Assert.Less(pink, 50, name + ": pink pixels mean a broken shader");
	}

	/// Pictures for a person (or model) to judge; written to $SPDVR_FX_SHOTS. FAILS by itself only when a shader is pink.
	/// The pictures are WRONG IF: the danger cells (7,6) (8,6) (8,7) are not framed by red walls of light with a crosshair on
	/// the floor, or walls stand between two of them; lightning does not run from the viewer to the middle enemy as a jagged
	/// blue-white line; the red ray does not end on it; "12" is missing, mirrored or without its icon to the left; a bar is
	/// not half green (left) and red (right); gas in the left corner is a flat sheet; flames lie on the floor instead of
	/// rising; the torches are not on the far wall; the ally has no bubble or spell icon; the right enemy has no rays or emote.
	[UnityTest] public IEnumerator Pictures() {
		ShaderUtil.allowAsyncCompilation = false;
		using (var s = Busy(ViewMode.FirstPerson)) {
			s.Build();
			s.Aim(new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.6f, -4.5f), 90);
			s.Silent = true;
			for (int i = 0; i < 160; i++) s.Tick();
			s.Silent = false;
			for (int i = 0; i < 20; i++) { s.Tick(); yield return null; } // the lights need some frames to come up
			Save(s, "fp", new Vector3(6.5f, 0.85f, -9.6f), new Vector3(6.5f, 0.55f, -4.5f), 85); yield return null;
			Save(s, "fp-left", new Vector3(5.2f, 0.85f, -7f), new Vector3(2.6f, 0.6f, -3.5f), 70); yield return null;
			Save(s, "fp-right", new Vector3(8.2f, 0.85f, -8.5f), new Vector3(10.2f, 0.5f, -3.5f), 70); yield return null;
			s.Throw(s.State.Hero, s.State.CharById[3], 720);
			s.Bolt(s.State.Hero.X, s.State.Hero.Y, 10.5f * 16, 6.1f * 16, 0x3366FFFF);
			for (int i = 0; i < 12; i++) { s.Tick(); yield return null; }
			// WRONG IF there is no knife in the air between the viewer and the right enemy, or no blue trail at chest height
			Save(s, "fp-missiles", new Vector3(5.2f, 0.85f, -9.5f), new Vector3(8.5f, 0.45f, -6f), 70); yield return null;
		}
		using (var s = Busy(ViewMode.Diorama)) {
			s.Build();
			s.Aim(new Vector3(7, 7, -14), new Vector3(7, 0, -6), 55);
			s.Silent = true;
			for (int i = 0; i < 160; i++) s.Tick();
			s.Silent = false;
			for (int i = 0; i < 20; i++) { s.Tick(); yield return null; }
			Save(s, "diorama", new Vector3(7, 7.5f, -14.5f), new Vector3(7, 0, -6), 55);
		}
		using (var s = new FxShow(ViewMode.FirstPerson)) {
			var hero = s.Char(1, 6, 9, CharKind.Hero); var foe = s.Char(2, 6, 5, CharKind.Enemy); var ally = s.Char(3, 4, 6, CharKind.Ally);
			s.Build();
			s.Aim(new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.55f, -4.5f), 85);
			s.Tick();
			s.Char(4, 8, 10, CharKind.Enemy); // behind, on the right
			s.Chain(new Vector2(hero.X, hero.Y), new Vector2(foe.X, foe.Y)); s.Wound(foe); s.AimAt(foe); s.Heal(ally); s.Snow(9, 6); s.Snow(9, 5);
			s.Search(4, 8); s.Search(5, 8); s.Number(hero, "-7", 0xFF0000); s.Danger(6, 9);
			for (int i = 0; i < 80; i++) { s.Tick(); yield return null; }
			s.State.EventRaised.Fire(new GameEvent { Name = "shake", A = 5000, B = 2000 });
			for (int i = 0; i < 20; i++) { s.Tick(); yield return null; }
			// WRONG IF: links do not run from below the view to the enemy; no crosshair or red slash on it; no green crosses round
			// the left figure; no snow in the air on the right; no blue floor tiles on the left; "-7" is not readable in the
			// middle just below eye level; the edges are not red (danger on the hero's own cell); there is no orange arrow on the
			// right side; no rubble falls
			Save(s, "fp-more", new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.55f, -4.5f), 85); yield return null;
			s.State.EventRaised.Fire(new GameEvent { Name = "flash", A = -1 });
			for (int i = 0; i < 3; i++) { s.Tick(); yield return null; }
			// WRONG IF the room cannot be made out behind the flash
			Save(s, "fp-flash", new Vector3(6.5f, 0.85f, -9.5f), new Vector3(6.5f, 0.55f, -4.5f), 85);
		}
	}

	/// FAILS IF one of the 97 audio files of the game cannot be decoded.
	[UnityTest] public IEnumerator EveryAudioFileLoads() {
		using (var bank = new AudioBank()) {
			foreach (var f in SoundList.Sounds) bank.Request(f, false, false);
			foreach (var f in SoundList.Music) bank.Request(f, true, false);
			double end = EditorApplication.timeSinceStartup + 90;
			while (bank.Pending > 0 && EditorApplication.timeSinceStartup < end) { bank.Update(); yield return null; }
			Assert.AreEqual(0, bank.Pending, "still loading"); Assert.AreEqual(0, bank.Failed);
			Assert.AreEqual(SoundList.Sounds.Length + SoundList.Music.Length, bank.Loaded);
			Assert.Greater(bank.Get("music/theme_1.ogg").length, 20); Assert.Greater(bank.Get("sounds/hit.mp3").samples, 100);
		}
	}
}
}
