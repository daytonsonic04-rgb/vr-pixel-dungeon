/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest;

import java.util.ArrayList;
import java.util.IdentityHashMap;

/**
 * Numbers for objects that have none. An object keeps its number as long as it is asked for in every round; the game
 * reuses particles and the like, and one that comes back after a pause is a new one to the client.
 */
class Ids {

	private static class Entry {
		Object object;
		int id;
		int n;
		int round;
	}

	private final IdentityHashMap<Object, Entry> map = new IdentityHashMap<>();
	private final ArrayList<Entry> live = new ArrayList<>();
	private final ArrayList<Entry> pool = new ArrayList<>();
	private int next;
	private int round;

	Ids( int first ) {
		next = first;
	}

	int get( Object o ) {
		return get( o, 1 );
	}

	/** the first of n numbers in a row */
	int get( Object o, int n ) {
		Entry e = map.get( o );
		if (e == null) {
			e = pool.isEmpty() ? new Entry() : pool.remove( pool.size() - 1 );
			e.object = o;
			map.put( o, e );
			live.add( e );
			e.id = next;
			e.n = n;
			next += n;
		} else if (e.n < n) {
			e.id = next;
			e.n = n;
			next += n;
		}
		e.round = round;
		return e.id;
	}

	/** the number, or -1 if there is none */
	int find( Object o ) {
		Entry e = map.get( o );
		return e == null ? -1 : e.id;
	}

	void endRound() {
		for (int i = live.size() - 1; i >= 0; i--) {
			Entry e = live.get( i );
			if (e.round != round) {
				map.remove( e.object );
				e.object = null;
				pool.add( e );
				Entry last = live.remove( live.size() - 1 );
				if (last != e) live.set( i, last );
			}
		}
		round++;
	}
}
