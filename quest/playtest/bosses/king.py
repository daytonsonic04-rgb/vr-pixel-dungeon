# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""The Dwarf King, floor 20, three phases. FAILS IF client and game differ at any check; a pedestal that is about to bring somebody shows nothing;
his shield is not told; or it cannot be won, the crown not be taken, and the floor not be left."""
from fight import *
from dm300 import leave
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
cls = sys.argv[2] if len(sys.argv) > 2 else 'WARRIOR'

def body(g, fails):
    g.newgame(cls, seed); g.ask('lvl 30'); g.ask('hp 9000'); g.ask('wep 10'); g.goto(20); f = Fighter(g, 6); w = g.w
    f.check('arrival'); W = 15; ped = [7 + dx + (31 + dy) * W for dx in (-3, 3) for dy in (-3, 3)]; kinds = set(); phases = []
    shown = [0, 0]; f.walk(7 + 38 * W)
    for _ in range(40):
        if g.ask('state').get('locked'): break
        f.toward(7 + 33 * W)
    last = None
    while True:
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        k = [m for m in st['mobs'] if m['cls'] == 'DwarfKing']
        if not k: break
        k = k[0]; ph = 2 if k['invuln'] else 3 if phases and phases[-1] in (2, 3) else 1
        if ph not in phases: phases.append(ph); f.check('phase %d' % ph)
        c = w.chars.get(k['id'])
        if ph == 2 and k['shield'] and c and w.p['ready'] and c['shield'] == 0: fails.append('the shield is not told')
        n = k['buffs'].count('Summoning')
        if n and f.turns % 4 == 0:
            w.cover.clear(); g.pump(40); lit = len([p for p in ped if p in w.cover[5]]); shown[1] += 1; shown[0] += lit >= n
            if lit < n: print('summoning', n, 'lit', lit)
        kinds |= {m['cls'] for m in st['mobs']}
        es = [e for e in f.enemies() if e['cls'] != 'DwarfKing' or ph != 2]
        if es:
            e = min(es, key=lambda x: (x['cls'] == 'DwarfKing' if ph == 2 else x['cls'] != 'DwarfKing', f.dist(x['cell'], f.pos())))
            f.turn(lambda: f.attack(e))
        else: f.turn(lambda: g.action('wait'))
    f.settle(); st = f.check('won'); crown = [h for h in st['heaps'] if h['item'] == 'KingsCrown']
    if crown: f.walk(crown[0]['pos']); g.pickup(); f.settle(); g.pump(40)
    if not any(i[0] == 'KingsCrown' for i in g.ask('state')['items']): fails.append('no crown')
    print('phases', phases, 'turns', f.turns, kinds, 'summons shown', shown, 'level', w.level, 'exit', st['exit'], 'blobs', dict(f.blobs))
    if phases != [1, 2, 3]: fails.append('phases %s' % phases)
    if shown[0] < shown[1] or not shown[1]: fails.append('summoning is not shown: %s' % shown)
    leave(g, f, fails, st, 21)
if __name__ == '__main__': run('king', body)
