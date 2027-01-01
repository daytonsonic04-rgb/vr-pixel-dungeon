// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.App {

/// Runs a script of debug commands, input and camera poses, and saves pictures. Started with -spdvr-script and
/// -spdvr-out; quest/tools/unity-shot.sh wraps it. The commands are described in quest/docs/UNITY_API.md.
sealed class ShotDriver : GameSystem {
	public override int Order => 1000;

	struct Line { public int Number; public string[] Words; public string Rest; }

	readonly List<Line> script = new List<Line>();
	readonly StringBuilder report = new StringBuilder();
	int at, width = 1280, height = 960, errors, failures;
	float waitUntil = -1, untilDeadline = -1, limit = 300;
	int ticksSeen, ticksTarget = -1;
	int settle;
	float nextKey;
	IRig rig;
	IWorldSpace world;
	RenderTexture target;
	readonly ShotHands hands = new ShotHands();
	readonly ShotStats stats = new ShotStats();
	FrameWatch watch;

	Action pose; // applied every frame, so that it follows the hero

	public override void Init() {
		Directory.CreateDirectory(Ctx.Options.Out);
		var lines = File.ReadAllLines(Ctx.Options.Script);
		for (int i = 0; i < lines.Length; i++) {
			string l = lines[i].Trim();
			if (l == "" || l[0] == '#') continue;
			var words = l.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
			script.Add(new Line { Number = i + 1, Words = words, Rest = l.Substring(words[0].Length).Trim() });
		}
		if (resumeAt > 0) { at = resumeAt; report.Append(carried); failures = failedBefore; errors = errorsBefore; resumeAt = 0; }
		Application.logMessageReceived += OnLog;
		Application.targetFrameRate = 60;
		State.Ticked.Add(() => ticksSeen++);
		State.EventRaised.Add(e => { // the host's answers to debug commands
			if (e.Name != "debug") return;
			Say((e.A != 0 ? "  " : "FAILED: ") + e.S);
			if (e.A == 0) failures++;
		});
	}

	public override void Start() { rig = Ctx.Get<IRig>(); world = Ctx.Get<IWorldSpace>(); hands.Start(Ctx, rig, world); stats.Start(Ctx); }

	public override void Dispose() { Application.logMessageReceived -= OnLog; stats.Dispose(); }

	void OnLog(string message, string stack, LogType type) {
		if (type == LogType.Log || type == LogType.Warning) return;
		errors++;
		if (errors <= 50) Say(type + ": " + message + "\n" + stack);
	}

	void Say(string s) {
		report.Append(Time.unscaledTime.ToString("0.00", CultureInfo.InvariantCulture)).Append("  ").Append(s.TrimEnd()).Append('\n');
	}

	/// The desktop player draws nothing by itself in batch mode, so while frames are measured the view is drawn here.
	void DrawMeasured() {
		if (target == null) { target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; target.Create(); }
		var cam = rig.Camera;
		var before = cam.targetTexture;
		cam.targetTexture = target; cam.Render(); cam.targetTexture = before;
	}

	/// "again": where the script goes on after the whole client was torn down and started anew.
	static int resumeAt, failedBefore, errorsBefore;
	static string carried;

	public override void LateUpdate(float dt) {
		if (resumeAt > 0) return;
		pose?.Invoke();
		if (FrameWatch.Current != null) {
			DrawMeasured();
			FrameWatch.Current.Lap("drawing");
			var ui = Ctx.Get<UI.IVrUi>();
			if (ui != null && ui.Dark) FrameWatch.Current.Dark();
		}
		try { hands.Update(dt); }
		catch (Exception e) { failures++; Say("FAILED: the hands: " + e.Message); Finish(); return; }
		try { Film(); }
		catch (Exception e) { failures++; film = null; Say("FAILED: the film: " + e.Message); }
		if (Time.unscaledTime > limit) { failures++; Say("FAILED: the script ran longer than " + limit + " s"); Finish(); return; }
		if (Ctx.Host.Status == HostStatus.Crashed) { failures++; Say("FAILED: " + Ctx.Host.Error); Finish(); return; }
		while (at < script.Count) {
			var l = script[at];
			bool done;
			try { done = Run(l); }
			catch (Exception e) { failures++; Say("FAILED line " + l.Number + ": " + e.Message); done = true; }
			if (!done) return;
			waitUntil = untilDeadline = -1;
			ticksTarget = -1;
			at++;
		}
		Finish();
	}

	bool finished;
	void Finish() {
		if (finished) return;
		finished = true;
		at = script.Count;
		Say("finished: " + failures + " failures, " + errors + " errors logged, " + ticksSeen + " ticks");
		File.WriteAllText(Path.Combine(Ctx.Options.Out, "report.txt"), report.ToString());
		int code = failures > 0 ? 3 : errors > 0 ? 2 : 0;
#if UNITY_EDITOR
		UnityEditor.EditorApplication.isPlaying = false;
#else
		Application.Quit(code);
#endif
		ExitCode = code;
	}
	public static int ExitCode;

	static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
	static int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);

	/// True when the line is done; false to be called again in the next frame.
	bool Run(Line l) {
		var w = l.Words;
		switch (w[0]) {
			case "debug":
				if (!State.Connected) return Until(false, 60, "a connection");
				string command = Cells(l.Rest);
				Say("> " + command);
				Ctx.Client.DebugCommand(command);
				return true;
			case "wait":
				if (waitUntil < 0) waitUntil = Time.unscaledTime + F(w[1]);
				return Time.unscaledTime >= waitUntil;
			case "ticks":
				if (ticksTarget < 0) ticksTarget = ticksSeen + I(w[1]);
				return ticksSeen >= ticksTarget;
			case "until": return Until(Condition(w), w.Length > 2 && float.TryParse(w[w.Length - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float t) ? t : 30, l.Rest);
			case "limit": limit = F(w[1]); return true;
			case "walk": return Walk(I(w[1]));
			case "cell": Ctx.Client.HandleCell(State.Level.Cell(Coord(w[1], true), Coord(w[2], false))); return true;
			case "go": return Go(w, l.Rest);
			case "crowd": { // number class...: that many creatures on the free floor nearest to the hero, never beside him
				int n = State.Level.Width, c = State.Hero.Cell, left = I(w[1]), k = 0;
				var free = new List<int>();
				for (int pass = 0; pass < 2; pass++) // in sight first, for only those are drawn
				for (int r = 2; r < 14 && left > 0; r++) for (int y = -r; y <= r && left > 0; y++) for (int x = -r; x <= r && left > 0; x++) {
					int cx = c % n + x, cy = c / n + y;
					if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != r || !State.Level.Inside(cx, cy)) continue;
					int cell = State.Level.Cell(cx, cy), floor = State.Level.Terrain[cell];
					bool taken = floor != 1 && floor != 2 && floor != 14 && floor != 20 && floor != 29 || State.Level.Visible(cell) != (pass == 0) || !State.Level.Known(cell);
					foreach (var x2 in State.Chars) taken |= x2.Cell == cell;
					foreach (var h in State.Heaps) taken |= h.Cell == cell;
					if (taken) continue;
					free.Add(cell);
					left--;
				}
				if (left > 0 && !Until(false, 10, "room for " + left + " more creatures")) return false; // a "reveal" may still be on its way
				foreach (int cell in free) Ctx.Client.DebugCommand("spawn " + w[2 + k++ % (w.Length - 2)] + " " + cell);
				return true;
			}
			case "pass": { // class animation [turns]: waits turn by turn until a creature does that
				foreach (var c in State.Chars) if (c.ClassName == w[1] && c.Anim.ToString() == w[2]) { turns = 0; return true; }
				if (!State.Player.Ready || Time.unscaledTime < nextTurn) return false;
				if (turns++ >= (w.Length > 3 ? I(w[3]) : 30)) { turns = 0; throw new Exception("no " + w[1] + " came to " + w[2]); }
				Ctx.Client.TapAction("wait"); nextTurn = Time.unscaledTime + 0.3f;
				return false;
			}
			case "step": Ctx.Client.Step(I(w[1]), I(w[2])); return true;
			case "action": Ctx.Client.TapAction(w[1]); return true;
			case "slot": Ctx.Client.QuickSlot(I(w[1])); return true;
			case "pickup": Ctx.Client.PickUp(); return true;
			case "text": Ctx.Client.Text(TextKind.ReplaceAll, l.Rest); return true;
			case "enter": Ctx.Client.Text(TextKind.Enter); return true;
			case "scroll": Ctx.Client.Scroll(F(w[1]), F(w[2]), F(w[3])); return true;
			case "tap": // down in one frame, up a little later, as a finger does
				if (waitUntil < 0) {
					Ctx.Client.Pointer(PointerPhase.Hover, F(w[1]), F(w[2]));
					Ctx.Client.Pointer(PointerPhase.Down, F(w[1]), F(w[2]));
					waitUntil = Time.unscaledTime + 0.08f;
				}
				if (Time.unscaledTime < waitUntil) return false;
				Ctx.Client.Pointer(PointerPhase.Up, F(w[1]), F(w[2]));
				return true;
			case "mode": world.Mode = w[1] == "diorama" ? ViewMode.Diorama : ViewMode.FirstPerson; return true;
			case "size":
				width = I(w[1]); height = I(w[2]);
				if (target != null) target.Release();
				target = null;
				return true;
			case "cam": // the systems see the new pose in their next Update, so let two frames pass
				if (settle == 0) { Pose(w); settle = 3; }
				return --settle == 0;
			case "shot": // saving takes long; the next line starts from a normal frame, or its waits would be cut short
				if (settle == 0) { Shot(w[1]); settle = 3; }
				return --settle == 0;
			case "film": // start <name> [pictures per second] | stop: <name>-00000.jpg ... and <name>.ffconcat with their times
				if (w[1] == "start") { film = w[2]; filmStep = 1 / (w.Length > 3 ? F(w[3]) : 20); filmed.Clear(); filmList.Clear(); filmList.Append("ffconcat version 1.0\n"); filmNext = 0; return true; }
				if (film == null) throw new Exception("nothing is being filmed");
				Write(film + ".ffconcat", Encoding.UTF8.GetBytes(filmList.ToString()));
				Say("film " + film + ": " + filmed.Count + " pictures");
				film = null;
				return true;
			case "stats": // draw calls and triangles of what the camera sees now, and memory taken per frame
				if (!stats.Measure(rig.Camera, width, height)) return false;
				Say("stats " + l.Rest + ": " + stats.Report());
				return true;
			case "frames": // start | stop <name>: how long the main thread works in each frame, and on what
				DrawMeasured(); // the very first picture of the player is not part of a floor
				if (w[1] == "start") { watch?.Dispose(); FrameWatch.Current = watch = new FrameWatch(); return true; }
				FrameWatch.Current = null;
				Say("frames " + Tail(w, 2) + ": " + watch.Report());
				return true;
			case "again":
				resumeAt = at + 1; carried = report + "---- started anew\n"; failedBefore = failures; errorsBefore = errors;
				FrameWatch.Current = null;
				UnityEngine.SceneManagement.SceneManager.LoadScene(0);
				return false;
			case "bare": bare = w[1] == "on"; return true; // on | off: pictures without panels, marks on the floor, hands and what they hold, to see who stands behind
			case "instancing": // on | off: whether Unity may join equal solids, to count what that saves
				foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
					if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "SPDVR/Actors/Body") r.sharedMaterial.enableInstancing = w[1] == "on";
				return true;
			case "solids": // on | off: the bodies of creatures and things, to count what they cost
				foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
					if (r.sharedMaterial != null && r.sharedMaterial.shader.name == "SPDVR/Actors/Body") r.forceRenderingOff = w[1] == "off";
				return true;
			case "lights": // on | off: the small lights. URP cannot join solids that are lit by different ones
				foreach (var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
					if (light.type != LightType.Directional) light.cullingMask = w[1] == "on" ? -1 : 0;
				return true;
			case "hands": case "hand": case "aim": case "press": case "release": case "click": case "stick": case "swing":
				if (w[0] != "aim" || w[2] != "icon") return hands.Run(w, l.Rest);
				hands.Run(AtIcon(w), l.Rest);
				return true;
			case "ui": Write(w[1] + ".png", Ctx.Ui.EncodePng() ?? throw new Exception("no UI surface yet")); return true;
			case "minimap": Write(w[1] + ".png", ((UI.UiSystem)Ctx.Get<UI.IVrUi>()).Map.Floor.Tex.EncodeToPNG()); return true; // the floor of the mini map, 16 pixels to a cell
			case "state": Write(w[1] + ".json", Encoding.UTF8.GetBytes(Dump())); return true;
			case "say": Say(l.Rest); return true;
			case "mark": marked = State.Hero.Cell; markedGold = State.Player.Gold; return true; // for "expect moved"
			case "expect": Expect(w, l.Rest); return true;
			default: throw new Exception("unknown command " + w[0]);
		}
	}

	UI.DirectionIcons Icons => ((UI.UiSystem)Ctx.Get<UI.IVrUi>()).Directions;
	UI.DirectionRing.Slot FindIcon(string name) {
		if (!Icons.Shown) return null;
		name = name.Replace('_', ' ');
		UI.DirectionRing.Slot found = null; // of several the first that can be pointed at
		foreach (var s in Icons.Ring.Slots) if ((s.Thing.Name ?? "").IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0 && (found == null || !Icons.CanBeHit(found) && Icons.CanBeHit(s))) found = s;
		return found;
	}

	/// The direction icon with that name: how its arrow is coloured, and to which side it points.
	bool Icon(string[] w, out string found) {
		var s = FindIcon(w[2]);
		if (s == null) {
			var all = new List<string>();
			if (Icons.Shown) foreach (var x in Icons.Ring.Slots) all.Add(x.Thing.Name);
			found = Icons.Shown ? "off, there are: " + string.Join(", ", all) : "the ring is not shown";
			return w[3] == "off";
		}
		float b = s.Rel, a = Mathf.Abs(b);
		string tone = s.Thing.Here ? "here" : s.Thing.Tone.ToString().ToLowerInvariant(), side = a < 45 ? "ahead" : a > 135 ? "behind" : b < 0 ? "left" : "right";
		found = s.Thing.Name + " " + tone + " " + side + " " + At(s.Thing.Cell) + ", " + s.Thing.Steps + " blocks, arrow " + Mathf.RoundToInt(s.Arrow) + ", tier " + s.Tier + ", drawn at " + Mathf.RoundToInt(s.Yaw) + (s.Out ? " in the clump" : "");
		return tone == w[3] && (w.Length < 5 || side == w[4] || float.TryParse(w[4], NumberStyles.Float, CultureInfo.InvariantCulture, out _));
	}

	/// "aim right icon name" as the direction from the hand to where that icon is now.
	string[] AtIcon(string[] w) {
		var s = FindIcon(w[3]);
		if (s == null) throw new Exception("no direction icon " + w[3]);
		if (!Icons.CanBeHit(s)) throw new Exception("the icon of " + s.Thing.Name + " is out of view");
		var hand = w[1] == "left" ? rig.Left : rig.Right;
		Vector3 at = rig.Root.TransformPoint(Icons.PointOf(s));
		Vector3 d = Quaternion.LookRotation(rig.Root.InverseTransformDirection(at - hand.AimPosition)).eulerAngles;
		return new[] { "aim", w[1], "ahead", d.y.ToString(CultureInfo.InvariantCulture), d.x.ToString(CultureInfo.InvariantCulture) };
	}

	int turns;
	float nextTurn;

	/// Fails the script when something is not so now.
	void Expect(string[] w, string what) {
		bool ok;
		string found;
		switch (w[1]) {
			case "moved": { // columns rows, since "mark"
				int width = State.Level.Width, c = State.Hero.Cell;
				int dx = c % width - marked % width, dy = c / width - marked / width;
				ok = dx == I(w[2]) && dy == I(w[3]);
				found = "moved " + dx + " " + dy;
				break;
			}
			case "char": { // class [most hp]
				CharState c = null;
				foreach (var x in State.Chars) if (x.ClassName == w[2]) c = x;
				ok = c != null && (w.Length < 4 || c.Hp <= I(w[3]));
				found = c == null ? "none" : c.ClassName + " with " + c.Hp + " hp";
				break;
			}
			case "window": { // class, or "none"
				found = "none";
				foreach (var x in State.Regions) if (x.Kind == RegionKind.Window) found = x.ClassName;
				ok = found == w[2];
				break;
			}
			case "scene": found = State.Scene.Name; ok = found == w[2]; break;
			case "body": ok = Body(w[2], out found); break; // sheet:row[:first-last column]
			case "clump": { // left|right n[+]: so many things, or at least so many, are out of view at that side
				int h = w[2] == "left" ? 0 : 1;
				ok = Icons.Shown && (w[3].EndsWith("+") ? Icons.Ring.Count[h] >= I(w[3].TrimEnd('+')) : Icons.Ring.Count[h] == I(w[3]));
				found = Icons.Ring.Count[0] + " left, " + Icons.Ring.Count[1] + " right";
				break;
			}
			case "icon": ok = Icon(w, out found); break; // part_of_its_name off|plain|unaware|sees|here [ahead|left|right|behind]
			case "region": found = State.Level == null ? "no level" : State.Level.Region.ToString(); ok = found == w[2]; break;
			case "lit": // the least percentage of the last shot that is not black
				found = lit.ToString("0.0", CultureInfo.InvariantCulture) + "%";
				ok = lit >= F(w[2]);
				break;
			case "confirm": found = State.WandAsks >= 0 ? "on" : "off"; ok = found == w[2]; break;
			case "targeting": found = State.Targeting.Active ? "on, " + State.Targeting.Prompt : "off"; ok = State.Targeting.Active == (w[2] == "on"); break;
			case "log": { // text, in one of the last lines
				string text = Tail(w, 2);
				ok = false;
				for (int i = Mathf.Max(0, State.Log.Count - 12); i < State.Log.Count; i++) ok |= State.Log[i].Text.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
				found = State.Log.Count == 0 ? "an empty log" : State.Log[State.Log.Count - 1].Text;
				break;
			}
			case "panel": { // a kind of region that is on the surface, with "no" in front: that is not
				bool want = w[2] != "no";
				string kind = want ? w[2] : w[3];
				bool there = false;
				foreach (var x in State.Regions) there |= x.Kind.ToString() == kind;
				ok = there == want; found = there ? "it is there" : "none";
				break;
			}
			case "heaps": { // class: how many heaps lie in the hero's cell +dx +dy
				int cell = State.Level.Cell(Coord(w[2], true), Coord(w[3], false)), n = 0;
				foreach (var h in State.Heaps) if (h.Cell == cell) n += h.Count;
				ok = n == I(w[4]); found = n + " things";
				break;
			}
			case "weapon": found = State.Player.Weapon.Name; ok = found.IndexOf(Tail(w, 2), StringComparison.OrdinalIgnoreCase) >= 0; break;
			case "mode": found = world.Mode.ToString(); ok = found == w[2]; break;
			case "depth": found = State.Player.Depth.ToString(); ok = found == w[2]; break;
			case "gold": found = State.Player.Gold.ToString(); ok = w[2] == "changed" ? State.Player.Gold != markedGold : State.Player.Gold == I(w[2]); break;
			case "energy": found = State.Player.Energy.ToString(); ok = State.Player.Energy >= I(w[2]); break;
			case "tile": // column row number: the terrain there
				found = State.Level.Terrain[State.Level.Cell(Coord(w[2], true), Coord(w[3], false))].ToString(); ok = found == w[4]; break;
			case "still": // the hero stands and is ready, but not at column row
				ok = State.Player.Ready && State.Hero.Cell != State.Level.Cell(Coord(w[2], true), Coord(w[3], false)); found = At(State.Hero.Cell) + (State.Player.Ready ? "" : ", busy"); break;
			case "gone": { // class: no such character
				CharState c = null;
				foreach (var x in State.Chars) if (x.ClassName == w[2] && !x.Has(CharFlags.Dying) && x.Hp > 0) c = x;
				ok = c == null; found = c == null ? "none" : c.Hp + " hp";
				break;
			}
			case "saved": // at least so many draw calls fewer than in the measurement before
				found = (stats.DrawsBefore - stats.Draws) + " of " + stats.DrawsBefore; ok = stats.Draws > 0 && stats.DrawsBefore - stats.Draws >= I(w[2]); break;
			case "draws": found = stats.Draws.ToString(); ok = stats.Draws > 0 && stats.Draws < I(w[2]); break;
			case "tris": found = stats.Triangles.ToString(); ok = stats.Triangles > 0 && stats.Triangles < I(w[2]); break;
			case "frame": // milliseconds of main-thread work in the longest frame between "frames start" and "frames stop"
				double longest = watch.Longest(out int which);
				found = longest.ToString("0.0", CultureInfo.InvariantCulture) + " ms in frame " + which + " of " + watch.Count;
				ok = watch.Count > 0 && longest <= F(w[2]);
				break;
			case "garbage": found = stats.Garbage.ToString(); ok = stats.Garbage <= I(w[2]); break;
			case "hints": { // aim name | choosing on|off | amulet on|off | attackable n; all "unknown" before the first message
				var h = State.Hints;
				found = !h.Known ? "unknown" : w[2] == "aim" ? ((Rig.Interaction.AimKind)h.Aim).ToString() : w[2] == "choosing" ? h.ChoosingItem ? "on" : "off"
					: w[2] == "amulet" ? h.AmuletHeld ? "on" : "off" : w[2] == "attackable" ? h.Attackable.Count.ToString() : "known";
				ok = found == w[w.Length - 1];
				break;
			}
			case "mark": case "aims": case "wheel": case "modal": case "own": ok = hands.Expect(w, Tail(w, 2), out found); break;
			default: throw new Exception("unknown expectation " + w[1]);
		}
		if (!ok) throw new Exception("expected " + what + ", found " + found);
		Say("ok: " + what + " (" + found + ")");
	}
	int marked, markedGold;
	static string Tail(string[] w, int from) {
		int to = w.Length;
		if (w[0] == "until" && to > from + 1 && float.TryParse(w[to - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out _)) to--; // the time limit
		return string.Join(" ", w, from, to - from);
	}
	float lit;

	/// Replaces "@column,row" (or relative, "@+1,-2") by the cell number the debug commands expect.
	string Cells(string command) {
		if (command.IndexOf('@') < 0) return command;
		var parts = command.Split(' ');
		for (int i = 0; i < parts.Length; i++) {
			if (!parts[i].StartsWith("@")) continue;
			var xy = parts[i].Substring(1).Split(',');
			parts[i] = State.Level.Cell(Coord(xy[0], true), Coord(xy[1], false)).ToString();
		}
		return string.Join(" ", parts);
	}

	/// "walk 5": clicks a cell that many steps away and watches every frame. The player's own figure may only be seen if the view goes black
	/// on the way, and then it has to be.
	int walkTo = -1, walkFrames, walkSeen, walkAhead; float walkSince, walkFade;
	bool Walk(int length) {
		var level = State.Level; var view = Ctx.Get<Rig.Interaction.InteractionController>().Rig;
		if (walkTo < 0) {
			pose = null;
			if (!State.Player.Ready || view.Fade > 0) return Until(false, 20, "a hero who can walk");
			var steps = new int[level.Length]; var open = new Queue<int>(); int from = State.Hero.Cell;
			steps[from] = 1; open.Enqueue(from);
			while (open.Count > 0 && walkTo < 0) {
				int c = open.Dequeue();
				if (steps[c] == length + 1) { walkTo = c; break; }
				for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
					int x = c % level.Width + dx, y = c / level.Width + dy, n = x + y * level.Width;
					if (x < 0 || y < 0 || x >= level.Width || y >= level.Height || steps[n] != 0 || !level.Known(n) || (level.Flags[n] & CellFlags.Passable) == 0) continue;
					steps[n] = steps[c] + 1; open.Enqueue(n);
				}
			}
			if (walkTo < 0) throw new Exception("nothing is " + length + " steps away");
			walkFrames = walkSeen = walkAhead = 0; walkFade = 0; walkSince = Time.unscaledTime;
			Ctx.Client.HandleCell(walkTo);
			return false;
		}
		Ctx.Get<Actors.IActors>().TryGetPlace(State.Hero.Id, out var place);
		walkFrames++; walkFade = Mathf.Max(walkFade, view.Fade);
		if (!place.Hidden) walkSeen++;
		var eye = world.Root.InverseTransformPoint(rig.Camera.transform.position);
		if (new Vector2(eye.x - place.Ground.x, eye.z - place.Ground.z).magnitude > 1) walkAhead++;
		if (Time.unscaledTime - walkSince < 0.5f + length * 0.25f || !State.Player.Ready) return false;
		bool there = State.Hero.Cell == walkTo; walkTo = -1;
		string what = length + " steps: " + (there ? "arrived" : "stopped on the way") + ", darkest " + walkFade.ToString("0.00", CultureInfo.InvariantCulture) + ", ahead in " + walkAhead + " and seen in " + walkSeen + " of " + walkFrames + " frames";
		Say(what);
		if (there && walkSeen > 0 != walkFade >= 1) throw new Exception("the own figure: " + what);
		return true;
	}

	/// "12", or "+2" / "-1" relative to the hero.
	int Coord(string s, bool column) {
		if (s[0] != '+' && s[0] != '-') return I(s);
		int cell = State.Hero != null ? State.Hero.Cell : State.Player.Cell;
		return (column ? cell % State.Level.Width : cell / State.Level.Width) + I(s);
	}

	bool Until(bool met, float seconds, string what) {
		if (met) return true;
		if (untilDeadline < 0) untilDeadline = Time.unscaledTime + seconds;
		if (Time.unscaledTime < untilDeadline) return false;
		throw new Exception("timed out waiting for " + what + " (scene " + State.Scene.Name + ", connected " + State.Connected + ")");
	}

	/// "go tile 28", "go char Shopkeeper", "go heap [title]": clicks the nearest such cell until the hero is beside or on it, stands
	/// still and is ready, a window has opened, or the scene has changed. "go on tile 8" does not stop beside it.
	int goCell = -1, goSeen, goLevel;
	float goStill, goEnd;
	bool Go(string[] w, string what) {
		int first = w[1] == "on" ? 2 : 1;
		if (goCell < 0) {
			goCell = Nearest(w, first);
			goEnd = Time.unscaledTime + 60; goStill = 0; goSeen = -1; goLevel = State.Level.Serial;
			Say("goes from " + At(State.Hero.Cell) + " to " + At(goCell));
		}
		bool window = Condition(new[] { "until", "window" });
		if (!State.Scene.InGame || State.Level == null || State.Hero == null || State.Level.Serial != goLevel || window) { goCell = -1; return true; }
		int n = State.Level.Width, c = State.Hero.Cell;
		int far = Mathf.Max(Mathf.Abs(c % n - goCell % n), Mathf.Abs(c / n - goCell / n));
		if (c != goSeen || !State.Player.Ready) { goSeen = c; goStill = Time.unscaledTime; }
		if (Time.unscaledTime > goEnd) { int at = goCell; goCell = -1; throw new Exception("did not get to " + what + ", stands at " + At(c) + " instead of " + At(at)); }
		if (Time.unscaledTime - goStill < 0.4f) return false;
		bool stairs = first == 2 && State.Level.Terrain[goCell] is 7 or 8 or 37; // an enemy may stop the hero just before he leaves
		if (far <= (first == 2 ? 0 : 1) && !stairs) { goCell = -1; return true; }
		goStill = Time.unscaledTime;
		Ctx.Client.HandleCell(goCell);
		return false;
	}
	string At(int cell) => cell % State.Level.Width + "," + cell / State.Level.Width;
	int Nearest(string[] w, int i) {
		int n = State.Level.Width, c = State.Hero.Cell, best = -1, least = int.MaxValue;
		void Try(int cell) {
			int x = cell % n - c % n, y = cell / n - c / n;
			if (x * x + y * y < least) { least = x * x + y * y; best = cell; }
		}
		string name = w[0] == "cam" ? w[i + 1] : Tail(w, i + 1);
		switch (w[i]) {
			case "cell": best = State.Level.Cell(Coord(w[i + 1], true), Coord(w[i + 2], false)); break;
			case "tile": for (int k = 0; k < State.Level.Length; k++) if (State.Level.Terrain[k] == I(name) && State.Level.Known(k)) Try(k); break;
			case "char": foreach (var x in State.Chars) if (x.ClassName == name && x.Hp > 0) Try(x.Cell); break;
			case "heap": foreach (var h in State.Heaps) if (h.Cell != c && h.Title.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) Try(h.Cell); break;
		}
		if (best < 0) throw new Exception("there is no " + w[i] + " " + name);
		return best;
	}

	bool Condition(string[] w) {
		switch (w[1]) {
			case "connected": return State.Connected;
			case "scene": return State.Scene.Name == w[2];
			case "ingame":
				// the story between regions waits for a key
				if (State.Scene.Name == "InterlevelScene" && Time.unscaledTime > nextKey) {
					nextKey = Time.unscaledTime + 1;
					Ctx.Client.TapAction("wait");
				}
				return State.Scene.InGame && State.Level != null && State.Hero != null;
			case "ready": return State.Player.Valid && State.Player.Ready;
			case "depth": return State.Level != null && State.Level.Depth == I(w[2]);
			case "ui": return Ctx.Ui.Valid;
			case "body": return Body(w[2], out _);
			case "icon": return Icon(w, out _);
			case "anim": foreach (var c in State.Chars) if (c.ClassName == w[2] && Array.IndexOf(w[3].Split('|'), c.Anim.ToString()) >= 0) return true; return false; // class animation[|animation]
			case "at": return State.Hero != null && State.Player.Ready && State.Hero.Cell == State.Level.Cell(Coord(w[2], true), Coord(w[3], false)); // column row: the hero stands there
			case "window": foreach (var r in State.Regions) if (r.Kind == RegionKind.Window) return true; return false;
			case "confirm": return State.WandAsks >= 0;
			case "targeting": return State.Targeting.Active;
			case "log": foreach (var x in State.Log) if (x.Text.IndexOf(Tail(w, 2), StringComparison.OrdinalIgnoreCase) >= 0) return true; return false;
			case "nowindow": foreach (var r in State.Regions) if (r.Kind == RegionKind.Window) return false; return true;
			case "settled": var t = Ctx.Get<World.ITerrain>(); var a = Ctx.Get<Actors.IActors>(); return t != null && t.Settled && a != null && a.Pending == 0;
			case "shown": var ui = Ctx.Get<UI.IVrUi>(); return State.Scene.WorldVisible && State.Level != null && (ui == null || !ui.Dark);
			default: throw new Exception("unknown condition " + w[1]);
		}
	}

	void Pose(string[] w) {
		if (w[1] == "free") { pose = null; rig.CameraOverride = false; return; }
		rig.CameraOverride = true;
		var cam = rig.Camera;
		float fov = 75;
		switch (w[1]) {
			case "char": { // class pitch [fov]: the player's own eyes, turned to the nearest such creature
				int cell = Nearest(w, 1), at = State.Hero.Cell, n = State.Level.Width;
				w = new[] { "cam", "first", (Mathf.Atan2(cell % n - at % n, at / n - cell / n) * Mathf.Rad2Deg).ToString(CultureInfo.InvariantCulture), w[3], w.Length > 4 ? w[4] : "75" };
				goto case "first";
			}
			case "first": { // yaw pitch [fov]: the player's own eyes
				float yaw = w.Length > 2 ? F(w[2]) : 0, pitch = w.Length > 3 ? F(w[3]) : 0;
				if (w.Length > 4) fov = F(w[4]);
				pose = () => {
					cam.transform.localPosition = new Vector3(0, 1.65f, 0);
					cam.transform.localRotation = Quaternion.Euler(pitch, yaw, 0);
				};
				break;
			}
			case "hero": { // columns rows height yaw pitch [fov]: cells relative to the hero's cell centre
				var d = new Vector3(F(w[2]), F(w[4]), -F(w[3]));
				var q = Quaternion.Euler(F(w[6]), F(w[5]), 0);
				if (w.Length > 7) fov = F(w[7]);
				pose = () => {
					if (State.Level == null) return;
					int cell = State.Hero != null ? State.Hero.Cell : State.Player.Cell;
					Place(cam, world.Root.TransformPoint(Coords.CellCentre(cell, State.Level.Width) + d), q);
				};
				break;
			}
			case "cell": { // column row height yaw pitch [fov]: absolute cell coordinates
				var p = new Vector3(F(w[2]) + 0.5f, F(w[4]), -(F(w[3]) + 0.5f));
				var q = Quaternion.Euler(F(w[6]), F(w[5]), 0);
				if (w.Length > 7) fov = F(w[7]);
				pose = () => Place(cam, world.Root.TransformPoint(p), q);
				break;
			}
			case "rig": { // x y z yaw pitch [fov]: metres from the rig's origin
				var p = new Vector3(F(w[2]), F(w[3]), F(w[4]));
				var q = Quaternion.Euler(F(w[6]), F(w[5]), 0);
				if (w.Length > 7) fov = F(w[7]);
				pose = () => { cam.transform.localPosition = p; cam.transform.localRotation = q; };
				break;
			}
			default: throw new Exception("unknown camera " + w[1]);
		}
		cam.fieldOfView = fov;
		pose();
	}

	static void Place(Camera cam, Vector3 p, Quaternion q) { cam.transform.position = p; cam.transform.rotation = q; }

	string film;
	float filmStep, filmNext, filmLast;
	readonly List<string> filmed = new List<string>();
	readonly StringBuilder filmList = new StringBuilder();

	void Film() {
		if (film == null || Time.unscaledTime < filmNext) return;
		float now = Time.unscaledTime;
		if (filmed.Count > 0) filmList.Append("duration ").Append((now - filmLast).ToString("0.0000", CultureInfo.InvariantCulture)).Append('\n');
		filmLast = now; filmNext = Mathf.Max(filmNext + filmStep, now + filmStep * 0.5f);
		string file = film + "-" + filmed.Count.ToString("00000") + ".jpg";
		filmed.Add(file); filmList.Append("file ").Append(Path.GetFileName(file)).Append('\n'); // the list lies beside them
		Shot(file);
	}

	bool bare;
	readonly List<Renderer> covered = new List<Renderer>();
	void Cover(Transform t) {
		if (t == null) return;
		foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; covered.Add(r); }
	}

	void Shot(string name) {
		if (target == null) {
			target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
			target.Create();
		}
		var cam = rig.Camera;
		var before = cam.targetTexture;
		cam.targetTexture = target;
		if (bare) { Cover(rig.Root); Cover(rig.Anchor(Hand.Left)); Cover(rig.Anchor(Hand.Right)); var panels = GameObject.Find("UI"); if (panels != null) Cover(panels.transform); Cover(world.Root.Find("Cell marks")); }
		cam.Render();
		foreach (var r in covered) if (r != null) r.forceRenderingOff = false;
		covered.Clear();
		cam.targetTexture = before;
		var old = RenderTexture.active;
		RenderTexture.active = target;
		var t = new Texture2D(width, height, TextureFormat.RGB24, false);
		t.ReadPixels(new Rect(0, 0, width, height), 0, 0);
		t.Apply();
		RenderTexture.active = old;
		var pixels = t.GetPixels32();
		int n = 0;
		foreach (var c in pixels) if (c.r + c.g + c.b > 24) n++;
		lit = 100f * n / pixels.Length;
		if (name.EndsWith(".jpg")) File.WriteAllBytes(InOut(name), t.EncodeToJPG(92)); else Write(name + ".png", t.EncodeToPNG());
		UnityEngine.Object.Destroy(t);
	}

	/// A name may have a folder in front: "shot 007-rat/idle-1".
	string InOut(string name) {
		string path = Path.Combine(Ctx.Options.Out, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		return path;
	}

	/// sheet:row[-last row][:first-last column]: whether such a character stands there with a 3D body of its own, and what is there instead.
	bool Body(string what, out string found) {
		var p = what.Split(':');
		string[] rows = p[1].Split('-'); int row = I(rows[0]), lastRow = I(rows[rows.Length - 1]), from = 0, to = int.MaxValue;
		if (p.Length > 2) { var c = p[2].Split('-'); from = I(c[0]); to = I(c[c.Length - 1]); }
		var actors = Ctx.Get<Actors.IActors>();
		found = "";
		foreach (var c in State.Chars) {
			var t = Ctx.Textures.Get(c.Frame.TexId);
			string key = t == null ? "?" : Actors.SpriteLooks.Key(t.Path);
			int y = c.Frame.H > 0 ? c.Frame.Y / c.Frame.H : 0, x = c.Frame.W > 0 ? c.Frame.X / c.Frame.W : 0;
			string is_ = c.ClassName + " " + key + ":" + y + ":" + x;
			if (key != p[0] || y < row || y > lastRow || x < from || x > to) { found += is_ + "; "; continue; }
			if (Actors.SpriteLooks.Char(key, c.Frame.X, c.Frame.Y, c.Frame.W, c.Frame.H).Extrude.Solid == null) { found = is_ + " without a 3D body"; return false; }
			if (actors == null || !actors.TryGetPlace(c.Id, out var place) || place.Hidden || place.Height < 0.03f) { found = is_ + ", not drawn"; return false; }
			found = is_ + " " + place.Height.ToString("0.00", CultureInfo.InvariantCulture) + " cells tall";
			return true;
		}
		if (found == "") found = "nobody";
		return false;
	}

	void Write(string file, byte[] data) {
		File.WriteAllBytes(InOut(file), data);
		Say("wrote " + file);
	}

	string Dump() {
		var b = new StringBuilder();
		var s = State;
		b.Append("{\n\"scene\": ").Append(Q(s.Scene.Name)).Append(", \"inGame\": ").Append(B(s.Scene.InGame))
			.Append(", \"worldVisible\": ").Append(B(s.Scene.WorldVisible)).Append(", \"tick\": ").Append(s.Tick);
		if (s.Level != null) {
			var l = s.Level;
			int known = 0, visible = 0;
			for (int i = 0; i < l.Length; i++) { if (l.Known(i)) known++; if (l.Visible(i)) visible++; }
			b.Append(",\n\"level\": {\"class\": ").Append(Q(l.ClassName)).Append(", \"depth\": ").Append(l.Depth).Append(", \"width\": ").Append(l.Width)
				.Append(", \"height\": ").Append(l.Height).Append(", \"region\": ").Append(Q(l.Region.ToString())).Append(", \"known\": ").Append(known)
				.Append(", \"visible\": ").Append(visible).Append(", \"tiles\": ").Append(Q(l.TilesTexture)).Append(", \"customTiles\": ").Append(s.CustomTiles.Count).Append('}');
		}
		if (s.Player.Valid)
			b.Append(",\n\"player\": {\"hp\": ").Append(s.Player.Hp).Append(", \"ht\": ").Append(s.Player.Ht).Append(", \"level\": ").Append(s.Player.Level)
				.Append(", \"gold\": ").Append(s.Player.Gold).Append(", \"cell\": ").Append(s.Player.Cell).Append(", \"ready\": ").Append(B(s.Player.Ready))
				.Append(", \"weapon\": ").Append(Q(s.Player.Weapon.Name)).Append(", \"slots\": ").Append(s.Player.QuickSlots.Count).Append('}');
		b.Append(",\n\"chars\": [");
		for (int i = 0; i < s.Chars.Count; i++) {
			var c = s.Chars[i];
			b.Append(i > 0 ? ",\n" : "\n").Append(" {\"id\": ").Append(c.Id).Append(", \"class\": ").Append(Q(c.ClassName)).Append(", \"kind\": ").Append(Q(c.Kind.ToString()))
				.Append(", \"cell\": ").Append(c.Cell).Append(", \"x\": ").Append(N(c.X)).Append(", \"y\": ").Append(N(c.Y)).Append(", \"w\": ").Append(N(c.W)).Append(", \"h\": ").Append(N(c.H))
				.Append(", \"frame\": ").Append(Q(c.Frame.ToString())).Append(", \"anim\": ").Append(Q(c.Anim.ToString())).Append(", \"hp\": ").Append(c.Hp).Append('}');
		}
		b.Append("],\n\"visuals\": [");
		for (int i = 0; i < s.Visuals.Count; i++) {
			var v = s.Visuals[i];
			b.Append(i > 0 ? ",\n" : "\n").Append(" {\"id\": ").Append(v.Id).Append(", \"class\": ").Append(Q(v.Class.ToString())).Append(", \"layer\": ").Append(Q(v.Layer.ToString()))
				.Append(", \"x\": ").Append(N(v.X)).Append(", \"y\": ").Append(N(v.Y)).Append(", \"w\": ").Append(N(v.W)).Append(", \"h\": ").Append(N(v.H))
				.Append(", \"frame\": ").Append(Q(v.Frame.ToString())).Append(v.Text != null && v.Class == VisualClass.Text ? ", \"text\": " + Q(v.Text) : "").Append('}');
		}
		b.Append("],\n\"heaps\": [");
		for (int i = 0; i < s.Heaps.Count; i++) b.Append(i > 0 ? ", " : "").Append("{\"cell\": ").Append(s.Heaps[i].Cell).Append(", \"title\": ").Append(Q(s.Heaps[i].Title)).Append('}');
		b.Append("],\n\"regions\": [");
		for (int i = 0; i < s.Regions.Count; i++) {
			var r = s.Regions[i];
			b.Append(i > 0 ? ",\n" : "\n").Append(" {\"kind\": ").Append(Q(r.Kind.ToString())).Append(", \"class\": ").Append(Q(r.ClassName)).Append(", \"x\": ").Append(r.X).Append(", \"y\": ").Append(r.Y)
				.Append(", \"w\": ").Append(r.W).Append(", \"h\": ").Append(r.H).Append('}');
		}
		b.Append("],\n\"log\": [");
		for (int i = 0; i < s.Log.Count; i++) b.Append(i > 0 ? ", " : "").Append(Q(s.Log[i].Text));
		return b.Append("]\n}\n").ToString();
	}

	static string B(bool v) => v ? "true" : "false";
	static string N(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "null" : v.ToString("0.##", CultureInfo.InvariantCulture);
	static string Q(string s) {
		var b = new StringBuilder("\"");
		foreach (char c in s ?? "")
			if (c == '"' || c == '\\') b.Append('\\').Append(c);
			else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
			else b.Append(c);
		return b.Append('"').ToString();
	}
}
}
