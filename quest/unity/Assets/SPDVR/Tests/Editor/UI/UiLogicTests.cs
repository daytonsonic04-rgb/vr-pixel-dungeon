// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using NUnit.Framework;
using SPDVR.Net;
using SPDVR.UI;
using UnityEngine;

namespace SPDVR.Tests.UI {

/// The UI's decisions, without a scene. They use managed math only, so they also run outside Unity:
/// Tests/Editor/UI/Offline~/run.sh
public class UiLogicTests {
	const int SW = 1280, SH = 800;

	sealed class Recorder : IGameInput {
		public readonly List<string> Log = new List<string>();
		public readonly List<Vector2> At = new List<Vector2>();
		public void Pointer(PointerPhase phase, float x, float y, int pointer = 0, int button = 0) { Log.Add(phase + " " + pointer); At.Add(new Vector2(x, y)); }
		public void Scroll(float x, float y, float amount) { Log.Add("Scroll " + (amount > 0 ? "down" : "up")); At.Add(new Vector2(x, y)); }
		public void HandleCell(int cell, int button = 0) { }
		public void GameAction(string name, bool pressed) { }
		public void TapAction(string name) { }
		public void Step(int dx, int dy) { }
		public void Text(TextKind kind, string text = "") { }
		public void Lifecycle(LifecycleOp op) { }
		public void UiSize(int w, int h, float density) { }
		public void QuickSlot(int slot, bool longPress = false) { }
		public void PickUp() { }
		public void DebugCommand(string command) { }
		public string Without(string phase) => string.Join(",", Log.FindAll(l => !l.StartsWith(phase)));
	}

	/// A surface panel without its picture.
	sealed class TestPanel : UiPanel {
		public SurfacePointer To;
		public override void OnHover(int hand, Vector2 px) => To.Hover(hand, px);
		public override void OnLeave(int hand) => To.Leave(hand);
		public override void OnDown(int hand, Vector2 px, bool poke) => To.Down(hand, px, poke);
		public override void OnDrag(int hand, Vector2 px) => To.Drag(hand, px);
		public override void OnUp(int hand, Vector2 px) => To.Up(hand, px);
		public override void OnCancel(int hand) => To.Cancel(hand);
		public override void OnScroll(int hand, Vector2 px, float amount) => To.Game.Scroll(px.x, px.y, amount);
	}

	static TestPanel Panel(in PanelPlacement p, float yaw, Vector3 head, SurfacePointer to) => new TestPanel {
		To = to, Bounds = p.Px, Pose = PanelLayout.PoseOf(p, yaw, head, p.Distance), Scrolls = true,
		Sheet = new PixelSheet { Sheet = new SheetGeometry(p.Radius), Ref = p.Ref, Mpp = p.Mpp }
	};

	// FAILS IF: a message over the log's corner is still part of the log's picture, takes the whole log away, or cuts itself.
	[Test] public void NoScrapOfAMessageInTheLog() {
		var l = new PanelLayout();
		l.Build(new List<UiRegion> { Region(RegionKind.Log, 1, 0, 486, 470, 200), Region(RegionKind.Toast, 2, 358, 621, 332, 69) }, 1280, 800, true);
		var log = l.Panels.Find(p => p.Kind == RegionKind.Log); var toast = l.Panels.Find(p => p.Kind == RegionKind.Toast);
		Assert.AreEqual(2, l.Panels.Count);
		Assert.AreEqual(1, l.Covers.Count);
		Assert.Less(log.CoverFrom, 1); Assert.GreaterOrEqual(toast.CoverFrom, 1);
	}

	// FAILS IF: the top of the status below the log is part of the log's picture, or more than that is taken from the log.
	[Test] public void TheLogEndsAboveTheStatus() {
		var l = new PanelLayout(); var all = FullHud(); l.Build(all, 1280, 800, true);
		var log = l.Panels.Find(p => p.Kind == RegionKind.Log); var status = all.Find(r => r.Kind == RegionKind.Status);
		Assert.Less(log.Px.Bottom, status.Y); Assert.Greater(log.Px.Bottom, status.Y - 3); Assert.AreEqual(590, log.Px.Y);
	}

	static UiRegion Region(RegionKind k, int id, int x, int y, int w, int h) => new UiRegion { Kind = k, Id = id, X = x, Y = y, W = w, H = h, ClassName = "" };

	/// The game's landscape layout at 320x200, times four.
	static List<UiRegion> Hud() => new List<UiRegion> {
		Region(RegionKind.Status, 1, 0, 0, 350, 152), Region(RegionKind.Menu, 2, 1150, 0, 130, 90),
		Region(RegionKind.Toolbar, 3, 280, 696, 720, 104), Region(RegionKind.Log, 4, 0, 590, 540, 100),
		Region(RegionKind.Tag, 5, 1184, 596, 96, 96), Region(RegionKind.Tag, 6, 1184, 500, 96, 96), Region(RegionKind.Tag, 7, 1184, 404, 96, 96),
		Region(RegionKind.BossBar, 8, 480, 28, 260, 64)
	};

	/// The game's full interface, which the host chooses, as it was sent in a real run with a tag and a boss added.
	static List<UiRegion> FullHud() => new List<UiRegion> {
		Region(RegionKind.Menu, 1, 1168, 0, 112, 63), Region(RegionKind.Log, 2, 0, 590, 400, 96), Region(RegionKind.Status, 3, 0, 684, 480, 116),
		Region(RegionKind.Toolbar, 4, 756, 477, 524, 78), Region(RegionKind.InventoryPane, 5, 720, 555, 560, 245),
		Region(RegionKind.Tag, 6, 1208, 400, 72, 72), Region(RegionKind.Tag, 7, 1208, 326, 72, 72), Region(RegionKind.BossBar, 8, 480, 20, 320, 64)
	};

	static readonly Vector3 Head = new Vector3(0.1f, 1.62f, -0.05f);

	// FAILS IF: a point of a panel, seen along the ray from the head, is not mapped back to its own pixel within 0.05 px.
	[Test] public void RaysReturnToTheirPixel() {
		var rnd = new System.Random(3);
		for (int n = 0; n < 2000; n++) {
			float d = 0.4f + (float)rnd.NextDouble() * 2, radius = n % 3 == 0 ? 0 : d * (1.1f + (float)rnd.NextDouble());
			var p = new PanelPlacement {
				Px = new PxRect(0, 0, SW, SH), Ref = new Vector2(rnd.Next(300, 900), rnd.Next(200, 600)), Radius = radius, Distance = d,
				Yaw = rnd.Next(-180, 180), Pitch = rnd.Next(-50, 40), Mpp = PanelLayout.MppFor(50, d, SW)
			};
			var panel = Panel(p, rnd.Next(-180, 180), Head, null);
			var px = new Vector2(rnd.Next(0, SW), rnd.Next(0, SH));
			Vector3 at = panel.PointAt(px);
			Assert.IsTrue(panel.Project(Head, (at - Head).normalized, out var back, out float dist), "missed, case " + n);
			Assert.Less((back - px).magnitude, 0.05f, "case " + n);
			Assert.AreEqual((at - Head).magnitude, dist, 1e-3f);
			var touched = panel.Touch(at, out float depth);
			Assert.Less((touched - px).magnitude, 0.05f);
			Assert.AreEqual(0, depth, 1e-4f);
		}
	}

	// FAILS IF: Look does not point along Dir, or rolls the horizon.
	[Test] public void LookHasNoRoll() {
		for (int yaw = -180; yaw <= 180; yaw += 15)
			for (int pitch = -80; pitch <= 80; pitch += 10) {
				var q = UiPose.Look(yaw, pitch);
				Assert.Less((q * new Vector3(0, 0, 1) - UiPose.Dir(yaw, pitch)).magnitude, 1e-4f);
				Assert.AreEqual(0, (q * new Vector3(1, 0, 0)).y, 1e-4f);
				Assert.Greater((q * new Vector3(0, 1, 0)).y, 0);
			}
	}

	// FAILS IF: cells overlap a covering window, or together are not exactly the uncovered area.
	[Test] public void CutLeavesExactlyTheUncoveredPart() {
		var r = new PxRect(100, 100, 600, 400);
		var over = new List<PxRect> { new PxRect(300, 200, 200, 600), new PxRect(50, 50, 100, 100), new PxRect(900, 0, 50, 50) };
		var cells = new List<PxRect>();
		PanelCutter.Cut(r, over, 37, cells);
		float area = 0;
		foreach (var c in cells) {
			area += c.W * c.H;
			Assert.LessOrEqual(c.W, 37.01f);
			foreach (var o in over) Assert.IsFalse(c.X < o.Right - 0.01f && o.X < c.Right - 0.01f && c.Y < o.Bottom - 0.01f && o.Y < c.Bottom - 0.01f);
		}
		Assert.AreEqual(600 * 400 - 200 * 300 - 50 * 50, area, 1f);
	}

	// FAILS IF: from the head, a window in front does not cover the hole cut for it into the one behind, within 0.02 degrees.
	[Test] public void StackedWindowsFitTheirHoles() {
		var regions = Hud();
		regions.Add(Region(RegionKind.Window, 20, 300, 60, 680, 680));
		regions.Add(Region(RegionKind.Window, 21, 380, 250, 500, 300));
		regions.Add(Region(RegionKind.Window, 22, 400, 380, 460, 90));
		var layout = new PanelLayout();
		layout.Build(regions, SW, SH, true);
		var windows = layout.Panels.FindAll(p => p.Anchor == UiAnchor.Window);
		Assert.AreEqual(3, windows.Count);
		var back = Panel(windows[0], 20, Head, null);
		for (int i = 1; i < 3; i++) {
			var front = Panel(windows[i], 20, Head, null);
			var b = windows[i].Px;
			foreach (var px in new[] { new Vector2(b.X, b.Y), new Vector2(b.Right, b.Y), new Vector2(b.X, b.Bottom), new Vector2(b.Right, b.Bottom) }) {
				Vector3 u = (back.PointAt(px) - Head).normalized, v = (front.PointAt(px) - Head).normalized;
				Assert.Less(Vector3.Cross(u, v).magnitude * Mathf.Rad2Deg, 0.02f);
			}
			Assert.Less((front.PointAt(new Vector2(640, 400)) - Head).magnitude, (back.PointAt(new Vector2(640, 400)) - Head).magnitude);
		}
		foreach (var p in layout.Panels) if (p.Anchor == UiAnchor.Hud) Assert.IsFalse(p.Px.Overlaps(windows[0].Px), p.Kind + " shows the window's pixels");
	}

	// FAILS IF: the log stays readable through a wrist held before it, or fades with the wrist 11 degrees below or 30 beside.
	[Test] public void LogFadesOnlyBehindTheWrist() {
		Assert.Less(PanelLayout.LogBehindWrist(5, 3), 0.2f);
		Assert.AreEqual(1, PanelLayout.LogBehindWrist(2, 11), 1e-4f);
		Assert.AreEqual(1, PanelLayout.LogBehindWrist(-30, 0), 1e-4f);
	}

	// FAILS IF: a window the game opened at the side is not within 0.1 degrees of the middle, a change of its size moves
	// it, or the next window is not centred by its own place.
	[Test] public void SideWindowsComeToTheMiddle() {
		var layout = new PanelLayout();
		var regions = FullHud();
		regions.Add(Region(RegionKind.Window, 1001, 800, 300, 420, 400));
		Vector3 Middle(float x, float y) {
			layout.Build(regions, SW, SH, true);
			var p = layout.Panels.Find(q => q.Anchor == UiAnchor.Window);
			return Panel(p, 0, Head, null).PointAt(new Vector2(x, y)) - Head;
		}
		var first = Middle(1010, 500);
		Assert.AreEqual(0, UiPose.YawOf(first), 0.1f);
		Assert.AreEqual(PanelLayout.WindowPitch, UiPose.PitchOf(first), 0.1f);
		regions[regions.Count - 1] = Region(RegionKind.Window, 1001, 800, 200, 420, 500);
		Assert.Less((Middle(1010, 500) - first).magnitude, 1e-4f);
		regions[regions.Count - 1] = Region(RegionKind.Window, 1002, 300, 100, 600, 600);
		Assert.Less((Middle(600, 400) - first).magnitude, 1e-4f);
	}

	// FAILS IF: a small window (an item's) is less than 24 degrees wide, a large one is enlarged at all, anything open reaches
	// further than 19 degrees sideways or 15 up and down from the middle because of the enlargement, or a window that grows
	// a little makes itself larger or smaller while it still fits.
	[Test] public void SmallWindowsAreMadeReadable() {
		Vector2 Size(params PxRect[] open) {
			var layout = new PanelLayout(); var regions = FullHud();
			for (int i = 0; i < open.Length; i++) regions.Add(Region(RegionKind.Window, 100 + i, (int)open[i].X, (int)open[i].Y, (int)open[i].W, (int)open[i].H));
			layout.Build(regions, SW, SH, true);
			float yaw = 0, pitch = 0;
			foreach (var p in layout.Panels) {
				if (p.Anchor != UiAnchor.Window) continue;
				var panel = Panel(p, 0, Head, null);
				Vector3 a = panel.PointAt(new Vector2(p.Px.X, p.Px.Y + p.Px.H / 2)) - Head, b = panel.PointAt(new Vector2(p.Px.Right, p.Px.Y + p.Px.H / 2)) - Head, c = panel.PointAt(new Vector2(p.Ref.x, p.Px.Y)) - Head, e = panel.PointAt(new Vector2(p.Ref.x, p.Px.Bottom)) - Head;
				yaw = Math.Max(yaw, Math.Max(Math.Abs(UiPose.YawOf(a)), Math.Abs(UiPose.YawOf(b))));
				pitch = Math.Max(pitch, Math.Max(Math.Abs(UiPose.PitchOf(c) - PanelLayout.WindowPitch), Math.Abs(UiPose.PitchOf(e) - PanelLayout.WindowPitch)));
			}
			return new Vector2(yaw * 2, pitch * 2);
		}
		var item = new PxRect(802, 587, 396, 183);
		var one = Size(item);
		Assert.Greater(one.x, 24); Assert.Less(one.x, 38); Assert.Less(one.y, 30);
		Assert.AreEqual(39.5f, Size(new PxRect(200, 100, 880, 600)).x, 2.5f, "a large one");
		var both = Size(new PxRect(480, 300, 320, 200), new PxRect(340, 250, 600, 300));
		Assert.Less(both.x, 38); Assert.Less(both.y, 30);
		var l = new PanelLayout(); var r = FullHud();
		r.Add(Region(RegionKind.Window, 7, 440, 300, 400, 200)); l.Build(r, SW, SH, true);
		float before = l.Panels.Find(p => p.Anchor == UiAnchor.Window).Mpp;
		r[r.Count - 1] = Region(RegionKind.Window, 7, 440, 280, 400, 240); l.Build(r, SW, SH, true);
		Assert.AreEqual(before, l.Panels.Find(p => p.Anchor == UiAnchor.Window).Mpp, 1e-7f);
	}

	// FAILS IF: in any view, hand or size the inventory is not straight over the hot bar and as wide, 1 to 5 cm above it, or one
	// of them is not fixed in the view.
	[Test] public void TheInventoryStandsOverTheHotBar() {
		foreach (bool diorama in new[] { false, true }) foreach (bool left in new[] { false, true }) foreach (float size in new[] { 0.7f, 1f, 1.5f }) {
			var layout = new PanelLayout { Diorama = diorama, LeftHanded = left, Size = size };
			layout.Build(FullHud(), SW, SH, true);
			var pane = layout.Panels.Find(p => p.Kind == RegionKind.InventoryPane); var bar = layout.Panels.Find(p => p.Kind == RegionKind.Toolbar);
			Assert.IsTrue(pane.Locked && bar.Locked);
			var b = Panel(pane, 0, Head, null); var t = Panel(bar, 0, Head, null);
			foreach (float k in new[] { 0f, 0.5f, 1f }) {
				Vector3 under = b.PointAt(new Vector2(pane.Px.X + pane.Px.W * k, pane.Px.Bottom)), over = t.PointAt(new Vector2(bar.Px.X + bar.Px.W * k, bar.Px.Y));
				Assert.AreEqual(UiPose.YawOf(over - Head), UiPose.YawOf(under - Head), 1.5f, "the edges at " + k);
				Assert.Greater(under.y, over.y); Assert.That((under - over).magnitude, Is.InRange(0.01f, 0.05f));
			}
		}
	}

	// FAILS IF: the name of a pointed-at item cuts a hole into the panel it lies on, takes input, counts as a window, is
	// missing where it sticks out, or its pixels are more than 0.02 degrees from where that panel's own would be.
	[Test] public void NamesHangOnTheirPanel() {
		UiRegion Tip(int x, int y) { var r = Region(RegionKind.Other, 77, x, y, 143, 38); r.ClassName = "Tooltip"; return r; }
		foreach (bool window in new[] { false, true }) {
			var regions = FullHud();
			if (window) regions.Add(Region(RegionKind.Window, 20, 440, 300, 400, 200));
			var layout = new PanelLayout();
			layout.Build(regions, SW, SH, true);
			var before = new List<PanelPlacement>(layout.Panels);
			int covers = layout.Covers.Count;
			var host = before.Find(p => p.Kind == (window ? RegionKind.Window : RegionKind.InventoryPane));
			foreach (bool inside in new[] { true, false }) {
				regions.Add(Tip((int)host.Px.X + 30, (int)host.Px.Y + (inside ? 30 : -45)));
				layout.Build(regions, SW, SH, true);
				Assert.AreEqual(window, layout.HasFront);
				Assert.AreEqual(covers, layout.Covers.Count);
				for (int i = 0; i < before.Count; i++) Assert.AreEqual(before[i], layout.Panels[i], before[i].Kind + " changed");
				Assert.AreEqual(before.Count + (inside ? 0 : 1), layout.Panels.Count);
				if (!inside && window) {
					var tip = layout.Panels[before.Count];
					Assert.IsTrue(tip.Passive);
					var px = new Vector2(tip.Px.X + 20, tip.Px.Y + 20);
					Vector3 a = (Panel(tip, 0, Head, null).PointAt(px) - Head).normalized, b = (Panel(host, 0, Head, null).PointAt(px) - Head).normalized;
					Assert.Less(Vector3.Cross(a, b).magnitude * Mathf.Rad2Deg, 0.02f);
				}
				regions.RemoveAt(regions.Count - 1);
			}
		}
	}

	// FAILS IF: two HUD panels cover each other as seen from the head, in either interface, hand setting, view mode or size.
	[Test] public void HudPanelsDoNotOverlap() {
		foreach (float size in new[] { 0.7f, 1f, 1.25f, 1.5f })
			foreach (bool left in new[] { false, true })
				foreach (bool diorama in new[] { false, true })
				foreach (bool full in new[] { false, true }) {
					var layout = new PanelLayout { LeftHanded = left, Diorama = diorama, Size = size };
					var regions = full ? FullHud() : Hud();
					regions.Add(Region(RegionKind.Toast, 9, 420, 560, 440, 80));
					layout.Build(regions, SW, SH, true);
					var boxes = new List<PxRect>(); var names = new List<string>();
					foreach (var p in layout.Panels) {
						if (p.Anchor != UiAnchor.Hud) continue;
						var panel = Panel(p, 0, Head, null);
						float x0 = 999, x1 = -999, y0 = 999, y1 = -999;
						for (int i = 0; i <= 8; i++) for (int j = 0; j <= 1; j++) {
							Vector3 d = panel.PointAt(new Vector2(p.Px.X + p.Px.W * i / 8, p.Px.Y + p.Px.H * j)) - Head;
							float yaw = UiPose.YawOf(d), pitch = UiPose.PitchOf(d);
							x0 = Math.Min(x0, yaw); x1 = Math.Max(x1, yaw); y0 = Math.Min(y0, pitch); y1 = Math.Max(y1, pitch);
						}
						Assert.Less(Math.Max(Math.Abs(x0), Math.Abs(x1)), 62, p.Kind + " is too far to the side");
						boxes.Add(new PxRect(x0, y0, x1 - x0, y1 - y0)); names.Add(p.Kind + "" + p.Id);
					}
					for (int i = 0; i < boxes.Count; i++) for (int j = i + 1; j < boxes.Count; j++) {
						if (names[i].StartsWith("Tag") && names[j].StartsWith("Tag")) continue; // on one sheet, side by side
						Assert.IsFalse(boxes[i].Overlaps(boxes[j]), names[i] + " and " + names[j] + " full=" + full + " left=" + left + " diorama=" + diorama + " size=" + size
							+ Text(boxes[i]) + Text(boxes[j]));
					}
				}
	}
	static string Text(PxRect r) => " [" + r.X + ".." + r.Right + ", " + r.Y + ".." + r.Bottom + "]";

	// FAILS IF: in any size, hand, view or interface the small menu (journal, game menu) hangs anywhere but on the wrist
	// without the weapon, or lies over the status, however many buffs that shows, or over the buttons below it.
	[Test] public void TheMenuIsWornBesideTheStatus() {
		foreach (float size in new[] { 0.7f, 1f, 1.25f, 1.5f })
			foreach (bool left in new[] { false, true })
				foreach (bool diorama in new[] { false, true })
					foreach (bool full in new[] { false, true })
						foreach (int buffs in new[] { 0, 700 }) {
							var layout = new PanelLayout { LeftHanded = left, Diorama = diorama, Size = size };
							var regions = full ? FullHud() : Hud();
							int st = regions.FindIndex(r => r.Kind == RegionKind.Status);
							var status = regions[st]; status.W += buffs; regions[st] = status;
							layout.Build(regions, SW, SH, true);
							var boxes = new List<PxRect>();
							foreach (var kind in new[] { RegionKind.Menu, RegionKind.Status }) {
								var p = layout.Panels.Find(q => q.Kind == kind);
								Assert.AreEqual((kind, UiAnchor.Wrist, false), (p.Kind, p.Anchor, p.Passive));
								// metres on the wrist's plane, y down
								boxes.Add(new PxRect((p.Px.X - p.Ref.x) * p.Mpp, (p.Px.Y - p.Ref.y) * p.Mpp, p.Px.W * p.Mpp, p.Px.H * p.Mpp));
							}
							Assert.LessOrEqual(boxes[0].Right, boxes[1].X - 0.005f);
							Assert.LessOrEqual(boxes[0].Bottom, 0.001f);
							Assert.Greater(boxes[0].X, -0.25f, "too far from the hand");
							Assert.Greater(boxes[0].H, 0.02f, "too small to hit");
						}
	}

	// FAILS IF: with a window, a menu at a cell or other buttons open anywhere on the surface, in any view, hand, size and
	// distance, no panel that takes input shows its middle within 40 degrees of where the player looked; or outside the
	// dungeon the whole surface is not one.
	[Test] public void EveryWindowHasAPanelInReach() {
		var places = new[] { new PxRect(0, 0, 200, 150), new PxRect(1100, 0, 180, 200), new PxRect(0, 620, 240, 180), new PxRect(1000, 560, 280, 240), new PxRect(440, 200, 400, 400), new PxRect(0, 0, 1280, 800) };
		foreach (var kind in new[] { RegionKind.Window, RegionKind.Other })
			foreach (var at in places)
				foreach (float size in new[] { 0.7f, 1f, 1.5f })
					foreach (float distance in new[] { 0.7f, 1.3f, 2.2f })
						for (int k = 0; k < 4; k++) {
							var layout = new PanelLayout { LeftHanded = (k & 1) > 0, Diorama = (k & 2) > 0, Size = size, Distance = distance };
							var regions = FullHud();
							var r = Region(kind, 30, (int)at.X, (int)at.Y, (int)at.W, (int)at.H);
							if (kind == RegionKind.Other) r.ClassName = "RightClickMenu";
							regions.Add(r);
							layout.Build(regions, SW, SH, true);
							Assert.IsTrue(layout.HasFront);
							Assert.AreEqual(kind == RegionKind.Other, layout.HasMenu);
							var p = layout.Panels.Find(q => q.Kind == kind);
							Assert.AreEqual((kind, UiAnchor.Window, false), (p.Kind, p.Anchor, p.Passive));
							var px = new Vector2(p.Px.X + p.Px.W / 2, p.Px.Y + p.Px.H / 2);
							var panel = Panel(p, 35, Head, null);
							Vector3 d = panel.PointAt(px) - Head;
							Assert.Less(Math.Abs(LazyFollow.Wrap(UiPose.YawOf(d) - 35)), 40, kind + " size " + size);
							Assert.Less(Math.Abs(UiPose.PitchOf(d)), 40);
							Assert.IsTrue(panel.Project(Head, d.normalized, out var back, out _) && panel.Bounds.Contains(back.x, back.y));
						}
		foreach (var regions in new[] { new List<UiRegion>(), new List<UiRegion> { Region(RegionKind.Full, 0, 0, 0, SW, SH) } }) {
			var layout = new PanelLayout();
			layout.Build(regions, SW, SH, false);
			Assert.IsTrue(layout.HasFront && !layout.Panels[0].Passive && layout.Panels[0].Px.Same(new PxRect(0, 0, SW, SH)));
		}
	}

	// FAILS IF: the question for a target covers the boss's health or the floor 3 cells ahead, at any size of the panels.
	[Test] public void TheQuestionLeavesTheViewFree() {
		const float pitch = 12.5f, distance = 0.95f, half = 0.5f / 620 * 84 / 2; // UiSystem.PromptPitch and Messages.TargetPrompt
		float reach = Mathf.Atan2(half, distance) * Mathf.Rad2Deg;
		Assert.Greater(pitch - reach, 0, "covers what stands at eye height or lower");
		foreach (float size in new[] { 0.7f, 1f, 1.5f }) {
			var layout = new PanelLayout { Size = size };
			layout.Build(FullHud(), SW, SH, true);
			var p = layout.Panels.Find(q => q.Kind == RegionKind.BossBar);
			var boss = Panel(p, 0, Head, null).PointAt(new Vector2(p.Px.X + p.Px.W / 2, p.Px.Bottom)) - Head;
			Assert.Greater(UiPose.PitchOf(boss), pitch + reach, "size " + size);
		}
	}

	// ---------------------------------------------------------------- pointers

	sealed class Bench {
		public readonly Recorder Game = new Recorder();
		public readonly PointerRouter Router = new PointerRouter();
		public readonly List<UiPanel> Panels = new List<UiPanel>();
		public readonly SurfacePointer Pointer;
		public UiHandInput Left, Right;
		public Bench() {
			Pointer = new SurfacePointer { Game = Game };
			Right = new UiHandInput { Tracked = true, RayPos = new Vector3(0.25f, 1.2f, 0.2f), RayDir = new Vector3(0, 1, 0), Tip = new Vector3(0.25f, 0.2f, 0) };
		}
		public TestPanel Window(int x = 300, int y = 100, int w = 680, int h = 600) {
			var layout = new PanelLayout();
			layout.Build(new List<UiRegion> { Region(RegionKind.Window, 1, x, y, w, h) }, SW, SH, true);
			var p = Panel(layout.Panels[0], 0, Head, Pointer);
			Panels.Add(p);
			return p;
		}
		public void Aim(UiPanel p, float x, float y) { Right.RayDir = (p.PointAt(new Vector2(x, y)) - Right.RayPos).normalized; }
		public void Frames(int n) { for (int i = 0; i < n; i++) Router.Update(Left, Right, Panels, 1f / 72); }
	}

	// FAILS IF: a click with a trembling ray is anything but one press and one release at the same pixel, within 6 px of the aim.
	[Test] public void TremblingClickIsAClick() {
		var b = new Bench();
		var p = b.Window();
		var rnd = new System.Random(5);
		for (int i = 0; i < 90; i++) {
			b.Right.Trigger = i >= 30 && i < 75;
			b.Aim(p, 500 + rnd.Next(-5, 6), 420 + rnd.Next(-5, 6));
			b.Frames(1);
		}
		Assert.AreEqual("Down 1,Up 1", b.Game.Without("Hover"));
		int down = b.Game.Log.IndexOf("Down 1"), up = b.Game.Log.IndexOf("Up 1");
		Assert.AreEqual(b.Game.At[down], b.Game.At[up]);
		Assert.Less((b.Game.At[down] - new Vector2(500, 420)).magnitude, 6f);
	}

	// FAILS IF: a drag does not arrive as moves, or its release lands outside the panel, where the game would close the window.
	[Test] public void DragLeavesThePanelButStaysInside() {
		var b = new Bench();
		var p = b.Window();
		b.Aim(p, 600, 600); b.Frames(20);
		b.Right.Trigger = true; b.Frames(1);
		for (int y = 600; y > -100; y -= 20) { b.Aim(p, 600, y); b.Frames(1); }
		b.Frames(40);
		b.Right.Trigger = false; b.Frames(1);
		Assert.Greater(b.Game.Log.FindAll(l => l == "Move 1").Count, 20);
		var last = b.Game.At[b.Game.Log.IndexOf("Up 1")];
		Assert.IsTrue(p.Bounds.Contains(last.x, last.y), last.ToString());
		Assert.Less(last.y, 110);
	}

	// FAILS IF: a trigger pulled in the world and swept over a panel presses it, or a panel behind a nearer one gets the press.
	[Test] public void PressBelongsToWhereItBegan() {
		var b = new Bench();
		var p = b.Window();
		b.Right.Trigger = true; b.Frames(3);
		b.Aim(p, 600, 400); b.Frames(10);
		b.Right.Trigger = false; b.Frames(3);
		Assert.AreEqual("", b.Game.Without("Hover"));
		var near = new TestPanel { To = new SurfacePointer { Game = new Recorder() }, Bounds = p.Bounds, Sheet = p.Sheet, Pose = p.Pose };
		near.Pose.Pos += (Head - p.Pose.Pos) * 0.3f;
		b.Panels.Insert(0, near); b.Panels.Reverse();
		b.Right.Trigger = true; b.Frames(1);
		Assert.AreSame(near, b.Router.Hands[1].Over);
		Assert.AreEqual("", b.Game.Without("Hover"));
	}

	// FAILS IF: while the game's menu at a cell is open a hover outside of it reaches the game (it would close), one inside
	// does not, or leaving it on purpose sends no hover outside of it, wherever it is.
	[Test] public void TheMenuAtACellStaysOpen() {
		foreach (var fence in new[] { new PxRect(600, 380, 200, 260), new PxRect(0, 0, 200, 260) }) {
			var game = new Recorder();
			var p = new SurfacePointer { Game = game };
			p.Hover(1, new Vector2(900, 700));
			game.Log.Clear(); game.At.Clear();
			p.Fenced = true; p.Fence = fence;
			p.Hover(1, new Vector2(fence.X - 30, fence.Bottom + 40)); p.Hover(1, new Vector2(fence.Right + 1, 300)); p.Leave(1);
			p.Hover(0, new Vector2(1000, 20)); p.Leave(0);
			Assert.IsEmpty(game.Log);
			var inside = new Vector2(fence.X + 100, fence.Y + 100);
			p.Hover(1, inside); p.Leave(1);
			Assert.AreEqual(1, game.Log.Count); Assert.AreEqual(inside, game.At[0]);
			p.LeaveFence();
			Assert.AreEqual(2, game.Log.Count);
			// the bridge moves it to the edge of the surface
			var sent = new Vector2(Mathf.Clamp(game.At[1].x, 0, SW - 1), Mathf.Clamp(game.At[1].y, 0, SH - 1));
			Assert.IsFalse(fence.Contains(sent.x, sent.y));
			p.Fenced = false; p.Hover(1, new Vector2(900, 700));
			Assert.AreEqual(3, game.Log.Count);
		}
	}

	static void MoveTip(Bench b, UiPanel p, Vector2 px, float from, float to, float speed) {
		float step = speed / 72;
		int n = Mathf.CeilToInt(Mathf.Abs(to - from) / step);
		for (int i = 0; i <= n; i++) { b.Right.Tip = p.PointAt(px, from + (to - from) * i / n); b.Frames(1); }
	}

	// FAILS IF: a finger push is not exactly one press and release at its pixel within 3 px.
	[Test] public void FingerPresses() {
		var b = new Bench();
		var p = b.Window();
		var px = new Vector2(420, 333);
		MoveTip(b, p, px, -0.15f, 0.02f, 0.4f);
		MoveTip(b, p, px, 0.02f, -0.1f, 0.4f);
		Assert.AreEqual("Down 1,Up 1", b.Game.Without("Hover"));
		Assert.Less((b.Game.At[b.Game.Log.IndexOf("Down 1")] - px).magnitude, 3f);
	}

	// FAILS IF: a trigger pulled with the tip 3 cm before or behind a panel is not exactly one press and one release within
	// 3 px of the highlighted pixel, wherever the ray points; or pushing the hand through the sheet meanwhile adds a press;
	// or a trigger that was already held on arrival presses.
	[Test] public void TriggerPressesWhatTheTipIsCloseTo() {
		TriggerNear(-0.03f, -0.03f, false, "Down 1,Up 1");
		TriggerNear(0.03f, 0.03f, false, "Down 1,Up 1");
		TriggerNear(-0.03f, 0.03f, false, "Down 1,Up 1");
		TriggerNear(-0.005f, 0.005f, false, "Down 1,Up 1"); // too short for the speed limit to hide a second press
		TriggerNear(-0.03f, -0.03f, true, "");
	}
	static void TriggerNear(float from, float to, bool heldBefore, string expected) {
		foreach (bool rayElsewhere in new[] { false, true }) {
			var b = new Bench();
			var p = b.Window();
			var px = new Vector2(420, 333);
			b.Right.Trigger = heldBefore; b.Frames(1);
			if (rayElsewhere) b.Aim(p, 700, 500); // the ray meets the same panel at another place
			if (from > 0) { b.Right.Tip = p.PointAt(px, from); b.Frames(30); }
			else MoveTip(b, p, px, -0.15f, from, 0.3f);
			b.Frames(10);
			var lit = b.Router.Hands[1].Px;
			Assert.AreSame(p, b.Router.Hands[1].Over);
			Assert.Less((lit - px).magnitude, 3f, "highlighted");
			b.Right.Trigger = true; b.Frames(1);
			if (from != to) MoveTip(b, p, px, from, to, 0.3f);
			b.Frames(10);
			b.Right.Trigger = false; b.Frames(20);
			Assert.AreEqual(expected, b.Game.Without("Hover"), "from " + from + " to " + to + ", ray elsewhere: " + rayElsewhere);
			if (expected == "") continue;
			Assert.Less((b.Game.At[b.Game.Log.IndexOf("Down 1")] - lit).magnitude, 3f);
			Assert.Less((b.Router.Hands[1].Px - lit).magnitude, 3f, "it slipped off");
		}
	}

	// FAILS IF: a sword swing, a finger from behind, or the hand that wears the panel presses it.
	[Test] public void WhatIsNoFingerPress() {
		var b = new Bench();
		var p = b.Window();
		var px = new Vector2(600, 400);
		MoveTip(b, p, px, -0.4f, 0.3f, 3f);                       // a swing
		b.Frames(2);
		MoveTip(b, p, px, 0.1f, -0.1f, 0.3f);                     // back out from behind
		Assert.AreEqual("", b.Game.Without("Hover"), "swing or behind");
		p.ExcludedHand = 1;
		MoveTip(b, p, px, -0.15f, 0.03f, 0.3f);
		MoveTip(b, p, px, 0.03f, -0.15f, 0.3f);
		Assert.AreEqual("", b.Game.Without("Hover"), "worn");
	}

	// FAILS IF: pushing the stick up does not scroll up at 20 to 30 notches a second, or a resting stick scrolls.
	[Test] public void StickScrolls() {
		var b = new Bench();
		var p = b.Window();
		b.Aim(p, 600, 400);
		b.Right.Stick = new Vector2(0, 0.15f); b.Frames(30);
		Assert.AreEqual("", b.Game.Without("Hover"));
		b.Right.Stick = new Vector2(0, 1); b.Frames(72);
		var s = b.Game.Log.FindAll(l => l.StartsWith("Scroll"));
		Assert.IsTrue(s.TrueForAll(l => l == "Scroll up"));
		Assert.That(s.Count, Is.InRange(20, 37));
	}

	// ---------------------------------------------------------------- following

	// FAILS IF: anything moves while the head stays in the dead zone, or a turn of 170 degrees across +-180 does not
	// arrive within 2 seconds, overshoots by more than 2 degrees, or takes the long way.
	/// FAILS IF the panels around the player start to follow before the player faces the one at the side (the log).
	[Test]
	public void PanelsAtTheSideCanBeFaced() {
		var f = new LazyFollow { YawDeadZone = UiSystem.HudYawDeadZone };
		f.Snap(0, Vector3.zero);
		for (int i = 0; i < 300; i++) f.Update(Mathf.Min(66, i), Vector3.zero, 1 / 72f);
		Assert.AreEqual(0, f.Yaw);
		for (int i = 0; i < 300; i++) f.Update(100, Vector3.zero, 1 / 72f);
		Assert.Less(Mathf.Abs(f.Yaw - 100), 2, "it has to come along in the end");
	}

	[Test] public void FollowIsStillThenSmooth() {
		var f = new LazyFollow();
		f.Snap(100, Head);
		var rnd = new System.Random(1);
		for (int i = 0; i < 500; i++) {
			var p = Head + new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * 0.1f;
			Assert.IsFalse(f.Update(100 + rnd.Next(-28, 29), p, 1f / 72));
		}
		Assert.AreEqual(100, f.Yaw); Assert.AreEqual(Head, f.Pos);
		float target = -90, travelled = 0; // 170 degrees to the right
		for (int i = 0; i < 144; i++) {
			float before = f.Yaw;
			f.Update(target, Head, 1f / 72);
			travelled += LazyFollow.Wrap(f.Yaw - before);
		}
		Assert.IsFalse(f.Moving);
		Assert.AreEqual(170, travelled, 2f);
	}

	// ---------------------------------------------------------------- keyboard

	static KeyboardModel Keyboard(List<string> sent, bool multiline = false, int max = 0) {
		var k = new KeyboardModel { Send = (kind, s) => sent.Add(kind + ":" + s) };
		k.Begin("", multiline, max);
		return k;
	}
	static KeyDef Key(KeyboardModel k, KeyAction a) {
		var rows = new List<List<KeyDef>>(); k.Rows(rows);
		foreach (var r in rows) foreach (var d in r) if (d.Action == a) return d;
		throw new Exception("no key " + a);
	}

	// FAILS IF: a letter, digit, ASCII symbol or common accent has no key in either case, or a row is not as wide as the others.
	[Test] public void EveryCharacterHasAKey() {
		var k = Keyboard(new List<string>());
		var have = new HashSet<string>();
		foreach (var page in new[] { KeyAction.Letters, KeyAction.Symbols, KeyAction.Accents }) {
			k.Press(new KeyDef { Action = page });
			for (int i = 0; i < 3; i++) { // shifted, caps, plain
				k.Press(new KeyDef { Action = KeyAction.Shift });
				var rows = new List<List<KeyDef>>(); k.Rows(rows);
				foreach (var r in rows) {
					float w = 0;
					foreach (var d in r) { w += d.Width; if (d.Action == KeyAction.Char) have.Add(d.Label); }
					Assert.AreEqual(11.6f, w, 0.01f, page + " row");
				}
			}
		}
		for (char c = '!'; c <= '~'; c++) Assert.IsTrue(have.Contains(c.ToString()), "no key for " + c);
		foreach (char c in "àáâãäåæçèéêëìíîïñòóôõöøœßùúûüýąćęłńśźżčšžřěůőűğşışđÀÉÜÑÇŁŞİ".Replace("İ", "")) Assert.IsTrue(have.Contains(c.ToString()), "no key for " + c);
	}

	// FAILS IF: shift lasts longer than one letter, caps does not last, text passes the limit, or a paste brings
	// control characters or line breaks into a one-line field.
	[Test] public void TypingAndPasting() {
		var sent = new List<string>();
		var k = Keyboard(sent, false, 12);
		k.Press(new KeyDef { Label = "A", Action = KeyAction.Char });
		Assert.IsFalse(k.Shift);
		k.Press(Key(k, KeyAction.Shift)); k.Press(Key(k, KeyAction.Shift));
		k.Press(new KeyDef { Label = "B", Action = KeyAction.Char });
		Assert.IsTrue(k.Caps);
		k.Press(Key(k, KeyAction.Backspace));
		k.ReadClipboard = () => "\r\nABC-DEF\r\nGHI\u0007-JKL\n";
		k.Press(Key(k, KeyAction.Paste));
		k.Press(new KeyDef { Label = "Z", Action = KeyAction.Char });
		k.Press(Key(k, KeyAction.Enter));
		Assert.AreEqual("Insert:A,Insert:B,Backspace:,Insert:ABC-DEF GHI,Enter:", string.Join(",", sent));
		Assert.AreEqual("AABC-DEF GHI", k.Text);
	}

	// FAILS IF: what the game says about the field shortly after a key, which is older than the key, undoes the key in the
	// preview, or what it says 0.4 s later is not taken over.
	[Test] public void LateEchoesDoNotUndoKeys() {
		var k = Keyboard(new List<string>());
		k.Echo("", 10);
		k.Press(new KeyDef { Label = "a", Action = KeyAction.Char });
		k.Echo("", 10.02f);
		k.Press(new KeyDef { Label = "b", Action = KeyAction.Char });
		k.Echo("a", 10.05f);
		Assert.AreEqual("ab", k.Text);
		k.Echo("AB!", 10.45f);
		Assert.AreEqual("AB!", k.Text);
	}

	// ---------------------------------------------------------------- walls, fades, wrist

	static LevelState Level(params string[] rows) {
		var l = new LevelState { Width = rows[0].Length, Height = rows.Length, Terrain = new byte[rows.Length * rows[0].Length] };
		for (int y = 0; y < rows.Length; y++) for (int x = 0; x < rows[0].Length; x++)
			l.Terrain[l.Cell(x, y)] = rows[y][x] == '#' ? Terrain.WALL : rows[y][x] == '+' ? Terrain.DOOR : rows[y][x] == '\'' ? Terrain.OPEN_DOOR : Terrain.EMPTY;
		return l;
	}

	// FAILS IF: the distance to a wall or closed door is off by more than 1 mm, an open door blocks, or a panel 1.3 m
	// ahead of a wall 1 m away is not brought to 0.93 m.
	[Test] public void WallsAreMeasured() {
		var l = Level("#######", "#..#..#", "#..'..#", "#..+..#", "#######");
		var p = new Vector3(2.5f, 0.8f, -1.5f);
		Assert.AreEqual(0.5f, WallProbe.Clear(l, p, new Vector3(1, 0, 0), 5), 1e-3f);
		Assert.AreEqual(1.5f, WallProbe.Clear(l, p, new Vector3(-1, 0, 0), 5), 1e-3f);
		Assert.AreEqual(3.5f, WallProbe.Clear(l, p + new Vector3(0, 0, -1), new Vector3(1, 0, 0), 5), 1e-3f);
		Assert.AreEqual(0.5f, WallProbe.Clear(l, p + new Vector3(0, 0, -2), new Vector3(1, 0, 0), 5), 1e-3f);
		Assert.AreEqual(0.4f, WallProbe.Clear(l, p, new Vector3(1, 0, 0), 0.4f), 1e-3f);
		var at = p + new Vector3(0.65f, 0, 0); // 1.3 m in cells of 2 m
		Assert.AreEqual(0.93f / 1.3f, WallProbe.Share(l, p, at, at, at, 2, 0.07f), 1e-3f);
	}

	// FAILS IF: the new floor shows before it is ready, stays dark for more than a second after, or stairs that did
	// not lead anywhere leave the view dark.
	[Test] public void FadesWaitForTheWorld() {
		var t = new TransitionLogic();
		t.Cut(true, false);
		for (int i = 0; i < 100; i++) { t.Update(false, 0.02f); Assert.AreEqual(1, t.Fade); }
		for (int i = 0; i < 50; i++) t.Update(true, 0.02f);
		Assert.AreEqual(0, t.Fade);
		t.Leave();
		for (int i = 0; i < 20; i++) t.Update(true, 0.02f);
		Assert.AreEqual(1, t.Fade);
		for (int i = 0; i < 200; i++) t.Update(true, 0.02f);
		Assert.AreEqual(0, t.Fade);
	}

	// FAILS IF: the first state of a run is reported as a change, or damage, healing, shield or gold are told wrongly.
	[Test] public void WristTellsChanges() {
		var said = new List<string>();
		Action<string, Color32> say = (s, c) => said.Add(s);
		var d = new PlayerDiff();
		var p = new PlayerState { Valid = true, Hp = 20, Ht = 20, Level = 1 };
		d.Update(p, say); Assert.IsEmpty(said);
		p.Hp = 13; d.Update(p, say);
		p.Hp = 15; p.Gold = 40; d.Update(p, say);
		p.Shield = 5; d.Update(p, say);
		p.Shield = 0; p.Hp = 14; d.Update(p, say);
		p.Level = 2; p.Hp = 19; d.Update(p, say);
		Assert.AreEqual("-7|+2|+40 gold|+5 shield|-1|Level 2!", string.Join("|", said));
		d.Reset(); p.Hp = 3; d.Update(p, say);
		Assert.AreEqual(6, said.Count);
	}
}
}
