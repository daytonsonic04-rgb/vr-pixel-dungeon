// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Fx {

/// Chooses which effects may light the dungeon. Hundreds of flames and sparks report themselves every frame; they are
/// gathered into clusters, and the few most important clusters get one of the real lights. A light stays with its
/// cluster and fades in and out, so nothing pops. Pure logic; FxLights applies the result.
public sealed class LightChooser {
	public const int Slots = 3;               // plus the hero's own light = 4 per-pixel lights, the budget of DESIGN.md
	const int MaxClusters = 48;
	const float Merge = 1.3f;                 // cells
	const float Follow = 1.6f;                // a cluster this near is taken to be the one of the last frame

	struct Cluster { public Vector3 Sum; public Vector3 Color; public float Weight, Radius; public Vector3 Centre => Sum / Weight; }
	public struct Slot { public Vector3 Pos; public Vector3 Color; public float Power, Radius; internal float Target; internal bool Taken; }

	readonly Cluster[] clusters = new Cluster[MaxClusters];
	readonly bool[] used = new bool[MaxClusters];
	int count;
	public readonly Slot[] Lights = new Slot[Slots];

	public void Begin() { count = 0; }

	/// color: gamma RGB 0..1. power: 1 is a torch.
	public void Add(Vector3 pos, Vector3 color, float power, float radius) {
		if (power <= 0) return;
		for (int i = 0; i < count; i++) {
			ref var c = ref clusters[i];
			if ((c.Centre - pos).sqrMagnitude > Merge * Merge) continue;
			c.Sum += pos * power; c.Color += color * power; c.Weight += power;
			if (radius > c.Radius) c.Radius = radius;
			return;
		}
		if (count == MaxClusters) return;
		clusters[count++] = new Cluster { Sum = pos * power, Color = color * power, Weight = power, Radius = radius };
	}

	static float Power(in Cluster c) => 1.6f * (1 - Mathf.Exp(-c.Weight)); // many flames are brighter than one, up to a limit

	float Score(int i, Vector3 viewer) {
		float d = (clusters[i].Centre - viewer).magnitude;
		return Power(clusters[i]) / (1 + 0.12f * d * d);
	}

	public void Choose(Vector3 viewer, float dt) {
		for (int i = 0; i < count; i++) used[i] = false;
		for (int s = 0; s < Slots; s++) { Lights[s].Target = 0; Lights[s].Taken = false; }
		// the best clusters, at most one per light; a light that already shines there keeps it
		for (int n = 0; n < Slots; n++) {
			int best = -1;
			float bestScore = 0.01f;
			for (int i = 0; i < count; i++) {
				if (used[i]) continue;
				float v = Score(i, viewer);
				for (int s = 0; s < Slots; s++)
					if (Lights[s].Power > 0.02f && (Lights[s].Pos - clusters[i].Centre).sqrMagnitude < Follow * Follow) { v *= 1.35f; break; }
				if (v > bestScore) { bestScore = v; best = i; }
			}
			if (best < 0) break;
			used[best] = true;
			Assign(clusters[best]);
		}
		float fade = dt / 0.12f;
		for (int s = 0; s < Slots; s++) {
			ref var l = ref Lights[s];
			l.Power = Mathf.MoveTowards(l.Power, l.Taken ? l.Target : 0, fade * Mathf.Max(0.6f, l.Target));
		}
	}

	void Assign(in Cluster c) {
		int free = -1, near = -1;
		float nearD = Follow * Follow;
		for (int s = 0; s < Slots; s++) {
			if (Lights[s].Taken) continue;
			float d = (Lights[s].Pos - c.Centre).sqrMagnitude;
			if (Lights[s].Power > 0.02f && d < nearD) { nearD = d; near = s; }
			if (Lights[s].Power <= 0.02f && free < 0) free = s;
		}
		int k = near >= 0 ? near : free;
		if (k < 0) return; // every light is still fading out somewhere else: this one waits a moment
		ref var l = ref Lights[k];
		bool fresh = near < 0;
		l.Pos = fresh ? c.Centre : Vector3.Lerp(l.Pos, c.Centre, 0.35f);
		l.Color = c.Color / c.Weight;
		l.Radius = c.Radius;
		l.Target = Power(c);
		l.Taken = true;
	}
}

/// The real lights: one that the hero carries and three for effects.
public sealed class FxLights {
	readonly Light hero;
	readonly Light[] lights = new Light[LightChooser.Slots];
	public readonly LightChooser Chooser = new LightChooser();
	readonly Transform root;

	public FxLights(Transform parent) {
		root = new GameObject("Fx lights").transform;
		root.SetParent(parent, false);
		hero = Make("Hero light");
		for (int i = 0; i < lights.Length; i++) lights[i] = Make("Effect light " + i);
	}

	Light Make(string name) {
		var o = new GameObject(name);
		o.transform.SetParent(root, false);
		var l = o.AddComponent<Light>();
		l.type = LightType.Point;
		l.shadows = LightShadows.None;
		l.renderMode = LightRenderMode.ForcePixel;
		l.enabled = false;
		return l;
	}

	/// Places the lights. Positions are local to the world root; ranges are in cells and scaled here.
	public void Apply(Transform world, float cellSize, in FxView view, float time, float dt, bool visible,
		Vector3 heroPos, Color heroColor, float heroPower, float heroRadius) {
		Chooser.Choose(view.Head, dt);
		hero.enabled = visible && heroPower > 0.01f;
		if (hero.enabled) {
			hero.transform.position = world.TransformPoint(heroPos);
			// a slow breath, not a strobe
			float breath = 1 + 0.05f * (Mathf.PerlinNoise(time * 1.7f, 0.3f) - 0.5f);
			Set(hero, heroColor, heroPower * breath, heroRadius, cellSize);
		}
		for (int i = 0; i < lights.Length; i++) {
			var s = Chooser.Lights[i];
			var l = lights[i];
			l.enabled = visible && s.Power > 0.01f;
			if (!l.enabled) continue;
			l.transform.position = world.TransformPoint(s.Pos);
			float flicker = 1 + 0.22f * (Mathf.PerlinNoise(time * 5.3f, i * 7.7f) - 0.5f);
			Set(l, new Color(Mathf.Clamp01(s.Color.x), Mathf.Clamp01(s.Color.y), Mathf.Clamp01(s.Color.z)), s.Power * flicker, s.Radius, cellSize);
		}
	}

	static void Set(Light l, Color c, float power, float radius, float cellSize) {
		l.color = c;
		l.range = radius * cellSize;
		// URP's point lights fall off with the square of real distance, so brightness must follow the size of the world
		l.intensity = power * 1.1f * cellSize * cellSize;
	}

	public void Dispose() { if (root != null) FxUtil.Destroy(root.gameObject); }
}
}
