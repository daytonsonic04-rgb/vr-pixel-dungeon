#!/bin/bash
# Runs PickingTests, GestureTests, ViewRigTests and ControlTests without Unity, with the compiler and runtime that come
# with it. Seconds, no lock. An argument runs only tests whose name contains it.
# FAILS IF: anything does not compile, no test ran, or a test fails (each test states its own condition). Exit code 1 then.
here="$(cd "$(dirname "$0")" && pwd)"; tests="$(dirname "$here")"; assets="$(cd "$here/../../../.." && pwd)"
export SPDVR_REPO="$(cd "$assets/../../../.." && pwd)"
source "$SPDVR_REPO/quest/tools/env.sh"
sc="$UNITY_HOME/Unity.app/Contents/Resources/Scripting"; out="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-controls.XXXXXX")"; trap 'rm -rf "$out"' EXIT
nunit="$(ls "$assets"/../../Library/PackageCache/com.unity.ext.nunit*/net40/unity-custom/nunit.framework.dll | head -1)"
fw="$(ls -d "$sc"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/ | head -1)"
s="$assets/Scripts"
{
  echo "-target:exe -langversion:9 -unsafe -nologo -nostdlib -nowarn:0169,0649,0414,1701,1702"; echo "-out:\"$out/run.dll\""
  for d in "$fw"System*.dll "$fw"mscorlib.dll "$fw"netstandard.dll "$sc"/Managed/UnityEngine/UnityEngine.{CoreModule,}.dll "$sc"/Managed/UnityEngine/UnityEngine.dll "$nunit"; do [ -f "$d" ] && echo "-r:\"$d\""; done
  for f in "$s"/Rig/Interaction/*.cs; do case "$f" in */InteractionSystem.cs|*/InteractionVisuals.cs) ;; *) echo "\"$f\"";; esac; done
  for f in App/Interfaces Net/State Net/Signal Net/Terrain UI/ControlsText; do [ -f "$s/$f.cs" ] && echo "\"$s/$f.cs\""; done
  for f in TestKit PickingTests GestureTests ViewRigTests ControlTests; do echo "\"$tests/$f.cs\""; done
  echo "\"$out/parts.cs\""; echo "\"$here/Runner.cs.txt\""
} > "$out/args.rsp"
python3 -I "$here/extract.py" "$s" "$out/parts.cs" || exit 1
"$sc/NetCoreRuntime/dotnet" "$sc/DotNetSdkRoslyn/csc.dll" -noconfig "@$out/args.rsp" || exit 1
echo '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$out/run.runtimeconfig.json"
cp "$nunit" "$sc"/Managed/UnityEngine/UnityEngine.CoreModule.dll "$sc"/Managed/UnityEngine/UnityEngine.dll "$out/"
"$sc/NetCoreRuntime/dotnet" "$out/run.dll" "$@"
