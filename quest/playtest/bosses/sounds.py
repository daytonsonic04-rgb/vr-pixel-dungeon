# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""The events that the client feels. FAILS IF with the sound effects switched off in the settings a miss is no longer told as "heroMiss" or a slain boss no
longer as "bossSlain", or they are not told with them on (which would mean that this
test shows nothing), or a rat beaten in the duelist's Challenge is told as "bossSlain"."""
from fight import *
def body(g, fails):
    w = g.w
    for sound in ('on', 'off'):
        g.ask('sound ' + sound); g.newgame('WARRIOR', 'AAA-AAA-AAA'); g.ask('hp 5000'); f = Fighter(g, 1000); n = len(w.events)
        g.debug('kill all'); f.settle(); c = [x for x in f.ways(f.pos()) if f.dist(x, f.pos()) == 1][0]; g.debug('spawn Monk %d' % c); f.settle()
        for _ in range(25):
            e = f.enemies('Monk')
            if not e: break
            f.turn(lambda: f.attack(e[0])) if f.dist(f.pos(), e[0]['cell']) == 1 else f.toward(e[0]['cell'])
        a = collections.Counter(x[1] for x in w.events[n:]); hurt = e[0]['hp'] if e else 0
        g.debug('kill all'); f.settle(); c = [x for x in f.ways(f.pos()) if f.dist(x, f.pos()) == 2][0]; g.debug('spawn Goo %d' % c); f.settle(); n = len(w.events); g.debug('kill all'); g.pump(60)
        slain = [x[1] for x in w.events[n:]].count('bossSlain'); print('sound', sound, 'hits', a['heroHit'], 'misses', a['heroMiss'], 'monk has', hurt, 'bossSlain', slain, 'banner', [r[6] for r in w.regions if r[0] == 10])
        if not a['heroMiss']: fails.append('sound %s: 25 blows at a monk and never a miss' % sound)
        if not slain: fails.append('sound %s: a slain boss is not told' % sound)
    g.ask('sound on'); g.newgame('DUELIST', 'AAA-AAA-AAA'); g.ask('hp 5000'); f = Fighter(g, 1000); g.debug('kill all'); f.settle()
    c = [x for x in f.ways(f.pos()) if f.dist(x, f.pos()) == 2][0]; g.debug('spawn Rat %d' % c); g.pump(4); g.ask('duel %d' % c); n = len(w.events); g.debug('kill all'); g.pump(60)
    a = collections.Counter(x[1] for x in w.events[n:]); print('duel with a rat', dict(a), 'rats left', len(f.enemies('Rat')), 'banner', [r[6] for r in w.regions if r[0] == 10])
    if a['bossSlain']: fails.append('a rat beaten in a duel is told as a slain boss')
run('sounds', body)
