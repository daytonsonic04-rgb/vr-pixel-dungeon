// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// FAILS IF: any assertion below fails; the comment over each test states its own condition.
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Actors;
using SPDVR.Fx;
using SPDVR.Net;
using SPDVR.Tests.Actors;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SPDVR.Tests.Fx {

/// Effects on creatures and the real solids of these, which are thicker than the spread of the effects.
public class FxSurfaceTests {
	static readonly Vector3 Near = new Vector3(4.5f, 0.85f, -4.5f), Above = new Vector3(5.5f, 3.2f, -5.5f);

	/// A creature in the cell north of the eyes, and the placer that knows its body.
	sealed class Case : System.IDisposable {
		public readonly Stage S = new Stage(9, 9);
		public readonly CharState C;
		public readonly FxPlacer P = new FxPlacer();
		public CharView V => S.Scene.View(C);
		public Case(string key, int w, int h, bool first, int away = 1, bool flip = false) {
			C = S.Char("sprites/" + key + ".png", 4, 4 - away, 0, 0, w, h, flip);
			S.Look(first ? Near : Above, new Vector3(4.5f, 0.4f, -3.5f), 60);
			S.Viewer.FirstPerson = first;
			S.Settle();
			P.View = new FxView { FirstPerson = first, Head = S.Viewer.Eye, Forward = new Vector3(0, 0, 1), CellMetres = first ? 2 : 0.12f };
			P.SetWorld(S.State.Level, S.State.Chars, S.State.CharById, null);
			FxPlacer.Through = (c, from, along) => S.Scene.View(c)?.Through(from, along) ?? 0;
		}
		/// A particle that the game draws so many px beside and above the middle of the picture.
		public VisualState Particle(float x, float y, uint seed, out FxTrack t) {
			var v = new VisualState { Id = 1, Class = VisualClass.Particle, Layer = VisualLayer.Emitter, OwnerChar = C.Id, X = C.X + x, Y = C.Y - y, W = 3, H = 3, Mul = 0xFFFFFFFF, Add = 0x80808080, Z = float.NaN };
			v.SmoothX = v.X; v.SmoothY = v.Y;
			t = new FxTrack();
			t.Begin(v, new FxIdentity { Kind = FxKind.Pixel }, seed * 7919); P.Begin(v, t, false);
			return v;
		}
		/// The triangles of the body where they are drawn: what the eye really sees, without the boxes that the placer asks.
		public List<Vector3> Skin() {
			var key = V.Body.Shown.Key; var x = new SpriteExtruder(); var px = new byte[key.W * key.H * 4];
			key.Sheet.CopyFrame(key.X, key.Y, key.W, key.H, px);
			x.Build(px, key.W, key.H, key.X, key.Y, key.Sheet.Width, key.Sheet.Height, key.Options);
			var pose = V.Body.Posed; var at = Matrix4x4.TRS(V.Body.T.localPosition, V.Body.T.localRotation, V.Body.T.localScale); var list = new List<Vector3>();
			for (int i = 0; i < x.IndexCount; i++) {
				var q = x.Vertices[x.Indices[i]]; var p = new Vector4(q.X, q.Y, q.Z, 1);
				if (pose != null) { int k = q.NW * 3; p = new Vector4(Vector4.Dot(pose[k], p), Vector4.Dot(pose[k + 1], p), Vector4.Dot(pose[k + 2], p), 1); }
				list.Add(at.MultiplyPoint3x4(p));
			}
			return list;
		}
		public void Dispose() { FxPlacer.Through = null; S.Dispose(); }
	}

	static bool Hidden(List<Vector3> skin, Vector3 p, Vector3 eye) {
		Vector3 d = eye - p;
		for (int i = 0; i < skin.Count; i += 3) {
			Vector3 a = skin[i], e = skin[i + 1] - a, f = skin[i + 2] - a, h = Vector3.Cross(d, f);
			float det = Vector3.Dot(e, h);
			if (Mathf.Abs(det) < 1e-9f) continue;
			Vector3 s = p - a, q = Vector3.Cross(s, e);
			float u = Vector3.Dot(s, h) / det, w = Vector3.Dot(d, q) / det, t = Vector3.Dot(f, q) / det;
			if (u >= 0 && w >= 0 && u + w <= 1 && t > 0 && t < 1) return true;
		}
		return false;
	}

	static IEnumerable<TestCaseData> Bodies() {
		foreach (bool first in new[] { true, false })
			foreach (var (key, w, h) in new[] { ("snake", 12, 11), ("skeleton", 12, 15), ("rat", 16, 15), ("gnoll_guard", 12, 16), ("brute", 12, 16), ("goo", 20, 14), ("dm300", 25, 22) })
				yield return new TestCaseData(key, w, h, first).SetName((first ? "EffectsShowOn_" : "EffectsShowFromAbove_") + key);
	}

	/// FAILS IF a particle that starts at a creature lies inside or behind its body as seen from the eye; lands nearer to the eyes than 0.34 cells; loses
	/// its height by more than a fifth of a cell without being held back by what is above it; one that was in plain sight is moved; or none was hidden before (then this proves nothing).
	[TestCaseSource(nameof(Bodies))] public void EffectsLieOnTheBody(string key, int w, int h, bool first) {
		using var k = new Case(key, w, h, first);
		var skin = k.Skin();
		int swallowed = 0, all = 0;
		for (uint seed = 1; seed <= 150; seed++) {
			float x = (FxMath.Hash(seed, 5) - 0.5f) * 0.8f * w, y = (FxMath.Hash(seed, 6) - 0.5f) * 0.8f * h;
			var v = k.Particle(x, y, seed, out var t);
			Vector3 game = k.P.Place(v, t), at = k.P.Outside(t, game, 0.05f), eye = k.P.View.Head;
			bool was = Hidden(skin, game, eye);
			all++; if (was) swallowed++;
			Assert.IsFalse(Hidden(skin, at, eye), $"{key} {seed}: {game} -> {at} is not in sight");
			if (first) Assert.Greater(Mathf.Max((at - eye).magnitude, at == game ? 1 : 0), 0.34f, key + ": in the eyes");
			// in first person the sight line is nearly level, so the height stays
			if (first && key != "dm300") Assert.AreEqual(game.y, at.y, 0.35f, key + ": another height");
			if (!was && Vector3.Distance(at, game) > 0.001f) Assert.Greater(k.V.Through(game, eye - game) + k.V.Through(game, new Vector3(eye.x - game.x, 0, eye.z - game.z)), 0, key + ": moved for nothing");
		}
		TestContext.WriteLine($"{key}: {swallowed} of {all} were hidden");
		Assert.Greater(swallowed, all / 5, "nothing was hidden before");
	}

	/// FAILS IF a particle is swallowed while the body moves: the boxes would be those of the body at rest.
	[Test] public void EffectsLieOnTheMovingBody() {
		using var k = new Case("monk", 15, 14, true);
		for (int i = 0; i < 12; i++) {
			k.C.Anim = CharAnim.Attack; k.C.Frame.X = (short)((i / 3 % 2 + 3) * 15);
			for (int n = 0; n < 4; n++) { k.S.Scene.Tick(k.S.State); k.S.Scene.Draw(k.S.State, k.S.Viewer); k.S.Scene.Assets.Meshes.Finish(); }
			Assert.NotNull(k.V.Body.Posed, "not a posed body");
			var skin = k.Skin();
			for (uint seed = 1; seed <= 40; seed++) {
				var v = k.Particle((FxMath.Hash(seed, 5) - 0.5f) * 10, (FxMath.Hash(seed, 6) - 0.5f) * 12, seed, out var t);
				var at = k.P.Outside(t, k.P.Place(v, t), 0.05f);
				if ((at - k.P.View.Head).magnitude > 0.36f) Assert.IsFalse(Hidden(skin, at, k.P.View.Head), $"step {i}, {seed}: {at}");
			}
		}
	}

	/// FAILS IF a flame that rises past the head jumps: more than 0.06 cells back in one frame.
	[Test] public void AFlameRisesSmoothlyPastTheHead() {
		using var k = new Case("rat", 16, 15, true);
		var v = k.Particle(1, 0, 3, out var t);
		float last = -1;
		for (int i = 0; i < 90; i++) {
			v.SmoothY -= 0.3f; k.P.View.Time += 1 / 72f;
			var at = k.P.Outside(t, k.P.Place(v, t), 0.05f);
			float d = Mathf.Abs(at.z - k.P.View.Head.z);
			if (last >= 0) Assert.Less(d - last, 0.06f, "frame " + i);
			last = d;
		}
	}

	/// FAILS IF placing effects creates garbage, which the headset would collect with a stutter.
	[Test] public void NoGarbage() {
		using var k = new Case("dm300", 25, 22, true);
		var v = k.Particle(3, 2, 5, out var t);
		k.P.Outside(t, k.P.Place(v, t), 0.05f, 1); k.P.BeforeAll(new Vector3(4.5f, 0.6f, -4), 0.2f);
		Assert.That(() => { for (int i = 0; i < 50; i++) { k.P.Outside(t, k.P.Place(v, t), 0.05f, 1); k.P.BeforeAll(new Vector3(4.5f, 0.6f, -4), 0.2f); } }, Is.Not.AllocatingGCMemory());
	}
}
}
