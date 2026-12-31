#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Dying by the claws of a real mob, the buttons after it, and both kinds of Ankh, also with the host killed while a window waits.
# FAILS IF: the game over buttons are in no region or do not work; the dead hero's game can be continued, or is not in the
#   rankings; the client is left without a button; with an Ankh: the window does not come, one of its controls cannot be used,
#   back closes it for good, it is gone after a kill or reconnection, the chosen items are not kept, the hero does not stand up
#   and walk; with a blessed one he does not stand up at once; or the host reports an exception.
# usage: t_death.py [plain] [menu] [ankh] [killed] [blessed]
import sys
from saves import *

base = os.path.join(WORK, 'data-death-base')
if not os.path.exists(base): first(base)


def arrive(name):
    d = os.path.join(WORK, 'data-death-' + name); shutil.rmtree(d, ignore_errors=True); shutil.copytree(base, d)
    h, c = boot(d); c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); return d, h, c


def die(h, c):
    w = c.level['w']; p = c.player['cell']; free = [p + o for o in (1, -1, w, -w, w + 1, w - 1, -w + 1, -w - 1) if c.cells.get(p + o, (0, 0))[1] & 64 and p + o != c.level['entrance']]
    for x in free[:3]: c.cmd('spawn GnollGuard %d' % x)
    end = time.time() + 90
    while c.player['hp'] > 0 and time.time() < end and not h.ui()['windows']:
        if c.player['ready']: c.tap('wait')
        c.tick(6)
    c.tick(30)


def shown(c): return [(r['kind'], r['cls'], r['r']) for r in c.regions if r['kind'] not in ('status', 'toolbar', 'menu', 'log', 'inventory')]


def plain():
    d, h, c = arrive('plain'); c.tick(5); pause(c); c.lifecycle(1); die(h, c); time.sleep(3); c.tick(5); c.png(WORK + '/death-over.png')
    print('dead:', h.game()['hero']['alive'], shown(c), [(i['text'], i['r'], i['by'], i['alpha']) for i in usable(h.ui()) if i['text']])
    print('files', os.listdir(d + '/game1') if os.path.exists(d + '/game1') else 'none')
    c.close(); c = h.connect(); c.until('scene and regions', lambda: c.scene and c.regions); c.tick(10)
    press(h, c, 'new game'); c.until('heroes', lambda: c.scene == 'HeroSelectScene'); c.tick(10)
    press(h, c, '^start'); ready(c); g = h.game(); print('the next game: slot', g['slot'], 'hp', g['hero']['hp']); check(g['hero']['hp'] == 20, 'not a new hero')
    c.cmd('scene RankingsScene'); c.until('rankings', lambda: c.scene == 'RankingsScene'); c.tick(5); r = [i['text'] for i in usable(h.ui()) if 'Record' in i['cls']]; print('rankings', r); check(len(r) == 1, 'the death is not ranked once')
    return h


def menu():
    d, h, c = arrive('menu'); die(h, c); time.sleep(3); h.kill()
    h, c = boot(d); print('killed on the game over screen, then:', c.scene)
    press(h, c, 'enter'); c.until('next', lambda: c.scene in ('StartScene', 'HeroSelectScene')); c.tick(5); print(c.scene, [i['text'] for i in usable(h.ui()) if i['text']])
    check(c.scene == 'HeroSelectScene', 'the dead hero is still listed')
    c.cmd('newgame WARRIOR'); ready(c); die(h, c); time.sleep(3)
    press(h, c, '^menu$'); c.tick(6); print([i['text'] for i in usable(h.ui())]); c.png(WORK + '/death-menu.png')
    press(h, c, 'rankings'); c.until('rankings', lambda: c.scene == 'RankingsScene'); c.tick(5); check(len([i for i in usable(h.ui()) if 'Record' in i['cls']]) == 2, 'not both deaths are ranked')
    return h


def resurrect(d, h, c):
    c.until('the window', lambda: any('Resurrect' in w['cls'] for w in h.ui()['windows'])); c.tick(10); c.png(WORK + '/death-ankh.png')
    print('ankh:', shown(c), [(i['cls'], i['text'], i['by'], bool(reach(c, i))) for i in usable(h.ui())])
    c.tap('back'); c.tick(5); check(any('Resurrect' in w['cls'] for w in h.ui()['windows']), 'back closes the window for good')
    press(h, c, cls='ItemButton'); c.tick(10); u = h.ui(); print('choosing:', u['windows'], shown(c), c.targeting); c.png(WORK + '/death-choose.png')
    return u


def rise(h, c, keep):
    press(h, c, cls=r'WndResurrect\$3'); c.tick(10); u = h.ui()
    if len(u['windows']) > 1: print('it asks', [i['text'] for i in usable(u)]); press(h, c, '^yes')
    c.until('the floor again', lambda: c.scene == 'InterlevelScene' or c.player['hp'] > 0, 20); ready(c); c.tick(20); g = h.game(); print('stands:', g['hero'], g['depth'])
    check(g['hero']['alive'] and g['hero']['hp'] > 0, 'he is not alive'); p = c.player['cell']
    for o in [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)]:
        c.until('ready', lambda: c.player['ready']); c.step(*o); c.tick(30)
        if c.player['cell'] != p: return
    raise Fail('he cannot walk')


def ankh():
    d, h, c = arrive('ankh'); c.cmd('give Ankh'); c.cmd('give PotionOfHealing 2'); die(h, c); u = resurrect(d, h, c)
    top = u['windows'][-1]['cls']
    if 'Resurrect' in top: raise Fail('nothing to choose from: %s' % u['windows'])
    slots = [i for i in usable(u) if 'Slot' in i['cls'] or 'Button' in i['cls']]; print([(i['cls'], i['text'], i['by']) for i in slots][:12])
    c.tap('back'); c.tick(8); check(any('Resurrect' in w['cls'] for w in h.ui()['windows']), 'after back in the choice the window is gone')
    press(h, c, cls='ItemButton'); c.tick(8); before = len(h.ui()['windows'])
    # the potion: the last thing before the Ankh in the bag
    good = [i for i in usable(h.ui()) if 'InventorySlot' in i['cls'] or 'WndBag' in i['cls']]
    print('to choose from', [(i['cls'], i['r'], i['active']) for i in good])
    for i in good[::-1]:
        x, y, w, hh = i['r']; c.click(x + w / 2, y + hh / 2); c.tick(8)
        if len(h.ui()['windows']) < before: print('chose', i['cls'], i['text']); break
    else: raise Fail('no item can be chosen')
    c.png(WORK + '/death-chosen.png'); rise(h, c, None); kept = h.game()['hero']['kept']; print('kept:', kept)
    check('PotionOfHealing' in kept and 'ClothArmor' in kept and 'WornShortsword' not in kept, 'other items are kept than were chosen: %s' % kept)
    return h


def killed():
    d, h, c = arrive('killed'); c.cmd('give Ankh'); die(h, c); c.until('the window', lambda: any('Resurrect' in w['cls'] for w in h.ui()['windows']))
    c.close(); c = h.connect(); c.until('regions', lambda: c.regions); c.tick(10); print('reconnected:', h.ui()['windows']); check(any('Resurrect' in w['cls'] for w in h.ui()['windows']), 'gone after a reconnection')
    pause(c); h.kill(); h, c = boot(d); print('after a kill:', c.scene); cont0(h, c); print(h.ui()['windows'], shown(c))
    check(any('Resurrect' in w['cls'] for w in h.ui()['windows']), 'gone after a kill: %s' % h.ui()['texts'][-3:]); rise(h, c, None); return h


def cont0(h, c):
    press(h, c, 'enter'); c.until('games', lambda: c.scene == 'StartScene'); press(h, c, cls='SaveSlotButton'); press(h, c, '^continue'); c.until('dungeon', lambda: c.scene == 'GameScene', 30); c.tick(30)


def blessed():
    d, h, c = arrive('blessed'); c.cmd('give Ankh'); c.tick(5); h.ask('bless'); p = c.player['cell']; w = c.level['w']
    free = [p + o for o in (1, -1, w, -w, w + 1, w - 1, -w + 1, -w - 1) if c.cells.get(p + o, (0, 0))[1] & 64 and p + o != c.level['entrance']]
    for x in free[:3]: c.cmd('spawn GnollGuard %d' % x)
    low = 20; end = time.time() + 90
    while 'Ankhx1' in h.game()['hero']['items'] and time.time() < end:
        if c.player['ready']: c.tap('wait')
        low = min(low, c.player['hp']); c.tick(4)
    c.tick(20); u = h.ui(); g = h.game(); print('lowest hp seen', low, 'then', g['hero']['hp'], g['hero']['alive'], u['windows'], c.log[-2:])
    check('Ankhx1' not in g['hero']['items'] and g['hero']['alive'] and not u['windows'] and c.scene == 'GameScene', 'the blessed Ankh does not raise him at once'); return h


bad = 0
for n in sys.argv[1:] or ['plain', 'menu', 'ankh', 'killed', 'blessed']:
    try:
        h = globals()[n](); e = h.errors(); check(not e, 'the host reports %s' % e[:8]); print('PASS', n, flush=True)
    except Fail as e: bad += 1; print('FAIL', n, str(e)[:1500], flush=True)
    for h in Host.all: h.stop()
sys.exit(1 if bad else 0)
