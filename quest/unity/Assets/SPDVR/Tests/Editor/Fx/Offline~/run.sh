#!/bin/bash
# Runs FxLogicTests and AudioLogicTests without Unity, with the compiler and runtime that come with it. Seconds, no lock.
# FAILS IF: anything does not compile, or a test fails (each test states its own condition). Exit code 1 then.
here="$(cd "$(dirname "$0")" && pwd)"; tests="$(cd "$here/../.." && pwd)"; assets="$(cd "$here/../../../.." && pwd)"
export SPDVR_REPO="$(cd "$assets/../../../.." && pwd)"
source "$SPDVR_REPO/quest/tools/env.sh"
sc="$UNITY_HOME/Unity.app/Contents/Resources/Scripting"; out="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-fx.XXXXXX")"; trap 'rm -rf "$out"' EXIT
nunit="$(ls "$assets"/../../Library/PackageCache/com.unity.ext.nunit*/net40/unity-custom/nunit.framework.dll | head -1)"
fw="$(ls -d "$sc"/NetCoreRuntime/shared/Microsoft.NETCore.App/*/ | head -1)"
s="$assets/Scripts"
{
  echo "-target:exe -langversion:9 -unsafe -nologo -nostdlib -nowarn:0169,0649,0414,1701,1702"; echo "-out:\"$out/run.dll\""
  for d in "$fw"System*.dll "$fw"mscorlib.dll "$fw"netstandard.dll "$sc"/Managed/UnityEngine/*.dll "$nunit"; do echo "-r:\"$d\""; done
  for f in Net/State Net/Signal Net/Terrain Net/GameTextures Net/UiSurface Net/PngImage Net/AssetSource Fx/FxCatalog Fx/FxMath Fx/FxTrack Fx/FxPlacer Fx/FxScreen Fx/FxLights Fx/FxMood \
    Fx/FxBatcher Fx/FxMeshes Fx/FxHints Fx/FxGuides Audio/SoundList Audio/AudioModels; do echo "\"$s/$f.cs\""; done
  # the ambience logic sits in the file of the audio system
  { echo "using System.Collections.Generic; using SPDVR.Fx; using SPDVR.Net; using UnityEngine; namespace SPDVR.Audio {"; sed -n '/^public sealed class Ambience/,$p' "$s/Audio/AudioSystem.cs"; } > "$out/Ambience.cs"
  echo "namespace SPDVR.Net { class ProtocolException : System.Exception { public ProtocolException(string s) : base(s) { } } }" > "$out/Exception.cs"
  echo "\"$out/Ambience.cs\""; echo "\"$out/Exception.cs\""
  echo "\"$tests/Fx/FxLogicTests.cs\""; echo "\"$tests/Audio/AudioLogicTests.cs\""; echo "\"$here/Runner.cs\""
} > "$out/args.rsp"
"$sc/NetCoreRuntime/dotnet" "$sc/DotNetSdkRoslyn/csc.dll" -noconfig "@$out/args.rsp" || exit 1
echo '{"runtimeOptions":{"framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' > "$out/run.runtimeconfig.json"
cp "$nunit" "$sc"/Managed/UnityEngine/*.dll "$out/"
"$sc/NetCoreRuntime/dotnet" "$out/run.dll"
