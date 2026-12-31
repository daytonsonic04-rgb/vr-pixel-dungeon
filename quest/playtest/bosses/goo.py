# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Goo, floor 5. FAILS IF client and game differ at any check; the pump-up is not told by the word, the log, the pump sound and pictures on
the cells it will reach; the floor does not lock and open again; or the way on (key, locked exit) cannot be taken by input alone."""
from fight import *
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
cls = sys.argv[2] if len(sys.argv) > 2 else 'WARRIOR'

def body(g, fails):
    g.newgame(cls, seed); g.ask('lvl 12'); g.ask('hp 3000'); g.goto(5); f = Fighter(g, 10); w = g.w
    st = f.check('arrival'); goo = [m for m in st['mobs'] if m['cls'] == 'Goo'][0]
    g.debug('map'); f.check('mapped'); pumps = []; cover = []
    def tick():
        for t, x in w.texts:
            if '!!!' in x and (not pumps or w.ticks - pumps[-1] > 90): pumps.append(w.ticks); cover.append(set()); f.state = [m for m in w.chars.values() if m['cls'] == 'Goo']
        if pumps and w.ticks - pumps[-1] < 60:
            goos = [m for m in w.chars.values() if m['cls'] == 'Goo']
            if goos: cover[-1] |= {f.dist(int(v.x // 16) + int(v.y // 16) * w.level['w'], goos[0]['cell']) for v in w.visuals if v.layer == 5}
    w.watch.append(tick)
    while True:
        es = f.enemies(); gs = [e for e in es if e['cls'] == 'Goo']
        if gs: e = gs[0]
        elif es: e = min(es, key=lambda c: f.dist(c['cell'], f.pos()))
        else:
            st = g.ask('state'); m = [m for m in st['mobs'] if m['cls'] == 'Goo']
            if not m: break
            f.turn(lambda: g.cell(m[0]['pos'])); continue
        f.turn(lambda: f.attack(e))
        if gs and f.turns % 12 == 0 and not st['locked']:
            st = f.check('fighting'); st['locked'] or fails.append('the floor did not lock')
    st = f.check('slain'); print('pumps', len(pumps), cover[:4], 'turns', f.turns)
    if not pumps: fails.append('no pump-up seen')
    if pumps and not any({1, 2} <= c or 1 in c for c in cover): fails.append('no pictures around Goo while it pumps')
    if not any('goo is pumping' in x[1].lower() or 'pumping itself' in x[1].lower() for x in w.log): fails.append('no line in the log: %s' % w.log[-20:])
    if not any('chargeup' in x[1] for x in w.sounds): fails.append('no charge sound')
    if st['locked']: fails.append('still locked')
    if not any(e[1] == 'bossSlain' for e in w.events): fails.append('no bossSlain')
    # the key, then the exit
    key = [h for h in st['heaps'] if h['item'] == 'WornKey']
    if key: f.go(key[0]['pos']); g.pickup(); f.settle()
    for h in g.ask('state')['heaps']:
        if h['item'] == 'WornKey': fails.append('the key was not picked up')
    n = w.serial
    for _ in range(40):
        if w.serial != n: break
        g.cell(st['exit']); g.pump(12)
        if w.ingame: f.settle()
        elif w.scene == 'InterlevelScene': g.action('wait')
    g.enter(n) if w.serial == n else g.ready()
    if w.level['depth'] != 6: fails.append('did not get to floor 6: %s' % w.level)
    f.check('next floor')
    print('events', collections.Counter(e[1] for e in w.events), 'blobs', dict(f.blobs), 'log', [x[1] for x in w.log][-12:])
run('goo', body)
