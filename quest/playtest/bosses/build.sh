#!/bin/bash
# Compiles the oracle against a private copy of the host's jar. No Gradle. usage: build.sh [folder]
set -e
here="$(cd "$(dirname "$0")" && pwd)"; work="${1:-${BOSS_WORK:-/tmp/spdvr/bosses}}"
mkdir -p "$work/classes"
[ -f "$work/host.jar" ] || cp -c "$here/../../desktop-host/build/libs/spdvr-host.jar" "$work/host.jar"
/Library/Java/JavaVirtualMachines/jdk-21.jdk/Contents/Home/bin/javac -nowarn -cp "$work/host.jar" -d "$work/classes" "$here/oracle/Oracle.java"
