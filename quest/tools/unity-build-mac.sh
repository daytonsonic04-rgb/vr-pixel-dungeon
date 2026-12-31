#!/bin/bash
# FAILS IF: the build reports an error.
# Builds the desktop player (mouse and keyboard, no headset). Output: quest/unity/Builds/mac/SPDVR.app
# Only needed when shaders, other assets, packages or settings changed; unity-shot.sh calls it by itself then.
source "$(dirname "$0")/unity-common.sh"
wait_compiles mac || exit 1
ours="$("$tools/unity-check.py" --content "$project" | head -1)"   # before: an edit during the build must count
run_build mac -buildTarget StandaloneOSX -executeMethod SPDVR.Editor.Builder.Mac || exit 1
grep -h "^SPDVR build" "$project/Logs/mac.log" | tail -1
{ echo "$ours"; "$tools/unity-check.py" --content "$project" | tail -1; } > "$project/Builds/mac/content.txt"
