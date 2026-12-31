# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Fighting as a VR client: it looks at the client's world and acts by HandleCell, Step and GameAction."""
from vr import *
from collections import deque


class Fighter:
    def __init__(s, g, every=8, keep=3000):
        s.g, s.w, s.every, s.turns, s.fails = g, g.w, every, 0, []
        s.blobs = collections.Counter(); s.told = []; s.targeted = 0; s.compared = collections.Counter(); s.deadline = time.time() + 420
        s.seen = collections.Counter(); s.warnings = []; s.lifts = 0; s.tried = {}; s.answers = []; s.answered = []; s.keep = keep
        s.w.watch.append(s.look)
        s.marked = collections.Counter()

    def look(s):
        for c in s.w.chars.values():
            s.seen[c['cls']] += 1
            if c.get('lift', 0) > 0: s.lifts += 1

    def xy(s, c): return c % s.w.level['w'], c // s.w.level['w']
    def dist(s, a, b): (x, y), (u, v) = s.xy(a), s.xy(b); return max(abs(x - u), abs(y - v))
    def pos(s): return s.w.p['cell']
    def enemies(s, *classes): return [c for c in s.w.chars.values() if c['kind'] == 1 and c['hp'] > 0 and not c['flags'] & 64 and (not classes or c['cls'] in classes)]

    def ways(s, start, block=()):
        """steps over what the client knows to be passable"""
        w = s.w.level['w']; d = {start: 0}; q = deque([start]); taken = {c['cell'] for c in s.w.chars.values()} | set(block)
        while q:
            c = q.popleft()
            for dy in (-w, 0, w):
                for dx in (-1, 0, 1):
                    n = c + dx + dy
                    if n in d or n < 0 or n >= len(s.w.flags) or n in taken: continue
                    f = s.w.flags[n]
                    if f & 7 and f & 64: d[n] = d[c] + 1; q.append(n)
        return d

    def settle(s):
        """the hero's turn again; closes what comes up"""
        g = s.g
        for _ in range(30):
            if not g.ready(): return False
            if not g.w.ingame: return False
            if g.window(): s.windows()
            elif g.w.p.get('ready'): return True
        return True

    def windows(s):
        g = s.g
        if any(r[6] == 'WndSupportPrompt' for r in g.window()):
            #it cannot be left by the back key, in the original neither
            for _ in range(20):
                if not g.window(): return
                for b in g.ask('ui')['buttons']:
                    if b[5] and b[4] and b[1] and 'support' not in b[1].lower() and 'patreon' not in b[1].lower(): g.click(b[2], b[3]); break
                g.pump(20)
        for text in s.answers:
            if g.clicktext(text): s.answered.append(text); g.pump(20); return
        g.closewindows()

    def attack(s, c):
        g = s.g; me = s.pos(); (x, y), (u, v) = s.xy(me), s.xy(c['cell'])
        if s.dist(me, c['cell']) == 1 and s.turns % 3: g.step(u - x, v - y)
        else: g.cell(c['cell'])

    def turn(s, act):
        """does one thing and waits for the turn to come round"""
        t = s.w.ticks; act(); s.g.pump(4); ok = s.settle(); s.turns += 1
        if s.w.ingame and s.w.p.get('hp', 1) <= 0: raise Failure('the hero died: %s' % s.w.log[-4:])
        #a buff like Degrade sets the health back to what the level gives; the test wants to see the whole fight
        if s.w.ingame and s.w.p.get('hp', 1) < s.keep / 3: g = s.g; g.ask('hp %d' % s.keep)
        if time.time() > s.deadline: raise Failure('the fight takes too long')
        s.targets()
        if s.turns % s.every == 0 and s.w.ingame and s.w.p.get('ready'): s.check()
        return ok

    def targets(s):
        """FAILS IF the cells that the game marks as about to be struck are not the marked ones, when the player decides."""
        g, w = s.g, s.w
        if not w.ingame or not w.p.get('ready'): return
        for _ in range(4):
            a = g.ask('targets'); g.pump(3); told = {int(v.x // 16) + int(v.y // 16) * w.level['w'] for v in w.visuals if v.layer == 11}; b = g.ask('targets')
            if not b['ready']: return
            if a == b and told == set(a['t']): s.marked[len(told) > 0] += 1; return
        g.find('marked cells differ', (sorted(a['t']), sorted(told)))

    def go(s, cell, stop=lambda: False, limit=60):
        for _ in range(limit):
            if s.pos() == cell or stop() or not s.w.ingame: return s.pos() == cell
            b = s.pos(); s.turn(lambda: s.g.cell(cell))
            if s.pos() == b:
                s.tried[cell] = s.tried.get(cell, 0) + 1
                if s.tried[cell] > 6: s.tried[cell] = 0; return False
                s.turn(lambda: s.g.action('wait'))
        return False

    def path(s, st, to, avoid=()):
        """the real way there, or None"""
        W = st['w']; a = st['hero']['pos']; prev = {a: None}; q = deque([a]); taken = {m['pos'] for m in st['mobs']} | set(avoid)
        while q:
            c = q.popleft()
            if c == to: break
            for d in (-W - 1, -W, 1 - W, -1, 1, W - 1, W, W + 1):
                n = c + d
                if n in prev or not 0 <= n < len(st['map']) or n in taken and n != to: continue
                if st['flags'][n] & 64 or n == to or st['map'][n] in (5, 10): prev[n] = c; q.append(n)
        if to not in prev: return None
        out = []; c = to
        while c != a: out.append(c); c = prev[c]
        return out[::-1]

    def toward(s, to, avoid=()):
        """goes on towards a cell as far as the client knows the way"""
        st = s.g.ask('state')
        if 'map' not in st: return False
        way = s.path(st, to, avoid) or s.path(st, to)
        if not way: s.turn(lambda: s.g.action('wait')); return False
        c = way[0]
        for x in way[:1 if avoid else 6]:
            if not s.w.flags[x] & 7: break
            c = x
        b = s.pos(); s.turn(lambda: s.g.cell(c))
        # held by roots a step takes no time (Hero.getCloser): the player has to let a turn pass
        if s.w.ingame and s.pos() == b: s.turn(lambda: s.g.action('wait'))
        return True

    def walk(s, to, limit=80, stop=lambda: False):
        for _ in range(limit):
            if s.pos() == to or stop() or not s.w.ingame: break
            s.toward(to)
        return s.pos() == to

    def check(s, label=''):
        g = s.g; st = g.check(label or 'turn %d' % s.turns)
        if 'map' not in st: return st
        s.told.append(st); s.targeted += len(st['targeted'])
        s.blobcover(st)
        game, names = g.lastdrawn
        for k, v in game.items(): s.compared[k] += v
        return st

    def blobcover(s, st):
        """FAILS IF a gas, fire or warning that covers cells in view shows nothing there within a second and a half."""
        if not st['blobs']: return
        g, w = s.g, s.w; w.cover.clear(); g.pump(90); b = g.ask('state')
        if 'blobs' not in b: return
        now = {x['cls']: x for x in b['blobs']}
        for x in st['blobs']:
            if x['cls'] not in now: continue
            s.blobs[x['cls']] += 1
            cells = [c for c in set(x['cells']) & set(now[x['cls']]['cells']) if st['flags'][c] & 4 and b['flags'][c] & 4 or x['always'] and st['flags'][c] & 3]
            got = w.cover[7]
            miss = [c for c in cells if c not in got and not any(c + d in got for d in (-1, 1, w.level['w'], -w.level['w']))]
            if len(miss) > max(1, len(cells) // 5): g.find('blob without pictures', (x['cls'], len(miss), 'of', len(cells), miss[:5]))
