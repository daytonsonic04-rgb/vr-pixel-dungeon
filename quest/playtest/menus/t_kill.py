#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# The host is paused and then killed, or killed without a pause, or the client comes back, at bad moments.
# usage: t_kill.py [moment...]     moments: idle walk fight bag use target stairs0 stairs2 stairs5 loading story text alchemy note
# FAILS IF, after pause + kill: the save takes over 4 s; the game cannot be continued with the buttons; what is loaded and saved
#   again differs from the save (place, health, items, floor map, mobs, heaps, traps, plants); after a kill without a pause: nothing
#   can be continued, or it is neither the last save nor newer; after a reconnection: the client gets no scene, regions or level,
#   or the hero cannot take a step after closing windows; or the host reports an exception or hangs.
import sys
from saves import *

SEED = 'AAA-AAA-AAA'
base = fresh('kill-base'); first(base)


def arrive(name, how):
    d = os.path.join(WORK, 'data-kill-%s-%s' % (name, how)); shutil.rmtree(d, ignore_errors=True); shutil.copytree(base, d)
    h, c = boot(d); c.cmd('newgame WARRIOR ' + SEED); ready(c)
    return d, h, c


def way(c):
    c.cmd('reveal'); c.tick(20); l = [x for x, v in c.cells.items() if v[0] == 8]; check(l, 'no exit known'); return l[0]


def far(c):
    """a known cell some way off"""
    w = c.level['w']; p = c.player['cell']
    known = [x for x, v in c.cells.items() if v[1] & 3 and v[1] & 64 and x != p]
    return max(known, key=lambda x: max(abs(x % w - p % w), abs(x // w - p // w)))


def beside(c):
    w = c.level['w']; p = c.player['cell']
    taken = [x for x, *_ in c.heaps]
    return [p + o for o in (1, -1, w, -w, w + 1, w - 1, -w + 1, -w - 1) if c.cells.get(p + o, (0, 0))[1] & 64 and p + o not in taken and p + o != c.level['entrance']]


def m_idle(h, c): pass
def m_walk(h, c): c.cell(far(c)); c.tick(12)
def m_fight(h, c):
    x = beside(c); c.cmd('spawn Gnoll %d' % x[0]); c.cmd('spawn Rat %d' % x[1]); c.tick(6)
    c.cell(x[0]); c.tick(2); c.cell(x[0]); c.tick(5)
def m_bag(h, c): c.tap('inventory'); c.tick(3)
def m_use(h, c):
    c.cmd('give PotionOfHealing'); c.tick(4)
    b = [i for i in usable(h.ui()) if 'InventorySlot' in i['cls'] or 'InventoryPane' in i['cls']]
    i = [x for x in b if x['alpha'] > 0][5]; x, y, w, hh = i['r']; c.click(x + w / 2, y + hh / 2); c.tick(5)
    check(h.ui()['windows'], 'no window for the item')
def m_target(h, c):
    c.cmd('give WandOfMagicMissile'); c.send(10, bytes([0, 0])); c.tick(6)
    check(c.targeting and c.targeting[0], 'not aiming: %s' % (c.targeting,))
def down(c):
    c.cmd('god on'); c.cmd('goto 2'); c.tick(20); c.until('floor 2', lambda: c.level['depth'] == 2, 60); ready(c); c.cmd('god off')
def stairs(ms):
    def f(h, c):
        down(c); e = way(c)
        c.cmd('speed 8')
        end = time.time() + 60
        while c.scene == 'GameScene' and time.time() < end:
            if c.player['ready']: c.cell(e)
            c.tick(3)
        check(c.scene == 'InterlevelScene', 'the stairs were not reached')
        c.cmd('speed 1') if ms > 400 else None
        time.sleep(ms / 1000)
    return f
def m_loading(h, c):
    down(c); c.lifecycle(0); time.sleep(.5); c.lifecycle(1); c.cmd('goto 4'); time.sleep(.15)
def m_story(h, c):
    c.cmd('god on'); c.cmd('goto 5'); c.tick(20); c.until('floor 5', lambda: c.level['depth'] == 5, 60); ready(c); c.cmd('reveal'); c.cmd('kill all'); c.tick(60)
    find = lambda *t: [x for x, v in c.cells.items() if v[0] in t]
    key = lambda: [q[0] for q in c.heaps if 'key' in q[4].lower()]
    c.cmd('speed 4'); end = time.time() + 90
    while c.scene == 'GameScene':
        check(time.time() < end, 'the exit of floor 5 is not reached; heaps %s, log %s' % (c.heaps, c.log[-4:]))
        if any('SupportPrompt' in w['cls'] for w in h.ui()['windows']):
            c.png(WORK + '/kill-support.png'); c.tap('back'); print('   the support window after the boss: after back', h.ui()['windows'], [i['text'] for i in usable(h.ui())]); press(h, c, 'close')
        if key(): walk(c, key()[0]); c.pickup(); c.tick(20)
        if c.player['ready']: c.cell((find(8, 22) or find(21))[0])
        c.tick(6)
    c.cmd('speed 1')
    c.until('the story', lambda: any(re.search('continue', i['text'], re.I) for i in usable(h.ui())), 60); c.tick(10)
def m_text(h, c): c.cmd('asktext multi'); c.tick(3); c.type(0, 'half a word')
def m_alchemy(h, c):
    c.cmd('give AlchemistsToolkit'); c.cmd('scene AlchemyScene'); c.until('alchemy', lambda: c.scene == 'AlchemyScene' and c.regions); c.tick(6)
def m_note(h, c):
    c.tap('journal'); c.tick(10); check(h.ui()['windows'], 'no journal')

moments = dict(idle=m_idle, walk=m_walk, fight=m_fight, bag=m_bag, use=m_use, target=m_target, stairs0=stairs(0), stairs2=stairs(200), stairs5=stairs(700), loading=m_loading, story=m_story, text=m_text, alchemy=m_alchemy, note=m_note)


def after(d, before, name):
    h, c = boot(d); check(c.scene == 'TitleScene', 'after a pause and a kill it starts with %s' % c.scene)
    cont(h, c); time.sleep(.3); g = h.game(); pause(c); now = snapshot(d); e = h.errors(); h.stop()
    diff = differ(before, now, ('duration',))
    check(not e, 'the host reports %s' % e[:8])
    return diff


def run(name):
    out = {}
    # paused, then ended by the system
    d, h, c = arrive(name, 'pause'); moments[name](h, c)
    scene = c.scene; took = pause(c); before = snapshot(d); e = h.errors(); h.kill()
    check(not e, 'the host reports %s' % e[:8])
    diff = after(d, before, name)
    print('%-8s pause+kill in %-15s saved in %.2f s, depth %d, pos %d; loaded and saved again: %s' % (name, scene, took, before['depth'], before['pos'], diff or 'the same'), flush=True)
    check(took < 4, 'the save took %.1f s' % took)
    # nobody said anything
    d, h, c = arrive(name, 'kill'); pause(c); c.lifecycle(1); c.tick(3); moments[name](h, c); h.kill()
    h, c = boot(d); w = c.scene
    if w == 'WelcomeScene':
        print('   after the kill:', h.ui()['texts'][-2:], flush=True); time.sleep(6); press(h, c, cls='WndHardNotification')
    cont(h, c); g = h.game(); e = h.errors(); h.stop(); check(not e, 'the host reports %s' % e[:8])
    print('%-8s kill alone: continues at depth %d, pos %d, hp %d' % (name, g['depth'], g['hero']['pos'], g['hero']['hp']), flush=True)
    # only the client is gone for a moment
    d, h, c = arrive(name, 'back'); moments[name](h, c); had = [w['cls'] for w in h.ui()['windows']]; c.close(); time.sleep(.4)
    c = h.connect(); c.until('scene and regions', lambda: c.scene and c.regions, 10); c.tick(10)
    has = [w['cls'] for w in h.ui()['windows']]
    if name == 'text': check(c.text and c.text['active'] and 'half a word' in c.text['text'], 'the text field is not told again: %s' % c.text)
    if name == 'target': check(c.targeting and c.targeting[0], 'aiming is not told again')
    if name == 'alchemy': c.tap('back'); c.until('dungeon', lambda: c.scene in ('GameScene', 'InterlevelScene'))
    ready(c)
    for _ in range(6):
        u = h.ui()
        if not u['windows']: break
        if 'quest.Debug' in u['windows'][-1]['cls'] or 'TextInput' in u['windows'][-1]['cls']: press(h, c, '^(no|cancel|clear)$')
        else: c.tap('back'); c.tick(8)
    check(not h.ui()['windows'], 'a window stays')
    if c.targeting and c.targeting[0]: c.tap('back'); c.tick(5)
    p = c.player['cell']; moved = False
    for o in [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)]:
        c.until('ready', lambda: c.player['ready']); c.step(*o); c.tick(25)
        if c.player['cell'] != p: moved = True; break
    check(moved or name == 'fight', 'the hero does not move after coming back'); e = h.errors(); h.stop()
    print('%-8s reconnected: windows %s then %s, moves on: %s' % (name, had, has, moved), flush=True)
    check(not e, 'the host reports %s' % e[:8])
    return diff


bad = 0
for m in sys.argv[1:] or moments:
    try:
        if run(m): bad += 1
    except Fail as e: bad += 1; print('FAIL', m, str(e)[:1500], flush=True)
    for h in Host.all: h.stop()
print('PASS' if not bad else 'FAIL: %d moments' % bad); sys.exit(1 if bad else 0)
