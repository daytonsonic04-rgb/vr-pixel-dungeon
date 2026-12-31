// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;

namespace SPDVR.Fx {

/// What the game knows and the protocol does not (yet) say outright. Everything the effects need of that kind is asked
/// for here and nowhere else, so when the protocol learns to say it, only this file changes.
public interface IFxHints {
	/// The hero is on the way back up: the compass points at the entrance.
	bool AmuletHeld { get; }
	/// True for a flash that adds light (GameScene.flash(color)), false for one that covers (flash(color, false)).
	bool FlashAddsLight(in GameEvent e);
	/// The game turned its camera to a character or a cell; the other one is -1.
	bool Focus(in GameEvent e, out int charId, out int cell);
	/// The game says where it looks, so nobody needs to guess.
	bool SendsFocus { get; }
}

/// Takes the hints from the Hints message and the events; what an older host does not send is inferred.
public sealed class InferredFxHints : IFxHints {
	const int AmuletIcon = 59; // BuffIndicator.AMULET: AscensionChallenge, from the first step up with the Amulet
	readonly GameState state;
	public InferredFxHints(GameState state) { this.state = state; }

	public bool AmuletHeld {
		get {
			if (state.Hints.Known) return state.Hints.AmuletHeld;
			var b = state.Player.Buffs;
			for (int i = 0; i < b.Count; i++) if (b[i].Icon == AmuletIcon) return true;
			return false;
		}
	}

	/// "flash": b is 1 for light, 0 for a colour that covers.
	public bool FlashAddsLight(in GameEvent e) => e.B == 1;

	/// "focus", a = character or -1, b = cell or -1.
	public bool Focus(in GameEvent e, out int charId, out int cell) {
		charId = e.A; cell = e.B;
		if (e.Name != "focus") return false;
		SendsFocus = true;
		return true;
	}
	public bool SendsFocus { get; private set; }
}

/// Where the compass of the status pane points (ui/Compass.java): the way down, or up with the Amulet, once it is seen.
public static class WayFinder {
	/// The cell, or -1 while the player does not know it. hero: its cell, to choose among the parts of a wide stair.
	public static int Find(LevelState l, Dictionary<int, CustomTilemap> custom, bool amulet, int hero) {
		if (l == null) return -1;
		int given = amulet ? l.Entrance : l.Exit;
		if (given > 0 && l.Valid(given) && Seen(l, given)) return given; // 0 is the game's "there is none"
		// The Level message hides a way that is unknown when it is sent, and is not repeated when it is found; its terrain
		// is. Side floors (mine, vault) have no way down for the compass either.
		if (l.Branch != 0) return -1;
		int best = -1, bestD = int.MaxValue;
		for (int c = 0; c < l.Length; c++) {
			byte t = l.Terrain[c];
			bool way = amulet ? t == Terrain.ENTRANCE || t == Terrain.ENTRANCE_SP : t == Terrain.EXIT || t == Terrain.UNLOCKED_EXIT || t == Terrain.LOCKED_EXIT;
			if (!way || !Seen(l, c) || SideWay(l, custom, c)) continue;
			int dx = c % l.Width - hero % l.Width, dy = c / l.Width - hero / l.Width, d = hero < 0 ? 0 : dx * dx + dy * dy;
			if (d < bestD) { bestD = d; best = c; }
		}
		return best;
	}

	/// As in Compass.update: visited or mapped. In view alone does not count.
	static bool Seen(LevelState l, int c) => (l.Flags[c] & (CellFlags.Visited | CellFlags.Mapped)) != 0;

	/// The ways into the mine and the vault are exits as well, with the picture "QuestEntrance" over them.
	static bool SideWay(LevelState l, Dictionary<int, CustomTilemap> custom, int c) {
		int x = c % l.Width, y = c / l.Width;
		foreach (var e in custom) {
			var m = e.Value;
			if (x >= m.X && y >= m.Y && x < m.X + m.W && y < m.Y + m.H && m.ClassName != null && m.ClassName.EndsWith("QuestEntrance")) return true;
		}
		return false;
	}
}
}
