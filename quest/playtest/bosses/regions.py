# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""After every change of floor the parts of the 2D UI have to be told. FAILS IF more than two seconds after the hero could act (and 60 ticks) the
client still has the regions of another scene."""
from vr import *
def body(g, fails):
    g.newgame('WARRIOR', 'AAA-AAA-AAA'); w = g.w
    for i, d in enumerate([20, 5, 20, 10, 15, 25, 20, 3, 20, 5]):
        g.goto(d); t = time.time(); k = w.ticks; late = None
        while not any(r[0] == 1 for r in w.regions):
            g.pump(1)
            if time.time() - t > 15: break
        late = (round(time.time() - t, 1), w.ticks - k)
        print('floor', d, 'regions after', late, 'last ui frame', w.ticks - w.uiframe, 'ticks ago', [r[6] for r in w.regions][:3], flush=True)
        if late[0] > 2 and late[1] > 60: fails.append('floor %d: %s' % (d, late))
run('regions', body)
