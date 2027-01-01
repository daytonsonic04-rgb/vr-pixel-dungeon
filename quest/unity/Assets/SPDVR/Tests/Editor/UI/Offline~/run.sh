#!/bin/bash
# Runs UiLogicTests and DirectionTests without Unity, with the compiler and runtime that come with it. Seconds, no lock.
# FAILS IF: anything does not compile, or a test fails (each test states its own condition). Exit code 1 then.
here="$(cd "$(dirname "$0")" && pwd)"; tests="$(dirname "$here")"; assets="$(cd "$here/../../../.." && pwd)"
source "$assets/../../../tools/env.sh"
sc="$UNITY_HOME/Unity.app/Contents/Resources/Scripting"; out="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-ui.XXXXXX")"; trap 'rm -rf "$out"' EXIT
nunit="$(ls "$assets"/../../Library/PackageCache/com.unity.ext.nunit*/net40/unity-custom/nunit.framework.dll | head -1)"
fx="$(ls -d "$sc"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/ | head -1)"
s="$assets/Scripts"
{
  echo "-target:exe -langversion:9 -unsafe -nologo -nostdlib -nowarn:0169,0649,0414,1701,1702"; echo "-out:\"$out/run.dll\""
  for d in "$fx"System*.dll "$fx"mscorlib.dll "$fx"netstandard.dll "$sc"/Managed/UnityEngine/UnityEngine.{CoreModule,}.dll "$sc"/Managed/UnityEngine/UnityEngine.dll "$nunit"; do [ -f "$d" ] && echo "-r:\"$d\""; done
  for f in PanelGeometry LazyFollow PanelLayout PointerRouter WallProbe Directions; do echo "\"$s/UI/$f.cs\""; done
  echo "\"$s/Net/State.cs\""; echo "\"$s/Net/Signal.cs\""; echo "\"$s/Net/Terrain.cs\""
  echo "\"$tests/UiLogicTests.cs\""; echo "\"$tests/DirectionTests.cs\""; echo "\"$here/Runner.cs.txt\""
} > "$out/args.rsp"
# the parts of other files that are plain logic
python3 -I "$here/extract.py" "$s" "$out/parts.cs" && echo "\"$out/parts.cs\"" >> "$out/args.rsp"
"$sc/NetCoreRuntime/dotnet" "$sc/DotNetSdkRoslyn/csc.dll" -noconfig "@$out/args.rsp" || exit 1
echo '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$out/run.runtimeconfig.json"
cp "$nunit" "$sc"/Managed/UnityEngine/UnityEngine.CoreModule.dll "$sc"/Managed/UnityEngine/UnityEngine.dll "$out/"
"$sc/NetCoreRuntime/dotnet" "$out/run.dll"
