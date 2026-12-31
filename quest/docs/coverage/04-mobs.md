# 04 Mobs, bosses and NPCs

Default carriage: Chars (9). Attacks at range add Visuals (8) and Sound (16); warnings use Visuals layer 11.
Default VR duty: extruded sprite standing on the floor of its cell, billboard health bar, correct kind, death animation, name from the examine window.
Default test: `newgame WARRIOR 1`, `god on`, `spawn <Class> <visible cell>`, watch it approach, attack and die.
Sources: `SPD/actors/mobs/<Class>.java`, sprites in `SPD/sprites`.

## Sewers

| Class | Special mechanic or visual | VR check |
|---|---|---|
| Rat, Albino, Snake, Gnoll, Crab | melee only | baseline |
| Swarm | splits when hit | clones appear with a push |
| Slime, CausticSlime | damage cap; acid | |
| HermitCrab | slower, tougher crab that always drops armour | |
| GnollExile | neutral until provoked, longer reach | kind changes 2 to 1 in play |
| FetidRat, GnollTrickster, GreatCrab | Ghost quest minibosses: gas, darts, blocks attacks it can see coming | StenchGas; darts as projectiles |
| Goo | boss: pumps up, then a wide attack | GooWarn blob on the floor is the warning; gap B3. `goto 5` |

## Prison

| Class | Special | VR check |
|---|---|---|
| Skeleton | explodes on death | bones burst |
| Thief, Bandit | steals and flees | |
| DM100 | lightning at range | Lightning visual (gap B7) |
| Guard | pulls with Chains | hero is dragged: Pushing, rig follows |
| Necromancer (NecroSkeleton), SpectralNecromancer | summons; beams heal to the minion | |
| Tengu | boss: teleports, bombs, fire, shocker; three arena states | gap A5. `goto 10` |

## Caves

| Class | Special | VR check |
|---|---|---|
| Bat | fast, erratic, drains | flying flag |
| Brute, ArmoredBrute | enrages at death with a shield | |
| Shaman (RedShaman, BlueShaman, PurpleShaman) | coloured bolts | |
| Spinner | webs, poison, retreats | Web blob; perspectiveRaise 0 |
| DM200, DM201 | vents gas; DM201 is stationary | |
| DM300, Pylon | boss: gas, falling rocks, supercharge from pylons | PylonEnergy blob; rock warnings; shake. `goto 15` |

## Dwarf city

| Class | Special | VR check |
|---|---|---|
| Ghoul | revives beside a partner | downed pose |
| Elemental (FireElemental, FrostElemental, ShockElemental, ChaosElemental, NewbornFireElemental, AllyNewBornElemental) | ranged element; the newborn is a quest target with a delayed fireball | warning cells |
| Warlock | debuff bolts | |
| Monk, Senior | fast attacks, focus parry | |
| Golem | teleports itself and the hero | |
| DwarfKing (DKGhoul, DKMonk, DKWarlock, DKGolem) | boss: summons from pedestals, immobile phase, link beams | `goto 20` |

## Demon halls

| Class | Special | VR check |
|---|---|---|
| RipperDemon, DemonSpawner | leaps to a marked cell; spawners are bulbs | gap B4, layer 11 |
| Succubus | charms, blinks | |
| Eye | charges, then a long beam | Beam visual and charge cue |
| Scorpio, Acidic | keeps its distance | |
| YogDzewa (Larva, YogRipper, YogEye, YogScorpio) | boss: beams, summons, darkness that shrinks the view | viewDistance falls to 1; `goto 25` |
| YogFist (BurningFist, SoiledFist, RottingFist, RustedFist, BrightFist, DarkFist) | one fist per phase, each with its own terrain effect | flashes (gap B8) |

## Anywhere

| Class | Special | VR check |
|---|---|---|
| Mimic, GoldenMimic, CrystalMimic, EbonyMimic | disguised: the first three as chests; EbonyMimic is nearly transparent and named as something else while hidden | gap B1 |
| Statue, ArmoredStatue | carries a visible weapon or armour | dormant until approached |
| Piranha, PhantomPiranha | only in water; dies on land | below the water surface; raise 0.2 |
| Wraith, TormentedSpirit | appear from graves | tint; the spirit can be cleansed |
| Bee | from Honeypot; attacks or defends | |
| RotHeart, RotLasher | RotGardenRoom quest | rooted |
| CrystalWisp, CrystalGuardian, CrystalSpire | crystal mine variant; spire erupts crystals | coloured variants; warning cells; `goto <depth> 1` |
| GnollGuard, GnollSapper, GnollGeomancer | gnoll mine variant; rockfalls | warning lines; scale 1.25 |
| FungalSpinner, FungalSentry, FungalCore | fungal mine variant | Regrowth blob |
| DelayedRockFall | an Actor, not a mob: falling rocks after a delay | warning cells, then rocks from above |
| Mob, MobSpawner | base classes | |

## Vault (`actors/mobs/quest/vault`)

VaultRat, VaultSkeleton, VaultShaman, VaultGhoul, VaultDM100, VaultDM200, VaultGolem, VaultElemental: normal mobs that patrol, lose track of the hero and report
an alert. EmoIcons (Visuals layer 14) and their facing are the information the player plans with, so they need to be large and readable.
VaultBossElemental: boss with several telegraphed special attacks; scale is large and it floats.

## NPCs and allies (`actors/mobs/npcs` and elsewhere)

| Class | Interaction | Test |
|---|---|---|
| Ghost | quest, then WndSadGhost | `newgame`, `goto 2` to `goto 4` |
| Wandmaker | three quests, WndWandmaker | `goto 7` to `goto 9` |
| Blacksmith | mine quest, WndBlacksmith | `goto 12` to `goto 14` |
| Imp | vault quest, or an older one, WndImpOld | `goto 17` to `goto 19` |
| Shopkeeper, ImpShopkeeper | buy, sell, buy back, talk; flees if attacked | `goto 6`, `goto 11`, `goto 16` (Shopkeeper); `goto 20` after the boss (ImpShopkeeper) |
| RatKing | asleep in a secret room; crown exchange | `goto 5` |
| Sheep | blocks a cell, speaks when touched | StoneOfFlock |
| MirrorImage, PrismaticImage | copies of the hero sprite; the latter waits in a buff | swap by clicking |
| DirectableAlly | base of GhostHero, ShadowAlly, HawkAlly, LightAlly | gap C3 |
| EarthGuardian, Ward, Lotus | wand allies; wards have tiers | Ward floats from tier 4 |
| Sentry | SentryRoom turret; charge beam | floats |
| VaultLaser, VaultSentry, VaultMirror, VaultTokenDoor | vault objects; mirror and door are visible outside the FOV; both are Property.OBJECT | click opens a dialog |
| NinjaLog, AfterImage, TransmogRat, Guardian, DustWraith | created by abilities, traps and quests | |
| NPC | base class | |

An ally is swapped with by walking into it. A swing must never hit an NPC (gap B10).
