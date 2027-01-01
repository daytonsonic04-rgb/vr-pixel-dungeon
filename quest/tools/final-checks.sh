#!/bin/bash
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# FAILS IF: any check below fails, does not end in its time, or could not start (memory, a Quest build that does not end).
# All checks before the final build, in one go:   final-checks.sh <output folder>
# It may start beside a Quest build. Two lanes run side by side: lane A (compiling, Unity tests, sprites, tours) at any time,
# lane B (tests with game hosts) starts each entry only while no Quest build runs. At most 3 game hosts, or 1 beside a build;
# a group of lane B that already runs when a build starts is not stopped. slow and real-game judge times, so they come last.
# What failed runs once more, alone. Each entry has its log in the output folder. Look at the pictures in tours/ yourself.
# Exit code: 0 all passed the first time; 2 something passed only on the repeat: look at it; 1 something failed twice or did
# not run; 130 interrupted.
case "$1" in ''|-*) sed -n 3,10p "$0" >&2; exit 1 ;; esac
[ $# = 1 ] || { sed -n 3,10p "$0" >&2; exit 1; }
tools="$(cd "$(dirname "$0")" && pwd)"; repo="$(cd "$tools/../.." && pwd)"
mkdir -p "$1" && out="$(cd "$1" && pwd)" && cd "$repo" || exit 1
source "$tools/env.sh"
# these would test something else than the tree, or less of it
unset SPDVR_DEV SPDVR_NO_HOST SPDVR_PROJECT SPDVR_UNITY_LOCK SPDVR_PORT SPDVR_TOKEN SPDVR_LOCKED SPDVR_CHECK_OUT SEEDS PLAY BUILD_ONLY

memory_wait=600   # seconds to wait for 30% free memory
build_wait=1800   # seconds to wait for the end of a Quest build
poll=5            # seconds between two looks at them
entries="unity-check unity-test actors tours bridge-basics bridge-input bridge-floors bridge-playthrough speed android-host slow real-game"
tests="$repo/quest/unity/Assets/SPDVR/Tests/Editor"
state="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-final.XXXXXX")" || exit 1
trap 'rm -rf "${state:?}"' EXIT

bridge_tests() {
  case "$1" in
    bridge-basics) echo classes depths ui ;;
    bridge-input) echo text hints wands connections ;;
    bridge-*) echo "${1#bridge-}" ;;
    slow|speed) echo "$1" ;;
  esac
}
# command_of <entry> <"" or "-repeat"> [names of the parts to repeat]
command_of() {
  local e="$1" again="$2" jobs=1; shift 2
  case "$e" in
    unity-check|unity-test) "$tools/$e.sh" ;;
    actors) bash "$tests/Actors/Offline~/run.sh" "$out/actors$again" ;;
    tours) "$tools/unity-shots.sh" "$out/tours$again" "$@" ;;
    bridge-*|slow|speed)
      case "$e$again" in bridge-*-repeat) ;; bridge-*) jobs=2 ;; esac
      [ $# -gt 0 ] || set -- $(bridge_tests "$e")
      "$tools/test-bridge.sh" -j $jobs "$@" ;;
    real-game) python3 "$tests/Interaction/Offline~/real-game.py" ;;
    android-host) "$tools/lock.sh" gradle ./gradlew :quest:android-host:testDebugUnitTest ;;
    *) echo "FAILED: no command for $e"; return 1 ;;
  esac
}
# seconds until an entry counts as hanging; they include waiting for the locks of others
limit_of() { case "$1" in tours) echo 3600 ;; unity-test|bridge-playthrough) echo 2400 ;; unity-check|actors|real-game) echo 900 ;; *) echo 1800 ;; esac; }
beside_build() { case "$1" in unity-check|unity-test|actors|tours) true ;; *) false ;; esac; }

# A live quest-build.sh, or Unity itself with the builder. Shells and agents whose command line only mentions them do not count.
building() {
  local all line path
  local unity='^ *[0-9]+ +([^ ]*/)?Unity (.* )?-executeMethod SPDVR\.Editor\.Builder'
  local shell='^ *[0-9]+ +([^ ]*/)?(ba|z)?sh (-[abd-z]+ )*(.*)$'
  all="$(ps -axww -o pid=,args=)" || return 0   # not known: do not start
  while IFS= read -r line; do
    [[ "$line" =~ $unity ]] && return 0
    [[ "$line" =~ $shell ]] || continue
    path="${BASH_REMATCH[4]%%quest-build.sh*}"; [ "$path" != "${BASH_REMATCH[4]}" ] || continue
    path="${path}quest-build.sh"
    # what the shell runs is that script, and not a text or another script that names it; our paths contain spaces
    case "$path" in
      /*/quest-build.sh) [ -f "$path" ] && return 0 ;;
      *[[:space:]]*) ;;
      quest-build.sh|*/quest-build.sh) return 0 ;;
    esac
  done <<<"$(grep -aE 'quest-build\.sh|SPDVR\.Editor\.Builder' <<<"$all")"
  return 1
}
memory_free() {
  local free; free="$(memory_pressure | sed -n 's/.*free percentage: \([0-9]*\)%.*/\1/p')"
  [ "${free:-0}" -ge 30 ]
}
# Waits until the entry may start; if not, sets why. After a wait in vain the next entries of the lane look only once, so that a
# Mac without memory does not take hours to say so; the first that may start brings the full time back.
memory_left=$memory_wait; build_left=$build_wait
may_start() {
  local begin
  while true; do
    begin=$SECONDS
    if ! beside_build "$1" && building; then
      [ $build_left -gt 0 ] || { why="not started: a Quest build still ran after $build_wait s"; return 1; }
      sleep $poll; build_left=$((build_left - (SECONDS - begin)))
    elif ! memory_free; then
      [ $memory_left -gt 0 ] || { why="not started: under 30% of the memory free for $memory_wait s"; return 1; }
      sleep $poll; memory_left=$((memory_left - (SECONDS - begin)))
    else
      memory_left=$memory_wait; build_left=$build_wait; return 0
    fi
  done
}

# Ends a process this script started and everything below it, and nothing else. (As in unity-shots.sh.)
stop_tree() {
  local all="$*" more p i
  for i in 1 2 3 4 5 6 7 8 9 10 11 12; do
    more="$(ps -axo pid=,ppid= | awk -v all="$all" 'BEGIN { n = split(all, a, " "); for (i = 1; i <= n; i++) mine[a[i]] = 1 }
      { up[$1] = $2 } END { do { found = 0; for (p in up) if (!(p in mine) && (up[p] in mine)) { mine[p] = 1; found = 1 } } while (found)
      for (p in mine) if (p in up) printf "%s ", p }')"
    [ -n "$more" ] || return
    all="$more"
    # 10 seconds to end by themselves: hosts save, scripts remove their copies and locks
    for p in $all; do if [ $i -gt 10 ]; then kill -KILL "$p"; elif [ $i = 1 ]; then kill -TERM "$p"; fi; done 2>/dev/null
    sleep 1
  done
}

first_failure() {
  local line
  line="$(grep -av '^PASS\|^\[lead\]' "$1" | grep -aE -m1 '(^|[^A-Za-z])(FAIL|FAILED|FAILURE)[^A-Za-z]|error CS[0-9]|Exception|[Ee]rror: ')"
  [ -n "$line" ] || line="$(grep -av '^\[lead\]' "$1" | grep -a '[^[:space:]]' | tail -1)"
  printf '%s' "${line:-no output}" | cut -c1-300
}
# run_entry <entry> <"" or "-repeat"> [parts]   The result goes to $state/<entry>: PASS, FAIL, NOTRUN, or RUNNING if this is stopped
run_entry() {
  local e="$1" again="$2" log="$out/$1$2.log" why="" pid begin limit code result
  if ! may_start "$e"; then
    echo "$why" > "$log"; echo NOTRUN > "$state/$e"
    printf '%-19s FAIL    0 s  %s\n' "$e$again" "$why"; return
  fi
  echo RUNNING > "$state/$e"; begin=$SECONDS; limit=$(limit_of "$e")
  command_of "$@" > "$log" 2>&1 </dev/null &
  pid=$!; running=$pid
  while kill -0 $pid 2>/dev/null; do
    if [ $((SECONDS - begin)) -ge $limit ]; then why="stopped, as it had not ended after $limit s"; stop_tree $pid; break; fi
    sleep 1
  done
  wait $pid 2>/dev/null; code=$?; running=
  if [ -z "$why" ] && [ $code = 0 ]; then
    result=PASS
  else
    result=FAIL; [ -n "$why" ] && echo "FAILED: $why" >> "$log"
    why="${why:-code $code: $(first_failure "$log")}; see $log"
  fi
  echo $result > "$state/$e"
  printf '%-19s %s %4d s  %s\n' "$e$again" $result $((SECONDS - begin)) "$why"
}
# The parts of an entry that failed. Nothing, which means all, unless the log is complete and names them.
failed_parts() {
  local log="$out/$1.log" t
  [ "$(cat "$state/$1" 2>/dev/null)" = FAIL ] || return
  case "$1" in
    tours) tail -1 "$log" | grep -qE '^[0-9]+ passed, [0-9]+ failed, ' && awk '$2 == "FAIL" && $4 == "s" { print $1 }' "$log" ;;
    bridge-*)
      [ "$(tail -1 "$log")" = FAILED ] && ! grep -q '^xargs: ' "$log" || return
      for t in $(bridge_tests "$1"); do grep -qE "^FAIL $t(-[0-9]+)?[: ]" "$log" && echo "$t"; done ;;
  esac
}

repeated=" "
summary() {
  local e s good=0 once=0 bad=0 text=""
  for e in $entries; do
    s="$(cat "$state/$e" 2>/dev/null)"
    case "$repeated$s" in
      *" $e "*PASS) once=$((once + 1)); text="$text  $e: FAILED ONCE, passed on repeat; see $out/$e.log and $out/$e-repeat.log"$'\n' ;;
      *PASS) good=$((good + 1)) ;;
      *" $e "*FAIL) bad=$((bad + 1)); text="$text  $e: FAILED, also on repeat; see $out/$e.log and $out/$e-repeat.log"$'\n' ;;
      *FAIL) bad=$((bad + 1)); text="$text  $e: FAILED; see $out/$e.log"$'\n' ;;
      *RUNNING) bad=$((bad + 1)); text="$text  $e: DID NOT END"$'\n' ;;
      *) bad=$((bad + 1)); text="$text  $e: DID NOT RUN"$'\n' ;;
    esac
  done
  echo "--- $good passed the first time, $once only on repeat, $bad failed or did not run, after $((SECONDS / 60)) min"
  printf '%s' "$text"
  echo "  Left out on purpose: load, floor-times, quest/playtest, android-host/device-test. Pictures to look at: $out/tours"
  if [ $bad -gt 0 ]; then return 1; elif [ $once -gt 0 ]; then return 2; fi
}

running=; lanes=
interrupted() {
  trap '' INT TERM HUP
  echo "Interrupted; stopping what this script started" >&2
  [ -z "$lanes$running" ] || stop_tree $lanes $running
  summary; exit 130
}
trap interrupted INT TERM HUP

( for e in unity-check unity-test actors tours; do run_entry $e ""; done ) & a=$!; lanes="$a"
( for e in bridge-basics bridge-input bridge-floors bridge-playthrough speed android-host; do run_entry $e ""; done ) & b=$!; lanes="$a $b"
wait $a; lanes=$b; wait $b; lanes=
for e in slow real-game; do run_entry $e ""; done
for e in $entries; do
  [ "$(cat "$state/$e" 2>/dev/null)" = PASS ] && continue
  parts="$(failed_parts $e)"
  repeated="$repeated$e "; echo NOTRUN > "$state/$e"
  echo "$e: once more, alone${parts:+: $(echo $parts)}"
  run_entry $e -repeat $parts
done
summary
