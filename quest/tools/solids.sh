#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Pictures of the 3D bodies of creatures in seconds, without Unity. Any number of these can run at once.
#   solids.sh <output folder> <file> <sheet>...   for example: solids.sh /tmp/rat Beasts rat snake      (rat:2 = only its row 2, rat:2:5 = pictures of its frame 5)
# file: Solids/<file>.cs; only that one is compiled with the kit, so unfinished files of others do not disturb. "all": every file.
# For every row of a sheet: <sheet>-<row>-original.png, -front.png and -side.png, one picture each, and -sheet.png with the original, five views
# (front, half turned, side, back, above) and every frame under its original.
# FAILS IF: it does not compile, a frame is empty, a colour is a transparent pixel, or a body has more than 7000 triangles.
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
if [ "$file" = all ]; then src=("$act"/Solids/*.cs); else src=("$act"/Solids/{Sculptor,Solids,Figure}.cs "$act/Solids/$file.cs"); [ "$file" != Heroes ] && ! grep -q HeroBody "$act/Solids/$file.cs" || { [ -f "$act/Solids/HeroBody.cs" ] && src+=("$act/Solids/HeroBody.cs"); }; fi
for m in "$act"/Motions/*.cs; do [ -f "$m" ] || continue; n="$(basename "$m" .cs)"; if cat "${src[@]}" | grep -qw "$n"; then src+=("$m"); fi; done
all=("$off"/*.cs.txt "$off/../SpriteManifest.cs" "$act"/{SpriteExtruder,SpriteLooks,Rig}.cs "${src[@]}")
# compiled only when a source changed since this folder's last run
sum="$(cat "${all[@]}" | shasum | cut -c1-16)"; dll="$out/solids-$sum.dll"
if [ ! -f "$dll" ]; then
	mkdir -p "$out/tmp$$"
	refs=(); for d in "$u"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/*.dll; do case "${d##*/}" in System.*|netstandard.dll|mscorlib.dll|Microsoft.Win32*) refs+=("-r:$d");; esac; done
	"$u/NetCoreRuntime/dotnet" exec "$u/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -optimize -langversion:9.0 -nowarn:CS1701,CS1702,CS8321 "${refs[@]}" -out:"$out/tmp$$/${dll##*/}" "${all[@]}"
	cp "$u/DotNetSdkRoslyn/csc.runtimeconfig.json" "${dll%.dll}.runtimeconfig.json"; mv "$out/tmp$$/${dll##*/}" "$dll"; rmdir "$out/tmp$$"
fi
cd "$off"; DOTNET_gcServer=0 "$u/NetCoreRuntime/dotnet" exec "$dll" "$out" solids "$@"
