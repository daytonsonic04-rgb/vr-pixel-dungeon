#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Makes empty motions to fill in, with their .meta:   motion-new.sh RatIdle RatAttack
here="$(cd "$(dirname "$0")/../unity/Assets/SPDVR/Scripts/Actors/Motions" && pwd)"
for n in "$@"; do f="$here/$n.cs"; [ -e "$f" ] && { echo "$n is there already"; continue; }
printf '%s\n' "// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors." "// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty." "namespace SPDVR.Actors {" "" "sealed class $n : Motion {" "	public $n() { Length = 2; Hit = 0.25f; Frames = new[] { 0 }; Fps = 1; }" "" "	public override void Pose(Poser p, float t) { }" "}" "}" > "$f"
printf 'fileFormatVersion: 2\nguid: %s\n' "$(uuidgen | tr -d - | tr A-F a-f)" > "$f.meta"; echo "$f"; done
