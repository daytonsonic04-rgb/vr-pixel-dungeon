// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.UI {

/// "Confirm" on the wand in the hand, between the first pull of the trigger and the one that shoots.
public sealed class WandLabel {
	const string Words = "Confirm";
	const float W = 300, Size = 40;
	readonly UiDrawable draw;
	readonly UiMesh mesh = new UiMesh();
	readonly PixelSheet sheet = new PixelSheet { Ref = new Vector2(W / 2, 0), Mpp = 0.00095f };
	int version = -1;

	public WandLabel(Transform parent, int queue) {
		draw = new UiDrawable("Wand label", parent, UiAssets.WidgetMaterial(1), queue) { Visible = false, Over = true };
	}

	/// All in rig space; aim is the way the wand points. It stands right over the wand's tip and faces the eyes.
	public void Tick(bool shown, Vector3 hand, Vector3 aim, Vector3 head) {
		draw.Visible = shown;
		if (!shown) return;
		Vector3 at = hand + aim * 0.3f + new Vector3(0, 0.05f, 0);
		draw.T.localPosition = at;
		if ((at - head).sqrMagnitude > 1e-4f) draw.T.localRotation = Quaternion.LookRotation(at - head, Vector3.up);
		for (int attempt = 0; attempt < 3 && version != UiAssets.FontVersion; attempt++) {
			version = UiAssets.FontVersion;
			mesh.Clear();
			for (int i = 0; i < 4; i++) // a dark rim: it stands before walls, creatures and the marks for aiming
				mesh.Text(sheet, Words, W / 2 + (i == 0 ? -3 : i == 1 ? 3 : 0), i == 2 ? -3 : i == 3 ? 3 : 0, Size, UiColors.Rgb(0), UiMesh.Align.Center, W);
			mesh.Text(sheet, Words, W / 2, 0, Size, UiColors.Text, UiMesh.Align.Center, W);
			mesh.Apply(draw.Mesh);
		}
		draw.Mat.mainTexture = UiAssets.Font.material.mainTexture;
	}

	public void Dispose() { draw.Dispose(); }
}
}
