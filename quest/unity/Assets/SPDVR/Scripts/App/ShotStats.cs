// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using Unity.Profiling;
using UnityEngine;

namespace SPDVR.App {

/// Counts what the engine really draws, with the counters of a development player. The camera is off while a picture of
/// the wanted size is drawn, so that nothing is counted twice.
sealed class ShotStats {
	const int Quiet = 60, Drawn = 6;

	GameContext ctx;
	ProfilerRecorder draws, batches, passes, triangles, garbage;
	RenderTexture target;
	int frame = -1;
	long garbageSum;

	public long Draws { get; private set; }
	public long DrawsBefore { get; private set; }
	public long Batches { get; private set; }
	public long Passes { get; private set; }
	public long Triangles { get; private set; }
	/// Bytes of managed memory per frame, averaged over a second without any picture being saved.
	public long Garbage { get; private set; }

	public void Start(GameContext c) {
		ctx = c;
		draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
		batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
		passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
		triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
		garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
	}

	/// Call every frame until it returns true.
	public bool Measure(Camera cam, int width, int height) {
		if (frame < 0) { frame = 0; garbageSum = 0; return false; }
		frame++;
		if (frame <= Quiet) { garbageSum += garbage.LastValue; return false; }
		if (frame == Quiet + 1) {
			Garbage = garbageSum / Quiet;
			target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
			cam.enabled = false;
		}
		if (frame <= Quiet + Drawn) {
			var before = cam.targetTexture;
			cam.targetTexture = target; cam.Render(); cam.targetTexture = before;
			return false;
		}
		DrawsBefore = Draws;
		Draws = draws.LastValue; Batches = batches.LastValue; Passes = passes.LastValue; Triangles = triangles.LastValue; // of the frame before
		cam.enabled = true;
		target.Release();
		Object.Destroy(target);
		frame = -1;
		return true;
	}

	public string Report() {
		var a = ctx.Get<Actors.IActors>();
		var f = ctx.Get<Fx.IFxStats>();
		return Draws + " draw calls, " + Batches + " batches, " + Passes + " passes, " + Triangles + " triangles, " + Garbage + " bytes of garbage per frame; "
			+ ctx.State.Chars.Count + " characters, " + ctx.State.Heaps.Count + " heaps, " + ctx.State.Visuals.Count + " visuals"
			+ (a != null ? "; actors: " + a.Solids + " solids, " + a.DrawCalls + " draw calls, " + a.Triangles + " triangles" : "")
			+ (f != null ? "; effects: " + f.Instances + " instances, " + f.DrawCalls + " draw calls, " + f.ActiveLights + " lights" : "");
	}

	public void Dispose() { draws.Dispose(); batches.Dispose(); passes.Dispose(); triangles.Dispose(); garbage.Dispose(); }
}
}
