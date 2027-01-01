# Sourced by the unity-*.sh tools.
tools="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
repo="$(cd "$tools/../.." && pwd)"
# another copy of the project, for example a private snapshot (see unity-mirror.sh)
project="${SPDVR_PROJECT:-$repo/quest/unity}"
export SPDVR_REPO="$repo"
source "$tools/env.sh"
mkdir -p "$project/Logs"

# run_unity <log name> <unity arguments...>   Queues for the Unity lock; on failure prints what matters of the log.
run_unity() {
  local log="$project/Logs/$1.log"; shift
  "$tools/lock.sh" "${SPDVR_UNITY_LOCK:-unity${SPDVR_PROJECT:+-$(basename "$SPDVR_PROJECT")}}" "$UNITY" -batchmode -projectPath "$project" -logFile "$log" "$@"
  local code=$?
  if [ $code -ne 0 ]; then
    echo "Unity failed with code $code; full log: $log" >&2
    grep -nE "error CS[0-9]+|^Error|Exception|: error|error:|FAILURE|What went wrong|SPDVR:|XR validation ERROR|Shader error" "$log" | sort -u -t: -k2 | sort -n | head -60 >&2
  fi
  return $code
}

# run_build <log name> <unity arguments...>   Under memory pressure Unity can lose its shader compiler process, which leaves
# shaders out of the player. Nothing is wrong with the project then, so try once more; any other error is final.
run_build() {
  run_unity "$@" && return 0
  grep -q "^SPDVR: LOST SHADER COMPILER" "$project/Logs/$1.log" || return 1
  echo "Unity lost its shader compiler process; building once more" >&2
  run_unity "$@"
}

# wait_compiles <variant>   Several people edit this project at once, so a half-finished file is normal: wait up to
# SPDVR_WAIT seconds (default 300) until everything compiles, rather than start Unity in vain.
wait_compiles() {
  local end=$((SECONDS + ${SPDVR_WAIT:-300})) said=""
  [ -d "$project/Library/ScriptAssemblies" ] || return 0   # a fresh checkout: let Unity resolve the packages first
  while true; do
    local result code; result="$("$tools/unity-check.sh" -t "$1" 2>&1)"; code=$?
    [ $code -eq 0 ] || [ $code -eq 2 ] && return 0   # 2: Unity has not compiled here yet, so it has to try
    if [ $SECONDS -ge $end ]; then echo "$result" >&2; echo "Still not compiling; giving up." >&2; return 1; fi
    if [ "$result" != "$said" ]; then echo "$result" | head -5 >&2; echo "Waiting for the project to compile..." >&2; said="$result"; fi
    sleep 5
  done
}
