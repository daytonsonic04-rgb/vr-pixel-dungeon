#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Quick presses: hover, down and up in one message burst (within one frame of the host), and with 0 to 40 ms in between.
# FAILS IF: one of 40 presses of each kind on a button of a window does not close the window within 3 s, or one that puts the
#   keyboard away just before does not.
# usage: t_quick.py [ms...]
import sys
from saves import *

d = os.path.join(WORK, 'data-quick%d' % os.getpid()); os.makedirs(d); first(d); atexit.register(shutil.rmtree, d, True)
h, c = boot(d); c.cmd('newgame WARRIOR'); ready(c); bad = 0
for keyboard in (False, True):
    for ms in map(int, sys.argv[1:] or (0, 5, 10, 16, 25, 40)):
        lost = 0
        for i in range(40):
            c.cmd('asktext'); end = time.time() + 5
            while True:
                b = [x for x in usable(h.ui()) if re.search('^no$', x['text'], re.I)]
                if b and c.windows() and c.text and c.text['active']: break
                check(time.time() < end, 'no window'); time.sleep(.01)
            x, y, w, hh = b[0]['r']; x += w / 2; y += hh / 2
            if keyboard: c.send(7, bytes([3]) + c._s(''))
            c.pointer(3, x, y); c.pointer(0, x, y)
            if ms: time.sleep(ms / 1000)
            c.pointer(1, x, y); end = time.time() + 3
            while h.ui()['windows'] and time.time() < end: time.sleep(.01)
            if h.ui()['windows']: lost += 1; press(h, c, '^no$'); time.sleep(.3)
            c.until('no field', lambda: not c.windows() and not c.text['active'], 10)
        bad += lost; print('%2d ms%s: %d of 40 lost' % (ms, ', keyboard put away before' if keyboard else '', lost), flush=True)
check(not h.errors(), str(h.errors()[:5])); h.stop(); print('FAIL' if bad else 'PASS'); sys.exit(1 if bad else 0)
