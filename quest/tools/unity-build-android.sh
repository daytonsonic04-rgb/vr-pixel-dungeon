#!/bin/bash
# FAILS IF: project validation or the build reports an error, or unity-apk-info.sh does.
# Builds the headset APK: IL2CPP, arm64, release. Incremental. Output: quest/unity/Builds/SPDVR.apk
#   --dev       development build (profiler, exceptions with line numbers)
#   --no-host   do not rebuild the game library, and allow a build without it
source "$(dirname "$0")/unity-common.sh"
for a in "$@"; do case "$a" in
  --dev) export SPDVR_DEV=1;; --no-host) export SPDVR_NO_HOST=1;; *) sed -n 2,5p "$0"; exit 1;; esac; done
if [ "$SPDVR_NO_HOST" != 1 ]; then   # the game library, from the Java sources of this moment
  (cd "$repo" && "$tools/lock.sh" gradle ./gradlew -q :quest:android-host:exportToUnity) || { echo "The game library did not build" >&2; exit 1; }
  aar=Assets/Plugins/Android/spdvr
  [ "$project" -ef "$repo/quest/unity" ] || { mkdir -p "$project/$aar" && cp -c "$repo/quest/unity/$aar/spdvr.aar" "$project/$aar/"; } || exit 1
fi
wait_compiles android || exit 1
mkdir -p "$project/Builds"
run_build android -buildTarget Android -executeMethod SPDVR.Editor.Builder.Android || exit 1
grep -h "^SPDVR build" "$project/Logs/android.log" | tail -1
"$tools/unity-apk-info.sh" "$project/Builds/SPDVR.apk"
