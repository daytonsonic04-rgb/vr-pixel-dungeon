# Headless Android host
Runs the original game inside the Unity app's process: its own thread, its own EGL context with a pbuffer, no Activity
and no view. Unity talks to it over the bridge (`quest/docs/PROTOCOL.md`) and controls it through one Java class.

## For Unity
`com.shatteredpixel.shatteredpixeldungeon.quest.android.SpdHost`, all static, callable from any thread, never throws:

| method | |
|---|---|
| `void start(Activity, int port, String token, int w, int h, boolean debug)` | returns at once; connect when `status()` is `running` |
| `void pause()` | saves, returns when that is done or after 3 s |
| `void resume()` | |
| `void stop()` | saves and ends the game, at most 4 s |
| `String status()` | `stopped`, `starting`, `running`, `paused`, `crashed`. `stopped` also after "exit" in the game's menu |
| `String lastError()` | stack trace of a crash, else empty |
| `String info()` | `name=value` lines: frame, fps, size, heap |

After `stopped` or `crashed`, `start` begins anew. The host also follows the Activity's own pause, resume and destroy.
Logcat tag: `SPDVR`. The Unity project needs minSdk 32 or higher, arm64 and IL2CPP or Mono, nothing else.

## Commands
    quest/tools/lock.sh gradle ./gradlew :quest:android-host:exportToUnity       # check, then write the aar
    quest/tools/lock.sh gradle ./gradlew :quest:android-host:verifyExport        # only the checks
    quest/tools/lock.sh gradle ./gradlew :quest:android-host:testDebugUnitTest   # the real game on this code, in a JVM

On a connected Quest, in an app of its own (`com.spdvr.hosttest`) that is removed afterwards:

    quest/tools/lock.sh gradle ./gradlew -p quest/android-host/device-test assembleRelease
    quest/tools/lock.sh unity quest/tools/lock.sh quest quest/android-host/device-test/run.sh

The export is one file, `quest/unity/Assets/Plugins/Android/spdvr/spdvr.aar`, git-ignored: all classes merged (a
duplicate is an error), `libgdx.so` and `libgdx-freetype.so`, the game's assets under their original paths, a manifest
with the INTERNET permission, and `consumer-rules.pro` as its keep rules for R8.

## Where things are on the device
- Saves: `files/spd/` of the app. Settings: shared preferences `ShatteredPixelDungeon`.
- "Backup and restore" in the settings uses `Documents/VR Pixel Dungeon Backups`, or the app's external folder if that cannot
  be written, instead of Android's folder picker.

## Code
`HostApplication` (life cycle, game loop, crash handling), `HostGraphics`, `HostInput`, `HostNet`, `FramePacer` and
`BackupFolder` use no Android class. `AndroidPlatform`, `EglSurface`, `LogcatLogger` and `SpdHost` are the Android part,
`GameLauncher` sets up the game and the bridge, `QuestPlatformSupport` has the original's system font fallbacks.
