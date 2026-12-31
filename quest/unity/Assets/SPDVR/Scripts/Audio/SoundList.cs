// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Audio {

/// The game's audio files. A list is needed because files inside an APK cannot be enumerated.
public static class SoundList {
	public static readonly string[] Sounds = Paths("sounds/", ".mp3",
		"alert atk_crossbow atk_spiritbow badge beacon bee blast bones boss burning chains challenge chargeup charms " +
		"click cursed death debuff degrade descend dewdrop door_open drink eat evoke falling gas ghost gold grass " +
		"health_critical health_warn hit hit_arrow hit_crush hit_magic hit_parry hit_slash hit_stab hit_strong item " +
		"levelup lightning lullaby mastery meld mimic mine miss plant puff ray read rocks scan secret shatter sheep " +
		"step sturdy teleport tomb trample trap unlock water zap");
	public static readonly string[] Music = Paths("music/", ".ogg",
		"caves_1 caves_2 caves_3 caves_boss caves_boss_finale caves_tense city_1 city_2 city_3 city_boss " +
		"city_boss_finale city_tense halls_1 halls_2 halls_3 halls_boss halls_boss_finale halls_tense prison_1 " +
		"prison_2 prison_3 prison_boss prison_tense sewers_1 sewers_2 sewers_3 sewers_boss sewers_tense theme_1 " +
		"theme_2 theme_finale");

	static string[] Paths(string folder, string end, string names) {
		var a = names.Split(' ');
		for (int i = 0; i < a.Length; i++) a[i] = folder + a[i] + end;
		return a;
	}
}
}
