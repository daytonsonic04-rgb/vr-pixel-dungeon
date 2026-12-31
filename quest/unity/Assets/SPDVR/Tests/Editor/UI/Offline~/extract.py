# Copies the engine-free classes out of files that also hold drawing code. Usage: extract.py <Scripts> <out.cs>
import re, sys
wanted = {"UI/Keyboard.cs": ["enum KeyAction", "struct KeyDef", "class KeyboardModel"], "UI/Shades.cs": ["class TransitionLogic"],
          "UI/WristFeedback.cs": ["class PlayerDiff"], "UI/WidgetPanel.cs": ["class UiColors"],
          "Net/BridgeClient.cs": ["enum PointerPhase", "enum TextKind", "enum LifecycleOp", "interface IGameInput"]}
out = "using System; using System.Collections.Generic; using System.Text; using SPDVR.Net; using UnityEngine;\n"
out += "namespace SPDVR.Net { public sealed class GameTexture { } } // only named by GameState, not used here\n"
for file, names in wanted.items():
    text = open(sys.argv[1] + "/" + file, encoding="utf-8").read()
    space = "SPDVR.Net" if file.startswith("Net/") else "SPDVR.UI"
    out += "namespace " + space + " {\n"
    for name in names:
        m = re.search(r"^public [a-z ]*" + re.escape(name) + r"\b", text, re.M)
        if not m: sys.exit("not found: " + name + " in " + file)
        i = text.index("{", m.start()); depth = 0
        # braces inside strings and characters do not count
        for t in re.finditer(r'"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])+\'|//[^\n]*|[{}]', text[i:]):
            if t.group() == "{": depth += 1
            elif t.group() == "}":
                depth -= 1
                if depth == 0: out += text[m.start():i + t.end()] + "\n"; break
    out += "}\n"
c = re.search(r"public const float HudYawDeadZone = [^;]+;", open(sys.argv[1] + "/UI/UiSystem.cs", encoding="utf-8").read()).group()
out += "namespace SPDVR.UI { static class UiSystem { " + c + " } }\n"
open(sys.argv[2], "w", encoding="utf-8").write(out)
