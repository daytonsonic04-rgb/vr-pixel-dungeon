// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Fx {

/// One instance as the shader reads it (FxInstanced.shader). World space.
[StructLayout(LayoutKind.Sequential)]
public struct FxInstance {
	public Vector4 Position;  // xyz, w = seed 0..1
	public Quaternion Rotation;
	public Vector4 Size;      // xyz in metres, w = near fade: 1 on, 0 off
	public Vector4 Uv;        // xMin, yMin, xMax, yMax
	public uint Mul, Add;     // RGBA; Add is biased by 128
	public float P0, P1;      // depends on the shape
	public const int Stride = 80;
}

/// How an instance is shaded; each value is a keyword of FxInstanced.shader.
public enum FxShape : byte { Picture, Solid, Cutout, Glow, Puff, Bubble, Beam, Curtain, Ring }
public enum FxBlend : byte { Normal, Additive, Opaque }

/// Collects instances by look and draws each group with one instanced call. The arrays grow to the largest frame and
/// are kept, so a steady scene allocates nothing.
public sealed class FxBatcher : IDisposable {
	struct Key : IEquatable<Key> {
		public FxShape Shape; public FxBlend Blend; public Texture Tex;
		public bool Equals(Key o) => Shape == o.Shape && Blend == o.Blend && ReferenceEquals(Tex, o.Tex);
		public override bool Equals(object o) => o is Key k && Equals(k);
		public override int GetHashCode() => ((int)Shape * 31 + (int)Blend) * 397 ^ (ReferenceEquals(Tex, null) ? 0 : RuntimeHash(Tex));
		static int RuntimeHash(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
	}

	sealed class Batch {
		public Key Key;
		public Mesh Mesh;
		public Material Material;
		public MaterialPropertyBlock Props;
		public FxInstance[] Items = new FxInstance[64];
		public int Count, Idle;
	}

	const int IdleFrames = 1800; // a look that was not used for this long gives its material back
	public const int Capacity = 6000;

	static readonly string[] Keywords = { "_FX_PICTURE", "_FX_SOLID", "_FX_CUTOUT", "_FX_GLOW", "_FX_PUFF", "_FX_BUBBLE", "_FX_BEAM", "_FX_CURTAIN", "_FX_RING" };
	static readonly int IdBuffer = Shader.PropertyToID("_FxInstances"), IdBase = Shader.PropertyToID("_FxBase"),
		IdTex = Shader.PropertyToID("_MainTex"), IdSrc = Shader.PropertyToID("_SrcBlend"), IdDst = Shader.PropertyToID("_DstBlend"),
		IdZWrite = Shader.PropertyToID("_ZWrite"), IdCull = Shader.PropertyToID("_Cull"), IdAdditive = Shader.PropertyToID("_Additive");

	readonly Dictionary<Key, Batch> byKey = new Dictionary<Key, Batch>();
	readonly List<Batch> batches = new List<Batch>();
	readonly Shader shader;
	GraphicsBuffer buffer;
	Batch last;
	Vector3 rootPos; Quaternion rootRot; float rootScale = 1;

	public int InstanceCount { get; private set; }
	public int DrawCalls { get; private set; }
	public bool Ready => shader != null;

	public FxBatcher() {
		shader = Resources.Load<Shader>("Shaders/Fx/FxInstanced");
		if (shader == null) Debug.LogError("Effect shader missing: Resources/Shaders/Fx/FxInstanced");
	}

	/// World-root placement for the frame that starts.
	public void Begin(Vector3 position, Quaternion rotation, float scale) {
		rootPos = position; rootRot = rotation; rootScale = scale;
		InstanceCount = 0;
		for (int i = 0; i < batches.Count; i++) batches[i].Count = 0;
	}

	public bool Full => InstanceCount >= Capacity;

	Batch Find(FxShape shape, FxBlend blend, Texture tex) {
		if (last != null && last.Key.Shape == shape && last.Key.Blend == blend && ReferenceEquals(last.Key.Tex, tex)) return last;
		var key = new Key { Shape = shape, Blend = blend, Tex = tex };
		if (!byKey.TryGetValue(key, out var b)) {
			b = new Batch { Key = key, Mesh = MeshFor(shape), Material = MakeMaterial(key), Props = new MaterialPropertyBlock() };
			byKey.Add(key, b);
			batches.Add(b);
		}
		return last = b;
	}

	static Mesh MeshFor(FxShape s) {
		switch (s) {
			case FxShape.Solid: return FxMeshes.Cube;
			case FxShape.Cutout: return FxMeshes.Slab;
			case FxShape.Bubble: return FxMeshes.Ball;
			default: return FxMeshes.Quad;
		}
	}

	Material MakeMaterial(Key k) {
		var m = new Material(shader) { hideFlags = HideFlags.HideAndDontSave, name = "fx " + k.Shape + " " + k.Blend };
		m.EnableKeyword(Keywords[(int)k.Shape]);
		bool opaque = k.Blend == FxBlend.Opaque;
		m.SetFloat(IdSrc, (float)(opaque ? BlendMode.One : BlendMode.SrcAlpha));
		m.SetFloat(IdDst, (float)(opaque ? BlendMode.Zero : k.Blend == FxBlend.Additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
		m.SetFloat(IdZWrite, opaque ? 1 : 0);
		m.SetFloat(IdCull, (float)(k.Shape == FxShape.Solid ? CullMode.Back : CullMode.Off));
		m.SetFloat(IdAdditive, k.Blend == FxBlend.Additive ? 1 : 0);
		m.renderQueue = opaque ? (int)RenderQueue.AlphaTest : k.Blend == FxBlend.Additive ? (int)RenderQueue.Transparent + 20 : (int)RenderQueue.Transparent + 10;
		if (k.Tex != null) m.SetTexture(IdTex, k.Tex);
		return m;
	}

	/// Position, rotation and size are in world-root local space.
	public void Add(FxShape shape, FxBlend blend, Texture tex, Vector3 pos, Quaternion rot, Vector3 size, Vector4 uv,
		uint mul, uint add = 0x80808080, float p0 = 0, float p1 = 0, float seed = 0, bool nearFade = true) {
		if (InstanceCount >= Capacity) return;
		var b = Find(shape, blend, tex);
		if (b.Count == b.Items.Length) Array.Resize(ref b.Items, b.Items.Length * 2);
		ref var d = ref b.Items[b.Count++];
		Vector3 w = rootRot * (pos * rootScale) + rootPos;
		d.Position = new Vector4(w.x, w.y, w.z, seed);
		d.Rotation = rootRot * rot;
		d.Size = new Vector4(size.x * rootScale, size.y * rootScale, size.z * rootScale, nearFade ? 1 : 0);
		d.Uv = uv;
		d.Mul = mul; d.Add = add;
		d.P0 = p0; d.P1 = p1;
		InstanceCount++;
	}

	public void Draw(int layer) {
		DrawCalls = 0;
		last = null;
		if (!Ready) return;
		if (InstanceCount > 0 && (buffer == null || buffer.count < InstanceCount)) {
			buffer?.Release();
			buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.Min(Capacity, Mathf.NextPowerOfTwo(Mathf.Max(InstanceCount, 512))), FxInstance.Stride);
		}
		int at = 0;
		var bounds = new Bounds(rootPos, Vector3.one * 2000);
		for (int i = batches.Count - 1; i >= 0; i--) {
			var b = batches[i];
			if (b.Count == 0) {
				if (++b.Idle > IdleFrames || !ReferenceEquals(b.Key.Tex, null) && b.Key.Tex == null) Remove(i);
				continue;
			}
			b.Idle = 0;
			buffer.SetData(b.Items, 0, at, b.Count);
			b.Props.SetBuffer(IdBuffer, buffer);
			b.Props.SetFloat(IdBase, at);
			var rp = new RenderParams(b.Material) {
				matProps = b.Props, worldBounds = bounds, layer = layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
				lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
			};
			Graphics.RenderMeshPrimitives(rp, b.Mesh, 0, b.Count);
			at += b.Count;
			DrawCalls++;
		}
	}

	void Remove(int i) {
		var b = batches[i];
		byKey.Remove(b.Key);
		batches.RemoveAt(i);
		FxUtil.Destroy(b.Material);
	}

	public void Dispose() {
		for (int i = batches.Count - 1; i >= 0; i--) Remove(i);
		buffer?.Release();
		buffer = null;
		last = null;
	}
}

static class FxUtil {
	public static void Destroy(UnityEngine.Object o) {
		if (o == null) return;
		if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
	}
}
}
