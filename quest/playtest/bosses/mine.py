# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""The blacksmith's quest from his words to the reward. usage: mine.py crystal|gnoll. FAILS IF client and game differ at any check on the floor above, in the
mine or in the fight with the CrystalSpire or the GnollGeomancer; cells about to be struck are not marked while the player decides; the talk, the pickaxe,
digging, the way down and back do not work by input alone; or the boss cannot be beaten."""
from fight import *
which = sys.argv[1] if len(sys.argv) > 1 else 'crystal'
ENTER = ["i'm ready"]
BOSS = dict(crystal='CrystalSpire', gnoll='GnollGeomancer')[which]

def beside(f, st, cell, lo=1, hi=1):
    taken = {m['pos'] for m in st['mobs']} | {h['pos'] for h in st['heaps']} | {t[0] for t in st['traps']}
    c = [x for x in range(len(st['map'])) if lo <= f.dist(x, cell) <= hi and st['flags'][x] & 64 and x not in taken and st['map'][x] not in (5, 7, 8)]
    return min(c, key=lambda x: f.dist(x, cell)) if c else None

def body(g, fails):
    w = g.w; g.newgame('WARRIOR', 'AAA-AAA-AAA'); g.ask('lvl 18'); g.ask('hp 3000'); g.ask('wep 6'); f = Fighter(g, 5); f.deadline = time.time() + 540
    for d in (12, 13, 14):
        g.goto(d); st = g.ask('state'); smith = [m for m in st['mobs'] if m['cls'] == 'Blacksmith']
        if smith: break
    if not smith: raise Failure('no blacksmith')
    g.ask('set actors.mobs.npcs.Blacksmith$Quest type %d' % (1 if which == 'crystal' else 2)); g.debug('map'); g.debug('kill all'); f.settle()
    st = g.ask('state'); b = smith[0]['pos']; g.ask('tp %d' % beside(f, st, b)); g.pump(10); f.settle(); st = f.check('the smith')
    said = 0
    g.cell(b); g.pump(30)
    while g.ask('ui')['windows'] and said < 6: said += 1; g.action('back'); g.pump(20)
    f.settle(); st = f.check('after the talk'); pick = any(i[0] == 'Pickaxe' for i in st['items']); print('windows of the talk', said, 'pickaxe', pick)
    if said < 2 or not pick: fails.append('the talk: %s windows, pickaxe %s' % (said, pick))
    down = [t for t in st['transitions'] if t[0] == 'BRANCH_EXIT'][0][1]; n = w.serial
    f.answers = ENTER
    print('way down', down, 'terrain', w.terrain[down], 'customs', [c['cls'] for c in w.customs.values()])
    g.ask('tp %d' % beside(f, st, down, 1, 2)) if f.dist(f.pos(), down) > 6 else 0; g.pump(10)
    for _ in range(40):
        if w.serial != n: break
        if f.pos() == down: f.turn(lambda: g.cell(down))
        else: f.toward(down)
        if w.scene != 'GameScene': g.enter(n)
    if w.level['branch'] != 1: raise Failure('not in the mine: %s at %s, way %s' % (w.level, f.pos(), down))
    st = f.check('in the mine'); print('mine', w.level, 'customs', [c['cls'] for c in w.customs.values()], collections.Counter(m['cls'] for m in st['mobs']))
    g.debug('map'); st = f.check('mapped')
    # digs gold
    W = st['w']; gold = [c for c in range(len(st['map'])) if st['map'][c] == 12 and beside(f, st, c) is not None and 0 < c % W < W - 1 and W < c < len(st['map']) - W][:2]
    for c in gold:
        g.ask('tp %d' % beside(f, g.ask('state'), c)); g.pump(10); f.settle()
        for _ in range(6):
            if w.terrain[c] != 12: break
            f.turn(lambda: g.cell(c))
        f.check('dug'); print('gold at', c, 'terrain now', w.terrain[c])
        if w.terrain[c] == 12: fails.append('digging does nothing')
        h = [x for x in g.ask('state')['heaps'] if x['pos'] == c]
        if h: f.walk(c, 5); g.pickup(); f.settle()
    st = g.ask('state'); boss = [m for m in st['mobs'] if m['cls'] == BOSS][0]; seen = collections.Counter()
    if which == 'gnoll':
        # a guard lives as long as his sapper does; and the geomancer is safe as long as he has one
        for kind in ('GnollSapper', 'GnollGuard'):
            for m in [m for m in st['mobs'] if m['cls'] == kind]:
                c = beside(f, g.ask('state'), m['pos'], 3, 5) or beside(f, g.ask('state'), m['pos'], 1, 6)
                if c is None: continue
                g.ask('tp %d' % c); g.pump(10); f.settle(); f.check(kind)
                for _ in range(45):
                    x = [y for y in g.ask('state').get('mobs', []) if y['id'] == m['id']]
                    if not x: break
                    f.turn(lambda: f.attack(dict(cell=x[0]['pos']))) if f.dist(f.pos(), x[0]['pos']) <= 1 else f.toward(x[0]['pos'])
                seen[kind] += not x
        print('beaten', dict(seen))
    f.targeted = 0; f.marked.clear(); at = beside(f, g.ask('state'), boss['pos'], 1, 3); g.ask('tp %d' % at); g.pump(10); f.settle(); st = f.check('the boss'); f.every = 4; stuck = 0
    for _ in range(300):
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        x = [m for m in st['mobs'] if m['cls'] == BOSS]
        if not x: break
        near = [e for e in f.enemies() if f.dist(e['cell'], f.pos()) == 1 and e['cls'] != BOSS]
        p = f.pos()
        if near and f.turns % 3: f.turn(lambda: f.attack(near[0]))
        elif f.dist(p, x[0]['pos']) == 1: f.turn(lambda: g.cell(x[0]['pos'])); stuck = 0
        else:
            way = f.path(st, x[0]['pos'])
            if way: f.toward(x[0]['pos'])
            else:
                # digs its way through crystal, boulders and rock
                (a, b_), (u, v) = f.xy(p), f.xy(x[0]['pos']); c = p + (u > a) - (u < a) + W * ((v > b_) - (v < b_)); f.turn(lambda: g.cell(c))
            stuck += f.pos() == p
            if stuck > 25: c = beside(f, st, x[0]['pos'], 1, 3); stuck = 0; c is not None and g.ask('tp %d' % c); g.pump(10); f.settle()
    if x: fails.append('%s was not beaten: %s' % (BOSS, x))
    f.settle(); st = f.check('beaten'); print('turns', f.turns, 'marks', dict(f.marked), 'blobs', dict(f.blobs), 'beaten told', g.ask('static actors.mobs.npcs.Blacksmith$Quest bossBeaten'))
    if not f.marked[True]: fails.append('nothing was ever marked')
    g.debug('kill all'); f.settle(); st = g.ask('state')
    up = [t for t in st['transitions'] if t[0] == 'BRANCH_ENTRANCE'][0][1]; c = beside(f, st, up, 1, 3); g.ask('tp %d' % c); g.pump(10); f.settle(); f.answers = ["i'm done"]; n = w.serial
    for _ in range(40):
        if w.serial != n: break
        f.toward(up) if f.pos() != up else f.turn(lambda: g.cell(up))
        if w.scene != 'GameScene': g.enter(n)
    if w.level['branch'] != 0: fails.append('did not leave the mine: %s, %s' % (f.pos(), up))
    st = f.check('back'); print('answered', f.answered, 'log', [x[1] for x in w.log][-20:], collections.Counter(e[1] for e in w.events))
    b = [m for m in st['mobs'] if m['cls'] == 'Blacksmith'][0]['pos']; f.answers = []; g.ask('tp %d' % beside(f, st, b)); g.pump(10); f.settle(); g.cell(b); g.pump(40)
    print('reward window', g.window(), [t for t in g.ask('ui')['buttons'] if t[5]][:8])
    if not any('Blacksmith' in r[6] for r in g.window()): fails.append('no window of rewards')
    g.closewindows()
run('mine-' + which, body)
