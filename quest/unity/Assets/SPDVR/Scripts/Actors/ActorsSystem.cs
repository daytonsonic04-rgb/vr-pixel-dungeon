// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using SPDVR.Rig.Interaction;
using UnityEngine;

namespace SPDVR.Actors {

/// Where a character is drawn, in the space of the world root (1 = 1 cell).
public struct ActorPlace {
	/// The point of the floor below it.
	public Vector3 Ground;
	/// Height of its feet above the floor and of its body.
	public float Lift, Height;
	/// Not drawn: the player's own body in first person.
	public bool Hidden;
}

/// What other areas may ask for. Get it with GameContext.Get<IActors>().
public interface IActors {
	bool TryGetPlace(int charId, out ActorPlace place);
	/// Solids in the scene, triangles in them, and solids that wait to be built.
	int Solids { get; }
	int Triangles { get; }
	int Pending { get; }
	/// The draw calls for the solids when equal ones are joined and none is out of view.
	int DrawCalls { get; }
}

/// Everything the Actors area draws, driven by plain game state. ActorsSystem feeds it; tests can do so too.
public sealed class ActorScene {
	public readonly ActorAssets Assets = new ActorAssets();
	public readonly SquareYaws Squares = new SquareYaws();
	/// How far away a price can be read, in cells, in first person.
	public const float PriceDistance = 6;
	/// From here on, in cells, a health bar has its full size in first person.
	public const float BarFull = 2.8f;

	readonly GameTextures textures;
	readonly QuadBatch shadows, marks;
	readonly Material shadowMaterial, markMaterial;
	// not in CharState.View, so that a placeholder that uses that field can run beside this one
	readonly Dictionary<CharState, CharView> chars = new Dictionary<CharState, CharView>();
	readonly List<HeapView> heaps = new List<HeapView>();
	readonly List<PlantView> plants = new List<PlantView>();
	int stamp, counted;
	bool told;    // the game has told the height of a jump, so it always does
	bool settled; // the plants of the level were there before; later ones grow

	public ActorScene(GameTextures textures, Transform root) {
		this.textures = textures;
		Assets.Parent = root;
		shadows = new QuadBatch("Contact shadows", root, shadowMaterial = Materials.Create("SPDVR/Actors/Shadows"));
		marks = new QuadBatch("Health bars and prices", root, markMaterial = Materials.Create("SPDVR/Actors/Marks"));
	}

	public int Solids { get; private set; }
	public int Triangles { get; private set; }
	public int DrawCalls { get; private set; }

	// ---------------------------------------------------------------- changes

	public void Remove(CharState c) {
		if (!chars.TryGetValue(c, out var v)) return;
		chars.Remove(c);
		Assets.Give(v.Body);
	}

	public void NewLevel() { Squares.Clear(); settled = false; }

	public CharView View(CharState c) => c != null && chars.TryGetValue(c, out var v) ? v : null;

	public void Clear() {
		foreach (var v in chars.Values) Assets.Give(v.Body);
		foreach (var h in heaps) Assets.Give(h.Body);
		foreach (var p in plants) Assets.Give(p.Body);
		chars.Clear(); heaps.Clear(); plants.Clear();
		Assets.ForgetSheets();
		told = false;
		NewLevel();
	}

	public void SetHeaps(List<HeapState> list) {
		stamp++;
		for (int i = 0; i < list.Count; i++) {
			var h = list[i];
			HeapView v = null;
			for (int k = 0; k < heaps.Count && v == null; k++) if (heaps[k].Cell == h.Cell) v = heaps[k];
			if (v == null) heaps.Add(v = new HeapView(Assets.Take("Heap")));
			v.Set(h);
			v.Seen = stamp;
		}
		for (int k = heaps.Count - 1; k >= 0; k--) if (heaps[k].Seen != stamp) { Assets.Give(heaps[k].Body); heaps.RemoveAt(k); }
	}

	public void SetPlants(List<PlantState> list) {
		stamp++;
		for (int i = 0; i < list.Count; i++) {
			var p = list[i];
			PlantView v = null;
			for (int k = 0; k < plants.Count && v == null; k++) if (plants[k].Is(p)) v = plants[k];
			if (v == null) { plants.Add(v = new PlantView(Assets.Take("Plant"))); v.Set(p, settled); }
			v.Seen = stamp;
		}
		for (int k = plants.Count - 1; k >= 0; k--) if (plants[k].Seen != stamp) { Assets.Give(plants[k].Body); plants.RemoveAt(k); }
	}

	/// After every game tick.
	public void Tick(GameState state) {
		for (int i = 0; i < state.Chars.Count && !told; i++) told = state.Chars[i].Lift > 0;
		for (int i = 0; i < state.Chars.Count; i++) {
			var c = state.Chars[i];
			if (!chars.TryGetValue(c, out var v)) chars.Add(c, v = new CharView(Assets.Take("Char")));
			v.Tick(c, Assets.Sheet(textures.Get(c.Frame.TexId)), state, state.TickDelta, told);
		}
		settled = state.Level != null;
	}

	// ---------------------------------------------------------------- drawing

	public void Draw(GameState state, in ActorViewer viewer) {
		Solids = Triangles = DrawCalls = 0;
		counted++;
		shadows.Begin();
		for (int i = 0; i < state.Chars.Count; i++) {
			if (!chars.TryGetValue(state.Chars[i], out var v)) continue;
			v.Draw(state.Chars[i], state, Squares, viewer);
			Count(v.Body);
			if (!v.Hidden || v.ShadowRadius > 0) Shadow(state.Level, v.Ground, v.ShadowRadius, v.ShadowStrength);
		}
		for (int i = 0; i < heaps.Count; i++) {
			heaps[i].Draw(state, Assets, textures, Squares, viewer);
			Count(heaps[i].Body);
			Shadow(state.Level, heaps[i].Ground, heaps[i].ShadowRadius, heaps[i].ShadowStrength);
		}
		if (plants.Count > 0) {
			var sheet = Assets.Sheet(textures.Load("environment/terrain_features.png"));
			for (int i = 0; i < plants.Count; i++) {
				plants[i].Draw(state.Level, sheet, viewer);
				Count(plants[i].Body);
				Shadow(state.Level, plants[i].Ground, plants[i].ShadowRadius, plants[i].ShadowStrength);
			}
		}
		shadows.End();
		Assets.Meshes.Pump();
	}

	void Count(ActorBody b) {
		if (!b.Visible) return;
		Solids++; Triangles += b.Triangles;
		var m = b.Shown;
		if (b.Matter != Matter.Solid) DrawCalls += m.Soft ? 4 : 2; // depth and colour of each submesh
		else if (m.Soft) DrawCalls += 3;
		else if (m.Counted != counted) { m.Counted = counted; DrawCalls++; }
	}

	void Shadow(LevelState level, Vector3 at, float radius, float strength) {
		if (radius <= 0.01f || strength <= 0.02f) return;
		int cell = Coords.LocalToCell(at, level);
		if (cell >= 0 && (level.Flags[cell] & CellFlags.Pit) != 0) return;
		shadows.Add(new Vector3(at.x, at.y + 0.012f, at.z), new Vector3(radius, 0, 0), new Vector3(0, 0, radius), new Color32(0, 0, 0, (byte)(Mathf.Clamp01(strength) * 140)));
	}

	/// Bars and prices, once the head is where it will be in this frame.
	public void DrawMarks(GameState state, in ActorViewer viewer) {
		marks.Begin();
		for (int i = 0; i < state.Chars.Count; i++) {
			var c = state.Chars[i];
			if (!chars.TryGetValue(c, out var v)) continue;
			v.HideSelf(c, viewer);
			if (v.Body.Visible && Patrols.Marked(state.Level, c, v.Disguised)) Marks.Heading(marks, v.Ground, v.Heading, viewer.FirstPerson ? 1 : 1.3f);
			if (v.Hidden || !WantsBar(c, v.Disguised)) continue;
			float scale = viewer.FirstPerson ? 1 : 1.3f, width = Mathf.Max(0.35f, c.W / 16 * (4f / 6)) * scale;
			var at = v.Ground + new Vector3(0, v.Lift + v.Height + 0.1f, 0);
			// face to face it would be a board across the view
			float near = viewer.FirstPerson ? Mathf.Clamp((at - viewer.Eye).magnitude / BarFull, 0.4f, 1) : 1;
			Marks.HealthBar(marks, at, viewer.Eye, width * near, 0.055f * scale * Mathf.Max(near, 0.6f), c.Hp, c.Ht, c.Shield, DamageToCome(state, c));
		}
		for (int i = 0; i < heaps.Count; i++) {
			var h = heaps[i];
			if (h.Price < 0 || !h.Body.Visible) continue;
			var at = h.Ground + new Vector3(0, h.Top + (viewer.FirstPerson ? 0.14f : 0.22f), 0);
			if (viewer.FirstPerson && (at - viewer.Eye).sqrMagnitude > PriceDistance * PriceDistance) continue;
			Marks.Price(marks, at, viewer.Eye, h.Price, viewer.FirstPerson ? 0.016f : 0.032f);
		}
		marks.End();
	}

	/// The rule of ui/CharHealthIndicator. The hero's health is on the status pane.
	public static bool WantsBar(CharState c, bool disguised) =>
		!disguised && c.Kind != CharKind.Hero && !c.Has(CharFlags.Dying) && c.Hp > 0 && c.Ht > 0 && (c.Hp < c.Ht || c.Shield > 0);

	/// The game's own bar has a dark part for health that poison and the like will still take. It is only sent as a
	/// picture, a translucent black block over the 2D bar; returns its share of the bar.
	float DamageToCome(GameState state, CharState c) {
		float barWidth = c.W * (4f / 6), top = c.Y - c.H / 2;
		if (barWidth <= 0) return 0;
		for (int i = 0; i < state.Visuals.Count; i++) {
			var v = state.Visuals[i];
			if (v.Layer != VisualLayer.HealthIndicator || v.W <= 0 || Mathf.Abs(v.X - c.X) > barWidth || Mathf.Abs(v.Y - top) > 4) continue;
			if (v.OwnerChar >= 0 && v.OwnerChar != c.Id) continue;
			var t = textures.Get(v.Frame.TexId);
			if (t == null || t.Tex == null || t.Width != 1 || t.Height != 1) continue;
			var p = t.RawPixels()[0];
			if (p.r + p.g + p.b == 0 && p.a > 60 && p.a < 200) return Mathf.Clamp01(v.W / barWidth);
		}
		return 0;
	}

	public void Dispose() {
		Clear();
		shadows.Dispose(); marks.Dispose();
		Assets.Dispose();
		foreach (var m in new[] { shadowMaterial, markMaterial }) if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m);
	}
}

/// Connects the scene and the held items to the game, the rig and the world.
public sealed class ActorsSystem : GameSystem, IActors {
	public override int Order => 200;
	public override bool WaitsForFloor => true;

	ActorScene scene;
	HeldItem weapon, offHand;
	IRig rig;
	IWorldSpace world;
	System.Func<int, float> floor;
	InteractionSettings controls;
	Fx.IHeroLook look;
	CharAnim heroAnim;

	public int Solids => scene.Solids;
	public int Triangles => scene.Triangles;
	public int Pending => scene.Assets.Meshes.Pending;
	public int DrawCalls => scene.DrawCalls;

	public override void Init() { Ctx.Provide<IActors>(this); }

	public override void Start() {
		rig = Ctx.Get<IRig>();
		world = Ctx.Get<IWorldSpace>();
		controls = Ctx.Get<InteractionSettings>();
		var terrain = Ctx.Get<World.ITerrain>();
		if (terrain != null) floor = terrain.StandHeight;
		look = Ctx.Get<Fx.IHeroLook>();
		scene = new ActorScene(Ctx.Textures, world.Root);
		weapon = new HeldItem(scene.Assets, "Weapon");
		offHand = new HeldItem(scene.Assets, "Off-hand");
		// the effects draw health bars as long as nobody else does
		var fx = Ctx.Get<Fx.FxSettings>();
		if (fx != null) { fx.HealthBars = false; fx.Heaps = false; }

		State.CharRemoved.Add(scene.Remove);
		State.HeapsChanged.Add(() => scene.SetHeaps(State.Heaps));
		State.PlantsChanged.Add(() => scene.SetPlants(State.Plants));
		State.LevelChanged.Add(_ => scene.NewLevel());
		State.Reset.Add(() => scene.Clear());
		State.Ticked.Add(Tick);
		world.ModeChanged.Add(scene.Squares.Clear);
	}

	void Tick() {
		scene.Tick(State);
		var hero = State.Hero;
		if (hero == null) return;
		// an arm that is already swinging needs no help
		if (hero.Anim == CharAnim.Attack && heroAnim != CharAnim.Attack && WeaponHand.Velocity.sqrMagnitude < 0.7f) weapon.Swing();
		heroAnim = hero.Anim;
	}

	bool LeftHanded => controls != null && controls.LeftHanded;
	HandState WeaponHand => LeftHanded ? rig.Left : rig.Right;

	ActorViewer Viewer(float dt) => new ActorViewer {
		Eye = world.Root.InverseTransformPoint(rig.Camera.transform.position), FirstPerson = world.Mode == ViewMode.FirstPerson,
		Time = Time.time, Dt = dt, Alpha = State.Alpha, Floor = floor
	};

	public override void Update(float dt) { if (State.Scene.WorldVisible) scene.Draw(State, Viewer(dt)); }

	public override void LateUpdate(float dt) {
		if (State.Scene.WorldVisible) scene.DrawMarks(State, Viewer(dt));
		var p = State.Player;
		bool show = State.Scene.InGame && State.Scene.WorldVisible && p.Valid && world.Mode == ViewMode.FirstPerson;
		var right = rig.Anchor(LeftHanded ? Hand.Left : Hand.Right);
		var left = rig.Anchor(LeftHanded ? Hand.Right : Hand.Left);
		weapon.Draw(p.Weapon, Sheet(p.Weapon), right, rig.IsXR, show, dt, look);
		offHand.Draw(p.OffHand, Sheet(p.OffHand), left, rig.IsXR, show, dt, look);
	}

	GameSheet Sheet(in ItemIcon i) => i.Has ? scene.Assets.Sheet(Ctx.Textures.Get(i.Frame.TexId)) : null;

	public bool TryGetPlace(int charId, out ActorPlace place) {
		place = default;
		var v = State.CharById.TryGetValue(charId, out var c) ? scene.View(c) : null;
		if (v == null) return false;
		place = new ActorPlace { Ground = v.Ground, Lift = v.Lift, Height = v.Height, Hidden = v.Hidden };
		return true;
	}

	public override void Dispose() {
		if (scene == null) return;
		weapon.Dispose(); offHand.Dispose();
		scene.Dispose();
	}
}
}
