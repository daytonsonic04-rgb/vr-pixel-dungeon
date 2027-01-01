// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Actors;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SPDVR.Tests.Actors {

/// Which motion the 3D bodies show for what the game tells, tick by tick.
public class ActorMotionTests {
	const float Dt = 1 / 72f;

	/// One creature, to which the game plays animations.
	sealed class Play : IDisposable {
		public readonly Stage S = new Stage(9, 5);
		public readonly CharState C;
		public CharView V => S.Scene.View(C);
		public readonly List<string> Began = new List<string>();
		SPDVR.Actors.Motion last; float lastTime;
		readonly MaterialPropertyBlock props = new MaterialPropertyBlock();

		public Play(string key, int w, int h, int row = 0, int id = 0) {
			C = S.Char("sprites/" + key + ".png", 2, 2, 0, row * h, w, h); C.Id = id;
			S.Look(new Vector3(6.5f, 0.8f, -2.5f), new Vector3(2.5f, 0.5f, -2.5f), 60);
			Show(CharAnim.Idle, 0.3f, 1, 0); // builds the solids
			Began.Clear();
		}
		/// The columns at so many a second, over and over, for some seconds. each: after every rendered frame.
		public void Show(CharAnim a, float seconds, float fps, params int[] columns) => Show(a, seconds, fps, null, columns);
		public void Show(CharAnim a, float seconds, float fps, Action each, params int[] columns) {
			C.Anim = a;
			for (int i = 0; i * Dt < seconds - 0.001f; i++) {
				C.Frame.X = (short)(columns[(int)(i * Dt * fps + 0.001f) % columns.Length] * C.Frame.W);
				S.Scene.Tick(S.State);
				if (V.Doing != null && (V.Doing != last || V.DoingFor < lastTime - 0.5f * V.Doing.Length || V.DoingFor == 0)) Began.Add(V.Doing.GetType().Name);
				last = V.Doing; lastTime = V.DoingFor;
				S.Scene.Draw(S.State, S.Viewer); S.Scene.Assets.Meshes.Finish();
				each?.Invoke();
			}
		}
		public Vector4[] Parts() { V.Body.Object.GetComponent<MeshRenderer>().GetPropertyBlock(props); return props.GetVectorArray("_Parts"); }
		public void Dispose() => S.Dispose();
	}
	static float Apart(Vector4[] a, Vector4[] b) { float m = 0; for (int i = 0; i < a.Length; i++) m = Mathf.Max(m, (a[i] - b[i]).magnitude); return m; }

	/// FAILS IF a blow whose first picture comes twice begins anew before it is over, or the next one, that follows without a pause, does not.
	[TestCase("monk", 15, 14, CharAnim.Attack, 12, "MonkAttack", 3, 4, 3, 4)]
	[TestCase("monk", 15, 14, CharAnim.Attack, 10, "MonkKick", 5, 6, 5)]
	[TestCase("dm300", 25, 22, CharAnim.Zap, 15, "Dm300Zap", 6, 7, 7, 6)]
	[TestCase("dm200", 21, 18, CharAnim.Zap, 15, "Dm200Zap", 7, 8, 8, 7)]
	[TestCase("rat", 16, 15, CharAnim.Attack, 15, "RatAttack", 2, 3, 4, 5, 0)]
	public void ABlowIsShownOnce(string key, int w, int h, CharAnim anim, int fps, string motion, params int[] columns) {
		using var p = new Play(key, w, h);
		p.Show(anim, columns.Length / (float)fps, fps, columns);
		CollectionAssert.AreEqual(new[] { motion }, p.Began);
		p.Show(anim, 0.2f, 1, columns[columns.Length - 1]); // it stays in its last picture for a moment
		p.Show(anim, columns.Length / (float)fps, fps, columns);
		CollectionAssert.AreEqual(new[] { motion, motion }, p.Began);
	}

	/// FAILS IF a charge that the game repeats in short rounds is cut off at the end of each round, is not repeated when it is over, or does not
	/// give way to the blow.
	[TestCase("goo", 20, 14, 20, "GooPump", CharAnim.Zap, "GooBurst", 4, 3, 2, 1, 0)]
	[TestCase("eye", 16, 18, 12, "EvilEyeCharge", CharAnim.Zap, "EvilEyeZap", 3, 4)]
	public void AChargeGoesOn(string key, int w, int h, int fps, string motion, CharAnim blow, string then, params int[] columns) {
		using var p = new Play(key, w, h);
		float longest = 0;
		p.Show(CharAnim.Other, 3.2f, fps, () => longest = Mathf.Max(longest, p.V.DoingFor), columns);
		Assert.AreEqual(motion, p.V.Doing.GetType().Name); Assert.Greater(longest, p.V.Doing.Length - 0.05f);
		Assert.AreEqual(1 + (int)(3.2f / p.V.Doing.Length), p.Began.Count, string.Join(" ", p.Began));
		p.Show(blow, 0.1f, fps, columns);
		Assert.AreEqual(then, p.V.Doing.GetType().Name);
	}

	/// FAILS IF the necromancer's arms sink while he still charges, a throw is repeated although the game has ended it, or the ripper goes on
	/// aiming while it leaps, or stops stabbing when it shows the picture of aiming.
	[Test] public void ActsOfTheirOwn() {
		using (var p = new Play("necromancer", 16, 16)) {
			p.Show(CharAnim.Zap, 0.4f, 10, 5, 6, 7, 8);
			p.Show(CharAnim.Other, 3, 5, () => Assert.Less(p.V.DoingFor, 0.5f), 7, 8);
			Assert.AreEqual("Charging", p.V.Doing.GetType().Name);
		}
		using (var p = new Play("gnoll", 12, 15, 2)) {
			p.Show(CharAnim.Other, 0.25f, 12, 2, 3, 0); p.Show(CharAnim.Other, 2, 1, 0);
			CollectionAssert.AreEqual(new[] { "GnollTricksterAttack" }, p.Began); Assert.IsNull(p.V.Doing);
			p.Show(CharAnim.Other, 0.25f, 12, 2, 3, 0); Assert.AreEqual(2, p.Began.Count, "the next throw");
		}
		using (var p = new Play("ripper", 15, 14)) {
			p.Show(CharAnim.Other, 0.5f, 1, 9); p.Show(CharAnim.Other, 0.3f, 1, 12); p.Show(CharAnim.Idle, 1, 4, 1, 0, 1, 2); p.Show(CharAnim.Other, 0.33f, 12, 0, 9, 11, 9);
			CollectionAssert.AreEqual(new[] { "RipperPrep", "RipperLeap", "RipperStab" }, p.Began);
		}
	}

	/// FAILS IF a guard does not throw when his chain starts, does so before the chain is where he is, or a gnoll in his place does.
	[Test] public void TheGuardThrowsHisChain() {
		foreach (bool guard in new[] { true, false }) using (var p = guard ? new Play("guard", 12, 16) : new Play("gnoll", 12, 15)) {
			var v = new VisualState { Id = 5000, Frame = new TexFrame { TexId = p.S.Tex("effects/effects.png"), X = 6, Y = 16, W = 5, H = 6 }, W = 5, H = 6, Angle = 180 };
			p.S.Scene.AddVisual(v); p.Show(CharAnim.Idle, 0.05f, 1, 0); Assert.IsNull(p.V.Doing, "it has no place yet");
			v.X = p.C.X; v.Y = p.C.Y + 6; /* as the game tells it: a link turns about its lower end */ p.Show(CharAnim.Idle, 0.05f, 1, 0);
			Assert.AreEqual(guard ? "GuardChain" : null, p.V.Doing?.GetType().Name);
			if (guard) Assert.Greater(Vector2.Dot(p.V.Heading, new Vector2(0, -1)), 0.99f, "down the screen is south");
		}
	}

	/// FAILS IF a body goes more than half of the way to its new pose in one frame: from the stills of running into the idle, from the charge into the ray,
	/// or from the idle into the hop of a mimic and back; or if a frozen one moves.
	[Test] public void PosesDoNotJump() {
		void Smooth(Play p, Action change, string what, Vector4[] before) {
			change(); var first = p.Parts();
			p.Show(p.C.Anim, 0.16f, 1, p.C.Frame.X / p.C.Frame.W);
			float whole = Apart(before, p.Parts()), step = Apart(before, first);
			Assert.Greater(whole, 0.05f, what + ": nothing to see"); Assert.Less(step, whole * 0.5f, what);
		}
		using (var p = new Play("goo", 20, 14, 0, 3)) {
			var poser = new Poser(); poser.Begin(p.V.Body.Rig, 0, 0, 0); poser.Solve();
			var still = new Vector4[SPDVR.Actors.Rig.Most * 3]; var now = p.Parts(); Array.Copy(now, still, still.Length);
			for (int i = 0; i < poser.Rig.Count * 3; i++) still[i] = new Vector4(poser.Out[i * 4], poser.Out[i * 4 + 1], poser.Out[i * 4 + 2], poser.Out[i * 4 + 3]);
			p.Show(CharAnim.Run, 0.3f, 15, 3, 2, 1, 2); Assert.IsNull(p.V.Body.Rig, "goo runs frame by frame");
			Smooth(p, () => p.Show(CharAnim.Idle, Dt, 1, 0), "run to idle", still);
			p.C.Flags |= CharFlags.Paralysed; p.Show(CharAnim.Idle, Dt, 1, 0); var a = p.Parts(); p.Show(CharAnim.Idle, 0.3f, 1, 0); Assert.AreEqual(0, Apart(a, p.Parts()), 1e-5f, "frozen");
		}
		using (var p = new Play("eye", 16, 18)) {
			p.Show(CharAnim.Other, 1.3f, 12, 3, 4);
			Smooth(p, () => p.Show(CharAnim.Zap, Dt, 1, 4), "charge to ray", p.Parts());
		}
		using (var p = new Play("mimic", 16, 16)) {
			p.Show(CharAnim.Idle, 2.3f, 5, 3, 3, 3, 4, 4);
			Smooth(p, () => p.Show(CharAnim.Run, Dt, 1, 3), "idle to hop", p.Parts());
			p.Show(CharAnim.Run, 0.3f, 10, 5, 6); Assert.IsNotNull(p.V.Body.Rig, "the hop has a motion");
			Smooth(p, () => p.Show(CharAnim.Idle, Dt, 1, 3), "hop to idle", p.Parts());
		}
	}

	/// FAILS IF a hidden mimic shows anything but the still body without moving parts outside of the one second in six in which it peeps, never peeps, a stealthy
	/// one does, it has a health bar, or it changes its height or size when it wakes.
	[Test] public void AHiddenMimicIsAChestBetweenItsPeeps([Values(0, 1, 2, 3)] int kind) {
		using var p = new Play("mimic", 16, 16, kind); p.C.Hp = 3;
		void Peeps(int column, float from, float to, string what) {
			int moving = 0, n = 0;
			p.Show(CharAnim.Other, 12, 1, () => { n++; if (p.V.Body.Rig != null) moving++; Assert.IsTrue(p.V.Disguised); Assert.IsFalse(ActorScene.WantsBar(p.C, p.V.Disguised)); }, column);
			Assert.That(moving / (float)n, Is.InRange(from, to), what);
		}
		Peeps(0, 0, 0, "stealthy"); Peeps(1, 0.12f, 1 / 6f + 0.01f, "hidden");
		while (p.V.Body.Rig != null) p.Show(CharAnim.Other, Dt, 1, 1);
		float y = p.V.Body.T.localPosition.y, size = p.V.Body.T.localScale.y, low = p.V.Body.Bounds.min.y, high = p.V.Body.Bounds.max.y;
		p.Show(CharAnim.Idle, Dt * 2, 1, 3);
		Assert.IsFalse(p.V.Disguised); Assert.IsNotNull(p.V.Body.Rig);
		Assert.AreEqual(y, p.V.Body.T.localPosition.y, 1e-4f); Assert.AreEqual(size, p.V.Body.T.localScale.y, 1e-4f);
		Assert.AreEqual(low, p.V.Body.Bounds.min.y, 0.1f / 16); Assert.AreEqual(high, p.V.Body.Bounds.max.y, 0.5f / 16);
	}

	/// FAILS IF DM-200 or Goo in the next cell does not draw back at least 0.15 cells from the player's eyes for its blow, which reaches through them otherwise,
	/// stays there afterwards, or draws back although the player looks from above.
	[TestCase("dm200", 21, 18, 15, 4, 5, 6)]
	[TestCase("goo", 20, 14, 10, 8, 9, 10)]
	public void LongBlowsEndBeforeTheEyes(string key, int w, int h, int fps, params int[] blow) {
		foreach (bool first in new[] { true, false }) using (var p = new Play(key, w, h)) {
			p.S.Look(new Vector3(3.5f, 0.8f, -2.5f), new Vector3(2.5f, 0.5f, -2.5f), 60); p.S.Viewer.FirstPerson = first;
			p.Show(CharAnim.Idle, 0.5f, 1, 0);
			float rest = p.V.Body.T.localPosition.x, far = rest;
			p.Show(CharAnim.Attack, blow.Length / (float)fps + 0.05f, fps, () => far = Mathf.Min(far, p.V.Body.T.localPosition.x), blow);
			if (first) Assert.Less(far, rest - 0.15f); else Assert.Greater(far, rest - 0.1f);
			p.Show(CharAnim.Idle, 1.5f, 1, 0);
			Assert.AreEqual(rest, p.V.Body.T.localPosition.x, 0.02f, "afterwards");
		}
	}

	/// Where a point of a part is now, in the world root: px from its pivot, in its own axes.
	static Vector3 At(Play p, string part, float x, float y, float z) {
		var rig = p.V.Body.Rig; int i = rig.Find(part); var k = rig.Bones[i].Rest * new Affine { A = 1, E = 1, I = 1, X = x, Y = y, Z = z };
		var v = new Vector4(k.X / 16, k.Y / 16, -k.Z / 16, 1); var m = p.Parts();
		return p.V.Body.T.TransformPoint(new Vector3(Vector4.Dot(m[i * 3], v), Vector4.Dot(m[i * 3 + 1], v), Vector4.Dot(m[i * 3 + 2], v)));
	}

	/// FAILS IF a drill of DM-300 comes nearer than 0.3 cells to the eyes of the player in the next cell, one of them not within 0.6, or he does not
	/// punch at all, also when his enemy seems to be far away.
	[Test] public void Dm300PunchesBeforeTheEyes([Values(1, 1.414f)] float away, [Values(0, 3, 5)] int id) {
		using var p = new Play("dm300", 25, 22, 0, id);
		var eye = new Vector3(2.5f + away, 0.83f, -2.5f); p.S.Look(eye, new Vector3(2.5f, 0.5f, -2.5f), 60);
		p.Show(CharAnim.Idle, 1, 1, 0);
		float right = 9, left = 9;
		p.Show(CharAnim.Attack, 0.2f, 15, Near, 3, 4, 5); p.Show(CharAnim.Idle, 0.9f, 1, Near, 0);
		void Near() { right = Mathf.Min(right, (At(p, "drillR", 0, 0, 7) - eye).magnitude); left = Mathf.Min(left, (At(p, "drillL", 0, 0, 7) - eye).magnitude); }
		CollectionAssert.AreEqual(new[] { "Dm300Attack" }, p.Began);
		Assert.That(right, Is.InRange(0.3f, 0.6f)); Assert.That(left, Is.InRange(0.3f, 0.6f));
		var moves = SpriteLooks.Char("dm300", 0, 0, 25, 22).Moves;
		Assert.AreSame(moves.Attack, moves.For(Act.Attack, 3, true));
	}

	/// FAILS IF a part gets more than 5 % shorter than in both poses between which it is blended, its pivot leaves the straight way, or the ends are not met.
	[Test] public void BlendedPartsKeepTheirSize() {
		var pivot = new Vector3(0.6f, 0.7f, -0.4f); var random = new System.Random(5); float R(float a) => (float)(random.NextDouble() * 2 - 1) * a;
		Vector4[] Pose(Quaternion q, Vector3 size, Vector3 to) {
			var m = Matrix4x4.TRS(to, q, size) * Matrix4x4.Translate(-pivot); return new[] { m.GetRow(0), m.GetRow(1), m.GetRow(2) };
		}
		for (int n = 0; n < 300; n++) {
			var qa = Quaternion.Euler(R(180), R(180), R(180)); var qb = n < 100 ? qa * Quaternion.Euler(0, 0, 180) : Quaternion.Euler(R(180), R(180), R(180));
			var size = new Vector3(1 + R(0.3f), 1 + R(0.3f), 1 + R(0.3f)); var pa = pivot + new Vector3(R(1), R(1), R(1)); var pb = pivot + new Vector3(R(1), R(1), R(1));
			for (int i = 0; i <= 10; i++) {
				var to = Pose(qa, size, pa); var a = (Vector4[])to.Clone(); var b = Pose(qb, size, pb);
				PoseBlend.Part(to, b, 0, pivot, i / 10f);
				if (i == 0) Assert.Less(Apart(to, a), 1e-3f); if (i == 10) Assert.Less(Apart(to, b), 1e-3f);
				for (int c = 0; c < 3; c++) Assert.AreEqual(size[c], new Vector3(to[0][c], to[1][c], to[2][c]).magnitude, 0.05f * size[c]);
				var at = new Vector4(pivot.x, pivot.y, pivot.z, 1);
				Assert.Less((new Vector3(Vector4.Dot(to[0], at), Vector4.Dot(to[1], at), Vector4.Dot(to[2], at)) - Vector3.Lerp(pa, pb, i / 10f)).magnitude, 1e-3f);
			}
		}
		var x = Pose(Quaternion.identity, Vector3.one, pivot); var y = Pose(Quaternion.Euler(10, 20, 170), Vector3.one, pivot);
		Assert.That(() => { for (int i = 0; i < 50; i++) PoseBlend.Part(x, y, 0, pivot, 0.5f); }, Is.Not.AllocatingGCMemory());
	}

	/// FAILS IF a part that turns all the way round in the idle shrinks when its creature stops running, or the idle does not begin from its start then.
	[TestCase("dm300", 25, 22, "drillR", 2, 90)] [TestCase("undead", 12, 16, "skull", 4, 5)]
	public void WhoStopsRunningDoesNotShrink(string key, int w, int h, string part, int run, float turned) {
		for (int id = 0; id < 6; id++) {
			using var p = new Play(key, w, h, 0, id); p.Show(CharAnim.Idle, 0.5f, 1, 0);
			p.Show(CharAnim.Run, 0.3f, 1, run); Assert.IsNull(p.V.Body.Rig);
			p.Show(CharAnim.Idle, 0.2f, 1, () => {
				if (p.V.Body.Rig == null) return;
				var m = p.Parts(); int i = p.V.Body.Rig.Find(part) * 3; Assert.GreaterOrEqual(i, 0);
				for (int c = 0; c < 3; c++) Assert.Greater(new Vector3(m[i][c], m[i + 1][c], m[i + 2][c]).magnitude, 0.95f, "axis " + c);
				Assert.Less(Vector3.Angle(new Vector3(m[i].y, m[i + 1].y, m[i + 2].y), Vector3.up), turned);
			}, 0);
			Assert.IsNotNull(p.V.Body.Rig);
		}
	}

	/// FAILS IF on the tabletop DM-300 is not 1.5 to 1.7 times as tall as DM-200, Goo or another is bigger than drawn, or what was built bigger than its picture
	/// (snake, larva, piranha) is not as much smaller there as in first person.
	[Test] public void SizesOnTheTabletop() {
		(float tall, float scale) Of(string key, int w, int h) {
			using var p = new Play(key, w, h); p.S.Viewer.FirstPerson = false; p.Show(CharAnim.Idle, 0.1f, 1, 0); return (p.V.Height, p.V.Body.T.localScale.y);
		}
		Assert.That(Of("dm300", 25, 22).tall / Of("dm200", 21, 18).tall, Is.InRange(1.5f, 1.7f));
		foreach (var (key, w, h) in new[] { ("goo", 20, 14), ("dm200", 21, 18), ("rat", 16, 15), ("yog", 20, 19), ("vault_boss_elemental", 31, 31), ("slime", 14, 12) }) Assert.AreEqual(1, Of(key, w, h).scale, 1e-3f, key);
		Assert.AreEqual(1 / 1.5f, Of("snake", 12, 11).scale, 1e-3f); Assert.AreEqual(1 / 1.5f, Of("larva", 12, 8).scale, 1e-3f);
		Assert.AreEqual(1 / 1.4f, SpriteLooks.Char("piranha", 12, 0, 12, 16).Tabletop, 1e-3f);
	}

	/// How near to the player's eyes the body comes, in cells, and how much of a view of 90 degrees it fills; shots: only the parts that a motion shows.
	static (float near, float cover) Seen(Play p, bool shots, int N = 24) {
		const float Away = 8; int hits = 0; float near = Away;
		var v = p.V; var eye = p.S.Viewer.Eye; var to = v.Ground - eye; to.y = 0; var turn = Quaternion.LookRotation(to);
		for (int i = 0; i < N * N; i++) {
			var d = (turn * new Vector3((i % N + 0.5f) * 2 / N - 1, (i / N + 0.5f) * 2 / N - 1, 1)).normalized;
			float t = shots ? Shots(v, eye + d * Away, -d) : v.Through(eye + d * Away, -d); // where the line leaves it is what one sees
			if (t <= 0) continue;
			near = Mathf.Min(near, Away - t); if (t < Away) hits++;
		}
		return (near, hits / (float)(N * N));
	}
	static float Shots(CharView v, Vector3 from, Vector3 along) {
		var b = v.Body; var pose = b.Posed; if (pose == null) return 0;
		var at = Matrix4x4.TRS(b.T.localPosition, b.T.localRotation, b.T.localScale); float best = 0;
		for (int i = 1; i < b.Rig.Count; i++) {
			bool shot = false; for (int k = i; k > 0; k = b.Rig.Bones[k].Parent) shot |= b.Rig.Bones[k].Hidden;
			if (!shot) continue;
			var m = Matrix4x4.identity; for (int k = 0; k < 3; k++) m.SetRow(k, pose[i * 3 + k]);
			m = at * m; if (Mathf.Abs(m.determinant) < 1e-7f) continue;
			var q = m.inverse; best = b.Shown.Boxes.Leaves(i, q.MultiplyPoint3x4(from), q.MultiplyVector(along), best);
		}
		return best;
	}

	/// FAILS IF the boss of the vault, when he strikes from the next cell or shoots from one, two or three cells away, comes nearer than 0.3 cells to the player's
	/// eyes, or he and his shot fill more than half of the view for longer than one picture of 20 a second; or if nothing of his shot is to be seen.
	/// Measured on the boxes round his parts, whose corners stand out of a ball: a quarter more, so the limit is 0.65.
	[Test] public void TheBossLeavesTheViewFree([Values(0, 1, 2)] int form, [Values(CharAnim.Attack, CharAnim.Zap, CharAnim.Operate)] CharAnim anim, [Values(1, 2, 3)] int cells) {
		if (anim == CharAnim.Attack && cells > 1) return; // from there he shoots
		using var p = new Play("vault_boss_elemental", 31, 30, form);
		p.S.Look(new Vector3(2.5f + cells, 0.83f, -2.5f), new Vector3(2.5f, 0.83f, -2.5f), 90); p.Show(CharAnim.Idle, 1, 1, 0);
		float near = 9, most = 0, shot = 0; int n = 0, full = 0;
		void Look() { if (n++ % 2 != 0) return; var s = Seen(p, false); near = Mathf.Min(near, s.near); most = Mathf.Max(most, s.cover); if (s.cover > 0.65f) full++; shot = Mathf.Max(shot, Seen(p, true).cover); }
		p.Show(anim, 0.25f, 12, Look, 4, 5, 6); p.Show(CharAnim.Idle, 1.1f, 1, Look, 0);
		string what = $"near {near:F2}, cover {most:F2}, too much for {full * 2 * Dt:F3} s, shot {shot:F2}";
		TestContext.WriteLine(what);
		Assert.Greater(near, 0.3f, what); Assert.LessOrEqual(full * 2 * Dt, 0.06f, what); Assert.Greater(shot, 0.02f, what);
	}

	/// Between the eyes of the player and the nearest corner of the faces that are drawn: in the boxes of Seen a slanting sword is twice as thick.
	static float Surface(Play p) {
		var b = p.V.Body; var mesh = b.Object.GetComponent<MeshFilter>().sharedMesh; var pose = b.Posed;
		if (!corners.TryGetValue(mesh, out var all)) { all = new VoxelVertex[mesh.vertexCount]; using var buffer = mesh.GetVertexBuffer(0); buffer.GetData(all); corners[mesh] = all; }
		var at = Matrix4x4.TRS(b.T.localPosition, b.T.localRotation, b.T.localScale); var eye = p.S.Viewer.Eye; float near = 99; front = -99; int last = -1; bool shown = true; var m = at;
		foreach (var c in all) {
			if (pose != null && c.NW != last) {
				last = c.NW; m = Matrix4x4.identity; for (int k = 0; k < 3; k++) m.SetRow(k, pose[last * 3 + k]);
				shown = Mathf.Abs(m.determinant) > 1e-5f; m = at * m; // what is only beginning to grow is a dot
			}
			if (!shown) continue;
			var q = m.MultiplyPoint3x4(new Vector3(c.X, c.Y, c.Z)); front = Mathf.Max(front, q.x); float d = (q - eye).magnitude; if (d < near) { near = d; if (d <= 0.3f) tooNear = b.Rig?.Bones[c.NW].Name + " at " + p.V.DoingFor.ToString("F2"); }
		}
		return near;
	}
	static string tooNear; static float front; // how far it goes towards the player, who looks west
	static readonly Dictionary<Mesh, VoxelVertex[]> corners = new Dictionary<Mesh, VoxelVertex[]>();

	/// FAILS IF any creature in the next cell comes nearer than 0.3 cells to the eyes of the player with anything, in its idle or in any of its acts, or if an
	/// act is not to be had from the game's pictures, so that it was not looked at.
	[Test] public void NothingComesNearerThanThis() {
		var bad = new List<string>(); var seen = new HashSet<(string, int, SPDVR.Actors.Motion)>(); int acts = 0;
		List<ManifestFrame> frames;
		using (var s = new Stage(3, 3)) frames = new List<ManifestFrame>(SpriteManifest.Chars(AssetSource.RepoRoot, t => { var x = s.Textures.Load(t); return (x.Width, x.Height); }));
		foreach (var f in frames) {
			string key = SpriteLooks.Key(f.Texture); var look = SpriteLooks.Char(key, f.X, f.Y, f.W, f.H); int row = f.Y / f.H;
			if (look.Moves == null || Array.IndexOf(Heroes, key) >= 0 || !seen.Add((f.Texture, look.RestY / f.H, null))) continue;
			using var p = new Play(key, f.W, f.H, look.RestY / f.H);
			if (p.V.Body.Rig == null) continue; // an empty row of the sheet
			p.S.Look(new Vector3(3.5f, 0.83f, -2.5f), new Vector3(2.5f, 0.83f, -2.5f), 90);
			float near; int n = 0; void Look() { if (n++ % 2 == 0) near = Mathf.Min(near, Surface(p)); }
			near = 9; p.Show(CharAnim.Idle, 1, 1, Look, look.RestX / f.W); if (near <= 0.3f) bad.Add($"{key}:{row} idle {near:F2}");
			foreach (var (name, m) in look.Moves.All()) {
				if (m == look.Moves.Idle || name == "run" || m.Frames == null || m.Frames.Length == 0) continue;
				bool found = false;
				foreach (CharAnim a in new[] { CharAnim.Attack, CharAnim.Zap, CharAnim.Operate, CharAnim.Other }) {
					foreach (int column in m.Frames) {
						var got = look.Moves.For((Act)(int)a, column, false); if (got != m && !(got is Charging && name == "charge")) continue; // taking aim is wrapped
						near = 9; n = 0; bool went = false;
						p.Show(a, Mathf.Min(0.3f, m.Length), 1, () => { went |= p.V.Doing == got; Look(); }, column); p.Show(CharAnim.Idle, m.Length, 1, Look, look.RestX / f.W);
						if (went) { found = true; acts++; if (near <= 0.3f) bad.Add($"{key}:{row} {name} {near:F2} {tooNear}"); }
						break;
					}
					if (found) break;
				}
				if (!found && !Array.Exists(m.Frames, x => look.Moves.For(Act.Attack, x, true) == m || look.Moves.For(Act.Zap, x, true) == m)) bad.Add($"{key}:{row} {name} not shown"); // those are for two cells and more
			}
		}
		TestContext.WriteLine(acts + " acts\n" + string.Join("\n", bad));
		Assert.Greater(acts, 100); Assert.IsEmpty(bad);
	}
	/// FAILS IF a creature that dies in the next cell comes nearer than 0.3 cells to the eyes of the player in any picture of its sheet, reaches more than 0.08 cells
	/// out of its own cell towards him, or has its middle in the wall behind it because of that; or if none of them had to be moved.
	[Test] public void WhatFallsLiesInItsOwnCell([Values] bool wall) {
		var bad = new List<string>(); int moved = 0, looked = 0; List<ManifestFrame> frames;
		using (var s = new Stage(3, 3)) frames = new List<ManifestFrame>(SpriteManifest.Chars(AssetSource.RepoRoot, t => { var x = s.Textures.Load(t); return (x.Width, x.Height); }));
		foreach (var sheet in System.Linq.Enumerable.GroupBy(frames, f => (f.Texture, f.Y, f.W, f.H))) {
			string key = SpriteLooks.Key(sheet.Key.Texture); if (Array.IndexOf(Heroes, key) >= 0) continue;
			using var p = new Play(key, sheet.Key.W, sheet.Key.H, sheet.Key.Y / sheet.Key.H);
			if (wall) p.S.State.Level.Terrain[2 * 9 + 1] = Terrain.WALL;
			p.S.Look(new Vector3(3.5f, 0.83f, -2.5f), new Vector3(2.5f, 0.83f, -2.5f), 90); p.Show(CharAnim.Idle, 0.3f, 1, 0);
			p.C.Flags |= CharFlags.Dying;
			foreach (var f in sheet) {
				p.C.Frame.Y = (short)f.Y; if (SpriteLooks.Char(key, f.X, f.Y, f.W, f.H).Stance == Stance.Flat) continue;
				p.Show(CharAnim.Die, 2.5f * Dt, 1, f.X / f.W); if (!p.V.Body.Visible) continue; // the first time it is built
				float near = Surface(p), over = front - 3; looked++; if (p.V.Ground.x < 2.49f) moved++;
				if (near <= 0.3f || over > 0.08f || wall && p.V.Ground.x < 2.04f) bad.Add($"{key} {f.X / f.W},{f.Y / f.H}: near {near:F2}, over {over:F2}, middle {p.V.Ground.x:F2}");
			}
		}
		TestContext.WriteLine($"{looked} pictures, {moved} moved\n" + string.Join("\n", bad));
		Assert.Greater(moved, 20); Assert.IsEmpty(bad);
	}
	static readonly string[] Heroes = { "warrior", "mage", "rogue", "huntress", "duelist", "cleric" };

	/// FAILS IF one of the big ones, with a wall or another creature right behind it, draws back so far that its middle is in there, or comes nearer than
	/// 0.3 cells to the player's eyes because it may not; or if it does not get there in the open either, and this looks at nothing.
	[Test] public void ItDoesNotDrawBackIntoTheWall([Values("vault_boss_elemental:0", "vault_boss_elemental:1", "vault_boss_elemental:2", "dm300:0", "goo:0", "yog_fists:0", "king:0")] string who, [Values(CharAnim.Attack, CharAnim.Zap)] CharAnim anim, [Values] bool creature) {
		string key = who.Split(':')[0]; int row = who[who.Length - 1] - '0';
		var (w, h) = key == "goo" ? (20, 14) : key == "dm300" ? (25, 22) : key == "yog_fists" ? (24, 17) : key == "king" ? (16, 16) : (31, 30);
		var moves = SpriteLooks.Char(key, 0, row * h, w, h).Moves; var m = anim == CharAnim.Attack ? moves.Attack : moves.Zap;
		if (m == null) return;
		(float near, float middle) Of(int behind) {
			using var p = new Play(key, w, h, row); float near = 9, middle = 9; int n = 0;
			if (behind == 1) p.S.State.Level.Terrain[2 * 9 + 1] = Terrain.WALL; else if (behind == 2) p.S.Char("sprites/rat.png", 1, 2, 0, 0, 16, 15);
			p.S.Look(new Vector3(3.5f, 0.83f, -2.5f), new Vector3(2.5f, 0.83f, -2.5f), 90); p.Show(CharAnim.Idle, 1, 1, Look, 0);
			p.Show(anim, 0.3f, 1, Look, m.Frames[0]); p.Show(CharAnim.Idle, m.Length, 1, Look, 0);
			void Look() { middle = Mathf.Min(middle, p.V.Ground.x); if (n++ % 2 == 0) near = Mathf.Min(near, Surface(p)); }
			return (near, middle);
		}
		var open = Of(0); var shut = Of(creature ? 2 : 1);
		string what = $"open: near {open.near:F2}, middle at {open.middle:F2}; shut: near {shut.near:F2}, middle at {shut.middle:F2}";
		TestContext.WriteLine(what);
		if (open.middle > 2.04f) Assert.AreEqual(open.middle, shut.middle, 0.02f, what); else Assert.Greater(shut.middle, 2.04f, what);
		if (anim == CharAnim.Attack) Assert.Less(open.middle, 2, what);
		Assert.Greater(shut.near, 0.3f, what);
	}

	/// FAILS IF a ray that starts or ends at a body that hovers as it stands there does not do so within 0.17 cells of the middle of what is drawn: 0.13 for
	/// sentries and wards, which shoot rays. Not the boss of the vault, who is drawn much bigger than his picture.
	[Test] public void RaysMeetTheMiddleOfWhatHovers() {
		List<ManifestFrame> frames; var seen = new HashSet<(string, int)>(); var bad = new List<string>(); var all = new List<string>();
		using (var s = new Stage(3, 3)) frames = new List<ManifestFrame>(SpriteManifest.Chars(AssetSource.RepoRoot, t => { var x = s.Textures.Load(t); return (x.Width, x.Height); }));
		foreach (var f in frames) {
			string key = SpriteLooks.Key(f.Texture); var look = SpriteLooks.Char(key, f.X, f.Y, f.W, f.H);
			if (look.Lift <= 0 || key == "vault_boss_elemental" || key != "wards" && key != "sentry" && f.X > 0 || !seen.Add((key, f.X * 1000 + f.Y))) continue;
			using var s = new Stage(3, 3); var c = s.Char(f.Texture, 1, 1, f.X, f.Y, f.W, f.H); s.Settle();
			try {
				SPDVR.Fx.FxPlacer.Raised = s.Scene.Raised;
				var b = s.Scene.View(c).Body; float drawn = b.T.localPosition.y + b.Bounds.center.y * b.T.localScale.y, ray = SPDVR.Fx.FxPlacer.Middle(c).y;
				string what = $"{key} {f.X},{f.Y}: drawn {drawn:F2}, ray {ray:F2}"; all.Add(what); if (Mathf.Abs(drawn - ray) > (key == "wards" || key == "sentry" ? 0.13f : 0.17f)) bad.Add(what);
			} finally { SPDVR.Fx.FxPlacer.Raised = null; }
		}
		TestContext.WriteLine(string.Join("\n", all));
		Assert.Greater(all.Count, 12); Assert.IsEmpty(bad);
	}

	/// FAILS IF a shot that is a part of the body comes nearer than 0.3 cells to the player's eyes, or is not to be seen; or if it is made smaller on the tabletop as well.
	[TestCase("vault_boss_elemental", 31, 30, 0, 2)] [TestCase("dm100", 16, 14, 0, 1)] [TestCase("dm200", 21, 18, 1, 2)] [TestCase("eye", 16, 18, 0, 1)] [TestCase("golem", 17, 19, 0, 1)]
	[TestCase("crystal_wisp", 12, 14, 0, 1)] [TestCase("elemental", 12, 14, 0, 1)]
	public void ShotsEndBeforeTheEyes(string key, int w, int h, int row, int cells) {
		void Most(bool first, out float near, out float cover) {
			using var p = new Play(key, w, h, row); float n = 9, c = 0;
			p.S.Look(new Vector3(2.5f + cells, 0.83f, -2.5f), new Vector3(2.5f, 0.6f, -2.5f), 90); p.S.Viewer.FirstPerson = first; p.Show(CharAnim.Idle, 1, 1, 0);
			var look = SpriteLooks.Char(key, 0, row * h, w, h); int column = look.Moves.Zap.Frames[0];
			p.Show(CharAnim.Zap, 0.6f, 1, () => { var s = Seen(p, true); n = Mathf.Min(n, s.near); c = Mathf.Max(c, s.cover); }, column);
			near = n; cover = c;
		}
		Most(true, out float near, out float cover); Most(false, out float free, out _);
		TestContext.WriteLine($"near {near:F2}, cover {cover:F2}; as it was made {free:F2}");
		Assert.Greater(near, 0.3f); Assert.Greater(cover, 0.004f); Assert.Less(free, near - 0.03f, "the tabletop shows it as it was made");
	}

	/// FAILS IF a statue wears other armour for a moment while it strikes: the pictures of two of the suits go on in the next row of the sheet.
	[Test] public void AStatueKeepsItsArmour([Values(0, 1, 2, 3, 4, 5)] int armour) {
		int first = new[] { 0, 21, 32, 43, 54, 65 }[armour];
		using var p = new Play("statue", 12, 15);
		void Cell(int c, float seconds) { c += first; p.C.Frame.Y = (short)(c / 21 * 15); p.Show(p.C.Anim, seconds, 1, c % 21); }
		Cell(0, 0.1f); var body = p.V.Body.Shown; Assert.IsNotNull(body.Rig);
		p.C.Anim = CharAnim.Attack; p.Began.Clear();
		foreach (int c in new[] { 8, 9, 10 }) { Cell(c, 1 / 12f); Assert.AreSame(body, p.V.Body.Shown, "picture " + c); }
		CollectionAssert.AreEqual(new[] { "StatueAttack" }, p.Began);
	}

	/// FAILS IF DM-300 twitches while it charges (its two rows by turns, four times a second): moves more than twice as far in a frame as in its idle.
	[Test] public void ChangingTheRowKeepsThePose() {
		using var p = new Play("dm300", 25, 22, 0, 3);
		Vector4[] last = null; float most = 0;
		void Step() { var now = (Vector4[])p.Parts().Clone(); if (last != null) most = Mathf.Max(most, Apart(last, now)); last = now; }
		p.Show(CharAnim.Idle, 2.4f, 1, Step, 0); float calm = most; most = 0; Assert.Greater(calm, 0);
		for (int i = 0; i < 10; i++) { p.C.Frame.Y = (short)(i % 2 * 22); p.Show(CharAnim.Other, 0.25f, 1, Step, 0); }
		Assert.Less(most, calm * 2);
	}

	/// FAILS IF the blow of a hero who hovers is cut off when the game goes back to its picture of hovering, or that is not shown once the blow is over.
	[Test] public void AHoveringHeroStrikesToTheEnd() {
		using var p = new Play("warrior", 12, 15, 1); p.C.Kind = CharKind.Hero;
		p.Show(CharAnim.Other, 0.2f, 1, 18); Assert.IsNull(p.V.Body.Rig);
		p.Show(CharAnim.Attack, 4 / 15f, 15, 13, 14, 15, 0);
		p.Show(CharAnim.Other, 0.3f, 1, 18); Assert.AreEqual("WarriorAttack", p.V.Doing?.GetType().Name);
		p.Show(CharAnim.Other, 1, 1, 18); Assert.IsNull(p.V.Doing); Assert.IsNull(p.V.Body.Rig);
	}

	/// FAILS IF a body that was posed keeps the pose in its properties as a still: Unity would not draw it together with its equals.
	[Test] public void AStillForgetsItsPose() {
		using var p = new Play("rat", 16, 15);
		Assert.IsNotNull(p.Parts());
		p.Show(CharAnim.Run, 0.2f, 1, 6); Assert.IsTrue(p.V.Body.Shared); Assert.IsNull(p.Parts());
		p.Show(CharAnim.Idle, 0.1f, 1, 0); Assert.IsNotNull(p.Parts());
	}

	/// FAILS IF in any motion of any creature a part is not where it is when the whole body is worked out at once, or a motion allocates memory.
	[Test] public void EveryMotionIsSolvedInFull() {
		using var s = new Stage(3, 3);
		var forward = typeof(Poser).GetMethod("Forward", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
		var seen = new HashSet<(string, SPDVR.Actors.Motion, int)>(); var p = new Poser(); var before = new Vector3[SPDVR.Actors.Rig.Most];
		foreach (var f in SpriteManifest.Chars(AssetSource.RepoRoot, t => { var x = s.Textures.Load(t); return (x.Width, x.Height); })) {
			var look = SpriteLooks.Char(SpriteLooks.Key(f.Texture), f.X, f.Y, f.W, f.H);
			if (look.Moves == null) continue;
			SPDVR.Actors.Rig rig = null; int row = look.RestY / f.H;
			foreach (var (name, m) in look.Moves.All()) {
				if (!seen.Add((f.Texture, m, row))) continue;
				if (rig == null) {
					var o = look.Extrude; o.Rigged = true; var meshes = s.Scene.Assets.Meshes;
					var mesh = meshes.Acquire(s.Scene.Assets.Sheet(s.Textures.Load(f.Texture)), look.RestX, look.RestY, f.W, f.H, o); meshes.Finish(); rig = mesh.Rig; meshes.Release(mesh);
				}
				if (rig == null) break; // an empty row of the sheet
				string at = f.Texture + " " + name;
				void Once(float t) { p.Begin(rig, t, 0.3f, row); look.Moves.Idle?.Idle(p, t % look.Moves.Idle.Length); p.Keep(m.Calm); m.Pose(p, t); p.Solve(); }
				for (int i = 0; i <= 12; i++) {
					Once(m.Length * i / 12);
					for (int b = 0; b < rig.Count; b++) { var w = p.Where(rig.Bones[b].Name); before[b] = new Vector3(w.x, w.y, w.z); }
					forward.Invoke(p, new object[] { 0 });
					for (int b = 0; b < rig.Count; b++) { var w = p.Where(rig.Bones[b].Name); Assert.Less((before[b] - new Vector3(w.x, w.y, w.z)).magnitude, 1e-4f, at + " " + rig.Bones[b].Name); }
				}
				Assert.That(() => { for (int i = 0; i < 12; i++) Once(m.Length * i / 12); }, Is.Not.AllocatingGCMemory(), at);
			}
		}
		Assert.Greater(seen.Count, 150);
	}

	const uint Earth = 1u << CharView.EarthArmour;
	static Solid Worn(Play p) => p.V.Body.Shown.Key.Options.Solid;

	/// FAILS IF a gnoll guard wears his clay without the game saying so, or not although it does, standing, striking, running or dying; loses it again and
	/// again; breaks it while nothing happened, or when he dies in it.
	[Test] public void TheGuardWearsHisClayWhileTheGameSaysSo() {
		var look = SpriteLooks.Char("gnoll_guard", 0, 0, 12, 16);
		foreach (bool clay in new[] { true, false }) using (var p = new Play("gnoll_guard", 12, 16)) {
			p.S.State.Chars.Remove(p.C); p.S.Scene.Remove(p.C); p.S.State.Chars.Add(p.C); // as if he was met only now
			p.C.States = clay ? Earth : 0;
			void As(CharAnim a, int fps, params int[] columns) => p.Show(a, columns.Length / (float)fps + 0.1f, fps, () => {
				if (p.V.Body.Shown == null) return; // not built yet
				Assert.AreSame(clay ? look.Extrude.Solid : look.Bare, Worn(p), a.ToString()); Assert.IsNull(p.V.Shards);
			}, columns);
			As(CharAnim.Idle, 2, 0, 0, 0, 1); As(CharAnim.Attack, 12, 2, 3, 0); As(CharAnim.Run, 12, 4, 5, 6, 7);
			p.C.States = 0; p.C.Hp = 0; p.C.Flags |= CharFlags.Dying; // his death ends the dust in the original
			As(CharAnim.Die, 12, 8, 9, 10);
		}
	}

	/// FAILS IF the clay does not begin to fall just where he wore it in that moment, a piece is not near the floor after 0.42 s or sinks through it, any is left after
	/// 0.7 s, or he himself moves otherwise than a guard who loses nothing.
	[TestCase(CharAnim.Idle, 0)] [TestCase(CharAnim.Attack, 2)] [TestCase(CharAnim.Run, 5)]
	public void TheClayFallsOffTheGuard(CharAnim anim, int column) {
		using var p = new Play("gnoll_guard", 12, 16); using var other = new Play("gnoll_guard", 12, 16);
		foreach (var x in new[] { p, other }) { x.C.States = Earth; x.Show(CharAnim.Idle, 0.3f, 1, 0); x.Show(anim, 0.2f, 1, column); }
		var worn = anim == CharAnim.Run ? null : p.Parts(); int parts = SPDVR.Actors.Rig.Most * 3;
		var props = new MaterialPropertyBlock();
		Vector4[] Shards() { p.V.Shards.Object.GetComponent<MeshRenderer>().GetPropertyBlock(props); return props.GetVectorArray("_Parts"); }
		Vector3 Middle(Vector4[] m, int bone) { var r = p.V.Shards.Rig.Bones[bone].Rest; var v = new Vector4(r.X / 16, r.Y / 16, -r.Z / 16, 1); return new Vector3(Vector4.Dot(m[bone * 3], v), Vector4.Dot(m[bone * 3 + 1], v), Vector4.Dot(m[bone * 3 + 2], v)); }
		p.C.States = 0;
		float time = 0; int pieces = 0; bool lay = false;
		p.Show(anim, 0.7f, 1, () => {
			other.Show(anim, Dt, 1, column);
			if (p.V.Shards != null) {
				Assert.IsTrue(p.V.Shards.Visible); var now = Shards(); var rig = p.V.Shards.Rig; pieces = 0;
				for (int i = 0; i < rig.Count; i++) {
					if (!rig.Bones[i].Name.StartsWith("clay")) continue;
					pieces++; var at = Middle(now, i);
					if (time == 0) {
						int on = p.V.Body.Rig == null ? 0 : p.V.Body.Rig.Find(rig.Bones[rig.Bones[i].Parent].Name);
						for (int k = 0; k < 3; k++) Assert.Less((now[i * 3 + k] - (worn == null ? new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, 0) : worn[on * 3 + k])).magnitude, 1e-3f, rig.Bones[i].Name);
					}
					Assert.Greater(at.y, -0.01f);
					if (time > 0.42f) { lay = true; Assert.Less(at.y, 0.09f, rig.Bones[i].Name); }
				}
			}
			if (p.V.Body.Rig != null && p.V.Body.Rig == p.V.Body.Shown.Rig) { var a = p.Parts(); var b = other.Parts(); if (a != null && b != null && p.V.Body.Rig.Like(other.V.Body.Rig)) Assert.Less(Apart(a, b), 1e-3f, "he himself"); }
			time += Dt;
		}, column);
		Assert.AreEqual(10, pieces); Assert.IsTrue(lay); Assert.IsNull(p.V.Shards);
		Assert.AreSame(SpriteLooks.Char("gnoll_guard", 0, 0, 12, 16).Bare, Worn(p));
	}

	/// FAILS IF the guard in his clay is not the approved body any more (its triangles; the pictures of solids.sh tell the rest), his body without it has other parts,
	/// is in more pieces than that, shows clay or nothing where the original shows his fur, or the clay alone has anything but clay.
	[Test] public void UnderTheClayIsHisFur() {
		using var s = new Stage(3, 3); var t = s.Textures.Load("sprites/gnoll_guard.png"); var sheet = s.Scene.Assets.Sheet(t); var meshes = s.Scene.Assets.Meshes;
		var look = SpriteLooks.Char("gnoll_guard", 0, 0, 12, 16);
		SpriteMesh Made(Solid solid, int column, bool rigged) { var o = look.Extrude; o.Solid = solid; o.Rigged = rigged; var m = meshes.Acquire(sheet, column * 12, 0, 12, 16, o); meshes.Finish(); return m; }
		int most = 0; for (int i = 0; i < 11; i++) most = Mathf.Max(most, Made(look.Extrude.Solid, i, false).Triangles);
		var whole = Made(look.Extrude.Solid, 0, true); var bare = Made(look.Bare, 0, true);
		Assert.AreEqual((4596, 6096, 22), (most, whole.Triangles, whole.Rig.Count)); Assert.IsTrue(whole.Rig.Like(bare.Rig)); Assert.Less(bare.Triangles, whole.Triangles);
		Assert.LessOrEqual(Made(look.Shards, 0, true).Triangles, 7000);

		var pixels = new byte[12 * 16 * 4]; var a = new Sculptor(); var b = new Sculptor();
		void Build(Sculptor k, Solid solid, int column) { sheet.CopyFrame(column * 12, 0, 12, 16, pixels); k.Start(pixels, 12, 16, column * 12, 0, sheet.Width, sheet.Height); solid.Build(k); }
		var clay = new HashSet<Ink>(); // what only the clay is made of
		Build(a, look.Shards, 0); foreach (var i in a.Palette) if (i.Kind != 0) clay.Add(i);
		Assert.AreEqual(2, clay.Count, "one colour of clay and one of its cracks");
		for (int column = 0; column < 11; column++) {
			Build(a, look.Extrude.Solid, column); Build(b, look.Bare, column);
			Assert.AreEqual(Pieces(a, out _), Pieces(b, out string where), "pieces of frame " + column + ":" + where);
			foreach (var i in b.Palette) Assert.IsFalse(clay.Contains(i), "clay in frame " + column);
			int covered = 0; // everything but clay is as it was
			for (int i = 0; i < a.Grid.Length; i++) {
				var x = a.Palette[a.Grid[i]];
				if (clay.Contains(x)) covered++; else Assert.AreEqual(x, b.Palette[b.Grid[i]], "frame " + column);
			}
			Assert.Greater(covered, 500);
		}
	}

	/// How many separate things the voxels are (what touches by a corner is one); where: one voxel of each, in px, and their numbers.
	static int Pieces(Sculptor s, out string where) {
		const int X = 1, X0 = Sculptor.NX, Z = Sculptor.NX, Y = Sculptor.NX * Sculptor.NZ;
		var seen = new bool[s.Grid.Length]; var todo = new Stack<int>(); int n = 0; where = "";
		for (int i = 0; i < seen.Length; i++) {
			if (s.Grid[i] == 0 || seen[i]) continue;
			n++; seen[i] = true; todo.Push(i); int size = 0;
			while (todo.Count > 0) {
				int at = todo.Pop(); size++;
				for (int n3 = 0; n3 < 27; n3++) { int d = (n3 % 3 - 1) * X + (n3 / 3 % 3 - 1) * Y + (n3 / 9 - 1) * Z, k = at + d; if (k >= 0 && k < seen.Length && s.Grid[k] != 0 && !seen[k]) { seen[k] = true; todo.Push(k); } }
			}
			where += $" {size} at ({(i % X0 - X0 / 2) / 2f} {i / Y / 2f} {(i / X0 % Sculptor.NZ - Sculptor.NZ / 2) / 2f})";
		}
		return n;
	}

	/// FAILS IF DM-300 is not 1.5 to 1.7 times as tall as DM-200, Goo not half as tall again as a slime, or the elemental boss of the vault not twice as tall as an elemental.
	[Test] public void TheBossesAreBig() {
		float Tall(string key, int w, int h) { using var p = new Play(key, w, h); return p.V.Height; }
		Assert.That(Tall("dm300", 25, 22) / Tall("dm200", 21, 18), Is.InRange(1.5f, 1.7f));
		Assert.Greater(Tall("goo", 20, 14), 1.5f * Tall("slime", 14, 12));
		Assert.Greater(Tall("vault_boss_elemental", 31, 31), 2 * Tall("elemental", 12, 14));
	}

	/// FAILS IF a part that has turned round once is not at rest again when only some of its pose is kept, or 190 degrees are not taken as -170.
	[Test] public void KeepingAPartOfAPoseTakesTheShortWay() {
		using var play = new Play("rat", 16, 15);
		var p = new Poser(); p.Begin(play.V.Body.Rig, 0, 0, 0);
		p["head"].Roll = -360; p["head"].Yaw = 190; p["head"].Pitch = 90; p.Keep(0.3f);
		Assert.AreEqual((0f, -51f, 27f), ((float)Math.Round(p["head"].Roll, 2), (float)Math.Round(p["head"].Yaw, 2), (float)Math.Round(p["head"].Pitch, 2)));
	}
}
}
