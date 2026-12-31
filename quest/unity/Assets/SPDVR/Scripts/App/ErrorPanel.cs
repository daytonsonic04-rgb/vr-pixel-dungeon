// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.App {

/// Tells the player, in the world, that the game is still starting or why it does not run.
sealed class ErrorPanel : GameSystem {
	public override int Order => 900;

	const float Patience = 1.5f; // seconds without a connection before anything is said

	IRig rig;
	GameObject board;
	TextMesh text;
	float alone;
	string shown = "";

	public override void Start() {
		rig = Ctx.Get<IRig>();
		board = new GameObject("Status text");
		board.transform.SetParent(rig.Root, false);
		text = board.AddComponent<TextMesh>();
		text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		text.fontSize = 64;
		text.characterSize = 0.012f;
		text.anchor = TextAnchor.MiddleCenter;
		text.alignment = TextAlignment.Center;
		var material = Materials.Create("SPDVR/Text", "Status text");
		material.mainTexture = text.font.material.mainTexture;
		board.GetComponent<MeshRenderer>().sharedMaterial = material;
		Font.textureRebuilt += f => { if (material != null && f == text.font) material.mainTexture = f.material.mainTexture; };
		board.SetActive(false);
	}

	public override void Update(float dt) {
		alone = State.Connected ? 0 : alone + dt;
		var host = Ctx.Host;
		string s = "";
		if (host.Status == HostStatus.Crashed) {
			s = "The dungeon has collapsed.\n\n" + Shorten(host.Error) + "\n\nPress A to start again. Your last save is kept.";
			if (rig.Right.Primary.Down) host.Restart();
		} else if (alone > Patience) {
			s = "Entering the dungeon...";
			if (alone > 15) s += "\n\n" + Shorten(Ctx.Client.LastError);
		}
		if (s == shown) return;
		shown = s;
		text.text = s;
		board.SetActive(s != "");
		if (s == "") return;
		// in front of where the player looks now, and then it stays there
		Vector3 f = rig.Root.InverseTransformDirection(rig.Camera.transform.forward);
		f.y = 0;
		f = f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized;
		board.transform.localPosition = new Vector3(0, rig.EyeHeight, 0) + f * 1.6f;
		board.transform.localRotation = Quaternion.LookRotation(f);
	}

	static string Shorten(string s) {
		var lines = (s ?? "").Trim().Split('\n');
		var b = new System.Text.StringBuilder();
		for (int i = 0; i < lines.Length && i < 14; i++) {
			string l = lines[i].TrimEnd();
			b.Append(l.Length > 90 ? l.Substring(0, 90) : l).Append('\n');
		}
		return b.ToString().TrimEnd();
	}
}
}
