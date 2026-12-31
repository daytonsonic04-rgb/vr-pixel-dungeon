// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// What the game is asking a cell for. Melee: an ability of the weapon in the hand, which a blow may aim.
public enum AimKind : byte { Unknown, Throw, Zap, Melee, Place }

/// What the controls would rather hear from the game than guess. Without it, or while it does not know, they infer:
/// who can be attacked from adjacency and AttackTargetCell, how something is aimed from the English prompt.
public interface IGameHints {
	/// Fills in the ids of the characters for which Hero.canAttack is true now. False when the game does not say.
	bool Attackable(List<int> ids);
	AimKind Aim { get; }
	/// The inventory pane waits for an item (InventoryPane.isSelecting). There is no window then and the hero is ready,
	/// so nothing else tells. While true, "back" ends the choice; while false it is not sent, as it would open the menu.
	bool ChoosingItem { get; }
}

/// The Hints message. Until the first one arrives everything is unknown and the controls go on inferring.
public sealed class ProtocolHints : IGameHints {
	readonly HintsState hints;
	public ProtocolHints(GameState state) { hints = state.Hints; }
	public bool Attackable(List<int> ids) {
		if (!hints.Known) return false;
		for (int i = 0; i < hints.Attackable.Count; i++) ids.Add(hints.Attackable[i]);
		return true;
	}
	public AimKind Aim => hints.Aim <= (byte)AimKind.Place ? (AimKind)hints.Aim : AimKind.Unknown;
	public bool ChoosingItem => hints.ChoosingItem;
}

/// The colour of each mark. Kept apart so that it can be checked without the engine.
public static class MarkColors {
	public static Color32 Of(Mark m) {
		switch (m) {
			case Mark.Attack: return new Color32(255, 60, 40, 235);
			case Mark.Interact: return new Color32(90, 200, 255, 220);
			case Mark.Loot: return new Color32(255, 215, 70, 230);
			case Mark.Danger: return new Color32(255, 140, 30, 230);
			case Mark.Blocked: return new Color32(170, 120, 110, 170);
			case Mark.Target: return new Color32(120, 255, 140, 235);
			case Mark.Examine: return new Color32(220, 170, 255, 225);
			case Mark.Mine: return new Color32(255, 70, 210, 235);
			case Mark.Unknown: return new Color32(130, 130, 140, 130);
			default: return new Color32(255, 255, 255, 190);
		}
	}
}
}
