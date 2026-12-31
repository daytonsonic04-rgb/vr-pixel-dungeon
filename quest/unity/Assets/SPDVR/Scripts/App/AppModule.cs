// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.App {

static class AppModule {
	public static void Register(SystemList list, GameContext ctx) {
		list.Add(new ErrorPanel());
		list.Add(new Net.TexturePreload());
		if (!string.IsNullOrEmpty(ctx.Options.Script)) list.Add(new ShotDriver());
	}
}
}
