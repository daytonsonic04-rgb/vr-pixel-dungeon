#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# First launch and tutorial, with an empty data folder, as the Unity client connects.
# FAILS IF: "Enter the Dungeon", a hero, start, or continue cannot be pressed at its place; back or a click leaves hero select
#   while the tutorial wants a hero (the original has no exit there); the first floor has no guide page that can be walked to;
#   the page is not picked up; the journal button that flashes is in no region or does not open the page; the window cannot be
#   closed; the HUD (status, toolbar) is not shown after that; after killing the host in the tutorial the game cannot
#   be continued in the same place from there; or the host reports an exception.
from vr import *

d = fresh('first')
h = Host(d); c = h.connect()
c.until('the welcome', lambda: c.scene == 'WelcomeScene' and c.regions, 40)
c.png(WORK + '/first-1-welcome.png')
c.action('back', True); time.sleep(3)
print('back at the welcome leaves to:', c.scene, 'exit code', h.p.poll())
if h.p.poll() is None and c.alive:
    press(h, c, 'enter')
else:
    h = Host(d); c = h.connect(); c.until('the welcome', lambda: c.scene == 'WelcomeScene' and c.regions, 40); press(h, c, 'enter')
c.until('hero select', lambda: c.scene == 'HeroSelectScene'); c.tick(20)
c.png(WORK + '/first-2-heroes.png')
print([(i['text'], i['cls'], i['r'], i['by']) for i in usable(h.ui())])
press(h, c, cls='HeroBtn', nth=0); settled(c)
c.png(WORK + '/first-3-warrior.png')
print([(i['text'], i['cls'], i['r'], i['by']) for i in usable(h.ui())])
locked = press(h, c, cls='HeroBtn', nth=1); c.tick(10)
print('second hero:', h.ui()['windows'], h.ui()['texts'][-1:])
if c.scene == 'HeroSelectScene' and h.ui()['windows']: c.tap('back')
press(h, c, 'start')
c.until('loading', lambda: c.scene == 'InterlevelScene')
c.until('the story', lambda: any(re.search('continue', i['text'], re.I) for i in usable(h.ui())), 30); c.tick(30)
c.png(WORK + '/first-4-story.png')
c.close(); c = h.connect(); c.until('the story again', lambda: c.scene == 'InterlevelScene' and c.regions)
press(h, c, 'continue')
c.until('the dungeon', lambda: c.scene == 'GameScene' and c.player and c.player['ready'], 40); c.tick(30)
c.png(WORK + '/first-5-dungeon.png')
print('regions in the tutorial:', [(r['kind'], r['cls'], r['r']) for r in c.regions]); print('log:', c.log)

kinds = lambda: {r['kind'] for r in c.regions}
check('toolbar' not in kinds() and 'status' not in kinds(), 'the HUD is there from the start, which the original hides')
print('heaps', c.heaps)
W = c.level['w']

def page():
    return [p for p in c.heaps if 'tome' in p[4].lower()]

def explore():
    """to the nearest known cell beside something unknown"""
    from collections import deque
    start = c.player['cell']; seen = {start}; q = deque([start])
    while q:
        a = q.popleft()
        n = [a + o for o in (-W - 1, -W, -W + 1, -1, 1, W - 1, W, W + 1)]
        if a != start and any(c.cells.get(b, (0, 0))[1] & 3 == 0 for b in n): return a
        for b in n:
            v = c.cells.get(b)
            if b not in seen and v and v[1] & 3 and v[1] & 64: seen.add(b); q.append(b)
    raise Fail('nothing left to explore')

tries = 0
while not page() and tries < 60:
    cell = explore(); c.cell(cell); c.tick(4); tries += 1
    for _ in range(100):
        if c.player['ready']: break
        c.tick(4)
check(page(), 'no guide page was found; heaps %s' % c.heaps)
print('page', page(), 'after', tries, 'walks')

# killed in the middle of the tutorial
c.lifecycle(0); c.until('saved', lambda: any(e[0] == 'saved' for e in c.events)); where = c.player['cell']; h.kill()
h = Host(d); c = h.connect()
c.until('a scene', lambda: c.scene in ('WelcomeScene', 'TitleScene') and c.regions, 40); print('after the restart:', c.scene); settled(c, .5)
c.png(WORK + '/first-6-restart.png')
press(h, c, 'enter')
c.tick(30); print('then:', c.scene, h.ui()['windows'])
if c.scene == 'HeroSelectScene':
    print('a new hero is asked for although a game is saved')
    print([(i['text'], i['cls'], i['r'], i['by']) for i in usable(h.ui())])
    c.png(WORK + '/first-7-again.png')
print('slots', os.listdir(d), 'errors', h.errors())
stranded = c.scene == 'HeroSelectScene'
if c.scene == 'TitleScene': press(h, c, 'enter'); c.until('games', lambda: c.scene == 'StartScene'); c.tick(5)
if stranded:
    # the ways out that the player has here
    c.action('back', True); time.sleep(3); print('back here: exit code', h.p.poll()); h.stop()
    h = Host(d); c = h.connect(); c.until('welcome', lambda: c.scene == 'WelcomeScene' and c.regions, 40)
    press(h, c, 'enter'); c.until('heroes', lambda: c.scene == 'HeroSelectScene'); c.tick(10)
    press(h, c, cls='HeroBtn', nth=0); press(h, c, 'start')
else:
    if c.scene == 'StartScene': press(h, c, 'warrior')
    press(h, c, 'continue')
ready(c); g = h.game(); print('playing', g)
if not stranded: check(g['hero']['pos'] == where and g['slot'] == 1, 'continues elsewhere')

# the page, the flashing button, the end of the tutorial
walk(c, page()[0][0]); c.pickup() if page() else None
c.until('the page to be picked up', lambda: not page())
c.tick(20); print('log', c.log[-3:]); c.png(WORK + '/first-8-page.png')
press(h, c, cls='JournalButton'); settled(c, .6); print(h.ui()['windows'])
c.png(WORK + '/first-9-journal.png')
check(h.ui()['windows'], 'no page opened')
while h.ui()['windows']: c.tap('back'); c.tick(20)
c.tick(40)
check({'status', 'toolbar'} <= {r['kind'] for r in c.regions}, 'the HUD does not come: %s' % c.regions)
c.png(WORK + '/first-10-hud.png')
if stranded:
    # is the first game reachable now?
    press(h, c, cls='MenuButton'); c.tick(20); print([(i['text']) for i in usable(h.ui())])
    press(h, c, 'main menu'); c.until('title', lambda: c.scene == 'TitleScene'); c.tick(20); press(h, c, 'enter')
    c.until('games', lambda: c.scene == 'StartScene'); c.tick(10); print([i['text'] for i in usable(h.ui())])
    c.png(WORK + '/first-11-games.png')
check(not h.errors(), 'the host reports %s' % h.errors()[:10])
h.stop()
check(not stranded, 'after a kill in the tutorial the game cannot be continued: Welcome leads to a new hero, without an exit')
print('PASS')
