# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Tengu, floor 10, all stages. FAILS IF client and game differ at any check (the map changes three times under the hero); hidden dart traps
are told as traps or not flashed after a jump; a bomb's count, its smoke, the fire or the shocker shows nothing; or the fight cannot be won
and the floor left by input alone."""
from fight import *
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
cls = sys.argv[2] if len(sys.argv) > 2 else 'WARRIOR'

def body(g, fails):
    g.newgame(cls, seed); g.ask('lvl 20'); g.ask('hp 5000'); g.ask('wep 3'); g.goto(10); f = Fighter(g, 5); w = g.w
    f.check('arrival'); g.debug('map'); st = f.check('mapped')
    counts = collections.Counter(); traps = {}; flashed = [0, 0]; flash = {}; since = 0; shrunk = 0
    def tick():
        for t, x in w.texts:
            if x in ('3...', '2...', '1...'): counts[x] += 1
        for v in w.visuals:
            if v.layer == 1: flash[int(v.x // 16) + int(v.y // 16) * w.level['w']] = w.ticks
    w.watch.append(tick)
    f.walk([h for h in st['heaps'] if h['item'] == 'IronKey'][0]['pos']); g.pickup(); f.settle()
    # the locked door of the cell, then in
    W = w.level['w']; door = 10 + 23 * W
    for _ in range(40):
        if f.enemies('Tengu'): break
        f.turn(lambda: g.cell(door if w.terrain[door] == 10 or not w.flags[door + W] & 7 else 10 + 25 * W))
    if not f.enemies('Tengu'): raise Failure('Tengu did not come: terrain of the door %s at %s' % (w.terrain[door], f.pos()))
    f.check('phase 1'); stages = ['cell']; lasttraps = None; pause = False
    while True:
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        hid = {t[0] for t in st['traps'] if not t[1]}
        if hid and hid != lasttraps:
            # they flash for two seconds; that may have begun during the turn before
            new = hid - (lasttraps or set()); lasttraps = hid
            # one that the hero set off is only gone from the hidden ones: no new traps, so the game flashes nothing
            if not new: shrunk += 1; since = w.ticks; continue
            g.pump(10); lit = {c for c in hid if flash.get(c, -1) >= since}; seen = {c for c in hid if w.flags[c] & 7}
            flashed[1] += 1; flashed[0] += len(lit) >= .9 * len(seen)
            if len(lit) < .9 * len(seen): print('new ones', len(new), 'customs of the game', [c['cls'] for c in g.ask('state')['customs']]); print('hidden traps', len(hid), 'known cells', len(seen), 'flashed', len(lit))
        since = w.ticks
        m = [m for m in st['mobs'] if m['cls'] == 'Tengu']
        if not st['locked']: break
        if not m:
            if stages[-1] != 'pause': stages.append('pause'); f.check('pause')
            f.toward(10 + 8 * W); continue
        if stages[-1] == 'pause': stages.append('arena'); f.check('arena'); f.every = 4
        f.turn(lambda: f.attack(dict(cell=m[0]['pos'])))
    stages.append('won'); f.settle(); g.pump(150); st = f.check('won')
    print('stages', stages, 'turns', f.turns, 'counts', dict(counts), 'flashed', flashed, 'only set off', shrunk, 'blobs', dict(f.blobs), 'level', w.level, 'game exit', st['exit'], st['transitions'])
    if stages != ['cell', 'pause', 'arena', 'won']: fails.append('stages %s' % stages)
    if len(counts) < 3: fails.append('no count of a bomb')
    if flashed[0] < flashed[1] or not flashed[1]: fails.append('hidden traps were not flashed: %s' % flashed)
    if not (f.blobs['ShockerBlob'] or f.blobs['FireBlob']): fails.append('neither fire nor shocker compared')
    for i in range(60):
        if f.pos() == st['exit'] or w.level['depth'] != 10: break
        n = w.serial; f.toward(st['exit'])
        if w.scene == 'InterlevelScene': g.enter(n)
    if w.level['depth'] != 11: fails.append('did not leave: at %s, exit %s' % (f.pos(), st['exit']))
    f.check('next floor'); print('log', [x[1] for x in w.log][-14:], collections.Counter(e[1] for e in w.events))
run('tengu', body)
