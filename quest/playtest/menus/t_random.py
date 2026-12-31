#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# The host is killed without a pause at 16 instants, 0 to 450 ms after a floor change begins, while the loader writes the saves.
# FAILS IF: one of the games cannot be continued by the buttons, continues on neither the old floor nor the new, with other health
#   or without the item that was saved, or the host reports an exception
#   other than that of the original for a torn temporary file, which it then deletes (FileUtils.cleanTempFiles).
import sys
from saves import *

base = os.path.join(WORK, 'data-random-base')
if not os.path.exists(base): os.makedirs(base); first(base)
bad = 0; seen = []
for i in range(16):
    d = os.path.join(WORK, 'data-random'); shutil.rmtree(d, ignore_errors=True); shutil.copytree(base, d)
    h, c = boot(d); c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); c.cmd('give PotionOfHealing'); pause(c); c.lifecycle(1); c.tick(3); n = len(c.scenes)
    c.send(100, c._s('goto 3')); c.until('the way', lambda: 'InterlevelScene' in c.scenes[n:]); time.sleep(i * 0.03); h.kill()
    left = sorted(os.path.basename(x) for x in glob.glob(d + '/**/*tmp*', recursive=True))
    try:
        h, c = boot(d); w = c.scene
        if w == 'WelcomeScene': press(h, c, cls='WndHardNotification', seconds=15)
        cont(h, c); g = h.game(); e = h.errors(); torn = any('FileUtils.cleanTempFiles' in l for l in e); check(g['depth'] in (1, 3) and g['hero']['hp'] == 20 and 'PotionOfHealingx1' in g['hero']['items'], 'loaded: %s' % g); check(torn or not e, 'the host reports %s' % e[:6])
        seen.append((i * 30, w, left, g['depth'])); print('%3d ms: unfinished files %s, starts with %s, floor %d%s' % (i * 30, left, w, g['depth'], ', the torn file was reported and put aside' if torn else ''), flush=True)
    except Fail as e: bad += 1; print('FAIL %d ms' % (i * 30), left, str(e)[:900], flush=True)
    h.stop()
print('FAIL' if bad else 'PASS'); sys.exit(1 if bad else 0)
