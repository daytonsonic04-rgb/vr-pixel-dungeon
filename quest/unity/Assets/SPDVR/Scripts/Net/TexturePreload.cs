// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Threading.Tasks;
using SPDVR.App;
using UnityEngine;

namespace SPDVR.Net {

/// Has the pictures of the dungeon ready before the first floor asks for them. Unity decodes a PNG on the main thread, and
/// a floor used to ask for up to six in its first frame. Here a file is read in one frame, decoded on another thread and
/// made a texture in a later frame, one at a time, from the title screen on. What is asked for earlier is loaded at once.
public sealed class TexturePreload : GameSystem {
	/// What every game needs first, then the heroes, then the rest.
	public static readonly string[] Files = {
		"sprites/items.png", "environment/terrain_features.png", "environment/tiles_sewers.png", "environment/water0.png", "effects/effects.png",
		"effects/specks.png", "sprites/cleric.png", "sprites/duelist.png", "sprites/huntress.png", "sprites/mage.png", "sprites/rogue.png",
		"sprites/warrior.png", "environment/occlusion_shadows.png", "environment/raised_terrain.png", "environment/tiles_caves.png",
		"environment/tiles_caves_crystal.png", "environment/tiles_caves_gnoll.png", "environment/tiles_city.png", "environment/tiles_halls.png",
		"environment/tiles_prison.png", "environment/visual_grid.png", "environment/wall_blocking.png", "environment/water1.png", "environment/water2.png",
		"environment/water3.png", "environment/water4.png", "environment/custom_tiles/carpet.png", "environment/custom_tiles/caves_boss.png",
		"environment/custom_tiles/caves_quest.png", "environment/custom_tiles/city_boss.png", "environment/custom_tiles/city_quest.png",
		"environment/custom_tiles/halls_special.png", "environment/custom_tiles/prison_exit.png", "environment/custom_tiles/prison_quest.png",
		"environment/custom_tiles/rat_king_room.png", "environment/custom_tiles/sewer_boss.png", "environment/custom_tiles/weak_floor.png",
		"sprites/amulet.png", "sprites/avatars.png", "sprites/bat.png", "sprites/bee.png", "sprites/blacksmith.png", "sprites/brute.png",
		"sprites/crab.png", "sprites/crystal_guardian.png", "sprites/crystal_spire.png", "sprites/crystal_wisp.png", "sprites/dm100.png",
		"sprites/dm200.png", "sprites/dm300.png", "sprites/elemental.png", "sprites/eye.png", "sprites/fungal_core.png", "sprites/fungal_sentry.png",
		"sprites/fungal_spinner.png", "sprites/ghost.png", "sprites/ghoul.png", "sprites/gnoll.png", "sprites/gnoll_geomancer.png",
		"sprites/gnoll_guard.png", "sprites/gnoll_sapper.png", "sprites/golem.png", "sprites/goo.png", "sprites/guard.png", "sprites/guardian.png",
		"sprites/imp.png", "sprites/item_icons.png", "sprites/king.png", "sprites/larva.png", "sprites/lotus.png", "sprites/mimic.png", "sprites/monk.png",
		"sprites/necromancer.png", "sprites/ninja_log.png", "sprites/pet.png", "sprites/piranha.png", "sprites/pylon.png", "sprites/rat.png",
		"sprites/ratking.png", "sprites/ripper.png", "sprites/rot_heart.png", "sprites/rot_lasher.png", "sprites/scorpio.png", "sprites/sentry.png",
		"sprites/shaman.png", "sprites/sheep.png", "sprites/shopkeeper.png", "sprites/skeleton.png", "sprites/slime.png", "sprites/snake.png",
		"sprites/spawner.png", "sprites/spinner.png", "sprites/spirit_hawk.png", "sprites/statue.png", "sprites/succubus.png", "sprites/swarm.png",
		"sprites/tengu.png", "sprites/thief.png", "sprites/undead.png", "sprites/vault_boss_elemental.png", "sprites/vault_mirror.png",
		"sprites/vault_tokens_door.png", "sprites/wandmaker.png", "sprites/wards.png", "sprites/warlock.png", "sprites/wraith.png", "sprites/yog.png",
		"sprites/yog_fists.png", "effects/fireball-short.png", "effects/fireball-tall.png", "effects/spell_icons.png", "effects/text_icons.png"
	};

	public override int Order => 50;
	int next;
	string path;
	Task<PngImage> decoding;

	public bool Done => next >= Files.Length && decoding == null;

	public override void Update(float dt) {
		if (decoding != null) {
			if (!decoding.IsCompleted) return;
			var image = decoding.Status == TaskStatus.RanToCompletion ? decoding.Result : null;
			decoding = null;
			if (image != null) Ctx.Textures.Put(path, image); // if not, Load does it its own way when the picture is needed
			return;
		}
		while (next < Files.Length && Ctx.Textures.Has(Files[next])) next++;
		if (next >= Files.Length) return;
		path = Files[next++];
		byte[] file = AssetSource.Read(path);
		if (file != null) decoding = Task.Run(() => PngImage.Decode(file));
	}
}
}
