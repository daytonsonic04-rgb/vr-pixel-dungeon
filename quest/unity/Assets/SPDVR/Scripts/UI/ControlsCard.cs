// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using UnityEngine;

namespace SPDVR.UI {

/// The card that tells what each button does.
public sealed class ControlsCard : WidgetPanel {
	const float W = 700, RowH = 29, Head = 54;
	static readonly int count = ControlsText.Rows(false).Count;
	readonly Action close;
	int shownFor = -1;

	public ControlsCard(Transform parent, Action close, int queue)
		: base("Controls", parent, W, Head + count * RowH + 62, 0.8f / W, queue) { this.close = close; }

	public void Tick(bool leftHanded) {
		if (!Shown) return;
		if (shownFor != (leftHanded ? 1 : 0)) {
			shownFor = leftHanded ? 1 : 0;
			ClearWidgets();
			Label(0, 8, W, 40, "Controls", 28, UiColors.Title, UiMesh.Align.Center);
			float y = Head;
			foreach (var r in ControlsText.Rows(leftHanded)) {
				Label(20, y, 236, RowH, r.Button, 20, UiColors.Title);
				Label(266, y, W - 286, RowH, r.Does, 20, UiColors.Text);
				y += RowH;
			}
			Button(W * 0.5f - 90, y + 12, 180, 40, "Close", 22, close);
		}
		Refresh();
	}
}
}
