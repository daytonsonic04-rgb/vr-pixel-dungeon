// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;

namespace SPDVR.Rig {

/// Registers the systems of the Rig area. Owned by that area.
static class RigModule {
	public static void Register(SystemList list, GameContext ctx) {
		list.Add(new PlayerRig());
		list.Add(new Interaction.InteractionSystem());
	}
}
}
