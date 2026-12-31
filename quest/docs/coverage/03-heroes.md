# 03 Heroes

Default carriage: StatePlayer (13) and Chars (9); choices are made in panels. Default test: `newgame <CLASS> 1`. Gear, HP and
level setup needs the dagger (†) commands.

## Classes and subclasses

| Class | Subclasses | Special input or visual |
|---|---|---|
| WARRIOR | BERSERKER, GLADIATOR | BrokenSeal affix picker; Berserk action with flash; Combo window with finishers |
| MAGE | BATTLEMAGE, WARLOCK | MagesStaff imbue; SoulMark tint |
| ROGUE | ASSASSIN, FREERUNNER | CloakOfShadows toggle (Invisibility); Preparation target; Momentum action |
| HUNTRESS | SNIPER, WARDEN | SpiritBow targeting; SnipersMark action; sees and walks through grass |
| DUELIST | CHAMPION, MONK | weapon abilities; second weapon swap action; MonkEnergy window |
| CLERIC | PRIEST, PALADIN | HolyTome spell window; quick spell action |

The equipped weapon and off-hand come from StatePlayer; the Champion's second weapon should be the off-hand.
Unlocks: Badges UNLOCK_MAGE, UNLOCK_ROGUE, UNLOCK_HUNTRESS, UNLOCK_DUELIST, UNLOCK_CLERIC. Test: a locked class shows its unlock message.

ActionIndicator users (tag_action): SnipersMark, Preparation, Combo, Berserk, MonkEnergy, Momentum, HolyTome.TomeRecharge, MeleeWeapon.Charger.

## Armour abilities (`SPD/actors/hero/abilities`)

| Ability | Class | Target | Spawns or moves | VR notes |
|---|---|---|---|---|
| HeroicLeap | warrior | floor | hero jump | gap B4; ease the rig along the arc or blink, by comfort setting |
| Shockwave | warrior | direction | | cone and shake |
| Endure | warrior | none | | |
| ElementalBlast | mage | none | | radius by staff wand |
| WildMagic | mage | cell | | many wands in turn |
| WarpBeacon | mage | cell | teleport | may cross levels: InterlevelScene |
| SmokeBomb | rogue | floor | NinjaLog decoy | hero blinks; rig cut |
| DeathMark | rogue | mob | | |
| ShadowClone | rogue | directs the ally | ShadowAlly | gap C3 |
| SpectralBlades | huntress | mob | | fan of projectiles |
| NaturesPower | huntress | none | | |
| SpiritHawk | huntress | directs the ally | HawkAlly | gap C3; flies |
| Challenge | duelist | mob | pulls the player to a duel; others freeze | flash |
| ElementalStrike | duelist | mob | | effect by enchantment |
| Feint | duelist | floor | AfterImage | hero jump |
| AscendedForm | cleric | none | | aura and flash |
| Trinity | cleric | window, then varies | | Trinity.WndUseTrinity |
| PowerOfMany | cleric | mob or floor | LightAlly | gap C3 |
| Ratmogrify | any, from the RatKing | mob | TransmogRat | needs KingsCrown and the RatKing |

ArmorAbility is the base class. Test each with ClassArmor and charge †.

## Cleric spells (`SPD/actors/hero/spells`)

Cast from WndClericSpells. Targeted ones use TargetedClericSpell. Most need a talent † or subclass †.

| Kind | Spells |
|---|---|
| Target a cell | GuidingLight, Sunray, BlessSpell, HolyLance, HallowedGround, MnemonicPrayer, LayOnHands, Smite, WallOfLight, ShieldOfLight, BeamingRay, Flash |
| Pick an item | HolyIntuition (InventoryClericSpell) |
| Immediate | HolyWeapon, HolyWard, DivineSense, RecallInscription, Cleanse, Radiance, AuraOfProtection, DivineIntervention, Judgement, LifeLinkSpell, Stasis |
| Trinity forms | BodyForm, MindForm, SpiritForm |
| Base | ClericSpell, TargetedClericSpell, InventoryClericSpell |

WallOfLight and HallowedGround leave ground effects drawn by emitters (SpectralWallParticle and blobs).

## Talents (`Talent.java`)

Talents are bought in WndHero or WndInfoTalent, so no talent needs new input except those that add to a flow above. Ones with a visible or input effect:

| Talent | Effect to check in VR |
|---|---|
| SHIELD_BATTERY | zapping oneself (gap A2) |
| WIDE_SEARCH, ROGUES_FORESIGHT, HEIGHTENED_SENSES, DIVINE_SENSE, SEER_SHOT, ARCANE_VISION | reveal cells or show mobs outside the FOV; the client draws whatever is sent |
| POINT_BLANK, PROJECTILE_MOMENTUM | none beyond the bow |
| DOUBLE_JUMP | second leap |
| BODY_REPLACEMENT, SHADOW_STEP | SmokeBomb variations |
| REMOTE_BEACON, LONGRANGE_WARP, TELEFRAG | WarpBeacon variations |
| ALLY_WARP | click an ally to swap places |
| ASSASSINS_REACH | Preparation blink distance |
| CLOSE_THE_GAP | Challenge blink |
| COMBINED_LETHALITY, TWIN_UPGRADES, VARIED_CHARGE, SWIFT_EQUIP | champion weapon swap |
| BODY_FORM, MIND_FORM, SPIRIT_FORM | Trinity |
| BEAMING_RAY, LIFE_LINK, STASIS | PowerOfMany spells |
| STRONGMAN, HOLD_FAST and all others | numbers or text only |

Talent tiers unlock at levels 2, 7, 13 and 21 (`Talent.java:441`); the status pane blinks. Test: spend points in WndHero after `level` †.

## Buffs (`SPD/actors/buffs`)

Carried by StatePlayer.buffs for the hero and by CharSprite.State bits in Chars. Buffs that draw something:

| State bit | Buffs |
|---|---|
| BURNING | Burning |
| LEVITATING | Levitation |
| INVISIBLE | Invisibility, TimeStasis |
| PARALYSED | Paralysis, Frost, MagicalSleep, TimeStasis |
| FROZEN | Frost |
| ILLUMINATED | Light |
| CHILLED | Chill |
| DARKENED | Corruption, Doom, Challenge spectators |
| MARKED | SoulMark |
| HEALING | Healing |
| SHIELDED | Barrier |
| HEARTS | ScrollOfSirensSong and SummonElemental ally buffs (Charm itself sets no state) |
| GLOWING | AscendedForm, PowerOfMany's LightAlly |
| AURA | ChampionEnemy, Invulnerability (a Flare in the mob group, gap B7) |

Others with their own sprite effect: SuperNovaTracker (halo), Sleep (EmoIcon), HeroDisguise (changes the hero's sheet; the VR hands should follow), PinCushion (missiles stick; drop on death).
Buffs that change what the player sees: Blindness, Foresight, MagicalSight, MindVision, Awareness, RevealedArea, Shadows.
Buffs that change control: Vertigo (random steps), Roots, Terror, Dread, Amok, Charm, Slow, Cripple, Haste, GreaterHaste, Speed, Stamina, Adrenaline.
Buffs behind the action tag: Berserk, Combo, Momentum, MonkEnergy, Preparation, SnipersMark.
Icon and number only: AdrenalineSurge, AllyBuff, ArcaneArmor, ArtifactRecharge, AscensionChallenge (see 08), Barkskin, Bleeding, Bless, BlobImmunity, Buff, Corrosion, CounterBuff, Daze, Degrade, Drowsy,
EnhancedRings, FireImbue, FlavourBuff, FrostImbue, Fury, GravityChaosTracker, Hex, HoldFast, Hunger, LifeLink, LockedFloor, LostInventory, MagicImmune, Ooze, PhysicalEmpower, Poison,
PrismaticGuard, Recharging, Regeneration, ScrollEmpower, ShieldBuff, SwarmIntelTracker, TargetActTriggerBuff, ToxicImbue, Vulnerable, WandEmpower, Weakness, WellFed.
Champion auras identify dangerous enemies and must be visible. Test: challenge champion_enemies †.
