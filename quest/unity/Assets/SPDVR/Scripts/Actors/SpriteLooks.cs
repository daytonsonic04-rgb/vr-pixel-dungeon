// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
//
// How each sprite of the original game is meant to stand in a 3D room. Keyed by the texture file and the frame, because
// those identify the art; anything not listed gets a sensible default, so new sprites work without a change here.
using System;

namespace SPDVR.Actors {

public enum Stance : byte {
	/// Drawn from the side or three-quarter view, looking right: turns towards what it looks at, but never edge-on.
	Side,
	/// Drawn from the front: its picture side points where it looks.
	Front,
	/// Drawn from above: lies on the floor and turns freely.
	Flat,
	/// Has no direction: slowly keeps its broad side towards the viewer.
	Turn,
	/// A body with a true front on every side: turns freely, looks where it walks or strikes, else at the player.
	Watch,
	/// Architecture and furniture: square to the grid, picks the side nearest to the viewer once.
	Fixed
}

public struct CharLook {
	public ExtrudeOptions Extrude;
	public Stance Stance;
	/// Where the drawn figure looks, in degrees from the right edge of the picture towards the viewer. Side 30-60, front 90.
	public float Gaze;
	/// Size in first person relative to the drawn size (16 px = 1 cell = 2 m, which makes rats as big as people).
	public float Scale;
	/// The same on the tabletop, where everything is as big as it was drawn; see the end of SpriteLooks.Char.
	public float Tabletop;
	/// Height of the frame's lower edge above the floor in cells, on top of the hovering of flying creatures.
	public float Lift;
	/// 0..1: how much of the colour ignores the light, for fire, crystals and spirits.
	public float Glow;
	/// The sprite was drawn looking left.
	public bool FacesLeft;
	/// How far the front of a 3D body is from its middle, in px; 0 = not told. In first person a big one keeps back a little, so that
	/// the player sees more of it than a wall, and its arms have room to strike.
	public float Front;
	/// How far its blow goes at the height of the player's eyes, in px from its middle, if that is further than the next cell; 0 = not that far.
	/// In first person it draws back while it strikes, so that the blow ends before the eyes and does not go through them.
	public float Blow;
	/// How far it draws back at most, in cells; beyond that it strikes shorter, as with a wall behind it. A giant must stay one. 0 = no limit.
	public float Retreat;
	/// No contact shadow (as in 2D).
	public bool NoShadow;
	/// Looks like a chest; must be posed exactly like one (see ItemLook), or mimics would give themselves away.
	public bool Chest;
	/// How its 3D body moves, null: shown frame by frame as in 2D. RestX, RestY: upper left corner of the frame on the sheet whose body is moved.
	public Moves Moves;
	public int RestX, RestY;
	/// For what wears an armour only while the game says so (CharView.EarthArmour); null: always the same. Extrude.Solid is the body in its armour, Bare
	/// the same without it, with the same moving parts; Shards the armour alone, in the pieces that fall off when it is lost.
	public Solid Bare, Shards;
}

public enum ItemClass : byte { Small, Blade, Armor, Paper, Container, Tomb, Bones }

public struct ItemLook {
	public ExtrudeOptions Extrude;
	public ItemClass Class;
	/// Size on the floor relative to the drawn size: first person and diorama.
	public float Scale, DioramaScale;
	/// Degrees leaning back from upright.
	public float Lean;
	public float Glow;
	/// Stands square to the grid instead of turning to the viewer.
	public bool Fixed;
}

public static class SpriteLooks {
	const float ChestScale = 0.6f, ChestHalf = 5.5f;

	/// "sprites/rat.png" -> "rat"
	public static string Key(string path) {
		if (string.IsNullOrEmpty(path)) return "";
		int a = path.LastIndexOf('/') + 1, b = path.LastIndexOf('.');
		return b > a ? path.Substring(a, b - a) : path.Substring(a);
	}

	static ExtrudeOptions Body(BackFill back = BackFill.Head, bool grounded = true, float depth = 0.85f, float max = 6.5f) =>
		new ExtrudeOptions { DepthScale = depth, MaxHalf = max, Grounded = grounded, Back = back };

	public static CharLook Char(string key, int fx, int fy, int fw, int fh) {
		var l = new CharLook { Extrude = Body(), Stance = Stance.Side, Gaze = 45, Scale = 1 };
		switch (key) {
			// ---- animals and small things, drawn as big as the hero
			case "rat": case "ratking": case "pet": l.Scale = 0.8f; break;
			case "snake": l.Scale = 0.75f; l.Gaze = 25; break;
			case "larva": l.Scale = 0.7f; l.Gaze = 20; l.Extrude.Back = BackFill.None; break;
			case "crab": l.Stance = Stance.Front; l.Gaze = 90; l.Scale = 0.85f; l.Extrude.Back = BackFill.None; break;
			case "scorpio": l.Stance = Stance.Front; l.Gaze = 90; l.Extrude.Back = BackFill.All; break;
			case "sheep": l.FacesLeft = true; l.Scale = 0.9f; l.Gaze = 35; l.Extrude.Back = BackFill.None; break;
			case "slime": case "goo": l.Gaze = 20; l.Extrude.Back = BackFill.None; if (key == "slime") l.Scale = 0.7f; else { l.Scale = 1.25f; l.Front = 9; } l.Extrude.MaxHalf = 8; l.Extrude.DepthScale = 1; break;

			// ---- things that fly
			case "bat": Fly(ref l, 0.4f, 0.8f, 90, BackFill.All); break;
			case "spirit_hawk":
				Fly(ref l, 0.6f, 0.8f, 90, BackFill.All); l.Glow = 0.35f;
				// Drawn with the wings up in a V, or hanging to its feet (frames 1 and 3), which looks like an umbrella on an upright
				// figure: bring both closer to level and sweep them back. Frame 3 is drawn 1 px further to the right.
				l.Extrude.WingLeft = fx == 45 ? 6 : 5; l.Extrude.WingRight = fx == 45 ? 11 : 10;
				l.Extrude.WingSweep = 0.5f; l.Extrude.WingRise = fx == 15 ? 0.7f : fx == 45 ? 0.9f : -0.3f;
				break;
			case "bee": Fly(ref l, 0.35f, 0.65f, 30, BackFill.None); break;
			case "swarm": Fly(ref l, 0.35f, 0.7f, 30, BackFill.None); break;
			case "eye": Fly(ref l, 0.2f, 1, 65, BackFill.All); break;
			case "ghost": case "wraith": Fly(ref l, 0.12f, 1, 60, BackFill.All); l.Glow = key == "ghost" ? 0.4f : 0.1f; break;
			case "elemental": Fly(ref l, 0.2f, 0.9f, 80, BackFill.All); l.Glow = 0.8f; break;
			case "vault_boss_elemental": Fly(ref l, 0.1f, 1.75f, 90, BackFill.All); l.Glow = 0.8f; l.Front = 11; break;
			case "crystal_wisp": Fly(ref l, 0.25f, 0.85f, 90, BackFill.None); l.Glow = 0.85f; break;
			case "spawner":
				l = new CharLook { Extrude = Body(BackFill.None, false, 1, 8), Stance = Stance.Turn, Gaze = 90, Scale = 1.1f, Lift = 0.12f, Glow = 0.25f };
				break;

			// ---- people drawn from the front
			case "imp": l.Gaze = 80; break;
			case "succubus": case "shopkeeper": case "wandmaker": case "dm100": l.Gaze = 60; break;
			case "yog":
				l.Stance = Stance.Front; l.Gaze = 90; l.Extrude = Body(BackFill.All, false, 1, 9); l.Extrude.DropOutline = true; l.NoShadow = true;
				break;
			case "yog_fists": l.Gaze = 20; l.Extrude.MaxHalf = 7; l.Extrude.Back = BackFill.None; break;
			case "dm200": case "dm300": l.Extrude.MaxHalf = 7; l.Gaze = 30; l.Extrude.DepthScale = 1; break;
			case "golem": l.Gaze = 25; l.Extrude.Back = BackFill.None; break;
			case "guardian": case "crystal_guardian": case "statue": l.Gaze = 50; if (key == "crystal_guardian") l.Glow = 0.3f; break;
			case "skeleton": case "undead": l.Gaze = 50; break;

			// ---- drawn from above
			case "spinner": case "fungal_spinner":
				l.Stance = Stance.Flat; l.Gaze = 0; l.Extrude = Body(BackFill.None, false, 0.75f, 5); l.NoShadow = true;
				break;
			case "piranha":
				// The first frames are a shadow under the surface, seen from above; the others are the fish itself, leaping.
				l.NoShadow = true; l.Scale = 0.95f;
				if (fx < 3 * 12) {
					l.Stance = Stance.Flat; l.Gaze = 0; l.Extrude = Body(BackFill.None, false, 0.4f, 1);
				} else { l.Gaze = 15; l.Extrude = Body(BackFill.None, false, 0.8f, 3); }
				break;
			case "wards":
				l = new CharLook { Extrude = Body(BackFill.None, false, 1, 3), Stance = fx < 38 ? Stance.Flat : Stance.Turn, Gaze = 90, Scale = 1, Glow = 0.8f };
				if (fx < 38) { l.Extrude.MaxHalf = 1; l.NoShadow = true; } else l.Lift = 0.15f;
				break;

			// ---- without a direction
			case "sentry": l = Still(BackFill.None, 0.7f); l.Extrude.Grounded = false; l.Lift = 0.15f; break;
			case "crystal_spire": l = Still(BackFill.None, 0.45f); break;
			case "rot_heart": l = Still(BackFill.None, 0.1f); l.Extrude.MaxHalf = 8; l.Extrude.DepthScale = 1; l.NoShadow = true; break;
			case "rot_lasher": l.Gaze = 15; l.Extrude.Back = BackFill.None; break;
			case "lotus": l = Still(BackFill.None, 0.3f); l.Extrude.DropOutline = true; l.NoShadow = true; break;
			case "pylon": l = Still(BackFill.None, 0.2f); l.NoShadow = true; break;
			case "fungal_core": case "fungal_sentry": l = Still(BackFill.None, 0); l.Extrude.DepthScale = 1; l.Extrude.MaxHalf = 9; break;

			// ---- furniture
			case "vault_mirror": l = Furniture(1.5f); break;
			// Thick enough to hide the locked door of the terrain behind it, whose padlock stands out 2.75 px.
			case "vault_tokens_door": l = Furniture(3.5f); l.NoShadow = true; break;
			case "ninja_log": l = Still(BackFill.None, 0); break;
			case "mimic":
				l = Furniture(ChestHalf);
				l.Extrude = ChestExtrude;
				l.Chest = true;
				if (fx >= 3 * 16) { l.Stance = Stance.Front; l.Gaze = 90; } // awake: turns to its victim
				break;
			case "amulet": l = Furniture(2); l.Extrude.Profile = ExtrudeProfile.Round; break;
		}
		float drawn = l.Scale;
		Solids.Apply(key, fx, fy, ref l);
		// a body that was built bigger than its picture and is shown smaller for it (the snake, the piranha) is so here too; only DM-300 is bigger than drawn
		l.Tabletop = key == "dm300" ? l.Scale : Math.Min(1, l.Scale / drawn);
		l.RestY = fy;
		switch (key) { // measured on the posed bodies
			case "dm200": l.Blow = fy / 18 == 1 ? 25.5f : 23; break;
			case "dm300": l.Blow = 33; l.Retreat = 0.55f; break; // the drills end 0.3 cells before the eyes
			case "goo": l.Blow = 19; break;
			case "gnoll_geomancer": l.Front = 12; break; // its hat
			case "vault_boss_elemental": l.Blow = 26; if (fy / fh == 1) l.Front = 13; break; // it lunges with its whole body, which is to be seen then; the icicles
			case "golem": l.Blow = 21; break;
			case "yog": l.Front = 6; l.Blow = 15; break; // its pupil stands out
			case "yog_fists": l.Front = 6.5f; l.Blow = 28; break; // the fingers, when it shoots
			case "fungal_core": l.Front = 13; l.Blow = 18.5f; break;
			case "fungal_sentry": l.Front = 11; break; // its cap bends over the player
			case "ripper": l.Blow = 21.5f; break;
			case "scorpio": l.Blow = 24; break;
			case "spawner": l.Blow = 19; break;
			case "eye": l.Blow = 20; break;
			case "king": l.Blow = 25.5f; break;
			case "warlock": l.Blow = 18; break;
			case "rot_lasher": l.Blow = 17; break;
			case "crab": l.Blow = fy / 16 < 2 ? 20 : 21.5f; break;
			case "bat": case "spirit_hawk": l.Blow = 19; break;
			case "bee": case "piranha": l.Blow = 23; break;
			case "brute": case "monk": l.Blow = 16; break;
			case "elemental": l.Blow = 19; break; // its crown of flames
			case "guard": case "tengu": case "gnoll": case "gnoll_sapper": l.Blow = 15.5f; break;
			case "guardian": l.Blow = 16.5f; break;
			case "dm100": case "shaman": case "gnoll_guard": l.Blow = 14.5f; break;
			case "ghoul": case "skeleton": case "swarm": case "undead": l.Blow = 11; break; // it reaches the next cell with its arms alone
			case "statue": l.Blow = 14.5f; if (fx < l.RestX) l.RestY -= fh; break; // the last pictures of two of its suits are in the next row
		}
		return l;
	}

	/// CharSprite.perspectiveRaise in px: how far above the lower edge of its cell the 2D game draws the feet.
	public static float Raise(string key, int fx, int fh) {
		switch (key) {
			case "spinner": case "fungal_spinner": case "lotus": return 0;
			case "piranha": case "rot_heart": return 3.2f;
			case "mimic": case "pylon": case "yog": return 5;
			case "spawner": return 8;
			case "vault_boss_elemental": return 2;
			case "wards": return fx < 38 ? (16 - fh) / 2f : 6;
			default: return 6;
		}
	}

	/// A mimic that still pretends (see sprites/MimicSprite: the first frames of each row).
	public static bool Disguised(in CharLook l, int fx) => l.Chest && fx < 3 * 16;

	static void Fly(ref CharLook l, float lift, float scale, float gaze, BackFill back) {
		l.Lift = lift; l.Scale = scale; l.Gaze = gaze;
		l.Stance = gaze > 75 ? Stance.Front : Stance.Side;
		l.Extrude = Body(back, false, 1, 9);
	}

	static CharLook Still(BackFill back, float glow) =>
		new CharLook { Extrude = Body(back, true, 0.9f, 6), Stance = Stance.Turn, Gaze = 90, Scale = 1, Glow = glow };

	static CharLook Furniture(float half) =>
		new CharLook { Extrude = new ExtrudeOptions { Profile = ExtrudeProfile.Box, MaxHalf = half }, Stance = Stance.Fixed, Gaze = 90, Scale = 1 };

	static ExtrudeOptions ChestExtrude => new ExtrudeOptions {
		Profile = ExtrudeProfile.Box, MaxHalf = ChestHalf, DropOutline = true, Back = BackFill.Boards, BackOnFarSide = true
	};

	/// Looks for a frame of items.png (or the custom sheet, which gets the defaults).
	public static ItemLook Item(string key, int fx, int fy) {
		var l = new ItemLook {
			Extrude = new ExtrudeOptions { DepthScale = 0.95f, MaxHalf = 4, DropOutline = true },
			Class = ItemClass.Small, Scale = 0.4f, DioramaScale = 0.75f, Lean = 25
		};
		if (key != "items") return l;
		int row = fy / 16, col = fx / 16;
		switch (row) {
			case 0: l.Extrude.DropOutline = false; l.Extrude.MaxHalf = 1; break;
			case 1:
				if (col < 2) { l.Extrude.DropOutline = false; l.Extrude.MaxHalf = 1; }
				if (col == 3 || col == 5) l.Glow = 0.4f;
				break;
			case 2:
				if (col < 2) { l.Class = ItemClass.Bones; l.Scale = 0.5f; l.Lean = 40; l.Extrude.MaxHalf = 3; }
				else if (col < 4) {
					l.Class = ItemClass.Tomb; l.Scale = 0.7f; l.DioramaScale = 0.9f; l.Lean = 0; l.Fixed = true;
					l.Extrude.Profile = ExtrudeProfile.Box; l.Extrude.MaxHalf = 2.5f; l.Extrude.Back = BackFill.All; l.Extrude.BackOnFarSide = true;
				} else if (col < 8) {
					l.Class = ItemClass.Container; l.Scale = ChestScale; l.DioramaScale = 0.85f; l.Lean = 0; l.Fixed = true;
					l.Extrude = ChestExtrude;
				}
				break;
			case 3:
				if (col == 13) l.Extrude.MaxHalf = 1.5f;             // amulet
				if (col == 14) Book(ref l);                          // mastery
				if (col == 4) { l.Extrude.Profile = ExtrudeProfile.Box; l.Extrude.MaxHalf = 2.5f; } // beacon
				if (col >= 7 && col <= 10) l.Extrude.MaxHalf = 1;    // keys
				if (col == 12) l.Extrude.MaxHalf = 2.5f;
				if (col == 3) l.Glow = 0.3f;
				break;
			case 4: l.Extrude.MaxHalf = 1.5f; if (col == 6) l.Extrude.MaxHalf = 4; break;
			case 6: case 7: case 8: case 9: case 10:
				l.Class = ItemClass.Blade; l.Extrude.MaxHalf = 1.5f; l.Scale = 0.45f; l.DioramaScale = 0.8f; l.Lean = 55;
				if ((row == 6 && col == 2) || (row == 8 && col == 5)) { l.Class = ItemClass.Armor; l.Extrude.MaxHalf = 2.5f; l.Lean = 25; }
				if (row == 9 && (col == 3 || col == 15)) { l.Class = ItemClass.Small; l.Extrude.MaxHalf = 4; l.Lean = 20; }
				if (row == 7 && col == 9) l.Extrude.MaxHalf = 2.5f;
				break;
			case 11: l.Class = ItemClass.Armor; l.Extrude.MaxHalf = 3; l.Scale = 0.5f; l.Lean = 20; break;
			case 13: l.Class = ItemClass.Blade; l.Extrude.MaxHalf = 1.5f; l.Lean = 45; break;
			case 14: l.Extrude.MaxHalf = 1.5f; break;
			case 15:
				if (col == 5 || col == 6 || col == 3) Book(ref l);
				if (col == 0 || col == 2) l.Extrude.MaxHalf = 2;
				if (col == 8) l.Extrude.MaxHalf = 1;
				break;
			case 16: if (col == 7) Book(ref l); if (col == 8) l.Extrude.MaxHalf = 1; break;
			case 17: if (col == 1) Page(ref l); break;
			case 19: case 20: if (col < 13) { l.Class = ItemClass.Paper; l.Extrude.MaxHalf = 2; } break;
			case 21: l.Extrude.MaxHalf = 3; break;
			case 26: l.Glow = 0.35f; break;
			case 30: if (col == 1) { l.Extrude.Profile = ExtrudeProfile.Box; l.Extrude.MaxHalf = 3.5f; } break;
			case 31: Page(ref l); break;
		}
		return l;
	}

	static void Book(ref ItemLook l) { l.Extrude.Profile = ExtrudeProfile.Box; l.Extrude.MaxHalf = 1.5f; l.Class = ItemClass.Paper; }
	static void Page(ref ItemLook l) { l.Extrude.Profile = ExtrudeProfile.Box; l.Extrude.MaxHalf = 0.5f; l.Class = ItemClass.Paper; l.Lean = 40; }

	/// Plants are the row of terrain_features.png that starts at tile 7 * 16.
	public const int PlantRow = 7;
	public static ExtrudeOptions Plant => new ExtrudeOptions { DepthScale = 0.8f, MaxHalf = 4, DropOutline = true, Grounded = true };
}
}
