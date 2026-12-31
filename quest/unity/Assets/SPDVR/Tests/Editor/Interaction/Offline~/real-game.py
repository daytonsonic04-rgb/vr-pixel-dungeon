#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
# Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
"""Checks against the real game what the controls assume about it (InteractionController, InteractionWorld.InertCell).
Starts a desktop host of its own with a temporary data folder. usage: real-game.py [seed]

FAILS IF:
 1 a click on the "stop cell" moves a ready hero or opens a window
 2 that click does not stop a walk within two more cells, or a rest within 1.5 s, or opens a window
 3 the same click at any moment around the end of a step opens a window or leads the hero anywhere else
   (within 0.1 s of the request the step itself may still be called off; the controls wait 0.2 s)
 4 "examine" once does not start choosing a cell, or "back" then does not end it, or opens the menu
 5 "examine" twice in one burst leaves the choice open, or no search happens (the hero never
   shows its gesture)
 6 a step in a free direction does not move the hero to exactly that cell
"""
import collections, os, random, shutil, socket, struct, subprocess, sys, tempfile, time

here = os.path.dirname(os.path.abspath(__file__))
repo = here
while not os.path.exists(os.path.join(repo, "quest/tools/run-host.sh")): repo = os.path.dirname(repo)
seed = sys.argv[1] if len(sys.argv) > 1 else "12345"

class Reader:
    def __init__(s, b): s.b, s.p = b, 0
    def __call__(s, f):
        v = struct.unpack_from("<" + f, s.b, s.p); s.p += struct.calcsize("<" + f)
        return v[0] if len(v) == 1 else v
    def str(s): n = s("H"); v = s.b[s.p:s.p + n].decode(); s.p += n; return v

class Game:
    def __init__(g, port, token):
        g.s = socket.create_connection(("127.0.0.1", port)); g.buf = b""
        g.scene, g.ingame, g.level, g.cells, g.ready, g.resting, g.cell, g.window, g.targeting, g.tick = "", False, None, {}, False, False, -1, False, False, 0
        g.anim, g.chars, g.heaps = 0, [], set()
        g.send(1, struct.pack("<HH", 1, len(token)) + token.encode())
        g.send(9, struct.pack("<HHf", 1280, 800, 1.5))
    def send(g, t, body=b""): g.s.sendall(struct.pack("<IB", len(body) + 1, t) + body)
    def text(g, s): return struct.pack("<H", len(s)) + s.encode()
    def debug(g, s): g.send(100, g.text(s))
    def click(g, c): g.send(2, struct.pack("<iB", c, 0))
    def tap(g, a): g.send(5, g.text(a) + b"\1"); g.send(5, g.text(a) + b"\0")
    def step(g, dx, dy): g.send(6, struct.pack("<bb", dx, dy))
    def pump(g):
        """one tick"""
        while True:
            while len(g.buf) < 4 or len(g.buf) < 4 + struct.unpack_from("<I", g.buf)[0]:
                d = g.s.recv(1 << 20)
                if not d: raise SystemExit("FAILED: the host closed the connection")
                g.buf += d
            n = struct.unpack_from("<I", g.buf)[0]
            t, r = g.buf[4], Reader(g.buf[5:4 + n]); g.buf = g.buf[4 + n:]
            if t == 2: g.scene = r.str(); g.ingame = bool(r("B"))
            elif t == 5: r("iiiB"); r.str(); g.level = r("HH"); g.cells = {}
            elif t == 6:
                for _ in range(r("I")):
                    c, terrain, vis = r("iBB"); r("BhhhI"); g.cells[c] = (terrain, vis)
            elif t == 9:
                g.chars = []
                for _ in range(r("H")):
                    r("ii")
                    if r("B"): r.str()
                    k, c = r("Bi"); r("ihhhhffff"); anim = r("BBIIiiiI")[1]; g.chars.append((k, c))
                    if k == 0: g.anim = anim
            elif t == 10:
                g.heaps = set()
                for _ in range(r("H")): g.heaps.add(r("i")); r("BiB"); r.str()
            elif t == 13: v = r("11i"); g.cell = v[10]; g.ready, g.resting = (bool(x) for x in r("BB"))
            elif t == 14:
                g.window = False
                for _ in range(r("B")):
                    k = r("B"); r("ihhhh"); r.str(); g.window |= k == 7
            elif t == 20: g.targeting = bool(r("B"))
            elif t == 22:
                g.tick = r("I"); g.send(11, struct.pack("<I", g.tick & 0xffffffff)); return
    def until(g, what, seconds, name):
        end = time.time() + seconds
        while not what():
            g.pump()
            if time.time() > end: raise SystemExit("FAILED: " + name + " (scene %s, cell %s, ready %s, window %s, targeting %s)" % (g.scene, g.cell, g.ready, g.window, g.targeting))
    def run(g, seconds, each=lambda: None):
        end = time.time() + seconds
        while time.time() < end: g.pump(); each()
    # the level
    def known(g, c): return g.cells.get(c, (4, 0))[1] & 3
    def passable(g, c): return g.known(c) and g.cells[c][1] & 64
    def near(g, c):
        w, h = g.level
        return [c + dx + dy * w for dy in (-1, 0, 1) for dx in (-1, 0, 1) if (dx or dy) and 0 <= c % w + dx < w and 0 <= c // w + dy < h]
    def inert(g):
        """as InteractionWorld.InertCell, but what counts as a wall is narrower here: plain walls only"""
        for c in range(g.level[0] * g.level[1]):
            if all(not g.known(n) or g.cells[n][0] in (4, 12) for n in [c] + g.near(c)) and g.cell not in g.near(c) + [c]: return c
        raise SystemExit("FAILED: no stop cell in this level")
    def reach(g):
        """the cells one can walk to, by distance"""
        seen, queue, order = {g.cell: 0}, collections.deque([g.cell]), []
        while queue:
            c = queue.popleft(); order.append(c)
            for n in g.near(c):
                if n not in seen and g.passable(n) and all(n != k for _, k in g.chars): seen[n] = seen[c] + 1; queue.append(n)
        return seen

def check(ok, name):
    if not ok: raise SystemExit("FAILED: " + name)

def main(port, token):
    for _ in range(600):
        try: g = Game(port, token); break
        except OSError: time.sleep(0.2)
    g.until(lambda: g.scene, 30, "a first scene")
    g.run(1)
    g.debug("newgame WARRIOR " + seed)
    for _ in range(60): # the story before the first floor waits for any key
        if g.ingame and g.level and g.cell >= 0 and g.ready: break
        if g.scene == "InterlevelScene": g.tap("wait")
        g.run(1)
    check(g.ingame, "the dungeon does not appear (scene %s)" % g.scene)
    g.run(2)
    for _ in range(5):
        if g.window: g.tap("back"); g.run(0.5)
    check(not g.window, "the first window does not close")
    for d in ("god on", "reveal", "kill all"): g.debug(d); g.run(0.3)
    g.until(lambda: g.ready and not g.window, 5, "ready after preparing")

    stop, at = g.inert(), g.cell
    seen = []
    g.click(stop); g.run(1, lambda: seen.append((g.cell, g.window)))
    check(set(seen) == {(at, False)}, "1: a ready hero reacted to the stop cell")
    print("1 ok: cell %d of a %dx%d level does nothing" % (stop, *g.level))

    plain = lambda c: g.cells[c][0] in (1, 14, 20) and c not in g.heaps
    far = g.reach(); target = max(filter(plain, far), key=far.get)
    check(far[target] > 8, "nowhere to walk to: %d" % far[target])
    g.click(target); g.until(lambda: g.cell not in (at,) + tuple(c for c in far if far[c] < 3), 5, "2: the walk does not begin")
    before = far[g.cell]; g.click(g.inert())
    g.until(lambda: g.ready, 1.5, "2: the walk does not stop"); g.run(0.7)
    check(far[g.cell] <= before + 2 and g.cell != target, "2: walked on from %d to %d" % (before, far[g.cell])); check(not g.window, "2: a window opened")
    g.tap("rest"); g.until(lambda: g.resting, 3, "2: no rest"); g.run(0.3)
    g.click(g.inert()); g.until(lambda: g.ready and not g.resting, 1.5, "2: the rest does not end"); check(not g.window, "2: a window opened")
    print("2 ok: walk stopped after %d of %d cells, rest stopped" % (far[g.cell], far[target]))

    r = random.Random(1); n = 0
    for i in range(40):
        near = [c for c in g.near(g.cell) if g.reach().get(c) == 1 and plain(c)]
        c, was, w = r.choice(near), g.cell, g.level[0]
        g.step(c % w - g.cell % w, c // w - g.cell // w)
        g.run(i * 0.008); g.click(g.inert())
        g.run(0.6)
        check(not g.window, "3: a window opened, delay %d ms" % (i * 8)); check(g.cell == c or i * 8 < 100 and g.cell == was, "3/6: at %d instead of %d, delay %d ms" % (g.cell, c, i * 8)); check(g.ready, "3: not ready")
        n += 1
    print("3, 6 ok: %d steps, each to its cell, with a stop 0 to %d ms later" % (n, 39 * 8))

    g.tap("examine"); g.until(lambda: g.targeting, 1, "4: examine does not ask for a cell")
    g.tap("back"); g.until(lambda: not g.targeting, 1, "4: back does not end it"); g.run(0.5); check(not g.window, "4: the menu opened")
    busy = []
    g.tap("examine"); g.tap("examine"); g.run(1.5, lambda: busy.append(g.anim == 3))
    check(not g.targeting, "5: still asking for a cell"); check(any(busy), "5: no search"); check(g.ready and not g.window, "5: not ready afterwards")
    print("4, 5 ok: examine, back, search")

if __name__ == "__main__":
    data = tempfile.mkdtemp(prefix="spdvr-controls-")
    s = socket.socket(); s.bind(("127.0.0.1", 0)); port = s.getsockname()[1]; s.close()
    log = open(os.path.join(data, "host.log"), "w")
    # a copy of the jar: somebody may build it anew while this runs
    env = dict(os.environ, BUILD_ONLY="1")
    subprocess.run([repo + "/quest/tools/run-host.sh"], env=env, check=True)
    jar = shutil.copy(repo + "/quest/desktop-host/build/libs/spdvr-host.jar", data)
    java = os.environ.get("JAVA_HOME", "/Library/Java/JavaVirtualMachines/jdk-21.jdk/Contents/Home") + "/bin/java"
    host = subprocess.Popen([java] + ["-XstartOnFirstThread"] * (sys.platform == "darwin") + ["-Xmx1g", "-Djava.awt.headless=true", "-Dspdvr.data=" + data + "/data",
        "-Dspdvr.port=%d" % port, "-Dspdvr.token=t", "-Dspdvr.debug=true", "-jar", jar], stdout=log, stderr=log)
    try: main(port, "t"); print("PASSED")
    except (SystemExit, OSError) as e:
        print(e); print(open(log.name).read()[-1500:]); sys.exit(1)
    finally:
        host.terminate(); host.wait(); log.close(); shutil.rmtree(data, ignore_errors=True)
