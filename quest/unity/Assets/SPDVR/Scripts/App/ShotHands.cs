// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Globalization;
using SPDVR.Net;
using SPDVR.Rig;
using SPDVR.Rig.Interaction;
using SPDVR.UI;
using UnityEngine;

namespace SPDVR.App {

/// The part of the shot scripts that plays with two hands, as somebody with a headset does: every command goes through
/// the same controls, panels and gestures. See "Shot scripts" in quest/docs/UNITY_API.md.
sealed class ShotHands {
	GameContext ctx;
	IRig rig;
	IWorldSpace world;
	ScriptedHands script;
	readonly Func<Vector3>[] aims = new Func<Vector3>[2]; // a point in Unity space the hand keeps pointing at
	float until = -1, swingAt = -1;
	int swingHand;
	float swingYaw;

	const float SwingTime = 0.26f;

	public void Start(GameContext c, IRig r, IWorldSpace w) { ctx = c; rig = r; world = w; }

	static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
	static int HandOf(string s) => s == "left" ? 0 : s == "right" ? 1 : throw new Exception("left or right, not " + s);

	/// Every frame, after everything moved.
	public void Update(float dt) {
		if (script == null) return;
		for (int i = 0; i < 2; i++) {
			if (aims[i] == null || swingAt >= 0 && swingHand == i) continue;
			Vector3 d = rig.Root.InverseTransformPoint(aims[i]()) - script.Hands[i].Position;
			if (d.sqrMagnitude > 1e-6f) script.Hands[i].Rotation = Quaternion.LookRotation(d);
		}
		if (swingAt < 0) return;
		float t = Mathf.Clamp01((Time.unscaledTime - swingAt) / SwingTime), k = t * t * t * (10 + t * (6 * t - 15));
		var turn = Quaternion.Euler(0, swingYaw, 0);
		Vector3 head = rig.Camera.transform.localPosition;
		ref var h = ref script.Hands[swingHand];
		h.Position = head + turn * Vector3.Lerp(new Vector3(0.18f, 0.05f, 0.1f), new Vector3(-0.05f, -0.42f, 0.62f), k);
		h.Rotation = turn * Quaternion.Euler(Mathf.Lerp(-70, 35, k), 0, 0);
	}

	public bool Run(string[] w, string rest) {
		if (w[0] == "hands") {
			script = ((PlayerRig)rig).UseScript();
			return true;
		}
		if (script == null) throw new Exception("\"hands on\" comes first");
		int i = HandOf(w[1]);
		switch (w[0]) {
			case "hand": // x y z [yaw pitch]: metres in the play space
				script.Hands[i].Position = new Vector3(F(w[2]), F(w[3]), F(w[4]));
				if (w.Length > 6) { aims[i] = null; script.Hands[i].Rotation = Quaternion.Euler(F(w[6]), F(w[5]), 0); }
				return true;
			case "aim": aims[i] = Aim(w); return true;
			case "press": Button(i, w[2], true); return true;
			case "release": Button(i, w[2], false); return true;
			case "click":
				if (until < 0) { Button(i, w[2], true); until = Time.unscaledTime + 0.12f; }
				if (Time.unscaledTime < until) return false;
				Button(i, w[2], false);
				until = -1;
				return true;
			case "stick": script.Hands[i].Stick = new Vector2(F(w[2]), F(w[3])); return true;
			case "swing": { // char <Class> | cell <c> <r>: a blow in that direction, and the arm goes back
				if (swingAt < 0) {
					Vector3 d = rig.Root.InverseTransformPoint(Aim(w)()) - rig.Camera.transform.localPosition;
					swingYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
					swingHand = i; swingAt = Time.unscaledTime;
				}
				if (Time.unscaledTime - swingAt < SwingTime + 0.15f) return false;
				swingAt = -1;
				script.Hands[i].Position = i == 0 ? new Vector3(-0.2f, 1.0f, 0.25f) : new Vector3(0.22f, 1.15f, 0.35f);
				return true;
			}
			default: throw new Exception("unknown command " + w[0]);
		}
	}

	void Button(int i, string name, bool on) {
		ref var h = ref script.Hands[i];
		switch (name) {
			case "trigger": h.Trigger = on; break;
			case "grip": h.Grip = on; break;
			case "primary": h.Primary = on; break;
			case "secondary": h.Secondary = on; break;
			case "stick": h.StickClick = on; break;
			case "menu": h.Menu = on; break;
			default: throw new Exception("no button " + name);
		}
	}

	int Coord(string s, bool column) {
		if (s[0] != '+' && s[0] != '-') return int.Parse(s, CultureInfo.InvariantCulture);
		int c = ctx.State.Hero.Cell, n = ctx.State.Level.Width;
		return (column ? c % n : c / n) + int.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
	}

	Vector3 lost; // where it was last, while there is no level
	Func<Vector3> Aim(string[] w) {
		switch (w[2]) {
			case "cell": { // column row [height in cells]
				int c = ctx.State.Level.Cell(Coord(w[3], true), Coord(w[4], false));
				float h = w.Length > 5 ? F(w[5]) : 0;
				return () => ctx.State.Level == null ? lost : lost = world.Root.TransformPoint(Coords.CellCentre(c, ctx.State.Level.Width, h));
			}
			case "self": return () => ctx.State.Level == null || ctx.State.Hero == null ? lost : lost = world.Root.TransformPoint(Coords.CellCentre(ctx.State.Hero.Cell, ctx.State.Level.Width, 0));
			case "char": {
				CharState who = null;
				foreach (var c in ctx.State.Chars) if (c.ClassName == w[3] && !c.Has(CharFlags.Dying) && (who == null || Far(c) < Far(who))) who = c;
				if (who == null) throw new Exception("no " + w[3]);
				int id = who.Id;
				var actors = ctx.Get<Actors.IActors>();
				Vector3 last = Vector3.zero;
				return () => actors.TryGetPlace(id, out var p) ? last = world.Root.TransformPoint(p.Ground + new Vector3(0, p.Lift + p.Height * 0.5f, 0)) : last;
			}
			case "heap": { // [part of the title]: the nearest such thing on the floor, at a cell other than the hero's
				string title = string.Join(" ", w, 3, w.Length - 3);
				int cell = -1, n = ctx.State.Level.Width, hero = ctx.State.Hero.Cell;
				int Away(int c) => Mathf.Max(Mathf.Abs(c % n - hero % n), Mathf.Abs(c / n - hero / n));
				foreach (var h in ctx.State.Heaps)
					if (h.Cell != hero && h.Title.IndexOf(title, StringComparison.OrdinalIgnoreCase) >= 0 && (cell < 0 || Away(h.Cell) < Away(cell))) cell = h.Cell;
				if (cell < 0) throw new Exception("nothing called " + title + " lies here");
				return () => ctx.State.Level == null ? lost : lost = world.Root.TransformPoint(Coords.CellCentre(cell, ctx.State.Level.Width, 0.15f));
			}
			case "ui": { // a pixel of the game's surface, on the panel that shows it
				var px = new Vector2(F(w[3]), F(w[4]));
				var last = Vector3.zero;
				if (Panel(px) == null) throw new Exception("no panel shows " + px);
				return () => { var p = Panel(px); return p == null ? last : last = rig.Root.TransformPoint(p.PointAt(px)); };
			}
			case "button": { // the text on a button of the VR client's own panels
				string text = string.Join(" ", w, 3, w.Length - 3);
				foreach (var p in Own()) {
					if (!p.Shown) continue;
					for (int i = 0; i < p.Count; i++)
						if (p.IsButton(i) && p.TextOf(i) == text) {
							var r = p.RectOf(i);
							var at = new Vector2(r.X + r.W * 0.5f, r.Y + r.H * 0.5f);
							return () => rig.Root.TransformPoint(p.PointAt(at));
						}
				}
				throw new Exception("no button \"" + text + "\"");
			}
			case "wheel": { // number: a field of the open wheel, the quickslots first and then the outer ring
				int slot = int.Parse(w[3], CultureInfo.InvariantCulture);
				var c = ctx.Get<InteractionController>();
				if (!c.Wheel.Open) throw new Exception("the wheel is closed");
				Vector3 at = c.Wheel.Centre + c.Wheel.Rotation * (Vector3)(slot < 6 ? QuickWheel.Place(slot, 6, 0.09f) : QuickWheel.Place(slot - 6, QuickWheel.Outer.Length, 0.185f));
				return () => rig.Root.TransformPoint(at);
			}
			case "ahead": { // yaw pitch in the play space
				var d = Quaternion.Euler(F(w[4]), F(w[3]), 0) * Vector3.forward;
				int i = HandOf(w[1]);
				return () => rig.Root.TransformPoint(script.Hands[i].Position + d * 5);
			}
			default: throw new Exception("cannot aim at " + w[2]);
		}
	}

	int Far(CharState c) {
		int n = ctx.State.Level.Width, h = ctx.State.Hero.Cell;
		return Mathf.Max(Mathf.Abs(c.Cell % n - h % n), Mathf.Abs(c.Cell / n - h / n));
	}

	UiSystem Ui => (UiSystem)ctx.Get<IVrUi>();
	IEnumerable<WidgetPanel> Own() {
		var u = Ui;
		yield return u.ConnectionBoard; yield return u.SettingsBoard; yield return u.ControlsBoard; yield return u.Keyboard; yield return u.Prompt; yield return u.Bar;
	}
	SurfacePanel Panel(Vector2 px) {
		SurfacePanel best = null;
		foreach (var p in Ui.SurfacePanels)
			if (p.Used && p.Shown && p.Bounds.Contains(px.x, px.y) && (best == null || p.Place.Order > best.Place.Order)) best = p;
		return best;
	}

	public bool Expect(string[] w, string what, out string found) {
		var c = ctx.Get<InteractionController>();
		switch (w[1]) {
			case "mark": found = c.View.Mark.ToString(); return found == what;       // what the ray means now
			case "aims": found = c.View.Aiming ? c.View.AimArc ? "arc" : "beam" : "nothing"; return found == what;
			case "wheel": found = c.Wheel.Open ? "open" : "closed"; return found == what;
			case "modal": found = Ui.Modal ? "on" : "off"; return found == what;
			case "own": { // the title of one of our panels, or "none"
				var names = new List<string>();
				foreach (var p in Own()) if (p.Shown && !(p is SystemBar)) names.Add(p.GetType().Name);
				found = names.Count == 0 ? "none" : string.Join(" ", names);
				return found == what;
			}
		}
		found = "";
		return false;
	}
}
}
