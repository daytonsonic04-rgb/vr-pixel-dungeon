/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.tiles;

import com.shatteredpixel.shatteredpixeldungeon.levels.Terrain;
import com.watabou.noosa.Tilemap;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestTiles {

	private static final boolean[] WALL = new boolean[256];

	static {
		for (int i = 0; i < 256; i++) WALL[i] = DungeonTileSheet.wallStitcheable( i );
		//would say so anyway, but this is what must not go wrong
		WALL[Terrain.SECRET_DOOR] = true;
	}

	private QuestTiles() {}

	public static Tilemap shown( CustomTilemap t ) {
		return t.vis;
	}

	/** whether the fog treats it as a wall */
	public static boolean wall( int terrain ) {
		return WALL[terrain & 0xFF];
	}

	/** the tile of a stair or ladder, without what special rooms draw over it */
	public static int way( int terrain ) {
		return DungeonTileSheet.directVisuals.get( terrain == Terrain.ENTRANCE_SP ? Terrain.ENTRANCE : terrain, -1 );
	}

	public static byte[] variance() {
		return DungeonTileSheet.tileVariance;
	}

	private static final java.lang.reflect.Field TO_UPDATE = com.shatteredpixel.shatteredpixeldungeon.quest.Fields.of( FogOfWar.class, "toUpdate" );

	/** whether the game wants the fog to be drawn anew since the last call. Nobody else looks, as it is never drawn */
	public static boolean fogChanged( FogOfWar fog ) {
		synchronized (fog) {
			java.util.ArrayList<?> areas = com.shatteredpixel.shatteredpixeldungeon.quest.Fields.get( TO_UPDATE, fog );
			if (areas.isEmpty()) return false;
			areas.clear();
			return true;
		}
	}
}
