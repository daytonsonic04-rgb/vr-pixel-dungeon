# 02 Player actions and targeting

## Actions (`SPD/SPDAction.java`)

| Action name | Original effect | VR trigger | Message |
|---|---|---|---|
| left_click | select a cell or press a button | right trigger | 2 or 3 |
| right_click, middle_click | context menu | right grip while the ray is on a panel or cell | 2, button 1 or 2 |
| n s e w ne nw se sw | step, attack or interact | left stick, head relative, 8 way | 6 |
| wait | pass a turn; held = rest until interrupted | A tap (press and release together) | 5 |
| rest | rest until healed | Y | 5 |
| wait_or_pickup | pick up, or wait | A with a heap underfoot, optional | 5 or 12 |
| examine | toggle examine; held or pressed again = search | right grip; A hold for search | 5 |
| inventory | open the bag; held = quick bag | X tap or hold | 5 |
| inventory_selector, quickslot_selector | radial menus | not sent (gap A6) | |
| quickslot_1, quickslot_2, quickslot_3, quickslot_4, quickslot_5, quickslot_6 | use a slot | right stick pressed in, hot bar | 10 |
| bag_1, bag_2, bag_3, bag_4, bag_5 | switch bag | click the tab | 3 |
| tag_attack, tag_action, tag_loot, tag_resume, cycle | HUD tags | click the tag | 3 or 5 |
| hero_info, journal | open windows | click on the wrist | 3 or 5 |
| zoom_in, zoom_out | camera | diorama scale only | none |
| back | close, cancel targeting, open the game menu | B | 5 |
| none | placeholder | | |

## What a click on a cell means (`Hero.handle`, in order)

1. Alchemy pot (not underfoot): AlchemyScene. 2. Visible mob: Interact or Attack. 3. In the mine with a Pickaxe: Mine.
4. Heap: PickUp, Buy or OpenChest. 5. Locked door or exit: Unlock. 6. Transition: change level. 7. Otherwise Move.
Heaps and transitions are skipped while enemies are visible unless they are underfoot (gap A2).
HeroAction types: Move, PickUp, OpenChest, Buy, Interact, Unlock, LvlTransition, Mine, Alchemy, Attack.

The 2D selector picks by sprite, in the order hero, mobs, heaps, tile. The client should do the same with colliders, and send only the cell.

## Cell-targeting flows

Carried by Targeting (20) and answered with HandleCell. All show a prompt; B cancels. Test: trigger it, cancel once, then use it.

| Flow | Source | Notes |
|---|---|---|
| Examine | ui/Toolbar.java:292 | several objects in one cell open a chooser |
| Throw any item | items/Item.java:154, potions/brews/Brew.java:46 | throw gesture allowed |
| Wands, staff | items/wands/Wand.java:124 | self target has a special case |
| Bow | items/weapon/SpiritBow.java:92 | draw gesture optional |
| Duelist weapon ability | items/weapon/melee/MeleeWeapon.java:133 | swing may confirm the target |
| Targeted spells | items/spells/TargetedSpell.java:46 | |
| Cleric spells | actors/hero/spells/TargetedClericSpell.java:35 | |
| Spirit form artifacts | actors/hero/spells/SpiritForm.java:218, 227, 238, 244, 254 | five artifact effects |
| Mind form | abilities/cleric/Trinity.java:214 | |
| Armour abilities | abilities/ArmorAbility.java:44 | leap, blink and beacons target the floor |
| Combo finishers | buffs/Combo.java:299 | |
| Assassin strike | buffs/Preparation.java:266 | blinks to the target |
| Monk abilities | windows/WndMonkAbilities.java:64 | dash targets the floor |
| EtherealChains, MasterThievesArmband, SandalsOfNature, SkeletonKey, LloydsBeacon, TalismanOfForesight | items/artifacts | chains also target walls; the key targets doors |
| Direct the ghost | items/artifacts/DriedRose.java:217 | camera focus (gap C3) |
| PotionOfDragonsBreath | potions/exotic:75, 113 | cone; warns before wasting it |
| ScrollOfSirensSong | scrolls/exotic:59 | |

There are 28 call sites plus the default listener.

## Item-selection flows

All open a WndBag (or InventoryPane) with a filter: 42 `GameScene.selectItem` call sites. No VR-specific work beyond the panel. They are listed per item in 06.
Test: start one, press B, and check whether the item is refunded or the game asks for confirmation.

## Real-time inputs in a turn-based game

| Where | Behaviour | VR |
|---|---|---|
| held direction | repeats, delay from the movement sensitivity setting | the client repeats Step only after `ready` returns |
| Button long press | 0.5 s | hold the trigger still; jitter must not become a drag. Use a 12 px dead zone |
| second use of a quickslot | auto-aim | wheel double release |
| chasm confirmation | ignores input for 0.2 s | none |
| story pages, hard notifications | delays before closing | none |
| MissileSprite, zaps and animations | block the next action until their callback | the client must not drive animations; it only displays |
