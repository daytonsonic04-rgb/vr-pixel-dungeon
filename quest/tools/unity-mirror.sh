#!/bin/bash
# Makes or refreshes a private copy of the Unity project, so that work in progress by others cannot stop you, and
# prints how to use it. On APFS the copy shares its blocks, so it costs little space.
#   unity-mirror.sh <folder>       then: SPDVR_PROJECT=<folder> quest/tools/unity-shot.sh ...
source "$(dirname "$0")/unity-common.sh"
real="$repo/quest/unity"; copy="$1"
[ -n "$copy" ] || { sed -n 2,4p "$0"; exit 1; }
if [ ! -d "$copy/Library" ]; then
  mkdir -p "$(dirname "$copy")"
  "$tools/lock.sh" unity cp -Rc "$real" "$copy" || exit 1   # under the lock: a Library in use would be torn
  rm -f "$copy/Temp/UnityLockfile"
else
  rsync -a --delete --exclude /Library --exclude /Temp --exclude /Logs --exclude /Builds --exclude /UserSettings "$real/" "$copy/"
fi
echo "export SPDVR_PROJECT=\"$copy\""
