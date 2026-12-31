#!/bin/bash
# Runs the UI tests inside Unity with a graphics device, on a private copy of the project, and leaves pictures.
#   unity.sh <copy of the project> [test name filter]      pictures: <copy>/Logs/ui-shots
# FAILS IF: the project does not compile, no test ran, or any test failed (each states its own condition). Exit 1 then.
export SPDVR_REPO; here="$(cd "$(dirname "$0")" && pwd)"; tools="$(cd "$here/../../../../../../../tools" && pwd)"; copy="$1"
SPDVR_REPO="$(cd "$tools/../.." && pwd)" # where the copy finds the game art
[ -n "$copy" ] || { sed -n 2,4p "$0"; exit 1; }
"$tools/unity-mirror.sh" "$copy" || exit 1
rm -rf "$copy/Logs/ui-tests.xml" "$copy/Logs/ui-shots"
# only these tests, in the copy: tests of other areas may be half written
[ -f "$copy/Assets/SPDVR/Tests/Editor/UI/UiSceneTests.cs" ] && find "$copy/Assets/SPDVR/Tests/Editor" -mindepth 1 -maxdepth 1 -type d ! -name UI -exec rm -rf {} +
rm -rf "$copy/Assets/Tests"
"$tools/lock.sh" unity "$(source "$tools/env.sh"; echo "$UNITY")" -batchmode -projectPath "$copy" -logFile "$copy/Logs/ui-tests.log" \
  -runTests -testPlatform EditMode -testFilter "${2:-SPDVR.Tests.UI}" -testResults "$copy/Logs/ui-tests.xml"
python3 -I - "$copy/Logs" <<'P'
import sys, re, xml.etree.ElementTree as E
try: r = E.parse(sys.argv[1] + "/ui-tests.xml").getroot()
except Exception as e:
    print("no results:", e)
    seen = set(l for l in open(sys.argv[1] + "/ui-tests.log", errors="replace") if re.search(r"error CS|Shader error|Aborting|Exception", l))
    print("".join(sorted(seen)[:30])); sys.exit(1)
bad = n = 0
for c in r.iter("test-case"):
    n += 1; ok = c.get("result") == "Passed"; bad += not ok
    print("pass" if ok else "FAIL", c.get("name"), c.get("duration", "")[:5])
    if not ok: print("   ", "".join(c.itertext()).strip()[:1500])
for l in open(sys.argv[1] + "/ui-tests.log", errors="replace"):
    if re.search(r"Shader error|UI frame:|Shader warning.*SPDVR/UI", l): print(l.strip())
print(n - bad, "of", n, "passed"); sys.exit(1 if bad or not n else 0)
P
