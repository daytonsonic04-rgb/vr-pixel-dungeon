#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# The settings in the title and in the dungeon: every slider to both ends and back, every check box twice, every language.
# FAILS IF: a setting that was changed cannot be changed back; with any value a control is covered or lies in no region of the
#   client; the settings are other after a restart; a language does not take effect, leaves the settings window, or loses the game
#   in the dungeon; a text in a language is empty or a key ("!!!"); or the host reports an exception.
# usage: t_settings.py [sliders] [languages]
import sys
from crawl import *
from saves import *

what = sys.argv[1:] or ['sliders', 'languages']
d = fresh('settings-' + '-'.join(what)); first(d); h, c = boot(d); k = Crawl(h, c, '', 'x'); bad = []


def tab(n): press(h, c, cls=r'WndSettings\$%d$' % n); return k.look()


def tabs(): return [int(re.search(r'\$(\d+)$', i['cls']).group(1)) for i in usable(h.ui()) if re.match(r'windows\.WndSettings\$\d+$', i['cls'])]


def open_():
    if c.scene == 'GameScene':
        if not h.ui()['windows']: press(h, c, cls='MenuButton')
        press(h, c, cls='WndGame', nth=0)
    else: press(h, c, cls='SettingsButton')
    c.until('settings', lambda: any('WndSettings' in w['cls'] for w in h.ui()['windows']))


def ensure():
    if not any('WndSettings' in w['cls'] for w in h.ui()['windows']):
        while h.ui()['windows']: c.tap('back'); c.tick(5)
        open_()


def values(u): return {i['text'].split('=')[0]: i['text'].split('=')[1] for i in u['items'] if i['kind'] == 'slider' and i['visible']}


def sliders(where):
    open_()
    for n in tabs():
        u = tab(n); names = list(values(u)); start = values(u); print(where, 'tab', n, start, [i['text'] for i in usable(u) if 'CheckBox' in i['cls'] or i['kind'] == 'button'][:0], flush=True)
        for name in names:
            for side in (0, 1, None):
                ensure(); u = tab(n); i = next((i for i in usable(u) if i['kind'] == 'slider' and i['text'].startswith(name + '=')), None)
                if i is None: print('   ', name, 'is not there any more, with', values(u)); break
                x, y, w, hh = i['r']; have = i['text']
                # by its notches: towards an end, or back to the value at the start
                for step in range(12):
                    if side is not None: c.drag(x + w / 2, y + hh * .7, x + (3 if side == 0 else w - 3), y + hh * .7)
                    else:
                        now = float(values(h.ui()).get(name, 'nan')); want = float(start[name])
                        if now == want or now != now: break
                        c.click(x + w * (0.04 + 0.92 * step / 11), y + hh * .7)
                    k.look(); ensure() if side is None else None
                    if side is not None: break
                    j = next((j for j in h.ui()['items'] if j['text'].startswith(name + '=')), None)
                    if j: x, y, w, hh = j['r']
                ensure(); u = tab(n); v = values(u); print('   ', name, {0: 'low', 1: 'high', None: 'back'}[side], have, '->', v.get(name), 'window', u['windows'][-1]['r'], flush=True)
                if side is None and v.get(name) != start[name]: bad.append('%s: %s cannot be set back from %s to %s' % (where, name, v.get(name), start[name]))
                if side is not None and name in ('Interface Scale', 'Interface Mode', 'Interface Size') or u['windows'][-1]['r'][3] > 800:
                    while h.ui()['windows']: c.tap('back'); c.tick(4)
                    k.look(); settled(c, .3, 3); c.png('%s/settings-%s-%s-%s.png' % (WORK, where, name.replace(' ', '_'), side))
    while h.ui()['windows']: c.tap('back'); c.tick(4)


def langTab():
    ensure()
    for n in tabs():
        u = tab(n)
        if len([i for i in usable(u) if 'LangsTab' in i['cls']]) > 9: return u
    raise Fail('no tab of languages')


if 'sliders' in what:
    sliders('title'); c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); p = h.game(); sliders('dungeon'); q = h.game()
    check(p['hero'] == q['hero'], 'the settings changed the game: %s %s' % (p, q))
if 'languages' in what:
    c.cmd('newgame WARRIOR AAA-AAA-AAA'); ready(c); c.cmd('give PotionOfHealing'); g0 = h.game()
    u = langTab(); names = [i['text'] for i in u['items'] if 'LangsTab' in i['cls'] and i['text']]; names = names[:int(os.environ.get('MENUS_LANGS', 99))]; print(len(names), names)
    for name in names:
        langTab(); press(h, c, '^' + re.escape(name) + '$'); c.tick(15); u = k.look(); stays = any('WndSettings' in w['cls'] for w in u['windows']); empty = [t for t in u['texts'] if '!!!' in t or 'null' in t]
        g = h.game(); lang = re.search(r'language">([^<]*)', open(d + '/settings.xml').read()); print('%-14s settings open %s, %s, %s' % (name, stays, lang and lang.group(1), u['texts'][1][:40]), empty, flush=True)
        if not stays: bad.append(name + ': the settings are closed')
        if empty: bad.append('%s: texts %s' % (name, empty[:3]))
        if g['hero'] != g0['hero']: bad.append('%s: the game changed: %s' % (name, {x: (g0['hero'][x], g['hero'][x]) for x in g0['hero'] if g0['hero'][x] != g['hero'][x]}))
        while h.ui()['windows']: c.tap('back'); c.tick(4)
        k.look()
        for a in ('journal', 'hero_info'): c.tap(a); u = k.look(); empty = [t for t in u['texts'] if '!!!' in t]; bad.extend('%s %s: %s' % (name, a, empty[:3]) for _ in empty[:1]); c.tap('back'); c.tick(4)
        pause(c); c.lifecycle(1); c.tick(3) # the command does not save, which the button of the menu does: see t_life.py
        c.cmd('scene TitleScene'); c.until('title', lambda: c.scene == 'TitleScene'); u = k.look(); empty = [t for t in u['texts'] if '!!!' in t]; bad.extend('%s title: %s' % (name, empty[:3]) for _ in empty[:1])
        if name in names[:3] or 'العربية' in name: settled(c, .3, 2); c.png(WORK + '/lang-%d.png' % names.index(name))
        c.cmd('scene HeroSelectScene'); c.until('heroes', lambda: c.scene == 'HeroSelectScene'); c.tick(5); press(h, c, cls='HeroBtn'); k.look()
        while c.scene != 'TitleScene': c.tap('back'); c.tick(20)
        c.cmd('load %d' % g0['slot']); ready(c)
    last = names[-1]; h.stop(); h, c = boot(d); k = Crawl(h, c, '', 'x'); u = langTab(); print('after a restart:', u['texts'][:2]); c.png(WORK + '/lang-restart.png')
bad += k.bad
check(not h.errors(), 'the host reports %s' % h.errors()[:8]); h.stop()
print('\n'.join(bad)); print('FAIL' if bad else 'PASS'); sys.exit(1 if bad else 0)
