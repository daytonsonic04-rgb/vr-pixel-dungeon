# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
# FAILS IF the harness itself does not work: no host, no level, or the first floor already differs between client and game.
from vr import *
def body(g, fails):
    g.newgame('WARRIOR', 'AAA-AAA-AAA'); st = g.check('start'); print(g.w.level, st['transitions'], g.w.p)
    print(g.ask('ui')['buttons'][:30]); print(g.lastdrawn)
run('probe', body)
