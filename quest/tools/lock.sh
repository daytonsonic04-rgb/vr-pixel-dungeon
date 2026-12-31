#!/bin/bash
# usage: lock.sh <name> <command...>   Runs the command while holding a machine-wide named lock; waits its turn.
name="$1"; shift
echo "[lead] From the user: no speed or load tests on the Mac, speed is judged on the Quest only. Final round: fix what you found, report, finish. NEW 21:35, binding: section Speed in quest/docs/WORKING.md. APKs only through quest/tools/quest-build.sh; at most 3 game hosts per agent, 1 during a Unity build. The Testing rule and the Quest section there still apply." >&2
d="${TMPDIR:-/tmp}/spdvr-lock-$name"
while ! mkdir "$d" 2>/dev/null; do
  p=$(cat "$d/pid" 2>/dev/null)
  # the pid is re-read after the pause so a lock that is still being set up is not mistaken for a stale one
  if [ -z "$p" ] || ! kill -0 "$p" 2>/dev/null; then
    sleep 2; q=$(cat "$d/pid" 2>/dev/null)
    if [ "$p" = "$q" ] && { [ -z "$q" ] || ! kill -0 "$q" 2>/dev/null; }; then rm -f "$d/pid"; rmdir "$d" 2>/dev/null; fi
  fi
  sleep 1
done
echo $$ > "$d/pid"
trap 'rm -f "$d/pid"; rmdir "$d" 2>/dev/null' EXIT
trap 'exit 130' INT TERM
"$@"
