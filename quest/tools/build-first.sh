#!/bin/bash
# usage: build-first.sh <pid>   As long as that process lives, our game hosts and bridge tests run as background processes, so that the compiler
# gets the fast cores. "nice" is not enough: macOS ranks a host's main thread above every compiler. Undone at the end.
# Only processes with -Dspdvr.port or -Dspdvr.jar (test-bridge.sh) are touched; those of unity-shot.sh are left alone, as their pictures show timing.
hosts() { pgrep -f '[-]Dspdvr\.(port|jar)=' | while read -r p; do ps -o command= -p "$p" | grep -q 'spdvr-shot' || echo "$p"; done; }
restore() { for p in $(hosts); do taskpolicy -B -p "$p" 2>/dev/null; done; }
trap restore EXIT; trap 'exit 0' INT TERM
while kill -0 "$1" 2>/dev/null; do for p in $(hosts); do taskpolicy -b -p "$p" 2>/dev/null; done; sleep 5; done
