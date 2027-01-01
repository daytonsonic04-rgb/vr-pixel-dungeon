// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Which creature has a true 3D body. Each group is a file of its own; a group without a file, and a creature that no group
/// knows, keep the raised picture of SpriteExtruder.
public static partial class Solids {
	static partial void Robots(string key, int fx, int fy, ref CharLook l);
	static partial void Beasts(string key, int fx, int fy, ref CharLook l);
	static partial void Crawlers(string key, int fx, int fy, ref CharLook l);
	static partial void Gnolls(string key, int fx, int fy, ref CharLook l);
	static partial void People(string key, int fx, int fy, ref CharLook l);
	static partial void Undead(string key, int fx, int fy, ref CharLook l);
	static partial void Heroes(string key, int fx, int fy, ref CharLook l);
	static partial void Giants(string key, int fx, int fy, ref CharLook l);
	static partial void Spirits(string key, int fx, int fy, ref CharLook l);
	static partial void Plants(string key, int fx, int fy, ref CharLook l);
	static partial void Villains(string key, int fx, int fy, ref CharLook l);
	static partial void Machines(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_ratking(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_pet(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_snake(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_bat(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_bee(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_swarm(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_larva(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_ripper(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_sheep(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_spirit_hawk(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_scorpio(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_spinner(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_slime(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_goo(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_piranha(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_gnoll_geomancer(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_gnoll_guard(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_gnoll_sapper(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_shaman(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_brute(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_wandmaker(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_shopkeeper(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_imp(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_thief(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_guard(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_monk(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_warlock(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_succubus(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_undead(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_ghoul(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_necromancer(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_king(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_tengu(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_wraith(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_ghost(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_guardian(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_crystal_guardian(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_vault_boss_elemental(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_crystal_wisp(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_crystal_spire(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_eye(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_spawner(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_wards(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_rot_lasher(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_lotus(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_fungal_core(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_fungal_sentry(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_ninja_log(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_mimic(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_yog_fists(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_dm200(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_pylon(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_sentry(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_mage(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_rogue(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_huntress(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_duelist(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_cleric(string key, int fx, int fy, ref CharLook l);
	static partial void Sheet_statue(string key, int fx, int fy, ref CharLook l);

	/// Changes the look that SpriteLooks chose for the frame at (fx, fy) of the sheet.
	public static void Apply(string key, int fx, int fy, ref CharLook l) {
		Robots(key, fx, fy, ref l);
		Beasts(key, fx, fy, ref l);
		Crawlers(key, fx, fy, ref l);
		Gnolls(key, fx, fy, ref l);
		People(key, fx, fy, ref l);
		Undead(key, fx, fy, ref l);
		Heroes(key, fx, fy, ref l);
		Giants(key, fx, fy, ref l);
		Spirits(key, fx, fy, ref l);
		Plants(key, fx, fy, ref l);
		Villains(key, fx, fy, ref l);
		Machines(key, fx, fy, ref l);
		Sheet_ratking(key, fx, fy, ref l);
		Sheet_pet(key, fx, fy, ref l);
		Sheet_snake(key, fx, fy, ref l);
		Sheet_bat(key, fx, fy, ref l);
		Sheet_bee(key, fx, fy, ref l);
		Sheet_swarm(key, fx, fy, ref l);
		Sheet_larva(key, fx, fy, ref l);
		Sheet_ripper(key, fx, fy, ref l);
		Sheet_sheep(key, fx, fy, ref l);
		Sheet_spirit_hawk(key, fx, fy, ref l);
		Sheet_scorpio(key, fx, fy, ref l);
		Sheet_spinner(key, fx, fy, ref l);
		Sheet_slime(key, fx, fy, ref l);
		Sheet_goo(key, fx, fy, ref l);
		Sheet_piranha(key, fx, fy, ref l);
		Sheet_gnoll_geomancer(key, fx, fy, ref l);
		Sheet_gnoll_guard(key, fx, fy, ref l);
		Sheet_gnoll_sapper(key, fx, fy, ref l);
		Sheet_shaman(key, fx, fy, ref l);
		Sheet_brute(key, fx, fy, ref l);
		Sheet_wandmaker(key, fx, fy, ref l);
		Sheet_shopkeeper(key, fx, fy, ref l);
		Sheet_imp(key, fx, fy, ref l);
		Sheet_thief(key, fx, fy, ref l);
		Sheet_guard(key, fx, fy, ref l);
		Sheet_monk(key, fx, fy, ref l);
		Sheet_warlock(key, fx, fy, ref l);
		Sheet_succubus(key, fx, fy, ref l);
		Sheet_undead(key, fx, fy, ref l);
		Sheet_ghoul(key, fx, fy, ref l);
		Sheet_necromancer(key, fx, fy, ref l);
		Sheet_king(key, fx, fy, ref l);
		Sheet_tengu(key, fx, fy, ref l);
		Sheet_wraith(key, fx, fy, ref l);
		Sheet_ghost(key, fx, fy, ref l);
		Sheet_guardian(key, fx, fy, ref l);
		Sheet_crystal_guardian(key, fx, fy, ref l);
		Sheet_vault_boss_elemental(key, fx, fy, ref l);
		Sheet_crystal_wisp(key, fx, fy, ref l);
		Sheet_crystal_spire(key, fx, fy, ref l);
		Sheet_eye(key, fx, fy, ref l);
		Sheet_spawner(key, fx, fy, ref l);
		Sheet_wards(key, fx, fy, ref l);
		Sheet_rot_lasher(key, fx, fy, ref l);
		Sheet_lotus(key, fx, fy, ref l);
		Sheet_fungal_core(key, fx, fy, ref l);
		Sheet_fungal_sentry(key, fx, fy, ref l);
		Sheet_ninja_log(key, fx, fy, ref l);
		Sheet_mimic(key, fx, fy, ref l);
		Sheet_yog_fists(key, fx, fy, ref l);
		Sheet_dm200(key, fx, fy, ref l);
		Sheet_pylon(key, fx, fy, ref l);
		Sheet_sentry(key, fx, fy, ref l);
		Sheet_mage(key, fx, fy, ref l);
		Sheet_rogue(key, fx, fy, ref l);
		Sheet_huntress(key, fx, fy, ref l);
		Sheet_duelist(key, fx, fy, ref l);
		Sheet_cleric(key, fx, fy, ref l);
		Sheet_statue(key, fx, fy, ref l);
	}

	/// Gives a creature its body, which turns freely and looks at the player, or where it walks or strikes.
	static void Give(ref CharLook l, Solid s) {
		l.Extrude = new ExtrudeOptions { Solid = s };
		l.Stance = Stance.Watch; l.Gaze = 90; l.FacesLeft = false;
	}
}
}
