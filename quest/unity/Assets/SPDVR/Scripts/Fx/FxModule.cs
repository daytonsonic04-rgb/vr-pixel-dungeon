// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;

namespace SPDVR.Fx {

/// Registers the systems of the Fx area. Owned by that area.
static class FxModule {
	public static void Register(SystemList list, GameContext ctx) {
		list.Add(new FxSystem());
	}
}
}
