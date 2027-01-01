/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.scenes;

import com.shatteredpixel.shatteredpixeldungeon.effects.BadgeBanner;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.effects.TargetedCell;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.Tilemap;
import com.watabou.noosa.Visual;

import java.lang.reflect.Field;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestScenes {

	/** the parts of a GameScene that the bridge shows. Made anew for every scene */
	public static final class Parts {
		public final GameScene scene;
		public final Group terrain, customTiles, levelVisuals, customTerrain, levelWallVisuals, customWalls, ripples,
				heaps, mobs, floorEmitters, emitters, effects, gases, spells, statuses, emoicons, overFogEffects,
				checkedCells, targetedCells, healthIndicators;
		public final Tilemap tiles, occlusion, terrainFeatures, raisedTerrain, walls;
		public final com.shatteredpixel.shatteredpixeldungeon.tiles.FogOfWar fog;
		public final Gizmo menu, status, boss, log, toolbar, attack, loot, action, resume, inventory;

		private Parts( GameScene s ) {
			scene = s;
			terrain = part( s, "terrain" );
			customTiles = part( s, "customTiles" );
			levelVisuals = part( s, "levelVisuals" );
			customTerrain = part( s, "customTerrain" );
			levelWallVisuals = part( s, "levelWallVisuals" );
			customWalls = part( s, "customWalls" );
			ripples = part( s, "ripples" );
			heaps = part( s, "heaps" );
			mobs = part( s, "mobs" );
			floorEmitters = part( s, "floorEmitters" );
			emitters = part( s, "emitters" );
			effects = part( s, "effects" );
			gases = part( s, "gases" );
			spells = part( s, "spells" );
			statuses = part( s, "statuses" );
			emoicons = part( s, "emoicons" );
			overFogEffects = part( s, "overFogEffects" );
			checkedCells = part( s, "checkedCells" );
			targetedCells = part( s, "targetedCells" );
			healthIndicators = part( s, "healthIndicators" );
			tiles = part( s, "tiles" );
			occlusion = part( s, "occlusion" );
			terrainFeatures = part( s, "terrainFeatures" );
			raisedTerrain = part( s, "raisedTerrain" );
			walls = part( s, "walls" );
			fog = part( s, "fog" );
			menu = part( s, "menu" );
			status = part( s, "status" );
			boss = part( s, "boss" );
			log = part( s, "log" );
			toolbar = part( s, "toolbar" );
			attack = part( s, "attack" );
			loot = part( s, "loot" );
			action = part( s, "action" );
			resume = part( s, "resume" );
			inventory = part( s, "inventory" );
		}
	}

	private static final Field SELECTOR = Fields.of( GameScene.class, "cellSelector" );
	private static final Field DEFAULT_LISTENER = Fields.of( GameScene.class, "defaultCellListener" );
	private static final Field FADER_LIGHT = Fields.of( PixelScene.Fader.class, "light" );
	private static final Field FADER = Fields.of( PixelScene.Fader.class, "INSTANCE" );

	private static final Field THREAD = Fields.of( InterlevelScene.class, "thread" );

	private QuestScenes() {}

	/**
	 * The star on a badge's banner takes a random number from the generator on top, which is the level's own while a floor
	 * is made on the other thread. In the original, whoever goes down just after a badge gets a floor that is not the
	 * seed's. So banners wait until the floor is done.
	 */
	public static void updateInterlevel( Runnable update ) {
		Thread thread = Fields.get( THREAD, null );
		boolean busy = thread != null && thread.isAlive();
		if (busy) for (int i = 0; i < BadgeBanner.showing.size(); i++) BadgeBanner.showing.get( i ).active = false;
		try {
			update.run();
		} finally {
			if (busy) for (int i = 0; i < BadgeBanner.showing.size(); i++) BadgeBanner.showing.get( i ).active = true;
		}
	}

	private static <T> T part( GameScene s, String name ) {
		return Fields.get( Fields.of( GameScene.class, name ), s );
	}

	/** null if the scene was left before it was complete, as happens without a hero */
	public static Parts parts( GameScene s ) {
		Parts p = new Parts( s );
		return p.toolbar == null ? null : p;
	}

	public static CellSelector selector() {
		return Fields.get( SELECTOR, null );
	}

	public static CellSelector.Listener defaultListener() {
		return Fields.get( DEFAULT_LISTENER, null );
	}

	/** the client points at cells itself, so nothing on the surface may reach the hidden 2D world behind it */
	public static void detachPointer( CellSelector s ) {
		s.target = new Visual( 0, 0, 0, 0 ) {
			@Override
			public boolean overlapsScreenPoint( int x, int y ) {
				return false;
			}
		};
	}

	private static final Field ACTORS = Fields.of( GameScene.class, "actorThread" );
	private static final Field CURRENT = Fields.of( Actor.class, "current" );
	private static final Field LOADER = Fields.of( InterlevelScene.class, "thread" );

	/**
	 * The game can hang for good where it marks cells that something is aimed at: TargetedCell.update() locks its group and
	 * then the list of cells, and GameScene.targetedCell(), on the thread of the actors, the list and then the group. So
	 * that group is updated apart from the others, with the list locked first.
	 */
	public static void update( Parts p, Runnable scene ) {
		p.targetedCells.active = false;
		try {
			scene.run();
		} finally {
			p.targetedCells.active = true;
		}
		synchronized (TargetedCell.cells) {
			p.targetedCells.update();
		}
	}

	/** waits for the actors to be done, or to wait for something themselves. False if a level is still being made */
	public static boolean settle( int millis ) {
		Thread loader = Fields.get( LOADER, null );
		if (loader != null && loader.isAlive()) return false;
		Thread actors = Fields.get( ACTORS, null );
		if (actors == null) return true;
		long end = System.nanoTime() + millis * 1_000_000L;
		while (true) {
			Thread.State s = actors.getState();
			if (s == Thread.State.WAITING || s == Thread.State.TIMED_WAITING || s == Thread.State.TERMINATED) return true;
			if (System.nanoTime() > end) return true;
			Thread.yield();
		}
	}

	/** what the actors are at, for reports of a game that hangs */
	public static String actors() {
		StringBuilder b = new StringBuilder();
		Object current = Fields.get( CURRENT, null );
		b.append( "actor " ).append( current == null ? "none" : current.getClass().getSimpleName() );
		if (current instanceof Char) {
			Char c = (Char)current;
			b.append( " at " ).append( c.pos );
			if (c.sprite != null) b.append( ", moving " ).append( c.sprite.isMoving ).append( ", visible " ).append( c.sprite.visible ).append( ", parent " ).append( c.sprite.parent != null )
					.append( "\n  " ).append( com.shatteredpixel.shatteredpixeldungeon.sprites.QuestSprites.state( c.sprite ) );
		}
		Thread t = Fields.get( ACTORS, null );
		if (t != null) {
			b.append( ", thread " ).append( t.getState() );
			for (StackTraceElement e : t.getStackTrace()) b.append( "\n  " ).append( e );
		}
		return b.toString();
	}

	public static boolean isFader( Gizmo g ) {
		return g instanceof PixelScene.Fader;
	}

	/** what fades in the scene at the moment, or null */
	public static Visual fader() {
		return Fields.get( FADER, null );
	}

	public static boolean faderLight( Visual fader ) {
		return Fields.getBoolean( FADER_LIGHT, fader );
	}
}
