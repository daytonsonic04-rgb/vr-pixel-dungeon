#!/bin/bash
# FAILS IF: unity-build-android.sh fails (validation, build or APK checks).
# Builds the headset APK in a project copy of its own, so that it runs beside the Mac builds, tests and pictures made in
# quest/unity instead of making them wait. Takes the sources of this moment. Same arguments as unity-build-android.sh.
# Output: quest/unity/Builds/SPDVR.apk, replaced only when everything passed, and SPDVR.apk.txt, which says from which commit
# it was built, how, and its sha256. handoff.sh takes only a release build of a commit.
tools="$(cd "$(dirname "$0")" && pwd)"; repo="$(cd "$tools/../.." && pwd)"
copy="${SPDVR_QUEST_COPY:?set SPDVR_QUEST_COPY to a folder outside the repository}"
# What goes into the APK: everything but these. The same list is in handoff.sh.
in_apk=(. ':(exclude)README.md' ':(exclude)MODIFICATIONS.md' ':(exclude)quest/docs' ':(exclude)quest/tools' ':(exclude)quest/playtest' ':(exclude)quest/desktop-host' ':(exclude)quest/unity/Assets/SPDVR/Tests')
# the commit, if all that goes into the APK is as committed there, else "uncommitted"
source_state() {
  local head dirty
  head="$(git -C "$repo" rev-parse --verify HEAD)" &&
    dirty="$(GIT_OPTIONAL_LOCKS=0 git -C "$repo" status --porcelain --untracked-files=all -- "${in_apk[@]}")" &&
    [ -z "$dirty" ] && echo "$head" || echo uncommitted
}
kind=""
case "${SPDVR_DEV:-} $* " in "1 "*|*" --dev "*) kind=dev;; esac
case "${SPDVR_NO_HOST:-} $* " in "1 "*|*" --no-host "*) kind="${kind:+$kind }no-host";; esac
commit="$(source_state)"   # before the C# is copied; the Java is exported later, from the live tree
"$tools/unity-mirror.sh" "$copy" || exit 1
# a second Unity needs memory: without it Unity loses its shader compiler (see run_build)
for i in $(seq 60); do
  free=$(memory_pressure | sed -n 's/.*free percentage: \([0-9]*\)%/\1/p')
  [ "${free:-0}" -ge 30 ] && break
  [ "$i" = 60 ] && { echo "Under 30% memory free for 10 minutes; not starting a second Unity" >&2; exit 1; }
  sleep 10
done
"$tools/build-first.sh" $$ &
SPDVR_PROJECT="$copy" SPDVR_UNITY_LOCK=unity-quest "$tools/unity-build-android.sh" "$@" || exit 1
[ "$(source_state)" = "$commit" ] || commit=uncommitted
apk="$repo/quest/unity/Builds/SPDVR.apk"; mkdir -p "$repo/quest/unity/Builds"
# the old stamp goes first, so that it never lies beside another APK
cp "$copy/Builds/SPDVR.apk" "$apk.new" && sum="$(shasum -a 256 < "$apk.new")" && rm -f "$apk.txt" && mv "$apk.new" "$apk" || exit 1
printf 'commit %s\nbuild %s\nsha256 %s\n' "$commit" "${kind:-release}" "${sum%% *}" > "$apk.txt" || echo "No stamp could be written: handoff.sh will refuse this APK" >&2
[ "$commit" != uncommitted ] || echo "The source was not committed or changed during the build: handoff.sh will refuse this APK" >&2
