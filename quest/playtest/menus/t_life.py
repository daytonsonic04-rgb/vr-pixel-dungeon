#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# How the host's life ends and goes on: quit, quit and leave at once, pauses in every scene, a save torn by a kill, a second client.
# FAILS IF: after Quit the host still runs 5 s later, also when the client disconnects right after it, or the place walked to is not
#   saved; a pause in a menu, on a story page or while loading is not answered by "saved" within 4 s, or after resuming the scene
#   does not take input; turns go by, or the hero walks, while the game is paused; after a kill that left only
#   the temporary file of game.dat or of the floor, the game cannot be continued in that state; a truncated game.dat makes the host
#   stop or hang; a second client does not get everything; Main Menu does not save, or back in the title does not end the host; or the host reports an exception (other than for the truncated file).
import sys
from saves import *

bad = []


def case(name, f):
    try: f(); print('PASS', name, flush=True)
    except Fail as e: bad.append(name); print('FAIL', name, str(e)[:1200], flush=True)
    for h in Host.all: h.stop()


base = fresh('life-base'); first(base)


def arrive(name):
    d = os.path.join(WORK, 'data-life-' + name); shutil.rmtree(d, ignore_errors=True); shutil.copytree(base, d)
    h, c = boot(d); c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); return d, h, c


def away(c):
    p = c.player['cell']
    for o in [(1, 0), (0, 1), (-1, 0), (0, -1)]:
        c.step(*o); c.tick(25)
        if c.player['cell'] != p: return c.player['cell']
    raise Fail('no step')


def quits(leave):
    def f():
        for turn in range(3):
            d, h, c = arrive('quit'); p = away(c); c.lifecycle(2)
            if leave: c.close()
            end = time.time() + 5
            while h.p.poll() is None and time.time() < end: time.sleep(.05)
            print('  exit code', h.p.poll()); check(h.p.poll() == 0, 'the host goes on after Quit%s' % (' and a disconnection' if leave else ''))
            check(snapshot(d)['pos'] == p, 'the place is not saved'); check(not h.errors(), 'the host reports %s' % h.errors()[:6])
    return f


def pauses():
    d, h, c = arrive('pauses')
    p = c.player['cell']; pause(c); a = Hero(c); c.step(1, 0); c.tick(20); check(Hero(c) == a, 'a step is taken while paused'); c.lifecycle(1); c.tick(5); away(c)
    for s in ('TitleScene', 'StartScene', 'HeroSelectScene', 'RankingsScene', 'JournalScene', 'ChangesScene', 'NewsScene', 'AboutScene', 'SupporterScene'):
        c.cmd('scene ' + s); c.until(s, lambda: c.scene == s); c.tick(6); t = pause(c, 5); time.sleep(.3)
        c.lifecycle(1); c.tick(5); print('  %-16s saved after %.2f s' % (s, t)); check(t < 4, 'the save took %.1f s' % t)
        if s != 'TitleScene': c.tap('back'); c.until('back from ' + s, lambda: c.scene != s, 10)


def Hero(c): return (c.player['cell'], c.player['hp'])


def torn(which):
    def f():
        d, h, c = arrive('torn'); c.cmd('goto 2'); c.until('floor 2', lambda: c.level['depth'] == 2); ready(c); away(c); pause(c); h.kill(); was = snapshot(d)
        g = d + '/game1/'; f = g + which; os.rename(f, f + '.spdtmp'); h, c = boot(d); print('  starts with', c.scene, h.ui()['windows'])
        if c.scene == 'WelcomeScene':
            c.png(WORK + '/life-torn.png'); u = h.ui(); print('  ', u['texts'], [(i['text'], i['active']) for i in u['items']])
            c.until('the window goes on', lambda: c.scene == 'TitleScene' or any(i['active'] for i in h.ui()['items'] if 'Hard' in i['cls']), 15)
            press(h, c, cls='WndHardNotification')
        cont(h, c); pause(c); df = differ(was, snapshot(d), ('duration',)); check(not df, 'other than saved: %s' % df); check(not h.errors(), 'the host reports %s' % h.errors()[:6])
    return f


def truncated():
    d, h, c = arrive('truncated'); pause(c); h.kill(); f = d + '/game1/depth1.dat'; b = open(f, 'rb').read(); open(f, 'wb').write(b[:len(b) // 2])
    h, c = boot(d); press(h, c, 'enter'); press(h, c, cls='SaveSlotButton'); press(h, c, '^continue')
    c.until('the error', lambda: h.ui()['windows'], 20); c.tick(10); c.png(WORK + '/life-broken.png'); print('  ', h.ui()['windows'], h.ui()['texts'][-2:]); c.tap('back'); c.until('games', lambda: c.scene == 'StartScene'); c.tick(5)
    check(h.p.poll() is None, 'the host is gone')


def second():
    d, h, c = arrive('second'); b = h.connect(); b.until('all', lambda: b.scene and b.regions and b.level and b.player and b.cells, 10); b.tick(5); b._paint(); check(b.picture is not None, 'no picture'); away(b)
    print('  the first client:', 'gone' if not c.alive else 'still connected'); b.close(); time.sleep(3); a = h.connect(); a.until('all', lambda: a.scene and a.regions and a.level and a.cells); check(a.player['cell'] == h.game()['hero']['pos'], 'other place'); away(a)


def leaves():
    d, h, c = arrive('leaves'); c.cmd('give PotionOfHealing'); p = away(c); a = h.game(); press(h, c, cls='MenuButton'); press(h, c, 'main menu'); c.until('title', lambda: c.scene == 'TitleScene', 10); c.tick(10)
    was = snapshot(d); check(was['pos'] == p and 'PotionOfHealing' in str(was['bag']), 'Main Menu does not save'); c.action('back', True); c.action('back', False); end = time.time() + 6
    while h.p.poll() is None and time.time() < end: time.sleep(.05)
    check(h.p.poll() == 0, 'back in the title does not end the host: %s' % h.p.poll()); h, c = boot(d); cont(h, c); b = h.game(); print('  ', a['hero'] == b['hero'], h.p.poll()); check(a['hero'] == b['hero'], 'other than left: %s %s' % (a, b)); pause(c); df = differ(was, snapshot(d), ('duration',)); check(not df, 'other than saved: %s' % df)


def idle():
    """nobody is there for a while: nothing goes on"""
    d, h, c = arrive('idle'); away(c); c.cell(-1); p = h.game(); c.close(); time.sleep(4); c = h.connect(); c.until('all', lambda: c.regions and c.player); q = h.game(); check(p['hero'] == q['hero'] and p['now'] + p['turns'] == q['now'] + q['turns'], 'the game went on: %s %s' % (p, q))


cases = {'quit': quits(False), 'quit and leave': quits(True), 'pauses': pauses, 'torn game.dat': torn('game.dat'), 'torn depth2.dat': torn('depth2.dat'), 'truncated floor': truncated, 'second client': second, 'nobody there': idle, 'main menu and exit': leaves}
for n in sys.argv[1:] or cases: case(n, cases[n])
print('FAIL %s' % bad if bad else 'PASS'); raise SystemExit(1 if bad else 0)
