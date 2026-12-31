#!/bin/bash
# FAILS IF: any script of the three assemblies does not compile for the chosen variants (exit 1); exit 2 if Unity never compiled here.
# Compiles all C# in seconds, without starting Unity and without the Unity lock. Everyone can run it at any time.
#   unity-check.sh                 editor (with tests), Android and macOS player variants
#   unity-check.sh -t android      one variant: editor, android or mac
#   unity-check.sh Scripts/Fx/     show, and fail on, only errors in paths that contain this text
# It needs one earlier Unity run in this checkout (unity-setup.sh). The compiled files go to a folder of this run.
source "$(dirname "$0")/unity-common.sh"
targets=editor,android,mac
if [ "$1" = -t ]; then targets="$2"; shift 2; fi
out="${SPDVR_CHECK_OUT:-}"
if [ -z "$out" ]; then out="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-check.XXXXXX")"; trap 'rm -rf "$out"' EXIT; fi
python3 -I "$tools/unity-check.py" "$project" "$UNITY_HOME" "$out" "$targets" "$@"
