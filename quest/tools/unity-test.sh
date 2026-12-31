#!/bin/bash
# FAILS IF: a test fails, none ran, or Unity wrote no results.
# Edit mode tests.   unity-test.sh [name filter]     e.g. unity-test.sh SPDVR.Tests.Net   (regular expression)
source "$(dirname "$0")/unity-common.sh"
wait_compiles editor || exit 1
results="$project/Logs/tests.xml"; rm -f "$results"
run_unity tests -runTests -testPlatform EditMode -testResults "$results" ${1:+-testFilter "$1"}
code=$?
[ -f "$results" ] || { echo "No results; see $project/Logs/tests.log" >&2; exit 1; }
python3 -I - "$results" <<'P'
import sys, xml.etree.ElementTree as E
r = E.parse(sys.argv[1]).getroot()
for c in r.iter("test-case"):
    if c.get("result") not in ("Passed", "Skipped"):
        m = c.find("failure/message"); s = c.find("failure/stack-trace")
        print("FAILED", c.get("fullname"), "\n   ", (m.text or "").strip()[:1500] if m is not None else "", "\n   ", (s.text or "").strip()[:600] if s is not None else "")
print("%s: %s passed, %s failed, %s skipped, %s s" % (r.get("result"), r.get("passed"), r.get("failed"), r.get("skipped"), r.get("duration")))
sys.exit(0 if int(r.get("failed")) == 0 and int(r.get("passed")) > 0 else 1)
P
