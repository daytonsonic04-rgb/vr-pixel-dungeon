// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.Fx {

/// Options of the effects. Get the shared object with GameContext.Get<FxSettings>(); changes apply at once.
[Serializable]
public sealed class FxSettings {
	public float Flashes = 1;          // 0 off .. 1
	public bool Shake = true;          // the few millimetres; dust falls in any case
	public bool EdgeWarnings = true;   // arrows for struck cells out of view, danger glow
	public bool EnemyArrows = true;    // with them, arrows for enemies out of view; off while the direction icons show those
	public bool Compass = true;        // the needle on the floor, in place of the one on the status pane
	public bool Dust = true;
	public bool Lights = true;
	/// Off when another area draws them.
	public bool HealthBars = true, Heaps;
}

/// The part of the Fx area that others may ask for.
public interface IFxStats {
	int Instances { get; }
	int DrawCalls { get; }
	int ActiveLights { get; }
}

/// Draws the game's visuals, light and air. The work is in the plain classes beside this one.
public sealed class FxSystem : GameSystem, IFxStats {
	public override int Order => 300;
	public override bool WaitsForFloor => true;

	public readonly FxSettings Settings = new FxSettings();
	FxBatcher batch;
	FxQuadMesh polygons, bright;
	FxText text;
	FxPainter painter;
	FxLights lights;
	FxScreen screen;
	readonly ShakeModel shake = new ShakeModel();
	IRig rig;
	IWorldSpace world;
	InteractionSettings controls;
	FxView view;
	MoodLook mood;
	bool moodSet;
	float time;
	Vector3 homePos, shakenPos;
	bool shaken;
	readonly EdgeArrows arrows = new EdgeArrows();
	readonly FocusModel focus = new FocusModel();
	IFxHints hints;
	int wayCell = -1, wayHero = -1; // where the compass points
	bool wayOld = true, wayUp;
	float arrival;                  // seconds since the level came up

	public int Instances => batch.InstanceCount;
	public int DrawCalls => batch.DrawCalls + (polygons.Quads > 0 ? 1 : 0) + (bright.Quads > 0 ? 1 : 0) + (text.Count > 0 ? 1 : 0);
	public int ActiveLights { get; private set; }

	public override void Init() {
		batch = new FxBatcher();
		polygons = new FxQuadMesh("fx polygons", false, false, 3010);
		bright = new FxQuadMesh("fx bright polygons", true, false, 3011);
		text = new FxText();
		lights = new FxLights(Ctx.Scene);
		screen = new FxScreen();
		painter = new FxPainter(Ctx.Textures, batch, polygons, bright, text, lights.Chooser);
		Ctx.Provide(Settings);
		Ctx.Provide<IFxStats>(this);
		Ctx.Provide<IHeroLook>(screen.Feel);
		if (Ctx.Get<IFxHints>() == null) Ctx.Provide<IFxHints>(new InferredFxHints(State));
		State.Ticked.Add(OnTick);
		State.VisualRemoved.Add(painter.Forget);
		State.CharAdded.Add(OnCharAdded);
		State.EventRaised.Add(OnEvent);
		State.LevelChanged.Add(OnLevel);
		State.CellsChanged.Add(OnCells);
		State.CustomTilesChanged.Add(OnTiles);
		State.Reset.Add(OnReset);
	}

	public override void Start() {
		rig = Ctx.Get<IRig>();
		world = Ctx.Get<IWorldSpace>();
		controls = Ctx.Get<InteractionSettings>();
		hints = Ctx.Get<IFxHints>();
		var terrain = Ctx.Get<World.ITerrain>();
		if (terrain != null) FxPlacer.Stand = terrain.StandHeight;
		var actors = Ctx.Get<Actors.IActors>();
		if (actors != null) FxPlacer.Tall = c => actors.TryGetPlace(c.Id, out var place) ? place.Height : -1;
	}

	void OnReset() { painter.Reset(); moodSet = false; focus.Clear(); wayOld = true; }
	void OnLevel(LevelState l) { painter.Reset(); focus.Clear(); wayOld = true; arrival = 0; }
	void OnCells(System.Collections.Generic.List<int> cells) { wayOld = true; }
	void OnTiles() { wayOld = true; }
	void OnTick() { if (State.Scene.WorldVisible) painter.Tick(State, State.TickDelta, view); }

	void OnEvent(GameEvent e) {
		switch (e.Name) {
			case "flash": screen.Flash.Flash((uint)e.A, hints != null && hints.FlashAddsLight(e)); break;
			case "shake": shake.Shake(e.A / 1000f, e.B / 1000f); break;
			case "heroHurt": screen.Hurt(e.A / (float)Mathf.Max(State.Player.Ht, 1)); break;
			default: if (hints != null && hints.Focus(e, out int who, out int where)) focus.Set(who, where); break;
		}
	}

	void OnCharAdded(CharState c) {
		// Directed allies (hawk, shadow clone, ghost, light ally) are what the 2D camera turns to. As long as the game does
		// not say so, one that turns up in the middle of a level is taken for it.
		if (c.Kind == CharKind.Ally && arrival > 1 && hints != null && !hints.SendsFocus) focus.Set(c.Id, -1);
		if (c.Kind != CharKind.Enemy || State.Level == null || !State.Level.Valid(c.Cell) || !State.Level.Visible(c.Cell)) return;
		var at = FxPlacer.Middle(c);
		if (Settings.EdgeWarnings && view.FirstPerson && !EdgeArrows.InView(view, at)) screen.Threat(at);
	}

	/// The world as it was before the last shake, unless somebody has placed it since.
	void Unshake() {
		if (shaken && world.Root.position == shakenPos) world.Root.position = homePos;
		shaken = false;
	}

	public override void Update(float dt) {
		if (world != null) Unshake();
	}

	public override void LateUpdate(float dt) {
		if (rig == null || world == null || rig.Camera == null) return;
		time += dt;
		var root = world.Root;
		var cam = rig.Camera.transform;
		bool shown = State.Scene.WorldVisible && State.Level != null;
		float cell = world.CellSize;

		view.FirstPerson = world.Mode == ViewMode.FirstPerson;
		view.Head = root.InverseTransformPoint(cam.position);
		view.Forward = Quaternion.Inverse(root.rotation) * cam.forward;
		var hand = controls != null && controls.LeftHanded ? rig.Left : rig.Right;
		view.HasHand = hand != null && hand.Tracked && rig.IsXR;
		if (view.HasHand) view.Hand = root.InverseTransformPoint(hand.Position);
		view.CellMetres = cell;
		view.Time = time;

		shake.Update(dt, time);
		if (Settings.Shake && shake.Level > 0 && shown) {
			homePos = root.position;
			root.position = shakenPos = homePos + shake.Offset;
			shakenPos = root.position;
			shaken = true;
		}

		Shader.SetGlobalVector(IdNear, view.FirstPerson ? new Vector4(0.25f, 0.7f, 0, 0) : new Vector4(0.03f, 0.08f, 0, 0));
		Shader.SetGlobalFloat(IdTime, time % 3600);
		batch.Begin(root.position, root.rotation, cell);
		polygons.Clear(); bright.Clear(); text.Clear();
		lights.Chooser.Begin();
		screen.FirstPerson = view.FirstPerson && shown;
		screen.DangerOnHero = false;
		if (shown) {
			UpdateMood(dt);
			painter.DrawHealthBars = Settings.HealthBars; painter.DrawHeaps = Settings.Heaps;
			painter.Emit(State, view);
			if (Settings.Dust) FxMotes.Emit(batch, State.Level, view, mood);
			FxRubble.Emit(batch, State.Level, view, shake.Level);
			arrival += dt;
			screen.DangerOnHero = Settings.EdgeWarnings && painter.HeroTargeted;
			Guides(dt);
			if (Settings.Compass) Needle();
			batch.Draw(0);
			var m = root.localToWorldMatrix;
			polygons.Draw(m, 0); bright.Draw(m, 0); text.Draw(m, 0);
		}
		Light(root, cell, dt, shown && Settings.Lights);
		screen.Update(dt, State.Hero != null && shown ? HeroFeel.Effects(State.Hero.States, State.Player.Buffs) : 0);
		screen.FlashStrength = Mathf.Clamp01(Settings.Flashes);
		screen.Draw(cam.position, cam.rotation, view, 0);
	}

	static readonly int IdNear = Shader.PropertyToID("_FxNear"), IdTime = Shader.PropertyToID("_FxTime");

	void UpdateMood(float dt) {
		var l = State.Level;
		var want = FxMood.For(l.Region, l.Feeling, l.ViewDistance);
		mood = moodSet ? FxMood.Lerp(mood, want, 1 - Mathf.Exp(-dt * 2)) : want;
		moodSet = true;
		FxMood.Apply(mood, view.FirstPerson, world.CellSize);
	}

	void Light(Transform root, float cell, float dt, bool on) {
		var hero = State.Hero;
		Vector3 at = view.Head;
		if (hero != null && !view.FirstPerson) at = FxPlacer.Middle(hero) + new Vector3(0, 1.1f, 0);
		else if (view.FirstPerson) at += FxMath.RightAt(view.Head + view.Forward, view.Head) * -0.12f + new Vector3(0, 0.05f, 0);
		float radius = view.FirstPerson ? mood.HeroRadius : mood.HeroRadius * 1.6f;
		lights.Apply(root, cell, view, time, dt, on, at, mood.Hero, hero == null ? 0 : mood.HeroPower, radius);
		ActiveLights = on ? 1 : 0;
		if (on) foreach (var s in lights.Chooser.Lights) if (s.Power > 0.01f) ActiveLights++;
	}

	/// Also that of the direction icons.
	public static readonly Color32 EnemyArrow = new Color32(255, 150, 40, 200);
	static readonly Color32 DangerArrow = new Color32(255, 30, 20, 235), FocusArrow = new Color32(150, 220, 255, 220),
		DownNeedle = new Color32(255, 214, 90, 210), UpNeedle = new Color32(170, 225, 255, 210);

	/// Arrows at the sides of the view for enemies and struck cells one cannot see, and a pointer over what the game turns
	/// its camera to. The 2D game shows the whole room at once; this gives the same knowledge and no more.
	void Guides(float dt) {
		arrows.Begin();
		bool pointing = focus.Update(State, dt, out var target, out float strength);
		if (view.FirstPerson) {
			if (Settings.EdgeWarnings) {
				var list = State.Chars;
				for (int i = 0; i < list.Count && Settings.EnemyArrows; i++) {
					var c = list[i];
					if (c.Kind != CharKind.Enemy || c.Has(CharFlags.Dying) || c.Has(CharFlags.Invisible) || !State.Level.Valid(c.Cell) || !State.Level.Visible(c.Cell)) continue;
					var at = FxPlacer.Middle(c);
					arrows.Add(view, at, GuideKind.Enemy, Mathf.Clamp01(1.15f - Flat(at) / 9) * (c.Has(CharFlags.Sleeping) ? 0.4f : 1));
				}
				// struck cells beside or behind the player: he may be about to step back into them
				for (int i = 0; i < painter.Targets.Count; i++) {
					var at = Coords.CellCentre(painter.Targets[i], State.Level.Width);
					arrows.Add(view, at, GuideKind.Danger, Mathf.Clamp01(1.4f - Flat(at) / 5));
				}
			}
			if (pointing) arrows.Add(view, target, GuideKind.Focus, strength);
		}
		arrows.End(dt);
		if (pointing) {
			target.y += 0.05f * Mathf.Sin(time * 6);
			float s = view.FirstPerson ? 0.09f : 0.2f;
			Arrow(target, new Vector3(0, -1, 0), FxMath.RightAt(target, view.Head), s, Faded(FocusArrow, strength));
		}
		if (!view.FirstPerson) return;
		var q = Quaternion.Inverse(world.Root.rotation) * rig.Camera.transform.rotation;
		Vector3 right = q * new Vector3(1, 0, 0), up = q * new Vector3(0, 1, 0), fwd = q * new Vector3(0, 0, 1);
		for (int k = 0; k < 2; k++) {
			var side = arrows.Sides[k];
			if (side.Alpha < 0.02f) continue;
			bool danger = side.Kind == GuideKind.Danger;
			// 26 degrees to the side: inside the lenses of a Quest 3, outside the middle of attention
			// and, when the player looks down, above the clumps of the direction icons, which stay at their height
			float pitch = -7.7f;
			if (!Settings.EnemyArrows) pitch = Mathf.Clamp(-21 - Mathf.Asin(Mathf.Clamp(fwd.y, -1, 1)) * Mathf.Rad2Deg, pitch, 32);
			Vector3 out1 = right * (k == 1 ? 1 : -1), at = view.Head + (fwd * 0.89f + out1 * 0.45f + up * (0.89f * Mathf.Tan(pitch * Mathf.Deg2Rad))) * 0.5f;
			float size = (danger ? 0.022f : 0.016f) * (1 + 0.12f * Mathf.Sin(time * (danger ? 11 : 6)));
			// for what is right behind, the arrow turns down
			Vector3 dir = (out1 - up * (1.2f * side.Behind)).normalized, across = (up + out1 * (1.2f * side.Behind)).normalized;
			var color = Faded(danger ? DangerArrow : side.Kind == GuideKind.Focus ? FocusArrow : EnemyArrow, side.Alpha);
			Arrow(at, dir, across, size, color);
			if (danger) Arrow(at - dir * (size * 1.1f), dir, across, size, color); // two for danger: not told by colour alone
		}
	}

	float Flat(Vector3 at) { float x = at.x - view.Head.x, z = at.z - view.Head.z; return Mathf.Sqrt(x * x + z * z); }
	static Color32 Faded(Color32 c, float k) { c.a = (byte)(c.a * Mathf.Clamp01(k)); return c; }

	/// A flat arrow head round 'at'. dir and across: unit length, at right angles.
	void Arrow(Vector3 at, Vector3 dir, Vector3 across, float s, Color32 c) {
		polygons.Add(new FxQuadMesh.Vertex { P = at + dir * s, C = c }, new FxQuadMesh.Vertex { P = at + across * s - dir * (0.5f * s), C = c },
			new FxQuadMesh.Vertex { P = at - dir * (0.1f * s), C = c }, new FxQuadMesh.Vertex { P = at - across * s - dir * (0.5f * s), C = c });
	}

	/// The compass: a needle on the floor at the player's feet, or at the hero's on the table.
	void Needle() {
		var hero = State.Hero;
		if (hero == null || hints == null) return;
		bool up = hints.AmuletHeld;
		if (wayOld || up != wayUp || hero.Cell != wayHero) {
			wayOld = false; wayUp = up; wayHero = hero.Cell;
			wayCell = WayFinder.Find(State.Level, State.CustomTiles, up, hero.Cell);
		}
		if (wayCell < 0) return;
		Vector3 from = view.FirstPerson ? view.Head : FxPlacer.Middle(hero), to = Coords.CellCentre(wayCell, State.Level.Width) - from;
		float d = Mathf.Sqrt(to.x * to.x + to.z * to.z);
		if (d < 1) return; // standing before it
		var dir = new Vector3(to.x / d, 0, to.z / d);
		from.y = 0.045f;
		float s = view.FirstPerson ? 0.07f : 0.16f;
		Arrow(from + dir * (view.FirstPerson ? 0.4f : 0.6f), dir, new Vector3(-dir.z, 0, dir.x), s, up ? UpNeedle : DownNeedle);
	}

	public override void Dispose() {
		FxPlacer.Stand = null; FxPlacer.Tall = null;
		State.Ticked.Remove(OnTick);
		State.VisualRemoved.Remove(painter.Forget);
		State.CharAdded.Remove(OnCharAdded);
		State.EventRaised.Remove(OnEvent);
		State.LevelChanged.Remove(OnLevel);
		State.CellsChanged.Remove(OnCells);
		State.CustomTilesChanged.Remove(OnTiles);
		State.Reset.Remove(OnReset);
		if (world != null && world.Root != null) Unshake();
		batch.Dispose(); polygons.Dispose(); bright.Dispose(); text.Dispose(); lights.Dispose(); screen.Dispose();
	}
}
}
