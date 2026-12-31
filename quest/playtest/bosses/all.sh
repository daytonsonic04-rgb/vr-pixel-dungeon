#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
# Runs every test, two hosts at once. Exits non-zero if one fails. Needs prepare.py to have been run once (the save for ending.py).
# usage: all.sh [folder for the output]
cd "$(dirname "$0")"; W="${BOSS_WORK:-/tmp/spdvr/bosses}"; O="${1:-$W/out}"; mkdir -p "$O"; ./build.sh || exit 2
one() { n="$1"; shift
	while [ "$(memory_pressure | sed -n 's/.*percentage: \([0-9]*\)%/\1/p')" -lt 25 ]; do sleep 5; done
	python3 -u "$@" > "$O/$n.out" 2>&1; echo "exit $?" >> "$O/$n.out"; echo "$n: $(grep -a RESULT "$O/$n.out") $(tail -1 "$O/$n.out")"; }
a() { one goo goo.py; one tengu tengu.py; one dm300 dm300.py; one king king.py; one ending-win ending.py win; one regions regions.py; one sounds sounds.py; }
b() { one mimics mimics.py; one mine-crystal mine.py crystal; one mine-gnoll mine.py gnoll; one ending-ascend ending.py ascend; one vault vault.py; one beams beams.py; }
a & b & wait
one yog yog.py & one yog2 yog.py BBB-BBB-BBB & wait
! grep -L "RESULT.*PASS" "$O"/*.out | grep .
