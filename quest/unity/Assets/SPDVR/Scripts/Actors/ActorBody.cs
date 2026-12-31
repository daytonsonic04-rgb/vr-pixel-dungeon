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
	readonly Material[][] sets = new Material[6][];
	Texture map;

	public GameSheet(GameTexture t) { Texture = t; Key = SpriteLooks.Key(t.Path); }
	public int Width => Texture.Width;
	public int Height => Texture.Height;
	public int Version => Texture.Version;

	/// The materials for the submeshes of a solid; soft: it has a second one of translucent pixels.
	public Material[] Materials(Matter m, bool soft) {
		if (body == null) {
			body = App.Materials.Create("SPDVR/Actors/Body");
			body.enableInstancing = true; // equal solids become one draw call; needs one material and property blocks
			ghost = App.Materials.Create("SPDVR/Actors/Ghost");
			light = App.Materials.Create("SPDVR/Actors/Ghost");
			light.SetFloat("_DstBlend", (float)BlendMode.One); light.SetFloat("_Additive", 1);
			sets[0] = new[] { body }; sets[1] = new[] { body, ghost }; sets[2] = new[] { ghost }; sets[3] = new[] { ghost, ghost };
			sets[4] = new[] { light }; sets[5] = new[] { light, light };
		}
		if (map != Texture.Tex) {
			map = Texture.Tex;
			body.SetTexture(IdMap, map); ghost.SetTexture(IdMap, map); light.SetTexture(IdMap, map);
		}
		return sets[(int)m * 2 + (soft ? 1 : 0)];
	}

	internal void Dispose() { ActorBody.Kill(body); ActorBody.Kill(ghost); ActorBody.Kill(light); body = ghost = light = null; map = null; }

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
		IdRim = Shader.PropertyToID("_Rim"), IdGlow = Shader.PropertyToID("_Glow"), IdAway = Shader.PropertyToID("_Away"), IdFog = Shader.PropertyToID("_Fog");

	public readonly GameObject Object;
	public readonly Transform T;
	readonly ActorAssets assets;
	readonly MeshFilter filter;
	readonly MeshRenderer renderer;
	readonly MaterialPropertyBlock props = new MaterialPropertyBlock();

	GameSheet sheet, shownSheet;
	SpriteMesh shown, wanted;
	TexFrame frame;
	int version;
	Material[] current;
	Color mul; Vector4 add; Color rim; float glow, away, fog;
	bool looksSet;
	int order;

	/// False until the first frame is there; also for frames without a visible pixel.
	public bool HasMesh => shown != null && shown.Mesh != null;
	public Bounds Bounds => HasMesh ? shown.Mesh.bounds : default;
	public int Triangles => HasMesh ? shown.Triangles : 0;
	public bool Visible { get; private set; }
	public Matter Matter { get; private set; }
	/// Equal solids of this kind are drawn together.
	public bool Shared => Matter == Matter.Solid && HasMesh && !shown.Soft;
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
		if (s == sheet && f.Equals(frame) && version == s.Version) { Swap(); return false; }
		bool row = ahead && (s != sheet || f.Y != frame.Y || f.W != frame.W || version != s.Version);
		sheet = s; frame = f; version = s.Version;
		if (wanted != null && wanted != shown) assets.Meshes.Release(wanted);
		wanted = assets.Meshes.Acquire(s, f.X, f.Y, f.W, f.H, o);
		if (wanted == shown) assets.Meshes.Release(wanted); // held once already
		if (row && f.W > 0) for (int x = f.X % f.W; x + f.W <= s.Width; x += f.W)
			if (x != f.X) assets.Meshes.Ahead(s, x, f.Y, f.W, f.H, SpriteLooks.Char(s.Key, x, f.Y, f.W, f.H).Extrude);
		Swap();
		return true;
	}

	void Swap() {
		if (wanted == null || wanted == shown || !wanted.Ready) return;
		if (shown != null) assets.Meshes.Release(shown);
		shown = wanted;
		shownSheet = sheet;
		filter.sharedMesh = shown.Mesh;
	}

	/// mul and add as the 2D game uses them, gamma. rim: gamma colour, a = strength. fog: 1 lit .. 0 hidden.
	/// additive: drawn by adding light, as the 2D game does with ghosts.
	public void SetLook(Color mul, Vector4 add, Color rim, float glow, bool away, float fog, bool additive = false) {
		float back = away ? 1 : 0;
		if (!looksSet || mul != this.mul || add != this.add || rim != this.rim || glow != this.glow || back != this.away || fog != this.fog) {
			looksSet = true;
			this.mul = mul; this.add = add; this.rim = rim; this.glow = glow; this.away = back; this.fog = fog;
			props.SetVector(IdMul, mul); props.SetVector(IdAdd, add); props.SetVector(IdRim, rim);
			props.SetFloat(IdGlow, glow); props.SetFloat(IdAway, back); props.SetFloat(IdFog, fog);
			renderer.SetPropertyBlock(props);
		}
		if (!HasMesh) return;
		Matter = additive ? Matter.Light : mul.a + add.w < 0.99f ? Matter.Ghost : Matter.Solid;
		var want = shownSheet.Materials(Matter, shown.Soft);
		if (want != current) renderer.sharedMaterials = current = want;
		// Instancing joins only neighbours in the drawing order, so equal solids get the same place in it. Translucent ones
		// must stay sorted by distance.
		int order = Shared ? shown.Id : 0;
		if (order != this.order) renderer.sortingOrder = this.order = order;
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
		wanted = shown = null;
		sheet = shownSheet = null; frame = default; current = null; looksSet = false; Matter = Matter.Solid;
		if (filter != null) filter.sharedMesh = null;
	}

	internal void Destroy() {
		Clear();
		Kill(Object);
	}
	internal static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
}
}
