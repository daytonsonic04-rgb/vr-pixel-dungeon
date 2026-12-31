# 06 Items

Default carriage: heaps in Heaps (10), flight in Visuals (8), quickslots and equipment in StatePlayer (13), everything else in panels.
Default test: `give <ItemClass>`, open the bag, use every action button, put it in a quickslot, use it from the wheel, throw it, pick it up.
Every item also has drop and throw. "Cell" means targeting, "item" means an item picker, "window" its own dialog.

## General (`SPD/items`)

| Class | Actions and interaction |
|---|---|
| Amulet | END opens AmuletScene; picking it up starts the ascent |
| Ankh | BLESS with a full Waterskin; revives automatically, or WndResurrect |
| ArcaneResin, LiquidMetal, Stylus | item |
| BrokenSeal | AFFIX: item; INFO window |
| KingsCrown | WEAR: WndChooseAbility |
| TengusMask | WndChooseSubclass |
| Honeypot | shatter, or throw: releases a Bee |
| Torch | light: larger view radius; the VR light radius follows lightRadius |
| Waterskin | drink, collects Dewdrop |
| Dewdrop, Gold, EnergyCrystal | collected on contact |
| LostBackpack | appears after an unblessed revival; pick it up to recover items |
| Heap | see Heap.Type in 05 |
| Item, EquipableItem, KindOfWeapon, KindofMisc, Generator, Recipe, ItemStatusHandler | base classes and data. KindofMisc and KindOfWeapon ask which slot to replace |

## Equipment

| Group | Classes | Notes |
|---|---|---|
| Armour | Armor, ClothArmor, LeatherArmor, MailArmor, ScaleArmor, PlateArmor | changes the hero sprite tier; Armor DETACH for the seal |
| Class armour | ClassArmor, WarriorArmor, MageArmor, RogueArmor, HuntressArmor, DuelistArmor, ClericArmor | ABILITY: see 03; TRANSFER: item |
| Glyphs | Affection, AntiMagic, Brimstone, Camouflage, Entanglement, Flow, Obfuscation, Potential, Repulsion, Stone, Swiftness, Thorns, Viscosity | item glow colour; Repulsion pushes |
| Armour curses | AntiEntropy, Bulk, Corrosion, Displacement (teleports the hero), Metabolism, Multiplicity, Overgrowth, Stench | |
| Enchantments | Blazing, Blocking, Blooming, Chilling, Corrupting, Crystal, Elastic, Eldritch, Grim, Kinetic, Lucky, Projecting (reach through walls), Shocking, Unstable, Vampiric, Venomous, Vorpal | glow on the held weapon |
| Weapon curses | Annoying, Dazzling, Displacing, Explosive, Friendly, Polarized, Pressurized, Sacrificial, Wayward, Wondrous | |
| Rings | Ring, RingOfAccuracy, RingOfArcana, RingOfElements, RingOfEnergy, RingOfEvasion, RingOfForce (ABILITY for a duelist), RingOfFuror, RingOfHaste, RingOfMight, RingOfSharpshooting, RingOfTenacity, RingOfWealth | passive |
| Melee | see below | swing (gap B10) |

Melee weapons and the duelist ability of each. All but the "no target" ones ask for a cell.

| Ability kind | Weapons |
|---|---|
| cleave | WornShortsword, Shortsword, Sword, Longsword, Greatsword |
| heavy blow | Cudgel, HandAxe, Mace, BattleAxe, WarHammer |
| sneak (blinks) | Dagger, Dirk, AssassinsBlade |
| spike | Spear (reach 2), Glaive (reach 2) |
| lunge (moves) | Rapier, Katana |
| combo strike | Gloves, Sai, Gauntlet |
| harvest | Sickle, WarScythe |
| guard, no target | RoundShield, Greatshield |
| own ability | Quarterstaff, Scimitar, Flail, Crossbow, Whip (reach 3): no target; RunicBlade, Greataxe: target |
| none | MagesStaff (IMBUE: item; zaps like a wand), MeleeWeapon (base) |

## Ranged

| Group | Classes |
|---|---|
| Bow | SpiritBow, Weapon (base) |
| Thrown | MissileWeapon (base), ThrowingStone, ThrowingKnife, ThrowingSpike, Shuriken, FishingSpear, ThrowingClub, ThrowingSpear, Kunai, Bolas, Javelin, Tomahawk, HeavyBoomerang (returns), Trident, ThrowingHammer, ForceCube |
| Darts | Dart (TIP: item), TippedDart (CLEAN), AdrenalineDart, BlindingDart, ChillingDart, CleansingDart, DisplacingDart, HealingDart, HolyDart, IncendiaryDart, ParalyticDart, PoisonDart, RotDart, ShockingDart. Used with a Crossbow |

VR: throw gesture or ray. The projectile follows MissileSprite, not the hand's physics.

## Wands (`items/wands`), action ZAP: cell

| Class | Visual |
|---|---|
| Wand, DamageWand, CursedWand | bases; CursedWand has dozens of random effects, including WndOptions and a level change |
| WandOfMagicMissile, WandOfFrost, WandOfCorruption, WandOfCorrosion, WandOfBlastWave, WandOfLivingEarth, WandOfWarding | MagicMissile bolts; Blast Wave pushes, Living Earth and Warding create allies |
| WandOfFireblast, WandOfRegrowth | cones; charge depends on distance |
| WandOfLightning | Lightning arcs |
| WandOfDisintegration, WandOfPrismaticLight, WandOfTransfusion | Beam |

## Artifacts (`items/artifacts`)

| Class | Actions |
|---|---|
| Artifact | base |
| AlchemistsToolkit | BREW opens AlchemyScene; ENERGIZE window |
| CapeOfThorns | passive |
| ChaliceOfBlood | PRICK, confirms when dangerous |
| CloakOfShadows | STEALTH toggle |
| DriedRose | SUMMON, DIRECT (cell), OUTFIT (window with item pickers) |
| EtherealChains | CAST: cell; pulls the hero or an enemy |
| HolyTome | CAST: WndClericSpells |
| HornOfPlenty | SNACK, EAT, STORE (item) |
| LloydsBeacon | ZAP (cell), set, return (changes level) |
| MasterThievesArmband | STEAL: cell; also steals in shops |
| SandalsOfNature | FEED (item), ROOT (cell) |
| SkeletonKey | INSERT: cell, on doors and floor |
| TalismanOfForesight | SCRY: cell; reveals a cone |
| TimekeepersHourglass | ACTIVATE: window; time stop freezes everything else |
| UnstableSpellbook | READ (window), ADD (item) |

## Consumables

Unidentified potions, scrolls and rings show a random look: Heaps and slots must use the title and icon sent, never the class name.

| Group | Classes | Interaction |
|---|---|---|
| Potions | Potion, PotionOfHealing, PotionOfExperience, PotionOfStrength, PotionOfMindVision, PotionOfInvisibility, PotionOfLevitation, PotionOfHaste, PotionOfPurity, PotionOfFrost, PotionOfLiquidFlame, PotionOfToxicGas, PotionOfParalyticGas | DRINK, or throw; harmful known ones confirm |
| Exotic potions | ExoticPotion, PotionOfCleansing, PotionOfCorrosiveGas, PotionOfDivineInspiration (window), PotionOfDragonsBreath (cell), PotionOfEarthenArmor, PotionOfMagicalSight, PotionOfMastery (item), PotionOfShielding, PotionOfShroudingFog, PotionOfSnapFreeze, PotionOfStamina, PotionOfStormClouds | |
| Brews | Brew, AquaBrew, BlizzardBrew, CausticBrew, InfernalBrew, ShockingBrew, UnstableBrew | throw only: cell |
| Elixirs | Elixir, ElixirOfAquaticRejuvenation, ElixirOfArcaneArmor, ElixirOfDragonsBlood, ElixirOfFeatherFall, ElixirOfHoneyedHealing, ElixirOfIcyTouch, ElixirOfMight, ElixirOfToxicEssence | drink |
| Scrolls | Scroll, InventoryScroll, ScrollOfIdentify, ScrollOfRemoveCurse, ScrollOfTransmutation, ScrollOfUpgrade (window), ScrollOfTeleportation, ScrollOfMagicMapping, ScrollOfMirrorImage, ScrollOfRage, ScrollOfRecharging, ScrollOfRetribution, ScrollOfLullaby, ScrollOfTerror | first four: item, with a confirmation if cancelled while unidentified |
| Exotic scrolls | ExoticScroll, ScrollOfAntiMagic, ScrollOfChallenge, ScrollOfDivination (window), ScrollOfDread, ScrollOfEnchantment (item, then window), ScrollOfForesight, ScrollOfMetamorphosis (two windows), ScrollOfMysticalEnergy, ScrollOfPassage (changes level), ScrollOfPrismaticImage, ScrollOfPsionicBlast, ScrollOfSirensSong (cell) | |
| Stones | Runestone, InventoryStone, StoneOfAggression, StoneOfBlast, StoneOfBlink (moves the hero), StoneOfClairvoyance, StoneOfDeepSleep, StoneOfFear, StoneOfFlock, StoneOfShock: thrown. StoneOfAugmentation (window), StoneOfDetectMagic, StoneOfEnchantment, StoneOfIntuition (window): item | |
| Spells | Spell, TargetedSpell, InventorySpell, PhaseShift, ReclaimTrap, TelekineticGrab, WildEnergy: cell. Alchemize (window), CurseInfusion, MagicalInfusion, Recycle: item. BeaconOfReturning (window, changes level), SummonElemental (IMBUE), UnstableSpell | |
| Bombs | Bomb, ArcaneBomb, Firebomb, FlashBangBomb, FrostBomb, HolyBomb, Noisemaker, RegrowthBomb, ShrapnelBomb, SmokeBomb, WoollyBomb | LIGHTTHROW: cell; the fuse burns on the heap; make the blast radius readable |
| Food | Food, Berry, Blandfruit (cook in alchemy), ChargrilledMeat, FrozenCarpaccio, MeatPie, MysteryMeat, Pasty (looks change on holidays), PhantomMeat, SmallRation, StewedMeat, SupplyRation | EAT |

## Carried and quest items

| Group | Classes |
|---|---|
| Bags | Bag, VelvetPouch, ScrollHolder, PotionBandolier, MagicalHolster: tabs; using one from a quickslot opens WndQuickBag |
| Keys | Key, IronKey, GoldenKey, CrystalKey, WornKey (support prompt): used by clicking a door or chest; counts are in the menu pane |
| Quest | CeremonialCandle (place at the ritual site), CorpseDust (wraiths follow), Embers, DarkGold, Pickaxe (mining, gap C6), DwarfToken, EscapeCrystal (USE: window, item picker, changes level), ImpStatue, VaultBeacon (teleports to the entrance), GooBlob, MetalShard |
| Remains | RemainsItem, SealShard, BrokenStaff, CloakScrap, BowFragment, BrokenHilt, TornPage: found where an earlier hero died; USE |
| Trinkets | Trinket, TrinketCatalyst (WndTrinket, also reopened on load), ChaoticCenser, CrackedSpyglass, DimensionalSundial (uses the real clock), ExoticCrystals, EyeOfNewt, FerretTuft, MimicTooth, MossyClump, ParchmentScrap, PetrifiedSeed, RatSkull, SaltCube, ShardOfOblivion (IDENTIFY: item), ThirteenLeafClover, TrapMechanism, VialOfBlood, WondrousResin |
| Journal | Guidebook, GuidePage, AlchemyPage, RegionLorePage, DocumentPage: picked up into the journal |

## Alchemy

`Recipe` holds 23 one-ingredient, 13 two-ingredient and 3 three-ingredient recipes. All happen in AlchemyScene panels.
Test: seed to potion (three seeds), scroll to stone, bomb with an ingredient, trinket from a catalyst, energising items, and the repeat button.
