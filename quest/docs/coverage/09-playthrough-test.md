# 09 Test plan

None of this has been run. Use a debug build with its own save directory. † needs a proposed debug command.

## Smoke (every build)

1. Empty save dir: welcome, title, hero select, story page, floor 1 with the tutorial. Close the guide page; the HUD appears.
2. Move by ray and stick, open a door, pick up, fight, search, rest, throw, use a quickslot by wheel, drink, read, equip.
3. Open every tab of the bag, hero, journal, settings and menu windows. Close each with B.
4. Pause by removing the headset, kill the app, continue.

## Floor by floor

| Step | Command | Look for |
|---|---|---|
| Sewers | `newgame WARRIOR 1`, `goto 2`, `goto 3`, `goto 4` | Ghost quest, wells, gardens, secrets |
| Goo | `goto 5` | warning tiles, locked exit, RatKing room |
| Prison | `goto 6` to `goto 9` | shop, Wandmaker, each of three quest rooms |
| Tengu | `goto 10` | A5, traps, subclass mask |
| Caves | `goto 11` to `goto 14` | shop, Blacksmith; `goto 13 1` for the mine, all three variants |
| DM300 | `goto 15` | rocks, pylons, gate |
| City | `goto 16` to `goto 19` | shop, Imp; `goto 18 1` for the vault |
| Dwarf King | `goto 20` | three phases, crown, imp shop |
| Halls | `goto 21` to `goto 24` | darkness, demon spawners |
| Yog | `goto 25` | two or more fists, beams, dark |
| Amulet | `goto 26` | both choices |
| Ascent | `amulet` † | floors 25 to 1, SurfaceScene |

## Matrix

- One run to floor 5 per class (6); each subclass (12) and each armour ability (19) once at the training level †.
- Every mob in 04, every item in 06 and every trap, plant and blob in 05: scripted `spawn`, `give` and † loops that check that no exception is logged and that the client drew at least one visual.
- Each window in 01 opened, clicked and closed.
- View modes: repeat the boss fights in the diorama.

## Automated comparisons

1. Generation: for 20 seeds and all depths, `dumplevel` on the unmodified desktop game equals the headset's.
2. Autoplay: `autoplay on` to depth 26 with the desktop host and a protocol client that asserts: no unknown texture, no Chars in unseen cells unless the game reveals them, no hidden trap, secret door or mimic identifiable.
3. Performance: 72 Hz in a gas-filled room, in the Yog fight and on a LARGE level.

## A full, honest playthrough

At least one complete run without `god on`, on a headset, floors 1 to 26 and back, before anyone calls the game complete.
