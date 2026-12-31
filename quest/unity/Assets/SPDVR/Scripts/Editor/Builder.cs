// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SPDVR.Editor {

/// Command line builds, see quest/tools/unity-build-*.sh.
public static class Builder {
	const string HostPlugins = "Assets/Plugins/Android/spdvr";

	static string Env(string name) => Environment.GetEnvironmentVariable(name) ?? "";

	/// SPDVR_DEV=1 makes a development build, SPDVR_NO_HOST=1 allows one without the game library.
	public static void Android() {
		if (Env("SPDVR_NO_HOST") != "1" && !(Directory.Exists(HostPlugins) && Directory.GetFiles(HostPlugins, "*.aar").Length > 0)) {
			Fail("the game library is missing in " + HostPlugins + "; export it first, or set SPDVR_NO_HOST=1");
			return;
		}
		int bad = ProjectSetup.Validate();
		if (bad > 0) { Fail(bad + " XR project validation errors; run quest/tools/unity-setup.sh"); return; }
		EditorUserBuildSettings.buildAppBundle = false;
		EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
		UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.None;
		PlayerSettings.Android.useCustomKeystore = false; // the debug key: good for sideloading
		Build(BuildTarget.Android, BuildTargetGroup.Android, "Builds/SPDVR.apk", Env("SPDVR_DEV") == "1" ? BuildOptions.Development : BuildOptions.None);
	}

	/// The desktop player used by unity-shot.sh.
	public static void Mac() {
		Build(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, "Builds/mac/SPDVR.app", BuildOptions.Development);
	}

	static void Build(BuildTarget target, BuildTargetGroup group, string output, BuildOptions options) {
		Directory.CreateDirectory(Path.GetDirectoryName(output));
		BuildReport report;
		ShaderGuard.Begin(target);
		try {
			report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
				scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
				target = target, targetGroup = group, locationPathName = output, options = options
			});
		} finally { GradleLock.Release(); ShaderGuard.Save(target); }
		var s = report.summary;
		string size = File.Exists(output) ? ", " + new FileInfo(output).Length / 1000000 + " MB" : "";
		Debug.Log("SPDVR build " + s.result + ": " + output + size + ", " + (int)s.totalTime.TotalSeconds + " s, " + s.totalErrors + " errors");
		if (s.result != BuildResult.Succeeded) { Fail("build " + s.result); return; }
		// Unity calls a build with broken shaders a success
		var errors = report.steps.SelectMany(t => t.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Assert)
			.Select(m => m.content).Distinct().ToArray();
		if (s.totalErrors > 0 || errors.Length > 0) {
			bool lost = errors.Length > 0 && errors.All(m => m.Contains("communicating with the shader compiler process") || m.StartsWith("Shader Compiler IPC Exception"));
			Fail((lost ? "LOST SHADER COMPILER" : "build errors") + ":\n" + string.Join("\n", errors));
			return;
		}
		var missing = ShaderGuard.Missing(target);
		if (missing.Count > 0) { Fail("shader variants missing in the player:\n" + string.Join("\n", missing)); return; }
		if (Application.isBatchMode) EditorApplication.Exit(0);
	}

	static void Fail(string why) {
		Debug.LogError("SPDVR: " + why);
		if (Application.isBatchMode) EditorApplication.Exit(1);
	}
}
}
