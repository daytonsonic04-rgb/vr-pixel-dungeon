# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""From floor 26 with the Amulet still lying there (a save by prepare.py) to both endings. FAILS IF client and game differ on floor 26 before or after the
pickup or on any floor of the ascent; the AmuletScene, the question about the ascent, the SurfaceScene or the rankings are not reached or not shown;
or a button does not answer the pointer. usage: ending.py win|ascend"""
from fight import *
from bag import useitem
which = sys.argv[1] if len(sys.argv) > 1 else 'win'
AMULET = 12 * 16 + 8

def button(g, text, scene=None, seconds=20):
    end = time.time() + seconds
    while time.time() < end:
        if g.clicktext(text, window=scene is None):
            for _ in range(20):
                g.pump(6)
                if scene is None and not g.window() or scene and g.w.scene == scene: return True
        g.pump(10)
    return False

def body(g, fails):
    w = g.w; n = w.serial; g.debug('load 1'); g.enter(n); f = Fighter(g, 4); f.deadline = time.time() + 900; f.answers = ['continue!']
    g.ask('hp 3000'); st = f.check('floor 26'); print('start', w.level, st['hero']['pos'], [h for h in st['heaps']], 'customs', [c['cls'] for c in st['customs']])
    f.walk(17 * 16 + 8); f.check('before the amulet'); f.walk(AMULET); g.pump(10)
    if w.scene == 'GameScene' and not any(i[0] == 'Amulet' for i in g.ask('state').get('items', [['Amulet']])): g.pickup(); g.pump(10)
    g.wait(lambda: w.scene == 'AmuletScene', 30, 'the AmuletScene'); g.pump(120)
    print('AmuletScene', w.regions, 'music', w.music, [b[:4] for b in g.ask('ui')['buttons']], 'ui frame', w.ticks - w.uiframe, 'ticks ago')
    if [r[6] for r in w.regions] != ['AmuletScene']: fails.append('regions of the AmuletScene %s' % w.regions)
    if w.uiframe < w.ticks - 100: fails.append('the picture of the AmuletScene stands still')
    n = w.serial
    if not button(g, 'not done', 'InterlevelScene', 5) and w.scene == 'AmuletScene':
        b = g.ask('ui')['buttons']; print('buttons', b); g.click(b[1][2], b[1][3])
    g.enter(n); st = f.check('with the amulet')
    if not any(i[0] == 'Amulet' for i in st['items']): fails.append('no amulet')
    if not w.hints.get('amulet'): fails.append('the amulet is not told')
    if which == 'win':
        # through the bag, as the player does it
        done = useitem(g, 'amulet of yendor', 'end'); f.settle() if w.scene == 'GameScene' and not done else 0
        if not done: fails.append('no way to end the game through the bag')
        g.wait(lambda: w.scene == 'AmuletScene', 20, 'the AmuletScene'); g.pump(90); b = g.ask('ui')['buttons']; print('buttons', b)
        g.click(b[0][2], b[0][3]); g.wait(lambda: w.scene == 'RankingsScene', 30, 'the rankings'); g.pump(60)
        print('RankingsScene', w.regions, 'events', [e[1] for e in w.events][-6:]); g.action('back'); g.pump(60); print('then', w.scene)
        if os.path.getsize(g.dir + '/data/game1/game.dat') > 1: fails.append('the finished game was not deleted')
        return
    floors = []
    for d in range(26, 0, -1):
        st = f.check('floor %d' % d)
        if 'map' not in st: raise Failure('no floor %d: %s' % (d, w.scene))
        floors.append(w.level['depth'])
        ent = st['entrance']; W = st['w']
        # nobody in the way; the ascent is about the floors, not about its fights
        g.debug('kill all'); f.settle()
        near = [c for c in range(len(st['map'])) if 2 <= f.dist(c, ent) <= 3 and st['flags'][c] & 64 and st['map'][c] in (EMPTY, 14, 20, 9, 2, 29, 32) and c not in [m['pos'] for m in st['mobs']]]
        reach = None
        for c in near:
            st2 = dict(st); st2['hero'] = dict(st['hero'], pos=c); p = f.path(st2, ent)
            if p and len(p) <= 4: reach = c; break
        if reach is not None and d < 26: g.ask('tp %d' % reach); g.pump(10); f.settle()
        n = w.serial; asked = False
        for i in range(60):
            if w.scene != 'GameScene' or w.serial != n: break
            # held by roots a click takes no time (Hero.actTransition), so now and then the turn is passed
            if i % 4 == 3: f.turn(lambda: g.action('wait')); continue
            f.toward(ent) if f.pos() != ent else f.turn(lambda: g.cell(ent)); g.pump(6)
            if w.scene == 'GameScene' and g.window(): pass
        if d == 26 and f.answered: fails.append('asked on floor 26 already')
        if w.scene == 'GameScene' and w.serial == n: raise Failure('cannot leave floor %d: at %s, entrance %s, log %s, windows %s' % (d, f.pos(), ent, w.log[-3:], g.window()))
        if d > 1: g.enter(n)
    print('floors', floors, 'events', collections.Counter(e[1] for e in w.events)); g.wait(lambda: w.scene == 'SurfaceScene', 30, 'the surface'); g.pump(200)
    print('SurfaceScene', w.regions, 'music', w.music, [b[:4] for b in g.ask('ui')['buttons']], 'ui frame', w.ticks - w.uiframe)
    if w.uiframe < w.ticks - 100: fails.append('the picture of the SurfaceScene stands still')
    b = g.ask('ui')['buttons'][-1]; g.click(b[2], b[3]); g.wait(lambda: w.scene == 'RankingsScene', 30, 'the rankings'); g.pump(60); print('RankingsScene', w.regions)
run('ending-' + which, body, save=WORK + '/save26')
