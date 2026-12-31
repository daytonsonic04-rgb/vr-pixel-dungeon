# 07 Effects, music and sound

Default carriage: Visuals (8). Default VR duty: a quad or voxel at a height chosen by layer, additive flag respected. Default test: the item or mob in brackets.

## Effects (`SPD/effects`)

| Class | cls | VR side |
|---|---|---|
| MagicMissile | 1 | bolt trail at chest height; the emitter moves, so particles carry the motion [any wand] |
| Beam | 0 or 3 | stretch between its ends; additive [WandOfDisintegration] |
| Lightning | 3 | arcs; brief light [WandOfLightning] |
| Chains | 0 | links along a line [EtherealChains] |
| Flare | 3 | rays; face the camera; auras stay behind the body [champions] |
| CircleArc | 3 | progress arc on the UI or a character [Preparation] |
| FloatingText | 2 | rises above the head; numbers and icon (gap C12) |
| Speck | 1 | hearts, notes, stars, bubbles, dust and more; about 37 kinds |
| Splash, Wound, Surprise | 0, 1 | hit markers at body height |
| EmoIcon | 0 | layer 14: asleep, alert, lost, investigating |
| CheckedCell | 0 | layer 10: search tile on the floor |
| TargetedCell | 0 | layer 11: danger tile on the floor (gap B3) |
| SpellSprite, BannerSprites, BadgeBanner | 0 | above the hero, or UI region 10 |
| Ripple | 0 | layer 0: on the water surface |
| BlobEmitter, CellEmitter | none | emitters; only their particles are exported |
| Fireball | 0 | title torches, UI |
| IceBlock, DarkBlock, GlowBlock | none | tint the owner; carried by mulRGBA and addRGBA, and by states |
| TorchHalo, ShieldHalo | 0 | light or halo around the owner; additive |
| Identification, Degradation, Enchanting, Transmuting | 0 or 1 | item effects above the hero |
| Pushing, Swap | none | move sprites; positions arrive in Chars |
| ShadowBox, Effects | none | UI frame; texture helper |

## Particles (`effects/particles`)

BlastParticle, BloodParticle, ChallengeParticle, CorrosionParticle, EarthParticle, ElmoParticle, EnergyParticle, FlameParticle, FlowParticle, LeafParticle, PitfallParticle, PoisonParticle, PurpleParticle, RainbowParticle,
SacrificialParticle, ShadowParticle, ShaftParticle, SmokeParticle, SnowParticle, SparkParticle, SpectralWallParticle, WebParticle, WindParticle, WoolParticle.
All are cls 1. Up in 2D means north or up: flames, smoke and shafts rise, so the client needs a per-layer rule. Proposal: for emitters of rising particles, use the emitter's cell for x and z and the particle's offset for height. Sorting by velocity.y < 0 is a workable test.
Particle counts can be high in gas-filled rooms; instance them.

## Sprites that emit continuously

Sources of particles that follow a character, to check for lag or wrong height: ElementalSprite, EyeSprite, FistSprite, GolemSprite, NecromancerSprite, SpectralNecromancerSprite, FetidRatSprite, GooSprite, CrystalWispSprite, DM300Sprite, BlacksmithSprite (sparks and hammer sound), PylonSprite, SentrySprite, SpawnerSprite, VaultBossElementalSprite, GnollGuardSprite.

## Music (`Assets.Music`)

31 tracks: three themes; for sewers and prison three area tracks, a tense track and a boss track; for caves, city and halls the same plus a boss finale.
Carried by Music (17). Region music is a shuffled playlist: see gap C1. `fadeOut` is called in 16 places, usually around a boss or quest, then the callback starts the next track.
Test: stay on floor 1 for longer than one track; enter and leave each boss arena.

## Sound (`Assets.Sounds`)

67 cues, one file each, all referenced by game code. Carried by Sound (16). `Sample.playDelayed` waits inside the game, so it arrives at the right moment.
Volume is already scaled by the sound setting: do not apply it twice. HEALTH_WARN and HEALTH_CRITICAL are played at the hero.
Positional: only where the bridge knows the cell (gap C14). Footsteps: STEP, WATER, GRASS, TRAMPLE, STURDY.
