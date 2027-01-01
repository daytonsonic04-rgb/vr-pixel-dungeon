# What was changed

VR Pixel Dungeon is a modified version of Shattered Pixel Dungeon 4.0.4 by Evan Debenham, taken from https://github.com/00-Evan/shattered-pixel-dungeon at commit `2c0f83b57a248008c7db2c54f41c8f2a39c03475` (16 December 2026). All changes were made in **December 2026 and January 2027** by the VR Pixel Dungeon contributors, with the help of AI, and are released under the GNU General Public License, version 3 or later.

## Added
- `quest/`: everything for VR. The Unity project (`quest/unity`), the link between it and the game (`quest/bridge`), the parts that run the game on a Quest and on a Mac (`quest/android-host`, `quest/desktop-host`), tools and tests.
- `README.md`, `BUILDING.md`, `MODIFICATIONS.md`, `THIRD-PARTY-NOTICES.md`.

## Changed in the original files
- The game's name, in `build.gradle`, in the title graphic (`core/src/main/assets/interfaces/banners.png`) and in the texts of all languages (`core/src/main/assets/messages`). Texts about the history of Shattered Pixel Dungeon still name it.
- `AboutScene`: a part about this version, with copyright, license and warranty notices, above the original credits. None of those were removed.
- `TitleScene`: without the buttons for the original author's Patreon and blog. `WornKey` and `WndVictoryCongrats`: without the requests to support that Patreon.
- `WndAndroidLocalBackupRestore`: the name of the backup folder.
- `FileUtils` (in `SPD-classes`; January 2027): a place where the VR version takes over the writing of save files, so that it can save after every turn.
- `settings.gradle` and `.gitignore`: the VR modules.
- The original `README.md` is now `docs/ORIGINAL-README.md`, unchanged.

The rules of the game, its items, monsters and dungeon generation are unchanged. The `android`, `ios` and `desktop` modules are the original's; they still have its icons and are not part of the VR app.
