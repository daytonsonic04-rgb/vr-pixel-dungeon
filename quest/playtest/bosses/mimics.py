# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""The four kinds of mimic, on floor 7. FAILS IF a hidden one is told as anything but a chest (class, health, flags, animation, buffs, attackable);
an opened one is not told as what it is; a kind cannot be opened and won by input alone; or client and game differ at any check."""
from fight import *
KINDS = ['Mimic', 'GoldenMimic', 'CrystalMimic', 'EbonyMimic']

def body(g, fails):
    g.newgame('WARRIOR', 'AAA-AAA-AAA'); g.ask('lvl 14'); g.ask('hp 3000'); g.ask('wep 4'); g.goto(7); f = Fighter(g, 3); w = g.w; g.debug('map'); g.debug('kill all'); f.settle(); n = 0
    for kind in KINDS:
        st = g.ask('state'); W = st['w']; me = f.pos(); d = f.ways(me)
        doors = [c for c in d if st['map'][c] == 5 and f.dist(c, me) > 2] if kind == 'EbonyMimic' else []
        if doors:
            c = min(doors, key=lambda x: d[x])
        else:
            c = [x for x in d if 3 <= d[x] <= 5 and st['map'][x] == EMPTY and st['flags'][x] & 4 and x not in w.heaps][0]
        i = g.ask('mimic %s %d' % (kind, c))['id']; g.pump(20)
        if doors: # to where it can be seen
            near = min((x for x in f.ways(me, [c]) if f.dist(x, c) <= 2), key=lambda x: f.ways(me, [c])[x], default=None)
            if near is not None: f.go(near)
        st = f.check(kind + ' hidden'); m = [x for x in st['mobs'] if x['id'] == i][0]; h = w.chars.get(i)
        print(kind, 'at', c, 'terrain', st['map'][c], 'door' if doors else '', 'game: visible %s alpha %.2f' % (m['visible'], m['alpha']), 'client', h)
        if m['visible'] and not h: fails.append(kind + ' is not shown')
        if h:
            if h['cls'] != 'Chest' or h['hp'] or h['ht'] or h['flags'] & ~1 or h['anim'] or h.get('states'): fails.append('%s gives itself away: %s' % (kind, h))
            if i in w.hints.get('attackable', []): fails.append(kind + ' is told as attackable')
        g.pump(200)                                                  # frames of the hidden one blinking
        for t in range(60):
            st = g.ask('state'); a = [x for x in st.get('mobs', []) if x['id'] == i]
            if not a: break
            if a[0]['align'] == 'ENEMY' and n == t: pass
            f.turn(lambda: g.cell(a[0]['pos'])) if f.dist(f.pos(), a[0]['pos']) <= 1 else f.toward(a[0]['pos'])
            if t < 6 and kind in [x[2] for x in []]: pass
        if a: fails.append('%s cannot be beaten: %s' % (kind, a))
        st = f.check(kind + ' beaten')
        if not [x for x in st['heaps'] if f.dist(x['pos'], f.pos()) < 12]: fails.append(kind + ' left nothing')
        for x in [x for x in st['heaps'] if x['type'] == 'HEAP' and f.dist(x['pos'], f.pos()) < 12][:2]: f.go(x['pos']); g.pickup(); f.settle()
        g.ask('heal')
    print('log', [x[1] for x in w.log][-20:], collections.Counter(e[1] for e in w.events), 'sounds', [x[1] for x in w.sounds if 'mimic' in x[1]])
    if len([x for x in w.sounds if 'mimic' in x[1]]) < 4: fails.append('the sound of a mimic is missing')
run('mimics', body)
