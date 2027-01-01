// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

namespace SPDVR.Actors {

/// Where the pixels of a sheet come from.
public interface ISpriteSheet {
	int Width { get; }
	int Height { get; }
	/// Changes whenever the pixels do.
	int Version { get; }
	/// Copies a frame, top row first, RGBA. Called on the main thread.
	void CopyFrame(int x, int y, int w, int h, byte[] dst);
}

/// The solid of one sprite frame. Valid while it is held (see SpriteMeshCache.Acquire).
public sealed class SpriteMesh {
	/// Null until built, and for a frame without a single visible pixel.
	public Mesh Mesh { get; internal set; }
	public bool Ready { get; internal set; }
	/// Has a second submesh of translucent pixels.
	public bool Soft { get; internal set; }
	public int Triangles { get; internal set; }
	/// Its moving parts, if it was asked for with ExtrudeOptions.Rigged.
	public Rig Rig { get; internal set; }
	/// The room it takes up, at rest.
	public SolidBoxes Boxes { get; internal set; }
	/// 1..32000, the same for all users of the mesh and as good as unique: the order in which solids are drawn.
	public int Id { get; internal set; }
	internal int Counted; // see ActorScene.Count

	internal SpriteMeshCache.Key Key;
	internal int Refs, Bytes;
	internal bool Queued, Building, Awaited;
	internal volatile Need Need; // the workers look at it too
	internal readonly LinkedListNode<SpriteMesh> Node; // in the list of unused meshes, oldest first
	internal SpriteMesh() { Node = new LinkedListNode<SpriteMesh>(this); }
}

/// How soon a solid is needed: it should be on the screen already; it may be at any moment (the run, the first picture of dying); perhaps some time.
public enum Need : byte { Now, Soon, Perhaps }

/// Builds the solids of sprite frames on worker threads, uploads a few per rendered frame and keeps the ones used last.
/// Everything but the workers runs on the main thread. A first animation frame appears one or two rendered frames late;
/// the rest of its row on the sheet is built ahead, so animations do not wait, what may be needed soonest first.
public sealed class SpriteMeshCache : IDisposable {
	internal struct Key : IEquatable<Key> {
		public ISpriteSheet Sheet;
		public int Version;
		public short X, Y, W, H;
		public ExtrudeOptions Options;
		public bool Equals(Key o) => ReferenceEquals(Sheet, o.Sheet) && Version == o.Version && X == o.X && Y == o.Y && W == o.W && H == o.H && Options.Equals(o.Options);
		public override bool Equals(object o) => o is Key k && Equals(k);
		public override int GetHashCode() => ((((System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Sheet) * 31 + Version) * 397 ^ X) * 397 ^ Y) * 397 ^ W << 8 ^ H) * 31 + Options.GetHashCode();
	}

	sealed class Job {
		public SpriteMesh Target;
		public Key Key;
		public int SheetW, SheetH;
		public byte[] Pixels = new byte[1024];
		public readonly SpriteExtruder Extruder = new SpriteExtruder();
		public Exception Error;
		public SolidBoxes Boxes;
	}

	/// Unused meshes are dropped, oldest first, while there is more than this.
	public int MaxBytes = 64 << 20;
	/// Meshes sent to the GPU per rendered frame; the budget that keeps new sprites from causing a hitch.
	public int UploadsPerFrame = 6;

	public int Count => entries.Count;
	public int Bytes { get; private set; }
	public int Pending { get; private set; }
	/// Those of them that are needed now or soon. A new floor is shown when these are there; the others are built in view.
	public int Awaited { get; private set; }
	public int Built { get; private set; }
	public int Evicted { get; private set; }

	readonly Dictionary<Key, SpriteMesh> entries = new Dictionary<Key, SpriteMesh>();
	readonly LinkedList<SpriteMesh> unused = new LinkedList<SpriteMesh>();
	// Jobs own big buffers, so there are only a few, reused; requests wait in these queues until one is free.
	readonly Queue<SpriteMesh>[] waiting = { new Queue<SpriteMesh>(), new Queue<SpriteMesh>(), new Queue<SpriteMesh>() }; // by Need
	readonly Stack<Job> free = new Stack<Job>();
	readonly List<Job> todo = new List<Job>(); readonly Queue<Job> done = new Queue<Job>(); // both guarded by todo
	readonly Thread[] workers;
	int made;
	bool stop;

	public SpriteMeshCache(int threads = 2) {
		for (int i = 0; i < 12; i++) free.Push(new Job());
		workers = new Thread[threads];
		for (int i = 0; i < threads; i++) {
			workers[i] = new Thread(Work) { IsBackground = true, Name = "Sprite solids " + i, Priority = System.Threading.ThreadPriority.BelowNormal };
			workers[i].Start();
		}
	}

	/// Holds the solid of a frame; give it back with Release. It may not be Ready yet.
	public SpriteMesh Acquire(ISpriteSheet sheet, int x, int y, int w, int h, in ExtrudeOptions options) {
		var e = Find(sheet, x, y, w, h, options, Need.Now);
		if (e.Refs++ == 0 && e.Node.List != null) unused.Remove(e.Node);
		return e;
	}

	public void Release(SpriteMesh e) {
		if (e == null || --e.Refs > 0) return;
		unused.AddLast(e.Node);
	}

	/// Builds a frame that will probably be needed soon, when nothing more urgent waits.
	public void Ahead(ISpriteSheet sheet, int x, int y, int w, int h, in ExtrudeOptions options, Need need = Need.Perhaps) {
		var e = Find(sheet, x, y, w, h, options, need);
		if (e.Refs > 0) return;
		// when memory is short, what nobody has used yet and perhaps never will goes before the frames of a run
		if (need == Need.Perhaps) { if (e.Node.List == null) unused.AddFirst(e.Node); return; }
		if (e.Node.List != null) unused.Remove(e.Node);
		unused.AddLast(e.Node);
	}

	SpriteMesh Find(ISpriteSheet sheet, int x, int y, int w, int h, in ExtrudeOptions options, Need need) {
		var key = new Key { Sheet = sheet, Version = sheet.Version, X = (short)x, Y = (short)y, W = (short)w, H = (short)h, Options = options };
		if (!entries.TryGetValue(key, out var e)) {
			entries.Add(key, e = new SpriteMesh { Key = key, Id = made++ % 32000 + 1 });
			if (w <= 0 || h <= 0 || w > 256 || h > 256) e.Ready = true;
		}
		if (!e.Ready && (!e.Queued && !e.Building || need < e.Need)) {
			e.Need = need;
			if (need != Need.Perhaps && !e.Awaited) { e.Awaited = true; Awaited++; }
			if (e.Building) return e; // a worker takes it before the others if none has begun yet
			if (!e.Queued) Pending++;
			e.Queued = true;
			waiting[(int)need].Enqueue(e);
		}
		return e;
	}

	/// Once per rendered frame: hands out work and uploads what is finished.
	public void Pump() { Dispatch(); Collect(UploadsPerFrame); Trim(); }

	/// Waits until everything requested is there. For tests and loading screens.
	public void Finish() {
		while (Pending > 0) {
			Dispatch();
			lock (todo) while (done.Count == 0 && Pending > 0 && free.Count < 12) Monitor.Wait(todo, 50);
			Collect(int.MaxValue);
		}
		Trim();
	}

	void Arrived(SpriteMesh e) { if (e.Awaited) { e.Awaited = false; Awaited--; } }

	void Dispatch() {
		while (free.Count > 0) {
			SpriteMesh e;
			if (waiting[0].Count > 0) e = waiting[0].Dequeue();
			// leave room for urgent work that may come in the next frame
			else if (waiting[1].Count > 0 && free.Count > 4) e = waiting[1].Dequeue();
			else if (waiting[2].Count > 0 && free.Count > 6) e = waiting[2].Dequeue();
			else return;
			if (e.Ready || !e.Queued) continue; // was in two queues
			if (e.Key.Version != e.Key.Sheet.Version) { // the texture changed meanwhile: its successor was requested under a new key
				e.Queued = false; e.Ready = true; Pending--; Arrived(e);
				continue;
			}
			var j = free.Pop();
			j.Target = e; j.Key = e.Key; j.Error = null;
			j.SheetW = e.Key.Sheet.Width; j.SheetH = e.Key.Sheet.Height;
			int need = e.Key.W * e.Key.H * 4;
			if (j.Pixels.Length < need) j.Pixels = new byte[need];
			e.Key.Sheet.CopyFrame(e.Key.X, e.Key.Y, e.Key.W, e.Key.H, j.Pixels);
			e.Queued = false; e.Building = true;
			lock (todo) { todo.Add(j); Monitor.PulseAll(todo); }
		}
	}

	void Work() {
		while (true) {
			Job j;
			lock (todo) {
				while (todo.Count == 0 && !stop) Monitor.Wait(todo);
				if (stop) return;
				int k = 0;
				for (int i = 1; i < todo.Count; i++) if (todo[i].Target.Need < todo[k].Target.Need) k = i;
				j = todo[k]; todo.RemoveAt(k);
			}
			try { j.Extruder.Build(j.Pixels, j.Key.W, j.Key.H, j.Key.X, j.Key.Y, j.SheetW, j.SheetH, j.Key.Options); j.Boxes = j.Extruder.Empty ? null : SolidBoxes.From(j.Extruder); }
			catch (Exception e) { j.Error = e; }
			lock (todo) { done.Enqueue(j); Monitor.PulseAll(todo); }
		}
	}

	void Collect(int max) {
		for (int i = 0; i < max; i++) {
			Job j;
			lock (todo) { if (done.Count == 0) return; j = done.Dequeue(); }
			var e = j.Target;
			if (j.Error != null) Debug.LogException(j.Error);
			else if (!j.Extruder.Empty) { Upload(e, j.Extruder); e.Boxes = j.Boxes; }
			e.Ready = true; e.Building = false;
			Pending--; Arrived(e);
			Built++;
			j.Target = null; j.Key = default; j.Boxes = null;
			free.Push(j);
		}
	}

	static readonly VertexAttributeDescriptor[] layout = {
		new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
		new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
		new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm16, 2),
		new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2)
	};
	const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

	void Upload(SpriteMesh e, SpriteExtruder x) {
		var m = new Mesh { name = "sprite solid", hideFlags = HideFlags.DontSave };
		var min = new Vector3(x.MinX, x.MinY, x.MinZ); var max = new Vector3(x.MaxX, x.MaxY, x.MaxZ);
		var bounds = new Bounds((min + max) * 0.5f, max - min);
		m.SetVertexBufferParams(x.VertexCount, layout);
		m.SetVertexBufferData(x.Vertices, 0, 0, x.VertexCount, 0, Quiet);
		m.SetIndexBufferParams(x.IndexCount, IndexFormat.UInt16);
		m.SetIndexBufferData(x.Indices, 0, 0, x.IndexCount, Quiet);
		int soft = x.IndexCount - x.OpaqueIndexCount;
		m.subMeshCount = soft > 0 ? 2 : 1;
		m.SetSubMesh(0, new SubMeshDescriptor(0, x.OpaqueIndexCount) { bounds = bounds, vertexCount = x.VertexCount }, Quiet);
		if (soft > 0) m.SetSubMesh(1, new SubMeshDescriptor(x.OpaqueIndexCount, soft) { bounds = bounds, vertexCount = x.VertexCount }, Quiet);
		m.bounds = bounds;
		m.UploadMeshData(true);
		e.Mesh = m;
		e.Soft = soft > 0;
		e.Triangles = x.Triangles;
		e.Rig = x.Rig;
		e.Bytes = x.VertexCount * 24 + x.IndexCount * 2;
		Bytes += e.Bytes;
	}

	void Trim() {
		for (var n = unused.First; n != null && (Bytes > MaxBytes || entries.Count > 4096);) {
			var next = n.Next;
			var e = n.Value;
			if (e.Ready) { Drop(e); unused.Remove(n); Evicted++; }
			n = next;
		}
	}

	void Drop(SpriteMesh e) {
		entries.Remove(e.Key);
		Bytes -= e.Bytes;
		if (e.Mesh != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(e.Mesh); else UnityEngine.Object.DestroyImmediate(e.Mesh); }
		e.Mesh = null;
	}

	public void Dispose() {
		lock (todo) { stop = true; Monitor.PulseAll(todo); }
		foreach (var w in workers) w.Join(1000);
		foreach (var e in new List<SpriteMesh>(entries.Values)) Drop(e);
		unused.Clear();
	}
}
}
