# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
"""Reads the game's save files and starts, ends and continues games as a player does."""
import gzip, glob
from vr import *


def bundle(path):
    b = open(path, 'rb').read()
    return json.loads(gzip.decompress(b) if b[:2] == b'\x1f\x8b' else b)


def short(o): return o.get('__className', '?').split('.')[-1]


def items(l):
    out = []
    for i in l or []:
        out.append((short(i), i.get('quantity', 1), i.get('level', 0), i.get('charges', i.get('curCharges')), tuple(items(i.get('inventory')))))
    return out


def buffs(o): return sorted(short(b) for b in o.get('buffs', []))


def snapshot(d, slot=1):
    """what a player would miss if it was other than before"""
    f = '%s/game%d/' % (d, slot)
    g = bundle(f + 'game.dat'); he = g['hero']
    b = g.get('branch', 0)
    l = bundle(f + ('depth%d-branch%d.dat' % (g['depth'], b) if b else 'depth%d.dat' % g['depth']))['level']
    s = {k: g.get(k) for k in ('depth', 'branch', 'seed', 'gold', 'energy', 'challenges', 'daily', 'dailyReplay', 'custom_seed')}
    s.update(pos=he['pos'], HP=he.get('HP'), HT=he.get('HT'), lvl=he.get('lvl'), exp=he.get('exp'), STR=he.get('STR'), cls=he.get('class'),
             worn=[(k, items([he[k]])) for k in ('weapon', 'armor', 'artifact', 'misc', 'ring', 'second_wep') if he.get(k)], bag=items(he.get('inventory')), buffs=buffs(he),
             duration=g.get('duration'), levels=sorted(os.path.basename(x) for x in glob.glob(f + 'depth*.dat')))
    s.update(map=zlib.crc32(json.dumps(l['map']).encode()), visited=zlib.crc32(json.dumps(l['visited']).encode()),
             mobs=sorted((short(m), m['pos'], m.get('HP')) for m in l.get('mobs', [])),
             heaps=sorted((p['pos'], str(p.get('type')), str(items(p.get('items')))) for p in l.get('heaps', [])),
             traps=sorted((short(t), t['pos'], t.get('active')) for t in l.get('traps', [])), plants=sorted((short(t), t['pos']) for t in l.get('plants', [])))
    return s


def differ(a, b, but=()):
    return {k: (a[k], b[k]) if len(str(a[k])) < 400 else (sorted(set(map(str, a[k])) - set(map(str, b[k]))), sorted(set(map(str, b[k])) - set(map(str, a[k])))) for k in a if a[k] != b[k] and k not in but}


def boot(d, *flags):
    h = Host(d, *flags); c = h.connect()
    c.until('the first screen', lambda: c.scene in ('WelcomeScene', 'TitleScene') and c.regions, 60)
    c.tick(6)
    return h, c


def first(d):
    """a data folder that has seen the welcome"""
    h, c = boot(d)
    if c.scene == 'WelcomeScene': press(h, c, 'enter'); c.until('heroes', lambda: c.scene == 'HeroSelectScene')
    c.cmd('newgame WARRIOR'); ready(c); c.cmd('scene TitleScene'); c.until('title', lambda: c.scene == 'TitleScene')
    import shutil as s
    h.stop()
    for g in glob.glob(d + '/game*'): s.rmtree(g)


def cont(h, c, nth=0):
    """from the title into a saved game, by the buttons"""
    c.until('title', lambda: c.scene == 'TitleScene', 40)
    press(h, c, 'enter'); c.until('the list of games', lambda: c.scene == 'StartScene')
    press(h, c, cls='SaveSlotButton', nth=nth); press(h, c, '^continue')
    c.until('the dungeon', lambda: c.scene in ('GameScene', 'InterlevelScene')); ready(c)


def games(d):
    """the slots with a game; the original leaves one byte of an ended one"""
    return sorted(os.path.basename(os.path.dirname(f)) for f in glob.glob(d + '/game*/game.dat') if os.path.getsize(f) > 10)


def pause(c, seconds=10):
    """as when the headset is taken off. Returns how long the save took"""
    n = len(c.events); t = time.time(); c.lifecycle(0)
    c.until('saved', lambda: any(e[0] == 'saved' for e in c.events[n:]), seconds)
    return time.time() - t
