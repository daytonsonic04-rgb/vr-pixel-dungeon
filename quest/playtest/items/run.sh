#!/bin/bash
# usage: run.sh <out folder> <main class> [args]    Compiles and runs one of the tests here; <out> gets the jars, the
# temporary saves and nothing of the user's. JFLAGS="-Dx=y" passes flags to the test.
set -e
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../../.." && pwd)"
source "$root/quest/tools/env.sh"
out="$1"; main="$2"; shift 2
"$here/build.sh" "$out"
data="$(mktemp -d "$out/data.XXXXXX")"
trap 'rm -rf "$data"' EXIT
"$JAVA_HOME/bin/java" -Xmx400m -Dfile.encoding=UTF-8 -Djava.awt.headless=true $JFLAGS "-Dspdvr.jar=$out/host.jar" \
  -cp "$out/classes:$out/tests.jar:$out/host.jar" "com.shatteredpixel.shatteredpixeldungeon.quest.desktop.$main" "$data" "$out" "$@"
