// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// Turns the game's visuals into instances, polygons, text and light. Tick() reads a new game tick, Emit() draws a frame.
public sealed class FxPainter {
	const float Px = FxPlacer.Px;
	static readonly Vector4 FullUv = new Vector4(0, 0, 1, 1);

	readonly GameTextures textures;
	readonly FxCatalog catalog = new FxCatalog();
	public readonly FxPlacer Placer = new FxPlacer();
	readonly TrailFinder trails = new TrailFinder();
	readonly Stack<FxTrack> pool = new Stack<FxTrack>();
	uint seeds;

	readonly FxBatcher batch;
	readonly FxQuadMesh polygons, brightPolygons;
	readonly FxText text;
	readonly LightChooser lights;

	/// Drawn by the Actors area when it says so (see FxSystem).
	public bool DrawHealthBars = true, DrawHeaps;
	/// True after Emit when the hero's own cell is about to be struck.
	public bool HeroTargeted { get; private set; }
	/// After Emit: every cell that is about to be struck.
	public readonly List<int> Targets = new List<int>(64);

	LevelState level;
	List<CharState> chars;
	List<VisualState> visuals;
	CharState hero;
	FxView view;
	int[] targeted = new int[0]; // per cell: frame number in which it was last seen targeted
	int frame;
	VisualState boltStart;       // first half of a lightning arc, waiting for the second
	Vector4 boltEnds;

	public FxPainter(GameTextures textures, FxBatcher batch, FxQuadMesh polygons, FxQuadMesh brightPolygons, FxText text, LightChooser lights) {
		this.textures = textures; this.batch = batch; this.polygons = polygons; this.brightPolygons = brightPolygons;
		this.text = text; this.lights = lights;
	}

	public void Forget(VisualState v) {
		if (v.View is FxTrack t) { v.View = null; pool.Push(t); }
	}

	public void Reset() { trails.Clear(); catalog.Clear(); }

	// ---------------------------------------------------------------- game ticks

	public void Tick(GameState s, float dt, in FxView v) {
		view = v;
		Placer.View = v;
		Placer.SetWorld(s.Level, s.Chars, s.CharById, s.Hero);
		trails.Tick(dt);
		var list = s.Visuals;
		for (int i = 0; i < list.Count; i++) {
			var o = list[i];
			if (o.View is FxTrack t) {
				if (t.Advance(o, dt)) Begin(o, t);
				else Learn(o, t);
			} else {
				t = pool.Count > 0 ? pool.Pop() : new FxTrack();
				o.View = t;
				Begin(o, t);
			}
		}
	}

	void Begin(VisualState v, FxTrack t) {
		t.Begin(v, catalog.Identify(v, textures.Get(v.Frame.TexId)), ++seeds * 7919u);
		bool particle = t.Id.Kind == FxKind.Pixel || t.Id.Kind == FxKind.Speck;
		bool bolt = particle && v.Layer == VisualLayer.Emitter && v.OwnerChar < 0 &&
			trails.Born(v.X, v.Y, TrailFinder.RaisedCentre(v.X, v.Y) || OnChar(v.X, v.Y));
		Placer.Begin(v, t, bolt);
		if (t.Id.Kind == FxKind.Speck) SpeckStyle(v, t);
	}

	bool OnChar(float x, float y) {
		var list = chars;
		if (list == null) return false;
		for (int i = 0; i < list.Count; i++) if (Mathf.Abs(list[i].X - x) < 7 && Mathf.Abs(list[i].Y - y) < 7) return true;
		return false;
	}

	/// Speck.java gives every type its own movement, so there is no need to measure it.
	void SpeckStyle(VisualState v, FxTrack t) {
		switch (t.Id.Sub) {
			case SpeckSheet.Change: case SpeckSheet.Scream: case SpeckSheet.Question: t.Style = MotionStyle.Planar; break;
			case SpeckSheet.Steam: t.Style = MotionStyle.Unknown; break; // dust flies outwards, steam rises: measured
			case SpeckSheet.Rock: // drops onto its place from above (64 px/s for 0.2 s)
				t.Style = MotionStyle.Vertical;
				if (t.Anchor == FxAnchor.Ground) { t.GroundY = v.Y + 12.8f; t.Base = 0.8f; }
				break;
			default: t.Style = MotionStyle.Vertical; break;
		}
		if (t.Style != MotionStyle.Unknown) Placer.StyleKnown(v, t);
	}

	void Learn(VisualState v, FxTrack t) {
		var kind = t.Id.Kind;
		if (t.Style == MotionStyle.Unknown && (kind == FxKind.Pixel || kind == FxKind.Speck) && t.Samples >= 2) {
			t.Style = FxTrack.Classify(t.Vx, t.Vy, t.Ax, t.Ay);
			Placer.StyleKnown(v, t);
		} else if ((kind == FxKind.Item || kind == FxKind.Generic) && t.Samples == 1 && t.Style == MotionStyle.Unknown &&
			(v.Layer == VisualLayer.Mob || v.Layer == VisualLayer.Emitter || v.Layer == VisualLayer.Effect)) {
			// MissileSprite flies at 240 px/s or more; nothing else that is an item moves like that
			if (t.Vx * t.Vx + t.Vy * t.Vy > 120 * 120) Placer.BeginProjectile(t);
			else t.Style = MotionStyle.Planar;
		}
	}

	// ---------------------------------------------------------------- frames

	public void Emit(GameState s, in FxView v) {
		view = v;
		level = s.Level; chars = s.Chars; hero = s.Hero;
		Placer.View = v;
		Placer.SetWorld(level, chars, s.CharById, hero);
		HeroTargeted = false;
		boltStart = null;
		frame++;
		var list = visuals = s.Visuals;
		MarkTargets(list);
		// in busy scenes every particle becomes one block instead of three
		bool rich = view.FirstPerson && list.Count < 700;
		for (int i = 0; i < list.Count; i++) {
			var o = list[i];
			if (!(o.View is FxTrack t)) continue; // arrives with the next tick
			float fog = Placer.Fog(o, t);
			if (fog <= 0.02f) continue;
			if (o.Class != VisualClass.Polygon && t.Id.Kind != FxKind.Shield && t.Id.Kind != FxKind.Text && (o.Mul & 255) == 0 && (o.Add & 255) <= 128) continue;
			Paint(o, t, fog, rich);
		}
		FlushBolt();
	}

	void Paint(VisualState v, FxTrack t, float fog, bool rich) {
		switch (t.Id.Kind) {
			case FxKind.Pixel: Pixel(v, t, fog, rich); break;
			case FxKind.Speck: Speck(v, t, fog); break;
			case FxKind.Ripple: Ripple(v, t, fog); break;
			case FxKind.Lightning: Lightning(v); break;
			case FxKind.DeathRay: Beam(v, new Vector3(1f, 0.36f, 0.42f)); break;
			case FxKind.LightRay: Beam(v, new Vector3(1f, 0.98f, 0.9f)); break;
			case FxKind.HealthRay: Beam(v, new Vector3(1f, 0.45f, 0.95f)); break;
			case FxKind.Chain: case FxKind.EtherealChain: Chain(v, t); break;
			case FxKind.Wound: case FxKind.Surprise: Slash(v, t, fog); break;
			case FxKind.Target: Target(v, t); break;
			case FxKind.Sleep: case FxKind.Alert: case FxKind.Lost: case FxKind.Investigate: Emote(v, t); break;
			case FxKind.SpellIcon: SpellIcon(v, t); break;
			case FxKind.StatusIcon: case FxKind.Text: Status(v, t); break;
			case FxKind.Item: Item(v, t, fog); break;
			case FxKind.Halo: Halo(v, t, fog); break;
			case FxKind.Shield: Shield(v, t); break;
			case FxKind.Polygon: Polygon(v, t, fog); break;
			default: Generic(v, t, fog); break;
		}
	}

	bool InHerosEyes(FxTrack t) => view.FirstPerson && hero != null && t.Owner == hero.Id;

	static Vector4 Uv(GameTexture g, VisualState v) {
		Vector4 uv = g.UvRect(v.Frame);
		if (v.Has(VisualFlags.FlipH)) { float x = uv.x; uv.x = uv.z; uv.z = x; }
		if (v.Has(VisualFlags.FlipV)) { float y = uv.y; uv.y = uv.w; uv.w = y; }
		return uv;
	}

	static FxBlend BlendOf(VisualState v) => v.Has(VisualFlags.Additive) ? FxBlend.Additive : FxBlend.Normal;

	// ---- particles

	/// Particles right before the eyes would be blocks that hide the enemy: they get smaller there.
	float Near(Vector3 pos) => view.FirstPerson ? Mathf.Clamp((pos - view.Head).magnitude * 1.1f - 0.1f, 0.2f, 1) : 1;

	/// Half the size of a particle, cells: so far its middle is from what it lies on.
	float Half(VisualState v) => Mathf.Min(v.W * Px * (view.FirstPerson ? 0.3f : 0.48f), 0.2f);

	const int FlameRgb = 0xEE7722;

	void Pixel(VisualState v, FxTrack t, float fog, bool rich) {
		if (v.Layer == VisualLayer.HealthIndicator) { HealthBar(v, t); return; }
		uint color = FxColor.OnWhite(v.Mul, v.Add, catalog.SolidColor(textures.Get(v.Frame.TexId)));
		color = FxColor.ScaleAlpha(color, fog);
		if (v.Layer == VisualLayer.CheckedCell) { // the search wave: tiles of light that shrink
			var c = new Vector3(v.SmoothX * Px, 0.03f, -v.SmoothY * Px);
			batch.Add(FxShape.Solid, FxBlend.Normal, null, c, new Quaternion(0, 0, 0, 1), new Vector3(v.W * Px * 0.95f, 0.03f, v.H * Px * 0.95f), FullUv, color, nearFade: false);
			return;
		}
		if (v.W < 0.05f || v.H < 0.05f) return;
		bool additive = v.Has(VisualFlags.Additive);
		var pos = Placer.Outside(t, Placer.Place(v, t), Half(v));
		int rgb = FxColor.Rgb(color);
		if (additive) {
			if (rgb == FlameRgb) {
				// hot at the root, red at the tip; flames shrink as they age, so size tells the age
				float young = Mathf.Clamp01(v.W / 4);
				color = young > 0.6f ? FxColor.Mix(color, 0xFFD060FF, (young - 0.6f) * 2) & 0xFFFFFF00 | color & 255
					: FxColor.Mix(0xB02808FF, color, young / 0.6f) & 0xFFFFFF00 | color & 255;
				lights.Add(pos, new Vector3(1, 0.58f, 0.24f), 0.05f * fog, 4.5f);
				if ((t.Seed / 7919u & 3) == 0) // one flame in four carries the glow of the fire
					batch.Add(FxShape.Glow, FxBlend.Additive, null, pos, FxMath.Face(pos, view.Head), new Vector3(0.9f, 0.9f, 0.9f) * (0.3f + 0.7f * young), FullUv, FxColor.Pack(0xFF7A20, 0.3f * fog * (color & 255) / 255f));
			} else if (t.Trail || v.W >= 3) lights.Add(pos, FxColor.Vec(rgb), (t.Trail ? 0.06f : 0.02f) * fog * (color & 255) / 255f, 3.5f);
		}
		// a game pixel is a block of 1/16 cell; at first-person scale the particles are drawn finer and more numerous
		float k = view.FirstPerson ? rgb == FlameRgb ? 0.75f : 0.55f : 0.9f;
		k *= Near(pos);
		float w = v.W * Px * k, h = v.H * Px * k;
		var rot = Mathf.Abs(v.Angle) > 0.5f || Mathf.Abs(v.W - v.H) > 0.6f
			? FxMath.Yaw(t.Seed % 360) * FxMath.Roll(-v.Angle)
			: FxMath.Yaw(t.Seed % 360 + t.Age * (t.Seed % 180 - 90));
		var blend = additive ? FxBlend.Additive : FxBlend.Normal;
		batch.Add(FxShape.Solid, blend, null, pos, rot, new Vector3(w, h, Mathf.Min(w, h)), FullUv, color, seed: FxMath.Hash(t.Seed, 3));
		if (!rich || v.W < 2.5f || Mathf.Abs(v.W - v.H) > 0.6f) return;
		uint thin = FxColor.ScaleAlpha(color, 0.8f);
		float spread = v.W * Px * 0.75f;
		for (uint i = 0; i < 2; i++) {
			var o = new Vector3(FxMath.Hash(t.Seed, 20 + i) - 0.5f, FxMath.Hash(t.Seed, 24 + i) - 0.5f, FxMath.Hash(t.Seed, 28 + i) - 0.5f) * (2 * spread);
			var p = pos + o;
			if (p.y < 0.01f && !t.OverPit) p.y = 0.01f;
			batch.Add(FxShape.Solid, blend, null, p, rot, new Vector3(w, w, w) * (0.45f + 0.2f * i), FullUv, thin);
		}
	}

	void Speck(VisualState v, FxTrack t, float fog) {
		var g = textures.Get(v.Frame.TexId);
		var pos = Placer.Outside(t, Placer.Place(v, t), Half(v));
		uint mul = FxColor.ScaleAlpha(v.Mul, fog);
		if (t.Id.Sub == SpeckSheet.Steam) { Puff(v, t, pos, mul); return; }
		float k = (view.FirstPerson ? 0.6f : 0.95f) * Near(pos);
		float w = v.W * Px * k, h = v.H * Px * k;
		if (t.Id.Sub == SpeckSheet.Light || t.Id.Sub == SpeckSheet.Scream || v.Has(VisualFlags.Additive)) {
			if (t.Id.Sub == SpeckSheet.Scream && InHerosEyes(t)) return; // a ring that would open inside the head
			batch.Add(FxShape.Picture, BlendOf(v), g?.Tex, pos, FxMath.Face(pos, view.Head) * FxMath.Roll(-v.Angle), new Vector3(w, h, w), Uv(g, v), mul, v.Add);
			return;
		}
		if (g == null) return;
		// solid things do not turn transparent: they shrink away
		float left = Mathf.Sqrt((mul & 255) / 255f);
		w *= left; h *= left; k *= left;
		mul |= 255;
		// solid little things: they tumble about the upright axis as well, so that both sides show
		var rot = FxMath.FaceYaw(pos, view.Head) * FxMath.Yaw(Tumbles(t.Id.Sub) ? t.Age * (90 + t.Seed % 120) : 0) * FxMath.Roll(-v.Angle);
		batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, pos, rot, new Vector3(w, h, 1.6f * Px * k), Uv(g, v), mul, v.Add);
	}

	static bool Tumbles(int sub) => sub == SpeckSheet.Bone || sub == SpeckSheet.Star || sub == SpeckSheet.Rock || sub == SpeckSheet.Wool;

	/// Gas, steam and smoke. Every puff of a cloud hangs at its own height, so a cell of gas is a volume to walk into.
	void Puff(VisualState v, FxTrack t, Vector3 pos, uint mul) {
		bool gas = v.Layer == VisualLayer.Gas;
		if (gas) {
			float s = t.Seed % 628 * 0.01f;
			pos.x += Mathf.Sin(view.Time * 0.6f + s) * 0.1f;
			pos.z += Mathf.Cos(view.Time * 0.5f + s * 2) * 0.1f;
			pos.y += t.Age * 0.05f;
		}
		float size = v.W * Px * (gas ? 1.35f : 0.9f);
		uint color = FxColor.OnWhite(mul, v.Add, new Color32(255, 255, 255, 255));
		if (gas) {
			color = FxColor.ScaleAlpha(color, 0.8f);
			// right before the eyes one puff would hide the room, the enemy and the hero's own words
			if (view.FirstPerson) color = FxColor.ScaleAlpha(color, Mathf.Clamp((pos - view.Head).magnitude, 0.3f, 1));
			if (v.Has(VisualFlags.Additive) && FxColor.Rgb(color) >> 16 > 200 && (color >> 8 & 255) < 0x60) // inferno
				lights.Add(pos, new Vector3(1, 0.5f, 0.2f), 0.12f, 5);
		}
		batch.Add(FxShape.Puff, BlendOf(v), null, pos, FxMath.Face(pos, view.Head), new Vector3(size, size, size), FullUv, color, seed: FxMath.Hash(t.Seed, 3));
	}

	void Ripple(VisualState v, FxTrack t, float fog) {
		float p = Mathf.Clamp01(v.W / 16); // grows from nothing to one cell
		var pos = new Vector3(v.SmoothX * Px, 0.03f, -v.SmoothY * Px);
		uint c = FxColor.Pack(0xDCF0FF, (v.Mul & 255) / 255f * 0.55f * fog);
		batch.Add(FxShape.Ring, FxBlend.Normal, null, pos, FxMath.Flat, new Vector3(1.5f, 1.5f, 1), FullUv, c, p0: p * 0.85f + 0.05f, nearFade: false);
	}

	// ---- lightning and beams

	static void Ends(VisualState v, out Vector4 e) { // from, to in px
		float a = v.Angle * Mathf.Deg2Rad, dx = Mathf.Cos(a) * v.W / 2, dy = Mathf.Sin(a) * v.W / 2;
		e = new Vector4(v.SmoothX - dx, v.SmoothY - dy, v.SmoothX + dx, v.SmoothY + dy);
	}

	/// The game draws an arc as two straight pictures that meet at a random point. Here the two become one jagged bolt.
	void Lightning(VisualState v) {
		Ends(v, out var e);
		if (boltStart != null) {
			float dx = e.x - boltEnds.z, dy = e.y - boltEnds.w;
			if (dx * dx + dy * dy < 81) {
				Bolt(new Vector2(boltEnds.x, boltEnds.y), new Vector2(e.z, e.w), boltStart);
				boltStart = null;
				return;
			}
			FlushBolt();
		}
		boltStart = v; boltEnds = e;
	}

	void FlushBolt() {
		if (boltStart == null) return;
		Bolt(new Vector2(boltEnds.x, boltEnds.y), new Vector2(boltEnds.z, boltEnds.w), boltStart);
		boltStart = null;
	}

	void Bolt(Vector2 from, Vector2 to, VisualState v) {
		Vector3 a = Placer.StartPoint(from.x, from.y), b = Placer.EndPoint(to.x, to.y);
		float length = (b - a).magnitude;
		if (length < 0.05f) return;
		float alpha = (v.Mul & 255) / 255f;
		uint seed = (uint)v.Id * 31u + (uint)(view.Time * 25); // a new shape 25 times a second
		int n = Mathf.Clamp((int)(length * 3) + 2, 3, 24);
		float jitter = Mathf.Min(0.16f, length * 0.12f);
		Vector3 prev = a;
		for (int i = 1; i <= n; i++) {
			Vector3 p = Vector3.Lerp(a, b, (float)i / n);
			if (i < n) p += Shift(seed, (uint)i) * jitter;
			Segment(prev, p, 0.17f, 0x8FBCFF, alpha, i);
			if (i < n && FxMath.Hash(seed, 90 + (uint)i) > 0.72f) // a side branch that dies in the air
				Segment(p, p + ((b - a) / length * 0.5f + Shift(seed, 50 + (uint)i)) * 0.35f, 0.09f, 0x8FBCFF, alpha * 0.7f, i);
			prev = p;
		}
		Spark(a, 0x9FC4FF, alpha, 0.5f); Spark(b, 0x9FC4FF, alpha, 0.7f);
		lights.Add(b, new Vector3(0.6f, 0.78f, 1), 1.3f * alpha, 6);
		if (length > 3) lights.Add((a + b) / 2, new Vector3(0.6f, 0.78f, 1), 0.8f * alpha, 5);
	}

	static Vector3 Shift(uint seed, uint i) =>
		new Vector3(FxMath.Hash(seed, i * 3) * 2 - 1, FxMath.Hash(seed, i * 3 + 1) * 2 - 1, FxMath.Hash(seed, i * 3 + 2) * 2 - 1);

	void Segment(Vector3 a, Vector3 b, float width, int rgb, float alpha, int index) {
		Vector3 d = b - a;
		float l = d.magnitude;
		if (l < 1e-3f) return;
		Vector3 mid = (a + b) / 2;
		batch.Add(FxShape.Beam, FxBlend.Additive, null, mid, FxMath.Axial(d / l, mid, view.Head), new Vector3(l * 1.03f, width, 1), FullUv,
			FxColor.Pack(rgb, alpha), p1: l, seed: index * 0.13f);
	}

	void Spark(Vector3 at, int rgb, float alpha, float size) {
		batch.Add(FxShape.Glow, FxBlend.Additive, null, at, FxMath.Face(at, view.Head), new Vector3(size, size, size), FullUv, FxColor.Pack(rgb, alpha));
	}

	void Beam(VisualState v, Vector3 color) {
		Ends(v, out var e);
		Vector3 a = Placer.EndPoint(e.x, e.y), b = Placer.EndPoint(e.z, e.w);
		// Beam.SunRay replaces the colour by a tint: mul 0, add the colour
		uint c = FxColor.OnWhite(v.Mul, v.Add, new Color32((byte)(color.x * 255), (byte)(color.y * 255), (byte)(color.z * 255), 255));
		int rgb = FxColor.Rgb(c);
		float alpha = (c & 255) / 255f, width = Mathf.Clamp(v.H * Px, 0.05f, 0.5f) * 0.6f;
		Segment(a, b, width, rgb, alpha, 0);
		Segment(a, b, width * 2.6f, rgb, alpha * 0.35f, 3);
		Spark(a, rgb, alpha, width * 2.5f); Spark(b, rgb, alpha, width * 4);
		lights.Add(b, FxColor.Vec(rgb), 1.2f * alpha, 5);
		lights.Add((a + b) / 2, FxColor.Vec(rgb), 0.8f * alpha, 5);
	}

	void Chain(VisualState v, FxTrack t) {
		var g = textures.Get(v.Frame.TexId);
		if (g == null) return;
		float a = (v.Angle - 90) * Mathf.Deg2Rad; // the link's upper side points back along the chain
		var along = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a));
		var pos = new Vector3(v.SmoothX * Px, 0.48f, -(v.SmoothY + FxPlacer.RaisePx) * Px);
		// two links for each one of the picture, at right angles to each other as in a real chain, and aslant: who is pulled
		// looks along the chain, and an upright link would be a thread seen edge-on
		var side = Vector3.Cross(along, new Vector3(0, 1, 0));
		float half = v.H * Px * 0.25f;
		Vector4 uv = Uv(g, v), edge = new Vector4(uv.z - uv.x, uv.w - uv.y, uv.x - uv.z, uv.y - uv.w) * 0.02f;
		uv += edge; // the picture beside it on the sheet is bright yellow and showed as specks at the rim
		for (int i = 0; i < 2; i++) {
			Vector3 x = (side + new Vector3(0, i == 0 ? 1 : -1, 0)) * 0.70710678f;
			batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, pos + along * (i == 0 ? -half : half), FxMath.FromBasis(x, along, Vector3.Cross(x, along)),
				new Vector3(v.W * Px * 0.4f, v.H * Px * 0.7f, 0.7f * Px), uv, v.Mul, v.Add);
		}
	}

	// ---- on and over characters

	void Slash(VisualState v, FxTrack t, float fog) {
		if (InHerosEyes(t)) return; // the hero's own wounds are felt at the edge of view instead
		var g = textures.Get(v.Frame.TexId);
		if (g == null) return;
		var pos = Placer.PlaceUpright(v, t);
		var face = FxMath.Face(pos, view.Head);
		pos = Placer.Outside(t, pos - face * new Vector3(0, 0, 0.35f), 0.02f, v.W * Px); // in front of the body
		float k = t.Id.Kind == FxKind.Surprise ? 1.3f : 1;
		batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, pos, face * FxMath.Roll(-v.Angle), new Vector3(v.W * Px * k, v.H * Px * k, 1), Uv(g, v), FxColor.ScaleAlpha(v.Mul, fog), v.Add);
	}

	void Emote(VisualState v, FxTrack t) {
		var g = textures.Get(v.Frame.TexId);
		if (g == null || InHerosEyes(t)) return;
		var pos = Placer.PlaceUpright(v, t);
		var c = Placer.Owner(t);
		if (c != null) pos.y = FxPlacer.Top(c) + (c.Hp < c.Ht || c.Shield > 0 ? 0.36f : 0.26f) + 0.02f * Mathf.Sin(view.Time * 3 + t.Seed % 7);
		pos = Placer.Outside(t, pos, 0.06f, v.W * Px); // one looks up at a giant, and his brow would hide it
		float k = Px * Readable(pos, 0.5f);
		batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, pos, FxMath.FaceYaw(pos, view.Head), new Vector3(v.W * k, v.H * k, 2 * k), Uv(g, v), v.Mul, v.Add, nearFade: false);
	}

	/// Factor that keeps something of the given height (cells) readable from afar and bearable from near.
	float Readable(Vector3 at, float height) {
		float d = Mathf.Max((at - view.Head).magnitude, 0.2f);
		return Mathf.Clamp(height, d * 0.03f, d * 0.075f) / height;
	}

	const float TextHeight = 0.42f; // cells; every part of a status line is scaled by the same factor

	void Status(VisualState v, FxTrack t) {
		Vector3 pos; float side = 0;
		if (t.Anchor == FxAnchor.Front) {
			pos = Placer.Place(v, t);
			pos = Placer.BeforeAll(pos, v.W * Px * Mathf.Min(Readable(pos, TextHeight), 0.2f));
			side = (v.SmoothX - t.GroundX) * Px;
		} else {
			pos = Placer.PlaceUpright(v, t);
			if (t.Anchor == FxAnchor.Body) {
				pos.y += 0.25f; // clear of the health bar, which is higher here than in 2D
				Vector3 near = view.Head - pos; // before the ears, the bar and the "!": in 2D words are drawn over all of them
				pos += near * Mathf.Min(0.35f / Mathf.Max(near.magnitude, 0.01f), 0.4f);
				pos = Placer.Outside(t, pos, 0.02f, v.W * Px * Readable(pos, TextHeight));
			}
			side = Placer.SideOffset(v, t);
		}
		float k = Readable(pos, TextHeight);
		if (t.Anchor == FxAnchor.Front) k = Mathf.Min(k, 0.2f); // close to the eyes
		Vector3 right = FxMath.RightAt(pos, view.Head);
		pos += right * (side * k);
		if (v.Class == VisualClass.Text) {
			uint c = v.TextRgb << 8 | v.Mul & 255;
			if (t.Id.Kind != FxKind.Text) return;
			pos += right * (BesideIcon(v) * k);
			text.Add(v.Text, pos, right, new Vector3(0, 1, 0), Mathf.Clamp(v.H * Px, 0.3f, 0.6f) * k * 1.15f,
				new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)c));
			return;
		}
		var g = textures.Get(v.Frame.TexId);
		if (g == null) return;
		batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, pos, FxMath.FaceYaw(pos, view.Head), new Vector3(v.W * Px * k * 1.15f, v.H * Px * k * 1.15f, 1), Uv(g, v), v.Mul, v.Add, nearFade: false);
	}

	/// A floating number may have an icon on its left or right, and the game tells its place as if there were none.
	float BesideIcon(VisualState v) {
		for (int i = 0; i < visuals.Count; i++) {
			var o = visuals[i];
			if (o.View is FxTrack t && t.Id.Kind == FxKind.StatusIcon && Mathf.Abs(o.Y - o.H / 2 - (v.Y - v.H / 2)) < 0.7f && Mathf.Abs(o.X - v.X) < (v.W + o.W) / 2)
				return FxMath.BesideIcon(v.X, v.W, o.X, o.W) * Px;
		}
		return 0;
	}

	void SpellIcon(VisualState v, FxTrack t) {
		var g = textures.Get(v.Frame.TexId);
		if (g == null) return;
		bool front = t.Anchor == FxAnchor.Front;
		var pos = front ? Placer.Place(v, t) : Placer.PlaceUpright(v, t);
		if (!front) pos = Placer.Outside(t, pos, 0.05f, v.W * Px);
		float k = front ? 0.17f : 1;
		var face = FxMath.Face(pos, view.Head);
		float w = v.W * Px * k;
		batch.Add(FxShape.Glow, FxBlend.Additive, null, pos + face * new Vector3(0, 0, 0.05f), face, new Vector3(w, w, w) * 2.2f, FullUv,
			FxColor.ScaleAlpha(FxColor.Pack(0xFFF2C0, 0.35f), (v.Mul & 255) / 255f), nearFade: false);
		batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, pos, face, new Vector3(w, v.H * Px * k, 1), Uv(g, v), v.Mul, v.Add, nearFade: false);
	}

	void HealthBar(VisualState v, FxTrack t) {
		if (!DrawHealthBars) return;
		var c = Placer.Owner(t);
		if (c == null || c == hero && view.FirstPerson) return;
		uint color = FxColor.OnWhite(v.Mul, v.Add, catalog.SolidColor(textures.Get(v.Frame.TexId)));
		// HealthBar.java stacks four blocks: red ground, white shield, green health, dark damage to come
		int rgb = FxColor.Rgb(color), order = rgb == 0xAA0000 ? 0 : rgb == 0xFFFFFF ? 1 : rgb == 0x00EE00 ? 2 : 3;
		var pos = Placer.PlaceUpright(v, t);
		pos.y = FxPlacer.Top(c) + 0.1f;
		var face = FxMath.FaceYaw(pos, view.Head);
		pos += face * new Vector3(Placer.SideOffset(v, t), 0, -0.004f * order);
		batch.Add(FxShape.Picture, FxBlend.Normal, Texture2D.whiteTexture, pos, face, new Vector3(v.W * Px, 0.055f, 1), FullUv, color, p0: order, nearFade: false);
	}

	void Halo(VisualState v, FxTrack t, float fog) {
		float alpha = (v.Mul & 255) / 255f * fog, size = v.W * Px;
		int rgb = FxColor.Rgb(v.Mul);
		if (t.Anchor == FxAnchor.Body) { // a lit character (TorchHalo)
			var c = Placer.Owner(t);
			if (c == null) return;
			var m = FxPlacer.Middle(c);
			lights.Add(m + new Vector3(0, 0.2f, 0), FxColor.Vec(rgb), 3 * alpha, 7);
			if (InHerosEyes(t)) return;
			var back = (m - view.Head).normalized * 0.55f; // behind the body: through its middle it would veil the far arm and leg
			if (back.y < 0) back.y = 0; // seen from above that would lead into the floor
			m += back;
			batch.Add(FxShape.Glow, FxBlend.Additive, null, m, FxMath.Face(m, view.Head), new Vector3(size, size, size) * 0.8f, FullUv, FxColor.Pack(rgb, alpha * 0.9f));
			return;
		}
		var pos = Placer.Place(v, t);
		pos += t.WallOut * (t.Anchor == FxAnchor.Wall ? 0.12f : 0);
		batch.Add(FxShape.Glow, FxBlend.Additive, null, pos, FxMath.Face(pos, view.Head), new Vector3(size, size, size) * 0.75f, FullUv, FxColor.Pack(0xFFD890, alpha * 0.8f));
		lights.Add(pos + t.WallOut * 0.2f, new Vector3(1, 0.72f, 0.4f), 2.4f * alpha, 5.5f);
	}

	void Shield(VisualState v, FxTrack t) {
		var c = Placer.Owner(t);
		if (c == null) return;
		float strength = Mathf.Clamp01(TintUtil.Add(v.Add).w / 0.33f);
		float size = Mathf.Max(v.W * Px * 1.1f, 1);
		var m = FxPlacer.Middle(c);
		if (InHerosEyes(t) && Mathf.Abs(view.Head.x - m.x) < 0.7f && Mathf.Abs(view.Head.z - m.z) < 0.7f) { // seen from inside
			size = Mathf.Max(size, 1.15f); strength *= 0.6f;
			m = view.Head; // beside its middle one looks along its skin, which then veils the whole room
		}
		else size = Mathf.Max(size, 2 * Placer.Round(c, m) + 0.1f); // round the whole body, which in first person may be larger than its picture
		batch.Add(FxShape.Bubble, FxBlend.Additive, null, m, FxMath.Yaw(view.Time * 12 % 360), new Vector3(size, size * 1.05f, size), FullUv,
			FxColor.Pack(0xBBAACC, 0.75f * strength), nearFade: false);
	}

	// ---- items and other pictures

	void Item(VisualState v, FxTrack t, float fog) {
		if (v.Layer == VisualLayer.Heap && !DrawHeaps) return;
		if (t.Samples == 0 && t.Age < 0.05f) return; // thrown or not? known with the next tick
		var g = textures.Get(v.Frame.TexId);
		if (g == null) return;
		uint mul = FxColor.ScaleAlpha(v.Mul, fog);
		var size = new Vector3(v.W * Px, v.H * Px, 1.8f * Px);
		if (t.Style == MotionStyle.Projectile) {
			var p = Placer.Place(v, t);
			var uv = g.UvRect(v.Frame); // the 2D flip only served the 2D angle
			batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, p, FxPlacer.Flight(t, p, view.Head), size * FlightSize(p), uv, mul, v.Add, nearFade: t.FromHero);
			Shadow(p, 0.45f, 0.4f * fog);
			return;
		}
		bool front = t.Anchor == FxAnchor.Front;
		if (!front && v.Has(VisualFlags.FollowsChar) && InHerosEyes(t)) return;
		var pos = front ? Placer.Place(v, t) : Placer.PlaceUpright(v, t);
		if (!front) pos = Placer.Outside(t, pos + FxMath.RightAt(pos, view.Head) * Placer.SideOffset(v, t), 0.06f, v.W * Px);
		batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, pos, FxMath.FaceYaw(pos, view.Head) * FxMath.Yaw(20 * Mathf.Sin(view.Time * 2)) * FxMath.Roll(-v.Angle),
			size * (front ? 0.2f : 0.9f), Uv(g, v), mul, v.Add, nearFade: !front);
	}

	/// Near the eyes a thing in the air would cover the enemy it is thrown at.
	float FlightSize(Vector3 at) => view.FirstPerson ? 0.5f * Mathf.Clamp((at - view.Head).magnitude / 1.5f, 0.4f, 1) : 0.8f;

	void Generic(VisualState v, FxTrack t, float fog) {
		if (v.Layer == VisualLayer.Heap && !DrawHeaps) return;
		if (t.Style == MotionStyle.Projectile) { Item(v, t, fog); return; }
		var g = textures.Get(v.Frame.TexId);
		if (g == null || InHerosEyes(t) && t.Anchor == FxAnchor.Body) return;
		if (v.W > 12 && t.Owner < 0 && g.Path != "environment/terrain_features.png" &&
			(v.Layer == VisualLayer.LevelVisual || v.Layer == VisualLayer.LevelWallVisual)) { Tile(v, t, g, fog); return; }
		var pos = Placer.PlaceUpright(v, t);
		var face = FxMath.FaceYaw(pos, view.Head);
		pos = Placer.Outside(t, pos + face * new Vector3(Placer.SideOffset(v, t), 0, 0), 0.05f, v.W * Px);
		uint mul = FxColor.ScaleAlpha(v.Mul, fog);
		var size = new Vector3(v.W * Px, v.H * Px, 1.6f * Px);
		if (v.Has(VisualFlags.Additive)) batch.Add(FxShape.Picture, FxBlend.Additive, g.Tex, pos, face * FxMath.Roll(-v.Angle), size, Uv(g, v), mul, v.Add);
		else batch.Add(FxShape.Cutout, FxBlend.Opaque, g.Tex, pos, face * FxMath.Roll(-v.Angle), size, Uv(g, v), mul, v.Add);
	}

	/// A tile that fades over to a new look: part of the floor or of a wall, not a thing that stands there.
	void Tile(VisualState v, FxTrack t, GameTexture g, float fog) {
		uint mul = FxColor.ScaleAlpha(v.Mul, fog);
		if (t.Anchor == FxAnchor.Wall) {
			var pos = new Vector3(t.GroundX * Px, Coords.WallHeight / 2, -t.GroundY * Px) - t.WallOut * 0.03f;
			batch.Add(FxShape.Picture, BlendOf(v), g.Tex, pos, FxMath.FaceYaw(pos, pos + t.WallOut), new Vector3(v.W * Px, Coords.WallHeight, 1), Uv(g, v), mul, v.Add, nearFade: false);
		} else
			batch.Add(FxShape.Picture, BlendOf(v), g.Tex, new Vector3(v.SmoothX * Px, 0.028f, -v.SmoothY * Px), FxMath.Flat, new Vector3(v.W * Px, v.H * Px, 1), Uv(g, v), mul, v.Add, nearFade: false);
	}

	public void Shadow(Vector3 over, float size, float alpha) {
		int cell = Coords.LocalToCell(over, level);
		if (cell < 0 || level.Terrain[cell] == Terrain.CHASM || Terrain.IsWall(level.Terrain[cell])) return;
		over.y = 0.025f;
		batch.Add(FxShape.Glow, FxBlend.Normal, null, over, FxMath.Flat, new Vector3(size, size, 1), FullUv, FxColor.Pack(0, alpha), nearFade: false);
	}

	// ---- cells in danger

	void MarkTargets(List<VisualState> list) {
		Targets.Clear();
		if (level == null) return;
		if (targeted.Length < level.Length) targeted = new int[level.Length];
		for (int i = 0; i < list.Count; i++) {
			var v = list[i];
			if (v.Layer != VisualLayer.TargetedCell) continue;
			int cell = Coords.LocalToCell(new Vector3(v.X * Px, 0, -v.Y * Px), level);
			if (cell < 0) continue;
			targeted[cell] = frame;
			Targets.Add(cell);
			if (hero != null && hero.Cell == cell) HeroTargeted = true;
		}
	}

	bool TargetedAt(int x, int y) => level.Inside(x, y) && targeted[level.Cell(x, y)] == frame;

	/// A cell that is about to be struck must be noticed from every side and at every distance, also when only the floor
	/// at one's feet is in view: a glowing tile with the game's own crosshair, and walls of light round the whole area.
	void Target(VisualState v, FxTrack t) {
		var g = textures.Get(v.Frame.TexId);
		int rgb = FxColor.Rgb(v.Mul);
		float alpha = (v.Mul & 255) / 255f, size = v.W * Px;
		if (v.Layer != VisualLayer.TargetedCell) { // the auto-aim crosshair on an enemy
			if (g == null) return;
			var c = Placer.Owner(t);
			var at = c != null ? FxPlacer.Middle(c) : new Vector3(v.SmoothX * Px, 0.5f, -(v.SmoothY + FxPlacer.RaisePx) * Px);
			var face = FxMath.Face(at, view.Head);
			batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, Placer.Outside(t, at - face * new Vector3(0, 0, 0.45f), 0.02f, size), face, new Vector3(size, size, 1) * 0.9f, Uv(g, v), v.Mul, v.Add, nearFade: false);
			at.y = 0.03f;
			batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, at, FxMath.Flat, new Vector3(size, size, 1) * 1.1f, Uv(g, v), v.Mul, v.Add, nearFade: false);
			return;
		}
		if (level == null) return;
		var pos = new Vector3(v.SmoothX * Px, 0.035f, -v.SmoothY * Px);
		int cell = Coords.LocalToCell(pos, level);
		if (cell < 0) return;
		int cx = cell % level.Width, cy = cell / level.Width;
		float pulse = 0.75f + 0.25f * Mathf.Sin(view.Time * 7);
		batch.Add(FxShape.Picture, FxBlend.Normal, Texture2D.whiteTexture, pos, FxMath.Flat, new Vector3(0.97f, 0.97f, 1), FullUv, FxColor.Pack(rgb, 0.42f * pulse * alpha), nearFade: false);
		if (g != null) {
			pos.y = 0.05f;
			batch.Add(FxShape.Picture, FxBlend.Normal, g.Tex, pos, FxMath.Flat, new Vector3(size, size, 1) * 0.95f, Uv(g, v), v.Mul, v.Add, nearFade: false);
		}
		float height = view.FirstPerson ? 0.75f : 0.6f;
		uint wall = FxColor.Pack(rgb, 0.85f * alpha);
		if (!TargetedAt(cx, cy + 1)) Curtain(new Vector3(cx + 0.5f, 0, -(cy + 1)), 0, height, wall);
		if (!TargetedAt(cx, cy - 1)) Curtain(new Vector3(cx + 0.5f, 0, -cy), 0, height, wall);
		if (!TargetedAt(cx - 1, cy)) Curtain(new Vector3(cx, 0, -(cy + 0.5f)), 90, height, wall);
		if (!TargetedAt(cx + 1, cy)) Curtain(new Vector3(cx + 1, 0, -(cy + 0.5f)), 90, height, wall);
		lights.Add(pos + new Vector3(0, 0.3f, 0), new Vector3(1, 0.2f, 0.15f), 0.35f * alpha, 3);
	}

	void Curtain(Vector3 foot, float yaw, float height, uint color) {
		foot.y = height / 2 + 0.02f;
		batch.Add(FxShape.Curtain, FxBlend.Additive, null, foot, FxMath.Yaw(yaw), new Vector3(1, height, 1), FullUv, color, nearFade: false);
	}

	// ---- polygons

	void Polygon(VisualState v, FxTrack t, float fog) {
		if (v.VertexCount < 3) return;
		var mesh = v.Has(VisualFlags.Additive) ? brightPolygons : polygons;
		var c = Placer.Owner(t);
		bool own = c != null && c == hero && view.FirstPerson;
		if (own || c == null) { // on the floor: rays round the hero's feet, or over a place
			Placer.PlaceUpright(v, t);
			if (own) fog *= 0.1f; // a hint of the aura: seen from inside, its rays would lie over floor and enemies like a solid thing
			Fan(mesh, v, own ? new Vector3(t.GroundX * Px, 0.04f, -t.GroundY * Px) : new Vector3(v.SmoothX * Px, 0.04f, -v.SmoothY * Px),
				new Vector3(1, 0, 0), new Vector3(0, 0, 1), fog);
			return;
		}
		var at = c != null ? FxPlacer.Middle(c) : new Vector3(v.SmoothX * Px, 0.5f, -v.SmoothY * Px);
		var face = FxMath.Face(at, view.Head);
		Fan(mesh, v, at + face * new Vector3(0, 0, 0.3f), face * new Vector3(1, 0, 0), face * new Vector3(0, 1, 0), fog);
		uint first = v.VertexColors[0];
		lights.Add(at, FxColor.Vec(FxColor.Rgb(first)), 0.7f * fog * (first & 255) / 255f, 4);
	}

	static Color32 Unpack(uint c, float fog) => new Color32((byte)(c >> 24), (byte)(c >> 16), (byte)(c >> 8), (byte)((c & 255) * fog));

	static FxQuadMesh.Vertex Corner(VisualState v, int i, Vector3 at, Vector3 x, Vector3 y, float fog) {
		Vector2 p = v.Vertices[i], c = v.Vertices[0];
		return new FxQuadMesh.Vertex { P = at + x * ((p.x - c.x) * Px) - y * ((p.y - c.y) * Px), C = Unpack(v.VertexColors[i], fog) };
	}

	/// A triangle fan round vertex 0. The rays of a flare are apart from each other because the outline returns to the
	/// middle between them; those triangles have no area and are left out.
	static void Fan(FxQuadMesh mesh, VisualState v, Vector3 at, Vector3 x, Vector3 y, float fog) {
		var centre = Corner(v, 0, at, x, y, fog);
		for (int i = 1; i + 1 < v.VertexCount; i++) {
			Vector2 c = v.Vertices[0], p = v.Vertices[i] - c, q = v.Vertices[i + 1] - c;
			if (Mathf.Abs(p.x * q.y - p.y * q.x) < 0.01f) continue;
			var b = Corner(v, i + 1, at, x, y, fog);
			mesh.Add(centre, Corner(v, i, at, x, y, fog), b, b);
		}
	}
}
}
