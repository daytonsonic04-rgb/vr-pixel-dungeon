// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace SPDVR.Editor {

/// Looks at the shader variants that are left after all stripping and tells which of ours are missing. A player without
/// them does not fail: it draws pink, without fog, or everything in one place.
[BuildCallbackVersion(2)] // count it up when the record is lost: Unity then shows all shaders again instead of reusing them
public sealed class ShaderGuard : IPreprocessShaders {
	const string Folder = "Assets/SPDVR/Resources/Shaders";
	public int callbackOrder => int.MaxValue; // after everybody who strips

	// Unity only asks for shaders that have to be compiled again; what an earlier build of this target kept still holds
	static string Record(BuildTarget t) => "Library/SPDVR-variants-" + t + ".txt";

	/// The first call of a build for a shader replaces what is known about it.
	static readonly HashSet<string> fresh = new HashSet<string>();
	static readonly Dictionary<string, HashSet<string>> kept = new Dictionary<string, HashSet<string>>();

	public static void Begin(BuildTarget t) {
		fresh.Clear(); kept.Clear();
		if (!File.Exists(Record(t))) return;
		foreach (var line in File.ReadAllLines(Record(t))) {
			int at = line.IndexOf('|');
			if (at > 0) Set(line.Substring(0, at)).Add(line.Substring(at + 1));
		}
	}

	static HashSet<string> Set(string shader) => kept.TryGetValue(shader, out var s) ? s : kept[shader] = new HashSet<string>();

	public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data) {
		if (!shader.name.StartsWith("SPDVR/")) return;
		if (fresh.Add(shader.name)) kept.Remove(shader.name);
		var set = Set(shader.name);
		foreach (var d in data) set.Add(string.Join(" ", d.shaderKeywordSet.GetShaderKeywords().Select(k => k.name).OrderBy(n => n)));
	}

	/// Call after every build, also a failed one: Unity reuses the shaders of that one too and does not show them again.
	public static void Save(BuildTarget target) =>
		File.WriteAllLines(Record(target), kept.SelectMany(k => k.Value.Select(v => k.Key + "|" + v)).OrderBy(l => l));

	/// What is not in the player and has to be, one line each. Call after a build.
	public static List<string> Missing(BuildTarget target) {
		var bad = new List<string>();
		foreach (var file in Directory.GetFiles(Folder, "*.shader", SearchOption.AllDirectories)) {
			var shader = AssetDatabase.LoadAssetAtPath<Shader>(file);
			if (shader == null) { bad.Add(file + " is no shader"); continue; }
			if (!kept.TryGetValue(shader.name, out var sets) || sets.Count == 0) { bad.Add(shader.name + " is not in the player"); continue; }
			var variants = sets.Select(s => new HashSet<string>(s.Split(' '))).ToList();
			string source = File.ReadAllText(file);
			var needed = new List<string> { "" };
			if (source.Contains("multi_compile_fog")) needed.Add("FOG_LINEAR");
			if (source.Contains("_ADDITIONAL_LIGHTS")) needed.Add("_ADDITIONAL_LIGHTS");
			if (source.Contains("multi_compile_instancing")) needed.Add("INSTANCING_ON");
			if (source.Contains("procedural:")) needed.Add("PROCEDURAL_INSTANCING_ON");
			foreach (var n in needed) {
				var want = new List<string>();
				if (n != "") want.Add(n);
				if (target == BuildTarget.Android) want.Add("STEREO_MULTIVIEW_ON");
				if (!variants.Any(v => want.All(v.Contains))) bad.Add(shader.name + " lacks " + (want.Count == 0 ? "everything" : string.Join(" + ", want)));
			}
		}
		Debug.Log("SPDVR shader variants for " + target + ": " + kept.Sum(k => k.Value.Count) + " in " + kept.Count + " shaders, " + fresh.Count
			+ " of them compiled now, " + bad.Count + " missing");
		return bad;
	}
}
}
