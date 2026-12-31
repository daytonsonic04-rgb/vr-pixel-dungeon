#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# FAILS IF: a tour ends with another code than 0 (its own FAILS IF line says why), takes too long, finds no memory, or none ran.
# Runs the picture tours, each through unity-shot.sh, and gives one result for all of them.
#   unity-shots.sh [-j N] <output folder> [tour...]     for example: unity-shots.sh /tmp/shots fight throw
# Without names: every quest/tools/shots/*.txt and fx-game of the Unity tests. Not floor-times: it fails on frame times of
# the Mac, which the user has ruled out as a measure (only the Quest counts); it still runs when named.
# N tours run side by side (default 1), but one at a time while Unity builds. Each has a folder of its own with its pictures,
# report.txt, player.log and output.txt. The pictures need a look too: the tours say what would be wrong in them.
# Exit code: 0 all passed, 1 one failed or none ran, 130 interrupted
tools="$(cd "$(dirname "$0")" && pwd)"; repo="$(cd "$tools/../.." && pwd)"
memory_wait=600   # seconds to wait for 25% free memory
longest=1200      # seconds for a tour: up to 300 until the C# compiles, up to 600 for the script; twice that if it builds the player

usage() { sed -n 5,10p "$0" >&2; exit 1; }
most=1
if [ "$1" = -j ]; then most="$2"; shift; shift; fi
case "$most" in ''|*[!0-9]*|0*) usage ;; esac
case "$1" in ''|-*) usage ;; esac
mkdir -p "$1" && out="$(cd "$1" && pwd)" || exit 1
shift
unset SPDVR_PORT SPDVR_TOKEN SPDVR_RECORD   # every tour needs a fresh host of its own

file_of() {
  case "$1" in
    */*) ;;
    fx-game) echo "$repo/quest/unity/Assets/SPDVR/Tests/Editor/Fx/fx-game.txt" ;;
    *) echo "$tools/shots/$1.txt" ;;
  esac
}
names=()
if [ $# -gt 0 ]; then
  for n in "$@"; do case " ${names[*]} " in *" $n "*) ;; *) names+=("$n") ;; esac; done
else
  for f in "$tools"/shots/*.txt; do
    n="$(basename "$f" .txt)"
    [ "$n" = floor-times ] && { echo "floor-times: NOT RUN (it judges frame times of the Mac)"; continue; }
    [ -f "$f" ] && names+=("$n")
  done
  names+=(fx-game)
fi

pids=(); tours=(); starts=(); ends=()   # of the tours that run; the four belong together
passed=0; failed=0; ran=0

# Ends a process this script started and everything below it, and nothing else.
stop_tree() {
  local all="$*" more p i
  for i in 1 2 3 4 5 6 7 8 9 10 11 12; do
    more="$(ps -axo pid=,ppid= | awk -v all="$all" 'BEGIN { n = split(all, a, " "); for (i = 1; i <= n; i++) mine[a[i]] = 1 }
      { up[$1] = $2 } END { do { found = 0; for (p in up) if (!(p in mine) && (up[p] in mine)) { mine[p] = 1; found = 1 } } while (found)
      for (p in mine) if (p in up) printf "%s ", p }')"
    [ -n "$more" ] || return
    all="$more"
    # 10 seconds to end by themselves: the player saves and ends its host, unity-shot.sh removes its copy
    for p in $all; do if [ $i -gt 10 ]; then kill -KILL "$p"; elif [ $i = 1 ]; then kill -TERM "$p"; fi; done 2>/dev/null
    sleep 1
  done
}
interrupted() {
  trap '' INT TERM HUP
  echo "Interrupted; stopping what runs: ${tours[*]}" >&2
  [ ${#pids[@]} -gt 0 ] && stop_tree "${pids[@]}"
  exit 130
}
trap interrupted INT TERM HUP

fail() { failed=$((failed + 1)); printf '%-12s FAIL %4d s  %s\n' "$1" "$2" "$3"; }

# Reports the tours that ended and stops those that take too long.
collect() {
  local p=() t=() s=() e=() i code why
  for i in ${pids[@]+"${!pids[@]}"}; do
    local pid=${pids[$i]} name=${tours[$i]} took=$((SECONDS - ${starts[$i]}))
    if kill -0 "$pid" 2>/dev/null; then
      if [ $SECONDS -lt "${ends[$i]}" ]; then p+=("$pid"); t+=("$name"); s+=("${starts[$i]}"); e+=("${ends[$i]}"); continue; fi
      stop_tree "$pid"; wait "$pid" 2>/dev/null
      fail "$name" $took "stopped, as it had not ended after $took s"
      continue
    fi
    wait "$pid"; code=$?
    if [ $code -eq 0 ]; then passed=$((passed + 1)); printf '%-12s PASS %4d s\n' "$name" $took; continue; fi
    why="$(grep -m1 FAILED "$out/$name/report.txt" 2>/dev/null)"                                      # a check of the script
    [ -n "$why" ] || why="$(grep -m1 -E '^[0-9.]+  (Error|Exception|Assert): ' "$out/$name/report.txt" 2>/dev/null)"   # a logged error
    [ -n "$why" ] || why="no FAILED line; see $out/$name/output.txt"
    fail "$name" $took "code $code: $why"
  done
  pids=(${p[@]+"${p[@]}"}); tours=(${t[@]+"${t[@]}"}); starts=(${s[@]+"${s[@]}"}); ends=(${e[@]+"${e[@]}"})
}
# Waits until fewer than $1 tours run.
wait_below() { while collect; [ ${#pids[@]} -ge "$1" ]; do sleep 1; done; }

# The same question as in unity-shot.sh, which then builds the player.
player_is_old() {
  local project="${SPDVR_PROJECT:-$repo/quest/unity}"
  [ ! -d "$project/Builds/mac/SPDVR.app" ] || [ "$("$tools/unity-check.py" --content "$project")" != "$(cat "$project/Builds/mac/content.txt" 2>/dev/null)" ]
}
building() { pgrep -f SPDVR.Editor.Builder >/dev/null; }
memory_free() {
  local free; free="$(memory_pressure | sed -n 's/.*free percentage: \([0-9]*\)%.*/\1/p')"
  [ "${free:-0}" -ge 25 ]
}

for name in "${names[@]}"; do
  file="$(file_of "$name")"
  if [ ! -f "$file" ]; then fail "$name" 0 "there is no such tour"; continue; fi
  wait_below "$most"
  building && wait_below 1
  # a player that is out of date is built by one tour alone; the others start when it has ended
  old=; if player_is_old; then old=1; wait_below 1; fi
  begin=$SECONDS
  # tours that have just started have not taken their memory yet, so leave some time between two
  while [ ${#pids[@]} -gt 0 ] && [ $((SECONDS - begin)) -lt 15 ]; do sleep 1; collect; done
  begin=$SECONDS; low=
  until memory_free; do
    [ $((SECONDS - begin)) -lt $memory_wait ] || { low=1; break; }
    sleep 5; collect
  done
  if [ -n "$low" ]; then fail "$name" $((SECONDS - begin)) "not started: under 25% of the memory free for $memory_wait s"; continue; fi
  mkdir -p "$out/$name"; rm -f "$out/$name/report.txt"
  "$tools/unity-shot.sh" "$file" "$out/$name" >"$out/$name/output.txt" 2>&1 </dev/null &
  pids+=($!); tours+=("$name"); starts+=($SECONDS); ends+=($((SECONDS + longest * (1 + ${old:-0}))))
  ran=$((ran + 1))
  [ -z "$old" ] || wait_below 1
done
wait_below 1
echo "$passed passed, $failed failed, $ran of ${#names[@]} ran"
[ $failed -eq 0 ] && [ $ran -gt 0 ] && [ $passed -eq ${#names[@]} ]
