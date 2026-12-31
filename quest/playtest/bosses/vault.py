# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""The Imp's quest from his words to the reward. FAILS IF client and game differ at any check on the floor above or in the vault; a cell that a laser, a sentry or
the elemental is about to strike is not marked while the player decides, or a scanned cell shows nothing; or the talk, the way in, the token door, the
fight with the elemental, the statue or the way out by the crystal do not work by input alone. usage: vault.py [seed]"""
from fight import *
from bag import useitem
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'

def beside(f, st, cell, lo=1, hi=1):
    taken = {m['pos'] for m in st['mobs']} | {h['pos'] for h in st['heaps']}
    c = [x for x in range(len(st['map'])) if lo <= f.dist(x, cell) <= hi and st['flags'][x] & 64 and x not in taken and st['map'][x] not in (5, 7, 8)]
    return min(c, key=lambda x: f.dist(x, cell)) if c else None

def body(g, fails):
    w = g.w; g.newgame('WARRIOR', seed); g.ask('lvl 24'); f = Fighter(g, 5); f.deadline = time.time() + 560
    for d in (17, 18, 19):
        g.goto(d); st = g.ask('state'); imp = [m for m in st['mobs'] if m['cls'] == 'Imp']
        if imp: break
    if not imp: raise Failure('no imp')
    g.debug('map'); g.debug('kill all'); f.settle(); st = g.ask('state'); b = imp[0]['pos']; before = sorted(i[0] for i in st['items'])
    g.ask('tp %d' % beside(f, st, b)); g.pump(10); f.settle(); st = f.check('the imp')
    said = 0; g.cell(b); g.pump(30)
    while g.ask('ui')['windows'] and said < 6: said += 1; g.action('back'); g.pump(20)
    f.settle(); down = [t for t in st['transitions'] if t[0] == 'BRANCH_EXIT'][0][1]; n = w.serial; f.answers = ['descend into the vault']
    for _ in range(30):
        if w.serial != n: break
        f.toward(down) if f.pos() != down else f.turn(lambda: g.cell(down))
        if w.scene != 'GameScene': g.enter(n)
    if w.level['cls'] != 'VaultLevel': raise Failure('not in the vault: talk %d, at %s, way %s, answered %s' % (said, f.pos(), down, f.answered))
    f.answers = []; g.ask('arm 8'); g.ask('hp 3000'); st = f.check('in the vault'); print('vault', w.level, 'customs', collections.Counter(c['cls'] for c in w.customs.values()), collections.Counter(m['cls'] for m in st['mobs']))
    g.debug('map'); st = f.check('mapped'); told = collections.Counter(); done = collections.Counter()
    for m in st['mobs']:
        k = m['cls']
        if k.startswith('VaultToken') or done[k] >= (9 if k in ('VaultLaser', 'VaultSentry') else 1): continue
        c = beside(f, g.ask('state'), m['pos'], 2, 4)
        if c is None: continue
        done[k] += 1; g.ask('tp %d' % c); g.pump(10); f.settle()
        for i in range(5): f.turn(lambda: g.action('wait'))
        f.check('beside ' + k); g.ask('hp 3000')
        for v in w.visuals: told[LAYERS[v.layer]] += 1
        if k not in ('VaultLaser', 'VaultSentry'):
            for _ in range(40):
                x = [y for y in g.ask('state').get('mobs', []) if y['id'] == m['id']]
                if not x: break
                f.turn(lambda: f.attack(dict(cell=x[0]['pos']))) if f.dist(f.pos(), x[0]['pos']) <= 1 else f.toward(x[0]['pos'])
            f.settle(); g.ask('hp 3000')
    print('visited', dict(done), 'marks', dict(f.marked), 'pictures', dict(told), 'seen layers', {LAYERS[k]: v for k, v in w.seen_layer.items() if 'Cells' in LAYERS[k]})
    if done['VaultLaser'] + done['VaultSentry'] == 0: fails.append('neither laser nor sentry here')
    # the door that wants tokens
    door = [m for m in g.ask('state')['mobs'] if m['cls'] == 'VaultTokenDoor']
    if door:
        g.debug('give DwarfToken 10'); f.settle(); c = beside(f, g.ask('state'), door[0]['pos']); g.ask('tp %d' % c); g.pump(10); f.settle(); f.check('token door')
        g.cell(door[0]['pos']); g.pump(30); print('door window', [r[6] for r in g.window()], [x[1] for x in g.ask('ui')['buttons'] if x[5]])
        bs = [x for x in g.ask('ui')['buttons'] if x[5] and x[1]]
        if bs: g.click(bs[0][2], bs[0][3]); g.pump(40)
        f.settle(); f.check('token door opened')
        if any(m['cls'] == 'VaultTokenDoor' for m in g.ask('state')['mobs']): fails.append('the token door does not open')
    # the last room
    st = g.ask('state'); W = st['w']; statue = [h for h in st['heaps'] if h['item'] == 'ImpStatue'][0]['pos']
    locked = [c for c in range(len(st['map'])) if st['map'][c] == 10 and f.dist(c, statue) <= 4][0]; (a, b), (u, v) = f.xy(locked), f.xy(statue)
    dx, dy = (a > u) - (a < u), (b > v) - (b < v)
    if abs(a - u) > abs(b - v): dy = 0
    else: dx = 0
    f.marked.clear(); g.ask('tp %d' % (locked + 8 * (dx + dy * W))); g.pump(20); f.settle(); f.check('the last room'); f.every = 4
    for _ in range(12):
        if f.enemies('VaultBossElemental'): break
        f.toward(locked + 2 * (dx + dy * W))
    f.check('the elemental'); forms = set()
    for _ in range(260):
        st = g.ask('state')
        if 'mobs' not in st: g.pump(5); continue
        x = [m for m in st['mobs'] if m['cls'] == 'VaultBossElemental']
        if not x: break
        c = w.chars.get(x[0]['id']); c and forms.add(c.get('tex'))
        f.turn(lambda: f.attack(dict(cell=x[0]['pos']))) if f.dist(f.pos(), x[0]['pos']) <= 1 else f.toward(x[0]['pos'])
    if x: fails.append('the elemental was not beaten: %s' % x)
    f.settle(); st = f.check('beaten'); print('turns', f.turns, 'marks', dict(f.marked), 'blobs', dict(f.blobs))
    f.walk(statue); g.pickup(); f.settle(); st = f.check('the statue')
    if not any(i[0] == 'ImpStatue' for i in st['items']): fails.append('no statue: at %s, statue %s' % (f.pos(), statue))
    n = w.serial; ok = useitem(g, 'escape crystal', 'use'); print('crystal', ok, [r[6] for r in g.window()])
    for text in ('leave the vault',): print('leaves', g.clicktext(text)); g.pump(30)
    print('choice', w.regions[-2:], 'choosing', w.hints.get('choosing')); u = g.ask('ui')['buttons']
    # any thing that may be chosen
    area = [r for r in w.regions if r[0] in (7, 8)][-1]; print('texts', [str(t)[:60] for t in g.ask('ui')['texts']][:8])
    slots = [x for x in u if x[4] and 'Slot' in x[0] and area[2] <= x[2] < area[2] + area[4] and area[3] <= x[3] < area[3] + area[5]]; print('slots', [x[:4] for x in slots])
    for x in slots:
        g.click(x[2], x[3]); g.pump(20)
        if g.ask('ui')['windows']: break
    print('sure?', g.ask('ui')['windows'], g.clicktext('leave the vault')); g.pump(30)
    for _ in range(5):
        if w.serial != n: break
        print('  windows', [r[6] for r in g.window()], [x[1] for x in g.ask('ui')['buttons'] if x[5]][:6], w.scene); g.pump(60)
    g.enter(n) if w.serial == n else g.pump(60); f.settle(); st = f.check('back'); after = sorted(i[0] for i in st['items']); print('floor', w.level['depth'], w.level['branch'], 'before', before, 'after', after)
    if w.level['branch'] != 0: fails.append('still in the vault')
    if [i for i in before if i not in after]: fails.append('things are gone: %s' % [i for i in before if i not in after])
    print('log', [x[1] for x in w.log][-20:], collections.Counter(e[1] for e in w.events))
run('vault', body)
