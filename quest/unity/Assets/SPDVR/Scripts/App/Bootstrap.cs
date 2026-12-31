// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.App {

/// The only component in the Boot scene. Builds everything else from code and drives it.
[DefaultExecutionOrder(-1000)]
public sealed class Bootstrap : MonoBehaviour {
	public static GameContext Context { get; private set; }

	readonly List<GameSystem> systems = new List<GameSystem>();
	readonly HashSet<GameSystem> failed = new HashSet<GameSystem>();
	GameContext ctx;
	HostLauncher host;
	bool paused, quit;
	LevelState floor;

	void Awake() {
		Application.runInBackground = true;
		Screen.sleepTimeout = SleepTimeout.NeverSleep;
		var options = LaunchOptions.Read();
		var state = new GameState();
		var textures = new GameTextures();
		var ui = new UiSurface();
		var client = new BridgeClient(state, textures, ui);
		host = new HostLauncher(options);
		Context = ctx = new GameContext(options, state, client, textures, ui, transform, host);

		var list = new SystemList();
		Modules.Register(list, ctx);
		systems.AddRange(list.Items);
		// a stable insertion sort; List.Sort is not stable
		for (int i = 1; i < systems.Count; i++) {
			var s = systems[i];
			int k = i - 1;
			while (k >= 0 && systems[k].Order > s.Order) { systems[k + 1] = systems[k]; k--; }
			systems[k + 1] = s;
		}
		foreach (var s in systems) s.Attach(ctx);
		foreach (var s in systems) Guard(s, s.Init);
		foreach (var s in systems) Guard(s, s.Start);

		if (options.Record != "") client.RecordTo(options.Record);
		client.UiSize(options.UiWidth, options.UiHeight, options.UiDensity);
		host.Start();
		client.Connect(host.Port, host.Token);
	}

	/// A system that fails to initialise is left out; the others go on.
	void Guard(GameSystem s, Action step) {
		if (failed.Contains(s)) return;
		try { step(); } catch (Exception e) { Debug.LogException(e); failed.Add(s); }
	}

	void Update() {
		float dt = Time.unscaledDeltaTime;
		var watch = FrameWatch.Current;
		watch?.Begin();
		host.Update();
		ctx.Client.Pump();
		ctx.State.Smooth(dt);
		watch?.Lap("Net");
		bool arrived = ctx.State.Level != null && ctx.State.Level != floor;
		floor = ctx.State.Level;
		for (int i = 0; i < systems.Count; i++) {
			var s = systems[i];
			if (failed.Count > 0 && failed.Contains(s) || arrived && s.WaitsForFloor) continue;
			try { s.Update(dt); } catch (Exception e) { Debug.LogException(e); }
			watch?.Lap(s.GetType().Name);
		}
	}

	void LateUpdate() {
		float dt = Time.unscaledDeltaTime;
		var watch = FrameWatch.Current;
		watch?.Lap("engine");
		for (int i = 0; i < systems.Count; i++) {
			var s = systems[i];
			if (failed.Count > 0 && failed.Contains(s)) continue;
			try { s.LateUpdate(dt); } catch (Exception e) { Debug.LogException(e); }
			watch?.Lap(s.GetType().Name);
		}
	}

	/// The headset was taken off or the system menu suspended the app: the game must be saved before we are stopped.
	void OnApplicationPause(bool pause) {
		if (ctx == null || paused == pause) return;
		paused = pause;
		ctx.Client.Lifecycle(pause ? LifecycleOp.Pause : LifecycleOp.Resume);
		if (pause) ctx.Client.Flush(500);
		if (pause) host.Pause(); else { host.Resume(); ctx.Ui.Invalidate(); }
	}

#if UNITY_ANDROID && !UNITY_EDITOR
	bool unfocused;

	/// The system menu can end the app while it still runs, perhaps without a pause before. So the game saves when the
	/// focus goes and plays on at once: waiting for the focus to return could leave it paused for good.
	void OnApplicationFocus(bool focus) {
		bool lost = !focus && !unfocused;
		unfocused = !focus;
		if (!lost || ctx == null || quit || paused) return;
		ctx.Client.Lifecycle(LifecycleOp.Pause);
		ctx.Client.Lifecycle(LifecycleOp.Resume);
	}
#endif

	void OnApplicationQuit() { Shutdown(); }
	void OnDestroy() { Shutdown(); }

	void Shutdown() {
		if (quit || ctx == null) return;
		quit = true;
		foreach (var s in systems) if (!failed.Contains(s)) try { s.Dispose(); } catch (Exception e) { Debug.LogException(e); }
		// only a host of our own is told to end; one we attached to keeps running
		if (host.Owned) { ctx.Client.Lifecycle(LifecycleOp.Quit); ctx.Client.Flush(500); }
		ctx.Client.Dispose();
		host.Stop();
		ctx.Ui.Dispose();
		Context = null;
	}
}
}
