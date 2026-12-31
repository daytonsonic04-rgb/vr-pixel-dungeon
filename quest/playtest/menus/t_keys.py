#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Settings > key bindings > a key, then what the Unity client sends for its B button or a click beside the window: "back".
# FAILS IF: the host stops or reports an exception, or the window stays open after "back".
import sys
from saves import *

d = os.path.join(WORK, 'data-keys')
if not os.path.exists(d): os.makedirs(d); first(d)
bad = 0
for action in ('back', 'inventory'):
    h, c = boot(d)
    press(h, c, cls='SettingsButton'); c.tick(10)
    for tab in range(1, 7):
        if any(re.search('key bindings', i['text'], re.I) for i in usable(h.ui())): break
        press(h, c, cls=r'WndSettings\$%d$' % tab); c.tick(6)
    press(h, c, 'key bindings'); c.tick(10); ui = h.ui()
    l = [i for i in usable(ui) if i['kind'] == 'scroll'][0]['r']
    c.click(l[0] + l[2] * .55, l[1] + l[3] * .3); c.tick(10)
    w = h.ui()['windows'][-1]['cls']; print(action, 'pressed in', w); check('WndChangeBinding' in w, 'not the window that waits for a key')
    c.png(WORK + '/keys.png')
    c.action(action, True); c.action(action, False); time.sleep(2)
    if h.p.poll() is not None or h.errors():
        bad += 1; print('FAIL: the host ended with exit code %s: %s' % (h.p.poll(), h.errors()[:4]))
    else: print('windows now', h.ui()['windows'])
    h.stop()
# the same in the dungeon: what is lost
h, c = boot(d); c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); start = c.player['cell']; e = far = None
for o in [(1, 0), (0, 1), (-1, 0), (0, -1)] * 3: c.step(*o); c.tick(20)
c.cell(-1); w = c.level['w']; g = max((x for x, v in c.cells.items() if v[1] & 3 and v[1] & 64), key=lambda x: max(abs(x % w - start % w), abs(x // w - start // w))); walk(c, g)
press(h, c, cls='MenuButton'); press(h, c, cls='WndGame', nth=0); c.tick(10)
for tab in range(1, 7):
    if any(re.search('key bindings', i['text'], re.I) for i in usable(h.ui())): break
    press(h, c, cls=r'WndSettings\$%d$' % tab); c.tick(6)
press(h, c, 'key bindings'); c.tick(10); l = [i for i in usable(h.ui()) if i['kind'] == 'scroll'][0]['r']; c.click(l[0] + l[2] * .55, l[1] + l[3] * .3); c.tick(10)
turns = h.game(); turns = turns['now'] + turns['turns']; c.action('back', True); time.sleep(2)
if h.p.poll() is None: print('in the dungeon: alive, at', h.game()['hero']['pos'])
else:
    bad += 1; h, c = boot(d); cont(h, c); q = h.game(); print('FAIL in the dungeon: the hero was at %d after %.0f turns; after a restart he is at %d after %.0f' % (g, turns, q['hero']['pos'], q['now'] + q['turns']))
h.stop()
print('FAIL' if bad else 'PASS'); sys.exit(1 if bad else 0)
