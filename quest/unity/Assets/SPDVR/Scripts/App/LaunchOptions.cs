// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.App {

/// Options from the command line ("-spdvr-port 47474"), the environment (SPDVR_PORT) or, on Android, the intent
/// ("adb shell am start -n ... -e spdvr-port 47474"). In the Editor, Extra can be filled before play mode starts.
public sealed class LaunchOptions {
	/// Attach to this port instead of starting a host. 0: start one on a free port.
	public int Port;
	public string Token = "";
	/// Script for ShotDriver, and where it writes.
	public string Script = "", Out = "";
	/// Record the bridge's byte stream to this file.
	public string Record = "";
	/// Data folder for a host this process starts. Empty: the launcher chooses.
	public string Data = "";
	public bool Debug;
	/// Size of the UI surface in pixels, and how many of them make one unit of the game's UI scale.
	public int UiWidth = 1280, UiHeight = 800;
	public float UiDensity = 1f;

	public static readonly Dictionary<string, string> Extra = new Dictionary<string, string>();

	public static LaunchOptions Read() {
		var o = new LaunchOptions();
		o.Port = Int("port", 0);
		o.Token = Get("token") ?? "";
		o.Script = Get("script") ?? "";
		o.Out = Get("out") ?? "";
		o.Record = Get("record") ?? "";
		o.Data = Get("data") ?? "";
		o.Debug = Flag("debug") || o.Script != "" || Application.isEditor;
		o.UiWidth = Int("ui-width", o.UiWidth);
		o.UiHeight = Int("ui-height", o.UiHeight);
		return o;
	}

	static int Int(string name, int fallback) => int.TryParse(Get(name), out int v) ? v : fallback;
	static bool Flag(string name) { string v = Get(name); return v != null && v != "0" && v != "false"; }

	/// The value of an option, "" when given without one, null when absent.
	public static string Get(string name) {
		if (Extra.TryGetValue(name, out string x)) return x;
		string key = "-spdvr-" + name;
		var args = Environment.GetCommandLineArgs();
		for (int i = 0; i < args.Length; i++)
			if (args[i] == key) return i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "";
#if UNITY_ANDROID && !UNITY_EDITOR
		try {
			using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
			using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
			using (var intent = activity.Call<AndroidJavaObject>("getIntent")) {
				string v = intent.Call<string>("getStringExtra", "spdvr-" + name);
				if (v != null) return v;
			}
		} catch (AndroidJavaException e) { UnityEngine.Debug.LogException(e); }
#endif
		return Environment.GetEnvironmentVariable("SPDVR_" + name.ToUpperInvariant().Replace('-', '_'));
	}
}
}
