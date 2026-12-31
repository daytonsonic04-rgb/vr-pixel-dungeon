// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.UI {

/// Decides how dark the view is around changes of scene and floor. The game switches at once; the player gets black
/// first, then the new place comes up when it is ready. Pure logic.
public sealed class TransitionLogic {
	const float Out = 0.18f, In = 0.45f, LeavePatience = 3f, ReadyDelay = 0.2f, WorldPatience = 4f;

	/// 0 clear .. 1 black.
	public float Fade { get; private set; } = 1;
	/// What stands around the menu panel now.
	public bool Lobby { get; private set; }

	bool leaving, inWorld;
	float left, waited, ready;
	/// A frame that took long counts as one short frame here: the time must pass in frames that were really drawn, or the
	/// view would clear right after a freeze, or in one jump.
	const float LongestStep = 1f / 30;

	/// The new floor is not shown yet: nothing in it may be picked or struck.
	public bool Dark => inWorld && !leaving && Fade >= 1;

	/// The hero takes stairs or falls: the scene is about to change.
	public void Leave() { leaving = true; left = 0; }

	/// Scene, level or connection changed. Black now: the old picture is already gone.
	public void Cut(bool world, bool lobby) {
		leaving = false;
		inWorld = world;
		Lobby = lobby;
		Fade = 1;
		waited = ready = 0;
	}

	/// worldReady: level, hero and cells are there, and what can be seen of them is built.
	public void Update(bool worldReady, float dt) {
		if (leaving) {
			left += dt;
			Fade = Mathf.Min(1, Fade + dt / Out);
			if (left > LeavePatience) leaving = false; // the change did not come
			return;
		}
		if (inWorld) {
			waited += dt;
			ready = worldReady ? ready + Mathf.Min(dt, LongestStep) : 0;
			if (ready < ReadyDelay && waited < WorldPatience) return;
		}
		Fade = Mathf.Max(0, Fade - Mathf.Min(dt, LongestStep) / In);
	}
}

/// The sphere around the head for fades between floors. Damage is shown by FxScreen, the comfort vignette of movement is
/// drawn by InteractionVisuals.
public sealed class HeadShade {
	readonly UiDrawable draw;
	float lastFade = -1;

	public HeadShade(Transform head, int queue) {
		draw = new UiDrawable("Head shade", head, UiAssets.FaderMaterial(), queue) { Visible = false };
		Sphere(draw.Mesh, 0.6f, 24, 16);
	}

	public void Tick(float fade) {
		draw.Visible = fade > 0.001f;
		if (!draw.Visible || fade == lastFade) return;
		lastFade = fade;
		draw.Fade = fade;
	}

	static void Sphere(Mesh m, float r, int around, int down) {
		var v = new List<Vector3>(); var t = new List<int>();
		for (int j = 0; j <= down; j++)
			for (int i = 0; i <= around; i++) {
				float a = 2 * Mathf.PI * i / around, b = Mathf.PI * j / down;
				v.Add(new Vector3(Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a)) * r);
			}
		for (int j = 0; j < down; j++)
			for (int i = 0; i < around; i++) {
				int k = j * (around + 1) + i;
				t.Add(k); t.Add(k + 1); t.Add(k + around + 1); t.Add(k + 1); t.Add(k + around + 2); t.Add(k + around + 1);
			}
		m.SetVertices(v);
		m.SetTriangles(t, 0);
	}

	public void Dispose() { draw.Dispose(); }
}

/// The dot where a hand's ray or finger meets a panel, and the beam to it.
public sealed class PointerMarks {
	readonly UiDrawable dot, beam;
	readonly UiMesh mesh = new UiMesh();
	bool pressedDrawn;

	public PointerMarks(Transform parent, int queue) {
		dot = new UiDrawable("Pointer dot", parent, UiAssets.WidgetMaterial(0), queue + 1) { Over = true, Visible = false };
		beam = new UiDrawable("Pointer beam", parent, UiAssets.WidgetMaterial(0), queue) { Visible = false };
		DrawDot(false);
		// a thin square rod of unit length along z, fading out towards the panel
		mesh.Clear();
		const float r = 0.0014f;
		var c = new Color32(255, 255, 255, 110);
		mesh.Quad(new Vector3(-r, 0, 0), new Vector3(-r, 0, 1), new Vector3(r, 0, 1), new Vector3(r, 0, 0), c, default, default, default, default);
		mesh.Quad(new Vector3(0, -r, 0), new Vector3(0, -r, 1), new Vector3(0, r, 1), new Vector3(0, r, 0), c, default, default, default, default);
		mesh.Apply(beam.Mesh);
	}

	void DrawDot(bool pressed) {
		pressedDrawn = pressed;
		mesh.Clear();
		Disc(1f, UiColors.RimDark, 0); Disc(pressed ? 0.8f : 0.62f, pressed ? UiColors.Title : UiColors.Text, -0.0002f);
		mesh.Apply(dot.Mesh);
	}
	void Disc(float r, Color32 c, float z) {
		const int n = 16;
		for (int i = 0; i < n; i++) {
			float a = 2 * Mathf.PI * i / n, b = 2 * Mathf.PI * (i + 1) / n;
			mesh.Triangle(new Vector3(0, 0, z), new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, z), new Vector3(Mathf.Sin(b) * r, Mathf.Cos(b) * r, z), c);
		}
	}

	public void Tick(in PointerRouter.HandState s, Vector3 head, Vector3 rayFrom, bool drawBeam) {
		bool on = s.Over != null;
		dot.Visible = on;
		beam.Visible = on && drawBeam && s.Distance > 0.05f;
		if (!on) return;
		if (pressedDrawn != s.Held) DrawDot(s.Held);
		float d = (s.Point - head).magnitude;
		var pose = UiPose.Facing(s.Point - (s.Point - head) * (0.004f / Mathf.Max(d, 0.1f)), head);
		dot.T.localPosition = pose.Pos;
		dot.T.localRotation = pose.Rot;
		dot.T.localScale = new Vector3(d * 0.006f, d * 0.006f, 1); // the same size at any distance
		if (!beam.Visible) return;
		Vector3 to = s.Point - rayFrom;
		float length = to.magnitude;
		beam.T.localPosition = rayFrom + to * (0.04f / length);
		beam.T.localRotation = UiPose.Look(UiPose.YawOf(to), UiPose.PitchOf(to));
		beam.T.localScale = new Vector3(1, 1, Mathf.Max(0.01f, length - 0.05f));
	}
	public void Hide() { dot.Visible = beam.Visible = false; }

	public void Dispose() { dot.Dispose(); beam.Dispose(); }
}
}
