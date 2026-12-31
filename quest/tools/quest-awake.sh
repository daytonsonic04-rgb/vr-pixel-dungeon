#!/bin/bash
# quest-awake.sh on|off|status   Temporarily makes the headset act as if it were worn (the user allowed this for testing).
# FAILS IF the headset is missing or does not report the state that was asked for. ALWAYS turn it off when testing ends.
source "$(dirname "$0")/env.sh"
state() { "$ADB" shell dumpsys vrpowermanager | tr -d '\r' | grep -E "Virtual proximity state|^State:|isAutosleepDisabled"; }
[ "$("$ADB" get-state 2>/dev/null)" = device ] || { echo "no headset"; exit 2; }
case "$1" in
  on)  "$ADB" shell am broadcast -a com.oculus.vrpowermanager.prox_close >/dev/null; sleep 3; state; ! state | grep -q "proximity state: DISABLED" ;;
  off) "$ADB" shell am broadcast -a com.oculus.vrpowermanager.automation_disable >/dev/null; sleep 3; state; state | grep -q "proximity state: DISABLED" ;;
  *)   state ;;
esac
