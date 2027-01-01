# Bridge protocol v1
TCP, loopback only, one client. Default port 47474 (`-Dspdvr.port` / launch extra). LITTLE endian.
Frame: `u32 length` (of what follows), `u8 type`, payload. `str` = u16 byte length + UTF-8. `bool` = u8.
Client connects and sends Hello; the server replies HelloAck and then a full state. On reconnect all state is resent.
Unknown types are skipped. Java writes with a reused little-endian ByteBuffer; C# reads from a pooled byte[].
One server "tick" ends with TickEnd; the client applies everything before it atomically. Tick rate 60 Hz at most.
A slow client must never block the game thread: at most 2 ticks queued, then coalesce, never losing
one-shot events, texture, level or tile updates.

## Client to server
| id | name | payload |
|---|---|---|
| 1 | Hello | u16 version, str token |
| 2 | HandleCell | i32 cell, u8 button (0 left, 1 right, 2 middle, 3 left with the trigger: with a staff or an aimed wand, and an enemy there, the first one only raises "wandAsks" and the second one shoots) |
| 3 | Pointer | u8 phase (0 down, 1 up, 2 move/drag, 3 hover, 4 cancel), u8 pointer, u8 button, f32 x, f32 y (UI surface pixels, y down) |
| 4 | Scroll | f32 x, f32 y, f32 amount |
| 5 | GameAction | str SPDAction name (e.g. "wait", as GameAction.name()), u8 pressed |
| 6 | Step | i8 dx, i8 dy : one step or attack or interact in a direction, exactly as arrow keys do |
| 7 | Text | u8 kind (0 insert string, 1 backspace, 2 enter, 3 cancel, 4 replace all), str |
| 8 | Lifecycle | u8 (0 pause, 1 resume, 2 quit). Pause must save the game |
| 9 | UiSize | u16 w, u16 h, f32 density |
| 10 | QuickSlot | u8 slot, u8 mode (0 use, 1 long press) |
| 11 | Ack | u32 tick |
| 12 | PickUp | (none) pick up the heap in the hero's cell |
| 100 | Debug | str command : only honoured with -Dspdvr.debug=true; see "Debug" |

## Server to client
| id | name | payload |
|---|---|---|
| 1 | HelloAck | u16 version, str gameVersion, bool debug |
| 2 | Scene | str simpleClassName, bool inGame, bool worldVisible |
| 3 | Texture | i32 texId, u8 kind (0 asset path, 1 raw RGBA), kind0: str path, u16 w, u16 h; kind1: u16 w, u16 h, bytes. Resent when a dynamic texture changes |
| 4 | TextureGone | i32 texId |
| 5 | Level | i32 levelSerial, i32 depth, i32 branch, u8 region (0 sewers 1 prison 2 caves 3 city 4 halls 5 other), str levelClass, u16 w, u16 h, str tilesTex, str waterTex, u8 feeling, i32 viewDistance, i32 entrance, i32 exit (-1 while the player does not know it). Resets the world |
| 6 | Cells | u32 count, then per cell: i32 cell, u8 terrain (secret doors sent as WALL, hidden traps as EMPTY), u8 vis (bit0 visited, 1 mapped, 2 in hero FOV, 3 discoverable, 4 water, 5 pit, 6 passable, 7 losBlocking), u8 variance, i16 baseTile (the index the 2D tilemap shows), i16 raisedTile = (wall + 1) \| (raised terrain + 1) << 9, i16 featureTile = (terrain feature + 1) \| occlusion << 9 (both to be read as unsigned; indices of those 2D tilemaps, 0 = nothing there; occlusion 0..79 is the index itself, 0 is empty), u32 fogARGB. Full after Level, then only changed cells. A cell the player knows nothing of is sent as WALL, vis 0, all three tiles -1, fog FF000000; a secret door has the vis bits of a wall |
| 7 | CustomTiles | u8 op (0 add/update, 1 remove, 2 clear), i32 id, u8 layer (0 floor, 1 terrain, 2 wall), str className, i32 texId, i16 x, i16 y, u16 w, u16 h, i16 data[w*h] |
| 8 | Visuals | see below; full set each tick, only visuals currently existing and visible |
| 9 | Chars | see below; full set each tick |
| 10 | Heaps | u16 n, each: i32 cell, u8 type (Heap.Type ordinal), i32 visualId, u8 count, str title. Only when changed |
| 11 | Traps | u16 n, each: i32 cell, u8 color, u8 shape, bool active, str name. Visible ones only; when changed |
| 12 | Plants | u16 n, each: i32 cell, i32 image, str className. When changed |
| 13 | StatePlayer | see below; when changed |
| 14 | Regions | u8 n, each: u8 kind, i32 id, i16 x, i16 y, i16 w, i16 h (surface px), str className. When changed |
| 15 | UiFrame | u16 surfaceW, u16 surfaceH, u16 x, u16 y, u16 w, u16 h, u8 encoding (0 raw, 1 LZ4 block), u32 rawSize, bytes: premultiplied RGBA, top row first. Dirty rectangles only |
| 16 | Sound | str asset, f32 volume, f32 pitch, f32 pan, i32 cell (-1 unknown) |
| 17 | Music | u8 op (0 play, 1 stop, 2 pause, 3 resume, 4 volume), str asset, bool loop, f32 volume |
| 18 | Event | str name, i32 a, i32 b, str s : one-shot: "shake"(power*1000, ms), "flash"(argb, 1 light or 0 cover), "vibrate"(ms), "descend", "ascend", "fall", "heroHurt"(amount), "heroHit"(cell), "heroMiss"(cell), "heroDied", "bossSlain", "levelUp", "pickup", "wandAsks"(id of the enemy the wand waits for, -1 no longer) |
| 19 | TextInput | bool active, bool multiline, str current, u16 maxLen |
| 20 | Targeting | bool active (CellSelector listener is not the default), str prompt, i32 maxRange (always -1: the game has no such range) |
| 21 | Log | str text, u32 argb |
| 22 | TickEnd | u32 tick, f32 dt |
| 23 | CharExtra | u16 n, each: i32 char id, f32 lift (px the sprite is raised by a jump; the ground is at y + lift), bool additive. Each tick after Chars; lists only characters with lift > 0 or additive drawing |
| 24 | Hints | u8 aim (0 unknown, 1 throw, 2 zap or beam, 3 melee, 4 place), bool choosingItem (InventoryPane.isSelecting()), bool amuletHeld (Statistics.amuletObtained), u16 n, i32 charId[n] : the characters for which Hero.canAttack is true now and that may be known to the player (never a disguised mimic). When changed |
| 25 | Sight | u16 n, each: i32 charId, i32 cell, u8 bits (1 sees the hero now: awake, able to act, and its own field of view, by the game's rules, has his cell; 2 has noticed him: hunts him or flees from him; 4 passes for a chest; 8 the hero only senses it, by mind vision or through others' eyes: the game counts its cell as in view all the same; 16 it is no enemy: an ally, or someone to talk to; then 1 and 2 are not set), i32 texId, i16 fx, i16 fy, i16 fw, i16 fh, str name : the creatures the player can see now, with the picture of their rest. The cell is always one the client knows: of one still seen on its way into the unknown, the cell it is seen over. Also each disguised mimic whose cell has been in view, until the player sees that it is none (one that wakes or dies out of view stays until its cell is in view again), with bit 4 alone and the picture and name of the chest it imitates: clients must treat it in everything like a chest among the Heaps. The ebony mimic, which the game itself hides, is not listed. When changed |
| 26 | Ways | u8 n, each: i32 cell, u8 kind (0 the way in, 1 the way down, 2 to a side floor), i32 texId, i16 fx, i16 fy, i16 fw, i16 fh, str name : the stairs and ladders on known cells, with their picture on the level's own tiles. When changed |

### Visuals (8)
u16 n, each: i32 id (stable while the object lives), u8 cls (0 image, 1 particle/solid, 2 text, 3 polygon), u8 layer,
u8 flags (bit0 additive, 1 flipH, 2 flipV, 3 follows char), i32 ownerChar (-1), i32 texId, i16 fx,fy,fw,fh (texture px),
f32 x,y (centre, world px), f32 w,h (after scale), f32 angle deg, u32 mulRGBA, u32 addRGBA (addRGBA biased, 128 = 0),
f32 z (px above the floor when the game knows it, else NaN). cls 2 adds: str text, u32 rgb.
cls 3 adds: u8 vertexCount, then per vertex f32 x, f32 y, u32 rgba (triangle fan; Flare, CircleArc, Beam-like).
The vertices of cls 3 are in world px with everything applied; their angle is 0. y is the game's own, not yet raised by z.
layers: 0 ripple 1 levelVisual 2 floorEmitter 3 heap 4 mob 5 emitter 6 effect 7 gas 8 spell 9 overFog 10 checkedCell
11 targetedCell 12 status 13 healthIndicator 14 emoicon 15 levelWallVisual.
Mob-layer CharSprites are in Chars, not here. Items in flight and held attachments are here.

### Chars (9)
u16 n, each: i32 id (Actor id), str className (interned as i32 plus str the first time: i32 classId, bool first, [str]),
u8 kind (0 hero, 1 enemy, 2 neutral, 3 ally), i32 cell, i32 texId, i16 fx,fy,fw,fh, f32 x,y (sprite centre, px),
f32 w,h, u8 flags (bit0 flipH, 1 flying, 2 sleeping, 3 paralysed, 4 invisible, 5 boss, 6 dying, 7 moving),
u8 anim (0 idle 1 run 2 attack 3 operate 4 zap 5 die 6 other), u32 mulRGBA, u32 addRGBA, i32 hp, i32 ht, i32 shield,
u32 states (bitmask of CharSprite.State ordinals present; bit 30, no State of the game: a gnoll guard wears the earth armour of its
sapper, GnollGuardSprite.earthArmor; it ends when the sapper is gone, and when the guard dies).

### StatePlayer (13)
i32 hp, ht, shield, lvl, exp, maxExp, str, gold, energy, depth, cell; bool ready, resting; u8 heroClass;
f32 hunger 0..1; i32 lightRadius; weapon, offhand, armor, misc: each (bool has, i32 texId, i16 fx,fy,fw,fh, str name);
u8 slots, each: bool has, i32 texId, i16 fx,fy,fw,fh, i32 qty, bool usable (false: used up, drawn faded), str status (the number on it in the bar: "3", "2/3", or nothing), i32 its colour, str level ("+2"), i32 its colour, i32 texId, i16 fx,fy,fw,fh of the small picture on it (-1: none), str name;
u8 buffs, each: i16 icon, u32 tint, f32 fade, str name; i32 attackTargetCell (-1).

### Regions kinds
0 full 1 status 2 toolbar 3 log 4 menu 5 bossbar 6 tag 7 window 8 inventoryPane 9 toast 10 banner 11 other.
Window regions are ordered back to front; the last is topmost.

## Debug commands (tests and development)
`newgame <CLASS> <seed> [intro]` (with the explanations of a first game) | `goto <depth> [branch]` | `god on|off` | `give <ItemClass> [qty] [quickslot]` | `badge <Badge>` (shows its banner only) | `reveal` | `spawn <MobClass> <cell>`
| `kill all` | `scene <SceneClass>` | `win` | `autoplay on|off` | `dumplevel <file>`
| `speed <n>` (n steps of 1/60 s of game time where there would be one; only the last is drawn) | `load <slot>`
| `map` (as `reveal`, but no secrets) | `dumpfloors <folder>` (each floor as it is made, before anybody enters) (also `N-0.dat`, the save from when the hero left the floor before) | `dumpstate <file>`
| `mappicture <file.png>` (the whole floor as the original draws it: no interface, 16 pixels per cell)
| `asktext [multi]` | `verifyui on|off` | `stats`
| `drop <ItemClass> <cell> [qty]` (on the floor) | `stage` (an empty hall where the hero's turn never ends) | `place <Class> <cell> [foe|hidden|keep|water|sprite=Class|field=value ...]` (a creature there in place of the last one) | `chest <type> <cell>`
| `act [hero] attack|zap|operate|idle|die|run <cell>|leap <cell>|play <animation>|set <field> <value>|call <method> [arguments]` (the creature on the stage does it at once; see Debug.java)

Every command is answered by an Event "debug": a = 1 done, 0 refused; s = the command, and ": " with its result if it has one.
`autoplay` answers a second time when the game has ended or the bot gives up.

### Events, additions
"flash": a = argb, b = 1 light (adds), 0 dark (covers). "saved": the game was saved because of Lifecycle pause or quit.
"descend", "ascend", "fall": a = the depth it goes to. "focus": a = char id or -1, b = cell or -1, sent when the original
pans the camera to something other than the hero. A character sent with className "Chest" is a disguised mimic: the client
picks, marks and frames it exactly like a heap. Its kind is neutral and its hp 0.
