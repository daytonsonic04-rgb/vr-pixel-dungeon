#!/bin/bash
# Applies all project settings (SPDVR.Editor.ProjectSetup). Safe to repeat. Also resolves packages in a fresh checkout.
source "$(dirname "$0")/unity-common.sh"
wait_compiles editor || exit 1
run_unity setup -quit -executeMethod SPDVR.Editor.ProjectSetup.Run || exit 1
grep -E "^XR validation|^SPDVR" "$project/Logs/setup.log"
