# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Using something from the bag as the player does: the inventory action, then the pointer on the 2D UI."""
from vr import *

def ui(g): return g.ask('ui')

def useitem(g, name, verb):
    """clicks through the slots of the bag until the window of this item comes up, then its button. True if it was pressed"""
    w = g.w
    if not any(r[0] in (7, 8) for r in w.regions): g.action('inventory'); g.pump(30)
    area = [r for r in w.regions if r[0] in (7, 8)]
    if not area: g.pump(60); area = [r for r in w.regions if r[0] in (7, 8)]
    if not area: print('the bag does not open', w.regions); return False
    k, i, x, y, ww, h, cls = area[-1]
    slots = [b for b in ui(g)['buttons'] if b[4] and x <= b[2] < x + ww and y <= b[3] < y + h and 'Slot' in b[0]]
    print('bag', cls, 'slots', len(slots))
    for b in slots:
        before = len(g.window()); g.click(b[2], b[3]); g.pump(14); u = ui(g)
        if len(g.window()) == before and before == 0 or not any(name in str(t).lower() for t in u['texts']):
            if len(g.window()) > (k == 7): g.action('back'); g.pump(12)
            continue
        for x in u['buttons']:
            if x[5] and x[4] and x[1].lower().startswith(verb.lower()): g.click(x[2], x[3]); g.pump(10); return True
        print('buttons of', name, [x[1] for x in u['buttons'] if x[5]]); g.action('back'); g.pump(12); return False
    return False
