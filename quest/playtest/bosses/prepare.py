# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later, no warranty.
"""Lets the bot of the bridge play at high speed to floor 26 and keeps the save for ending.py. FAILS IF the bot stops before, or nothing is saved."""
from vr import *
seed = sys.argv[1] if len(sys.argv) > 1 else 'AAA-AAA-AAA'
def body(g, fails):
    g.newgame('WARRIOR', seed); g.debug('god on'); g.debug('speed 30'); g.debug('autoplay on'); t = time.time(); d = 0
    while g.w.level['depth'] < 26:
        g.pump(20)
        if g.w.level['depth'] != d: d = g.w.level['depth']; print('floor', d, round(time.time() - t), flush=True)
        if any('autoplay ended' in a[1] for a in g.w.answers): raise Failure(g.w.answers[-1][1])
        if time.time() - t > 1500: raise Failure('too slow')
    g.debug('autoplay off'); g.debug('speed 1'); g.debug('god off'); g.ready(); g.pump(30); st = g.check('floor 26')
    g.send(8, b'\0'); g.pump(10); g.send(8, b'\1'); g.pump(10)
    dst = WORK + '/save26'; shutil.rmtree(dst, ignore_errors=True); shutil.copytree(g.dir + '/data', dst); print(os.listdir(dst), st['hero'], st['transitions'])
run('prepare', body)
