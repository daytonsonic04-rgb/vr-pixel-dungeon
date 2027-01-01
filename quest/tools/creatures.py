#!/usr/bin/env python3
# VR Pixel Dungeon. Copyright (C) 2026 the VR contributors. GPLv3 or later; see LICENSE.txt. No warranty.
# Writes the tours quest/tools/shots/creatures-1.txt ... creatures-8.txt, which photograph all 104 characters, each in the real
# game, one after another in an empty hall ("debug stage", "debug place", "debug act": Debug.java).
#   creatures.py                                                     writes the tours again after a change of the table below
#   unity-shots.sh -j 3 <folder> creatures-{1,2,3,4,5,6,7,8}         runs them; pictures: <folder>/creatures-N/<NNN>-<name>/
# One group per judge. In a character's folder: 1-run, 2-idle (3 over one period), 3-top (tabletop), 4-<special>, 5-attack, 6-die.
import os, re

class C:
	def __init__(self, n, name, cls, body, how="", idle=4, dist=2, fov=60, pitch=18, top=45, moves=True, attack=True, die=True,
			special=(), shown=None, near=1, hidden=None, near_fov=80, near_pitch=24, attack_anim="Attack", extra=()):
		self.__dict__.update(locals())
	@property
	def folder(self): return "%03d-%s" % (self.n, re.sub(r"[^a-z0-9]+", "-", self.name.lower()).strip("-"))
	@property
	def seen(self): return self.shown or self.cls.split("$")[-1]

# a special: name, debug act ..., the animation to wait for (None: the game shows none), seconds of film, distance (None: where it is)
Z = ("zap", "zap", "Zap", 1.0, None)
def far(name="shoot", anim="Zap", dist=3): return (name, "attack", anim, 1.1, dist)
still = dict(moves=False)
boss = dict(dist=3, fov=85, pitch=0, top=60, near=1, near_fov=90, near_pitch=0)   # from two cells away he shoots instead of striking
big = dict(dist=3, pitch=12, near=2, near_fov=70, near_pitch=14)
npc = dict(moves=False, attack=False, die=False)
giant = dict(dist=3, fov=75, pitch=8, top=60, near=2, near_fov=80, near_pitch=10)

ALL = [
	C(7, "Rat", "Rat", "rat:0"), C(8, "Albino rat", "Albino", "rat:1"), C(9, "Fetid rat", "FetidRat", "rat:2"),
	C(10, "Rat King", "RatKing", "ratking:0", moves=False, die=False),
	C(11, "Snake", "Snake", "snake:0", idle=3), C(12, "Gnoll scout", "Gnoll", "gnoll:0"), C(13, "Gnoll exile", "GnollExile", "gnoll:1"),
	C(14, "Gnoll trickster", "GnollTrickster", "gnoll:2", special=[far("throw", "Attack|Zap|Other")]),
	C(15, "Crab", "Crab", "crab:0", idle=2.8), C(16, "Hermit crab", "HermitCrab", "crab:1", idle=4.6), C(17, "Great crab", "GreatCrab", "crab:2"),
	C(18, "Swarm of flies", "Swarm", "swarm:0", idle=3.2), C(19, "Slime", "Slime", "slime:0"), C(20, "Caustic slime", "CausticSlime", "slime:1"),
	C(21, "Goo", "Goo", "goo:0", special=[("pump", "call pumpUp 2", "Other", 2, None), ("burst", "play pumpAttack", "Other|Zap", 1.2, None)]),
	C(22, "Sad ghost", "GhostHero", "ghost:0", "foe", idle=4.8), C(23, "Skeleton", "Skeleton", "skeleton:0"),
	C(24, "Bearded skeleton", "VaultSkeleton", "skeleton:1"), C(25, "Thief", "Thief", "thief:0", idle=4.5), C(26, "Bandit", "Bandit", "thief:1", idle=4.5),
	C(27, "DM-100", "DM100", "dm100:0", special=[Z]), C(28, "Prison guard", "Guard", "guard:0", special=[("chain", "call chain hero", None, 1.2, 4)]),
	C(29, "Necromancer", "Necromancer", "necromancer:0", idle=4.5, attack=False, special=[("cast", "summon", "Zap|Other", 2.2, None)]),
	C(30, "Spectral necromancer", "SpectralNecromancer", "necromancer:1", idle=4.5, attack=False, special=[("cast", "summon", "Zap|Other", 2.2, None)]),
	C(31, "Wraith", "Wraith", "wraith:0"), C(32, "Tormented spirit", "TormentedSpirit", "wraith:1"),
	C(33, "Wandmaker", "Wandmaker", "wandmaker:0", idle=4.8, **npc), C(34, "Rot heart", "RotHeart", "rot_heart:0", idle=2.8, attack=False, **still),
	C(35, "Rot lasher", "RotLasher", "rot_lasher:0", **still), C(36, "Tengu", "Tengu", "tengu:0", special=[("throw", "attack", "Zap", 1.0, 3)]),
	C(37, "Bat", "Bat", "bat:0", idle=3), C(38, "Brute", "Brute", "brute:0"), C(39, "Armoured brute", "ArmoredBrute", "brute:1"),
	C(40, "Gnoll shaman red", "Shaman$RedShaman", "shaman:0", special=[Z]), C(41, "Gnoll shaman blue", "Shaman$BlueShaman", "shaman:1", special=[Z]),
	C(42, "Gnoll shaman purple", "Shaman$PurpleShaman", "shaman:2", special=[Z]),
	C(43, "Spider", "Spinner", "spinner:0", idle=3.2, special=[Z]), C(44, "Fungal spider", "FungalSpinner", "fungal_spinner:0", idle=3.2, special=[Z]),
	C(45, "DM-200", "DM200", "dm200:0", idle=2.4, special=[Z]), C(46, "DM-201", "DM201", "dm200:1", idle=5, moves=False, special=[Z]),
	C(47, "DM-300", "DM300", "dm300:0", idle=2.4, special=[("gas", "zap", "Zap", 1.1, None), ("slam", "call slam hero", "Other", 1.1, None)], **{**giant, "near": 1}),
	C(48, "Pylon", "Pylon", "pylon:0", attack=False, special=[("activated", "call activate", None, 1, None), ("spark", "attack", "Attack", 1, None)], **still),
	C(49, "Troll blacksmith", "Blacksmith", "blacksmith:0", idle=3.2, **npc),
	C(50, "Crystal guardian", "CrystalGuardian", "crystal_guardian:0-2", idle=3.5, special=[("crumple", "call crumple", "Other|Die", 1, None)]),
	C(51, "Crystal wisp", "CrystalWisp", "crystal_wisp:0-2", idle=6.3, special=[Z]),
	C(52, "Crystal spire", "CrystalSpire", "crystal_spire:0-2", attack=False, pitch=10, **still),
	C(53, "Gnoll guard", "GnollGuard", "gnoll_guard:0", special=[far("lunge", "Attack", 2)]),
	C(54, "Gnoll sapper", "GnollSapper", "gnoll_sapper:0", special=[Z]), C(55, "Gnoll geomancer", "GnollGeomancer", "gnoll_geomancer:0", special=[Z], **big),
	C(56, "Fungal sentry", "FungalSentry", "fungal_sentry:0", special=[far()], **still, **{**big, "near": 1}), C(57, "Fungal core", "FungalCore", "fungal_core:0", idle=5, **still, **giant),
	C(58, "Ghoul", "Ghoul", "ghoul:0", special=[("crumple", "call crumple", "Other|Die", 1, None)]),
	C(59, "Fire elemental", "Elemental$FireElemental", "elemental:0:0-13", idle=3.2, special=[Z]),
	C(60, "Newborn fire elemental", "Elemental$NewbornFireElemental", "elemental:0:14-27", idle=2.4, attack=False, special=[Z]),
	C(61, "Frost elemental", "Elemental$FrostElemental", "elemental:0:28-41", idle=4.5, special=[Z]),
	C(62, "Shock elemental", "Elemental$ShockElemental", "elemental:1:0-13", special=[Z]),
	C(63, "Chaos elemental", "Elemental$ChaosElemental", "elemental:1:14-27", idle=2.4, special=[Z]),
	C(64, "Warlock", "Warlock", "warlock:0", special=[Z]), C(65, "Monk", "Monk", "monk:0", special=[("kick", "play kick", "Attack|Other", 1, 1)]),
	C(66, "Senior monk", "Senior", "monk:1", special=[("kick", "play kick", "Attack|Other", 1, 1)]),
	C(67, "Golem", "Golem", "golem:0", special=[Z], **big), C(68, "Imp", "Imp", "imp:0", idle=5.4, **npc),
	C(69, "Dwarf King's undead", "DwarfKing$DKGhoul", "undead:0", "sprite=UndeadSprite"), C(70, "King of Dwarves", "DwarfKing", "king:0", idle=3.5),
	C(71, "Ripper demon", "RipperDemon", "ripper:0", idle=3.2, attack_anim="Attack|Other", special=[("stab", "play stab", "Other", 1, 1),
		("crouch", "call leapPrep hero", "Other", 1.5, 4), ("leap", "leap @8,10", "Other", 1, None)]),
	C(72, "Demon spawner", "DemonSpawner", "spawner:0", **still), C(73, "Succubus", "Succubus", "succubus:0", idle=5),
	C(74, "Evil eye", "Eye", "eye:0", idle=4.5, pitch=8, near=2, special=[("charge", "call charge hero", "Other", 2.4, None), ("gaze", "zap", "Zap", 1.1, None)]),
	C(75, "Scorpio", "Scorpio", "scorpio:0", idle=3.5, special=[far()]), C(76, "Acidic scorpio", "Acidic", "scorpio:1", idle=3.5, special=[far()]),
	C(77, "Yog-Dzewa", "YogDzewa", "yog:0", idle=5, moves=False, **giant), C(78, "Yog's larva", "YogDzewa$Larva", "larva:0", idle=4.2),
	*[C(79 + i, "Yog fist " + k, "YogFist$%sFist" % k.capitalize(), "yog_fists:%d" % i, idle=3, special=[Z], **big)
		for i, k in enumerate(["burning", "soiled", "rotting", "rusted", "bright", "dark"])],
	C(85, "Piranha", "Piranha", "piranha:0", "water"), C(86, "Phantom piranha", "PhantomPiranha", "piranha:1", "water"),
	C(87, "Mimic", "Mimic", "mimic:0:3-15", hidden="CHEST"), C(88, "Golden mimic", "GoldenMimic", "mimic:1:3-15", hidden="LOCKED_CHEST"),
	C(89, "Crystal mimic", "CrystalMimic", "mimic:2:3-15", hidden="CRYSTAL_CHEST"), C(90, "Ebony mimic", "EbonyMimic", "mimic:3:3-15", hidden="CHEST"),
	C(91, "Animated statue", "Statue", "statue:0", idle=3.5),
	C(92, "Sentry", "Sentry", "sentry:0", attack=False, die=False, special=[("charge", "call charge", None, 1, None), ("ray", "zap", None, 1, None)], **still),
	C(93, "Guardian", "EarthGuardian", "guardian:0", "foe", idle=3.5),
	*[C(94 + i, "Vault %s elemental boss" % k, "VaultBossElemental", "vault_boss_elemental:%d" % i, "form=" + k.upper(), idle=(3.2, 4, 2.4)[i],
		special=[("zap", "bolt", "Zap", 1.1, None), ("operate", "operate", "Operate", 1.3, None)], **boss) for i, k in enumerate(["fire", "frost", "shock"])],
	C(97, "Shopkeeper", "Shopkeeper", "shopkeeper:0", idle=3.6, **npc), C(98, "Sheep", "Sheep", "sheep:0", **npc),
	C(99, "Bee", "Bee", "bee:0", "foe", idle=3), C(100, "Spirit hawk", "HawkAlly", "spirit_hawk:0", "foe", idle=3, pitch=4, near_pitch=4),
	C(101, "Ninja log", "NinjaLog", "ninja_log:0", moves=False, attack=False), C(102, "Lotus", "Lotus", "lotus:0", moves=False, attack=False),
	C(103, "Ward", "Ward", "wards:0", "tier=3", moves=False, attack=False, special=[("zap", "zap", None, 1, None)]),
	C(104, "Ward sentry", "Ward", "wards:0", "tier=5", moves=False, attack=False, special=[("zap", "zap", None, 1, None)]),
]
HEROES = ["Warrior", "Mage", "Rogue", "Huntress", "Duelist", "Cleric"]
DEPTH = 4   # the hall is made of the walls and floor of this depth; of five tried the brightest

HEAD = """# Characters %d to %d, each placed in the real game and photographed. Written by quest/tools/creatures.py; change that, not this.
# FAILS IF: a character does not appear with the right row of its sheet and a 3D body of its own, does not do what it is told (attack,
# spell, run), the host refuses a command, or an error is logged.
# LOOK, wrong is: pink, black, holes, parts missing or apart, sunk or floating (but flyers); its front not towards the player; the
# three idle pictures the same though its pixel sprite moves, or more movement than the sprite has; an attack that does not reach out
# or jumps between pictures; feet that slide on the run; a body that is gone at once when it dies; colours unlike the original.
# For wards, lotus, crystal spire and sentry the idle pictures must be the SAME: they stand still.
"""
START = "hands on\nhand right 0.25 1.15 0.35\nhand left -0.25 1.15 0.35\nlimit 600\nbare on\nuntil ui 60\n"
HALL = "until ingame 60\nuntil settled 60\nuntil shown 30\ndebug stage\nwait 0.5\nuntil settled 60\n"

def film(o, name, act, cls, anim, seconds):
	o.append("film start %s 9" % name)
	o.append("wait 0.12")
	o.append("debug act " + act)
	if anim: o.append("until anim %s %s 3" % (cls, anim))
	o.append("wait %g" % seconds)
	o.append("film stop")

def creature(c):
	o = ["# ---- %d %s" % (c.n, c.name), "say %s" % c.folder]
	d = c.folder + "/"
	def place(dist):
		o.append(("debug place %s @8,%d %s" % (c.cls, 11 - dist, c.how)).strip())
		o.append("until body %s 10" % c.body)
	def eyes(near=False):   # not "cam cell": his hands would stay where his eyes were, and the rays that end there would go past him
		o.append("cam first 0 %g %g" % ((c.near_pitch, c.near_fov) if near else (c.pitch, c.fov)))
	if c.hidden:
		o += ["debug place %s @7,9 hidden" % c.cls, "debug chest %s @9,9" % c.hidden, "wait 0.6", "expect char Chest", "cam cell 8 11 0.83 0 22 60",
			"film start %s0-hidden-left-chest-right 1.2" % d, "wait 7", "film stop"]
	if c.moves:
		place(c.dist + 3); eyes()
		o += ["wait 0.4", "film start %s1-run 20" % d, "debug act run @8,%d" % (11 - c.dist), "until anim %s Run 3" % c.seen, "wait 0.45", "film stop"]
	else:
		place(c.dist); eyes()
	o += ["until settled 20", "expect body " + c.body, "wait 0.6"]
	for i in range(3): o += ["shot %s2-idle-%d.jpg" % (d, i + 1)] + (["wait %g" % (c.idle / 3)] if i < 2 else [])
	o += ["mode diorama", "wait 1.4", "cam cell 10.6 11.2 2.2 -57 27 %g" % c.top, "wait 0.3", "shot %s3-top.jpg" % d, "cam first 0 0", "mode first", "wait 0.7"]
	where = c.dist
	for name, act, anim, seconds, dist in c.special:
		dist = dist or where
		if dist != where: place(dist); o.append("wait 0.5")
		where = dist
		eyes(dist < 2)
		if act == "summon":   # as Necromancer does it: the spell, then it holds it
			o += ["debug act set summoningPos @10,9", "debug act set summoning true"]; act = "zap"
		if act == "bolt": o.append("debug act set spTargetCell @8,11"); act = "zap"
		film(o, "%s4-%s" % (d, name), act, c.seen, anim, seconds)
	if c.attack:
		place(c.near); eyes(True); o.append("wait 0.6")
		film(o, d + "5-attack", "attack", c.seen, c.attack_anim, 0.95)
	if c.die:   # further away: many fall forward
		place(c.dist); eyes()
		o += ["wait 0.6", "debug act die", "wait 0.18", "shot %s6-die-1.jpg" % d, "wait 0.5", "shot %s6-die-2.jpg" % d]
	return o

def hero(n, name):
	d = "%03d-%s/" % (n, name.lower()); body = name.lower() + ":1"; side = "cam cell 9.9 9.5 1.1 -128 16 60"
	o = ["# ---- %d %s: seen from outside" % (n, name), "say " + d]
	if n > 1: o += ["debug newgame %s AAA-AAA-AAA" % name.upper(), "wait 1", HALL.rstrip()]   # the warrior is there already
	else: o += ["debug stage", "wait 0.5"]
	o += ["mode diorama", "wait 1.4", "until body %s 10" % body, side, "debug act hero attack", "wait 1.2"]   # he turns to the north
	for i in range(3): o += ["shot %s2-idle-%d.jpg" % (d, i + 1)] + (["wait 1.5"] if i < 2 else [])
	# he may have turned either way
	o += ["cam cell 6.1 12.5 1.1 52 16 60", "shot %s2-other-side.jpg" % d]
	o += ["cam cell 10.2 9.2 2 -129 27 45", "wait 0.3", "shot %s3-top-1.jpg" % d, "cam cell 5.8 12.8 2 51 27 45", "shot %s3-top-2.jpg" % d]
	o += ["cam cell 10 14.5 1.6 -5 22 60", "film start %s1-run 20" % d, "cell 11 11", "until anim Hero Run 3", "until at 11 11 10", "film stop"]
	o += ["debug place Rat @8,10", "until body rat:0 10", side, "wait 0.8"]
	film(o, d + "5-attack", "hero attack", "Hero", "Attack", 0.9)
	for act, anim in (("zap", "Zap"), ("operate", "Operate"), ("call read", "Other")):
		film(o, d + "4-" + act.split()[-1], "hero " + act, "Hero", anim, 1.0)
		o.append("debug act hero idle")
	return o + ["debug act hero die", "wait 0.25", "shot %s6-die-1.jpg" % d, "wait 0.6", "shot %s6-die-2.jpg" % d, "cam first 0 0", "mode first"]

def main():
	shots = os.path.join(os.path.dirname(os.path.abspath(__file__)), "shots")
	assert [c.n for c in ALL] == list(range(7, 105))
	for g in range(1, 9):
		first, last = g * 13 - 12, g * 13
		o = [HEAD % (first, last) + START.rstrip()]
		o += ["debug newgame WARRIOR AAA-AAA-AAA", "wait 1", "until ingame 60", "until settled 60", "debug goto %d" % DEPTH, "until depth %d 90" % DEPTH, HALL.rstrip()]
		for c in ALL:
			if first <= c.n <= last: o += creature(c)
		for i, h in enumerate(HEROES):   # last, as the first takes over the game above: there is only room for six
			if first <= i + 1 <= last: o += hero(i + 1, h)
		with open(os.path.join(shots, "creatures-%d.txt" % g), "w") as f: f.write("\n".join(o) + "\n")

main()
