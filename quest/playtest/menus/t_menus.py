#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Every screen outside the dungeon, after a won game (so that nothing is locked), with a saved game in a slot: every control pressed.
# FAILS IF: a control that the game shows and accepts is covered by another at its middle, or lies in no region of the client;
#   the client is told of another scene than the game shows; a scene or window can be left neither with back nor with a
#   button; the host stops, hangs, or reports an exception; or the Amulet's scene or the ending (SurfaceScene) cannot be left.
import sys
from crawl import *

h = Host(fresh('menus')); c = h.connect()
c.until('welcome', lambda: c.scene == 'WelcomeScene' and c.regions, 40)
c.cmd('newgame WARRIOR'); ready(c); c.cmd('scene AmuletScene'); c.until('the Amulet', lambda: c.scene == 'AmuletScene'); c.tick(30); c.png(WORK + '/menus-0-amulet.png')
print('Amulet:', [(i['text'], i['by'], bool(reach(c, i))) for i in usable(h.ui())]); press(h, c, 'not done'); ready(c); h.ask('victory'); c.cmd('win')
c.until('the ending', lambda: c.scene == 'SurfaceScene', 30); settled(c, 1, 6); c.png(WORK + '/menus-0-surface.png')
for _ in range(5):
    b = usable(h.ui()); print('ending:', [(i['cls'], i['text'], i['r'], i['by']) for i in b])
    if b: break
    c.tick(60)
c.close(); c = h.connect(); c.until('the ending again', lambda: c.scene == 'SurfaceScene' and c.regions)
press(h, c, cls='SurfaceScene', seconds=30)
c.until('rankings', lambda: c.scene == 'RankingsScene'); c.tick(20); c.png(WORK + '/menus-0-victory.png'); press(h, c, '^close$')
c.cmd('newgame MAGE BBB-BBB-BBB'); ready(c); c.cmd('scene TitleScene'); c.until('title', lambda: c.scene == 'TitleScene'); c.tick(30)
u = h.ui(); print('title windows', u['windows'])
k = Crawl(h, c, 'TitleScene', r'LangsTab|:start|:yes$|^windows.WndGameInProgress\$.*:(continue|erase)', shots='menus')
try: k.run()
finally:
    print(k.presses, 'presses,', len(k.states), 'states;', 'host errors', h.errors()[:10])
    for s in k.states: print(s, k.states[s])
    h.stop()
check(not k.bad, '%d faults:\n%s' % (len(k.bad), '\n'.join(k.bad)))
print('PASS')
