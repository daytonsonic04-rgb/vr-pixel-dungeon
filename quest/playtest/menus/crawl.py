# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
"""Presses every control that it can find, once per kind of window, and goes back from everywhere."""
from vr import *

MOVES = 8


class Crawl:
    def __init__(self, h, c, root, skip, limit=600, shots=None):
        self.h, self.c, self.root, self.skip, self.limit, self.shots = h, c, root, re.compile(skip, re.I), limit, shots
        self.done = set(); self.bad = []; self.states = {}; self.presses = 0; self.seenBad = set()

    def note(self, what, key=None):
        key = key or what
        if key in self.seenBad: return
        self.seenBad.add(key); self.bad.append(what); print('  BAD', what, flush=True)

    def look(self):
        """the state once nothing moves any more"""
        last = None
        for _ in range(40):
            self.c.tick(3); u = self.h.ui()
            sig = (u['scene'], u['switching'], [w['cls'] for w in u['windows']], sorted((i['cls'], i['text'], tuple(i['r']), i['active'], i['visible']) for i in u['items']))
            if sig == last and not u['switching']: break
            last = sig
        self.check(u)
        return u

    def check(self, u):
        where = u['scene'] + '/' + (u['windows'][-1]['cls'] if u['windows'] else '')
        #what the client has is a little older than what the game shows; three seconds are not a little
        end = time.time() + 3
        while time.time() < end and (self.c.scene != u['scene'] or any(not reach(self.c, i) for i in usable(u))): self.c.tick(2)
        for i in usable(u):
            #a slot inside a button of a list: the button takes the press
            if i['cls'] == 'ui.ItemSlot' and i['by'] == 'ui.Button$1': continue
            #and here it is the slot inside that takes it, see QuickSlotButton
            if re.search('Quick[sS]lot', i['cls']) and i['by'] == 'ui.Button$1': continue
            if i['by']: self.note('%s: %s "%s" at %s is covered by %s' % (where, i['cls'], i['text'], i['r'], i['by']), (where, i['cls'], i['text'], 'by'))
            r = i['r']
            if not reach(self.c, i): self.note('%s: %s "%s" at %s lies in no region of the client: %s' % (where, i['cls'], i['text'], r, [(x['kind'], x['cls'], x['r']) for x in self.c.regions]), (where, i['cls'], i['text'], 'region'))
        if self.c.scene != u['scene']:
            self.c.tick(10)
            if self.c.scene != self.h.ui()['scene']: self.note('the client is told of %s, but the game shows %s' % (self.c.scene, u['scene']))
        e = self.h.errors()
        if e: self.note('the host reports: ' + ' / '.join(e[:6]), 'errors%d' % (len(e) // 50))
        if where not in self.states:
            self.states[where] = sorted({i['cls'] + ':' + i['text'][:30] for i in usable(u)})
            print('  at', where, len(self.states[where]), flush=True)
            if self.shots:
                settled(self.c, .4, 3); self.c.png('%s/%s-%02d-%s.png' % (WORK, self.shots, len(self.states), where.replace('/', '-').replace('$', '_')))

    def next(self, u):
        same = {}
        for i in usable(u):
            n = same[i['cls']] = same.get(i['cls'], 0) + 1
            if i['by'] or not reach(self.c, i) or self.skip.search(i['cls'] + ':' + i['text']) or i['cls'].endswith('ExitButton'): continue
            where = (u['scene'], u['windows'][-1]['cls'] if u['windows'] else '')
            if i['kind'] == 'scroll':
                # what lies in lists is no button of its own: press at nine places
                for p in range(9):
                    k = where + ('list', i['cls'], p) + ((u['items'].index(i),) if where[1] else (len(u['items']),))
                    if k not in self.done: return dict(i, at=(0.15 + 0.35 * (p % 3), 0.12 + 0.36 * (p // 3))), k
                continue
            # of many alike the first seven
            k = where + (i['cls'], n if n <= 7 else 0)
            if n <= 7 and k not in self.done: return i, k
        return None, None

    def run(self):
        """FAILS IF there is no way back to the root"""
        stuck = 0
        while self.presses < self.limit:
            u = self.look()
            i, k = self.next(u)
            depth = len(u['windows'])
            if i:
                self.done.add(k); self.presses += 1
                x, y, w, hh = i['r']
                if i['kind'] == 'slider': self.c.drag(x + w * .5, y + hh * .7, x + w * .75, y + hh * .7)
                else: self.c.click(x + w * i.get('at', (.5, .5))[0], y + hh * i.get('at', (.5, .5))[1])
                continue
            for s in [i for i in usable(u) if i['kind'] == 'scroll']:
                x, y, w, hh = s['r']; self.c.scroll(x + w / 2, y + hh / 2, 5)
                self.c.drag(x + w / 2, y + hh * .7, x + w / 2, y + hh * .3)
            if u['scene'] == self.root and not depth: return
            before = (u['scene'], [w['cls'] for w in u['windows']])
            #"back" ends the host here, see t_keys.py
            if depth and u['windows'][-1]['cls'].endswith('WndChangeBinding'): press(self.h, self.c, 'cancel')
            else: self.c.tap('back')
            a = self.look()
            if (a['scene'], [w['cls'] for w in a['windows']]) != before: stuck = 0; continue
            # what else leaves: beside the window, the X, any button
            self.note('back does nothing at %s %s; controls %s' % (before[0], before[1][-1:], [i['text'] for i in usable(a)]), ('back', before[0], tuple(before[1][-1:])))
            if depth:
                b = usable(a)
                if b: x, y, w, hh = b[-1]['r']; self.c.click(x + w / 2, y + hh / 2)
            else:
                e = [i for i in usable(a) if i['cls'].endswith('ExitButton')]
                if e: x, y, w, hh = e[0]['r']; self.c.click(x + w / 2, y + hh / 2)
            a = self.look()
            stuck = 0 if (a['scene'], [w['cls'] for w in a['windows']]) != before else stuck + 1
            check(stuck < 3, 'no way out of %s; %s' % (before, usable(a)))
        self.note('stopped after %d presses' % self.limit)
