# 05 Levels

Default carriage: Level (5), Cells (6), CustomTiles (7), Heaps, Traps, Plants, Visuals. Default test: `goto <depth> [branch]`, `reveal`, walk every room;
compare the map with `dumplevel <file>`.

## Levels (`SPD/levels`)

| Class | Depth | Special |
|---|---|---|
| SewerLevel | 1 to 4 | also holds the surface exit on depth 1; Sink and Flow visuals |
| SewerBossLevel | 5 | Goo; exit locked until it dies |
| PrisonLevel | 6 to 9 | torches; the ghost and candle quests change its music |
| PrisonBossLevel | 10 | Tengu; the map changes mid fight (gap A5) |
| CavesLevel | 11 to 14 | ore veins, sparkles |
| CavesBossLevel | 15 | DM300, pylons, gate, energy on the floor |
| MiningLevel | 11 to 14, branch 1 | mining (gap C6); dark borders; confirmation on leaving |
| CityLevel | 16 to 19 | smoke, green flames |
| CityBossLevel | 20 | DwarfKing, then the imp's shop |
| VaultLevel | 16 to 19, branch 1 | gap B12; exit only by EscapeCrystal |
| HallsLevel | 21 to 24 | view distance shrinks with depth |
| HallsBossLevel | 25 | Yog; view distance 4 or less; confirms before leaving |
| LastLevel | 26 | the Amulet; view distance 4 |
| LastShopLevel | none | `Dungeon.newLevel()` never creates it; only a tile check refers to it. No VR work |
| DeadEndLevel | error fallback | `goto 27` |
| RegularLevel, Level, Terrain, Patch | base classes and data | |

LevelTransition types: SURFACE, REGULAR_ENTRANCE, REGULAR_EXIT, BRANCH_ENTRANCE, BRANCH_EXIT. A transition can cover several cells.
Feelings: NONE, CHASM, WATER, GRASS, DARK, LARGE, TRAPS, SECRETS. They are data for lighting mood; DARK lowers the view distance.

## Terrain ids

All 40 need a 3D piece. baseTile, raisedTile and featureTile choose the exact texture.

| Group | Ids |
|---|---|
| Floor | EMPTY 1, GRASS 2, EMPTY_WELL 3, EMBERS 9, PEDESTAL 11, EMPTY_SP 14, EMPTY_DECO 20, WATER 29 |
| Pit | CHASM 0: shows depth below, edges stitched to neighbours |
| Solid | WALL 4, WALL_DECO 12, BARRICADE 13, STATUE 25, STATUE_SP 26, BOOKSHELF 27, REGION_DECO 33, REGION_DECO_ALT 34, MINE_CRYSTAL 35, MINE_BOULDER 36 |
| Doors | DOOR 5, OPEN_DOOR 6, LOCKED_DOOR 10, CRYSTAL_DOOR 31, HERO_LKD_DR 38; orientation comes from neighbouring walls |
| Stairs | ENTRANCE 7, ENTRANCE_SP 37, EXIT 8, LOCKED_EXIT 21, UNLOCKED_EXIT 22 |
| Tall | HIGH_GRASS 15, FURROWED_GRASS 30: both block sight; must not block the ray |
| Usable | WELL 24, ALCHEMY 28 |
| Secret | SECRET_DOOR 16, SECRET_TRAP 17: never sent as such |
| Traps | TRAP 18, INACTIVE_TRAP 19 |
| Invisible helpers | CUSTOM_DECO 23, CUSTOM_DECO_EMPTY 32, CUSTOM_DECO_WTR 39: draw only the custom tilemap on top |

Changes in play: doors open, grass is trampled and furrowed, water freezes or evaporates, barricades burn, walls are mined, statues shatter.

## Features and special flows

| Feature | Source | VR side |
|---|---|---|
| Chasm | features/Chasm.java | walking in asks for confirmation; fall uses InterlevelScene FALL; fade, do not simulate falling |
| Door, HighGrass | features | leave and open sounds; grass drops seeds and dew |
| Maze | features | layout only |
| Wells | blobs/WellWater | drink by walking in; throw items by targeting |
| Alchemy pot | terrain 28 | opens AlchemyScene |
| Shops | ShopRoom | heaps FOR_SALE show prices; TITLE from Heaps |
| Graves, remains, chests | items/Heap | Heap.Type: HEAP, FOR_SALE, CHEST, LOCKED_CHEST, CRYSTAL_CHEST, TOMB, SKELETON, REMAINS |

## Rooms (`SPD/levels/rooms`)

Rooms are generation code. They need no protocol of their own; the list is for checking that each one's contents look right. `room` † jumps to one.

Special: ArmoryRoom, CryptRoom, CrystalChoiceRoom, CrystalPathRoom, CrystalVaultRoom, DemonSpawnerRoom (custom floor), GardenRoom (light shafts), LaboratoryRoom (pot), LibraryRoom, MagicWellRoom,
MagicalFireRoom (EternalFire wall), PitRoom, PoolRoom (piranhas), RunestoneRoom, SacrificeRoom (SacrificialFire), SentryRoom, ShopRoom, StatueRoom, StorageRoom (barricade), ToxicGasRoom (ToxicVent, gas), TrapsRoom,
TreasuryRoom, WeakFloorRoom (hidden well; fall into a PitRoom), SpecialRoom.

Secret: RatKingRoom (custom tiles), SecretArtilleryRoom, SecretChestChasmRoom, SecretGardenRoom, SecretHoardRoom, SecretHoneypotRoom, SecretLaboratoryRoom, SecretLarderRoom, SecretLibraryRoom, SecretMazeRoom,
SecretRunestoneRoom, SecretSummoningRoom, SecretWellRoom, SecretRoom.

Quest: MassGraveRoom, RitualSiteRoom, RotGardenRoom (Wandmaker), BlacksmithRoom, AmbitiousImpRoom, MineEntrance, MineGiantRoom, MineLargeRoom, MineSmallRoom, MineSecretRoom.

Vault: VaultEntranceRoom, VaultFinalRoom, VaultTokensRoom, VaultLasersRoom, VaultCircleRoom, VaultCrossRoom, VaultRingRoom, VaultRingsRoom, VaultLongRingsRoom, VaultQuadrantsRoom, VaultHallwayRoom,
VaultAlternatingFireRoom, VaultEnemyCenterRoom, VaultSimpleEnemyTreasureRoom, VaultLongRoom, VaultRoom. Treasure: VaultBookcaseTreasureRoom, VaultCircleScanTreasureRoom, VaultFlamePathRoom,
VaultFlamesTreasureRoom, VaultHardLaserTreasureRoom, VaultLaserTreasureRoom, VaultManyScansRoom, VaultMultipleEnemyTreasureRoom, VaultSingleEnemyTreasureRoom, VaultTreasureRoom.

Sewer boss: SewerBossEntranceRoom, SewerBossExitRoom, GooBossRoom, DiamondGooRoom, ThickPillarsGooRoom, ThinPillarsGooRoom, WalledGooRoom.

Standard: 40 classes, most with entrance (20) and exit (22) versions, plus 8 connection rooms. Ones with unusual visuals: AquariumRoom, BurnedRoom, CavesFissureRoom, CellBlockRoom, ChasmBridgeRoom, ChasmRoom, CircleBasinRoom, CirclePitRoom, FissureRoom,
GrassyGraveRoom, HallwayRoom, LibraryHallRoom, LibraryRingRoom, SegmentedLibraryRoom, MinefieldRoom, PlatformRoom, RegionDecoBridgeRoom, RitualRoom, SewerPipeRoom, SkullsRoom, StatuesRoom, StudyRoom, SuspiciousChestRoom (may be a mimic),
WaterBridgeRoom, ImpShopRoom.

Builders and painters decide layout only. Check them by comparing `dumplevel` between the desktop original and the VR host on the same seed.

## Custom tilemaps

Carried by CustomTiles; layer 0 lies on the floor, 1 stands like terrain, 2 hangs like a wall top. Overhangs should be at wall height, not flat.

| Where | Classes |
|---|---|
| tiles/custom | Carpet |
| PrisonBossLevel | FadingTraps (gap C5), ExitVisual, ExitVisualWalls |
| CavesBossLevel | CityEntrance, EntranceTerrain, EntranceOverhang, ArenaVisuals |
| CityBossLevel | CustomGroundVisuals, CustomTerrainVisuals, CustomWallVisuals |
| HallsBossLevel | CenterPieceVisuals, CenterPieceWalls |
| LastLevel | CustomFloor, CenterPieceVisuals, CenterPieceWalls |
| MiningLevel | BorderTopDarken, BorderWallsDarken |
| SewerBossExitRoom, GooBossRoom | SewerExit, SewerExitOverhang, GooNest |
| DemonSpawnerRoom, WeakFloorRoom | CustomFloor, HiddenWell |
| MassGraveRoom, RitualSiteRoom | Bones, MassGraveDeco, StatueRaised, RitualMarker, Table |
| BlacksmithRoom, MineEntrance | QuestEntrance, SmithyVisuals, FurnaceOverhang, QuestExit |
| AmbitiousImpRoom, VaultEntranceRoom | QuestEntrance, WallBanners, EntranceBarrier, QuestEntranceInternal |
| VaultTokensRoom, VaultFinalRoom | TokenDoorFloor, MarkerTiles, FinalRoomDoor, FinalRoomDoorOverhang, VaultTreasure |
| RatKingRoom | RatKingRoomDeco, RatKingStatues, StatueOverhang |

Tilemap classes that build the 2D picture (`SPD/tiles`): DungeonTilemap, DungeonTerrainTilemap, DungeonTileSheet, DungeonWallsTilemap, RaisedTerrainTilemap, TerrainFeaturesTilemap, WallBlockingTilemap, WallOcclusionTilemap (corner shadows; decorative), FogOfWar, GridTileMap, CustomTilemap. Only their indices are exported.

## Blobs (`SPD/actors/blobs`)

Drawn by a BlobEmitter, so they arrive as particles in Visuals layer 7. Particles are a few pixels each; in first person fill the cell with a soft volume
so that the edge of a gas cloud is clear. Test: `blob` †, or throw the item in brackets.

| Harmful | Alchemy, wells and helpers |
|---|---|
| Fire (PotionOfLiquidFlame), Inferno, Freezing (PotionOfFrost), Blizzard, Electricity, ToxicGas, CorrosiveGas, ConfusionGas, ParalyticGas, StenchGas, StormCloud, Web, GooWarn, VaultFlameTraps, SacrificialFire | Alchemy, WellWater, WaterOfHealth, WaterOfAwareness, Foliage, Regrowth, SmokeScreen, Blob |

Declared elsewhere: Tengu.FireBlob and ShockerBlob, HallowedGround.HallowedTerrain, WallOfLight.LightWall, SkeletonKey.KeyWall, CavesBossLevel.PylonEnergy, WeakFloorRoom.WellID, MagicalFireRoom.EternalFire, ToxicGasRoom.ToxicGasSeed.
SmokeScreen, LightWall and KeyWall block sight or movement, so they must look solid.

## Traps (`SPD/levels/traps`)

Carried by Traps (11), hidden ones not at all; the picture is chosen by colour and shape. Test: `trap` †, step on it, and disarm by throwing an item.
AlarmTrap, BlazingTrap, BurningTrap, ChillingTrap, ConfusionTrap, CorrosionTrap, CursingTrap, DisarmingTrap, DisintegrationTrap, DistortionTrap, ExplosiveTrap, FlashingTrap, FlockTrap, FrostTrap, GatewayTrap, GeyserTrap,
GnollRockfallTrap, GrimTrap, GrippingTrap, GuardianTrap, OozeTrap, PitfallTrap, PoisonDartTrap, RockfallTrap, ShockingTrap, StormTrap, SummoningTrap, TeleportationTrap, TenguDartTrap, ToxicTrap, WarpingTrap, WeakeningTrap, WornDartTrap, Trap (base);
also ToxicGasRoom.ToxicVent and VaultLevel.VaultFlameTrap.
Never hidden: DisintegrationTrap, GrimTrap, PoisonDartTrap, RockfallTrap, WornDartTrap. TeleportationTrap, WarpingTrap, GatewayTrap and PitfallTrap move the hero: cut or fade the rig.
TenguDartTrap cannot be found by searching; the fight shows it briefly through FadingTraps.

## Plants (`SPD/plants`)

Carried by Plants (12) with `image`; seeds are items thrown or planted. Test: `give <Plant>.Seed` if the command accepts nested names, or `plant` †.
Sungrass, Fadeleaf (teleports), Icecap, Firebloom, Sorrowmoss, Swiftthistle (time bubble: everything else stops), Blindweed, Stormvine, Earthroot, Mageroyal, Starflower, Rotberry (quest), BlandfruitBush, Plant (base).
The same plants act differently for a WARDEN.
