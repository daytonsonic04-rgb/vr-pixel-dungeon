/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.actors.buffs;

import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;

import java.lang.reflect.Field;

/** Opens what is private to buffs, for the bridge. */
public final class QuestBuffs {

	private static final Field HUNGER = Fields.of( Hunger.class, "level" );

	private QuestBuffs() {}

	/** 0 fed, 1 starving */
	public static float hunger( Hunger h ) {
		return h == null ? 0 : Math.max( 0, Math.min( 1, Fields.getFloat( HUNGER, h ) / Hunger.STARVING ) );
	}

	public static void satisfy( Hunger h ) {
		h.satisfy( Hunger.STARVING );
	}
}
