#!/bin/bash
# The sources end in .cs.txt so that no tool takes them for part of the Unity project.
# usage: run.sh <output folder> [texture filter] [nosheets]   Checks the sprite extruder on every frame, without starting Unity.
# FAILS IF: it does not compile; any frame of any sprite, item or plant gives a mesh with inward triangles, texels outside
#   its own drawing or a hole in its volume; a hidden mimic differs from the chest it imitates by more than the original
#   drawings do; or a mesh exceeds 3000 triangles. Contact sheets are for the eye: look for missing parts, wrong backs,
#   smeared faces.
set -e
here="$(cd "$(dirname "$0")" && pwd)"
u=/Applications/Unity/Hub/Editor/6000.3.31f1/Unity.app/Contents/Resources/Scripting
out="$1"; mkdir -p "$out"; out="$(cd "$out" && pwd)"
refs=(); for d in "$u"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/*.dll; do case "$(basename "$d")" in System.*|netstandard.dll|mscorlib.dll|Microsoft.Win32*) refs+=("-r:$d");; esac; done
"$u/NetCoreRuntime/dotnet" exec "$u/DotNetSdkRoslyn/csc.dll" -nologo -nostdlib -optimize -langversion:latest -nowarn:CS1701,CS1702 "${refs[@]}" -out:"$out/actors.dll" \
  "$here"/*.cs.txt "$here/../SpriteManifest.cs" "$here"/../../../../Scripts/Actors/{SpriteExtruder,SpriteLooks}.cs "$here"/../../../../Scripts/Actors/Solids/*.cs
cp "$u/DotNetSdkRoslyn/csc.runtimeconfig.json" "$out/actors.runtimeconfig.json"
cd "$here"; DOTNET_gcServer=0 "$u/NetCoreRuntime/dotnet" exec "$out/actors.dll" "$out" "${@:2}"
