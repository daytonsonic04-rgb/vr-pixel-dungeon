# Coverage: everything the VR version must present or let the player do

Written by reading the Java source (v4.0.4). Nothing here has been run in VR. `SPD/` means
`core/src/main/java/com/shatteredpixel/shatteredpixeldungeon/`. Counts come from `coverage/verify.py`, which recounts
them from the source and checks that every class in the player-facing directories is named in these files.

| File | Contents |
|---|---|
| this file | gaps, ranked by harm to a full playthrough; proposed protocol and debug additions |
| `coverage/01-scenes-windows-ui.md` | scenes, windows, HUD widgets |
| `coverage/02-input-targeting.md` | player actions, gestures, cell targeting, item pickers |
| `coverage/03-heroes.md` | classes, subclasses, talents, armour abilities, cleric spells, buffs |
| `coverage/04-mobs.md` | mobs, bosses, NPCs, allies |
| `coverage/05-levels.md` | levels, terrain, rooms, custom tilemaps, blobs, traps, plants |
| `coverage/06-items.md` | every item and its interaction |
| `coverage/07-effects-audio.md` | effects, particles, music, sound |
| `coverage/08-meta.md` | challenges, dailies, seeds, badges, rankings, journal, settings, saves, tutorial, endings |
| `coverage/09-playthrough-test.md` | ordered test plan with debug commands |

Because the original code runs unmodified, rules are not at risk. What can be lost is only (a) something the bridge does
not export, (b) an input the player cannot give, (c) a visual the client draws wrongly or not at all. Every gap below is
one of those three. The bridge, hosts and client were still being written during this review, so a gap here may since have been closed. "Proposal" lines are suggestions for the owners of the bridge, hosts and client; none is implemented here.

## A. Blockers: a run cannot be started, continued or finished

**A1. Clicks are only honoured in one state, and mean "cancel" in the others.**
`SPD/scenes/CellSelector.java` `select()` runs the listener only if the selector is enabled, `hero.ready` is true and
`GameScene.interfaceBlockingHero()` is false. Otherwise it calls `GameScene.cancel()`, which is how the player stops a
long walk or a rest.
Proposal: the client always sends HandleCell, never filters on `StatePlayer.ready`, and the bridge routes it through
`CellSelector.select(cell, button)` rather than calling `Hero.handle`.
Test: `newgame WARRIOR 1`, click a far cell, click again mid-walk; the hero stops.

**A2. The hero's own cell must be a target.** Used by: stairs and pick-up while enemies are visible (`Hero.handle`
allows them only on the own cell), throwing or zapping at oneself, examining oneself, SHIELD_BATTERY, planting at one's feet,
choosing among several things in one cell. In first person nobody can comfortably point at their own feet.
Proposal: a floor disc under the player that the ray can hit, plus a "self" pad on the left wrist. Both send
HandleCell(hero cell).
Test: `spawn Rat <visible cell>`, stand on the exit, use the self pad; the level changes.

**A3. Targeting must be visible and cancellable.** 28 `selectCell` call sites besides the default listener (see 02) wait for a cell. If the player
does not see that the game is waiting, it looks frozen. Targeting (20) carries this. The client must show the prompt at
eye height, and B must send `back`. A Step during targeting also cancels it (`moveFromActions` calls `cancelCellSelector`).
Test: `give WandOfMagicMissile`, use it, press B, then move.

**A4. Windows outside `GameScene` and transient dialogs block progress.** InterlevelScene shows a story page with a
Continue button on the first visit to a region (`InterlevelScene.java:279`) and an error window if loading fails. WndResurrect,
the game-over buttons, AmuletScene and WndOptions confirmations (chasm, Halls boss, mine exit, vault exit, shop theft) must
all be reachable by the pointer. A Region that is not exported is a soft lock.
Proposal: the bridge exports a region for *every* active Window and for any visible Button outside known panes (kind 11).
Client rule: if any window region exists, a panel is shown in front of the player, whatever the view mode.
Test: `newgame`, `goto 6`, `goto 11`, `goto 16`, `goto 21`; each story page can be dismissed.

**A5. Level changes that are not a new Level.** `PrisonBossLevel` rebuilds its map, transitions and custom tiles during
the Tengu fight through `GameScene.resetMap()`, moving the hero. `Level` (5) is only described as resetting the world.
Proposal: the bridge detects a changed tilemap object, `level.map` identity or transitions, and resends Level with a new serial,
then full Cells and CustomTiles. The client keeps the rig on the hero without a fade.
Test: `goto 10`, fight or `kill all` at each stage; the maze and arena appear and the exit opens.

**A6. Radial menus cannot be operated by a pointer.** `SPD/ui/RadialMenu.java` captures the cursor and chooses from
cursor movement or `ControllerHandler.rightStickPosition`. It opens from `quickslot_selector` and `inventory_selector`.
Proposal: never send these two actions. The item wheel (right stick pressed in) and the X button replace them. If one is opened anyway,
the bridge writes the ray direction to `rightStickPosition`, and B closes it.
Test: send GameAction `inventory_selector`; the game must remain controllable.

**A7. Text entry.** `TextInput` is a libGDX Stage, focus is taken when WndTextInput opens, and any press may hide the
on-screen keyboard. WndTextInput ignores Back, so cancel must be the on-screen button or Text kind 3.
Needed for custom seeds, custom notes and item notes. Copy and paste use the Gdx clipboard, which a headless backend must provide.
Test: hero select, custom seed, type a seed, start; compare `dumplevel` with a `newgame` on the same seed.

**A8. Host environment flags.** `DeviceCompat.isDebug()` is true when the version contains INDEV. It skips story pages and
unlocks dailies and challenges, so the host must report the release version string. `interfaceSize()` falls to 0 when the surface is
small, which changes many windows. Quest controllers must never reach libGDX as a gamepad, or every press acts twice
and WelcomeScene shows a controller notice.
Test: HelloAck gameVersion equals 4.0.4; `ControllerHandler.isControllerConnected()` is false.

**A9. Saves.** Lifecycle pause must run `GameScene.onPause` (which saves) before Android suspends the app, including when the headset is
taken off mid-animation.
Test: take the headset off during an enemy turn, kill the app, continue; same depth, HP and turn.

## B. Severe: playable, but fights are unfair, unreadable or information leaks

**B1. Mimics leak.** Hidden mimics (`Mimic`, `GoldenMimic`, `CrystalMimic`, `EbonyMimic`) are mobs, so they arrive in Chars
with their class name while real chests arrive in Heaps. A label, health bar, outline, collider or swing target reveals them.
Proposal: the bridge sends a disguised mimic as className `Chest`, kind 2, hp and ht -1, and adds a flag bit. The client renders both with
the same chest mesh. EbonyMimic additionally needs its 0.2 alpha.
Test: `spawn Mimic <cell>` next to a real chest; the two must be indistinguishable until opened or examined.

**B2. Cells flags leak secrets.** For cells that are not visited or mapped, the bits discoverable, passable, losBlocking, water and pit,
the terrain id, and Level.exit and entrance describe what the player has not seen. A secret door has a wall's flags plus SECRET
(`Terrain.java:106`), so losBlocking and passable are safe, but `Level.cleanWalls()` treats it as "not a wall", so the discoverable bit is
set around it.
Proposal: send terrain 4 (WALL), no bits and no tile indices for unknown cells; use discoverable only to decide what fog reveals, never for geometry; send
exit and entrance as -1 until visited or mapped.
Test: without `reveal`, compare Cells with `dumplevel` on a level with secrets; unknown cells must be constant.

**B3. No telegraph for danger behind the player.** The 2D camera shows all sides; first person does not. Boss warnings use
TargetedCell and are lethal if unseen.
Proposal: Visuals layer 11 is drawn as a bright raised floor tile, plus an edge-of-view arrow for each targeted cell under the hero, each
visible enemy outside the view cone, and each new enemy (DangerIndicator). Recommend the diorama for bosses.
Test: `goto 25`, `god on`; Yog's beam cells are noticeable with the player's back turned.

**B4. Jumps have no height.** `CharSprite.JumpTweener` and several floating sprites (Sentry, Ward, CrystalWisp, Spawner)
fake height with a y offset plus the protected `shadowOffset`. Chars has only x and y, so leaps slide north.
Proposal: add `f32 lift` (px) to Chars. For jumps, lift = the tweener's height term and y excludes it. For floaters the bridge derives it from
`shadowOffset`. ItemSprite drop arcs need the same through Visuals `z`.
Test: Heroic Leap; `spawn RipperDemon <cell>`; the sprite rises, lands in the right cell and never crosses a wall.

**B5. Sprite anchoring.** x and y are the sprite centre, but the floor contact is
`cell bottom - perspectiveRaise * 16` with a per-sprite raise (0 for spiders and Lotus, 0.2 for piranhas, 5/16 mimics, 8/16 spawner). Scaled sprites
(1.25 guardians and geomancer) shift too.
Proposal: the client derives feet from cell centre, not from sprite y, except while moving; or the bridge sends `footY`.
Test: spawn one of each class on a row (`04`); all stand on the floor.

**B6. Additive characters.** `GhostSprite.draw()` uses light blending. Chars has no additive bit.
Proposal: use a free flag. All 8 flag bits are taken, so widen flags to u16 or send it in `anim`'s high bit.

**B7. Things that live in the mob group but are not characters.** Beam, Lightning, Chains, MissileSprite, Flare auras,
Pushing and the auto-aim crosshair are added to the mobs' or effects' parent. If the bridge walks only known groups, they vanish.
Proposal: walk every child of the world scene recursively, skip known tilemaps and CharSprites, and export the rest.
Test: `give WandOfLightning`, `give WandOfDisintegration`, `give EtherealChains`; each shows its effect.

**B8. Screen flash.** `GameScene.flash` has a light and a dark mode, and the Fader is a full-screen block on the UI camera, so it
would be captured into the UI surface as a solid sheet. Event "flash" carries colour only.
Proposal: exclude Fader from UI capture, put the mode in `b` (0 additive, 1 normal), and have the client show a brief vignette with
alpha capped at 0.35 and no more than 3 flashes a second. Story-relevant dark flashes (YogFist.DarkFist) keep their tint.

**B9. Hero state is invisible in first person.** Burning, frozen, paralysed, invisible, levitating, blinded, vertigo, charmed and
rooted are shown on a sprite the player cannot see.
Proposal: hand tint and a screen-edge effect per CharSprite.State, plus the buff row on the wrist. Buffs without a State (Blindness, Vertigo, Roots,
Charm, Hex, Slow) use the `buffs` list. Blindness and darkness are already reflected in the FOV.

**B10. Swing attacks need the game's own rules.** Reach weapons (Spear 2, Glaive 2, Whip 3), charm, invisibility, and
neutral or hidden targets make "adjacent" wrong. `Hero.canAttack` is the rule.
Proposal: add a list of attackable char ids to StatePlayer; a swing picks the nearest of them within 60 degrees and sends HandleCell. Never swing at
kinds 2 and 3 or at a disguised mimic. During Targeting a swing picks the target cell for melee abilities.

**B11. Right click menu.** `RightClickMenu` opens on HandleCell button 1 and on inventory right clicks at the last hover
position. It is not a Window and closes when the pointer hovers outside it.
Proposal: the bridge sets the hover position to the panel centre before a right click, exports the menu as kind 7, and the client
suppresses hovers outside it until it closes.

**B12. Vault stealth quest.** `VaultLevel` is won by reading scan cones, lasers and patrols. `VaultSentry` and `VaultLaser`
announce next turn's cells with TargetedCell. Walking on its stairs does nothing; the EscapeCrystal is the exit.
Proposal: B3's floor tiles plus a mob facing marker (Chars flipH gives only two directions). Test in both view modes.

## C. Significant: features hard to use, or lost polish that matters

**C1. Music playlists depend on a completion callback.** Region music is a playlist (`Music.playTracks`): the next track starts only when the
player reports the end of the current one. The bridge being written already times this from the ogg length (`BridgeAudio.RemoteMusic.checkEnd`,
read but not run), so no protocol change is needed. The client must stop at the end of a non-looping track and must not loop by itself.
Fades (`fadeOut`, 16 call sites) arrive as many volume ops.
Test: stand on floor 1 past the end of a track; the next one starts, with no overlap and no long silence.

**C2. Compass.** `SPD/ui/Compass.java` uses the 2D camera scroll and map north, so its needle is wrong in VR.
Proposal: hide the UI one, draw a floor or wrist needle to the exit, or to the entrance once the Amulet is held, only if that cell is visited or mapped.
`Statistics.amuletObtained` must be added to StatePlayer.

**C3. Camera focus.** `panFollow` and `panTo` point the player at a new enemy, a directed ally (hawk, shadow clone, light ally, ghost), or the hero.
Proposal: Event "focus"(charId or cell). First person shows an arrow; the diorama glides.

**C4. Hold means something else.** Holding a key on `wait` starts a full rest, `examine` held or pressed twice
searches, `inventory` held opens the quick bag. DESIGN maps A tap to wait and A hold to search.
Proposal: A tap = `wait` press and release in one tick; A hold = `examine` held past 0.5 s, sent by the bridge as a direct search; Y = `rest`.

**C5. Fading and animated tilemaps.** PrisonBossLevel.FadingTraps fades from 0.4 alpha after it has left the level's list.
CustomTiles has no alpha. Proposal: add `f32 alpha` and read the live Tilemap.

**C6. Mining.** In MiningLevel any clicked wall, crystal or boulder is walked to and mined, so a stray ray click costs turns.
Proposal: highlight mineable cells in a distinct colour, and accept a pickaxe swing at the wall in front.

**C7. Quickslots.** The number shown depends on UI width; using a slot twice auto-aims at the last target; long press reassigns.
Proposal: fixed UI width so that all 6 slots exist; item wheel: letting the stick go = use, again = auto-aim; holding the trigger on a slot of the hot bar = reassign.

**C8. Tapping outside a window closes it** in 2D. Region quads have no outside. Proposal: B, and a trigger press on the world while a
window is open, both send `back`. WndTextInput, WndHardNotification (countdown), WndStory (brief delay), WndResurrect and
WndOptions from Chasm (0.2 s guard) ignore early dismissal by design.

**C9. Direct children of the scene.** Banner, BadgeBanner, PickedUpItem, Toast, Tooltip, level-up stars and the two game-over
buttons are not Windows. Regions kinds 9, 10 and 11 must cover them, and the buttons must take clicks.

**C10. Tutorial wording.** `SPDSettings.intro` hides the HUD until the first guide page is closed. Its hints describe taps or keys.
Proposal: keep the original flow and add a separate VR controls card in the lobby and on the wrist. Do not edit game text.

**C11. Links and file pickers.** `openURI` has 5 call sites (About, News twice, Supporter, support prompt). The android-host being written opens
them with an ACTION_VIEW intent, which leaves the VR app and therefore pauses it; that must save (A9) and resume cleanly. Local backup needs a
folder picker; android-host has a `BackupFolder` class that this review did not assess.
Test: open a link from About, return, and continue.

**C12. FloatingText and markup.** Damage numbers combine text with an icon image; RenderedTextBlock has highlights and
needs CJK and Cyrillic glyphs. Visuals cls 2 has one string and colour. Proposal: draw icons as separate visuals and use a dynamic font with a wide
fallback. UI text is captured as pixels, so it is unaffected.

**C13. Shake** must move the world a few millimetres at most, never the head, and respect the original screen shake setting.

**C14. Sound position.** `Sample.play` has no cell, so only sounds the bridge can attribute are spatial. Proposal: attribute to the acting Char when known,
otherwise play centred. Do not guess: a wrong direction misleads the player.

**C15. Vibration** exists only on long press (`Button.java:171`) and in settings; combat haptics come from Events.

## D. Settings and features with no VR meaning

| Original | Suggested handling |
|---|---|
| fullscreen, landscape, UI mode, UI scale, zoom, camera follow | host reports them unsupported where the platform allows, otherwise ignored |
| visual grid | GridTileMap is not exported; client draws its own grid from the setting value, or ignores |
| brightness | alters fogARGB only; client also applies it to exposure |
| key and controller bindings, controller sensitivity | leave reachable, no effect; hide the controller entry by reporting none connected |
| hold-move sensitivity | client repeat rate for the stick |
| music, sound volume and mute | already applied by the original before the bridge sees the volume; do not apply twice |
| hover tooltips (30 files) | ray hover, phase 3 |

## Proposed protocol additions (all additive; owners decide)

| Message | Addition | Gap |
|---|---|---|
| Chars | f32 lift; u16 flags with additive and disguised bits | B1 B4 B6 |
| StatePlayer | bool amuletHeld; list of attackable char ids | B10 C2 |
| CustomTiles | f32 alpha | C5 |
| Event | "focus"; flash `b` = blend mode | B8 C3 |
| Cells, Level | rule: unknown cells carry no other information | B2 |

## Proposed debug commands

The current list cannot reach talents, subclasses, status effects or endings quickly.
`level <n>` | `subclass <NAME>` | `ability <Class>` | `talent <NAME> <points>` | `hp <n>` | `buff <Class> [turns]` |
`trap <Class> <cell>` | `plant <Class> <cell>` | `blob <Class> <cell> <amount>` | `room <RoomClass>` (level containing it) |
`feeling <NAME>` | `challenges <mask>` | `unlock <Badge|all>` | `amulet` (give it and start the ascent) | `tp <cell>` | `turns <n>`.
Tests below that need one of these are marked with a dagger (†). All debug runs must use a separate save directory.
