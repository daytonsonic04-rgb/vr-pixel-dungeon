# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Yog-Dzewa, floor 25, with three of the six fists (which ones depends on the seed). FAILS IF client and game differ at any check; a cell that
the beams will strike is not marked while the player decides; the shrinking view is not told; a phase shows no boss bar; or it cannot be won,
and the stairs to floor 26 not be taken, by input alone."""
from fight import *
from dm300 import leave
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
cls = sys.argv[2] if len(sys.argv) > 2 else 'WARRIOR'

def body(g, fails):
    g.newgame(cls, seed); g.ask('lvl 30'); g.ask('hp 30000'); g.ask('wep 14'); g.goto(25); f = Fighter(g, 6); w = g.w; f.deadline = time.time() + 1500
    print('this seed has', g.ask('fists')['f'].replace('class com.shatteredpixel.shatteredpixeldungeon.actors.mobs.YogFist$', ''), flush=True)
    if '--list' in sys.argv: return
    st = f.check('arrival'); W = st['w']; exit = st['exit']; yogpos = exit + 3 * W; fists = []; views = []; lure = 0; music = []; pend = collections.Counter()
    while True:
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        if st['heroView'] not in views: views.append(st['heroView']); f.check('view %d' % st['heroView'])
        if w.music not in music: music.append(w.music)
        yog = [m for m in st['mobs'] if m['cls'] == 'YogDzewa']; fs = [m for m in st['mobs'] if m['cls'].endswith('Fist')]
        for x in fs:
            if x['cls'] not in fists: fists.append(x['cls']); f.check('fist ' + x['cls'])
        if not yog:
            if views and st['map'][exit] == 7 or w.terrain[exit] == 8: break
            if st['locked'] is False and fists: break
            f.toward(yogpos + W); continue
        me = f.pos(); adj = [e for e in f.enemies() if f.dist(e['cell'], me) == 1 and e['cls'] not in ('YogDzewa',) and not e['cls'].endswith('Fist')]
        if fs:
            x = min(fs, key=lambda m: f.dist(m['pos'], me)); pend[x['cls']] += 1
            if f.turns % 25 == 0: print('  turn', f.turns, 'at', f.xy(me), 'hp', w.p['hp'], x['cls'], x['hp'], 'at', f.xy(x['pos']), 'eye', f.xy(yogpos), x['state'], x['visible'], flush=True)
            if x['invuln'] or f.dist(x['pos'], yogpos) <= 4:
                # shows himself, then draws it away from Yog
                far = [c for c in f.ways(me) if 6 <= f.dist(c, yogpos) <= 9] or [me]
                if adj and f.turns % 3: f.turn(lambda: f.attack(adj[0])); continue
                if pend[x['cls']] % 40 <= 8 and (f.dist(me, yogpos) < 6 or f.dist(me, yogpos) > 9): f.toward(min(far, key=lambda c: f.dist(c, me)))
                elif adj: f.turn(lambda: f.attack(adj[0]))
                # the dark one shoots every turn and stays where it is: out of its sight it follows
                elif 8 < pend[x['cls']] % 40 <= 30: ways = [c for c in f.ways(me) if f.dist(c, yogpos) >= 11 and f.dist(c, x['pos']) >= 7]; f.toward(min(ways, key=lambda c: f.dist(c, me))) if ways else f.turn(lambda: g.action('wait'))
                elif pend[x['cls']] % 40 > 30: f.toward(yogpos + W)
                else: f.turn(lambda: g.action('wait'))
            elif x['visible']: f.turn(lambda: f.attack(dict(cell=x['pos']))) if f.dist(me, x['pos']) <= 1 else f.toward(x['pos'])
            else: f.toward(x['pos'])
        elif f.dist(me, yogpos) <= 1: f.turn(lambda: f.attack(dict(cell=yogpos)))
        elif adj and f.turns % 2: f.turn(lambda: f.attack(adj[0]))
        else: f.toward(yogpos)
    f.settle(); g.pump(60); st = f.check('won')
    print('fists', fists, 'views', views, 'turns', f.turns, 'marks', dict(f.marked), 'music', music, 'blobs', dict(f.blobs), w.level, 'exit', st['exit'])
    if len(fists) != 3: fails.append('fists %s' % fists)
    if not f.marked[True]: fails.append('no beams were marked')
    if min(views) > 2: fails.append('the view did not shrink: %s' % views)
    leave(g, f, fails, st, 26)
if __name__ == '__main__': run('yog-' + seed, body)
