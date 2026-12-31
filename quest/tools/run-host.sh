#!/bin/bash
# usage: run-host.sh [-Dspdvr.data=DIR] [-Dspdvr.port=N] [-Dspdvr.token=T] [-Dspdvr.debug=true] [other -D flags]
# Runs the desktop host without a window. Prints "SPDVR host on port N" once a client can connect.
# Builds the jars only when a source is newer than they are. BUILD_ONLY=1 stops after that.
# Without spdvr.data the saves go to quest/desktop-host/build/data, never to those of the real game.
set -e
root="$(cd "$(dirname "$0")/../.." && pwd)"
source "$root/quest/tools/env.sh"
libs="$root/quest/desktop-host/build/libs"
jar="$libs/spdvr-host.jar"
tests="$libs/spdvr-host-tests.jar"

stale() {
  [ -f "$jar" ] && [ -f "$tests" ] || return 0
  local dirs=()
  for m in SPD-classes core desktop services quest/bridge quest/desktop-host; do
    [ -d "$root/$m/src" ] && dirs+=("$root/$m/src")
  done
  [ -n "$(find "${dirs[@]}" "$root/build.gradle" "$root/quest/bridge/build.gradle" "$root/quest/desktop-host/build.gradle" \
      -type f -newer "$tests" -print -quit)" ]
}

build() {
  # another one may have built them while this one waited for the lock
  stale || return 0
  cd "$root"
  # The jars get the time from before the build, not its end: a source saved while Gradle runs is then newer than they are,
  # and the next caller builds again. One second earlier still, for files whose time is kept in whole seconds.
  marker="$(mktemp "${TMPDIR:-/tmp}/spdvr-build.XXXXXX")"
  trap 'rm -f "$marker"' EXIT
  touch -A -01 "$marker" 2>/dev/null || touch -d '1 second ago' "$marker" # macOS, Linux
  ./gradlew -q :quest:desktop-host:hostJars
  # also needed because jars that came out the same keep their old time
  touch -r "$marker" "$jar" "$tests"
}

if stale; then
  if [ "$SPDVR_LOCKED" = 1 ]; then build; exit 0; fi
  SPDVR_LOCKED=1 BUILD_ONLY=1 "$root/quest/tools/lock.sh" gradle "$root/quest/tools/run-host.sh" >&2
fi
[ "$BUILD_ONLY" = 1 ] && exit 0

data=()
case " $* " in *" -Dspdvr.data="*) ;; *) data=("-Dspdvr.data=$root/quest/desktop-host/build/data") ;; esac
first=()
[ "$(uname)" = Darwin ] && first=(-XstartOnFirstThread)
# From a copy, as a build must not replace the jar of a host that runs; on APFS that takes no space. This process turns
# into the host, so that whoever started it can stop it by its id, and a small one waits for its end to remove the copy.
own="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-host.XXXXXX")"
cp -c "$jar" "$own/host.jar" 2>/dev/null || cp "$jar" "$own/host.jar"
( while kill -0 $$ 2>/dev/null; do sleep 2; done; rm -rf "$own" ) </dev/null >/dev/null 2>&1 &
exec "$JAVA_HOME/bin/java" "${first[@]}" -Xmx1g -Djava.awt.headless=true "${data[@]}" "$@" -jar "$own/host.jar"
