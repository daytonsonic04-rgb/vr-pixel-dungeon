// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.App {

/// Materials from shaders under Assets/SPDVR/Resources/Shaders. A shader named "SPDVR/Unlit" lives in Unlit.shader;
/// being in Resources it is always part of the player, which Shader.Find alone does not guarantee.
public static class Materials {
	static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();

	public static Shader Find(string shaderName) {
		if (shaders.TryGetValue(shaderName, out var s) && s != null) return s;
		string file = shaderName.Substring(shaderName.IndexOf('/') + 1);
		s = Resources.Load<Shader>("Shaders/" + file);
		if (s == null) s = Shader.Find(shaderName);
		if (s == null) Debug.LogError("Shader not found: " + shaderName);
		return shaders[shaderName] = s;
	}

	public static Material Create(string shaderName, string name = null) =>
		new Material(Find(shaderName)) { name = name ?? shaderName, hideFlags = HideFlags.DontSave };
}
}
