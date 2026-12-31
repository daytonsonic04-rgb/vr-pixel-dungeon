// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.App {

/// The registration list. Each area owns one file, <Area>/<Area>Module.cs, and adds its systems there, so nobody needs
/// to edit this one. Explicit calls instead of reflection keep IL2CPP stripping safe.
static class Modules {
	public static void Register(SystemList list, GameContext ctx) {
		Rig.RigModule.Register(list, ctx);
		World.WorldModule.Register(list, ctx);
		Actors.ActorsModule.Register(list, ctx);
		Fx.FxModule.Register(list, ctx);
		UI.UIModule.Register(list, ctx);
		Audio.AudioModule.Register(list, ctx);
		AppModule.Register(list, ctx);
	}
}
}
