// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SPDVR.Actors;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Tests.Actors {

public class ActorLogicTests {
	/// FAILS IF the height taken out of a jump (CharSprite.JumpTweener) is wrong by more than 1.5 px after the third tick,
	/// or is not 0 again after landing, for any target within 8 cells and any usual tick length.
	[Test] public void JumpsBecomeHeight([Values(1 / 90f, 1 / 60f, 1 / 30f)] float dt) {
		float worst = 0; string where = "";
		var hop = new HopTracker();
		for (int j = -8; j <= 8; j++) for (int i = -8; i <= 8; i++) {
			if (i == 0 && j == 0 || i * i + j * j > 64) continue;
			hop.Reset();
			float d = Mathf.Max(1, Mathf.Sqrt(i * i + j * j)), time = 0;
			for (int k = 0; k < 3; k++) hop.Tick(200, 200, false, dt);
			for (int n = 1; time < 0.1f * d; n++) {
				time += dt;
				float p = Mathf.Min(1, time / (0.1f * d)), rise = 8 * d * p * (1 - p);
				hop.Tick(200 + 16 * i * p, 200 + 16 * j * p - rise, false, dt);
				float e = Mathf.Abs(hop.Height - rise);
				if (n >= 3 && e > worst) { worst = e; where = $"{i},{j} tick {n}: {hop.Height} instead of {rise}"; }
			}
			for (int k = 0; k < 4; k++) hop.Tick(200 + 16 * i, 200 + 16 * j, false, dt);
			Assert.AreEqual(0, hop.Height, "after landing at " + i + "," + j);
			Assert.IsFalse(hop.Airborne);
		}
		Assert.Less(worst, 1.5f, where);
	}

	/// FAILS IF the height the game tells is not used as it is, a push lifts a figure although the game says that it does not,
	/// or a game that tells nothing gets no jump at all.
	[Test] public void TheGamesOwnHeightWins() {
		var h = new JumpHeight();
		h.Tick(200, 200, false, 0.02f, 0, true);
		for (int i = 1; i < 6; i++) { h.Tick(200 + 3 * i, 200 - 2 * i, false, 0.02f, 0, true); Assert.AreEqual(0, h.Now, "push"); Assert.IsFalse(h.Airborne); }
		h.Tick(220, 180, false, 0.02f, 9.5f, true); Assert.AreEqual((9.5f, 0f, true), (h.Now, h.Previous, h.Airborne));
		h.Tick(222, 200, false, 0.02f, 0, true); Assert.AreEqual((0f, 9.5f, false), (h.Now, h.Previous, h.Airborne));
		h = new JumpHeight(); float top = 0; // 4 cells to the right, as CharSprite.JumpTweener
		for (int i = 0; i < 3; i++) h.Tick(200, 200, false, 0.02f, 0, false);
		for (int i = 1; i <= 20; i++) { float p = i / 20f; h.Tick(200 + 64 * p, 200 - 32 * p * (1 - p), false, 0.02f, 0, false); top = Mathf.Max(top, h.Now); }
		Assert.AreEqual(8, top, 1.5f, "guessed");
	}

	/// FAILS IF a guard of the vault has no mark, or anything has one that the 2D game does not show as an awake enemy.
	[Test] public void OnlyGuardsOfTheVaultAreMarked() {
		var vault = new LevelState { ClassName = "VaultLevel" };
		CharState C(CharKind k, CharFlags f = 0, int hp = 5) => new CharState { Kind = k, Flags = f, Hp = hp };
		Assert.IsTrue(Patrols.Marked(vault, C(CharKind.Enemy), false));
		Assert.IsFalse(Patrols.Marked(new LevelState { ClassName = "CityLevel" }, C(CharKind.Enemy), false), "elsewhere");
		Assert.IsFalse(Patrols.Marked(vault, C(CharKind.Enemy), true), "a mimic that looks like a chest");
		Assert.IsFalse(Patrols.Marked(vault, C(CharKind.Neutral), false), "sentries are no walkers");
		foreach (var f in new[] { CharFlags.Dying, CharFlags.Sleeping, CharFlags.Invisible }) Assert.IsFalse(Patrols.Marked(vault, C(CharKind.Enemy, f), false), f.ToString());
	}

	/// FAILS IF a push (effects/Pushing), a step or a teleport lifts the figure by more than 1.5 px after the second tick.
	[Test] public void PushesStepsAndTeleportsStayOnTheFloor() {
		const float dt = 1 / 60f;
		var hop = new HopTracker();
		for (int j = -6; j <= 6; j++) for (int i = -6; i <= 6; i++) {
			if (i == 0 && j == 0) continue;
			hop.Reset(); hop.Tick(0, 0, false, dt);
			// Visual.update: the mean speed of the tick moves it, the speed falls to 0 in 0.15 s
			float x = 0, y = 0, sx = 2 * 16 * i / 0.15f, sy = 2 * 16 * j / 0.15f, ax = -sx / 0.15f, ay = -sy / 0.15f;
			int n = 0;
			for (float t = dt; t < 0.15f; t += dt) {
				float hx = sx + ax * dt, hy = sy + ay * dt;
				x += (sx + hx) / 2 * dt; y += (sy + hy) / 2 * dt; sx = hx; sy = hy;
				hop.Tick(x, y, false, dt);
				if (++n > 2) Assert.Less(hop.Height, 1.5f, $"push {i},{j} tick {n}");
			}
		}
		hop.Reset(); hop.Tick(0, 0, true, dt);
		for (int k = 1; k < 12; k++) { hop.Tick(k * 2.6f, -k * 2.6f, true, dt); Assert.AreEqual(0, hop.Height, "step"); }
		hop.Reset(); hop.Tick(0, 0, false, dt); hop.Tick(300, 200, false, dt);
		Assert.AreEqual(0, hop.Height, "teleport");
	}

	static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));
	static readonly float[] gazes = { 15, 45, 60, 90 };

	/// FAILS IF for any direction and viewer the broad side is more than 41 degrees away from the viewer, the figure looks to the
	/// wrong side, shows its face while walking away, or shows its back while coming closer.
	[Test] public void FiguresAreReadableFromEverywhere() {
		foreach (float gaze in gazes) foreach (bool left in new[] { false, true }) for (int look = 0; look < 360; look += 7) for (int from = 0; from < 360; from += 11) {
			Vector2 d = Dir(look), e = Dir(from);
			var s = new FacingState();
			Facing.Turn(ref s, gaze > 75 ? Stance.Front : Stance.Side, gaze, left, d.x, d.y, e.x, e.y, true, 0.01f);
			var q = Quaternion.Euler(0, s.Yaw, 0);
			Vector3 normal = q * Vector3.back, eye = new Vector3(e.x, 0, e.y);
			string at = $"gaze {gaze} look {look} from {from}";
			Assert.Greater(Mathf.Abs(Vector3.Dot(normal, eye)), Mathf.Cos(41 * Mathf.Deg2Rad), at);
			Vector3 right = Vector3.Cross(Vector3.up, -eye), nose = q * (left ? Vector3.left : Vector3.right);
			float side = Vector3.Dot(new Vector3(d.x, 0, d.y), right);
			if (Mathf.Abs(side) > 0.3f) Assert.Greater(side * Vector3.Dot(nose, right), 0, at + " wrong side");
			float towards = Vector2.Dot(d, e);
			if (towards < -0.6f) Assert.IsTrue(s.Away, at); if (towards > 0) Assert.IsFalse(s.Away, at);
		}
	}

	/// FAILS IF a head that sways by 5 degrees makes a resting figure turn, or a figure that decided to turn needs more than 0.3 s.
	[Test] public void FiguresIgnoreASwayingHeadButTurnQuickly() {
		var s = new FacingState();
		Vector2 e = Dir(-90);
		Facing.Turn(ref s, Stance.Side, 45, false, 1, 0, e.x, e.y, false, 0.014f);
		float yaw = s.Yaw;
		for (int i = 0; i < 500; i++) {
			e = Dir(-90 + 5 * Mathf.Sin(i * 0.1f));
			Facing.Turn(ref s, Stance.Side, 45, false, 1, 0, e.x, e.y, false, 0.014f);
			Assert.AreEqual(yaw, s.Yaw);
		}
		e = Dir(-90);
		bool quick = true; int frames = 0;
		do { Facing.Turn(ref s, Stance.Side, 45, false, -1, 0, e.x, e.y, quick, 1 / 72f); frames++; } while (s.Turning && frames < 1000);
		Assert.Less(frames / 72f, 0.3f);
		Assert.Greater(Mathf.Abs(Facing.Wrap(yaw - s.Yaw)), 90);
	}

	/// FAILS IF what a flat creature is drawn to look at is not where it looks.
	[Test] public void FlatCreaturesPointWhereTheyLook() {
		for (int look = 0; look < 360; look += 15) {
			var d = Dir(look); var s = new FacingState();
			Facing.Turn(ref s, Stance.Flat, 0, false, d.x, d.y, 1, 0, false, 0.01f);
			var nose = Quaternion.Euler(90, s.Yaw, 0) * Vector3.right;
			Assert.Less(Vector3.Distance(nose, new Vector3(d.x, 0, d.y)), 0.01f);
			Assert.Greater((Quaternion.Euler(90, s.Yaw, 0) * Vector3.back).y, 0.99f, "its back is up");
		}
	}

	/// FAILS IF the front of a chest does not point at the side the viewer is on, or the answer changes when the viewer moves.
	[Test] public void SquareThingsKeepTheirDirection() {
		var yaws = new SquareYaws(); int cell = 0;
		foreach (var e in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right, new Vector2(0.8f, 0.6f) }) {
			float yaw = yaws.Get(++cell, e.x, e.y);
			Assert.Greater(Vector3.Dot(Quaternion.Euler(0, yaw, 0) * Vector3.back, new Vector3(e.x, 0, e.y)), 0.7f, e.ToString());
			Assert.AreEqual(yaw, yaws.Get(cell, -e.x, -e.y));
		}
	}

	/// FAILS IF the price is not found in a shop title of any translation of the game.
	[Test] public void PricesAreReadInEveryLanguage() {
		string dir = Path.Combine(AssetSource.RepoRoot, "core/src/main/assets/messages/items");
		int languages = 0;
		foreach (var f in Directory.GetFiles(dir, "items*.properties")) {
			var m = Regex.Match(File.ReadAllText(f), @"^items\.heap\.for_sale=(.*)$", RegexOptions.Multiline);
			if (!m.Success) continue;
			languages++;
			string format = Regex.Replace(m.Groups[1].Value.TrimEnd('\r'), @"\\u([0-9a-fA-F]{4})", x => ((char)Convert.ToInt32(x.Groups[1].Value, 16)).ToString());
			foreach (string item in new[] { "scroll of upgrade", "sword +3", "2x dart" }) foreach (int price in new[] { 5, 180, 2000 }) {
				if (item[0] == '2' && !format.StartsWith("%1$d")) continue; // a title that begins with a digit reads as a price
				Assert.AreEqual(price, ShopPrice.Parse(format.Replace("%1$d", price.ToString()).Replace("%2$s", item)), Path.GetFileName(f) + ": " + format);
			}
		}
		Assert.Greater(languages, 10);
		Assert.AreEqual(-1, ShopPrice.Parse("a chest")); Assert.AreEqual(-1, ShopPrice.Parse("")); Assert.AreEqual(-1, ShopPrice.Parse(null));
	}

	/// FAILS IF a weapon does not leave the fist at the thumb, the hand is not on it, or its size is not the one listed.
	[Test] public void WeaponsSitInTheHand() {
		foreach (var f in SpriteManifest.Items(AssetSource.RepoRoot).Where(f => f.Texture == "sprites/items.png" && (f.Y / 16 >= 6 && f.Y / 16 <= 8 || f.X == 64 && f.Y == 29 * 16 || f.X == 0 && f.Y == 144))) {
			var look = HoldLooks.Get(f.X / 16, f.Y / 16);
			HoldLooks.Pose(look, f.W, f.H, out var p, out var q, out float s);
			Vector3 At(float x, float y) => p + q * new Vector3((x - f.W / 2f) / 16, y / 16, 0) * s;
			string n = f.Name + " " + look.Kind;
			float length = look.Length * (look.Kind == HoldKind.Fist ? 1 : HoldLooks.InHand);
			Assert.AreEqual(length, Vector3.Distance(At(0, 0), At(f.W, f.H)), 0.001f, n);
			if (look.Kind == HoldKind.Blade || look.Kind == HoldKind.BladeLeft) {
				Vector3 butt = look.Kind == HoldKind.Blade ? At(0, 0) : At(f.W, 0), tip = look.Kind == HoldKind.Blade ? At(f.W, f.H) : At(0, f.H);
				Assert.Less(Vector3.Angle(tip - butt, Vector3.forward), 0.1f, n);
				Assert.Less(new Vector2(butt.x, butt.y).magnitude, 0.001f, n + ": the hand is beside the handle");
				Assert.AreEqual(-look.Grip * length, butt.z, 0.001f, n);
			}
			if (look.Kind == HoldKind.Crossbow) Assert.Less(Vector3.Angle(At(f.W, f.H) - At(0, 0), Vector3.down), 0.1f, n);
			if (look.Kind == HoldKind.Shield) Assert.Less(Vector3.Angle(q * Vector3.back, Vector3.down), 0.1f, n + ": shows its front to the enemy");
		}
	}

	/// FAILS IF a creature has bent wings; options that differ only in the wings count as equal; or, in any
	/// frame of the hawk, bending does more than move the surface: a quad crosses a bend, a corner is not where the bend puts it (so
	/// that a gap opens), or a triangle faces against its normals. Also FAILS IF a wing tip of frames 1 and 3 hangs as low as the feet.
	[Test] public void BentWingsStayWhole() {
		var tex = new Texture2D(2, 2);
		tex.LoadImage(File.ReadAllBytes(Path.Combine(AssetSource.RepoRoot, "core/src/main/assets/sprites/spirit_hawk.png")));
		int tw = tex.width, th = tex.height; var all = tex.GetPixels32();
		UnityEngine.Object.DestroyImmediate(tex);
		foreach (var f in SpriteManifest.Chars(AssetSource.RepoRoot, p => (256, 256))) {
			var e = SpriteLooks.Char(SpriteLooks.Key(f.Texture), f.X, f.Y, f.W, f.H).Extrude;
			Assert.AreEqual((0, 0, 0f, 0f), (e.WingLeft, e.WingRight, e.WingRise, e.WingSweep), f.Texture);
		}
		SpriteExtruder bent = new SpriteExtruder(), flat = new SpriteExtruder();
		for (int n = 0; n < 7; n++) {
			var px = new byte[15 * 15 * 4];
			for (int y = 0; y < 15; y++) for (int x = 0; x < 15; x++) {
				var c = all[(th - 1 - y) * tw + n * 15 + x]; int i = (y * 15 + x) * 4;
				px[i] = c.r; px[i + 1] = c.g; px[i + 2] = c.b; px[i + 3] = c.a;
			}
			// the hawk has a 3D body now; this is how its picture was bent, and how any picture still can be
			var o = new ExtrudeOptions { DepthScale = 1, MaxHalf = 9, Back = BackFill.All, WingLeft = n == 3 ? 6 : 5, WingRight = n == 3 ? 11 : 10, WingSweep = 0.5f, WingRise = n == 1 ? 0.7f : n == 3 ? 0.9f : -0.3f };
			var level = o; level.WingRise = level.WingSweep = 0;
			Assert.IsFalse(o.Equals(level), "the cache would mix them up");
			bent.Build(px, 15, 15, n * 15, 0, tw, th, o); flat.Build(px, 15, 15, n * 15, 0, tw, th, level);
			Assert.Greater(bent.VertexCount, 0); Assert.AreEqual(flat.VertexCount, bent.VertexCount);
			float tip = float.MaxValue;
			for (int q = 0; q < bent.VertexCount; q += 4) {
				float lo = float.MaxValue, hi = float.MinValue;
				for (int k = q; k < q + 4; k++) {
					VoxelVertex a = flat.Vertices[k], b = bent.Vertices[k];
					float x = a.X * 16 + 7.5f, beyond = Mathf.Max(0, o.WingLeft - x, x - o.WingRight);
					lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x);
					string at = $"frame {n} corner {k}";
					Assert.AreEqual(a.X, b.X, 1e-5f, at);
					Assert.AreEqual(a.Y * 16 + o.WingRise * beyond, b.Y * 16, 0.02f, at); Assert.AreEqual(a.Z * 16 + o.WingSweep * beyond, b.Z * 16, 0.02f, at);
					if (beyond > 2.9f) tip = Mathf.Min(tip, b.Y * 16);
				}
				foreach (int bend in new[] { o.WingLeft, o.WingRight }) Assert.IsFalse(lo < bend - 0.1f && hi > bend + 0.1f, $"frame {n} quad {q / 4} crosses {bend}");
			}
			for (int i = 0; i < bent.IndexCount; i += 3) {
				VoxelVertex a = bent.Vertices[bent.Indices[i]], b = bent.Vertices[bent.Indices[i + 1]], c = bent.Vertices[bent.Indices[i + 2]];
				var face = Vector3.Cross(new Vector3(b.X - a.X, b.Y - a.Y, b.Z - a.Z), new Vector3(c.X - a.X, c.Y - a.Y, c.Z - a.Z));
				Assert.Greater(Vector3.Dot(face, new Vector3(a.NX + b.NX + c.NX, a.NY + b.NY + c.NY, a.NZ + b.NZ + c.NZ)), 0, $"frame {n} triangle {i / 3}");
			}
			if (n == 1 || n == 3) Assert.Greater(tip, bent.MinY * 16 + 1, $"frame {n}: the wings hang to the feet"); // the feet are 1 px high
		}
	}

	/// FAILS IF a state bit gives a glow other than the one of that state, so that the ordinals moved against CharSprite.State.
	[Test] public void StateBitsFollowTheOriginal() {
		string src = File.ReadAllText(Path.Combine(AssetSource.RepoRoot, "core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/sprites/CharSprite.java"));
		var names = Regex.Match(src, @"enum State\s*\{([^}]*)\}").Groups[1].Value.Split(',').Select(x => x.Trim()).ToList();
		foreach (var (name, bit) in new[] { ("BURNING", 0), ("LEVITATING", 1), ("PARALYSED", 3), ("FROZEN", 4), ("ILLUMINATED", 5), ("CHILLED", 6), ("MARKED", 8), ("HEALING", 9), ("SHIELDED", 10), ("HEARTS", 11) })
			Assert.AreEqual(bit, names.IndexOf(name), name);
		string heap = File.ReadAllText(Path.Combine(AssetSource.RepoRoot, "core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/items/Heap.java"));
		var types = Regex.Match(heap, @"enum Type\s*\{([^}]*)\}").Groups[1].Value.Split(',').Select(x => x.Trim().Replace("_", "").ToLower()).Where(x => x != "").ToList();
		CollectionAssert.AreEqual(types, Enum.GetNames(typeof(HeapType)).Select(x => x.ToLower()));
	}
}
}
