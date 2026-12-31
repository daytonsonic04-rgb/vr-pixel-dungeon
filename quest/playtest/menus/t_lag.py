#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# How long after a window opens or closes the client has the picture of it, in the title and in the dungeon.
# FAILS IF: the picture of a window (its middle is no longer what it was) comes more than 0.5 s after the game has the window,
#   or never. (The time also has in it this client's and the computer's own load, which is printed.)
import sys
from saves import *

d = os.path.join(WORK, 'data-lag')
if not os.path.exists(d): os.makedirs(d); first(d)
h, c = boot(d); worst = 0; settled(c)


def area(r):
    with c.cond:
        c._paint(); p, W = c.picture, c.w
        return [bytes(p[((r[1] + int(r[3] * (j + .5) / 12)) * W + r[0]) * 4:((r[1] + int(r[3] * (j + .5) / 12)) * W + r[0] + r[2]) * 4]) for j in range(12)]


def differs(a, b): return sum(x != y for x, y in zip(a, b)) >= 9


def once(name, act, r):
    global worst
    settled(c, .4, 4); before = area(r); n = len(h.ui()['windows']); t = time.time(); act()
    while len(h.ui()['windows']) == n: check(time.time() - t < 10, name + ': nothing opens or closes'); time.sleep(.004)
    t0 = time.time()
    while not differs(before, area(r)):
        if time.time() - t0 > 10: break
        time.sleep(.004)
    lag = time.time() - t0; worst = max(worst, lag); print('%-28s press to window %.3f s, window to picture %.3f s, a tick takes %.3f s' % (name, t0 - t, lag, tickTime()), flush=True)


def tickTime(): t = time.time(); c.tick(10); return (time.time() - t) / 10


def down(cls):
    x, y, w, hh = [i for i in usable(h.ui()) if re.search(cls, i['cls'])][0]['r']; c.pointer(3, x + w / 2, y + hh / 2); c.pointer(0, x + w / 2, y + hh / 2); c.tick(1); c.pointer(1, x + w / 2, y + hh / 2)


back = lambda: (c.action('back', True), c.action('back', False))
SET = (287, 239, 705, 321)
for i in range(4): once('title: settings open', lambda: down('SettingsButton'), SET); once('title: settings close', back, SET)
c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c)
for i in range(4): once('dungeon: menu opens', lambda: down('MenuButton'), (442, 319, 396, 162)); once('dungeon: menu closes', back, (442, 319, 396, 162))
print('load', os.getloadavg()[0], 'worst', round(worst, 3)); check(not h.errors(), str(h.errors()[:5])); h.stop()
print('FAIL' if worst > .5 else 'PASS'); sys.exit(1 if worst > .5 else 0)
