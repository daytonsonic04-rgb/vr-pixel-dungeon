#!/bin/bash
# FAILS IF: any line below is reported as missing or wrong.
# Checks that an APK is a proper Quest app and prints what matters. usage: unity-apk-info.sh [apk]
source "$(dirname "$0")/unity-common.sh"
apk="${1:-$project/Builds/SPDVR.apk}"
aapt="$(ls -d "$ANDROID_HOME"/build-tools/*/ | tail -1)aapt2"
manifest="$("$aapt" dump xmltree --file AndroidManifest.xml "$apk")" || exit 1
badging="$("$aapt" dump badging "$apk" 2>/dev/null)"
files="$(unzip -Z1 "$apk")"
bad=0
need() { if grep -qE -- "$2" <<<"$3"; then echo "ok       $1"; else echo "MISSING  $1"; bad=1; fi; }
echo "$apk: $(du -h "$apk" | cut -f1)"
need "package com.spdvr.vrpixeldungeon"   "package: name='com.spdvr.vrpixeldungeon'" "$badging"
need "minSdk 32"                          "[sS]dkVersion:'32'" "$badging"
need "targetSdk 34 or higher"             "targetSdkVersion:'(3[4-9]|[4-9][0-9])'" "$badging"
need "VR intent category"                 "com.oculus.intent.category.VR" "$manifest"
need "supported devices eureka|quest3s"   "eureka\|quest3s" "$manifest"
need "head tracking feature"              "android.hardware.vr.headtracking" "$manifest"
need "focus aware"                        "com.oculus.vr.focusaware" "$manifest"
need "INTERNET permission"                "android.permission.INTERNET" "$manifest"
need "category game"                      "appCategory.*=0" "$manifest"
need "IL2CPP code for arm64"              "^lib/arm64-v8a/libil2cpp.so" "$files"
need "OpenXR loader"                      "^lib/arm64-v8a/libopenxr_loader.so" "$files"
need "OpenXR starts with the app"         "^xrsdk-pre-init-library=UnityOpenXR" "$(unzip -p "$apk" assets/bin/Data/boot.config)"
need "OpenXR settings for Quest"            "^MetaQuestFeature Android" "$(unzip -p "$apk" assets/bin/Data/globalgamemanagers.assets | strings)"
if grep -vE "^lib/arm64-v8a/" <<<"$files" | grep -E "^lib/"; then echo "WRONG    other architectures are included"; bad=1; else echo "ok       only arm64 libraries"; fi
if [ "$SPDVR_DEV" != 1 ]; then
  if grep -q "^application-debuggable" <<<"$badging"; then echo "WRONG    debuggable: a development build"; bad=1; else echo "ok       not debuggable"; fi
fi
if [ "$SPDVR_NO_HOST" != 1 ]; then
  need "game natives (libgdx.so)"         "^lib/arm64-v8a/libgdx.so" "$files"
  need "game assets"                      "^assets/sprites/rat.png" "$files"
fi
echo "permissions:"; grep "uses-permission" <<<"$badging" | sed 's/^/  /'
echo "native libraries:"; unzip -lv "$apk" 'lib/*' | awk '/lib\//{printf "  %6.1f MB  %s\n",$1/1048576,$NF}'
exit $bad
