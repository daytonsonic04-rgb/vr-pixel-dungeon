#!/bin/bash
# usage: test-bridge.sh [-j N] [test...]     Tests the Java bridge with real hosts and a client that decodes everything.
# Tests: classes depths ui text hints sight wands ending turns connections slow floors playthrough speed (all of these if none is named), and load,
# which runs only when it is named: it measures time, and speed is judged on the Quest, not on the Mac. SEEDS="..." changes
# the seeds of floors, PLAY="CLASS:SEED ..." those of playthrough. Runs N parts side by side (default 4).
# Exits with 1 if a part fails. Every part has its own temporary data folder, port and host, and leaves its log, and
# its pictures, in the folder that is printed; KEEP=1 keeps that folder when all is well too.
#
# FAILS IF, for every part: a host does not start, stops, sends nothing for a minute, or reports an exception; or a
#   message breaks the format of quest/docs/PROTOCOL.md (leftover or missing bytes, unknown ids of textures, UI
#   rectangles outside the surface, bad LZ4 data, a tick without its end, NaN where a number is needed)
# classes      FAILS IF a hero class does not start a game; a Step does not move the hero by one cell, or is silent; a
#              click on a far cell does not walk; the inventory does not close and open; a click on a tab does not change
#              the window; a click beside a window does not close it; a Step behind the menu or the settings does not
#              move the hero by one cell, or closes them; one behind another window moves him; one while aiming does more than end that; a right click opens nothing; blows do not kill a
#              rat, or are not reported; aiming with a quickslot cannot be cancelled
# depths       FAILS IF on any depth 1..26, as entered, mapped, or with all secrets found, the client has another level,
#              terrain, visibility, hero, mob, heap, trap or plant than the game; or is told of an unknown cell, a secret
#              door, a hidden trap or a mob that the player cannot see; or a secret door shows a tile that walls never have;
#              a known cell has a tile that no picture has, raised grass where there is none or not where there is, or no wall a shadow
# ui           FAILS IF a scene is transparent; the dungeon shows on the surface; something is drawn outside all regions;
#              the dirty rectangles add up to another picture than the whole one; the hash misses a change; `mappicture` has another size than the floor, shows unknown
#              cells, leaves out seen ones, or changes the interface; the surface
#              does not take another size; Chinese, Russian or Japanese is not used. The pictures are for looking at
# text         FAILS IF in a first game the toolbar is missing at any time, also while the introduction ends; a first game explains mouse and keys instead of the stick (en, de); a text field is not announced, or typing, backspace, enter, closing the keyboard, replacing,
#              the maximal length or a second line do not work
# hints        FAILS IF the characters in reach are not exactly those next to the hero, a disguised mimic is given away, bow
#              and staff do not say how they aim, choosing an item is not told, or the danger tag does not bring a "focus"
#              event for each enemy each time, or it is not told that the hero has the Amulet, or told too early
# sight        FAILS IF a disguised mimic is not told with the picture, name and marks of the chest it imitates, or no longer once
#              it is out of view or wakes there; an enemy behind walls is not said to be only sensed; the ebony one is told at all; a creature is told that is not shown, or shown and not told; a ghost, a shopkeeper or an ally is not told as no enemy; one that
#              hunts is not said to see the hero, or one that is far away or looks for an invisible hero is; the ways in and down
#              are not told, told before they are found, or otherwise to a client that connects again
# wands        FAILS IF pointing the staff or an aimed wand at an enemy does not ask; No or B shoots or moves; Yes does not hit, or
#              moves the hero; an empty staff, a blow, the hero himself or a hero without a wand is asked about; the third
#              answer does not strike; or an aimed wand is not in the hand until it has shot
# turns        FAILS IF the process is killed without a word a moment after a step, a throw or in the middle of a long walk, and the
#              game that is continued is not where it was then; or if there is still a game to continue after the hero died
# ending       FAILS IF the picture of the run does not come after the hero died, covers the game over, comes twice or closes at once;
#              anything is kept without the button; the file is not what the window shows, without its buttons; or it is kept twice
# connections  FAILS IF a wrong token is accepted; the host listens on a network address; the state after coming back is
#              another one; a second client does not take over; pausing does not save or does not stop the hero; quitting
#              does not end the process with 0; the saved game does not load as it was
# slow         FAILS IF the game slows down, or any answer is lost, late or out of order, while the client does not read;
#              or the state is wrong after that
# load         (only when named) FAILS IF, on the title, standing, stepping, playing, in a window or among a crowd, there are under 55 ticks a
#              second or none for 250 ms; or the world, the UI, the processor time or the allocations of the game's thread
#              pass the limits in BridgeTests.load(); or the median step takes over 50 ms to show, or one in 20 over 100 ms.
#              It measures, so run it alone on a machine that is not busy
# floors       FAILS IF any of the 26 floors of a seed differs, in terrain, mobs, items, traps, plants or decorations, from
#              what the original game class makes in a process of its own without any class of the bridge. (Both with a
#              journal that has been read: where the guidebook lies for new players does not come from the seed in the
#              original either.)
# playthrough  FAILS IF the bot does not get from depth 1 through all 26 with the Amulet to an ending, by input alone; or
#              nothing changes for 2 minutes of game time; or a floor differs in any line from the one the original makes
#              in a process of its own from the game as it was saved when the hero left the floor before (what was
#              played changes floors in the original too: no artifact comes twice); or an expected event, like a dead
#              boss, is missing
# speed        FAILS IF the floors that a game at normal speed makes on its way down differ from those of a fast one,
#              or from those of the original
set -u
root="$(cd "$(dirname "$0")/../.." && pwd)"
source "$root/quest/tools/env.sh"
jobs=4
[ "${1:-}" = -j ] && { jobs="$2"; shift 2; }
default="classes depths ui text hints sight wands ending turns connections slow floors playthrough speed"
all="$default load"
tests="${*:-$default}"
for t in $tests; do case " $all " in *" $t "*) ;; *) echo "no test '$t'; there are: $all" >&2; exit 2 ;; esac; done

BUILD_ONLY=1 "$root/quest/tools/run-host.sh" || { echo "FAIL build"; exit 1; }
out="$(mktemp -d "${TMPDIR:-/tmp}/spdvr-bridge.XXXXXX")"
# a copy, because someone else may build while this runs
cp "$root"/quest/desktop-host/build/libs/spdvr-host.jar "$root"/quest/desktop-host/build/libs/spdvr-host-tests.jar "$out"/ || exit 1
echo "logs and pictures: $out"

SEEDS="${SEEDS:-WARRIOR:AAA-AAA-AAA MAGE:HEL-LOW-RLD ROGUE:QUE-STV-RXX HUNTRESS:ZZZ-ZZZ-ZZZ DUELIST:SPD-SPD-SPD CLERIC:BCD-FGH-JKL}"
PLAY="${PLAY:-WARRIOR:AAA-BBB-CCC MAGE:DDD-EEE-FFF ROGUE:JJJ-KKK-LLL HUNTRESS:GGG-HHH-III DUELIST:MMM-NNN-OOO CLERIC:PPP-QQQ-RRR}"

run() { # run <name> <main class> <args>
  local name="$1" main="$2"; shift 2
  "$JAVA_HOME/bin/java" $FIRST $HASH -Xmx512m -Dfile.encoding=UTF-8 -Djava.awt.headless=true "-Dspdvr.jar=$OUT/spdvr-host.jar" \
      -cp "$OUT/spdvr-host-tests.jar:$OUT/spdvr-host.jar" "com.shatteredpixel.shatteredpixeldungeon.quest.desktop.$main" "$@" > "$OUT/$name.log" 2>&1
}
part() {
  local name="$1" what="$2"; shift 2
  FIRST= HASH=
  if [ "$what" = floors ] || [ "$what" = autoplay ] || [ "$what" = speed ]; then
    # The original goes through some maps of objects by their identity hash (ShopRoom.ChooseBag, CrystalPathRoom), so that
    # a few items per run depend on the Java VM and not on the seed: it differs from itself with another hash mode. One
    # fixed mode for both sides makes that equal, and all else has to be.
    HASH="-XX:+UnlockExperimentalVMOptions -XX:hashCode=2"
    [ "$(uname)" = Darwin ] && FIRST=-XstartOnFirstThread
    run "$name-original" VanillaFloors "$OUT/$name-original/data" "$OUT/$name-original/floors" \
      "$([ "$what" = floors ] && echo "$1" || echo "$1:$2")" \
      || { echo "FAIL $name: the original game made no floors"; tail -5 "$OUT/$name-original.log"; return 1; }
    FIRST=
    if [ "$what" = floors ]; then set -- "$OUT/$name-original/floors" "$@"; else set -- "$@" "$OUT/$name-original/floors"; fi
  fi
  if run "$name" BridgeTests "$what" "$OUT/$name" "$@" && grep -q '^PASS' "$OUT/$name.log"; then
    echo "PASS $name $(grep -o '([0-9]* s)$' "$OUT/$name.log" | tail -1)$(grep '^  ' "$OUT/$name.log" | grep -v 'host:\|visuals' | cut -c1-140 | sed 's/^ */; /' | tr -d '\n')"
  else
    echo "FAIL $name: $(grep '^FAIL' "$OUT/$name.log" | head -1 | cut -c1-400) (see $OUT/$name.log)"
    return 1
  fi
}
export -f run part
export OUT="$out" JAVA_HOME

parts=()
for t in $tests; do
  case $t in
    classes) parts+=("classes-1 classes WARRIOR,MAGE,ROGUE" "classes-2 classes HUNTRESS,DUELIST,CLERIC") ;;
    depths) parts+=("depths-1 depths SECRET-S 1 9" "depths-2 depths SECRET-S 10 18" "depths-3 depths SECRET-S 19 26") ;;
    floors) i=0; for s in $SEEDS; do i=$((i+1)); parts+=("floors-$i floors $s"); done ;;
    playthrough) i=0; for s in $PLAY; do i=$((i+1)); parts+=("playthrough-$i autoplay ${s%%:*} ${s#*:} 1000"); done ;;
    speed) parts+=("speed speed ROGUE FAS-TSL-OWW 3") ;;
    *) parts+=("$t $t") ;;
  esac
done
printf '%s\0' "${parts[@]}" | xargs -0 -n 1 -P "$jobs" bash -c 'part $0'
result=$?
if [ $result = 0 ]; then
  echo "all passed"
  [ "${KEEP:-}" = 1 ] || rm -rf "$out"
else
  echo "FAILED"; exit 1
fi
