#!/usr/bin/env python3
# VR Pixel Dungeon: coverage check.
# Copyright (C) 2026 the VR Pixel Dungeon contributors
# This program is free software: you can redistribute it and/or modify it under the terms of the GNU General
# Public License as published by the Free Software Foundation, either version 3 of the License, or (at your
# option) any later version. It is distributed WITHOUT ANY WARRANTY; see <https://www.gnu.org/licenses/>.
"""Recounts the source tree and checks that each player-facing class is named in the coverage documents.
Usage: python3 quest/docs/coverage/verify.py   Exit code 1 if a class is missing."""
import pathlib, re, sys

HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SPD = ROOT / "core/src/main/java/com/shatteredpixel/shatteredpixeldungeon"
DOC = "\n".join(p.read_text() for p in [HERE.parent / "COVERAGE.md", *sorted(HERE.glob("*.md"))])
WORDS = set(re.findall(r"[A-Za-z0-9_]+", DOC))
RECURSIVE = ["scenes", "windows", "ui", "effects", "items", "plants", "journal", "actors/mobs", "actors/blobs",
             "actors/buffs", "actors/hero/abilities", "actors/hero/spells", "levels/traps", "levels/rooms/special",
             "levels/rooms/secret", "levels/rooms/quest", "levels/rooms/sewerboss", "tiles"]
FLAT = ["levels"]
SKIP = {"ui/changelist"}

def src(rel): return (SPD / rel).read_text(encoding="utf-8")

def body(text, start, end):
    i = text.index(start); return text[i:text.index(end, i)]

missing, total = [], 0
print("java files:", sum(1 for d in ("core", "SPD-classes") for _ in (ROOT / d / "src/main/java").rglob("*.java")))
for rel in RECURSIVE + FLAT:
    files = sorted((SPD / rel).glob("*.java") if rel in FLAT else (SPD / rel).rglob("*.java"))
    files = [f for f in files if not any(str(f.relative_to(SPD)).startswith(s) for s in SKIP)]
    lost = [str(f.relative_to(SPD)) for f in files if f.stem not in WORDS]
    total += len(files); missing += lost
    print(f"{rel:24} {len(files):4} classes, {len(lost)} not named")

maps = set()
for f in SPD.rglob("*.java"):
    maps |= set(re.findall(r"class (\w+) extends CustomTilemap", f.read_text(encoding="utf-8")))
wnds = set()
for f in SPD.rglob("*.java"):
    wnds |= set(re.findall(r"class (Wnd\w+)", f.read_text(encoding="utf-8")))
actions = set(re.findall(r'new SPDAction\( *"(\w+)"', src("SPDAction.java")))
terrain = set(re.findall(r"public static final int ([A-Z_]+)\s*= *\d+;", src("levels/Terrain.java")))
flags = {t for t in terrain if re.search(rf"\b{t}\s*= *0x", src("levels/Terrain.java"))}
hero = {n for r in ("actors/hero/HeroClass.java", "actors/hero/HeroSubClass.java")
        for n in re.findall(r"^\t([A-Z]+)\(", src(r), re.M)} - {"NONE"}
states = set(re.findall(r"[A-Z]+", body(src("sprites/CharSprite.java"), "enum State {", "}").split("{")[1]))
for name, group in (("custom tilemaps", maps), ("Wnd classes", wnds), ("actions", actions), ("terrain ids", terrain - flags),
                    ("hero classes and subclasses", hero), ("sprite states", states)):
    lost = sorted(g for g in group if g not in WORDS)
    print(f"{name:28} {len(group):4}, not named: {lost}")
    missing += lost

assets = src("Assets.java")
print("music constants:", len(re.findall(r'"music/', assets)), " files:", len(list((ROOT / "core/src/main/assets/music").iterdir())))
print("sound constants:", len(re.findall(r'"sounds/', assets)), " files:", len(list((ROOT / "core/src/main/assets/sounds").iterdir())))
used = set()
for f in SPD.rglob("*.java"):
    used |= set(re.findall(r"Assets\.Sounds\.([A-Z_]+)", f.read_text(encoding="utf-8")))
print("sound cues referenced:", len(used))
badges = body(src("Badges.java"), "public enum Badge {", ";")
print("badges:", len(re.findall(r"^\t\t([A-Z_0-9]+)\s*[(,;]", badges + ";", re.M)))
talents = body(src("actors/hero/Talent.java"), "public enum Talent {", ";\n")
print("talents:", len(re.findall(r"\b[A-Z_]+\(\d+", talents)))
recipes = src("items/Recipe.java")
for n in ("one", "two", "three"):
    print(f"{n}-ingredient recipes:", body(recipes, f"Recipe[] {n}IngredientRecipes", "};").count("new ") - 1)

def calls(pattern):
    return sum(len(re.findall(pattern, f.read_text(encoding="utf-8"))) for f in SPD.rglob("*.java"))
print("selectCell calls (incl. default listener):", calls(r"(?<!void )\bselectCell\("))
print("selectItem calls:", calls(r"GameScene\.selectItem"))
print("flash calls:", calls(r"GameScene\.flash\("), " fadeOut calls:", calls(r"\.fadeOut\("), " openURI calls:", calls(r"openURI\("))
print(f"checked {total} classes; missing {len(missing)}")
for m in missing: print("MISSING", m)
sys.exit(1 if missing else 0)
