// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace SPDVR.App {

/// Tells which part of the client makes a frame long: "frames start", "frames stop" and "expect frame" of the shot
/// scripts. Off in normal play. On a Mac it counts the time the main thread really computed, so that other programs on a
/// busy machine do not change the result; elsewhere the time that passed.
public sealed class FrameWatch {
	/// Set while a script measures; Bootstrap reports to it.
	public static FrameWatch Current;

	const int Parts = 32, Limit = 20000;

	struct Frame { public double Cpu, Wall; public double[] Part; public bool Dark; public long Garbage; public long[] Counters; }

	readonly List<Frame> frames = new List<Frame>(4096);
	readonly List<string> names = new List<string>();
	readonly List<string> counterNames = new List<string>();
	readonly List<ProfilerRecorder> counters = new List<ProfilerRecorder>();
	Frame now;
	bool open;
	double frameCpu, frameWall, lap;
	ProfilerRecorder garbage;

	// what the engine does behind our backs when something is drawn for the first time
	static readonly string[] Watched = { "CreateGPUProgram", "CreateGraphicsPipeline", "CreatePipeline", "Shader.", "GC.Collect", "Gfx.WaitFor", "UploadTexture", "CompileShader" };

	static bool compiled;

	/// The desktop player translates each method when it first runs, which the headset never does. Do it for all now.
	static void Compile() {
		if (compiled) return;
		compiled = true;
#if !ENABLE_IL2CPP
		const System.Reflection.BindingFlags All = System.Reflection.BindingFlags.DeclaredOnly | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
			| System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
		foreach (var t in typeof(FrameWatch).Assembly.GetTypes()) {
			if (t.ContainsGenericParameters) continue;
			foreach (var m in t.GetMethods(All)) Prepare(m);
			foreach (var m in t.GetConstructors(All)) Prepare(m);
		}
#endif
	}
	static void Prepare(System.Reflection.MethodBase m) {
		if (m.IsAbstract || m.ContainsGenericParameters) return;
		try { m.MethodHandle.GetFunctionPointer(); } catch (Exception) { } // PrepareMethod does nothing in Mono
	}

	public FrameWatch() {
		Compile();
		garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
		var all = new List<ProfilerRecorderHandle>();
		ProfilerRecorderHandle.GetAvailable(all);
		foreach (var h in all) {
			var d = ProfilerRecorderHandle.GetDescription(h);
			if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds || counters.Count >= 40) continue;
			foreach (var w in Watched) if (d.Name.IndexOf(w, StringComparison.Ordinal) >= 0) {
				counters.Add(ProfilerRecorder.StartNew(d.Category, d.Name, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.SumAllSamplesInFrame));
				counterNames.Add(d.Name);
				break;
			}
		}
	}

	/// At the very beginning of a frame.
	public void Begin() {
		double cpu = Cpu(), wall = Wall();
		if (open && frames.Count < Limit) {
			now.Cpu = cpu - frameCpu; now.Wall = wall - frameWall;
			now.Garbage = garbage.LastValue;
			now.Counters = new long[counters.Count];
			for (int i = 0; i < counters.Count; i++) now.Counters[i] = counters[i].LastValue;
			frames.Add(now);
		}
		open = true;
		now = new Frame { Part = new double[Parts] };
		frameCpu = lap = Cpu(); frameWall = Wall(); // our own bookkeeping is not counted
	}

	/// The time since the last call belongs to this part.
	public void Lap(string part) {
		if (!open) return;
		int i = names.IndexOf(part);
		if (i < 0) { if (names.Count >= Parts) return; i = names.Count; names.Add(part); }
		double t = Cpu();
		now.Part[i] += t - lap;
		lap = Cpu();
	}

	public int Count => frames.Count;
	/// This frame is drawn behind black, because the floor is still being built.
	public void Dark() { now.Dark = true; }

	/// Milliseconds of main-thread work in the longest frame, or in the longest part of one of our own systems.
	public double Longest(out int at) {
		at = -1; double most = 0;
		for (int i = 0; i < frames.Count; i++) if (frames[i].Cpu > most) { most = frames[i].Cpu; at = i; }
		return most;
	}

	/// The longest frames and what they consist of.
	public string Report(int most = 8) {
		var b = new StringBuilder();
		var order = new List<int>();
		for (int i = 0; i < frames.Count; i++) order.Add(i);
		order.Sort((x, y) => frames[y].Cpu.CompareTo(frames[x].Cpu));
		double sum = 0; int over = 0;
		foreach (var f in frames) { sum += f.Cpu; if (f.Cpu > 11) over++; }
		int dark = 0; double darkFor = 0;
		foreach (var f in frames) if (f.Dark) { dark++; darkFor += f.Wall; }
		b.Append(frames.Count).Append(" frames (").Append(dark).Append(" black, ").Append(N(darkFor / 1000)).Append(" s), ").Append(N(frames.Count > 0 ? sum / frames.Count : 0)).Append(" ms on average, ").Append(over).Append(" over 11 ms");
		for (int k = 0; k < most && k < order.Count; k++) {
			var f = frames[order[k]];
			b.Append("\n      frame ").Append(order[k]).Append(f.Dark ? ", black: " : ": ").Append(N(f.Cpu)).Append(" ms (").Append(N(f.Wall)).Append(" passed), ").Append(f.Garbage / 1024).Append(" KB garbage:");
			double rest = f.Cpu;
			for (int i = 0; i < names.Count; i++) { rest -= f.Part[i]; if (f.Part[i] > 0.3) b.Append(' ').Append(names[i]).Append(' ').Append(N(f.Part[i])); }
			b.Append(" rest ").Append(N(rest));
			for (int i = 0; i < counters.Count; i++) if (f.Counters[i] > 300000) b.Append(" [").Append(counterNames[i]).Append(' ').Append(N(f.Counters[i] / 1e6)).Append(']');
		}
		return b.ToString();
	}

	static string N(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);

	public void Dispose() { garbage.Dispose(); foreach (var c in counters) c.Dispose(); counters.Clear(); }

	static double Wall() => System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency;

#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
	[System.Runtime.InteropServices.DllImport("libSystem.dylib")] static extern ulong clock_gettime_nsec_np(int clock);
	const int ThreadCpuTime = 16; // CLOCK_THREAD_CPUTIME_ID
	static double Cpu() => clock_gettime_nsec_np(ThreadCpuTime) / 1e6;
#else
	static double Cpu() => Wall();
#endif
}
}
