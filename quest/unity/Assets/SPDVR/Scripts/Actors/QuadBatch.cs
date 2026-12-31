// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Actors {

/// Coloured quads that change every frame, drawn as one mesh in one call without garbage: shadows, bars, price tags.
public sealed class QuadBatch {
	[StructLayout(LayoutKind.Sequential)]
	struct Vertex { public Vector3 P; public Color32 C; public Vector2 Uv; }

	static readonly VertexAttributeDescriptor[] layout = {
		new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
		new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
		new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
	};
	const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

	public readonly GameObject Object;
	public int Count { get; private set; }
	readonly Mesh mesh = new Mesh { hideFlags = HideFlags.DontSave };
	readonly MeshRenderer renderer;
	Vertex[] vertices = new Vertex[256];
	int capacity; // quads the index buffer is made for
	Vector3 min, max;

	public QuadBatch(string name, Transform parent, Material material) {
		mesh.name = name;
		mesh.MarkDynamic();
		Object = new GameObject(name);
		Object.transform.SetParent(parent, false);
		Object.AddComponent<MeshFilter>().sharedMesh = mesh;
		renderer = Object.AddComponent<MeshRenderer>();
		renderer.sharedMaterial = material;
		renderer.shadowCastingMode = ShadowCastingMode.Off;
		renderer.lightProbeUsage = LightProbeUsage.Off;
		renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
	}

	public void Begin() { Count = 0; min = Vector3.one * float.MaxValue; max = Vector3.one * float.MinValue; }

	/// right and up: half the size of the quad.
	public void Add(Vector3 centre, Vector3 right, Vector3 up, Color32 c) {
		int i = Count * 4;
		if (i + 4 > vertices.Length) System.Array.Resize(ref vertices, vertices.Length * 2);
		Set(i, centre - right - up, c, -1, -1);
		Set(i + 1, centre - right + up, c, -1, 1);
		Set(i + 2, centre + right + up, c, 1, 1);
		Set(i + 3, centre + right - up, c, 1, -1);
		Count++;
	}

	void Set(int i, Vector3 p, Color32 c, float u, float v) {
		vertices[i].P = p; vertices[i].C = c; vertices[i].Uv = new Vector2(u, v);
		min = Vector3.Min(min, p); max = Vector3.Max(max, p);
	}

	public void End() {
		renderer.enabled = Count > 0;
		if (Count == 0) return;
		if (capacity < vertices.Length / 4) {
			capacity = Mathf.Min(vertices.Length / 4, 16383);
			var idx = new ushort[capacity * 6];
			for (int q = 0; q < capacity; q++) {
				int v = q * 4, k = q * 6;
				idx[k] = (ushort)v; idx[k + 1] = (ushort)(v + 1); idx[k + 2] = (ushort)(v + 2);
				idx[k + 3] = (ushort)v; idx[k + 4] = (ushort)(v + 2); idx[k + 5] = (ushort)(v + 3);
			}
			mesh.SetVertexBufferParams(capacity * 4, layout);
			mesh.SetIndexBufferParams(idx.Length, IndexFormat.UInt16);
			mesh.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet);
		}
		int n = Mathf.Min(Count, capacity);
		mesh.SetVertexBufferData(vertices, 0, 0, n * 4, 0, Quiet);
		var b = new Bounds((min + max) * 0.5f, max - min);
		mesh.subMeshCount = 1;
		mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6) { bounds = b, vertexCount = n * 4 }, Quiet);
		mesh.bounds = b;
	}

	public void Dispose() { Dispose(mesh); Dispose(Object); }
	static void Dispose(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
}
}
