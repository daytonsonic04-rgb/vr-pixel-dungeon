#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Text typed right after a field has opened, and after its picture has settled, 60 times; new hosts in between.
# FAILS IF: once the field does not have what was typed, 2 s after the last letter, or the window does not close when "No" is
#   pressed after the keyboard was put away.
# usage: t_text.py [hosts]
import sys
from saves import *

d = os.path.join(WORK, 'data-text%d' % os.getpid()); os.makedirs(d); first(d); atexit.register(shutil.rmtree, d, True)
bad = 0; n = 0
for turn in range(int((sys.argv + [3])[1])):
    for g in glob.glob(d + '/game*'): shutil.rmtree(g)
    h, c = boot(d); c.cmd('newgame WARRIOR'); ready(c)
    for i in range(20):
        n += 1; c.cmd('asktext'); c.until('the field', lambda: c.text and c.text['active']); told = c.text
        if i % 2: settled(c, .5, 4)
        seen = []; c.type(0, 'QWE-RTY-UIOP'); seen.append(c.text['text']); c.type(1); seen.append(c.text['text'])
        want = told['text'] + 'QWE-RTY-UIO'; end = time.time() + 2
        while c.text['text'] != want and time.time() < end: c.tick(1)
        late = c.text['text'] == want
        if not late: bad += 1; print('FAIL %d (%s): told %s, then %s, 2 s later %s' % (i, 'settled' if i % 2 else 'at once', told, seen, c.text), h.ui()['windows'], flush=True)
        elif seen[-1] != want: print('  %d: only after more than 8 ticks' % i, seen, flush=True)
        c.type(3); put = dict(c.text); k = len(c.debug); p = press(h, c, '^no$')
        try: c.until('no field', lambda: not c.text['active'] and not c.windows(), 6)
        except Fail as e:
            bad += 1; a = c.ticks; time.sleep(1); print('FAIL %d: the window stays. Text when put away %s, now %s; pressed %s; answers since %s; %d ticks in a second' % (i, put, c.text, p, c.debug[k:], c.ticks - a))
            c.png(WORK + '/text-stays.png'); u = h.ui(); print('  ', u['windows'], [(x['text'], x['by'], x['r'], x['active']) for x in u['items'] if x['w'] >= 0], h.errors()[:3], flush=True)
            press(h, c, '^no$'); time.sleep(1); print('   after a second press', h.ui()['windows'], c.text, c.debug[k:], flush=True)
            while h.ui()['windows']: press(h, c, '^no$'); c.tick(20)
    print('host', turn, h.errors()[:4], flush=True); h.stop()
print('%d of %d' % (bad, n)); print('FAIL' if bad else 'PASS'); sys.exit(1 if bad else 0)
