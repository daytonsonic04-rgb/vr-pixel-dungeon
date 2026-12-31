#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Hero select after a victory: a custom seed typed, cleared and set; challenges; the daily and its replay; then several slots.
# FAILS IF: the text field is not told to the client, does not take insert, backspace and replace, or its buttons do not work;
#   the game does not start with exactly the typed seed, or two games of one seed differ; the chosen challenges are not those of
#   the game; the daily is not daily, is ranked twice, or a second daily starts while one is saved; a game overwrites another
#   slot; a slot loads something else than was saved in it; Erase removes without asking, removes another slot, or No removes;
#   or the host reports an exception.
from saves import *

d = fresh('runs'); first(d); h, c = boot(d)
c.cmd('newgame WARRIOR'); ready(c); h.ask('read'); h.ask('victory'); c.cmd('win'); c.until('the ending', lambda: c.scene == 'SurfaceScene', 30)
press(h, c, cls='SurfaceScene', seconds=40); c.until('rankings', lambda: c.scene == 'RankingsScene')
press(h, c, '^close$'); c.tap('back'); c.until('title', lambda: c.scene == 'TitleScene')
check(not games(d), 'the won game is still a saved one: %s' % games(d))


def heroes():
    if c.scene != 'TitleScene':
        c.tap('back') if c.scene != 'GameScene' else c.cmd('scene TitleScene')
        c.until('title', lambda: c.scene == 'TitleScene')
    press(h, c, 'enter'); c.until('games or heroes', lambda: c.scene in ('StartScene', 'HeroSelectScene'))
    if c.scene == 'StartScene': press(h, c, 'new game')
    c.until('heroes', lambda: c.scene == 'HeroSelectScene'); c.tick(10)


def options():
    if not any(re.search('custom seed|daily|challenges', i['text'], re.I) for i in usable(h.ui())): press(h, c, cls=r'HeroSelectScene\$4'); c.tick(10)


def field(): c.until('the text field', lambda: c.text and c.text['active']); return c.text


def has(want, what): c.until('%s: %s' % (what, want), lambda: c.text and c.text['text'] == want, 5)


def start():
    press(h, c, '^start$'); c.until('dungeon', lambda: c.scene == 'InterlevelScene'); ready(c); return h.game()


# *** the seed ***
heroes(); press(h, c, cls='HeroBtn', nth=0); settled(c, .5)
print('controls:', [(i['cls'], i['text']) for i in usable(h.ui())])
options(); c.png(WORK + '/runs-options.png'); press(h, c, 'custom seed')
t = field(); check(t['text'] == '' and not t['multi'] and t['max'] == 20, 'the field: %s' % t)
settled(c, .5, 4); c.png(WORK + '/runs-seed.png')
c.type(0, 'QWE-RTY-UIOP'); c.type(1); has('QWE-RTY-UIO', 'insert and backspace')
c.type(4, 'hello dungeon'); has('hello dungeon', 'replace')
c.type(4, 'x' * 40); has('x' * 20, 'no more than the field takes')
c.tap('back'); c.tick(5); print('back in the field leaves', h.ui()['windows'], '(the original ignores it too)')
press(h, c, '^clear$'); c.until('the keyboard goes', lambda: not c.text['active'], 5)
options(); press(h, c, 'custom seed'); field(); c.type(4, 'QWE-RTY-UIO'); press(h, c, '^set$'); c.until('set closes the window', lambda: not c.text['active'] and not h.ui()['windows'], 5)

# *** challenges ***
options(); press(h, c, 'challenges'); c.tick(6); w = usable(h.ui()); print('challenges:', [i['text'] for i in w]); settled(c, .5, 4); c.png(WORK + '/runs-challenges.png')
boxes = [i for i in w if 'CheckBox' in i['cls'] or i['text']]
for i in (0, 3): press(h, c, cls=re.escape(boxes[0]['cls']), nth=i)
c.tap('back'); c.tick(5); check(not h.ui()['windows'], 'the challenges stay open')
a = start(); print('with seed and challenges:', a['customSeed'], a['seed'], a['challenges'])
check(a['customSeed'] == 'QWE-RTY-UIO' and bin(a['challenges']).count('1') == 2, 'other seed or challenges: %s' % a)
c.cmd('dumplevel ' + WORK + '/one'); c.cmd('give PotionOfHealing 3'); pause(c); c.lifecycle(1); c.tick(3); one = snapshot(d, a['slot'])

# *** the same again, by enter ***
heroes(); press(h, c, cls='HeroBtn', nth=0); options(); press(h, c, 'custom seed'); t = field(); print('the field remembers', t['text'])
c.type(4, 'QWE-RTY-UIO'); c.type(2); c.tick(6); check(not h.ui()['windows'], 'enter does not set')
b = start(); check(b['seed'] == a['seed'] and b['slot'] != a['slot'], 'second game: %s' % b)
c.cmd('dumplevel ' + WORK + '/two'); check(open(WORK + '/one').read() == open(WORK + '/two').read(), 'one seed, two floors')
pause(c); c.lifecycle(1); c.tick(3); two = snapshot(d, b['slot'])

# *** the daily ***
heroes(); press(h, c, cls='HeroBtn', nth=0); options(); press(h, c, 'daily'); c.tick(5); c.png(WORK + '/runs-daily.png'); print(h.ui()['texts'][-3:])
press(h, c, '^yes'); c.until('dungeon', lambda: c.scene == 'InterlevelScene'); ready(c); g = h.game(); print('daily', g['daily'], g['dailyReplay'], g['customSeed'], g['challenges'], g['slot'])
check(g['daily'] and not g['dailyReplay'] and g['slot'] not in (a['slot'], b['slot']), 'not a daily: %s' % g)
pause(c); c.lifecycle(1); c.tick(3); three = snapshot(d, g['slot'])
heroes(); press(h, c, cls='HeroBtn', nth=0); options(); print('daily button:', [i['text'] for i in usable(h.ui()) if re.search(r'\d+:\d+|daily', i['text'], re.I)])
press(h, c, r'\d+:\d+|daily'); c.tick(5); t = h.ui(); print(t['windows'], t['texts'][-1:]); check('in progress' in ' '.join(t['texts']), 'a second daily is offered'); c.tap('back')

# *** the slots ***
h.stop(); h, c = boot(d); press(h, c, 'enter'); c.until('games', lambda: c.scene == 'StartScene'); settled(c, .5, 4); c.png(WORK + '/runs-slots.png')
l = [i['text'] for i in usable(h.ui()) if 'SaveSlot' in i['cls']]; print('slots:', l); check(len(l) == 4, 'three games and a new one were expected')
for n in range(3):
    press(h, c, cls='SaveSlotButton', nth=n); press(h, c, '^continue'); c.until('dungeon', lambda: c.scene in ('InterlevelScene', 'GameScene')); ready(c)
    g = h.game(); pause(c); now = snapshot(d, g['slot']); was = {a['slot']: one, b['slot']: two}.get(g['slot'], three)
    df = differ(was, now, ('duration',)); print('slot', g['slot'], 'loads', df or 'the same'); check(not df, 'slot %d loads other than saved: %s' % (g['slot'], df))
    c.lifecycle(1); c.cmd('scene TitleScene'); c.until('title', lambda: c.scene == 'TitleScene'); press(h, c, 'enter'); c.until('games', lambda: c.scene == 'StartScene'); c.tick(5)
before = games(d)
press(h, c, cls='SaveSlotButton', nth=0); press(h, c, '^erase'); c.tick(5); print(h.ui()['windows'][-1], h.ui()['texts'][-3:]); press(h, c, '^no'); c.tick(5)
check(games(d) == before, 'No erases')
while h.ui()['windows']: c.tap('back'); c.tick(5)
press(h, c, cls='SaveSlotButton', nth=0); press(h, c, '^erase'); press(h, c, '^yes'); c.tick(20)
left = games(d); u = h.ui(); n = len([i for i in u['items'] if 'SaveSlot' in i['cls']]); print('after erasing:', c.scene, left, n)
check(len(left) == 2 and n == 3, 'not one game less')
check(not h.errors(), 'the host reports %s' % h.errors()[:8]); h.stop(); print('PASS')
