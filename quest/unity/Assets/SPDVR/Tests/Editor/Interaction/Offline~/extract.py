# Copies the engine-free declarations out of files that also hold other code. Usage: extract.py <Scripts> <out.cs>
import re, sys
wanted = {"Net/BridgeClient.cs": ["enum PointerPhase", "enum TextKind", "enum LifecycleOp", "interface IGameInput"]}
out = "using System; using System.Collections.Generic; using SPDVR.Net; using UnityEngine;\n"
out += "namespace SPDVR.Net { public sealed class GameTexture { } } // only named by GameState, not used here\n"
for file, names in wanted.items():
    text = open(sys.argv[1] + "/" + file, encoding="utf-8").read()
    out += "namespace SPDVR.Net {\n"
    for name in names:
        m = re.search(r"^public [a-z ]*" + re.escape(name) + r"\b", text, re.M)
        if not m: sys.exit("not found: " + name + " in " + file)
        i = text.index("{", m.start()); depth = 0
        for k in range(i, len(text)):
            depth += {"{": 1, "}": -1}.get(text[k], 0)
            if depth == 0: out += text[m.start():k + 1] + "\n"; break
    out += "}\n"
open(sys.argv[2], "w", encoding="utf-8").write(out)
