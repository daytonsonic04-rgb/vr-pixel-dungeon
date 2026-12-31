#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# One seed played several times in the same data folder by a player who has read the guidebook, by the debug command.
# FAILS IF: two first floors of one seed differ in a cell, a mob or a heap (what the original does is compared separately).
import sys
from saves import *

d = fresh('seed'); first(d); h, c = boot(d); seen = {}; h.ask('read')
for i in range(6):
    n = len(c.scenes); c.cmd('newgame WARRIOR QWE-RTY-UIO'); c.until('a new scene', lambda: 'InterlevelScene' in c.scenes[n:] or i == 0); ready(c); f = WORK + '/seed%d' % i; c.cmd('dumplevel ' + f); t = open(f).read(); seen.setdefault(t, []).append(i)
print('floors of six games of one seed:', list(seen.values())); e = h.errors(); h.stop()
check(not e, str(e[:5])); print('PASS' if len(seen) == 1 else 'FAIL'); sys.exit(len(seen) != 1)
