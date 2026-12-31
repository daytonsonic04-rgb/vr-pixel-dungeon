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

import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.blobs.Blob;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.Heap;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.features.LevelTransition;
import com.shatteredpixel.shatteredpixeldungeon.levels.traps.Trap;
import com.shatteredpixel.shatteredpixeldungeon.plants.Plant;
import com.shatteredpixel.shatteredpixeldungeon.tiles.CustomTilemap;

import java.util.ArrayList;
import java.util.Collections;
import java.util.List;

/**
 * Writes all that generation decides about a level as text, to compare levels with each other. It uses nothing but the
 * game itself, so that it also works without the bridge.
 */
public final class LevelDump {

	private LevelDump() {}

	public static String dump( Level level ) {
		StringBuilder s = new StringBuilder( 8192 );
		s.append( "seed " ).append( Dungeon.seed ).append( " depth " ).append( Dungeon.depth ).append( " branch " ).append( Dungeon.branch ).append( '\n' );
		s.append( "class " ).append( level.getClass().getName() ).append( " feeling " ).append( level.feeling ).append( '\n' );
		s.append( "size " ).append( level.width() ).append( 'x' ).append( level.height() ).append( '\n' );
		int w = level.width();
		for (int y = 0; y < level.height(); y++) {
			for (int x = 0; x < w; x++) {
				String t = Integer.toHexString( level.map[x + y * w] );
				if (t.length() == 1) s.append( '0' );
				s.append( t );
			}
			s.append( '\n' );
		}

		List<String> lines = new ArrayList<>();
		for (LevelTransition t : level.transitions) {
			lines.add( "transition " + t.type + " " + t.centerCell + " to " + t.destDepth + "/" + t.destBranch );
		}
		for (Mob m : level.mobs) {
			lines.add( "mob " + pad( m.pos ) + " " + m.getClass().getName() + " " + m.HP + "/" + m.HT + " " + m.alignment );
		}
		for (Heap h : level.heaps.valueList()) {
			StringBuilder b = new StringBuilder( "heap " + pad( h.pos ) + " " + h.type + " " + h.haunted );
			for (Item i : h.items) {
				b.append( " [" ).append( i.getClass().getName() ).append( ' ' ).append( i.level() ).append( " x" ).append( i.quantity() );
				b.append( i.cursed ? " cursed" : "" ).append( ' ' ).append( i.image() ).append( ']' );
			}
			lines.add( b.toString() );
		}
		for (Trap t : level.traps.valueList()) {
			lines.add( "trap " + pad( t.pos ) + " " + t.getClass().getName() + " " + t.visible + " " + t.active );
		}
		for (Plant p : level.plants.valueList()) {
			lines.add( "plant " + pad( p.pos ) + " " + p.getClass().getName() );
		}
		for (Blob b : level.blobs.values()) {
			lines.add( "blob " + b.getClass().getName() + " " + b.volume );
		}
		for (CustomTilemap t : level.customTiles) lines.add( "tiles " + pad( t.tileX + t.tileY * w ) + " " + t.getClass().getName() );
		for (CustomTilemap t : level.customWalls) lines.add( "walls " + pad( t.tileX + t.tileY * w ) + " " + t.getClass().getName() );
		Collections.sort( lines );
		for (String l : lines) s.append( l ).append( '\n' );
		return s.toString();
	}

	/** What is on the level now and what the hero knows of it, a line each, for checking what a client was told. */
	public static String state( Level level ) {
		StringBuilder s = new StringBuilder( 1 << 16 );
		s.append( "level " ).append( Dungeon.depth ).append( ' ' ).append( Dungeon.branch ).append( ' ' ).append( level.getClass().getSimpleName() );
		s.append( ' ' ).append( level.width() ).append( ' ' ).append( level.height() ).append( ' ' ).append( level.entrance() ).append( ' ' ).append( level.exit() ).append( '\n' );
		//terrain, visited, mapped, in view, discoverable
		s.append( "cells" );
		for (int c = 0; c < level.length(); c++) {
			s.append( ' ' ).append( level.map[c] ).append( ':' ).append( (level.visited[c] ? 1 : 0) + (level.mapped[c] ? 2 : 0)
					+ (level.heroFOV[c] ? 4 : 0) + (level.discoverable[c] ? 8 : 0) );
		}
		s.append( '\n' );
		s.append( "hero " ).append( Dungeon.hero.id() ).append( ' ' ).append( Dungeon.hero.pos ).append( ' ' ).append( Dungeon.hero.HP ).append( ' ' ).append( Dungeon.hero.HT ).append( '\n' );
		for (Mob m : level.mobs.toArray( new Mob[0] )) {
			boolean chest = m instanceof com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic
					&& m.alignment == com.shatteredpixel.shatteredpixeldungeon.actors.Char.Alignment.NEUTRAL;
			s.append( "mob " ).append( m.id() ).append( ' ' ).append( m.pos ).append( ' ' ).append( chest ? "Chest" : m.getClass().getSimpleName() ).append( ' ' );
			s.append( m.sprite != null && m.sprite.exists && m.sprite.visible ).append( ' ' ).append( m.HP ).append( ' ' ).append( m.HT ).append( '\n' );
		}
		for (Heap h : level.heaps.valueList()) {
			s.append( "heap " ).append( h.pos ).append( ' ' ).append( h.type.ordinal() ).append( ' ' ).append( h.seen ).append( '\n' );
		}
		for (Trap t : level.traps.valueList()) {
			s.append( "trap " ).append( t.pos ).append( ' ' ).append( t.visible ).append( ' ' ).append( t.active ).append( '\n' );
		}
		for (Plant p : level.plants.valueList()) {
			s.append( "plant " ).append( p.pos ).append( ' ' ).append( p.image ).append( '\n' );
		}
		return s.toString();
	}

	private static String pad( int cell ) {
		String s = "0000" + cell;
		return s.substring( s.length() - 5 );
	}
}
