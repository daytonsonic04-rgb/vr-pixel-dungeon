# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Yog's beams, with the hero off to the side where the floor between the two was never seen. FAILS IF a beam that the 2D game draws at least partly over cells
that are not in unknown fog is never told to the client (nor drawn there under any other name)."""
from fight import *
import math
LAYERS_INV = {v: k for k, v in LAYERS.items()} if isinstance(LAYERS, dict) else {v: k for k, v in enumerate(LAYERS)}
def body(g, fails):
    g.newgame('WARRIOR', 'AAA-AAA-AAA'); g.ask('lvl 30'); g.ask('hp 30000'); g.ask('wep 0'); g.goto(25); f = Fighter(g, 1000, keep=30000); f.deadline = time.time() + 560; w = g.w; st = g.ask('state'); W = st['w']; yog = st['exit'] + 3 * W
    for _ in range(30):
        if f.dist(f.pos(), yog) <= 3: break
        f.toward(yog)
    shot = [0, 0, 0]; tried = set()
    for k in range(100):
        if shot[0] >= 14: break
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        if k % 4 == 0:
            taken = {m['pos'] for m in st['mobs']}
            far = [c for c in range(len(st['map'])) if st['flags'][c] & 64 and c not in taken and 6 <= f.dist(c, yog) <= 12 and c not in tried and st['map'][c] in (EMPTY, 14, 20, 29, 2, 9)]
            # where the least is known half way
            def half(c): a, b = f.xy(c), f.xy(yog); m = ((a[0] + b[0]) // 2 + ((a[1] + b[1]) // 2) * W); return bool(st['flags'][m] & 7), -f.dist(c, yog)
            if not far: break
            c = min(far, key=half); tried.add(c); g.ask('tp %d' % c); g.pump(6); f.settle()
        seen = {}; mine = []; t0 = w.ticks; g.action('wait'); quiet = 0
        for _ in range(60):
            for b in g.ask('beams')['b']:
                if 'Beam' in b[2]: seen[tuple(round(x) for x in b[3:5])] = b
            g.pump(2); mine += [v for v in w.visuals if v.layer == LAYERS_INV['mobs'] and v.w > 40]
            if not w.p.get('ready'): quiet = 0
            else: quiet += 1
            if quiet > 12 and not seen or w.ticks - t0 > 90: break
        for b in list(seen.values())[:1]:
            # which cells it lies over: from Yog's middle to the other end
            x0, y0, x1, y1 = b[3:7]; ax, ay = (yog % W + .5) * 16, (yog // W + .5) * 16
            ends = [(x0, y0), (x1, y1), (x0, y1), (x1, y0)]; ex, ey = max(ends, key=lambda p: math.hypot(p[0] - ax, p[1] - ay)); n = 40
            cells = [int((ax + (ex - ax) * i / n) // 16) + int((ay + (ey - ay) * i / n) // 16) * W for i in range(n + 1)]
            cells = [c for c in dict.fromkeys(cells) if 0 <= c < len(w.fog)]; lit = [c for c in cells if w.fog[c] != 0xFF000000]; mid = int((x0 + x1) / 32) + int((y0 + y1) / 32) * W
            shot[0] += 1; told = bool(mine); shot[1] += told
            if lit and not told: shot[2] += 1; g.find('a beam is not told', ('hero', f.pos(), 'yog', yog, 'over', len(cells), 'cells,', len(lit), 'of them not in unknown fog; its middle', mid, 'fog %08X' % w.fog[mid]))
        f.settle()
    print('beams', shot[0], 'told', shot[1], 'missing though partly to be seen', shot[2], 'health lost told', collections.Counter(e[1] for e in w.events)['heroHurt'])
    if shot[0] < 4: fails.append('only %d beams, that shows too little' % shot[0])
run('beams', body)
