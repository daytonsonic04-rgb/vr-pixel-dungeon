// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.App;
using SPDVR.Net;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Actors {

/// What a solid is made of.
public enum Matter : byte {
	Solid,
	/// See-through: invisible, fading.
	Ghost,
	/// Drawn by adding light (GhostSprite, the light ally).
	Light
}

/// A texture of the game as a source of sprite frames, and the materials that all solids made from it share.
public sealed class GameSheet : ISpriteSheet {
	public readonly GameTexture Texture;
	/// "rat" for sprites/rat.png; the looks are listed under it.
	public readonly string Key;
	Color32[] buffer = new Color32[256];
	static readonly int IdMap = Shader.PropertyToID("_BaseMap");
	Material body, ghost, light;
	readonly Material[][] sets = new Material[6][], moving = new Material[6][];
	Material body2, ghost2, light2;
	Texture map;

	public GameSheet(GameTexture t) { Texture = t; Key = SpriteLooks.Key(t.Path); }
	public int Width => Texture.Width;
	public int Height => Texture.Height;
	public int Version => Texture.Version;

	/// The materials for the submeshes of a solid; soft: it has a second one of translucent pixels.
	/// parts: its moving parts are posed by _Parts.
	public Material[] Materials(Matter m, bool soft, bool parts = false) {
		if (body == null) {
			body = App.Materials.Create("SPDVR/Actors/Body");
			body.enableInstancing = true; // equal solids become one draw call; needs one material and property blocks
			ghost = App.Materials.Create("SPDVR/Actors/Ghost");
			light = App.Materials.Create("SPDVR/Actors/Ghost");
			light.SetFloat("_Additive", 1);
			// the sad ghost's black eyes and mouth cover what is behind them (see Ghost.shader); other figures of light only add
			if (Key == "ghost") light.SetFloat("_SrcBlend", (float)BlendMode.One); else light.SetFloat("_DstBlend", (float)BlendMode.One);
			sets[0] = new[] { body }; sets[1] = new[] { body, ghost }; sets[2] = new[] { ghost }; sets[3] = new[] { ghost, ghost };
			sets[4] = new[] { light }; sets[5] = new[] { light, light };
			body2 = Moving(body); ghost2 = Moving(ghost); light2 = Moving(light);
			moving[0] = new[] { body2 }; moving[1] = new[] { body2, ghost2 }; moving[2] = new[] { ghost2 }; moving[3] = new[] { ghost2, ghost2 };
			moving[4] = new[] { light2 }; moving[5] = new[] { light2, light2 };
		}
		if (map != Texture.Tex) {
			map = Texture.Tex;
			body.SetTexture(IdMap, map); ghost.SetTexture(IdMap, map); light.SetTexture(IdMap, map);
			body2.SetTexture(IdMap, map); ghost2.SetTexture(IdMap, map); light2.SetTexture(IdMap, map);
		}
		return (parts ? moving : sets)[(int)m * 2 + (soft ? 1 : 0)];
	}
	static Material Moving(Material m) { var k = new Material(m) { enableInstancing = false }; k.EnableKeyword("_PARTS"); return k; }

	internal void Dispose() { ActorBody.Kill(body); ActorBody.Kill(ghost); ActorBody.Kill(light); ActorBody.Kill(body2); ActorBody.Kill(ghost2); ActorBody.Kill(light2); body = ghost = light = body2 = ghost2 = light2 = null; map = null; }

	public void CopyFrame(int x, int y, int w, int h, byte[] dst) {
		int n = w * h;
		if (Texture.Tex == null) { System.Array.Clear(dst, 0, n * 4); return; }
		if (buffer.Length < n) buffer = new Color32[n];
		Texture.CopyFrame(new TexFrame { X = (short)x, Y = (short)y, W = (short)w, H = (short)h }, buffer);
		for (int i = 0; i < n; i++) { var c = buffer[i]; dst[i * 4] = c.r; dst[i * 4 + 1] = c.g; dst[i * 4 + 2] = c.b; dst[i * 4 + 3] = c.a; }
	}
}

/// What all views share: the solids, the sheets and spare bodies.
public sealed class ActorAssets {
	public readonly SpriteMeshCache Meshes = new SpriteMeshCache();
	public Transform Parent;
	readonly Dictionary<GameTexture, GameSheet> sheets = new Dictionary<GameTexture, GameSheet>();
	readonly List<GameSheet> old = new List<GameSheet>();
	readonly Stack<ActorBody> spare = new Stack<ActorBody>();

	public GameSheet Sheet(GameTexture t) {
		if (t == null) return null;
		if (!sheets.TryGetValue(t, out var s)) sheets.Add(t, s = new GameSheet(t));
		return s;
	}

	public ActorBody Take(string name) {
		var b = spare.Count > 0 ? spare.Pop() : new ActorBody(this);
		if (b.Object.transform.parent != Parent) b.Object.transform.SetParent(Parent, false);
#if UNITY_EDITOR
		b.Object.name = name;
#endif
		return b;
	}

	public void Give(ActorBody b) { if (b == null) return; b.Clear(); spare.Push(b); }

	/// After the connection was reset, textures the game made itself are gone. What is held in the hands shows its last frame
	/// a moment longer, so the materials live until the next time.
	public void ForgetSheets() {
		DropOld();
		old.AddRange(sheets.Values);
		sheets.Clear();
	}
	void DropOld() { foreach (var s in old) s.Dispose(); old.Clear(); }

	public void Dispose() {
		while (spare.Count > 0) spare.Pop().Destroy();
		ForgetSheets(); DropOld();
		Meshes.Dispose();
	}
}

/// One solid in the scene: shows a frame of a sheet with the colours the game gives it. Holds its last frame until the
/// next one is built, so nothing blinks.
public sealed class ActorBody {
	static readonly int IdMul = Shader.PropertyToID("_Mul"), IdAdd = Shader.PropertyToID("_Add"),
		IdRim = Shader.PropertyToID("_Rim"), IdGlow = Shader.PropertyToID("_Glow"), IdAway = Shader.PropertyToID("_Away"), IdFog = Shader.PropertyToID("_Fog"), IdParts = Shader.PropertyToID("_Parts");

	public readonly GameObject Object;
	public readonly Transform T;
	readonly ActorAssets assets;
	readonly MeshFilter filter;
	readonly MeshRenderer renderer;
	readonly MaterialPropertyBlock props = new MaterialPropertyBlock();

	GameSheet sheet, shownSheet;
	SpriteMesh shown, wanted;
	// Asked for before 'wanted' and not built yet either. A run changes its picture faster than a slow machine builds them: if each were given up
	// for the next, nothing would be seen until the last one is there.
	SpriteMesh older; GameSheet olderSheet;
	TexFrame frame; ExtrudeOptions options;
	int version;
	Material[] current;
	Color mul; Vector4 add; Color rim; float glow, away, fog;
	bool looksSet, poseSet;
	int order;

	/// False until the first frame is there; also for frames without a visible pixel.
	public bool HasMesh => shown != null && shown.Mesh != null;
	public Bounds Bounds => HasMesh ? shown.Mesh.bounds : default;
	public int Triangles => HasMesh ? shown.Triangles : 0;
	public bool Visible { get; private set; }
	public Matter Matter { get; private set; }
	/// Equal solids of this kind are drawn together.
	public bool Shared => Matter == Matter.Solid && HasMesh && !shown.Soft && shown.Rig == null;
	/// The moving parts of what is shown now; null: a still.
	public Rig Rig => HasMesh ? shown.Rig : null;
	Vector4[] parts, held;
	/// The pose it was given last, 3 rows per part; null: a still.
	internal Vector4[] Posed => Rig != null && poseSet ? parts : null;
	internal SpriteMesh Shown => shown;

	internal ActorBody(ActorAssets assets) {
		this.assets = assets;
		Object = new GameObject("Actor");
		T = Object.transform;
		filter = Object.AddComponent<MeshFilter>();
		renderer = Object.AddComponent<MeshRenderer>();
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.receiveShadows = false;
		renderer.lightProbeUsage = LightProbeUsage.Off;
		renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
		renderer.enabled = false;
	}

	/// ahead: also build the frames next to it, which the animation will need. True if the frame differs from the last call's.
	public bool SetFrame(GameSheet s, in TexFrame f, in ExtrudeOptions o, bool ahead) {
		if (s == sheet && f.Equals(frame) && o.Equals(options) && version == s.Version) { Swap(); return false; }
		bool row = ahead && (s != sheet || f.Y != frame.Y || f.W != frame.W || version != s.Version
			|| o.Solid != options.Solid && o.Solid != null && options.Solid != null); // lost its armour
		if (wanted != null && wanted != shown) { if (older == null && !wanted.Ready) { older = wanted; olderSheet = sheet; } else assets.Meshes.Release(wanted); }
		sheet = s; frame = f; options = o; version = s.Version;
		wanted = assets.Meshes.Acquire(s, f.X, f.Y, f.W, f.H, o);
		if (wanted == shown) assets.Meshes.Release(wanted); // held once already
		if (row && f.W > 0) {
			foreach (int column in BuildOrder.Of(s.Key)) Ahead(s, f, o, f.X % f.W + column * f.W, Need.Soon);
			for (int x = f.X % f.W; x + f.W <= s.Width; x += f.W) Ahead(s, f, o, x, Need.Perhaps);
		}
		Swap();
		return true;
	}

	/// The frame at x in the same row, and the body that is posed while the game shows it.
	void Ahead(GameSheet s, in TexFrame f, in ExtrudeOptions o, int x, Need need) {
		if (x + f.W > s.Width) return;
		var look = SpriteLooks.Char(s.Key, x, f.Y, f.W, f.H);
		bool bare = look.Bare != null && o.Solid == look.Bare;
		if (bare) look.Extrude.Solid = look.Bare;
		assets.Meshes.Ahead(s, x, f.Y, f.W, f.H, look.Extrude, need);
		if (look.Moves == null) return;
		look.Extrude.Rigged = true; // the one that is posed
		assets.Meshes.Ahead(s, look.RestX, look.RestY, f.W, f.H, look.Extrude, need);
		if (bare || look.Bare == null) return;
		// it may lose its armour at any moment
		look.Extrude.Solid = look.Bare; assets.Meshes.Ahead(s, look.RestX, look.RestY, f.W, f.H, look.Extrude, need);
		look.Extrude.Solid = look.Shards; assets.Meshes.Ahead(s, look.RestX, look.RestY, f.W, f.H, look.Extrude, need);
	}

	/// Shows the last call's frame as soon as it is built.
	internal void Update() => Swap();

	void Swap() {
		if (wanted == null) return;
		if (wanted == shown || wanted.Ready) { DropOlder(); if (wanted != shown) Take(wanted, sheet); return; }
		if (older == null || !older.Ready) return;
		if (older == shown || older.Mesh == null) { DropOlder(); return; }
		var m = older; older = null; Take(m, olderSheet);
	}

	void DropOlder() { if (older != null) assets.Meshes.Release(older); older = null; olderSheet = null; }

	void Take(SpriteMesh m, GameSheet s) {
		if (shown != null) assets.Meshes.Release(shown);
		shown = m;
		shownSheet = s;
		filter.sharedMesh = shown.Mesh;
		// limbs reach out of the resting body
		if (shown.Rig != null) { var b = shown.Mesh.bounds; b.Expand(2); renderer.localBounds = b; } else renderer.ResetLocalBounds();
	}

	/// mul and add as the 2D game uses them, gamma. rim: gamma colour, a = strength. fog: 1 lit .. 0 hidden.
	/// additive: drawn by adding light, as the 2D game does with ghosts.
	public void SetLook(Color mul, Vector4 add, Color rim, float glow, bool away, float fog, bool additive = false) {
		float back = away ? 1 : 0;
		// a still that kept the pose of before would not be joined with its equals
		if (poseSet && Rig == null) { props.Clear(); poseSet = looksSet = false; }
		if (!looksSet || mul != this.mul || add != this.add || rim != this.rim || glow != this.glow || back != this.away || fog != this.fog) {
			looksSet = true;
			this.mul = mul; this.add = add; this.rim = rim; this.glow = glow; this.away = back; this.fog = fog;
			props.SetVector(IdMul, mul); props.SetVector(IdAdd, add); props.SetVector(IdRim, rim);
			props.SetFloat(IdGlow, glow); props.SetFloat(IdAway, back); props.SetFloat(IdFog, fog);
			renderer.SetPropertyBlock(props);
		}
		if (!HasMesh) return;
		Matter = additive ? Matter.Light : mul.a + add.w < 0.99f ? Matter.Ghost : Matter.Solid;
		var want = shownSheet.Materials(Matter, shown.Soft, shown.Rig != null);
		if (want != current) renderer.sharedMaterials = current = want;
		// Instancing joins only neighbours in the drawing order, so equal solids get the same place in it. Translucent ones
		// must stay sorted by distance.
		int order = Shared ? shown.Id : 0;
		if (order != this.order) renderer.sortingOrder = this.order = order;
	}

	/// Call before SetLook, with the pose for Rig. hold: how much of the pose kept by HoldPose is still left, 0..1.
	public void SetPose(Poser p, float hold = 0) {
		parts ??= new Vector4[Rig.Most * 3];
		int n = p.Rig.Count * 3; var o = p.Out;
		for (int i = 0; i < n; i++) parts[i] = new Vector4(o[i * 4], o[i * 4 + 1], o[i * 4 + 2], o[i * 4 + 3]);
		if (hold > 0 && held != null) for (int i = 0; i < p.Rig.Count; i++) { ref var r = ref p.Rig.Bones[i].Rest; PoseBlend.Part(parts, held, i * 3, new Vector3(r.X / 16, r.Y / 16, -r.Z / 16), hold); }
		props.SetVectorArray(IdParts, parts);
		poseSet = true; looksSet = false;
	}

	/// Keeps the present pose, to pass from it into the next one.
	public void HoldPose() {
		if (parts == null) return;
		held ??= new Vector4[parts.Length];
		System.Array.Copy(parts, held, parts.Length);
	}

	public void Show(bool visible) {
		visible &= HasMesh && fog > 0.02f && mul.a + add.w > 0.01f;
		if (visible == Visible) return;
		renderer.enabled = Visible = visible;
	}

	internal void Clear() {
		if (renderer != null) Show(false); // the hand or world it was in may be gone already
		if (wanted != null && wanted != shown) assets.Meshes.Release(wanted);
		if (shown != null) assets.Meshes.Release(shown);
		DropOlder();
		wanted = shown = null;
		sheet = shownSheet = null; frame = default; options = default; current = null; looksSet = false; Matter = Matter.Solid;
		if (filter != null) filter.sharedMesh = null;
	}

	internal void Destroy() {
		Clear();
		Kill(Object);
	}
	internal static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
}

/// Between two poses of a part. The way between two turns is a turn: going straight from matrix to matrix a part that has to turn far
/// would shrink on the way, to nothing for half a turn.
public static class PoseBlend {
	/// to, from: three rows for each part; the result is in to. pivot: of the part at rest, which goes straight. hold: how much of from is left, 0..1.
	public static void Part(Vector4[] to, Vector4[] from, int at, Vector3 pivot, float hold) {
		Vector4 a0 = to[at], a1 = to[at + 1], a2 = to[at + 2], b0 = from[at], b1 = from[at + 1], b2 = from[at + 2];
		Split(a0, a1, a2, out var qa, out var sa, out var ka); Split(b0, b1, b2, out var qb, out var sb, out var kb);
		float l = Quaternion.Dot(qa, qb) < 0 ? -hold : hold, k = 1 - hold;
		float x = qa.x * k + qb.x * l, y = qa.y * k + qb.y * l, z = qa.z * k + qb.z * l, w = qa.w * k + qb.w * l, m = 1 / Mathf.Sqrt(x * x + y * y + z * z + w * w);
		var q = new Quaternion(x * m, y * m, z * m, w * m);
		Vector3 s = sa * k + sb * hold, t = ka * k + kb * hold;
		Vector3 ex = q * Vector3.right, ey = q * Vector3.up, ez = q * Vector3.forward;
		Vector3 c0 = ex * s.x, c1 = ex * t.x + ey * s.y, c2 = ex * t.y + ey * t.z + ez * s.z;
		Vector4 p = new Vector4(pivot.x, pivot.y, pivot.z, 1);
		Vector3 place = new Vector3(Vector4.Dot(a0, p), Vector4.Dot(a1, p), Vector4.Dot(a2, p)) * k + new Vector3(Vector4.Dot(b0, p), Vector4.Dot(b1, p), Vector4.Dot(b2, p)) * hold;
		place -= c0 * pivot.x + c1 * pivot.y + c2 * pivot.z;
		to[at] = new Vector4(c0.x, c1.x, c2.x, place.x); to[at + 1] = new Vector4(c0.y, c1.y, c2.y, place.y); to[at + 2] = new Vector4(c0.z, c1.z, c2.z, place.z);
	}

	/// Into a turn, the lengths of the axes, and how far they lean (y to x, z to x, z to y).
	static void Split(Vector4 r0, Vector4 r1, Vector4 r2, out Quaternion turn, out Vector3 size, out Vector3 lean) {
		Vector3 x = new Vector3(r0.x, r1.x, r2.x), y = new Vector3(r0.y, r1.y, r2.y), z = new Vector3(r0.z, r1.z, r2.z);
		size.x = Mathf.Max(1e-6f, Mathf.Sqrt(Vector3.Dot(x, x))); x /= size.x;
		lean.x = Vector3.Dot(x, y); y -= x * lean.x;
		size.y = Mathf.Max(1e-6f, Mathf.Sqrt(Vector3.Dot(y, y))); y /= size.y;
		lean.y = Vector3.Dot(x, z); lean.z = Vector3.Dot(y, z);
		var n = Vector3.Cross(x, y); size.z = Vector3.Dot(n, z); // below 0 if it is mirrored
		turn = Fx.FxMath.FromBasis(x, y, n);
	}
}
}
