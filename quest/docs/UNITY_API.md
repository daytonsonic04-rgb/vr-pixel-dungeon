# Unity client: how it is put together and how to add to it

    quest/unity/Assets/SPDVR/
      Scripts/<Area>/        all runtime code, ONE assembly (SPDVR.asmdef); a new file or folder needs no registration
      Scripts/Editor/        project setup and builds (SPDVR.Editor.asmdef)
      Tests/Editor/<Area>/   edit mode tests (SPDVR.Tests.asmdef; sees `internal` members)
      Resources/             shaders, fonts and other assets loaded from code
      Settings/, Scenes/, ../XR/   written by SPDVR.Editor.ProjectSetup; never edit them by hand

## Adding a system without touching shared files
A system is a class derived from `App.GameSystem`. Add one line to YOUR area's `<Area>/<Area>Module.cs`:

    list.Add(new MySystem());

| method | when |
|---|---|
| `Init()` | once, before the first tick. Create objects, `Ctx.Provide<IFoo>(this)`, subscribe to `State` signals |
| `Start()` | once, after every `Init`. Fetch the services of others: `Ctx.Get<IFoo>()` |
| `Update(dt)` | every frame, after new ticks were applied and SmoothX/Y were updated |
| `LateUpdate(dt)` | every frame after all `Update`s |
| `Dispose()` | at the end |

`Order` sorts the systems (0 rig, 5 world space, 10 controls, 100 world, 200 actors, 300 fx, 400 UI, 500 audio, 900 tools).
A system that throws in Init or Start is left out, one that throws in Update is logged; the others go on.
There is no other MonoBehaviour life cycle to think of: `App.Bootstrap` in the Boot scene is the only component that
exists at the start. Create everything from code, parented to `IWorldSpace.Root` (things in the level), `IRig.Root` /
`IRig.Anchor` (things that go with the player) or `Ctx.Scene`.

`GameContext` (`Ctx`): `State`, `Client` (sending), `Textures`, `Ui`, `Host`, `Options`, `Scene`, `Provide<T>`, `Get<T>`.

### Interfaces between areas (`App/Interfaces.cs`)
| interface | gives | now provided by |
|---|---|---|
| `IRig` | head camera, `Left`/`Right` `HandState` (poses, velocity, stick, buttons with Down/Up/Held), `Anchor(hand)`, `Haptic` | `Rig/PlayerRig.cs` |
| `IWorldSpace` | `Root` (1 unit = 1 cell), `Mode`, `CellSize`, `ModeChanged` | `World/WorldSpace.cs` |
| `IGameHints`, `InteractionSettings`, `QuickWheel` | what the game says about aiming and attacking; the controls' options; the wheel | `Rig/Interaction/InteractionSystem.cs` |
| `ITerrain`, `IActors`, `IVrUi`, `IFxStats` | declared by their areas | Terrain, Actors, UI, Fx |
| `IUiPicker` | which UI surface pixel a ray hits | `UI/UiSystem.cs` |

To replace an implementation, provide the interface from your own system and drop the old one from the module file. When two
systems provide the same interface, the later `Init` wins.

## GameState (`Net/State.cs`)
Filled from PROTOCOL.md on the main thread, whole ticks only: a subscriber never sees half a tick. Read it from anywhere on
the main thread; never write to it.

- `Connected`, `GameVersion`, `Tick`, `TickDelta`, `Scene {Name, InGame, WorldVisible}`
- `Level` (null when none): size, `Region`, texture paths and one array entry per cell: `Terrain[]` (constants in `Terrain`),
  `Flags[]` (`CellFlags`), `Variance[]`, `BaseTile[]`, `RaisedTile[]`, `FeatureTile[]`, `Fog[]` (ARGB); helpers `Cell(x,y)`,
  `Inside`, `Known(cell)`, `Visible(cell)`. A new object per Level message. Cells the game has not sent are WALL and unknown
- `Chars`, `CharById`, `Hero`: `CharState` objects are updated in place and stay the same while the character lives
- `Visuals`, `VisualById`: likewise; `Class` tells which extra fields count (Text, Vertices)
- `Heaps`, `Traps`, `Plants`, `CustomTiles`, `Player`, `Regions` (back to front), `Targeting`, `TextInput`, `Log`
- `SmoothX/SmoothY` of chars and visuals are interpolated to the rendered frame. Use them for drawing; X/Y are the last tick's.
  Jumps of more than 1.5 cells are not interpolated
- `View` on chars and visuals is a free slot for the object the drawing area attaches. Take it back in `CharRemoved` /
  `VisualRemoved`: the state object is recycled right after that signal
- `Smooth` needs no call from you; `RegionAt(x, y)` finds the topmost region

### Signals
`State.CharAdded.Add(handler)` / `.Remove(handler)`. No garbage, and one failing subscriber does not stop the others. Within
a tick they fire in this order, each at most once unless noted:
`TextureChanged`*, `SceneChanged`, `LevelChanged`, `CellsChanged(list of cells)`, `CustomTilesChanged`, `CharRemoved`*, `CharAdded`*,
`VisualRemoved`*, `VisualAdded`*, `HeapsChanged`, `TrapsChanged`, `PlantsChanged`, `PlayerChanged`, `RegionsChanged`,
`TargetingChanged`, `TextInputChanged`, then the one-shots in the order the game sent them (`SoundPlayed`*, `MusicCommand`*,
`EventRaised`*, `LogAdded`*), then `Ticked`. (* once per item.)
`LevelChanged` comes after the cells of the same tick are in place. `Reset` means the connection was lost or renewed: drop
everything derived from the state (CharRemoved and VisualRemoved were fired for all). `ConnectionChanged` follows it.
A list passed to a handler is reused: do not keep it. Several ticks can be applied in one frame; `Visuals` of a tick that is already
outdated are skipped, one-shots never are.

## Sending input (`IGameInput`, on `Ctx.Client`)
`HandleCell`, `Step`, `TapAction("wait")`, `GameAction(name, pressed)`, `Pointer(phase, x, y)`, `Scroll`, `Text`, `QuickSlot`, `PickUp`,
`UiSize`, `Lifecycle`, `DebugCommand`. Action names are those in the game's `SPDAction` and `GameAction` ("back", "wait", "rest",
"examine", "inventory", "tag_attack", "quickslot_1"...). Everything is dropped while disconnected; `UiSize` is sent again on
every connection.

## Coordinates (`Net.Coords`)
The game's world pixel (px, py), y down, 16 px per cell, becomes (px/16, height, -py/16) in `IWorldSpace.Root` local space.
`Coords.PxToLocal`, `CellCentre(cell, width)`, `LocalToCell`. North (row 0) is +z, east +x. A yaw of 0 looks north, 90 east.

## Textures and colours
- `Ctx.Textures.Get(texId)` for ids in frames, `Ctx.Textures.Load("environment/water0.png")` for files by path (never null; `Ok`
  tells). `GameTexture`: `Tex` (RGBA32, sRGB, point, readable, no mipmaps, Unity's bottom-up orientation), `UvRect(frame)`
  returns (xMin, yMin, xMax, yMax) for y-down pixel frames, `CopyFrame` copies a frame top row first. Dynamic textures change:
  `Version` grows and `TextureChanged` fires; `Tex` may be another object then.
- `Net.AssetSource.Read(path)` / `Uri(path)` give any file of core/src/main/assets, on every platform.
- mul/add colours are gamma values. `TintUtil.Rgba`, `Argb`, `Add` unpack them; convert to linear in the shader.
- `Ctx.Ui`: `Texture` (draw with the shader `SPDVR/UISurface`; uv = pixel / size, TOP row at v = 0), `Width`, `Height`,
  `Resized`, `Version`, `Pixel(x, y)`, `UvRect(x, y, w, h)`. Premultiplied, gamma space, with mipmaps.

## Shaders and materials
Put shaders in `Resources/Shaders/<Area>/Name.shader` and load them with `Materials.Find("SPDVR/<Area>/Name")` or
`Materials.Create(...)`: the shader name after "SPDVR/" must be the path below Resources/Shaders. Do not use `Shader.Find` or
"Universal Render Pipeline/Lit": those are stripped from builds. Follow `Unlit.shader`: URP includes, a UnityPerMaterial cbuffer (SRP
batcher), `multi_compile_instancing` and the UNITY_..._STEREO macros. Without the macros nothing shows in the right eye.

## Host
`App.HostLauncher`: on the headset it starts `SpdHost` in this process with a random token and a free port; in the Editor and the
macOS player it runs `quest/tools/run-host.sh -Dspdvr.port=P -Dspdvr.token=T -Dspdvr.data=DIR [-Dspdvr.debug=true]`, or attaches when a port is given
(`-spdvr-port 47474 -spdvr-token x`, or the environment variables SPDVR_PORT and SPDVR_TOKEN). It stops only what it started.
Options (`App.LaunchOptions`): port, token, data, debug, script, out, record, ui-width, ui-height; as `-spdvr-<name>` on the command
line, `SPDVR_<NAME>` in the environment, or `-e spdvr-<name> <value>` with `adb shell am start`.
`-spdvr-record <file>` saves the received byte stream; `SPDVR_RECORD=<file> unity-shot.sh ...`
does it from the shell. `Tests/Editor/Net/ReplayTests.cs` replays one (gzipped in `Net/Data`).

## Tools (quest/tools)
| script | does | Unity lock |
|---|---|---|
| `unity-check.sh [-t editor\|android\|mac] [path text...]` | compiles all C#, seconds. With a path text only errors there count | no |
| `unity-shot.sh <script> <outdir>` | runs the game with a script, saves pictures and state | only if assets changed |
| `unity-test.sh [filter]` | edit mode tests | yes |
| `unity-setup.sh` | applies all project settings; needed once in a fresh checkout | yes |
| `unity-build-mac.sh` | desktop player | yes |
| `unity-build-android.sh [--dev] [--no-host]` | exports the game library from the Java sources, builds `Builds/SPDVR.apk`, checks it with `unity-apk-info.sh` | yes, and Gradle |
| `unity-mirror.sh <folder>` | private copy of the project; use it with `SPDVR_PROJECT=<folder>` before any of the above | briefly |

The checkout path contains spaces. Setup, tests, the mac build and the Android build (IL2CPP, Gradle) all work there as it is; just
quote paths. An Android build fails if Unity reports any error, even when Unity itself calls the build a success.

Scripts that start Unity first wait (SPDVR_WAIT seconds, default 300) until the project compiles, because others may be
in the middle of an edit.

### Shot scripts
One command per line, `#` starts a comment line. Examples: `quest/tools/shots/first-level.txt`, `play.txt`. Start each with a
`# FAILS IF:` comment, and use `expect` so that the exit code says so.

    until connected|ui|ingame|ready|window|targeting [timeout]     until scene <Name> [timeout]     until depth <n> [timeout]
    wait <seconds>      ticks <n>      limit <seconds for the whole script, default 300>
    debug <command of PROTOCOL.md>     e.g. debug newgame WARRIOR 12345   or   debug spawn Rat @+1,+0   (@column,row becomes a cell)
    cell <column> <row>                +n / -n are relative to the hero
    step <dx> <dy>    action <name>    slot <n>    pickup    tap <x> <y>    scroll <x> <y> <amount>    text <string>    enter
    mode first|diorama
    cam first <yaw> <pitch> [fov]                                   the player's eyes
    cam char <Class> <pitch> [fov]                                  the player's eyes, turned to that creature
    cam hero <columns> <rows> <height> <yaw> <pitch> [fov]          offset from the hero's cell, in cells
    cam cell <column> <row> <height> <yaw> <pitch> [fov]
    cam rig <x> <y> <z> <yaw> <pitch> [fov]                         metres
    cam free
    expect moved <columns> <rows>      since the last `mark`           expect char <Class> [most hp]     expect window <Class>|none
    expect scene <Name>                expect region <Region>          expect lit <least % of the last shot that is not black>
    size <w> <h>       shot <name>       ui <name>       state <name>       say <text>
    (a name may hold folders, and .jpg makes it a JPEG)   bare on|off: the view without panels, icons and hands
    film start <name> <pictures a second> | stop

Controllers held by the script; the rig then works as with a headset, and `cam rig` or `cam first` looks from the player's place:

    hands on                                                        before the first of the following
    hand left|right <x> <y> <z> [<yaw> <pitch>]                      metres in the play space
    aim left|right cell <column> <row> [height] | self | char <Class> | heap [title] | ui <x> <y> (a pixel of the UI surface)
                   | button <text on one of our own panels> | ahead <yaw> <pitch>
    press|release|click left|right trigger|grip|primary|secondary|stick|menu     stick left|right <x> <y>
    swing left|right char <Class> | cell <column> <row>              a blow with that hand

Tours and measurements:

    go [on] cell <c> <r> | tile <Terrain number> | char <Class> | heap [title]      clicks the nearest one until the hero is beside (on) it
    crowd <n> <Class...>                                             spawns creatures on the free floor around the hero
    stats <name>           draw calls, triangles and managed memory per frame of the present view; only in the player
    pass <Class> <Anim> [turns]  waits turn by turn until a creature does that
    instancing on|off      for expect saved <n>: calls fewer than in the measurement before
    lights on|off          the small lights; URP cannot join solids that are lit by different ones
    until settled          terrain and solids are built             until nowindow          until log <text>
    until shown            the floor is no longer hidden behind black while it is built
    frames start | stop <name>     measures the main thread's work in every frame and draws the view in each, which a batch
                           run does not do by itself; stop prints the longest frames and what they consist of
    again                  tears the whole client and its host down and starts them anew in the same process; the script goes
                           on behind this line. Code has been compiled by then, everything else is made for the first time
    expect frame <ms>      no frame between start and stop took longer (processor time of the main thread)
    expect draws|tris|garbage <limit>    targeting on|off    log <text>    panel [no] <RegionKind>    heaps <dx> <dy> <n>
           weapon <text>    mode FirstPerson|Diorama    depth <n>    gold <n>|changed (since `mark`)    energy <n>    gone <Class>
           tile <c> <r> <Terrain number>    still <c> <r> (stands ready anywhere else)
           hints aim|choosing|amulet|attackable <value>    mark <Mark>    aims arc|beam|nothing    wheel items|closed
           modal on|off    own <panel>|none
           icon <part of its name> off|plain|unaware|sees|here [ahead|left|right|behind]     (also with until; aim left|right icon <name>)
           body <sheet>:<row>, anim, at: what a creature shows, does and where (see the heads of tools/shots/creatures-*.txt)     (also with until)
           clump left|right <n>[+]      so many things, or at least so many, are out of view at that side

`shot` renders the 3D view, `ui` saves the UI surface, `state` dumps the GameState as JSON. Positive pitch looks down.
