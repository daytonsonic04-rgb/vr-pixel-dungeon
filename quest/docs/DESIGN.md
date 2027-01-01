# VR Pixel Dungeon (Meta Quest 3): design

## Core decision
The original Java game (`core`, `SPD-classes`) is the only source of truth for rules, level generation, saves, items,
AI and UI. It runs UNMODIFIED in-process on the headset (Android ART), and as a sidecar JVM when developing on a Mac.
Unity is the presentation and input layer. Never reimplement a game rule in C#.
Do not edit `core/` or `SPD-classes/`. If something is truly impossible without it, make the smallest
possible hook, with no behaviour change, and list it in `quest/docs/CORE_CHANGES.md`.

    Java game thread --(TCP 127.0.0.1, quest/docs/PROTOCOL.md)--> Unity 3D world + UI panels
                     <--(cell selects, pointer, keys, text)------

## Layout and ownership
    quest/bridge/        Java 11 library, no Android or desktop classes: server, exporter, UI capture, audio, input
    quest/desktop-host/  JVM host: hidden lwjgl3 window; Mac development and all automated tests
    quest/android-host/  Android library (aar): headless libGDX backend on its own EGL pbuffer context
    quest/unity/         Unity 6000.3.31f1 project (URP, OpenXR, IL2CPP, arm64)
    quest/tools/         scripts
Unity C#: `quest/unity/Assets/SPDVR/Scripts/<Area>/`, namespace `SPDVR.<Area>`.
Areas: Net, World, Actors, Fx, UI, Rig, Audio, App, Editor. Everything is created from code (one Boot scene made by an
editor script); no hand-edited prefabs or scenes, so work merges cleanly.

## Coordinates
Cell (cx,cy), cy grows downward in 2D. 16 game px = 1 cell. In Unity world-root local space 1 cell = 1 unit:
x = px/16, z = -(py/16), y up. Centre of cell = (cx+0.5, 0, -(cy+0.5)). `WorldRoot` is scaled per view mode.
Walls are 1.5 cells high.

## View modes (same WorldRoot)
1. FIRST PERSON (default): 1 cell = 2 m. The rig stands in the hero's cell and follows the hero's tweened position.
   Hero body hidden; hands show the equipped weapon and off-hand.
2. DIORAMA: 0.55 m below the eyes (not measured from the floor). Opens so that all that is known of the floor is in view,
   a cell being 0.12 m at most; zoom from 0.015 to 0.4 m per cell. Centred on the known floor, on the hero where that is
   too large. Drag with grip and two-hand scale. Hero visible, walls cut low. Toggled with the left thumbstick click. For bosses, planning and comfort.

## Input (Touch Plus). Turn-based, so everything maps onto original actions
- Right ray + trigger: on world = handleCell (move, attack, interact, pick up, throw or zap target, as the game decides).
  On a UI panel = pointer. The hovered cell is highlighted.
- Left stick: step one cell in the head-relative direction (8-way), repeat while held. Right stick X: snap turn 45 deg
  (smooth optional); right stick Y: scroll the hovered panel, otherwise zoom the diorama.
- Swing the weapon hand (speed > 1.6 m/s, 0.45 s cooldown) with an enemy adjacent within 60 deg of the swing: attack it.
- Throw gesture: during cell targeting, a trigger-held throwing motion picks the targeted cell; the ray always works too.
- A: wait/search (tap = wait, hold = search). B: back/cancel. X: inventory. Y: rest until healed.
- Menu button: game menu. Left stick click: view mode. Right stick click: examine mode.
- Left grip held: the quickslot wheel (quickslots from StatePlayer), aim and release.
- Physical pickup: grip near a heap in the hero's cell = pick it up.
- Haptics on hit, hurt, pickup, UI hover.

## UI
The original UI is rendered by the original code to an offscreen RGBA surface with the 2D world hidden, then sliced into
quads using the `regions` list: status on the left wrist, toolbar and quickslots low in front, log lower left,
boss bar above, tags to the right, and any Window centred at 1.3 m. Every window, menu, shop, alchemy, talent, journal
and settings page therefore works with no reimplementation. Outside GameScene (title, hero select, interlevel, alchemy,
rankings, surface) the whole surface is one large panel in a 3D lobby. Text fields use an in-world keyboard.

## Look
Faithful pixel art made volumetric. Mobs, heroes, items and plants: each sprite FRAME is extruded at run time into a
rounded voxel mesh (depth from a distance transform), cached by (texture, frame), so all sprites and animations are 3D
automatically. Terrain: purpose-built procedural 3D pieces for every Terrain id, textured from the original tilesets,
lit in URP with per-region mood. Particles and effects: camera-facing voxels/quads at heights chosen by layer.
Point filtering everywhere.

## Fairness
Never reveal what the 2D game hides: unseen cells are black, secret doors look exactly like walls, hidden traps are not
sent, mobs outside view are not sent (except those the game itself reveals, such as mind vision).

## Performance (Quest 3)
72 Hz minimum. Under 150 draw calls, under 400k tris, no per-frame GC allocations in steady state, chunked terrain meshes
rebuilt only when dirty, SRP batcher/GPU instancing, fixed foveated rendering, no realtime shadows
(blob shadows), at most 4 per-pixel lights near the player, ASTC.
