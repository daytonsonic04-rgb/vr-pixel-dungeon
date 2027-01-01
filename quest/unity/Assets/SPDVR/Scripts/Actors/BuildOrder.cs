// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;

namespace SPDVR.Actors {

/// Which frames of a creature have to be there first. It may run or die a moment after it came into view, and only these two are shown as the stills
/// of the original; idle and blows are mostly one posed body. Columns of the sheet, alike in all its rows: run.frames of the sprite's class, then
/// die.frames as far as the first one that is neither standing nor running. Checked against the Java sources by BuildOrderTests.
public static class BuildOrder {
	static readonly int[] gnolls = { 4, 5, 6, 7, 8 }, crabs = { 3, 4, 5, 6, 10 }, spiders = { 0, 2, 3, 6 }, people = { 2, 3, 4, 5, 6, 7, 8 }, armoured = { 2, 3, 4, 5, 6, 7, 11 },
		bones = { 4, 5, 6, 7, 8, 9, 10 }, spirits = { 0, 1, 4 }, robed = { 0, 2, 3, 4, 7 }, fires = { 0, 1, 3, 7 };
	static readonly Dictionary<string, int[]> first = new Dictionary<string, int[]> {
		{ "warrior", people }, { "mage", people }, { "rogue", people }, { "huntress", people }, { "duelist", people }, { "cleric", people },
		{ "bat", spirits }, { "ghost", spirits }, { "wraith", spirits }, { "spirit_hawk", spirits }, { "bee", new[] { 0, 1, 2, 7 } },
		{ "brute", gnolls }, { "gnoll", gnolls }, { "gnoll_geomancer", gnolls }, { "gnoll_guard", gnolls }, { "gnoll_sapper", gnolls }, { "shaman", gnolls },
		{ "crab", crabs }, { "mimic", crabs }, { "spinner", spiders }, { "fungal_spinner", spiders },
		{ "crystal_guardian", armoured }, { "guard", armoured }, { "guardian", armoured }, { "statue", armoured },
		{ "skeleton", bones }, { "undead", bones }, { "warlock", robed }, { "necromancer", new[] { 0, 2, 3, 4, 9 } }, { "thief", new[] { 0, 2, 3, 4, 5, 6 } },
		{ "ghoul", new[] { 2, 3, 4, 5, 6, 7, 0, 10 } }, { "monk", new[] { 11, 12, 13, 14, 15, 16, 1, 7 } }, { "succubus", new[] { 3, 4, 5, 6, 7, 8, 12 } },
		{ "king", new[] { 3, 4, 5, 6, 7, 8, 12 } }, { "tengu", new[] { 2, 3, 4, 5, 0, 8 } }, { "ripper", new[] { 3, 4, 5, 6, 7, 8, 1, 13 } },
		{ "rat", new[] { 6, 7, 8, 9, 10, 11 } }, { "ratking", new[] { 2, 3, 4, 5, 6, 0 } }, { "snake", new[] { 4, 5, 6, 7, 11 } }, { "scorpio", new[] { 5, 6, 0, 7 } },
		{ "larva", new[] { 0, 1, 2, 3, 8 } }, { "piranha", new[] { 0, 1, 2, 12 } }, { "swarm", new[] { 0, 1, 2, 3, 4, 5, 10 } }, { "slime", new[] { 0, 2, 3, 5 } },
		{ "goo", new[] { 3, 2, 1, 5 } }, { "eye", new[] { 5, 6, 7 } }, { "golem", new[] { 2, 3, 4, 5, 9 } },
		{ "elemental", fires }, { "vault_boss_elemental", new[] { 0, 1, 2, 3, 7 } }, { "crystal_wisp", new[] { 0, 1, 6 } }, { "crystal_spire", new[] { 0, 4 } },
		{ "dm100", new[] { 6, 7, 8, 9, 10 } }, { "dm200", new[] { 2, 3, 0, 1, 9 } }, { "dm300", new[] { 0, 2 } }, { "pylon", new[] { 0, 2 } },
		{ "rot_lasher", new[] { 0, 3 } }, { "yog", new[] { 0, 7 } }, { "yog_fists", new[] { 0, 1, 2 } },
	};
	static readonly int[] none = new int[0];

	/// Empty: from the left to the right is as good as any other order.
	public static int[] Of(string key) => key != null && first.TryGetValue(key, out var c) ? c : none;
}
}
