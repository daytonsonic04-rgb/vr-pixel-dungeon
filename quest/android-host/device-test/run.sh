#!/bin/bash
# Tries the exported aar on the connected Quest, in an app of its own (com.spdvr.hosttest), and removes that app again.
#   quest/tools/lock.sh gradle ./gradlew -p quest/android-host/device-test assembleRelease
#   quest/tools/lock.sh unity quest/tools/lock.sh quest quest/android-host/device-test/run.sh
# It needs both locks: every Unity that starts replaces the adb server, which cuts off whoever uses the headset.
# FAILS IF:
#  - a new game does not get from its story into the dungeon, or the speeds were not measured in the dungeon and the inventory
#  - the game does not run within 20 s of start(), of a crash, of a stop, or of the process being killed
#  - the context is not GLES 3, or a client gets no HelloAck and ticks within 10 s
#  - a UI picture is empty (under 2% drawn) or has 50 colours or fewer
#  - a letter in the name of any language has no glyph
#  - fewer than 55 game frames per second, in the dungeon or with the inventory open
#  - pause() or Android's own pause does not halt the game and write the save, or it does not go on afterwards
#  - a crash of the game is not reported by lastError(), or stops the app's own renderer
#  - the app's own renderer ever reads back another colour than it drew, or has a GL error
#  - the saved game cannot be loaded after the process was killed
#  - any line says FAIL, no DONE comes in time, or the log has a fatal exception
set -u
here="$(cd "$(dirname "$0")" && pwd)"; source "$here/../../tools/env.sh"
adb="$ANDROID_HOME/platform-tools/adb"; id=com.spdvr.hosttest; out="$here/out"
apk="$here/build/outputs/apk/release/hosttest-release.apk"
rm -rf "$out"; mkdir -p "$out"
[ "$("$adb" get-state 2>/dev/null)" = device ] || { echo "no headset, nothing tested"; exit 2; }
trap '"$adb" uninstall $id >/dev/null 2>&1' EXIT
"$adb" uninstall $id >/dev/null 2>&1
"$adb" install "$apk" || exit 1
launch() { "$adb" shell am start -n $id/.HostTest "$@" >/dev/null; }
wait_for() { # text, seconds, file
  for ((i = 0; i < $2; i++)); do
    local pid; pid=$("$adb" shell pidof $id | tr -d '\r')
    [ -n "$pid" ] && "$adb" logcat -d --pid="$pid" > "$3"
    grep -q "SPDVRTEST.*$1" "$3" 2>/dev/null && return 0
    sleep 1
  done
  echo "FAIL: no $1 within $2 s"; return 1
}
bad=0
launch --es phase first
wait_for "BACKGROUND\|DONE" 120 "$out/first.log" || bad=1
"$adb" shell input keyevent KEYCODE_SLEEP
wait_for "Android's pause" 20 "$out/first.log" || bad=1
"$adb" shell input keyevent KEYCODE_WAKEUP; sleep 1; launch
wait_for "DONE first" 90 "$out/first.log" || bad=1
"$adb" shell dumpsys meminfo $id | grep -E "TOTAL PSS|Native Heap|GL mtrack|EGL mtrack" | head -4 > "$out/memory.txt"
"$adb" pull "/sdcard/Android/data/$id/files/." "$out/" >/dev/null 2>&1
"$adb" shell am force-stop $id; sleep 1
launch --es phase again
wait_for DONE 60 "$out/again.log" || bad=1
cat "$out"/first.log "$out"/again.log | grep SPDVRTEST | sed 's/^.*SPDVRTEST *: //'
cat "$out/memory.txt"
grep -hE "SPDVRTEST.*(FAIL|messages can)|FATAL EXCEPTION|Fatal signal" "$out"/*.log && bad=1
[ $(cat "$out"/*.log | grep -c "SPDVRTEST.*PASS") -ge 28 ] || { echo "FAIL: too few checks ran"; bad=1; }
[ $bad = 0 ] && echo "ALL PASSED" || echo "FAILED"; exit $bad
