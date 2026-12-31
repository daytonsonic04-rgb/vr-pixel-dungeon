#!/usr/bin/env python3
"""Compiles the project's C# with Unity's own Roslyn, without starting Unity. Called by unity-check.sh.

The compiler arguments come from the last compilation Unity did itself (Library/Bee), so references and defines are
exact; only the list of sources is read fresh from disk."""
import concurrent.futures, glob, os, re, subprocess, sys, time

if sys.argv[1] == "--content":
    # a fingerprint of everything but the scripts that ends up in a player: decides whether a player is out of date
    # Two lines: what people edit, and the settings files that Unity itself rewrites during a build.
    import hashlib
    ours, unitys = hashlib.sha1(), hashlib.sha1()
    for base in ("Assets", "Packages", "ProjectSettings"):
        for folder, dirs, names in os.walk(os.path.join(sys.argv[2], base)):
            dirs.sort()
            f = folder[len(sys.argv[2]):].strip("/")
            if "/Plugins/Android" in f or "/Tests" in f or "/Editor" in f: continue
            generated = f == "Assets" or f.startswith(("ProjectSettings", "Assets/XR", "Assets/SPDVR/Settings"))
            for n in sorted(names):
                if n.endswith((".cs", ".meta", ".DS_Store")): continue
                h = unitys if generated else ours
                h.update((f + "/" + n).encode()); h.update(open(os.path.join(folder, n), "rb").read())
    print(ours.hexdigest()); print(unitys.hexdigest())
    sys.exit(0)

project, unity, out = sys.argv[1], sys.argv[2], sys.argv[3]
targets, only = sys.argv[4].split(","), sys.argv[5:]
os.chdir(project)
ROOT = "Assets/SPDVR/"
contents = unity + "/Unity.app/Contents"
android = unity + "/PlaybackEngines/AndroidPlayer/Variations/il2cpp/Managed/"
mac = contents + "/PlaybackEngines/MacStandaloneSupport/Variations/mono/Managed/"

def sources(assembly):
    files = []
    for folder, dirs, names in os.walk("Assets"):
        dirs[:] = [d for d in dirs if not d.endswith("~") and not d.startswith(".")]  # Unity skips these too
        f = folder.replace("\\", "/") + "/"
        if not f.startswith((ROOT, "Assets/Tests/")): continue
        kind = "SPDVR.Tests" if f.startswith((ROOT + "Tests/", "Assets/Tests/")) else "SPDVR.Editor" if f.startswith(ROOT + "Scripts/Editor/") else "SPDVR"
        if kind == assembly:
            files += [f + n for n in names if n.endswith(".cs")]
    return sorted(files)

def template(assembly):
    found = [p for p in glob.glob("Library/Bee/artifacts/*.dag/%s.rsp" % assembly) if "UNITY_EDITOR\n" in open(p).read().replace("\r", "")]
    if not found:
        print("No compiler arguments for %s yet: run quest/tools/unity-setup.sh once." % assembly)
        os._exit(2)
    return open(max(found, key=os.path.getmtime)).read().splitlines()

def reference(path):
    """References to other project assemblies: prefer ours when just compiled, else what Unity made last."""
    name = os.path.basename(path).replace(".ref.dll", ".dll")
    if path.startswith("Library/Bee/"):
        if os.path.exists(path): return path
        return "Library/ScriptAssemblies/" + name
    return path

def arguments(assembly, target, reference_folder):
    drop = {"UNITY_EDITOR", "UNITY_EDITOR_64", "UNITY_EDITOR_OSX", "UNITY_INCLUDE_TESTS"} if target != "editor" else set()
    add = []
    # the template may come from an Editor that was set to either platform
    on_mac = {"UNITY_STANDALONE", "UNITY_STANDALONE_OSX", "PLATFORM_STANDALONE", "PLATFORM_STANDALONE_OSX", "ENABLE_MONO"}
    on_android = {"UNITY_ANDROID", "PLATFORM_ANDROID", "ENABLE_IL2CPP", "UNITY_ANDROID_API"}
    if target == "android": drop, add = drop | on_mac, sorted(on_android)
    if target == "mac": drop, add = drop | on_android, sorted(on_mac)
    managed = {"android": android, "mac": mac}.get(target)
    result, own = [], {"SPDVR", "SPDVR.Editor"}
    for line in template(assembly):
        m = re.match(r'-r:"(.*)"$', line)
        if m:
            p, name = m.group(1), os.path.basename(m.group(1))
            stem = name.replace(".ref.dll", "").replace(".dll", "")
            if stem in own:
                p = reference_folder + "/" + stem + ".dll"
            elif managed and (stem.startswith("UnityEditor") or "PlaybackEngines" in p or "nunit" in p or "cecil" in p):
                continue
            elif managed and "/Managed/UnityEngine/" in p:
                if not os.path.exists(managed + name): continue
                p = managed + name
            result.append('-r:"%s"' % reference(p))
        elif line.startswith("-define:"):
            if line[8:] not in drop and line[8:] not in add: result.append(line)
        elif line.startswith(("-out:", "-refout:", "/additionalfile:", '"')):
            pass
        else:
            result.append(line)
    result += ["-define:" + d for d in add]
    folder = out + "/" + target
    os.makedirs(folder, exist_ok=True)
    result.append('-out:"%s/%s.dll"' % (folder, assembly))
    result += ['"%s"' % s for s in sources(assembly)]
    return result

def build(assembly, target):
    folder = out + "/" + target
    rsp = "%s/%s.rsp" % (folder, assembly)
    text = "\n".join(arguments(assembly, target, folder))
    open(rsp, "w").write(text)
    r = subprocess.run([contents + "/Resources/Scripting/NetCoreRuntime/dotnet", contents + "/Resources/Scripting/DotNetSdkRoslyn/csc.dll", "/noconfig", "@" + rsp],
                       stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    return r.returncode, r.stdout

def run(target):
    log = []
    for assembly in ["SPDVR"] + (["SPDVR.Editor", "SPDVR.Tests"] if target == "editor" else []):
        code, text = build(assembly, target)
        log.append((assembly, code, text))
        if code: break  # the others refer to it
    return target, log

start, failed, mine = time.time(), False, 0
seen = set()
with concurrent.futures.ThreadPoolExecutor(3) as pool:
    for target, log in pool.map(run, targets):
        for assembly, code, text in log:
            failed |= code != 0
            for line in text.splitlines():
                interesting = ": error" in line or line.startswith("error") or (": warning" in line and any(o in line for o in only))
                if not interesting or line in seen: continue
                if only and ": error" in line and not any(o in line for o in only): continue
                seen.add(line)
                mine += ": error" in line or line.startswith("error")
                print(line if len(targets) == 1 else line + "   [" + target + "]")
if only and failed and not mine:
    print("There are compile errors, but none in: " + " ".join(only))
print("%s in %.0f s (%s)" % ("FAILED" if failed else "OK", time.time() - start, ", ".join(targets)))
sys.exit(1 if (mine or failed and not only) else 0)
