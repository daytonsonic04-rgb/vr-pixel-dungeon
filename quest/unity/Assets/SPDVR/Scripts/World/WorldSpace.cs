// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.World {

/// Owns the world root. First person: the world stands still at 2 m per cell and the rig walks through it.
/// Diorama: the level is a model on an imaginary table, centred on the hero.
public sealed class WorldSpace : GameSystem, IWorldSpace {
	public override int Order => 5; // the rig needs it in the same frame

	public const float FirstPersonCell = 2f, DioramaCell = 0.12f;
	static readonly Vector3 TableCentre = new Vector3(0, 0.95f, 0.7f);

	public Transform Root { get; private set; }
	public Signal ModeChanged { get; } = new Signal();
	/// As drawn now: the player can zoom the model.
	public float CellSize => mode == ViewMode.FirstPerson ? FirstPersonCell : Driven ? Root.localScale.x : DioramaCell;

	/// Somebody else places the root (the controls: they follow the hero smoothly and let the model be moved). Two owners
	/// would show the systems between them another place than the one that is drawn.
	public bool Driven { get; set; }

	ViewMode mode;
	public ViewMode Mode {
		get => mode;
		set { if (mode == value) return; mode = value; Place(); ModeChanged.Fire(); }
	}

	public override void Init() {
		Root = new GameObject("World").transform;
		Root.SetParent(Ctx.Scene, false);
		Place();
		Ctx.Provide<IWorldSpace>(this);
	}

	public override void Update(float dt) {
		if (Root.gameObject.activeSelf != State.Scene.WorldVisible) Root.gameObject.SetActive(State.Scene.WorldVisible);
		if (mode == ViewMode.Diorama) Place();
	}

	void Place() {
		if (Driven) return;
		Root.localScale = Vector3.one * CellSize;
		var hero = State.Hero;
		if (mode == ViewMode.FirstPerson) Root.position = Vector3.zero;
		else if (hero != null) Root.position = TableCentre - Coords.PxToLocal(hero.SmoothX, hero.SmoothY) * CellSize;
	}
}
}
