#!/bin/bash
# FAILS IF: an `expect` or `until` of the script does not hold, the host refuses a command or ends, or an error is logged.
# Runs the game with a script of debug commands and camera poses and saves pictures of the 3D view.
#   unity-shot.sh <script file> <output folder>
# The script language is described in quest/docs/UNITY_API.md; an example is quest/tools/shots/first-level.txt.
# It uses the desktop player with the C# of this moment, compiled into a private copy, so it needs neither the Unity
# lock nor a new build, unless shaders, assets, packages or settings changed. Several can run at the same time.
#   SPDVR_PORT=47474 SPDVR_TOKEN=x   attach to a host that already runs (otherwise a fresh one is started)
# Exit code: 0 fine, 2 errors were logged, 3 the script failed. Details: <output folder>/report.txt and player.log
source "$(dirname "$0")/unity-common.sh"
[ $# -ge 2 ] || { sed -n 2,11p "$0"; exit 1; }
script="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
[ -f "$script" ] || { echo "no script $script" >&2; exit 1; }
mkdir -p "$2"; out="$(cd "$2" && pwd)"
app="$project/Builds/mac/SPDVR.app"

now="$("$tools/unity-check.py" --content "$project")"
if [ ! -d "$app" ] || [ "$now" != "$(cat "$project/Builds/mac/content.txt" 2>/dev/null)" ]; then
  echo "Assets or settings changed: building the player first (about a minute)"
  "$tools/unity-build-mac.sh" || exit 1
fi

run="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-shot.XXXXXX")"
trap '[ -n "$player" ] && kill -0 "$player" 2>/dev/null && kill "$player"; rm -rf "$run"' EXIT
trap 'exit 130' INT TERM
SPDVR_CHECK_OUT="$run/cs" wait_compiles mac || exit 1
cp -Rc "$app" "$run/SPDVR.app"
cp "$run/cs/mac/SPDVR.dll" "$run/SPDVR.app/Contents/Resources/Data/Managed/SPDVR.dll"
[ -f "$run/cs/mac/SPDVR.pdb" ] && cp "$run/cs/mac/SPDVR.pdb" "$run/SPDVR.app/Contents/Resources/Data/Managed/SPDVR.pdb"

rm -f "$out/report.txt"
if [ -z "$SPDVR_PORT" ]; then # the host from a private copy too: somebody may build its jar during the run
  source "$tools/env.sh"
  jar="$repo/quest/desktop-host/build/libs/spdvr-host.jar"
  for i in 1 2 3; do
    BUILD_ONLY=1 "$tools/run-host.sh" || exit 1
    cp -c "$jar" "$run/host.jar" && unzip -tqq "$run/host.jar" 2>/dev/null && break
    [ $i -lt 3 ] || { echo "no whole host jar in $jar" >&2; exit 1; }
    sleep 5
  done
  printf '#!/bin/bash\nexec "%s/bin/java" -XstartOnFirstThread -Xmx1g -Djava.awt.headless=true "$@" -jar "%s/host.jar"\n' "$JAVA_HOME" "$run" > "$run/run-host.sh"
  export SPDVR_RUN_HOST="$run/run-host.sh"
fi
args=(-batchmode -logFile "$out/player.log" -spdvr-script "$script" -spdvr-out "$out" -spdvr-data "$run/data")
[ -n "$SPDVR_RECORD" ] && args+=(-spdvr-record "$SPDVR_RECORD")   # the raw byte stream, for replay tests
[ -n "$SPDVR_PORT" ] && args+=(-spdvr-port "$SPDVR_PORT" -spdvr-token "$SPDVR_TOKEN")
"$run/SPDVR.app/Contents/MacOS/"* "${args[@]}" &
player=$!
wait $player; code=$?; player=
[ -f "$out/report.txt" ] && cat "$out/report.txt" || { echo "The player ended with code $code and no report; end of its log:" >&2; tail -40 "$out/player.log" >&2; [ $code -ne 0 ] || code=1; }
exit $code
