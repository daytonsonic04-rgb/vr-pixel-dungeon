#!/bin/bash
# Puts the finished game, its source and the install steps into one folder:   handoff.sh <folder>
# FAILS IF: there is no APK; something is not committed; the APK has no stamp of quest-build.sh or is not the one stamped; it is
#   not a release build of a commit; anything that goes into the APK has changed since that commit (documents, tools and
#   tests may); or a personal path is left.
root="$(cd "$(dirname "$0")/../.." && pwd)"; cd "$root" || exit 1
[ $# = 1 ] || { sed -n 2,5p "$0"; exit 1; }
apk="$root/quest/unity/Builds/SPDVR.apk"; [ -f "$apk" ] || { echo "no $apk" >&2; exit 1; }
[ -z "$(git status --porcelain)" ] || { echo "not everything is committed" >&2; git status --short | head >&2; exit 1; }
# What goes into the APK: everything but these. The same list is in quest-build.sh.
in_apk=(. ':(exclude)README.md' ':(exclude)MODIFICATIONS.md' ':(exclude)quest/docs' ':(exclude)quest/tools' ':(exclude)quest/playtest' ':(exclude)quest/desktop-host' ':(exclude)quest/unity/Assets/SPDVR/Tests')
refuse() { echo "refused: $*; build again with quest-build.sh" >&2; exit 1; }
tmp="$(mktemp -d)" || exit 1; trap 'rm -rf "$tmp"' EXIT
stamp="$(cat "$apk.txt" 2>/dev/null)" || refuse "the APK has no stamp ($apk.txt)"
value() { sed -n "s/^$1 //p" <<<"$stamp"; }
cp "$apk" "$tmp/checked.apk" || exit 1   # what is checked is what is handed over, even if a build ends meanwhile
sum="$(shasum -a 256 < "$tmp/checked.apk")"; [ "$(value sha256)" = "${sum%% *}" ] || refuse "the APK is not the one its stamp was made for"
[ "$(value build)" = release ] || refuse "the APK is not a release build but '$(value build)'"
commit="$(value commit)"; [[ "$commit" =~ ^[0-9a-f]{40}$ ]] || refuse "the APK was not built from a commit ('$commit')"
git diff --quiet "$commit" HEAD -- "${in_apk[@]}" || refuse "the source has changed since the APK was built from ${commit:0:9}"
mkdir -p "$1"; out="$(cd "$1" && pwd)" || exit 1
# Without our notes from the work, and the original's texts for its store pages: neither is needed to build the app.
git archive --prefix=vr-pixel-dungeon-source/ HEAD -- . ':(exclude)quest/docs/reports' ':(exclude)quest/docs/INTEGRATION.md' ':(exclude)quest/docs/WORKING.md' ':(exclude)metadata' | tar -x -C "$tmp" || exit 1
# With the game library that is in this APK, so that the project can be built with Unity alone.
lib=quest/unity/Assets/Plugins/Android/spdvr; mkdir -p "$tmp/vr-pixel-dungeon-source/$lib"
cp "$root/$lib/spdvr.aar" "$root/$lib/spdvr.aar.meta" "$tmp/vr-pixel-dungeon-source/$lib/" || exit 1
# a folder of the machine this was made on, in some test scripts
grep -rlIE "/private/tmp/claude-[0-9]+/s/[0-9]+/scratchpad" "$tmp" | while IFS= read -r f; do LC_ALL=C sed -i '' -E "s#/private/tmp/claude-[0-9]+/s/[0-9]+/scratchpad#/tmp/spdvr#g" "$f"; done
user="$(id -un)"
grep -rlI "$user" "$tmp" | while IFS= read -r f; do LC_ALL=C sed -i '' "s#/Users/$user#/Users/me#g; s#-Users-$user#-Users-me#g; s#$user#me#g" "$f"; done
! grep -rqI "$user" "$tmp" || { echo "the user name is still in the source" >&2; exit 1; }
rm -f "$out/VR Pixel Dungeon source code.zip"   # zip would keep what is no longer in the source
(cd "$tmp" && zip -qr "$out/VR Pixel Dungeon source code.zip" vr-pixel-dungeon-source) || exit 1
cp "$tmp/checked.apk" "$out/VR Pixel Dungeon.apk" && cp "$root/LICENSE.txt" "$out/License (GPLv3).txt" && sed -E 's/\*\*//g; s/^#+ //' "$root/quest/docs/INSTALL.md" > "$out/How to install.txt" && cp "$root/THIRD-PARTY-NOTICES.md" "$out/Third-party notices.txt" || exit 1
ls -la "$out"
