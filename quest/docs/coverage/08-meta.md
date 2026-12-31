# 08 Runs, records, settings and endings

## Challenges (`SPD/Challenges.java`)

Nine flags chosen in WndChallenges, available after a first victory: champion_enemies, stronger_bosses, no_food, no_armor, no_healing, no_herbalism, swarm_intelligence, darkness, no_scrolls.
VR side: champion auras must be visible; darkness lowers the view distance to 2, so the client's lighting must not reveal more. Stronger bosses change warnings; retest gap B3. Test: `unlock VICTORY` † and `challenges <mask>` †.

## Seeds, dailies and random runs

| Feature | Source | VR |
|---|---|---|
| Custom seed | HeroSelectScene:639, DungeonSeed | gap A7; needs a first victory |
| Daily | HeroSelectScene:692 | needs correct UTC device time; one per day, later replays are marked |
| Random hero and challenges | WndRandomize | panel |
| Copy a seed | WndRanking | clipboard |
| Bones and remains | Bones.java | an earlier hero's item on that floor; never in dailies |

Test: the same seed on desktop and headset gives identical `dumplevel` output for all 26 depths and both branches.

## Badges (`SPD/Badges.java`)

Shown by BadgeBanner at unlock and in WndHero, WndRanking and JournalScene. Types: hidden, local, global, journal. The banner is a direct child of the scene (gap C9). 133 entries including hidden ones. Test: kill 10 rats.

## Rankings

RankingsScene shows 11 runs, WndRanking has tabs for statistics, items, badges and challenges, and WndScoreBreakdown the score. Records are written by `Rankings.submit` at death or victory, so a crash after death must not lose them. Test: die with `hp 1` †, open the entry.

## Journal

| Part | Contents |
|---|---|
| Notes | landmarks, keys, custom notes with text input |
| Catalog | 10 equipment and 12 consumable groups, seen and used counts |
| Bestiary | nine groups: regional, bosses, universal, rare, quest, neutral, ally, trap, plant |
| Document | 8 documents: adventurer's guide, alchemy guide, region intros, and five lore sets (sewers, prison, caves, city, halls) |
| Journal | saves the profile-wide parts |

Test: pick up a page; the journal button flashes; read it in WndJournal.

## Settings

WndSettings has display, UI, input, data, audio and language tabs. See section D of COVERAGE.md. Two that matter in VR: language (fonts, right-to-left text is drawn by the game) and system font. Vibration checks `Game.platform.supportsVibration()`.
New VR-only settings (view mode, snap turn, seated height, dominant hand, comfort vignette, flash cap) belong in a separate lobby panel, not in WndSettings.

## Saves (`SPD/GamesInProgress.java`)

One slot per hero class count: 6. Files `game<slot>/game.dat` and `depth<d>[-branch<b>].dat`. Saving happens on pause, on level change and when leaving. Test: gap A9; also fill all 6 slots and erase one.
Desktop saves are compatible because the code is the same; importing them is optional and must never touch the user's real desktop save folder.

## Tutorial

With `SPDSettings.intro` on: no exit from hero select, HUD hidden, guide pages placed in the first room, no unintentional finding of secrets, no hunger. It ends when the first guide page is closed (MenuPane:347, `GameScene.endIntro`). Test with an empty save directory.

## Shops, quests and other mid-run flows

Shops: click a heap to buy, the keeper to sell; steal with the armband; the keeper flees if attacked. Quests: Ghost (three), Wandmaker (three), Blacksmith (mine variants: crystal, gnoll, fungal), Imp (vault). Each has a WndQuest text and a reward window.

## Death, ascent and endings

| Event | Flow | Test |
|---|---|---|
| Death | red flash, banner, buttons for a new game or the menu; `heroDied` | `hp 1` † near an enemy |
| Blessed Ankh | revives on the spot with a flash | `give Ankh`, bless it |
| Unblessed Ankh | WndResurrect: keep two items; LostBackpack stays behind | as above |
| Amulet | pick it up on depth 26: AmuletScene | `goto 26` |
| End there | Dungeon.win, rankings | choose the first button |
| Ascent | AscensionChallenge buff: enemies grow stronger, with new penalties at 2, 4, 6 and 8 stacks; shopkeepers flee below depth 20; bosses stay dead | `amulet` †, walk up |
| Happy ending | SewerLevel surface transition with the Amulet: SurfaceScene, then RankingsScene | `goto 1` with the Amulet, take the stairs up |
| Leaving without it | a message; nothing happens | `goto 1`, take the stairs up |
| After a win | WndVictoryCongrats once | next title screen |

VR during the ascent: the compass points to the entrance (gap C2) and the hero can be slowed, so the rig speed must follow the sprite.
Depths 26 to 1 all have to be walkable upwards: each arrival is at the exit side of the level.
