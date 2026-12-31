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

import java.lang.reflect.Field;

/** Reads fields that the game keeps to itself. The core is not edited for the bridge, so this is how it looks in. */
public final class Fields {

	private Fields() {}

	/** fails at once if the game has changed, not later and in silence */
	public static Field of( Class<?> owner, String name ) {
		try {
			Field f = owner.getDeclaredField( name );
			f.setAccessible( true );
			return f;
		} catch (NoSuchFieldException e) {
			throw new IllegalStateException( owner.getName() + " has no field " + name, e );
		}
	}

	@SuppressWarnings("unchecked")
	public static <T> T get( Field f, Object owner ) {
		try {
			return (T)f.get( owner );
		} catch (IllegalAccessException e) {
			throw new IllegalStateException( e );
		}
	}

	public static float getFloat( Field f, Object owner ) {
		try {
			return f.getFloat( owner );
		} catch (IllegalAccessException e) {
			throw new IllegalStateException( e );
		}
	}

	public static int getInt( Field f, Object owner ) {
		try {
			return f.getInt( owner );
		} catch (IllegalAccessException e) {
			throw new IllegalStateException( e );
		}
	}

	public static boolean getBoolean( Field f, Object owner ) {
		try {
			return f.getBoolean( owner );
		} catch (IllegalAccessException e) {
			throw new IllegalStateException( e );
		}
	}
}
