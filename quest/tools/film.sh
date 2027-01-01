#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Films and checks the motions of a 3D body in seconds, without Unity. Any number of these can run at once.
#   film.sh <output folder> <File> <sheet>[:row[:column]] [motion|all] [video.mp4]     for example: film.sh /tmp/x Robots dm300 attack
# File: Solids/<File>.cs; compiled are it, the kit, and every Motions/*.cs whose classes it names.
# Pictures: <sheet>-<motion>.png: 12 moments from left to right, twice 6: the original's frame, the body from 45 degrees, and from its side; red bar: the hit.
# FAILS IF: it does not compile, the body at rest looks different from the approved one, a loop jumps, an attack does not begin and end at rest,
# a motion hardly moves, jumps, sinks into the floor, or names a part that the body has not.
# at most 8 at a time on this machine; the others sleep until a place is free
if [ -z "$SPDVR_PLACE" ]; then export SPDVR_PLACE=1
	for i in 1 2 3 4 5 6 7 8; do lockf -k -s -t 0 "/tmp/spdvr-place-$i" "$0" "$@"; r=$?; [ $r = 75 ] || exit $r; done
	exec lockf -k "/tmp/spdvr-place-$((RANDOM % 8 + 1))" "$0" "$@"
fi
set -e
[ $# -ge 3 ] || { sed -n 3,9p "$0"; exit 1; }
here="$(cd "$(dirname "$0")/../unity/Assets/SPDVR" && pwd)"; off="$here/Tests/Editor/Actors/Offline~"; act="$here/Scripts/Actors"
u=/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/Resources/Scripting
mkdir -p "$1"; out="$(cd "$1" && pwd)"; file="$2"; shift 2
src=("$act"/Solids/{Sculptor,Solids,Figure}.cs "$act/Solids/$file.cs")
[ "$file" != Heroes ] && ! grep -q HeroBody "$act/Solids/$file.cs" || { [ "$file" = HeroBody ] || src+=("$act/Solids/HeroBody.cs"); }
for m in "$act"/Motions/*.cs; do n="$(basename "$m" .cs)"; if cat "${src[@]}" | grep -qw "$n"; then src+=("$m"); fi; done
all=("$off"/*.cs.txt "$off/../SpriteManifest.cs" "$act"/{SpriteExtruder,SpriteLooks,Rig}.cs "${src[@]}")
# compiled only when a source changed since this folder's last run
sum="$(cat "${all[@]}" | shasum | cut -c1-16)"; dll="$out/film-$sum.dll"
if [ ! -f "$dll" ]; then
	mkdir -p "$out/tmp$$"
	refs=(); for d in "$u"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/*.dll; do case "${d##*/}" in System.*|netstandard.dll|mscorlib.dll|Microsoft.Win32*) refs+=("-r:$d");; esac; done
	"$u/NetCoreRuntime/dotnet" exec "$u/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -optimize -langversion:9.0 -nowarn:CS1701,CS1702,CS8321 "${refs[@]}" -out:"$out/tmp$$/${dll##*/}" "${all[@]}"
	cp "$u/DotNetSdkRoslyn/csc.runtimeconfig.json" "${dll%.dll}.runtimeconfig.json"; mv "$out/tmp$$/${dll##*/}" "$dll"; rmdir "$out/tmp$$"
fi
cd "$off"; DOTNET_gcServer=0 "$u/NetCoreRuntime/dotnet" exec "$dll" "$out" film "$@"
