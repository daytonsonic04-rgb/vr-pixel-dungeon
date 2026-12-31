#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Runs every test of this folder, two at a time, each with a copy of the prebuilt jar and data folders in MENUS_WORK.
# FAILS IF: one of them ends with another code than 0. What fails each is at the top of its file.
cd "$(dirname "$0")" || exit 2
export MENUS_WORK="${MENUS_WORK:-${TMPDIR:-/tmp}/spdvr-menus}"
mkdir -p "$MENUS_WORK"
python3 -c 'import vr; vr.build()' || exit 2
one() {
	name="$1"; shift
	python3 -u "$@" </dev/null >"$MENUS_WORK/$name.txt" 2>&1
	code=$?; echo "$name: exit $code"; echo "$name $code" >>"$MENUS_WORK/codes"
}
: >"$MENUS_WORK/codes"
( one kill t_kill.py; one first t_first.py; one keys t_keys.py; one seed t_seed.py; one text t_text.py; one quick t_quick.py; one lag t_lag.py ) &
( one menus t_menus.py; one runs t_runs.py; one death t_death.py; one life t_life.py; one sliders t_settings.py sliders; one random t_random.py; one languages t_settings.py languages ) &
wait
! grep -qv ' 0$' "$MENUS_WORK/codes"
