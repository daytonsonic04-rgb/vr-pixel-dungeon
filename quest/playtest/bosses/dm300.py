# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""DM-300, floor 15, with two pylons. FAILS IF client and game differ at any check (custom tiles of the arena change with every pylon); falling
rocks are not marked beforehand on the cells the game marks; the gas or the pylons' energy shows nothing; or it cannot be won and left."""
from fight import *
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
cls = sys.argv[2] if len(sys.argv) > 2 else 'WARRIOR'

def body(g, fails):
    g.newgame(cls, seed); g.ask('lvl 26'); g.ask('hp 8000'); g.ask('wep 6'); g.goto(15); f = Fighter(g, 5); w = g.w
    f.check('arrival'); g.debug('map'); st = f.check('mapped'); W = w.level['w']; pyl = [m['pos'] for m in st['mobs'] if m['cls'] == 'Pylon']
    phases = []; last = None; idle = 0
    while True:
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        dm = [m for m in st['mobs'] if m['cls'] == 'DM300']; ps = [m for m in st['mobs'] if m['cls'] == 'Pylon']
        now = (st['locked'], len(ps), bool(dm and dm[0]['invuln']))
        if now != last: last = now; phases.append(now); st = f.check('phase %s' % (now,))
        if not st['locked'] and phases[0] != now and not dm: break
        live = [p for p in ps if p['align'] == 'ENEMY']
        t = min(live, key=lambda p: f.dist(p['pos'], f.pos()))['pos'] if live else dm[0]['pos'] if dm else min(pyl, key=lambda p: f.dist(p, f.pos()))
        b = f.pos()
        if f.dist(b, t) > 1:
            # walks round water and wires that carry energy
            hot = [c for x in st['blobs'] if x['cls'] == 'PylonEnergy' for c in x['cells']]
            d = f.ways(b, hot); near = [c for c in d if f.dist(c, t) == 1]
            if not near: d = f.ways(b); near = [c for c in d if f.dist(c, t) <= 1] or list(d)
            to = min(near, key=lambda c: (f.dist(c, t), d[c]))
            # one step of the way, as the shortest way of the game may lead through the energy
            back = {to}; c = to
            while d[c] > 1: c = min((n for n in (c + dx + dy for dy in (-W, 0, W) for dx in (-1, 0, 1)) if n in d), key=lambda n: d[n])
            f.turn(lambda: g.cell(c))
        else: f.turn(lambda: f.attack(dict(cell=t)))
        idle = idle + 1 if f.pos() == b and f.dist(b, t) > 1 else 0
        if idle > 5: f.turn(lambda: g.action('wait')); g.cell(t); f.settle(); idle = 0
    f.settle(); st = f.check('won')
    print('phases', phases, 'turns', f.turns, 'turns with marks compared', f.marked[True], 'blobs', dict(f.blobs), 'warned', len(w.warned), 'exit', st['exit'], w.level)
    if len([p for p in phases if p[2]]) < 2: fails.append('not both charges')
    if not f.marked[True]: fails.append('no falling rocks were marked')
    if not f.blobs['PylonEnergy']: fails.append('no energy compared')
    if not any('rocks' in x[1] for x in w.sounds): fails.append('no sound of rocks')
    leave(g, f, fails, st, 16)
def leave(g, f, fails, st, depth):
    w = g.w; start = w.level['depth']
    for i in range(80):
        if w.level['depth'] != start: break
        n = w.serial; f.toward(st['exit']) if f.pos() != st['exit'] else f.turn(lambda: g.cell(st['exit']))
        if w.scene == 'InterlevelScene': g.enter(n)
    if w.level['depth'] != depth: fails.append('did not leave: at %s, exit %s' % (f.pos(), st['exit']))
    f.check('next floor'); print('log', [x[1] for x in w.log][-16:], collections.Counter(e[1] for e in w.events))
if __name__ == '__main__': run('dm300', body)
