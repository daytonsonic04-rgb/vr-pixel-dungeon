# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""A VR client without a headset: starts a host with the oracle beside it, decodes the protocol, and compares both."""
import fcntl, re
import json, os, signal, socket, struct, subprocess, sys, tempfile, time, shutil, collections

HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('BOSS_WORK', '/tmp/spdvr/bosses')
JAVA = '/Library/Java/JavaVirtualMachines/jdk-21.jdk/Contents/Home/bin/java'
WALL, EMPTY, SECRET_DOOR, SECRET_TRAP = 4, 1, 16, 17
TYPES = dict(HEAP=0)
VIS = struct.Struct('<iBBBii4h5fIIf')
LAYERS = ['ripples', 'levelVisuals', 'floorEmitters', 'heaps', 'mobs', 'emitters', 'effects', 'gases', 'spells', 'overFogEffects',
          'checkedCells', 'targetedCells', 'statuses', 'healthIndicators', 'emoicons', 'levelWallVisuals']


class R:
    def __init__(s, b): s.b, s.i = b, 0
    def get(s, f):
        v = struct.unpack_from('<' + f, s.b, s.i); s.i += struct.calcsize('<' + f)
        return v if len(v) > 1 else v[0]
    def str(s):
        n = s.get('H'); v = s.b[s.i:s.i + n].decode('utf-8'); s.i += n; return v


V = collections.namedtuple('V', 'id cls layer flags owner tex fx fy fw fh x y w h angle mul add z')


class World:
    def __init__(s):
        s.uiframe = s.regiontick = 0; s.scene = ''; s.ingame = False; s.serial = 0; s.ticks = 0
        s.tex = {}; s.customs = {}; s.visuals = []; s.texts = []; s.chars = {}; s.classes = {}
        s.heaps = {}; s.traps = {}; s.plants = {}; s.regions = []; s.events = []; s.log = []; s.answers = []; s.sounds = []
        s.music = ''; s.p = {}; s.targeting = (False, ''); s.hints = {}; s.level = {}
        s.terrain = []; s.flags = []; s.tiles = []; s.fog = []; s.levels = []
        s.seen_layer = collections.Counter()
        s.cover = collections.defaultdict(set)      # layer -> cells where a picture was since the last reset
        s.warned = {}                                # cell -> tick when a targeted cell was first shown
        s.since = collections.Counter(); s.watch = []                                 # callables after each tick

    def message(s, t, b):
        r = R(b)
        if t == 1: r.get('H'); s.version = r.str(); s.debug = r.get('B')
        elif t == 2: s.scene = r.str(); s.ingame = bool(r.get('B')); r.get('B')
        elif t == 3:
            i, k = r.get('iB')
            s.tex[i] = r.str() if k == 0 else 'raw'
        elif t == 4: s.tex.pop(r.get('i'))
        elif t == 5:
            l = dict(serial=r.get('i'), depth=r.get('i'), branch=r.get('i'), region=r.get('B'), cls=r.str(), w=r.get('H'), h=r.get('H'),
                     tiles=r.str(), water=r.str(), feeling=r.get('B'), view=r.get('i'), entrance=r.get('i'), exit=r.get('i'))
            s.level = l; s.serial = l['serial']; n = l['w'] * l['h']; s.levels.append((l['depth'], l['branch'], l['cls']))
            s.terrain = [None] * n; s.flags = [0] * n; s.tiles = [None] * n; s.fog = [0] * n
            s.customs = {}; s.chars = {}; s.visuals = []; s.heaps = {}; s.traps = {}; s.plants = {}; s.warned = {}
        elif t == 6:
            n = r.get('i')
            for c, te, v, va, ba, ra, fe, fog in struct.iter_unpack('<iBBBhhhI', b[4:4 + n * 17]):
                s.terrain[c] = te; s.flags[c] = v; s.tiles[c] = (ba, ra, fe); s.fog[c] = fog
        elif t == 7:
            op, i = r.get('Bi')
            if op == 0:
                c = dict(layer=r.get('B'), cls=r.str(), tex=r.get('i'), x=r.get('h'), y=r.get('h'), w=r.get('H'), h=r.get('H'))
                c['data'] = list(struct.unpack_from('<%dh' % (c['w'] * c['h']), b, r.i)); s.customs[i] = c
            elif op == 1: s.customs.pop(i)
            else: s.customs = {}
        elif t == 8:
            n = r.get('H'); i = 2; out = []; texts = []
            for _ in range(n):
                v = V._make(VIS.unpack_from(b, i)); i += VIS.size
                if v.cls == 2:
                    k = struct.unpack_from('<H', b, i)[0]; texts.append((v, b[i + 2:i + 2 + k].decode())); i += 2 + k + 4
                elif v.cls == 3: i += 1 + b[i] * 12
                out.append(v)
            if i != len(b): raise Exception('visuals: %d of %d bytes' % (i, len(b)))
            s.visuals = out; s.texts = texts
        elif t == 9:
            s.chars = {}
            for _ in range(r.get('H')):
                c = dict(id=r.get('i')); k, first = r.get('iB')
                if first: s.classes[k] = r.str()
                c['cls'] = s.classes[k]
                c['kind'], c['cell'], c['tex'] = r.get('Bii'); r.get('4h')
                c['x'], c['y'], c['w'], c['h'], c['flags'], c['anim'], c['mul'], c['add'], c['hp'], c['ht'], c['shield'], c['states'] = r.get('4fBBIIiiiI')
                s.chars[c['id']] = c
        elif t == 10:
            s.heaps = {}
            for _ in range(r.get('H')):
                cell, ty, vid, cnt = r.get('iBiB'); s.heaps[cell] = (ty, cnt, r.str())
        elif t == 11:
            s.traps = {}
            for _ in range(r.get('H')):
                cell, col, sh, act = r.get('iBBB'); s.traps[cell] = (col, sh, bool(act), r.str())
        elif t == 12:
            s.plants = {}
            for _ in range(r.get('H')):
                cell, im = r.get('ii'); s.plants[cell] = im; r.str()
        elif t == 13:
            p = dict(zip('hp ht shield lvl exp maxexp str gold energy depth cell ready resting cls hunger light'.split(), r.get('11iBBBfi')))
            eq = []
            for _ in range(4):
                has = r.get('B'); r.get('i4h'); eq.append(r.str() if has else (r.str(), None)[1])
            p['equip'] = eq; sl = []
            for _ in range(r.get('B')):
                has = r.get('B'); r.get('i4h'); q, us = r.get('iB'); n = r.str(); sl.append((n, q, bool(us)) if has else None)
            p['slots'] = sl; bf = []
            for _ in range(r.get('B')): r.get('hIf'); bf.append(r.str())
            p['buffs'] = bf; p['target'] = r.get('i'); s.p = p
        elif t == 14:
            s.regions = []; s.regiontick = s.ticks
            for _ in range(r.get('B')):
                k, i, x, y, w, h = r.get('Bihhhh'); s.regions.append((k, i, x, y, w, h, r.str()))
        elif t == 16: s.sounds.append((s.ticks, r.str()))
        elif t == 17:
            op = r.get('B'); a = r.str()
            if op == 0: s.music = a
            elif op == 1: s.music = ''
        elif t == 18:
            n = r.str(); a, bb = r.get('ii'); x = r.str()
            s.events.append((s.ticks, n, a, bb, x))
            if n == 'debug': s.answers.append((a, x))
        elif t == 20: s.targeting = (bool(r.get('B')), r.str())
        elif t == 21: s.log.append((s.ticks, r.str(), r.get('I') & 0xffffff))
        elif t == 23:
            for _ in range(r.get('H')):
                i, lift, ad = r.get('ifB')
                if i in s.chars: s.chars[i]['lift'] = lift
        elif t == 24:
            s.hints = dict(aim=r.get('B'), choosing=bool(r.get('B')), amulet=bool(r.get('B')))
            s.hints['able'] = [r.get('i') for _ in range(r.get('H'))]
        elif t == 22:
            s.ticks = r.get('I')
            w = s.level.get('w', 1)
            for v in s.visuals:
                s.seen_layer[v.layer] += 1; s.since[LAYERS[v.layer]] += 1
                c = int(v.x // 16) + int(v.y // 16) * w
                s.cover[v.layer].add(c)
                if v.layer == 11: s.warned.setdefault(c, s.ticks)
            for f in s.watch: f()


class Failure(Exception): pass


def slot():
    """at most two hosts at once, whoever starts them, and none while memory is short; the place is free again when this process ends"""
    end = time.time() + 1800
    while time.time() < end:
        free = re.search(r'percentage: (\d+)%', subprocess.run(['memory_pressure'], capture_output=True, text=True).stdout)
        if free and int(free[1]) >= 25:
            for i in (1, 2):
                f = open('%s/slot%d' % (WORK, i), 'w')
                try: fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB); return f
                except OSError: f.close()
        time.sleep(3)
    raise Failure('no place for a host within half an hour')


class Game:
    def __init__(s, name, *flags, save=None):
        s.slot = slot()
        s.name = name; s.dir = tempfile.mkdtemp(prefix='data-' + name + '-', dir=WORK)
        if save: shutil.copytree(save, s.dir + '/data')
        ls = socket.socket(); ls.bind(('127.0.0.1', 0)); s.oport = ls.getsockname()[1]; ls.close()
        s.outfile = open(os.path.join(s.dir, 'host.log'), 'w+')
        s.proc = subprocess.Popen([JAVA, '-XstartOnFirstThread', '-Xmx768m', '-Djava.awt.headless=true', '-Dfile.encoding=UTF-8', '-Dspdvr.port=0', '-Dspdvr.token=b',
                                   '-Dspdvr.debug=true', '-Dspdvr.data=' + s.dir + '/data', '-Doracle.port=%d' % s.oport] + list(flags) +
                                  ['-cp', (os.environ['BOSS_PATCH'] + ':' if os.environ.get('BOSS_PATCH') else '') + WORK + '/classes:' + WORK + '/host.jar', 'Oracle'], stdout=s.outfile, stderr=subprocess.STDOUT)
        port = None; end = time.time() + 90
        while port is None:
            time.sleep(.2)
            for l in open(s.outfile.name):
                if l.startswith('SPDVR host on port '): port = int(l.split()[-1])
            if time.time() > end or s.proc.poll() is not None: raise Failure('no host: ' + open(s.outfile.name).read())
        s.port = port; s.w = World(); s.buf = b''; s.oracle = None
        s.connect(); s.findings = collections.OrderedDict(); s.checks = 0

    def connect(s):
        s.sock = socket.create_connection(('127.0.0.1', s.port)); s.sock.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
        s.buf = b''; s.send(1, struct.pack('<H', 1) + s._s('b')); s.wait(lambda: s.w.scene, 60, 'a scene')

    def _s(s, t): b = t.encode(); return struct.pack('<H', len(b)) + b
    def send(s, t, b=b''): s.sock.sendall(struct.pack('<IB', len(b) + 1, t) + b)
    def cell(s, c, button=0): s.send(2, struct.pack('<iB', c, button))
    def step(s, dx, dy): s.send(6, struct.pack('<bb', dx, dy))
    def action(s, n): s.send(5, s._s(n) + b'\1'); s.send(5, s._s(n) + b'\0')
    def slot(s, i, mode=0): s.send(10, struct.pack('<BB', i, mode))
    def pickup(s): s.send(12)
    def click(s, x, y):
        s.send(3, struct.pack('<BBBff', 0, 0, 0, x, y)); s.pump(3); s.send(3, struct.pack('<BBBff', 1, 0, 0, x, y)); s.pump(3)

    def close(s):
        try: s.sock.close()
        except Exception: pass
        s.proc.terminate()
        try: s.proc.wait(8)
        except Exception: s.proc.kill(); s.proc.wait()
        s.outfile.flush()

    def hostlog(s): return open(s.outfile.name).read()

    def _read(s, timeout):
        s.sock.settimeout(max(.01, timeout))
        try: b = s.sock.recv(1 << 20)
        except socket.timeout: return False
        if not b: raise Failure('the host closed the connection: ' + s.hostlog()[-3000:])
        s.buf += b; i = 0; n = len(s.buf)
        while n - i >= 5:
            k = struct.unpack_from('<I', s.buf, i)[0]
            if n - i < 4 + k: break
            t = s.buf[i + 4]
            if t == 15: s.w.uiframe = s.w.ticks
            else: s.w.message(t, s.buf[i + 5:i + 4 + k])
            i += 4 + k
        s.buf = s.buf[i:]
        return True

    def wait(s, cond, seconds, what):
        end = time.time() + seconds
        while not cond():
            if time.time() > end: raise Failure('timeout: %s; scene %s ready %s log %s' % (what, s.w.scene, s.w.p.get('ready'), s.w.log[-3:]))
            s._read(.5)

    def pump(s, n):
        t = s.w.ticks; end = time.time() + 30
        while s.w.ticks < t + n:
            if time.time() > end: raise Failure('no ticks')
            s._read(.5)

    def ask(s, line):
        """asks the oracle; the protocol goes on meanwhile"""
        if s.oracle is None:
            s.oracle = socket.create_connection(('127.0.0.1', s.oport))
        s.oracle.sendall((line + '\n').encode()); b = b''; s.oracle.setblocking(False)
        end = time.time() + 60
        while not b.endswith(b'\n'):
            try:
                x = s.oracle.recv(1 << 20)
                if not x: raise Failure('the oracle is gone')
                b += x
            except BlockingIOError: s._read(.005)
            if time.time() > end: raise Failure('the oracle is silent')
        s.oracle.setblocking(True)
        r = json.loads(b.decode())
        if 'error' in r: raise Failure(r['error'])
        return r

    def debug(s, c, ok=True):
        n = len(s.w.answers); s.send(100, s._s(c)); s.wait(lambda: len(s.w.answers) > n, 90, c)
        a = s.w.answers[n]
        if ok and a[0] != 1: raise Failure('refused: ' + a[1])
        return a[1]

    def enter(s, serial):
        end = time.time() + 120
        while s.w.serial == serial or not s.w.ingame or not s.w.p.get('ready'):
            if time.time() > end: raise Failure('no new level, scene ' + s.w.scene)
            if s.w.scene == 'InterlevelScene': s.action('wait')
            s.pump(6)
        s.pump(8)

    def newgame(s, cls, seed): n = s.w.serial; s.debug('newgame %s %s' % (cls, seed)); s.enter(n)
    def goto(s, d, b=0): n = s.w.serial; s.debug('goto %d %d' % (d, b)); s.enter(n)

    def window(s): return [r for r in s.w.regions if r[0] == 7]

    def clicktext(s, text, window=True):
        for b in s.ask('ui')['buttons']:
            if b[4] and (b[5] or not window) and text.lower() in b[1].lower(): s.click(b[2], b[3]); s.pump(6); return True
        return False

    def closewindows(s):
        for _ in range(12):
            if not s.window(): return
            s.action('back'); s.pump(10)
        raise Failure('a window stays open: %s' % (s.window(),))

    def ready(s, seconds=40):
        s.wait(lambda: s.w.p.get('ready') or not s.w.ingame or s.w.p.get('hp', 1) <= 0, seconds, 'the hero to be ready'); return s.w.p.get('ready')

    # *** the comparison ***
    def find(s, kind, what):
        k = kind
        if k not in s.findings: s.findings[k] = [0, []]; print('  !!', kind, what, flush=True)
        s.findings[k][0] += 1
        if len(s.findings[k][1]) < 4: s.findings[k][1].append(what)

    def check(s, label=''):
        """FAILS IF what the client was told is not what the game says, while the hero has the turn and nothing moves."""
        a = b = None
        for _ in range(25):
            if not s.w.ingame or not s.w.p.get('ready'): s.pump(3); continue
            s.w.since.clear(); a = s.ask('state'); s.pump(8); b = s.ask('state'); s.pump(2); since = dict(s.w.since)
            if 'map' not in b: return b
            solid = lambda g: [c for c in g['customs'] if c['alpha'] >= 1]
            if solid(a) == solid(b) and all(a[k] == b[k] for k in ('map', 'flags', 'targeted', 'traps', 'plants')) and b['ready'] and \
                    [(m['id'], m['pos'], m['hp'], m['visible']) for m in a['mobs']] == [(m['id'], m['pos'], m['hp'], m['visible']) for m in b['mobs']]: break
        else:
            s.find('unsettled', (label, s.w.scene, s.w.p.get('ready'), [k for k in b if a.get(k) != b[k]] if b else None, s.w.log[-2:])); return s.ask('state')
        s.checks += 1; w = s.w; g = b; W = g['w']; L = label + ' ' + g['cls']
        def f(kind, what): s.find(kind, '%s: %s' % (L, what))
        if (w.level['depth'], w.level['branch'], w.level['cls'], w.level['w']) != (g['depth'], g['branch'], g['cls'], W): f('level', (w.level, g['cls']))
        known = [x & 7 for x in g['flags']]
        bad = []; hidden = []
        for c in range(len(g['map'])):
            m = g['map'][c]
            if not known[c]:
                if w.terrain[c] != WALL or w.flags[c] != 0 or w.tiles[c] != (-1, -1, -1): hidden.append((c, w.terrain[c], w.flags[c]))
                continue
            e = WALL if m == SECRET_DOOR else EMPTY if m == SECRET_TRAP else m
            if w.terrain[c] != e or w.flags[c] != g['flags'][c]: bad.append((c, 'client', w.terrain[c], w.flags[c], 'game', m, g['flags'][c]))
        if bad: f('cells differ', (len(bad), bad[:4]))
        if hidden: f('unknown cells told', (len(hidden), hidden[:4]))
        # custom tiles
        def masked(c, raw):
            out = []
            for i, d in enumerate(c['data'] if raw else c['data']):
                x, y = c['x'] + i % c['w'], c['y'] + i // c['w']; ok = 0 <= x < W and 0 <= y < g['h'] and known[x + y * W]
                out.append(d if ok else -1)
            return out
        cl = [(c['cls'], c['layer'], c['x'], c['y'], c['w'], c['data']) for c in w.customs.values()]
        for c in g['customs']:
            if not c['drawn']: f('custom tiles in the level that the game does not draw', c['cls']); continue
            if c['alpha'] < 1: continue
            e = (c['cls'], c['layer'], c['x'], c['y'], c['w'], masked(c, True))
            if e not in cl:
                near = [x for x in cl if x[0] == e[0]]
                f('custom tiles differ', (e[:5], 'missing' if not near else [i for i in range(len(e[5])) if near[0][5][i] != e[5][i]][:6]))
        for c in cl:
            if not c[0]: f('custom tiles without a name', c[:5])
        n = len([1 for d in g['drawnCustoms'] if d[3] >= 1])
        if n != len(cl): f('count of custom tiles', (n, [c[0] for c in cl]))
        # chars
        ids = {m['id']: m for m in g['mobs']}
        for m in g['mobs']:
            c = w.chars.get(m['id']); chest = 'Mimic' in m['cls'] and m['align'] == 'NEUTRAL'
            shown = m['visible'] and w.fog[m['pos']] != 0xFF000000
            if m['visible'] and not shown and m['cls'] not in ('VaultTokenDoor', 'VaultMirror') and 'Mimic' not in m['cls']: f('a visible character stands in unknown fog', (m['cls'], m['pos']))
            if shown and not c: f('a character is missing', (m['cls'], m['pos'], m['alpha']))
            if c and not m['visible']: f('a hidden character is told', (m['cls'], m['pos']))
            if c:
                e = ('Chest', 0, 0, 2) if chest else (m['cls'], max(0, m['hp']), m['ht'], dict(ENEMY=1, NEUTRAL=2, ALLY=3)[m['align']])
                h = (c['cls'], c['hp'], c['ht'], c['kind'])
                if e != h or c['cell'] != m['pos']: f('a character differs', (e, m['pos'], h, c['cell']))
                boss = 'BOSS' in m['props'].replace('MINIBOSS', '').replace('BOSS_MINION', '')
                if not chest and boss != bool(c['flags'] & 32): f('boss flag', m['cls'])
        for i, c in w.chars.items():
            #a downed ghoul has left the level but lies there to be seen (Ghoul.die, crumple)
            if 'Ghoul' in c['cls'] and c['hp'] <= 0: continue
            if i not in ids and i != g['hero']['id'] and not c['flags'] & 64: f('a character that is not there', c['cls'])
        # The fog may lie over where a character stands though the 2D game shows it
        t = sorted({x[0] for x in g['targeted'] if x[2] > 0}); u = sorted({int(v.x // 16) + int(v.y // 16) * W for v in w.visuals if v.layer == 11})
        if t != u: f('targeted cells differ', (t, u))
        for name, mine, his in (('heaps', {h['pos']: h['type'] for h in g['heaps'] if h['seen'] and w.fog[h['pos']] != 0xFF000000 and h['drawn']}, {c: v[0] for c, v in w.heaps.items()}),
                                ('traps', {x[0]: tuple(x[3:5]) + (x[2],) for x in g['traps'] if x[1] and known[x[0]]}, {c: v[:3] for c, v in w.traps.items()}),
                                ('plants', {x[0]: x[1] for x in g['plants'] if known[x[0]]}, w.plants)):
            if mine != his: f(name + ' differ', (set(mine.items()) ^ set(his.items())))
        # pictures that a 2D player sees, at least partly, of which the client has fewer
        game = collections.Counter(); names = collections.defaultdict(collections.Counter)
        before = collections.Counter(x[0] for x in a['drawn'])
        for part, inside, cls, x0, y0, x1, y1, alpha in g['drawn']:
            if cls.endswith('PointerArea') or part == 'mobs' and ('Sprite$' in cls or cls.endswith('Sprite')) and inside == '/Group': continue
            vis = part in ('spells', 'overFogEffects', 'targetedCells', 'checkedCells', 'statuses', 'healthIndicators', 'emoicons', 'scene')
            if not vis:
                for y in range(int(y0 // 16), int(y1 // 16) + 1):
                    for x in range(int(x0 // 16), int(x1 // 16) + 1):
                        if 0 <= x < W and 0 <= y < g['h'] and w.fog[x + y * W] != 0xFF000000: vis = True
            if vis: game[part] += 1; names[part][inside + ' ' + cls] += 1
        s.lastdrawn = (game, names)
        #what is there in number before and after, and never came in between
        for k, v in game.items():
            if k in LAYERS and v >= 3 and before[k] >= 3 and not since.get(k): f('pictures missing', (k, v, dict(names[k])))
        s.state = g
        # the way out
        for kind, cell in (('entrance', g['entrance']), ('exit', g['exit'])):
            if cell > 0 and known[cell] and w.level[kind] != cell: s.stale = getattr(s, 'stale', 0) + 1
        #the regions come with the picture of the UI, which is made aside and may be a moment late
        t0 = time.time(); k = w.ticks
        while g['bossBar'] != any(r[0] == 5 for r in w.regions) and time.time() - t0 < 5: s.pump(1)
        if time.time() - t0 > .3:
            what = (g['bossBar'], [r[6] for r in w.regions], 'late %.1f s, %d ticks, last picture %d ticks ago' % (time.time() - t0, w.ticks - k, w.ticks - w.uiframe)); print('  .. boss bar', label, what, flush=True)
            if time.time() - t0 > 2: f('boss bar', what)
        if w.hints.get('amulet') != g['amulet']: f('amulet hint', w.hints)
        if w.p['light'] != g['heroView']: f('view distance', (w.p['light'], g['heroView']))
        return g

    def report(s, *fails):
        print('checks', s.checks, 'layers', {LAYERS[k]: v for k, v in s.w.seen_layer.items()})
        for k, v in s.findings.items(): print('FINDING', k, 'x%d' % v[0], *v[1], sep='\n    ')
        log = s.hostlog(); e = [l for l in log.split('\n') if 'Exception' in l or 'SPDVR]' in l or 'Error' in l]
        if e: print('HOST ERRORS', len(e), *e[:10], sep='\n    ')
        for x in fails: print('FAILED', x)
        ok = not s.findings and not e and not fails
        print('RESULT', s.name, 'PASS' if ok else 'FAIL', flush=True)
        return ok


def run(name, body, *flags, save=None):
    """runs one test; exits non-zero if it fails"""
    if os.environ.get('TERM_ON') is None:
        signal.signal(signal.SIGTERM, lambda *a: sys.exit(3))
    g = Game(name, *flags, save=save); fails = []
    try: body(g, fails)
    except Exception as e:
        import traceback; traceback.print_exc(); fails.append('stopped: %s' % e)
    finally: g.close()
    ok = g.report(*fails)
    if ok: shutil.rmtree(g.dir, ignore_errors=True)
    else: print('kept', g.dir)
    sys.exit(0 if ok else 1)
