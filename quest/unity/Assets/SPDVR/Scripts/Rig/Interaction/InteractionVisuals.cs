// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.App;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Rig.Interaction {

/// Draws what InteractionView and ViewRig say: the marked cell, the likely way, the pointing rays, the aiming preview
/// and the darkness of blinks and fast movement.
sealed class InteractionVisuals {
	const float Lift = 0.03f; // cells above the floor
	const int ArcPoints = 24;

	readonly Mesh marks;
	readonly MeshRenderer marksRenderer;
	/// Above every panel, for a ray that ends on one: it lies before the panel then.
	const int OnPanels = UI.UiSystem.QMarks;
	readonly Material solid, hidden, shade, onPanel, through;
	/// A body near the player fades; the rays show through it.
	public bool Through;
	readonly LineRenderer[] beams = new LineRenderer[2];
	readonly LineRenderer arc;
	readonly Mark[] beamTint = new Mark[2];
	readonly MeshRenderer shadeRenderer;
	readonly Mesh sphere;
	readonly GameObject[] owned;
	readonly List<Vector3> points = new List<Vector3>(512);
	readonly List<Color32> colors = new List<Color32>(512);
	readonly List<int> indices = new List<int>(768);
	bool empty = true;
	float shownFade = -1, shownEdge = -1;
	static readonly int Fade = Shader.PropertyToID("_Fade"), Edge = Shader.PropertyToID("_Edge");

	public InteractionVisuals(IRig rig, IWorldSpace world, Transform scene) {
		solid = Materials.Create("SPDVR/InteractionOverlay", "Interaction marks");
		hidden = Materials.Create("SPDVR/InteractionOverlay", "Interaction marks behind things");
		hidden.SetFloat("_ZTest", (float)CompareFunction.Greater);
		hidden.SetFloat("_Strength", 0.3f);
		onPanel = Materials.Create("SPDVR/InteractionOverlay", "Ray to a panel");
		onPanel.renderQueue = OnPanels;
		through = Materials.Create("SPDVR/InteractionOverlay", "Ray through a fading body");
		through.SetFloat("_ZTest", (float)CompareFunction.Always);
		through.renderQueue = OnPanels;
		shade = Materials.Create("SPDVR/InteractionShade", "View shade");

		marks = new Mesh { name = "Cell marks", hideFlags = HideFlags.DontSave };
		marks.MarkDynamic();
		var m = Make("Cell marks", world.Root);
		m.AddComponent<MeshFilter>().sharedMesh = marks;
		marksRenderer = Setup(m.AddComponent<MeshRenderer>());
		marksRenderer.sharedMaterials = new[] { solid, hidden }; // the second pass shines faintly through walls and grass

		for (int i = 0; i < 2; i++) {
			beams[i] = Line((Hand)i + " ray", rig.Anchor((Hand)i), 2, false);
			beams[i].startWidth = 0.004f; beams[i].endWidth = 0.0015f;
			beams[i].startColor = new Color(1, 1, 1, 0.75f); beams[i].endColor = new Color(1, 1, 1, 0.3f);
		}
		arc = Line("Aiming preview", scene, ArcPoints, true);

		var s = Make("View shade", rig.Camera.transform);
		sphere = Sphere(0.5f, 20, 12);
		s.AddComponent<MeshFilter>().sharedMesh = sphere;
		shadeRenderer = Setup(s.AddComponent<MeshRenderer>());
		shadeRenderer.sharedMaterial = shade;
		shadeRenderer.enabled = false;
		owned = new[] { m, beams[0].gameObject, beams[1].gameObject, arc.gameObject, s };
	}

	static GameObject Make(string name, Transform parent) {
		var o = new GameObject(name);
		o.transform.SetParent(parent, false);
		return o;
	}
	static T Setup<T>(T r) where T : Renderer {
		r.shadowCastingMode = ShadowCastingMode.Off;
		r.receiveShadows = false;
		r.lightProbeUsage = LightProbeUsage.Off;
		r.reflectionProbeUsage = ReflectionProbeUsage.Off;
		return r;
	}
	LineRenderer Line(string name, Transform parent, int count, bool worldSpace) {
		var l = Setup(Make(name, parent).AddComponent<LineRenderer>());
		l.useWorldSpace = worldSpace;
		l.sharedMaterial = solid;
		l.positionCount = count;
		l.enabled = false;
		return l;
	}

	static Mesh Sphere(float radius, int around, int up) {
		var p = new Vector3[(around + 1) * (up + 1)];
		var t = new int[around * up * 6];
		for (int y = 0, k = 0; y <= up; y++)
			for (int x = 0; x <= around; x++) {
				float a = 2 * Mathf.PI * x / around, b = Mathf.PI * y / up;
				p[k++] = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * radius;
			}
		for (int y = 0, k = 0; y < up; y++)
			for (int x = 0; x < around; x++) {
				int i = y * (around + 1) + x, j = i + around + 1;
				t[k++] = i; t[k++] = i + 1; t[k++] = j; t[k++] = j; t[k++] = i + 1; t[k++] = j + 1;
			}
		var m = new Mesh { name = "View shade", hideFlags = HideFlags.DontSave, vertices = p, triangles = t };
		m.bounds = new Bounds(Vector3.zero, Vector3.one * 100);
		return m;
	}

	public void Dispose() {
		foreach (var o in owned) Kill(o);
		Kill(marks); Kill(sphere); Kill(solid); Kill(onPanel); Kill(through); Kill(hidden); Kill(shade);
	}
	static void Kill(Object o) {
		if (o == null) return;
		if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
	}

	// ---- marks on the floor

	const float Eyes = 0.8f, BelowEyes = 0.5f; // cells; a flat frame at the height of the eyes is a line across the whole view
	bool standing;

	public void DrawMarks(InteractionView v, InteractionWorld w, bool firstPerson = false) {
		standing = firstPerson;
		points.Clear(); colors.Clear(); indices.Clear();
		if (v.Mark != Mark.None && w.Valid(v.Cell)) {
			Color32 c = MarkColors.Of(v.Mark);
			bool strong = v.Mark != Mark.Move && v.Mark != Mark.Blocked && v.Mark != Mark.Unknown;
			// something tall stands in the cell: mark its top as well, the floor may be hidden
			float top = w.Known(v.Cell) ? w.BlockHeight(v.Cell) : 0;
			// a thing with a height has its foot on the floor and is marked at the top as well
			Frame(top > 0 ? w.Centre(v.Cell) : w.Ground(v.Cell), Lift, 0.46f, strong ? 0.055f : 0.04f, !strong, c);
			// what is dug gets a second line half-way up: digging takes turns, and colour alone may be missed
			if (v.Mark == Mark.Mine) Frame(w.Centre(v.Cell), top * 0.5f, 0.505f, 0.055f, false, c);
			if (top > 0 && !(standing && top > Eyes - 0.15f)) Frame(w.Centre(v.Cell), top + Lift, 0.46f, 0.055f, !strong, c);
			if (v.CharId >= 0) Body(v, w, c);
			if (v.Aiming && v.AimStop != v.Cell && w.Valid(v.AimStop))
				Frame(w.Ground(v.AimStop), Lift, 0.4f, 0.09f, false, MarkColors.Of(Mark.Danger));
			if (!v.Aiming && v.Mark != Mark.Unknown && v.Path != null) {
				Color32 d = c; d.a = 150;
				for (int i = 0; i < v.Path.Count - 1 && i < 80; i++) Dot(w.Ground(v.Path[i]), 0.08f, d);
			}
		}
		if (v.Self > 0 && w.Valid(w.HeroCell)) {
			Color32 c = v.Asking ? MarkColors.Of(v.Examining ? Mark.Examine : Mark.Target) : MarkColors.Of(w.HeapAt(w.HeroCell) ? Mark.Loot : Mark.Interact);
			c.a = (byte)(v.Self == 2 ? 230 : 110);
			Ring(w.Ground(w.HeroCell), CellPicker.SelfRadius, v.Self == 2 ? 0.06f : 0.03f, c);
		}
		if (points.Count == 0) { if (!empty) { empty = true; marksRenderer.enabled = false; } return; }
		if (empty) { empty = false; marksRenderer.enabled = true; }
		marks.Clear(true);
		marks.SetVertices(points);
		marks.SetColors(colors);
		marks.SetTriangles(indices, 0, false);
		marks.bounds = new Bounds(new Vector3(w.Width * 0.5f, 0, -w.Height * 0.5f), new Vector3(w.Width + 4, 6, w.Height + 4));
	}

	void Body(InteractionView v, InteractionWorld w, Color32 c) {
		for (int i = 0; i < w.Chars.Count; i++) {
			PickChar b = w.Chars[i];
			if (b.Id != v.CharId) continue;
			float y = Mathf.Max(b.Height, 0.45f) + 0.08f;
			if (standing) y = Mathf.Min(y, Mathf.Max(0.1f, BelowEyes - b.Foot.y)); // about the body then, instead of over it
			Frame(b.Foot, y, Mathf.Clamp(b.Width * 0.5f, 0.28f, 1.2f), 0.045f, true, c);
			return;
		}
	}

	/// A square outline, or only its corners.
	void Frame(Vector3 centre, float y, float half, float thick, bool corners, Color32 c) {
		centre.y += y;
		float len = corners ? half * 0.55f : half * 2;
		for (int i = 0; i < 4; i++) {
			float sx = i == 0 || i == 3 ? -1 : 1, sz = i < 2 ? -1 : 1;
			float x = centre.x + sx * half, z = centre.z + sz * half;
			// from this corner along x, and along z; a full outline takes each side from one corner only
			if (corners || i == 0 || i == 2) {
				Quad(x, z, x - sx * len, z - sz * thick, centre.y, c);
				Quad(x, z - sz * thick, x - sx * thick, z - sz * len, centre.y, c);
			}
		}
	}
	void Quad(float x0, float z0, float x1, float z1, float y, Color32 c) =>
		Four(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), c);
	void Ring(Vector3 centre, float radius, float thick, Color32 c) {
		const int n = 24;
		centre.y += Lift;
		Vector3 before = new Vector3(0, 0, 1);
		for (int i = 1; i <= n; i++) {
			float a = 2 * Mathf.PI * i / n;
			var now = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
			Four(centre + before * (radius - thick), centre + before * radius, centre + now * radius, centre + now * (radius - thick), c);
			before = now;
		}
	}
	void Dot(Vector3 p, float r, Color32 c) {
		p.y += Lift;
		Four(p + new Vector3(-r, 0, 0), p + new Vector3(0, 0, r), p + new Vector3(r, 0, 0), p + new Vector3(0, 0, -r), c);
	}
	void Four(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color) {
		int n = points.Count;
		points.Add(a); points.Add(b); points.Add(c); points.Add(d);
		colors.Add(color); colors.Add(color); colors.Add(color); colors.Add(color);
		indices.Add(n); indices.Add(n + 1); indices.Add(n + 2); indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
	}

	// ---- rays

	/// from and to in world space. The ray hangs on the hand, so that it follows the pose the display finally uses.
	public void DrawBeam(Hand hand, HandState state, bool on, Vector3 from, Vector3 to, Mark tint = Mark.None, bool toPanel = false) {
		var l = beams[(int)hand];
		if (l.enabled != on) l.enabled = on;
		if (!on) return;
		var m = toPanel ? onPanel : Through ? through : solid;
		if (l.sharedMaterial != m) l.sharedMaterial = m;
		if (beamTint[(int)hand] != tint) { // while a cell is asked for, the ray has the colour of its mark
			beamTint[(int)hand] = tint;
			Color c = tint == Mark.None ? Color.white : (Color)MarkColors.Of(tint);
			l.startColor = new Color(c.r, c.g, c.b, 0.75f); l.endColor = new Color(c.r, c.g, c.b, tint == Mark.None ? 0.3f : 0.7f);
		}
		Transform a = l.transform; // on the hand's anchor, which has moved with the rig since the hand was read
		l.SetPosition(0, a.InverseTransformPoint(from));
		l.SetPosition(1, a.InverseTransformPoint(to));
	}

	/// The way of a thrown thing or a bolt, in world space.
	public void DrawAim(InteractionView v, InteractionWorld w, in ViewPose pose, Vector3 hand, float cellSize) {
		bool on = v.Aiming && w.Valid(v.AimStop);
		if (arc.enabled != on) arc.enabled = on;
		if (!on) return;
		var m = Through ? through : solid;
		if (arc.sharedMaterial != m) arc.sharedMaterial = m;
		Vector3 end = pose.RootToWorld(w.Ground(v.AimStop) + new Vector3(0, w.CharAt(v.AimStop) >= 0 ? 0.45f : 0.05f, 0));
		float rise = v.AimArc ? (end - hand).magnitude * 0.12f : 0;
		for (int i = 0; i < ArcPoints; i++) {
			float t = i / (ArcPoints - 1f);
			arc.SetPosition(i, Vector3.Lerp(hand, end, t) + new Vector3(0, 4 * rise * t * (1 - t), 0));
		}
		Color c = MarkColors.Of(v.Mark);
		c.a = v.AimHeld ? 0.9f : 0.45f;
		arc.startColor = new Color(c.r, c.g, c.b, c.a * 0.4f); arc.endColor = c;
		arc.startWidth = 0.006f; arc.endWidth = Mathf.Clamp(cellSize * 0.02f, 0.004f, 0.04f);
	}

	// ---- darkness

	public void DrawShade(float fade, float edge) {
		bool on = fade > 0.002f || edge > 0.01f;
		if (shadeRenderer.enabled != on) shadeRenderer.enabled = on;
		if (!on || fade == shownFade && edge == shownEdge) return;
		shownFade = fade; shownEdge = edge;
		shade.SetFloat(Fade, fade); shade.SetFloat(Edge, edge);
	}
}
}
