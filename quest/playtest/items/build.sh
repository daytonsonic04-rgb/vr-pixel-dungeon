#!/bin/bash
# Compiles the tests of this folder against a private copy of the host's jars, into $1. No Gradle.
set -e
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../../.." && pwd)"
source "$root/quest/tools/env.sh"
out="$1"; mkdir -p "$out/classes"
[ -f "$out/host.jar" ] || cp "$root"/quest/desktop-host/build/libs/spdvr-host.jar "$out/host.jar"
[ -f "$out/tests.jar" ] || cp "$root"/quest/desktop-host/build/libs/spdvr-host-tests.jar "$out/tests.jar"
"$JAVA_HOME/bin/javac" -nowarn -encoding UTF-8 -d "$out/classes" -cp "$out/host.jar:$out/tests.jar" "$here"/src/*.java 2>&1 | grep -v '^Note:' || true
