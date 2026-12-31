# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors.
# Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
"""A small client of the bridge, and hosts to use it with. Python 3 standard library only.
MENUS_WORK is the folder for the copy of the jar, data and pictures; classes in MENUS_PATCH come before those of the jar.

Host() starts a private copy of the jar with a data folder of its own. It behaves as the Unity client does: Hello, then
at once UiSize 1280x800 at density 1.5, hover before a press, release at the place of the press."""
import atexit, ctypes, json, os, re, shutil, signal, socket, struct, subprocess, tempfile, threading, time, zlib

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '../../..'))
JAVA = '/Library/Java/JavaVirtualMachines/jdk-21.jdk/Contents/Home/bin/'
WORK = os.environ.get('MENUS_WORK') or os.path.join(tempfile.gettempdir(), 'spdvr-menus')
TOKEN = 'menus'
KINDS = ['full', 'status', 'toolbar', 'log', 'menu', 'bossbar', 'tag', 'window', 'inventory', 'toast', 'banner', 'other']


class Fail(Exception):
    pass


def check(ok, what):
    if not ok:
        raise Fail(what)


def build():
    """copies the jar once and compiles the probe against the copy"""
    os.makedirs(WORK, exist_ok=True)
    jar = os.path.join(WORK, 'host.jar')
    if not os.path.exists(jar):
        subprocess.check_call(['cp', '-c', os.path.join(ROOT, 'quest/desktop-host/build/libs/spdvr-host.jar'), jar])
    out = os.path.join(WORK, 'probe')
    src = os.path.join(HERE, 'Probe.java')
    if not os.path.exists(out + '/Probe.class') or os.path.getmtime(src) > os.path.getmtime(out + '/Probe.class'):
        os.makedirs(out, exist_ok=True)
        subprocess.check_call([JAVA + 'javac', '-nowarn', '-cp', jar, '-d', out, src])
    lib = os.path.join(WORK, 'blit.dylib')
    if not os.path.exists(lib): subprocess.check_call(['clang', '-O2', '-shared', '-o', lib, os.path.join(HERE, 'blit.c')])
    global BLIT
    BLIT = ctypes.CDLL(lib).blit
    return jar, out


class R:
    def __init__(self, b): self.b, self.p = b, 0
    def f(self, fmt):
        v = struct.unpack_from('<' + fmt, self.b, self.p); self.p += struct.calcsize('<' + fmt)
        return v if len(v) > 1 else v[0]
    def s(self):
        n = self.f('H'); v = self.b[self.p:self.p + n]; self.p += n
        check(len(v) == n, 'a string is cut off')
        return v.decode('utf-8')


class Client:
    """reads on a thread of its own; what it knows changes only between ticks"""

    def __init__(self, port, token=TOKEN, density=1.5, size=(1280, 800)):
        self.sock = socket.create_connection(('127.0.0.1', port), 5)
        self.sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
        self.sock.settimeout(None)
        self.cond = threading.Condition()
        self.ticks = 0; self.last = time.time(); self.closed = None
        self.scene = ''; self.inGame = False; self.scenes = []
        self.regions = []; self.text = None; self.events = []; self.log = []; self.debug = []
        self.player = None; self.level = None; self.targeting = None; self.chars = []; self.heaps = []; self.cells = {}; self.hello = None
        self.frames = []; self.seen = 0; self.picture = None; self.w = self.h = 0
        self.pending = []
        self.alive = True
        self.send(1, struct.pack('<H', 1) + self._s(token))
        if density: self.send(9, struct.pack('<HHf', size[0], size[1], density))
        self.thread = threading.Thread(target=self._loop, daemon=True); self.thread.start()

    @staticmethod
    def _s(t):
        b = t.encode('utf-8'); return struct.pack('<H', len(b)) + b

    def send(self, typ, data=b''):
        self.sock.sendall(struct.pack('<IB', len(data) + 1, typ) + data)

    def _read(self, n):
        b = bytearray()
        while len(b) < n:
            c = self.sock.recv(min(1 << 20, n - len(b)))
            if not c: raise EOFError('the host closed the connection')
            b += c
        return bytes(b)

    def _loop(self):
        try:
            while True:
                n, t = struct.unpack('<IB', self._read(5))
                d = self._read(n - 1)
                self.pending.append((t, d))
                if t == 22:
                    with self.cond:
                        for t, d in self.pending: self._apply(t, d)
                        self.pending = []
                        self.ticks += 1; self.last = time.time()
                        self.cond.notify_all()
        except Exception as e:
            with self.cond:
                self.alive = False; self.closed = repr(e); self.cond.notify_all()

    def _apply(self, t, d):
        r = R(d)
        if t == 1: self.hello = (r.f('H'), r.s(), bool(r.f('B')))
        elif t == 2:
            self.scene = r.s(); self.inGame, self.worldVisible = bool(r.f('B')), bool(r.f('B')); self.scenes.append(self.scene)
        elif t == 5:
            serial, depth, branch, region, cls = r.f('i'), r.f('i'), r.f('i'), r.f('B'), r.s()
            w, h = r.f('HH'); r.s(); r.s(); r.f('B'); r.f('i'); en, ex = r.f('ii')
            self.level = dict(serial=serial, depth=depth, branch=branch, cls=cls, w=w, h=h, entrance=en, exit=ex); self.cells = {}
        elif t == 6:
            for _ in range(r.f('I')):
                c = r.f('iBBBhhhI'); self.cells[c[0]] = c[1:]
        elif t == 9: self.chars = d
        elif t == 10:
            self.heaps = [(r.f('i'), r.f('B'), r.f('i'), r.f('B'), r.s()) for _ in range(r.f('H'))]
        elif t == 13:
            v = r.f('iiiiiiiiiii'); p = dict(zip('hp ht shield lvl exp maxExp str gold energy depth cell'.split(), v))
            p['ready'], p['resting'] = bool(r.f('B')), bool(r.f('B')); p['cls'] = r.f('B'); self.player = p
        elif t == 14:
            self.regions = []
            for _ in range(r.f('B')):
                k, i, x, y, w, h = r.f('Bihhhh'); self.regions.append(dict(kind=KINDS[k], id=i, r=(x, y, w, h), cls=r.s()))
        elif t == 15:
            f = r.f('HHHHHHBI'); self.seen += 1
            if (f[2], f[3], f[4], f[5]) == (0, 0, f[0], f[1]): self.frames = []; self.picture = None
            self.frames.append((f, d[r.p:]))
            if len(self.frames) > 60: self._paint()
        elif t == 18: self.event(r.s(), *r.f('ii'), r.s())
        elif t == 19: self.text = dict(active=bool(r.f('B')), multi=bool(r.f('B')), text=r.s(), max=r.f('H'))
        elif t == 20: self.targeting = (bool(r.f('B')), r.s(), r.f('i'))
        elif t == 21: self.log.append(r.s())

    def event(self, name, a, b, s):
        if name == 'debug': self.debug.append((a, s))
        else: self.events.append((name, a, b, s))

    # *** waiting ***
    def until(self, what, f, seconds=20):
        end = time.time() + seconds
        with self.cond:
            while True:
                v = f()
                if v: return v
                left = end - time.time()
                if not self.alive: raise Fail('connection lost (%s) while waiting for %s' % (self.closed, what))
                if left <= 0: raise Fail('timeout, %gs: %s; %s' % (seconds, what, self.where()))
                self.cond.wait(min(left, 0.5))

    def where(self):
        return 'scene %s, regions %s, player %s, %.1fs since the last tick' % (self.scene, [(r['kind'], r['cls'], r['r']) for r in self.regions if r['kind'] in ('window', 'other', 'full', 'toast')], self.player, time.time() - self.last)

    def tick(self, n=4, seconds=20):
        t = self.ticks + n; self.until('%d ticks' % n, lambda: self.ticks >= t, seconds)

    # *** input ***
    def pointer(self, phase, x, y, button=0, pointer=0): self.send(3, struct.pack('<BBBff', phase, pointer, button, x, y))
    def click(self, x, y, button=0, hold=0):
        self.pointer(3, x, y); self.pointer(0, x, y, button); self.tick(3)
        if hold: time.sleep(hold)
        self.pointer(1, x, y, button); self.tick(3)
    def drag(self, x0, y0, x1, y1):
        self.pointer(3, x0, y0); self.pointer(0, x0, y0); self.tick(3)
        for i in range(1, 6): self.pointer(2, x0 + (x1 - x0) * i / 5, y0 + (y1 - y0) * i / 5); self.tick(1)
        self.pointer(1, x1, y1); self.tick(3)
    def scroll(self, x, y, amount): self.send(4, struct.pack('<fff', x, y, amount)); self.tick(3)
    def action(self, name, down): self.send(5, self._s(name) + bytes([1 if down else 0]))
    def tap(self, name): self.action(name, True); self.action(name, False); self.tick(4)
    def pickup(self): self.send(12); self.tick(4)
    def cell(self, c, b=0): self.send(2, struct.pack('<iB', c, b))
    def step(self, dx, dy): self.send(6, struct.pack('<bb', dx, dy))
    def type(self, kind, s=''): self.send(7, bytes([kind]) + self._s(s)); self.tick(4)
    def lifecycle(self, k): self.send(8, bytes([k]))
    def uisize(self, w, h, d): self.send(9, struct.pack('<HHf', w, h, d))
    def cmd(self, c, seconds=60, ok=True):
        n = len(self.debug); self.send(100, self._s(c))
        a = self.until('the answer to ' + c, lambda: self.debug[n:] and self.debug[n], seconds)
        if ok: check(a[0] == 1, 'refused: ' + a[1])
        return a[1][len(c) + 2:]

    def windows(self): return [r for r in self.regions if r['kind'] == 'window']

    def close(self):
        try: self.sock.shutdown(socket.SHUT_RDWR)
        except OSError: pass
        self.sock.close()

    # *** picture ***
    def _paint(self):
        frames, self.frames = self.frames, []
        for f, data in frames:
            sw, sh, x, y, w, h, enc, raw = f
            if self.picture is None or self.w != sw or self.h != sh:
                self.picture = bytearray(sw * sh * 4); self.w, self.h = sw, sh
            check(x + w <= sw and y + h <= sh, 'a picture outside the surface')
            to = (ctypes.c_ubyte * len(self.picture)).from_buffer(self.picture)
            check(BLIT(data, len(data), raw, enc, to, sw, x, y, w, h) == raw, 'bad picture data')
            del to

    def png(self, path):
        with self.cond:
            self._paint()
            check(self.picture is not None, 'there is no picture')
            return self._write(path)

    def _write(self, path):
        rows = b''.join(b'\0' + bytes(self.picture[i * self.w * 4:(i + 1) * self.w * 4]) for i in range(self.h))
        def chunk(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
        with open(path, 'wb') as o:
            o.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', self.w, self.h, 8, 6, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(rows, 3)) + chunk(b'IEND', b''))
        return path


class Host:
    all = []

    def __init__(self, data, *flags, debug=True):
        free = int(re.search(r'(\d+)%', subprocess.check_output(['memory_pressure'], text=True).splitlines()[-1]).group(1))
        check(free >= 25, 'only %d%% memory free' % free)
        jar, probe = build()
        self.data = data; os.makedirs(data, exist_ok=True)
        self.lines = []; self.port = self.probePort = None
        cmd = [JAVA + 'java', '-XstartOnFirstThread', '-Xmx768m', '-Djava.awt.headless=true', '-Dfile.encoding=UTF-8',
               '-Dspdvr.port=0', '-Dspdvr.token=' + TOKEN, '-Dspdvr.data=' + data] + (['-Dspdvr.debug=true'] if debug else []) + list(flags) + ['-cp', ':'.join(filter(None, [os.environ.get('MENUS_PATCH'), probe, jar])), 'Probe']
        self.p = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace')
        Host.all.append(self)
        threading.Thread(target=self._out, daemon=True).start()
        end = time.time() + 30
        while (self.port is None or self.probePort is None) and time.time() < end and self.p.poll() is None: time.sleep(0.02)
        check(self.port, 'the host did not start: ' + '\n'.join(self.lines))
        self.ps = None

    def _out(self):
        for l in self.p.stdout:
            l = l.rstrip('\n'); self.lines.append(l)
            if l.startswith('SPDVR host on port '): self.port = int(l[19:])
            if l.startswith('PROBE on port '): self.probePort = int(l[14:])

    def ask(self, q):
        for attempt in range(2):
            try:
                if self.ps is None:
                    self.ps = socket.create_connection(('127.0.0.1', self.probePort), 5); self.ps.settimeout(20); self.pf = self.ps.makefile('r', encoding='utf-8')
                self.ps.sendall((q + '\n').encode()); a = json.loads(self.pf.readline())
                break
            except (OSError, ValueError):
                self.ps = None
                if attempt or self.p.poll() is not None: raise Fail('the host is gone, exit code %s: %s' % (self.p.poll(), '\n'.join(self.lines[-30:])))
        check('error' not in a, 'probe: ' + str(a.get('error')))
        return a

    def ui(self): return self.ask('ui')
    def game(self): return self.ask('game')
    def connect(self, **k): return Client(self.port, **k)

    def errors(self): return [l for l in self.lines if re.search(r'Exception|SPDVR\]|Error:|\bat com\.', l)]
    def kill(self):
        """as the system ends an app: at once"""
        self.p.send_signal(signal.SIGKILL); self.p.wait(); self.ps = None
    def stop(self):
        if self.p.poll() is None:
            self.p.terminate()
            try: self.p.wait(5)
            except subprocess.TimeoutExpired: self.p.kill(); self.p.wait()
        self.ps = None


@atexit.register
def _end():
    for h in Host.all:
        if h.p.poll() is None: h.p.kill()


def fresh(name):
    d = os.path.join(WORK, 'data-' + name); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); return d


# *** acting on what the game shows ***

def usable(ui):
    """what can be pressed now: of the uppermost window, if there is one"""
    top = len(ui['windows']) - 1
    return [i for i in ui['items'] if i['visible'] and i['active'] and i['r'][2] > 0 and i['r'][3] > 0 and i['alpha'] > 0 and (top < 0 or i['w'] == top)]


def inside(r, o, slack=2):
    x, y = r[0] + r[2] / 2, r[1] + r[3] / 2
    return o[0] - slack <= x <= o[0] + o[2] + slack and o[1] - slack <= y <= o[1] + o[3] + slack


def reach(c, i):
    """the region of the client that a control lies in, or None"""
    best = None
    for r in c.regions:
        if r['kind'] in ('log', 'banner') and i['w'] < 0 or r['kind'] == 'toast' and 'Toast' not in i['cls']: continue
        if inside(i['r'], r['r']): best = r
    return best


def press(h, c, text=None, cls=None, hold=0, nth=0, seconds=10, button=0):
    """presses a control at the place that the client is told of. FAILS if there is none, or it is in no region"""
    end = time.time() + seconds
    while True:
        ui = h.ui()
        l = [i for i in usable(ui) if (text is None or re.search(text, i['text'], re.I)) and (cls is None or re.search(cls, i['cls']))]
        if len(l) > nth and l[nth]['by'] == '' and reach(c, l[nth]) and not ui['switching']: break
        if time.time() > end:
            raise Fail('cannot press %s %s: %s; %s; windows %s' % (text, cls, [(i['text'], i['cls'], i['r'], i['by'], bool(reach(c, i)), i['active'], i['visible'], i['alpha']) for i in ui['items'] if (text is None or re.search(text, i['text'], re.I)) and (cls is None or re.search(cls, i['cls']))], c.where(), ui['windows']))
        c.tick(3)
    i = l[nth]; x, y, w, hh = i['r']
    c.click(x + w / 2, y + hh / 2, button, hold)
    return i


def ready(c, seconds=60):
    """goes on until the hero can act, through the story if there is one"""
    end = time.time() + seconds
    while not (c.scene == 'GameScene' and c.inGame and c.level and c.player and c.player['ready']):
        if time.time() > end: raise Fail('not in the dungeon; ' + c.where())
        if c.scene == 'InterlevelScene': c.tap('wait')
        c.tick(6)
    c.tick(4)


def settled(c, still=1.0, seconds=8):
    """until no new picture has come for a while"""
    end = time.time() + seconds; n = None; since = time.time()
    while time.time() < end:
        c.tick(2); m = c.seen
        if m != n: n, since = m, time.time()
        elif time.time() - since > still: return


def walk(c, cell, seconds=40):
    """clicks a cell until the hero is there"""
    end = time.time() + seconds
    while c.player['cell'] != cell:
        check(time.time() < end, 'the hero does not get to %d; %s' % (cell, c.where()))
        if c.player['ready']: c.cell(cell)
        c.tick(8)
    c.until('ready', lambda: c.player['ready'])
