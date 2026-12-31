/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.watabou.gltextures;

import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;

import java.lang.reflect.Field;
import java.util.HashMap;
import java.util.Map;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestTextures {

	private static final Field ALL = Fields.of( TextureCache.class, "all" );

	private QuestTextures() {}

	/** what the game knows a texture by, or null */
	public static Object key( SmartTexture t ) {
		synchronized (TextureCache.class) {
			HashMap<Object, SmartTexture> all = Fields.get( ALL, null );
			for (Map.Entry<Object, SmartTexture> e : all.entrySet()) {
				if (e.getValue() == t) return e.getKey();
			}
		}
		return null;
	}
}
