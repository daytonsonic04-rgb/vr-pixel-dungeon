/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest.desktop;

import javax.imageio.ImageIO;
import java.io.File;
import java.io.IOException;
import java.nio.file.Files;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;

import static com.shatteredpixel.shatteredpixeldungeon.quest.desktop.Failure.unless;

/**
 * One test for each run: BridgeTests NAME FOLDER [arguments]. quest/tools/test-bridge.sh says what makes them fail. Any
 * message that breaks the protocol fails whichever test receives it, see World.
 */
public class BridgeTests {

	private static File dir;

	public static void main( String[] args ) {
		dir = new File( args[1] ).getAbsoluteFile();
		dir.mkdirs();
		long start = System.nanoTime();
		try {
			switch (args[0]) {
				case "classes": classes( args[2].split( "," ) ); break;
				case "depths": depths( args[2], Integer.parseInt( args[3] ), Integer.parseInt( args[4] ) ); break;
				case "ui": ui(); break;
				case "text": text(); break;
				case "hints": hints(); break;
				case "sight": sight(); armour(); break;
				case "wands": wands(); break;
				case "ending": ending(); break;
				case "turns": turns(); break;
				case "connections": connections(); break;
				case "slow": slow(); break;
				case "load": load(); break;
				case "floors": floors( new File( args[2] ), Arrays.copyOfRange( args, 3, args.length ) ); break;
				case "autoplay": autoplay( args[2], args[3], Integer.parseInt( args[4] ), args.length > 5 && !args[5].isEmpty() ? new File( args[5] ) : null, args.length > 6 ? Integer.parseInt( args[6] ) : 1 ); break;
				case "speed": speed( args[2], args[3], Integer.parseInt( args[4] ), new File( args[5] ) ); break;
				default: throw new IllegalArgumentException( args[0] );
			}
			System.out.printf( "PASS %s (%.0f s)%n", String.join( " ", args ).replace( args[1] + " ", "" ).replace( args[1], "" ), (System.nanoTime() - start) / 1e9 );
			System.exit( 0 );
		} catch (Throwable e) {
			System.out.println( "FAIL " + args[0] + ": " + e );
			e.printStackTrace( System.out );
			try {
				if (Client.last != null && Client.last.world.surface != null) png( Client.last.world, "failure.png", 0x406080 );
			} catch (IOException e2) {
				//then without it
			}
			if (Host.last != null) {
				try {
					//its last words may still be on the way
					Thread.sleep( 300 );
				} catch (InterruptedException e2) {
					//no matter
				}
				String threads = Host.last.threads();
				if (threads.contains( "deadlock" )) System.out.println( threads );
				synchronized (Host.last.output) {
					List<String> o = Host.last.output;
					for (String l : o.subList( Math.max( 0, o.size() - 120 ), o.size() )) System.out.println( "  host: " + l );
				}
			}
			System.exit( 1 );
		}
	}

	private static void png( World w, String name, Integer background ) throws IOException {
		ImageIO.write( w.picture( background ), "png", new File( dir, name ) );
	}

	private static final String[] CLASSES = { "WARRIOR", "MAGE", "ROGUE", "HUNTRESS", "DUELIST", "CLERIC" };

	private static final int EMPTY = 1, WALL = 4, SECRET_DOOR = 16, SECRET_TRAP = 17, HIGH_GRASS = 15, FURROWED_GRASS = 30;

	// *** playing with each class ***

	private static int freeCellNextTo( World w, int cell, boolean diagonal ) {
		for (int dy = -1; dy <= 1; dy++) {
			for (int dx = -1; dx <= 1; dx++) {
				if (dx == 0 && dy == 0 || !diagonal && dx != 0 && dy != 0) continue;
				int c = cell + dx + dy * w.w;
				if (c >= 0 && c < w.vis.length && plain( w, c )) return c;
			}
		}
		return -1;
	}

	private static String around( World w, int cell ) {
		StringBuilder b = new StringBuilder( " around " + cell + " of " + w.w + ":" );
		for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
			int c = cell + dx + dy * w.w;
			b.append( ' ' ).append( w.terrain[c] ).append( '/' ).append( Integer.toBinaryString( w.vis[c] & 0xFF ) );
		}
		for (World.Char x : w.chars.values()) b.append( ", " ).append( x.cls ).append( " at " ).append( x.cell );
		for (World.Heap x : w.heaps) b.append( ", heap " ).append( x.title ).append( " at " ).append( x.cell );
		for (World.Trap x : w.traps) b.append( ", trap " ).append( x.name ).append( " at " ).append( x.cell );
		for (World.Plant x : w.plants) b.append( ", plant " ).append( x.cls ).append( " at " ).append( x.cell );
		return b.toString();
	}

	/** seen floor that nobody and nothing is on */
	private static boolean plain( World w, int c ) {
		if ((w.vis[c] & 4) == 0 || (w.vis[c] & 64) == 0 || w.terrain[c] != EMPTY && w.terrain[c] != 14 && w.terrain[c] != 20 && w.terrain[c] != 2 && w.terrain[c] != 29) return false;
		for (World.Char x : w.chars.values()) if (x.cell == c) return false;
		for (World.Heap x : w.heaps) if (x.cell == c) return false;
		for (World.Trap x : w.traps) if (x.cell == c) return false;
		for (World.Plant x : w.plants) if (x.cell == c) return false;
		return true;
	}

	private static void classes( String[] names ) throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			for (String name : names) {
				c.newGame( name, "QQQ-WWW-EEE" );
				c.closeWindows();
				unless( CLASSES[w.heroClass].equals( name ), name + " became " + w.heroClass );
				unless( w.depth == 1 && w.region == 0 && w.levelClass.equals( "SewerLevel" ), "not the first floor: " + w.levelClass );
				unless( w.equipment[0].has && w.equipment[2].has, name + " has no weapon or armor" );
				unless( w.hero() != null && w.hero().cls.equals( "Hero" ) && w.hero().cell == w.cell, "the hero is not in Chars" );
				unless( w.region == 0 && w.music.contains( "sewers" ), "music is '" + w.music + "'" );

				//one step
				int from = w.cell;
				int to = freeCellNextTo( w, from, true );
				unless( to != -1, "no way out of the entrance: " + w.summary() + around( w, from ) );
				w.sounds.clear();
				c.step( to % w.w - from % w.w, to / w.w - from / w.w );
				c.await( "a step to " + to, 5, () -> w.cell == to );
				c.ready();
				c.await( "the picture of the hero at " + to, 5, () -> Math.abs( w.hero().x - (to % w.w * 16 + 8) ) < 4 && Math.abs( w.hero().y + w.hero().h / 2 - (to / w.w * 16 + 16) ) < 9 );
				unless( w.sounds.stream().anyMatch( x -> x.startsWith( "sounds/step" ) || x.contains( "water" ) || x.contains( "grass" ) ), "steps are silent: " + w.sounds );

				//a walk
				int far = -1;
				for (int i = 0; i < w.vis.length; i++) {
					if (!plain( w, i )) continue;
					if (far == -1 || dist( w, i, to ) > dist( w, far, to )) far = i;
				}
				int target = far;
				unless( target != -1 && dist( w, target, to ) > 1, "nowhere to go" );
				c.cell( target, 0 );
				c.await( "a walk from " + to + " to " + target, 20, () -> w.cell == target || w.ready && w.cell != to );
				c.ready();

				windows( c );
				stepsInMenus( c );

				//a fight
				c.debug( "god on" );
				int rat = freeCellNextTo( w, w.cell, true );
				unless( rat != -1, "no room for a rat" );
				int id = Integer.parseInt( c.debug( "spawn Rat " + rat ).replaceAll( ".*: ", "" ) );
				c.await( "the rat", 5, () -> w.chars.containsKey( id ) );
				unless( w.chars.get( id ).cls.equals( "Rat" ) && w.chars.get( id ).kind == 1 && w.chars.get( id ).hp > 0, "that is no rat" );
				int blows = w.events( "heroHit" ) + w.events( "heroMiss" );
				for (int i = 0; i < 60 && w.chars.containsKey( id ) && (w.chars.get( id ).flags & 64) == 0; i++) {
					c.cell( w.chars.get( id ).cell, 0 );
					c.ticks( 5 );
					c.ready();
				}
				c.await( "the rat to be dead", 10, () -> !w.chars.containsKey( id ) );
				unless( w.events( "heroHit" ) + w.events( "heroMiss" ) > blows && w.events( "heroHit" ) > 0, "blows are not reported" );
				unless( w.log.size() > 0, "nothing in the log" );
				c.debug( "god off" );

				//a quickslot
				for (int i = 0; i < w.slots.length; i++) {
					if (!w.slots[i].has || !w.slots[i].usable) continue;
					c.quickSlot( i, 0 );
					c.ticks( 10 );
					if (w.targeting) {
						unless( !w.prompt.isEmpty(), "aiming without a prompt" );
						c.tap( "back" );
						c.await( "aiming to end", 5, () -> !w.targeting );
					}
					break;
				}
				c.await( "calm", 20, () -> w.ready || w.topWindow() != null );
				c.closeWindows();
				host.checkOutput();
			}
		}
	}

	private static int dist( World w, int a, int b ) {
		return Math.max( Math.abs( a % w.w - b % w.w ), Math.abs( a / w.w - b / w.w ) );
	}

	private static int[] cut( World w, World.Region r ) {
		int[] px = new int[r.w * r.h];
		for (int y = 0; y < r.h; y++) System.arraycopy( w.surface, (r.y + y) * w.surfaceW + r.x, px, y * r.w, r.w );
		return px;
	}

	/** the hero walks while the menu or the settings are open, and with no other window */
	private static void stepsInMenus( Client c ) throws IOException {
		World w = c.world;
		for (String kind : new String[]{ "WndGame", "WndSettings", "WndHero", "aim" }) {
			c.ready();
			switch (kind) {
				case "WndGame": c.tap( "back" ); break;
				case "WndSettings": c.debug( "settings" ); break;
				case "WndHero": c.tap( "hero_info" ); break;
				default: c.tap( "examine" );
			}
			boolean aim = kind.equals( "aim" );
			c.await( kind, 5, () -> aim ? w.targeting : w.topWindow() != null && w.topWindow().cls.equals( kind ) );
			int from = w.cell, to = freeCellNextTo( w, from, true );
			unless( to != -1, "no room for a step" );
			c.step( to % w.w - from % w.w, to / w.w - from / w.w );
			if (aim) {
				c.await( "a step to end aiming", 5, () -> !w.targeting );
				c.seconds( 0.5 );
				unless( w.cell == from, "the step that ends aiming moved him" );
				continue;
			}
			if (kind.equals( "WndHero" )) {
				c.seconds( 0.7 );
				unless( w.cell == from, "he walked behind " + kind );
			} else {
				c.await( "a step behind " + kind, 5, () -> w.cell == to );
				c.seconds( 0.5 );
				unless( w.cell == to, "one step behind " + kind + " became more" );
			}
			unless( w.topWindow() != null && w.topWindow().cls.equals( kind ), "a step closed " + kind );
			c.closeWindows();
		}
		c.ready();
	}

	private static void windows( Client c ) throws IOException {
		World w = c.world;
		//the bag beside the game can be put away and brought back
		unless( w.region( 8 ) != null, "no inventory: " + w.regions );
		c.tap( "inventory" );
		c.await( "the inventory to go", 5, () -> w.region( 8 ) == null );
		c.tap( "inventory" );
		c.await( "the inventory to come back", 5, () -> w.region( 8 ) != null );
		for (int kind : new int[]{ 1, 2, 4 }) unless( w.region( kind ) != null, "no region of kind " + kind + ": " + w.regions );

		//a window with tabs
		c.tap( "hero_info" );
		c.await( "the hero window", 5, () -> w.topWindow() != null );
		c.seconds( 0.3 );
		World.Region r = w.topWindow();
		int[] before = cut( w, r );
		//its tabs hang from its lower edge. It opens with the one that was looked at last, so one of two is another
		c.click( r.x + r.w * 0.45f, r.y + r.h - 25 );
		c.seconds( 0.3 );
		if (Arrays.equals( cut( w, r ), before )) c.click( r.x + r.w * 0.12f, r.y + r.h - 25 );
		c.await( "another tab", 5, () -> {
			World.Region now = w.topWindow();
			return now != null && (now.w != r.w || now.h != r.h || !Arrays.equals( cut( w, now ), before ));
		} );
		c.click( 5, w.surfaceH / 2f );
		c.await( "a click beside it to close the window", 5, () -> w.topWindow() == null );

		//what is at a cell
		c.cell( w.cell, 1 );
		c.await( "a menu or window on a right click", 5, () -> w.topWindow() != null || w.regions.stream().anyMatch( x -> x.cls.equals( "RightClickMenu" ) ) );
		c.pointer( 3, 5, w.surfaceH / 2f );
		c.ticks( 5 );
		c.closeWindows();
		c.await( "the menu to go", 5, () -> w.regions.stream().noneMatch( x -> x.cls.equals( "RightClickMenu" ) ) );
		c.ready();
	}

	// *** comparing with the level itself ***

	/** the first fields of the lines of one kind */
	private static List<String[]> lines( List<String> state, String kind ) {
		List<String[]> found = new ArrayList<>();
		for (String l : state) if (l.startsWith( kind + " " )) found.add( l.split( " " ) );
		return found;
	}

	private static int shadows;
	private static final HashSet<Long> wallTiles = new HashSet<>(), secretTiles = new HashSet<>();
	private static int secrets, hiddenTraps, hiddenMobs;

	private static void compare( Client c, String when ) throws IOException {
		World w = c.world;
		File f = new File( dir, "state.txt" );
		c.ready();
		c.seconds( 0.3 );
		c.debug( "dumpstate " + f );
		c.ticks( 8 );
		List<String> state = Files.readAllLines( f.toPath() );
		String[] head = lines( state, "level" ).get( 0 );
		unless( w.depth == Integer.parseInt( head[1] ) && w.levelClass.equals( head[3] ) && w.w == Integer.parseInt( head[4] ) && w.h == Integer.parseInt( head[5] ),
				when + ": Level says " + w.depth + " " + w.levelClass + " for " + Arrays.toString( head ) );

		String[] cells = lines( state, "cells" ).get( 0 );
		unless( cells.length - 1 == w.terrain.length && w.cellsReceived, when + ": number of cells" );
		int known = 0;
		for (int i = 0; i < w.terrain.length; i++) {
			String[] p = cells[i + 1].split( ":" );
			int t = Integer.parseInt( p[0] ), v = Integer.parseInt( p[1] );
			String at = when + ": cell " + i + " (" + t + ", " + v + ") ";
			if ((v & 7) == 0) {
				unless( w.terrain[i] == WALL && w.vis[i] == 0 && w.variance[i] == 0 && w.base[i] == -1 && w.raised[i] == -1
						&& w.feature[i] == -1 && w.fog[i] == 0xFF000000, at + "is unknown to the hero but told to the client" );
				continue;
			}
			known++;
			unless( (w.vis[i] & 15) == v, at + "is seen as " + (w.vis[i] & 15) );
			int told = t == SECRET_DOOR ? WALL : t == SECRET_TRAP ? EMPTY : t;
			unless( w.terrain[i] == told, at + "is told as " + w.terrain[i] );
			//two layers in each, and no more than their pictures have
			int raisedTerrain = (w.raised[i] & 0xFFFF) >> 9, occlusion = (w.feature[i] & 0xFFFF) >> 9;
			unless( (w.raised[i] & 511) <= 256 && (w.feature[i] & 511) <= 256 && raisedTerrain <= 44 && occlusion < 80, at + "has tiles that do not exist: " + w.raised[i] + ", " + w.feature[i] );
			unless( raisedTerrain > 0 == (t == HIGH_GRASS || t == FURROWED_GRASS), at + "has the raised terrain " + raisedTerrain );
			if (occlusion > 0) shadows++;
			long tiles = (w.base[i] & 0xFFFFL) << 32 | (w.raised[i] & 0xFFFFL) << 16 | occlusion;
			if (t == WALL) wallTiles.add( tiles );
			if (t == SECRET_DOOR) {
				secrets++;
				secretTiles.add( tiles );
				unless( (w.vis[i] & 64) == 0 && (w.vis[i] & 128) != 0, at + "does not act like a wall" );
			}
			//walls are as dark as what is before them
			if ((w.vis[i] & 192) == 128) continue;
			if ((v & 4) != 0 && (v & 8) != 0) unless( w.fog[i] == 0, at + "is in view and has fog " + Integer.toHexString( w.fog[i] ) );
		}
		unless( known > 8, when + ": the hero knows only " + known + " cells" );

		String[] hero = lines( state, "hero" ).get( 0 );
		World.Char h = w.chars.get( Integer.parseInt( hero[1] ) );
		unless( h != null && h.kind == 0 && h.cell == Integer.parseInt( hero[2] ) && w.cell == h.cell && h.hp == Integer.parseInt( hero[3] ) && w.hp == h.hp, when + ": the hero" );
		HashSet<Integer> told = new HashSet<>( w.chars.keySet() );
		told.remove( h.id );
		for (String[] m : lines( state, "mob" )) {
			int id = Integer.parseInt( m[1] ), pos = Integer.parseInt( m[2] );
			boolean visible = Boolean.parseBoolean( m[4] ) && w.fog[pos] != 0xFF000000;
			World.Char x = w.chars.get( id );
			if (!visible) {
				hiddenMobs++;
				unless( x == null, when + ": " + m[3] + " at " + pos + " cannot be seen but is told" );
				continue;
			}
			unless( x != null, when + ": " + m[3] + " at " + pos + " can be seen but is not told" );
			unless( x.cell == pos && x.cls.equals( m[3] ), when + ": " + m[3] + " at " + pos + " is told as " + x.cls + " at " + x.cell );
			if (!m[3].equals( "Chest" )) unless( x.hp == Integer.parseInt( m[5] ) && x.ht == Integer.parseInt( m[6] ), when + ": health of " + m[3] );
			told.remove( id );
		}
		//those that die are shown until they have faded away
		told.removeIf( id -> (w.chars.get( id ).flags & 64) != 0 );
		unless( told.isEmpty(), when + ": chars that do not exist: " + told );

		Map<Integer, Integer> heaps = new HashMap<>();
		for (World.Heap x : w.heaps) heaps.put( x.cell, x.type );
		for (String[] m : lines( state, "heap" )) {
			int pos = Integer.parseInt( m[1] );
			boolean seen = Boolean.parseBoolean( m[3] ) && w.fog[pos] != 0xFF000000;
			Integer x = heaps.remove( pos );
			unless( seen == (x != null) && (x == null || x == Integer.parseInt( m[2] )), when + ": heap " + Arrays.toString( m ) + " is told as " + x );
		}
		unless( heaps.isEmpty(), when + ": heaps that do not exist: " + heaps );

		Map<Integer, Boolean> traps = new HashMap<>();
		for (World.Trap x : w.traps) traps.put( x.cell, x.active );
		for (String[] m : lines( state, "trap" )) {
			int pos = Integer.parseInt( m[1] );
			boolean seen = Boolean.parseBoolean( m[2] ) && w.known( pos );
			if (!Boolean.parseBoolean( m[2] )) hiddenTraps++;
			Boolean x = traps.remove( pos );
			unless( seen == (x != null) && (x == null || x == Boolean.parseBoolean( m[3] )), when + ": trap " + Arrays.toString( m ) + " is told as " + x );
			if (!seen) unless( w.feature[pos] == -1 || (w.feature[pos] & 511) == 0 || (w.feature[pos] & 511) > 128 || w.known( pos ) && w.terrain[pos] != EMPTY, when + ": the tile gives a hidden trap away at " + pos );
		}
		unless( traps.isEmpty(), when + ": traps that do not exist: " + traps );
		int plants = 0;
		for (String[] m : lines( state, "plant" )) if (w.known( Integer.parseInt( m[1] ) )) plants++;
		unless( plants == w.plants.size(), when + ": " + w.plants.size() + " plants for " + plants );
	}

	private static void depths( String seed, int from, int to ) throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", seed );
			c.debug( "god on" );
			String[] names = { "Sewer", "Prison", "Caves", "City", "Halls" };
			for (int d = from; d <= to; d++) {
				if (d > 1) c.goTo( d );
				c.closeWindows();
				compare( c, "depth " + d );
				int set = Math.min( 4, (d - 1) / 5 );
				unless( w.region == set && (d == 26 || w.levelClass.startsWith( names[set] )), "depth " + d + " is a " + w.levelClass + " of region " + w.region );
				//all of the map, but nothing hidden is uncovered unless the game does so
				c.debug( "map" );
				compare( c, "depth " + d + " mapped" );
				unless( w.exit != -1 || w.known( w.cell ), "no exit" );
				c.debug( "reveal" );
				compare( c, "depth " + d + " revealed" );
				host.checkOutput();
			}
			unless( hiddenMobs > 0, "there was no hidden mob to keep" );
			unless( to - from < 5 || secrets > 0 && hiddenTraps > 0, "there was no secret to keep: " + secrets + " doors, " + hiddenTraps + " traps" );
			secretTiles.removeAll( wallTiles );
			unless( shadows > 0, "no wall throws a shadow" );
			unless( secretTiles.isEmpty(), "secret doors show tiles that no wall has: " + secretTiles );
			System.out.println( "  kept " + secrets + " secret doors, " + hiddenTraps + " hidden traps, " + hiddenMobs + " unseen mobs" );
		}
	}

	// *** the UI ***

	private static void quiet( Client c ) throws IOException {
		int[] last = { c.world.uiFrames };
		long[] since = { System.nanoTime() };
		c.await( "the UI to be still", 30, () -> {
			if (c.world.uiFrames != last[0]) {
				last[0] = c.world.uiFrames;
				since[0] = System.nanoTime();
			}
			return c.world.surface != null && System.nanoTime() - since[0] > 700_000_000L;
		} );
	}

	private static void allInRegions( World w ) throws Exception {
		//everything that is drawn lies in a region, or a client would not show it
		boolean[] covered = new boolean[w.surface.length];
		for (World.Region r : w.regions) {
			for (int y = r.y; y < r.y + r.h; y++) Arrays.fill( covered, y * w.surfaceW + r.x, y * w.surfaceW + r.x + r.w, true );
		}
		int lost = 0;
		String where = "";
		for (int i = 0; i < covered.length; i++) {
			if (w.surface[i] == 0 || covered[i]) continue;
			if (lost++ % 100 == 0) where += i % w.surfaceW + "," + i / w.surfaceW + " ";
		}
		unless( lost < 50, lost + " pixels, as at " + where + ", lie in no region: " + w.regions );
	}

	private static void ui() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.debug( "verifyui on" );
			c.await( "the title", 30, () -> !w.scene.isEmpty() && w.surface != null );
			for (String scene : new String[]{ "TitleScene", "HeroSelectScene", "StartScene", "RankingsScene", "JournalScene", "AboutScene", "NewsScene", "ChangesScene" }) {
				c.debug( "scene " + scene );
				c.await( scene, 10, () -> w.scene.equals( scene ) );
				c.seconds( 1.5 );
				unless( !w.inGame && w.regions.size() == 1 && w.regions.get( 0 ).kind == 0, scene + " regions " + w.regions );
				int opaque = 0;
				for (int p : w.surface) if (p >>> 24 == 255) opaque++;
				unless( opaque > w.surface.length / 2, scene + " is mostly transparent" );
				png( w, scene + ".png", 0xFF00FF );
			}
			c.newGame( "ROGUE", "ZZZ-ZZZ-ZZZ" );
			c.closeWindows();
			//its button blinks until there is nothing new
			c.tap( "journal" );
			c.await( "the journal", 5, () -> w.topWindow() != null );
			c.closeWindows();
			quiet( c );
			png( w, "game.png", 0x406080 );
			int clear = 0;
			for (int p : w.surface) if (p == 0) clear++;
			unless( clear > w.surface.length / 3, "the 2D world is drawn on the surface: only " + clear + " clear pixels" );
			unless( w.surface[w.surfaceW * (w.surfaceH / 2) + w.surfaceW / 2] == 0, "the middle is not clear" );
			for (World.Region r : w.regions) unless( r.x + r.w <= w.surfaceW && r.y + r.h <= w.surfaceH, "outside: " + r );

			allInRegions( w );

			//the original's own picture of the floor, after which everything is as before
			quiet( c );
			int[] before = w.surface.clone();
			File map = new File( dir, "map.png" );
			c.debug( "mappicture " + map );
			java.awt.image.BufferedImage floor = ImageIO.read( map );
			unless( floor.getWidth() == w.w * 16 && floor.getHeight() == w.h * 16, "the picture of the floor is " + floor.getWidth() + "x" + floor.getHeight() );
			for (int i = 0; i < w.vis.length; i++) {
				int light = 0;
				for (int q = 0; q < 256; q++) if ((floor.getRGB( i % w.w * 16 + q % 16, i / w.w * 16 + q / 16 ) & 0xFFFFFF) != 0) light++;
				//the fog is blurred, so what is next to known cells may show a little
				boolean near = false;
				for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
					int n = i + dx + dy * w.w;
					if (n >= 0 && n < w.vis.length && w.known( n )) near = true;
				}
				if (!near) unless( light == 0, "the picture of the floor shows the unknown cell " + i );
				if (plain( w, i ) || i == w.cell) unless( light > 128, "the picture of the floor does not show cell " + i );
			}
			c.seconds( 0.5 );
			unless( Arrays.equals( before, w.surface ), "the interface is another one after the picture of the floor" );

			//a badge flies in, scaled around its middle
			c.debug( "badge MONSTERS_SLAIN_1" );
			c.await( "the badge", 5, () -> w.regions.stream().anyMatch( r -> r.cls.equals( "BadgeBanner" ) ) );
			c.seconds( 0.7 );
			unless( w.regions.stream().anyMatch( r -> r.cls.equals( "BadgeBanner" ) ), "the badge is gone already: " + w.regions );
			allInRegions( w );
			png( w, "badge.png", 0x406080 );
			c.await( "the badge to go", 10, () -> w.regions.stream().noneMatch( r -> r.cls.equals( "BadgeBanner" ) ) );

			c.tap( "journal" );
			c.await( "the journal", 5, () -> w.topWindow() != null );
			quiet( c );
			png( w, "journal.png", 0x406080 );
			c.closeWindows();

			//what came bit by bit has to be what comes at once
			quiet( c );
			try (Client other = host.connect()) {
				quiet( other );
				int differ = 0;
				for (int i = 0; i < w.surface.length; i++) if (w.surface[i] != other.world.surface[i]) differ++;
				unless( differ == 0, differ + " pixels differ between dirty rectangles and the whole" );
				unless( other.world.regions.toString().equals( w.regions.toString() ), "regions differ: " + w.regions + " / " + other.world.regions );

				World o = other.world;
				other.uiSize( 1600, 1000, 1 );
				other.await( "a larger surface", 10, () -> o.surfaceW == 1600 && o.surfaceH == 1000 && o.inGame );
				other.ready();
				quiet( other );
				png( o, "large.png", 0x406080 );
				String stats = other.debug( "stats" );
				System.out.println( "  " + stats );
				unless( stats.contains( "wrong=0" ), "the hash missed a change: " + stats );
			}
			host.checkOutput();
		}
		//other scripts need the other font
		for (String language : new String[]{ "zh", "ru", "ja" }) {
			File data = new File( dir, "data-" + language );
			data.mkdirs();
			Files.write( new File( data, "settings.xml" ).toPath(), ("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE properties SYSTEM \"http://java.sun.com/dtd/properties.dtd\">\n"
					+ "<properties><entry key=\"language\">" + language + "</entry></properties>").getBytes( "UTF-8" ) );
			try (Host host = new Host( data ); Client c = host.connect()) {
				c.newGame( "CLERIC", "AAA-AAA-AAA" );
				c.closeWindows();
				c.tap( "hero_info" );
				c.await( "a window", 5, () -> c.world.topWindow() != null );
				quiet( c );
				png( c.world, "language-" + language + ".png", 0x406080 );
				host.checkOutput();
				String said = String.join( " ", c.world.equipment[0].name, c.world.equipment[2].name );
				unless( said.chars().anyMatch( x -> x > 0x400 ), language + " is not used: " + said );
			}
		}
	}

	// *** text ***

	private static void text() throws Exception {
		firstWords( "en", "use the left stick" );
		firstWords( "de", "W\u00e4hle einen Ort oder benutze das linke Steuerkreuz, um dich zu bewegen oder zu interagieren." );
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.await( "a scene", 30, () -> !w.scene.isEmpty() );
			unless( !w.textActive, "a text field out of nowhere" );
			c.debug( "asktext" );
			c.await( "the field", 5, () -> w.textActive );
			unless( w.text.equals( "abc" ) && !w.textMultiline && w.textMax == 20, "the field has '" + w.text + "', " + w.textMax );
			c.text( 4, "" );
			c.await( "it to be empty", 5, () -> w.text.isEmpty() );
			c.text( 0, "h\u00e9llo w\u00f6rld" );
			c.await( "text", 5, () -> w.text.equals( "h\u00e9llo w\u00f6rld" ) );
			c.text( 1, "" );
			c.await( "backspace", 5, () -> w.text.equals( "h\u00e9llo w\u00f6rl" ) );
			c.text( 0, "0123456789012345678901234567890" );
			c.await( "no more than allowed", 5, () -> w.text.length() == 20 );
			c.text( 4, "done" );
			c.await( "replaced", 5, () -> w.text.equals( "done" ) );
			//away with the keyboard, and back by touching the field
			c.text( 3, "" );
			c.await( "the keyboard to go", 5, () -> !w.textActive );
			c.seconds( 0.5 );
			//each click has to be answered before the next, which would hit the buttons below the field
			for (int y = 300; y < 520 && !w.textActive; y += 12) {
				c.click( 640, y );
				c.sync();
			}
			c.await( "the keyboard to come back", 2, () -> w.textActive );
			int n = w.debugAnswers.size();
			c.text( 2, "" );
			c.await( "enter to end it", 5, () -> w.debugAnswers.size() > n );
			unless( w.debugAnswers.get( n ).equals( "1 text true: done" ), "got " + w.debugAnswers.get( n ) );
			c.await( "no field", 5, () -> !w.textActive );

			c.debug( "asktext multi" );
			c.await( "the large field", 5, () -> w.textActive && w.textMultiline );
			c.text( 4, "a" );
			c.text( 2, "" );
			c.text( 0, "b" );
			c.await( "two lines", 5, () -> w.text.equals( "a\nb" ) );
			host.checkOutput();
		}
	}

	// *** connections ***

	private static World.Char spawned( Client c, String cls, int cell ) throws IOException {
		World w = c.world;
		unless( cell != -1, "no room for " + cls );
		java.util.Set<Integer> before = new java.util.HashSet<>( w.chars.keySet() );
		c.debug( "spawn " + cls + " " + cell );
		c.await( cls + " at " + cell, 5, () -> w.chars.keySet().stream().anyMatch( i -> !before.contains( i ) ) );
		for (World.Char x : w.chars.values()) if (!before.contains( x.id )) return x;
		throw new Failure( "it is gone again" );
	}

	/** what a first game says about moving is for a headset, not for a mouse */
	private static void firstWords( String language, String wanted ) throws Exception {
		File data = new File( dir, "first-" + language );
		data.mkdirs();
		java.nio.file.Files.write( new File( data, "settings.xml" ).toPath(), ("<?xml version=\"1.0\" encoding=\"UTF-8\"?><!DOCTYPE properties SYSTEM \"http://java.sun.com/dtd/properties.dtd\">"
				+ "<properties><entry key=\"language\">" + language + "</entry></properties>").getBytes( "UTF-8" ) );
		try (Host host = new Host( data ); Client c = host.connect()) {
			World w = c.world;
			c.debug( "newgame WARRIOR AAA-AAA-AAA intro" );
			long end = System.nanoTime() + 60_000_000_000L;
			while (w.log.stream().noneMatch( l -> l.contains( wanted ) )) {
				unless( System.nanoTime() < end, language + ": the first words are " + w.log );
				if (w.scene.equals( "InterlevelScene" )) c.tap( "wait" );
				c.ticks( 6 );
			}
			unless( w.log.stream().noneMatch( l -> l.contains( "WASD" ) || l.contains( "%" ) ), "keys are named: " + w.log );
			//the bar: the original hides it until the first book was read, and while it fades in
			c.await( "the bar in a first game", 5, () -> w.region( 2 ) != null );
			unless( w.region( 1 ) == null, "the introduction was over already" );
			c.debug( "endintro" );
			for (int i = 0; i < 240; i++) {
				c.ticks( 1 );
				unless( w.region( 2 ) != null, "the bar is gone " + i + " ticks after the introduction" );
			}
			unless( w.region( 1 ) != null, "the introduction did not end" );
			host.checkOutput();
		}
	}

	//FAILS IF: what the wheel of the quickslots gets to draw is not what the bar shows: the duelist's charges, the upgrades with their colour,
	//the dew in the waterskin, how many there are, the small picture of a known potion and of no other
	private static void slotsAreTold( Client c, World w ) throws Exception {
		c.newGame( "DUELIST", "AAA-AAA-AAA" );
		c.closeWindows();
		c.debug( "slots" );
		c.await( "the slots", 5, () -> w.slots[1].has && w.slots[1].level.equals( "+2" ) && w.slots[3].icon != -1 );
		String told = "";
		for (World.Slot s : w.slots) told += " [" + s.name + "|" + s.status + "|" + s.level + "|" + Integer.toHexString( s.levelColor ) + "|" + s.icon + "]";
		unless( w.slots[0].status.matches( "[1-9]/[1-9]" ) && w.slots[1].levelColor == 0xFF44FF44 && w.slots[2].status.equals( "1/20" )
				&& w.slots[3].status.equals( "3" ) && w.slots[4].status.isEmpty() && w.slots[4].icon == -1, "the slots:" + told );
	}

	private static void hints() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			slotsAreTold( c, w );
			c.newGame( "HUNTRESS", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "god on" );
			c.await( "hints", 5, () -> w.hints > 0 );
			unless( w.aim == 0 && !w.choosingItem && !w.amuletHeld && w.attackable.isEmpty(), "hints at the start: " + w.aim + w.choosingItem + w.amuletHeld + w.attackable );

			//a disguised mimic must not be told apart from a chest, and one that is out of reach cannot be hit
			int hero = w.hero().cell;
			World.Char chest = spawned( c, "Mimic", freeCellNextTo( w, hero, true ) );
			unless( chest.cls.equals( "Chest" ), "the mimic shows as " + chest.cls );
			World.Char near = spawned( c, "Rat", freeCellNextTo( w, hero, true ) );
			int away = -1;
			for (int i = 0; i < w.vis.length; i++) if (plain( w, i ) && dist( w, hero, i ) >= 3) away = i;
			World.Char far = spawned( c, "Rat", away );
			c.await( "the near rat to be in reach", 5, () -> w.attackable.contains( near.id ) );
			c.seconds( 1 );
			unless( w.attackable.size() == 1, "in reach: " + w.attackable + " with chest " + chest.id + ", near " + near.id + ", far " + far.id );

			//a thrown weapon is bright in its slot until the last one is gone
			c.debug( "give Shuriken 1 4" );
			c.await( "the shuriken in its slot", 5, () -> w.slots[4].has && w.slots[4].usable && w.slots[4].status.equals( "1" ) );
			c.quickSlot( 4, 0 );
			c.await( "the shuriken to aim", 5, () -> w.targeting );
			c.cell( far.cell, 0 );
			c.await( "the slot without a shuriken", 5, () -> w.slots[4].has && !w.slots[4].usable && w.slots[4].status.equals( "0" ) );
			c.ready();

			c.quickSlot( 0, 0 );
			c.await( "the bow to aim", 5, () -> w.targeting && w.aim == 1 );
			c.tap( "back" );
			c.await( "the end of it", 5, () -> !w.targeting && w.aim == 0 );

			c.quickSlot( 2, 1 );
			c.await( "an item to be chosen", 5, () -> w.choosingItem );
			c.tap( "back" );
			c.await( "none to be chosen", 5, () -> !w.choosingItem );

			//the red tag shows one enemy after the other
			//once the hero has taken a turn and noticed them
			c.ready();
			c.tap( "wait" );
			//it hangs from the menu
			c.await( "the danger tag", 5, () -> w.region( 4 ) != null && w.region( 4 ).h > 80 );
			c.ready();
			c.seconds( 1 );
			World.Region tag = w.region( 4 );
			for (int i = 1; i <= 3; i++) {
				int n = i;
				c.click( tag.x + tag.w / 2f, tag.y + tag.h - 16 );
				c.await( "focus " + n, 5, () -> w.events( "focus" ) >= n );
			}
			java.util.Set<Integer> shown = new java.util.HashSet<>();
			for (World.Event e : w.events) if (e.name.equals( "focus" )) {
				unless( e.b == -1, "focus at cell " + e.b );
				shown.add( e.a );
			}
			unless( shown.equals( new java.util.HashSet<>( Arrays.asList( near.id, far.id ) ) ), "focus on " + shown + ", not on " + near.id + " and " + far.id );

			//and all again for one who comes later
			try (Client other = host.connect()) {
				other.await( "hints", 5, () -> other.world.hints > 0 );
				unless( other.world.attackable.equals( w.attackable ), "after connecting again: " + other.world.attackable );
			}
			host.checkOutput();
		}
		try (Host host = new Host( new File( dir, "mage" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "MAGE", "AAA-AAA-AAA" );
			c.closeWindows();
			c.quickSlot( 0, 0 );
			c.await( "the staff to aim", 5, () -> w.targeting && w.aim == 2 );
			c.tap( "back" );
			c.await( "the end of it", 5, () -> !w.targeting );

			//takes the Amulet and stays
			c.debug( "god on" );
			c.goTo( 26 );
			unless( !w.amuletHeld, "it has the Amulet before it was there" );
			c.debug( "map" );
			//it is only seen from near, so walk to where the last floor has it
			int amulet = 12 * w.w + w.w / 2;
			for (int i = 0; i < 120 && w.scene.equals( "GameScene" ); i++) {
				if (w.ready) c.cell( amulet, 0 );
				c.seconds( 0.5 );
			}
			c.await( "the choice", 10, () -> w.scene.equals( "AmuletScene" ) );
			c.seconds( 2 );
			c.tap( "back" );
			c.await( "the dungeon again", 15, () -> w.scene.equals( "GameScene" ) );
			c.await( "the hint about it", 5, () -> w.amuletHeld );
			host.checkOutput();
		}
	}

	private static World.Sight sightOf( World w, int id ) {
		for (World.Sight s : w.sights) if (s.id == id) return s;
		return null;
	}

	private static World.Sight way( World w, int kind ) {
		for (World.Sight s : w.ways) if (s.kind == kind) return s;
		return null;
	}

	private static String told( World w ) {
		StringBuilder b = new StringBuilder();
		for (World.Sight s : w.sights) b.append( s.name ).append( '@' ).append( s.cell ).append( '=' ).append( s.bits ).append( ' ' );
		for (World.Sight s : w.ways) b.append( s.name ).append( '@' ).append( s.cell ).append( " to " ).append( s.kind ).append( ' ' );
		return b.toString();
	}

	/** exactly the enemies that are shown, and chests */
	private static void sightsAreShown( World w, String when ) {
		for (World.Sight s : w.sights) {
			World.Char x = w.chars.get( s.id );
			if (s.bits == 4) unless( x == null || x.cls.equals( "Chest" ), when + ": a chest that is a " + (x == null ? "" : x.cls) );
			else unless( x != null && ((s.bits & 16) != 0 ? x.kind > 1 && (s.bits & 3) == 0 : x.kind == 1) && x.cell == s.cell, when + ": " + s.name + " is told and not shown, or elsewhere" );
		}
		for (World.Char x : w.chars.values()) {
			if (x.kind > 0 && !x.cls.equals( "Chest" ) && !x.cls.endsWith( "Mimic" ) && (x.flags & (16 | 64)) == 0) unless( sightOf( w, x.id ) != null, when + ": " + x.cls + " is shown and not told" );
		}
	}

	/**
	 * FAILS IF a gnoll guard is not told to wear his armour of earth (bit 30 of the states) while his sapper lives, still wears it when the hero has
	 * killed the sapper, or has one without ever having had a sapper; or a sapper has one.
	 */
	private static void armour() throws Exception {
		final int earth = 1 << 30;
		try (Host host = new Host( new File( dir, "armour" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.closeWindows();
			c.goTo( 4 );
			c.closeWindows();
			c.debug( "stage" );
			c.debug( "god on" );
			int sapper = placed( c, "GnollSapper " + (8 + 10 * w.w) + " HP=1" );
			//the two know each other by their ids, and the next one is the guard's
			c.debug( "act set partnerID " + (sapper + 1) );
			int guard = placed( c, "GnollGuard " + (8 + 7 * w.w) + " keep sapperID=" + sapper );
			unless( guard == sapper + 1, "the guard is " + guard + ", the sapper " + sapper );
			int single = placed( c, "GnollGuard " + (5 + 7 * w.w) + " keep" );
			c.await( "the three", 5, () -> w.chars.containsKey( sapper ) && w.chars.containsKey( guard ) && w.chars.containsKey( single ) );
			unless( w.chars.get( guard ).states == earth, "his states are " + w.chars.get( guard ).states );
			unless( w.chars.get( single ).states == 0 && w.chars.get( sapper ).states == 0, "an armour without a sapper" );
			for (int i = 0; i < 60 && w.chars.containsKey( sapper ) && (w.chars.get( sapper ).flags & 64) == 0; i++) {
				c.cell( w.chars.get( sapper ).cell, 0 );
				c.ticks( 5 );
				c.ready();
			}
			c.await( "the sapper to be dead", 10, () -> !w.chars.containsKey( sapper ) );
			c.ticks( 3 );
			unless( w.chars.containsKey( guard ) && w.chars.get( guard ).hp > 0, "the guard is gone" );
			unless( w.chars.get( guard ).states == 0, "without his sapper his states are " + w.chars.get( guard ).states );
			host.checkOutput();
		}
	}

	private static int placed( Client c, String what ) throws IOException {
		return Integer.parseInt( c.debug( "place " + what ).replaceAll( ".*: ", "" ).split( " " )[0] );
	}

	private static void sight() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "god on" );
			int hero = w.hero().cell;
			c.await( "the way in", 5, () -> way( w, 0 ) != null );
			unless( way( w, 0 ).cell == w.entrance && way( w, 1 ) == null, "ways at the start: " + told( w ) );

			//each kind of chest beside the mimic that imitates it
			String[][] pairs = { { "CHEST", "Mimic" }, { "LOCKED_CHEST", "GoldenMimic" }, { "CRYSTAL_CHEST", "CrystalMimic" } };
			int mimic = 0;
			for (String[] pair : pairs) {
				int real = freeCellNextTo( w, hero, true );
				c.debug( "chest " + pair[0] + " " + real );
				c.await( pair[0], 5, () -> w.heaps.stream().anyMatch( x -> x.cell == real && w.visuals.containsKey( x.visual ) ) );
				World.Char m = spawned( c, pair[1], freeCellNextTo( w, hero, true ) );
				c.await( "the sight of " + pair[1], 5, () -> sightOf( w, m.id ) != null );
				World.Heap h = w.heaps.stream().filter( x -> x.cell == real ).findFirst().get();
				World.Visual v = w.visuals.get( h.visual );
				World.Sight s = sightOf( w, m.id );
				unless( s.bits == 4 && s.cell == m.cell && s.name.equals( h.title ) && s.tex == v.tex && s.fx == v.fx && s.fy == v.fy && s.fw == v.fw && s.fh == v.fh,
						pair[1] + " differs from a chest: " + s.name + " " + s.bits + " " + s.tex + ":" + s.fx + "," + s.fy + " " + s.fw + "x" + s.fh
						+ ", not " + h.title + " " + v.tex + ":" + v.fx + "," + v.fy + " " + v.fw + "x" + v.fh );
				mimic = m.id;
			}
			int there = w.sights.size();
			World.Char shadow = spawned( c, "EbonyMimic", freeCellNextTo( w, hero, true ) );
			c.seconds( 1 );
			unless( sightOf( w, shadow.id ) == null && w.sights.size() == there, "the ebony mimic is given away" );

			//one that is awake notices the hero sooner or later, one that sleeps does not see him
			int away = -1;
			for (int i = 0; i < w.vis.length; i++) if (plain( w, i ) && dist( w, hero, i ) >= 2) away = i;
			World.Char rat = spawned( c, "Rat", away );
			c.await( "the sight of the rat", 5, () -> sightOf( w, rat.id ) != null );
			for (int i = 0; i < 30 && (sightOf( w, rat.id ) == null || sightOf( w, rat.id ).bits != 3); i++) {
				c.tap( "wait" );
				c.ticks( 6 );
				c.ready();
			}
			unless( sightOf( w, rat.id ) != null && sightOf( w, rat.id ).bits == 3, "the rat has not noticed anybody: " + told( w ) );
			sightsAreShown( w, "with a rat" );
			//the ghost and others one can talk to, and allies
			for (String friend : new String[] { "Ghost", "Shopkeeper", "MirrorImage" }) {
				int room = -1;
				for (int i = 0; i < w.vis.length; i++) {
					int cell = i;
					if (plain( w, i ) && w.chars.values().stream().noneMatch( x -> x.cell == cell ) && w.heaps.stream().noneMatch( x -> x.cell == cell )) room = i;
				}
				World.Char f = spawned( c, friend, room );
				c.await( "the sight of " + friend, 5, () -> sightOf( w, f.id ) != null );
				unless( (sightOf( w, f.id ).bits & 23) == 16 && sightOf( w, f.id ).fw > 0, friend + " is told as " + sightOf( w, f.id ).bits );
			}
			sightsAreShown( w, "with friends" );
			c.debug( "give PotionOfInvisibility 1 1" );
			c.quickSlot( 1, 0 );
			c.await( "the rat not to see an invisible hero", 10, () -> sightOf( w, rat.id ) != null && (sightOf( w, rat.id ).bits & 1) == 0 );

			c.debug( "map" );
			c.await( "the way down", 5, () -> way( w, 1 ) != null );
			unless( w.exit == -1 || way( w, 1 ).cell == w.exit, "the way down: " + told( w ) );
			unless( way( w, 0 ).fx != way( w, 1 ).fx, "both ways have one picture" );
			String before = told( w );
			try (Client other = host.connect()) {
				other.await( "the same after connecting again", 10, () -> told( other.world ).equals( before ) );
			}
			host.checkOutput();
		}
		try (Host host = new Host( new File( dir, "far" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.debug( "god on" );
			c.goTo( 3 );
			c.closeWindows();
			//placed, not spawned, so that it can be woken later
			int chest = freeCellNextTo( w, w.hero().cell, true );
			c.debug( "place Mimic " + chest + " keep hidden" );
			c.await( "the mimic", 5, () -> w.chars.values().stream().anyMatch( x -> x.cell == chest ) );
			World.Char m = w.chars.values().stream().filter( x -> x.cell == chest ).findFirst().get();
			c.await( "the sight of the mimic", 5, () -> sightOf( w, m.id ) != null );
			//those behind walls are known by mind vision, and do not see the hero
			sightsAreShown( w, "at depth 3" );
			int near = w.sights.size();
			c.debug( "give PotionOfMindVision 1 1" );
			c.quickSlot( 1, 0 );
			c.await( "mind vision", 10, () -> w.sights.size() > near );
			c.ready();
			c.seconds( 1 );
			sightsAreShown( w, "with mind vision" );
			int blind = 0;
			for (World.Sight s : w.sights) if (s.bits != 4 && dist( w, s.cell, w.hero().cell ) > 12) {
				blind++;
				unless( (s.bits & 1) == 0, s.name + " sees the hero from " + dist( w, s.cell, w.hero().cell ) + " cells away" );
				//the game counts its cell as in view, so only this tells that it is elsewhere
				unless( (w.vis[s.cell] & 4) != 0 && (s.bits & 8) != 0, s.name + " behind walls is not said to be only sensed: " + s.bits );
			}
			unless( blind > 0, "nobody was far away: " + told( w ) );

			//a chest that was seen stays on the map, and so does the false one
			c.debug( "map" );
			c.await( "the way down", 5, () -> way( w, 1 ) != null );
			int to = way( w, 1 ).cell;
			for (int i = 0; i < 60 && dist( w, w.hero().cell, m.cell ) < 12; i++) {
				c.cell( to, 0 );
				c.ticks( 20 );
				c.ready();
				if (w.depth != 3) break;
			}
			unless( w.depth == 3 && (w.vis[m.cell] & 4) == 0, "the mimic is still in view" );
			unless( sightOf( w, m.id ) != null && sightOf( w, m.id ).bits == 4, "out of view the mimic is no longer told like a chest" );

			//one that wakes unseen stays a chest to the player, until he sees it
			c.debug( "act call stopHiding" );
			int turns = 0;
			for (; turns < 60 && sightOf( w, m.id ) != null && sightOf( w, m.id ).bits == 4; turns++) {
				unless( sightOf( w, m.id ).cell == chest, "the chest walks" );
				c.tap( "wait" );
				c.ticks( 6 );
				c.ready();
			}
			unless( sightOf( w, m.id ) != null, "a mimic that woke unseen was given away after " + turns + " turns" );
			unless( sightOf( w, m.id ).bits != 4 && turns > 1, "the mimic did not come, this check sees nothing: " + turns );
			host.checkOutput();
		}
	}

	/** enemies move in every turn, so where one is counts when the hero is ready */
	private static int placeOf( Client c, int id ) throws IOException {
		c.ready();
		c.seconds( 0.3 );
		unless( c.world.chars.containsKey( id ), "it is gone" );
		return c.world.chars.get( id ).cell;
	}

	private static int asks( World w ) {
		int id = -1;
		for (World.Event e : w.events) if (e.name.equals( "wandAsks" )) id = e.a;
		return id;
	}

	/** the first pull: it asks, without a window, and nothing else happens */
	private static void asked( Client c, int id ) throws IOException {
		World w = c.world;
		int cell = placeOf( c, id ), hp = w.chars.get( id ).hp, at = w.hero().cell;
		c.cell( cell, 3 );
		c.await( "the wand to ask", 5, () -> asks( w ) == id );
		c.seconds( 0.5 );
		unless( asks( w ) == id && w.topWindow() == null && w.chars.get( id ).hp == hp && w.hero().cell == at && w.ready, "the first pull did something" );
	}

	private static void notAsked( Client c, int cell, int button, String why ) throws IOException {
		c.ready();
		int before = c.world.events( "wandAsks" );
		c.cell( cell, button );
		c.seconds( 1 );
		unless( c.world.events( "wandAsks" ) == before, why );
	}

	private static File[] kept( Host host ) {
		File[] all = new File( host.data, "Pictures" ).listFiles();
		if (all == null) return new File[0];
		Arrays.sort( all );
		return all;
	}

	/** waits for the picture of the run, keeps it by its button and compares the file with what the window shows */
	private static void keepRun( Host host, Client c, String name ) throws Exception {
		World w = c.world;
		c.await( "the picture of the run, " + name, 12, () -> w.topWindow() != null && w.topWindow().cls.equals( "WndRun" ) );
		quiet( c );
		png( w, name + ".png", 0x406080 );
		int before = kept( host ).length;
		World.Region r = w.topWindow();
		int[] shown = w.surface.clone();
		c.click( r.x + r.w * 0.33f, r.y + r.h - r.h * 0.07f );
		c.await( "the picture to be kept", 5, () -> kept( host ).length == before + 1 );
		quiet( c );
		png( w, name + "-kept.png", 0x406080 );
		World.Region now = w.topWindow();
		unless( now != null && now.toString().equals( r.toString() ), "the window after keeping it: " + now + ", before " + r );
		java.awt.image.BufferedImage file = ImageIO.read( kept( host )[before] );
		ImageIO.write( file, "png", new File( dir, name + "-file.png" ) );
		unless( file.getWidth() == r.w * 2 && file.getHeight() < r.h * 2 && file.getHeight() > r.h * 1.5, "the file is " + file.getWidth() + "x" + file.getHeight() + " for " + r );
		//all but the lower edge, where the buttons were
		int differ = 0, all = 0;
		for (int y = 12; y < file.getHeight() / 2 - 24; y++) for (int x = 12; x < r.w - 12; x++) {
			int a = file.getRGB( x * 2, y * 2 ), b = shown[(r.y + y) * w.surfaceW + r.x + x];
			all++;
			for (int s = 0; s < 24; s += 8) if (Math.abs( (a >> s & 255) - (b >> s & 255) ) > 60) { differ++; break; }
		}
		unless( differ < all / 200, differ + " of " + all + " pixels of the file are not those of the window" );
		//the button is used up
		c.click( r.x + r.w * 0.33f, r.y + r.h - r.h * 0.07f );
		c.seconds( 0.5 );
		unless( kept( host ).length == before + 1, "kept twice" );
	}

	private static void turns() throws Exception {
		File data = new File( dir, "data" );
		int cell, far;
		try (Host host = new Host( data ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.closeWindows();
			//the stones are thrown at a cell beside him, and he makes a step
			int stones = w.slots[0].qty, before = w.hero().cell;
			c.quickSlot( 0, 0 );
			c.await( "the stones to aim", 5, () -> w.targeting );
			c.cell( freeCellNextTo( w, before, true ), 0 );
			c.await( "a stone less", 5, () -> w.slots[0].qty == stones - 1 && w.ready );
			c.cell( freeCellNextTo( w, before, true ), 0 );
			c.await( "a step", 5, () -> w.hero().cell != before && w.ready );
			cell = w.hero().cell;
			c.seconds( 1 );
			host.process.destroyForcibly();
			host.process.waitFor();
		}
		int length;
		try (Host host = new Host( data ); Client c = host.connect()) {
			World w = c.world;
			c.load( 1 );
			unless( w.hero().cell == cell, "he stands at " + w.hero().cell + ", not at " + cell );
			unless( w.slots[0].qty == 2 && w.heaps.stream().anyMatch( h -> h.title.toLowerCase( java.util.Locale.ROOT ).contains( "stone" ) ), "the stones: " + w.slots[0].qty );
			//the middle of a long walk
			int goal = -1;
			for (int i = 0; i < w.vis.length; i++) if (plain( w, i ) && (goal == -1 || dist( w, cell, i ) > dist( w, cell, goal ))) goal = i;
			length = dist( w, cell, goal );
			unless( length >= 3, "no way to go" );
			c.cell( goal, 0 );
			int to = goal;
			c.await( "the last but one step", 10, () -> dist( w, w.hero().cell, to ) <= 1 );
			far = w.hero().cell;
			host.process.destroyForcibly();
			host.process.waitFor();
		}
		try (Host host = new Host( data ); Client c = host.connect()) {
			World w = c.world;
			c.load( 1 );
			unless( dist( w, w.hero().cell, far ) <= 1, "of a walk of " + length + " the last " + dist( w, w.hero().cell, far ) + " steps are lost" );
			c.step( 0, 1 );
			c.step( 1, 0 );
			c.debug( "die Rat" );
			c.seconds( 2 );
			host.process.destroyForcibly();
			host.process.waitFor();
		}
		try (Host host = new Host( data ); Client c = host.connect()) {
			c.debugOnly( "load 1" );
			c.await( "the refusal", 10, () -> !c.world.debugAnswers.isEmpty() );
			unless( c.world.debugAnswers.get( 0 ).startsWith( "0 " ), "the dead hero lives: " + c.world.debugAnswers );
			for (File f : new File( data, "game1" ).listFiles()) unless( !f.getName().endsWith( ".turn" ), "left over: " + f );
		}
	}

	private static void ending() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "die Rat" );
			c.seconds( 1.5 );
			unless( w.topWindow() == null, "it covers the game over: " + w.topWindow() );
			c.await( "the picture", 8, () -> w.topWindow() != null );
			//whoever still fights as he dies must not miss it
			c.tap( "back" );
			c.seconds( 0.5 );
			unless( w.topWindow() != null, "closed at once" );
			unless( kept( host ).length == 0, "kept without being asked" );
			keepRun( host, c, "run-rat" );
			c.closeWindows();
			c.seconds( 5 );
			unless( w.topWindow() == null && w.inGame, "it comes back: " + w.topWindow() );

			c.newGame( "MAGE", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "goto 15" );
			c.await( "floor 15", 30, () -> w.inGame && w.depth == 15 );
			c.ready();
			c.closeWindows();
			c.debug( "die DM300" );
			keepRun( host, c, "run-dm300" );
			World.Region r = w.topWindow();
			c.click( r.x + r.w * 0.82f, r.y + r.h - r.h * 0.07f );
			c.await( "the button to close it", 5, () -> w.topWindow() == null );

			c.newGame( "HUNTRESS", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "win" );
			c.await( "the surface", 15, () -> w.scene.equals( "SurfaceScene" ) );
			c.seconds( 2 );
			c.debug( "scene RankingsScene" );
			c.await( "the rankings", 15, () -> w.scene.equals( "RankingsScene" ) );
			c.seconds( 2 );
			png( w, "run-won.png", 0x406080 );
			//the menus do not tell their windows: it is where the last one was, and the file tells what it was
			int before = kept( host ).length;
			c.click( r.x + r.w * 0.33f, r.y + r.h - r.h * 0.07f );
			c.await( "the picture of the won game to be kept", 5, () -> kept( host ).length == before + 1 );
			ImageIO.write( ImageIO.read( kept( host )[before] ), "png", new File( dir, "run-won-file.png" ) );
			host.checkOutput();
		}
	}

	private static void wands() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "MAGE", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "god on" );
			int hero = w.hero().cell, away = -1;
			for (int d = 1; d <= 4; d++) for (int s : new int[]{ 1, -1, w.w, -w.w }) {
				boolean free = true;
				for (int i = 1; i <= d; i++) free &= plain( w, hero + s * i );
				if (free) away = hero + s * d;
			}
			unless( away != -1 && dist( w, hero, away ) >= 2, "no room for a shot" + around( w, hero ) );
			int id = spawned( c, "DM200", away ).id, full = w.chars.get( id ).hp;

			//left alone it gives up, and then the next pull is a first one again
			asked( c, id );
			c.await( "it to give up", 7, () -> asks( w ) == -1 );
			asked( c, id );
			//a click where nothing is, as B makes one
			int inert = -1;
			for (int i = 0; i < w.terrain.length && inert == -1; i++) if (w.terrain[i] == 4 && dist( w, i, hero ) > 6) inert = i;
			c.cell( inert, 0 );
			c.await( "a click elsewhere to end it", 2, () -> asks( w ) == -1 );
			unless( w.chars.get( id ).hp == full && w.hero().cell == hero && !w.targeting, "it shot without a second pull" );
			//opening something ends it too
			asked( c, id );
			c.tap( "back" );
			c.await( "the menu to end it", 3, () -> asks( w ) == -1 && w.topWindow() != null );
			c.closeWindows();

			//the staff holds four charges, and then there is nothing to ask
			for (int shot = 1; shot <= 4; shot++) {
				int before = w.chars.get( id ).hp;
				asked( c, id );
				c.cell( w.chars.get( id ).cell, 3 );
				c.await( "shot " + shot + " to hit", 5, () -> w.chars.get( id ).hp < before );
				unless( w.hero().cell == hero && w.topWindow() == null && asks( w ) == -1, "after the shot: a window, a step or still asking" );
			}
			notAsked( c, placeOf( c, id ), 3, "asked with an empty staff" );

			//a wand from the bag is in the hand while it is aimed
			c.ready();
			c.debug( "give WandOfFrost 1 3" );
			c.ready();
			String staff = w.equipment[0].name;
			c.quickSlot( 3, 0 );
			c.await( "the wand to aim", 5, () -> w.targeting && w.aim == 2 );
			c.await( "the wand in the hand", 5, () -> w.equipment[0].name.toLowerCase().contains( "frost" ) );
			asked( c, id );
			unless( w.targeting && w.equipment[0].name.toLowerCase().contains( "frost" ), "in the hand while it asks: " + w.equipment[0].name );
			int before = w.chars.get( id ).hp;
			c.cell( w.chars.get( id ).cell, 3 );
			c.await( "the wand to hit", 5, () -> w.chars.get( id ).hp < before );
			c.await( "the staff again", 5, () -> w.equipment[0].name.equals( staff ) );

			//charged again: blows and clicks on himself are not asked about
			c.debug( "give ScrollOfRecharging 1 4" );
			c.ready();
			c.quickSlot( 4, 0 );
			c.seconds( 1 );
			for (int i = 0; i < 12; i++) { c.ready(); c.tap( "wait" ); }
			c.ready();
			unless( dist( w, w.hero().cell, w.chars.get( id ).cell ) == 1, "the enemy did not come" );
			//asking about one enemy must not let the other be shot with a single pull
			int second = spawned( c, "Rat", freeCellNextTo( w, w.hero().cell, true ) ).id, rat = w.chars.get( second ).hp;
			asked( c, id );
			asked( c, second );
			unless( w.chars.get( second ).hp == rat, "the other one was shot at once" );
			int hp = w.chars.get( id ).hp;
			//a blow can miss
			for (int i = 0; i < 20 && w.chars.containsKey( id ) && w.chars.get( id ).hp == hp; i++) {
				c.ready();
				c.cell( placeOf( c, id ), 0 );
				c.seconds( 1 );
				unless( asks( w ) == -1, "a blow was asked about" );
			}
			unless( !w.chars.containsKey( id ) || w.chars.get( id ).hp < hp, "blows do nothing" );
			notAsked( c, w.hero().cell, 3, "asked about himself" );
			host.checkOutput();
		}
		//who has neither
		try (Host host = new Host( new File( dir, "warrior" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "WARRIOR", "AAA-AAA-AAA" );
			c.closeWindows();
			c.debug( "god on" );
			World.Char rat = spawned( c, "Rat", freeCellNextTo( w, w.hero().cell, true ) );
			notAsked( c, rat.cell, 3, "asked with a sword" );
			host.checkOutput();
		}
	}

	private static String state( World w ) {
		StringBuilder s = new StringBuilder();
		s.append( w.scene ).append( w.depth ).append( w.levelClass ).append( Arrays.toString( w.terrain ) ).append( Arrays.toString( w.vis ) ).append( Arrays.toString( w.fog ) );
		s.append( Arrays.toString( w.base ) ).append( Arrays.toString( w.raised ) ).append( Arrays.toString( w.feature ) ).append( Arrays.toString( w.variance ) );
		for (World.Heap h : w.heaps) s.append( h.cell ).append( h.title ).append( h.type ).append( h.count );
		for (World.Trap h : w.traps) s.append( h.cell ).append( h.name ).append( h.active );
		for (World.Plant h : w.plants) s.append( h.cell ).append( h.cls );
		for (World.Custom h : w.customs.values()) s.append( h.x ).append( h.y ).append( h.cls ).append( Arrays.toString( h.data ) );
		ArrayList<Integer> ids = new ArrayList<>( w.chars.keySet() );
		java.util.Collections.sort( ids );
		for (int i : ids) s.append( i ).append( w.chars.get( i ).cls ).append( w.chars.get( i ).cell ).append( w.chars.get( i ).hp );
		s.append( w.hp ).append( '/' ).append( w.ht ).append( w.gold ).append( w.lvl ).append( w.cell ).append( w.buffs );
		for (World.Slot x : w.slots) s.append( x.name ).append( x.qty );
		for (World.Slot x : w.equipment) s.append( x.name );
		return s.append( w.targeting ).append( w.music ).toString();
	}

	private static void connections() throws Exception {
		File data = new File( dir, "data" );
		String before;
		int cell;
		byte[] terrain;
		try (Host host = new Host( data )) {
			for (String wrong : new String[]{ "", "wrong", Host.TOKEN + "x" }) {
				try (Client c = new Client( host.port, wrong )) {
					c.await( "nothing", 3, () -> !c.world.version.isEmpty() );
					throw new Failure( "the token '" + wrong + "' is accepted" );
				} catch (IOException e) {
					//as it should be
				}
			}
			int others = 0;
			for (java.net.NetworkInterface n : java.util.Collections.list( java.net.NetworkInterface.getNetworkInterfaces() )) {
				for (java.net.InetAddress a : java.util.Collections.list( n.getInetAddresses() )) {
					if (a.isLoopbackAddress() || a.isLinkLocalAddress()) continue;
					others++;
					try (java.net.Socket s = new java.net.Socket()) {
						s.connect( new java.net.InetSocketAddress( a, host.port ), 1000 );
						throw new Failure( "it can be reached at an address of the network" );
					} catch (IOException e) {
						//as it should be
					}
				}
			}
			System.out.println( "  tried " + others + " addresses of the network" );

			Client first = host.connect();
			first.newGame( "ROGUE", "MMM-NNN-OOO" );
			first.closeWindows();
			first.goTo( 3 );
			first.closeWindows();
			quiet( first );
			before = state( first.world );
			//gone without a word
			first.close();
			try (Client c = host.connect()) {
				c.ready();
				quiet( c );
				unless( c.world.version.startsWith( "4.0.4" ) && c.world.debug, "version " + c.world.version );
				unless( state( c.world ).equals( before ), "the state differs after coming back:\n" + before + "\n" + state( c.world ) );

				//a second client takes the place of one that hangs
				try (Client second = host.connect()) {
					second.ready();
					boolean closed = false;
					try {
						c.await( "the end", 5, () -> false );
					} catch (IOException e) {
						closed = true;
					}
					unless( closed, "two clients at once" );

					World w = second.world;
					File save = new File( data, "game1/game.dat" );
					save.delete();
					second.lifecycle( 0 );
					second.await( "the save", 10, () -> w.events( "saved" ) > 0 );
					unless( save.length() > 100, "nothing was saved" );
					int at = w.cell;
					int next = freeCellNextTo( w, at, true );
					second.step( next % w.w - at % w.w, next / w.w - at / w.w );
					second.seconds( 1 );
					unless( w.cell == at, "the hero moves while the game is paused" );
					second.lifecycle( 1 );
					second.ready();
					int now = freeCellNextTo( w, w.cell, true );
					second.step( now % w.w - w.cell % w.w, now / w.w - w.cell / w.w );
					second.await( "a step after resuming", 5, () -> w.cell == now );
					second.ready();
					second.seconds( 0.5 );
					cell = w.cell;
					terrain = w.terrain.clone();
					second.lifecycle( 2 );
					unless( host.process.waitFor( 10, java.util.concurrent.TimeUnit.SECONDS ), "it does not quit" );
					unless( host.process.exitValue() == 0, "it ends with " + host.process.exitValue() );
				}
			}
			host.checkOutput();
		}
		try (Host host = new Host( data ); Client c = host.connect()) {
			c.debug( "load 1" );
			c.ready();
			c.seconds( 0.5 );
			unless( c.world.cell == cell && c.world.depth == 3 && Arrays.equals( terrain, c.world.terrain ), "the saved game is another one" );
			host.checkOutput();
		}
	}

	// *** a client that does not read ***

	private static int frames( String stats ) {
		return Integer.parseInt( stats.replaceAll( ".*frames=(\\d+).*", "$1" ) );
	}

	private static void slow() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			c.newGame( "HUNTRESS", "SLO-WWW-WWW" );
			c.debug( "god on" );
			c.debug( "autoplay on" );
			c.seconds( 2 );
			int before = frames( c.debug( "stats" ) );
			int answers = w.debugAnswers.size();
			for (int i = 0; i < 40; i++) {
				c.debugOnly( "stats" );
				Thread.sleep( 125 );
			}
			c.await( "all answers", 20, () -> w.debugAnswers.size() >= answers + 40 );
			int last = before;
			for (String a : w.debugAnswers.subList( answers, answers + 40 )) {
				int f = frames( a );
				unless( f > last, "answers are out of order or were given late: " + last + ", " + f );
				last = f;
			}
			unless( last - before > 200, "the game made only " + (last - before) + " frames in 5 s while nobody read" );
			System.out.println( "  " + (last - before) + " frames in 5 s while nobody read" );
			c.debug( "autoplay off" );
			c.ready();
			c.closeWindows();
			compare( c, "after a pause of the client" );
			host.checkOutput();
		}
	}

	// *** what it costs ***

	private static void load() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
			Meter m = c.meter = new Meter( host, c );
			//limits: MB/s of the world and of the UI, KB of the world in a tick, percent of a core, MB/s allocated
			c.await( "a scene", 60, () -> !w.scene.isEmpty() && w.surface != null );
			c.debug( "scene TitleScene" );
			c.await( "the title", 60, () -> w.scene.equals( "TitleScene" ) );
			//most of it is compiled by then
			c.seconds( 12 );
			m.measure( "title", 0.1, 40, 2, 50, 40, () -> c.seconds( 8 ) );

			c.newGame( "WARRIOR", "LOA-DLO-ADL" );
			c.closeWindows();
			c.debug( "god on" );
			m.measure( "standing", 1.5, 0.5, 40, 25, 40, () -> c.seconds( 8 ) );

			//to and fro, but not onto the stairs, which would ask or leave
			int off = freeCellNextTo( w, w.cell, true );
			unless( off != -1, "no room beside the stairs" );
			c.step( off % w.w - w.cell % w.w, off / w.w - w.cell / w.w );
			c.await( "a step off the stairs", 5, () -> w.cell == off );
			c.ready();
			int home = w.cell, there = freeCellNextTo( w, home, true );
			unless( there != -1, "no room beside the hero" );
			int dx = there % w.w - home % w.w, dy = there / w.w - home / w.w;
			List<Double> ms = new ArrayList<>();
			m.measure( "stepping", 1.5, 1, 40, 25, 40, () -> {
				for (int i = 0; i < 40; i++) {
					c.ready();
					int from = w.cell, sign = from == home ? 1 : -1;
					long t = System.nanoTime();
					c.step( sign * dx, sign * dy );
					c.await( "a step", 5, () -> w.cell != from );
					ms.add( (System.nanoTime() - t) / 1e6 );
				}
			} );
			ms.sort( null );
			System.out.printf( "  from a step sent to the tick that shows the new cell: median %.0f ms, 95%% %.0f ms, longest %.0f ms%n", ms.get( 20 ), ms.get( 37 ), ms.get( 39 ) );
			unless( ms.get( 20 ) <= 50 && ms.get( 37 ) <= 100, "steps answer late: " + ms );

			c.debug( "autoplay on" );
			m.measure( "playing", 2, 2, 60, 30, 60, () -> c.seconds( 20 ) );
			c.debug( "autoplay off" );
			c.ready();
			c.closeWindows();

			c.tap( "hero_info" );
			c.await( "the hero window", 5, () -> w.topWindow() != null );
			c.seconds( 1 );
			m.measure( "window", 1.5, 0.5, 40, 30, 40, () -> c.seconds( 5 ) );
			c.closeWindows();

			//as much as there will ever be: a big floor all in sight, and a crowd on it
			c.goTo( 22 );
			c.closeWindows();
			c.debug( "reveal" );
			c.ticks( 30 );
			int put = 0;
			String[] mobs = { "Rat", "Gnoll", "Crab", "Bat", "Brute", "Shaman", "Ghoul", "Golem", "Succubus", "Eye", "Scorpio" };
			for (int r = 2; r < 12 && put < 30; r++) {
				for (int i = 0; i < w.vis.length && put < 30; i++) {
					if (dist( w, i, w.cell ) != r || !plain( w, i )) continue;
					c.debugOnly( "spawn " + mobs[put++ % mobs.length] + " " + i );
				}
			}
			unless( put >= 10, "room for only " + put + " creatures" );
			c.sync();
			System.out.println( "  a crowd of " + w.chars.size() + " creatures and " + w.visuals.size() + " visuals on a floor of " + w.vis.length + " cells" );
			m.measure( "crowd", 4, 2, 120, 40, 80, () -> c.seconds( 8 ) );
			unless( m.failures.isEmpty(), String.join( " | ", m.failures ) );
			host.checkOutput();
		}
	}

	// *** floors ***

	private static void same( File expected, File actual, String what ) throws IOException {
		unless( expected.exists(), "nothing to compare with: " + expected );
		List<String> a = Files.readAllLines( expected.toPath() ), b = Files.readAllLines( actual.toPath() );
		for (int i = 0; i < Math.max( a.size(), b.size() ); i++) {
			String x = i < a.size() ? a.get( i ) : "nothing", y = i < b.size() ? b.get( i ) : "nothing";
			unless( x.equals( y ), what + " differs in line " + (i + 1) + ":\n  original " + x + "\n  bridge   " + y );
		}
	}

	/**
	 * Has the original make each floor of a played game again, from the game as it was when the hero left the floor before.
	 * What was played before does change floors, in the original too: no artifact comes twice, a shop sells the bag that
	 * suits the hero, and some of these items draw random numbers when they are made, so that all after them is another.
	 */
	private static void again( File floors, File out ) throws Exception {
		List<String> command = new ArrayList<>();
		command.add( System.getProperty( "java.home" ) + "/bin/java" );
		if (System.getProperty( "os.name" ).startsWith( "Mac" )) command.add( "-XstartOnFirstThread" );
		for (String a : java.lang.management.ManagementFactory.getRuntimeMXBean().getInputArguments()) if (a.startsWith( "-XX:" )) command.add( a );
		command.addAll( Arrays.asList( "-Xmx512m", "-Dfile.encoding=UTF-8", "-Djava.awt.headless=true", "-cp", System.getProperty( "java.class.path" ),
				VanillaFloors.class.getName(), new File( dir, "again-data" ).getPath(), out.getPath(), "@" + floors.getPath() ) );
		Process p = new ProcessBuilder( command ).redirectErrorStream( true ).redirectOutput( new File( dir, "again.log" ) ).start();
		boolean ended = p.waitFor( 300, java.util.concurrent.TimeUnit.SECONDS );
		if (!ended) p.destroyForcibly();
		unless( ended && p.exitValue() == 0, "the original did not make the floors again, see " + dir + "/again.log" );
	}

	/** a data folder with the journal that the original had, see VanillaFloors */
	private static File data( String name, File vanilla ) throws IOException {
		File data = new File( dir, name );
		data.mkdirs();
		if (vanilla != null) Files.copy( new File( vanilla.getParentFile(), "data/journal.dat" ).toPath(), new File( data, "journal.dat" ).toPath() );
		return data;
	}

	private static void floors( File vanilla, String[] runs ) throws Exception {
		try (Host host = new Host( data( "data", vanilla ) ); Client c = host.connect()) {
			int n = 0;
			for (String run : runs) {
				String[] p = run.split( ":" );
				File out = new File( dir, p[0] + "-" + p[1] );
				out.mkdirs();
				c.debug( "dumpfloors " + out );
				c.newGame( p[0], p[1] );
				for (int d = 2; d <= 26; d++) c.goTo( d );
				for (int d = 1; d <= 26; d++) {
					same( new File( vanilla, p[0] + "-" + p[1] + "/" + d + "-0.txt" ), new File( out, d + "-0.txt" ), run + " depth " + d );
					n++;
				}
			}
			System.out.println( "  " + n + " floors are the same" );
			host.checkOutput();
		}
	}

	/** vanilla: the folder with the floors of the original, or null to only play */
	private static void autoplay( String cls, String seed, int speed, File vanilla, int from ) throws Exception {
		try (Host host = new Host( data( "data", vanilla ) ); Client c = host.connect()) {
			World w = c.world;
			c.debug( "speed " + speed );
			c.debug( "dumpfloors " + dir + "/floors" );
			c.newGame( cls, seed );
			c.debug( "god on" );
			//only to look into what goes wrong further down
			if (from > 1) c.goTo( from );
			int n = w.debugAnswers.size();
			c.debug( "autoplay on" );
			double start = w.time;
			c.await( "the end of the game", 900, () -> w.debugAnswers.size() > n + 1 );
			String end = w.debugAnswers.get( n + 1 );
			System.out.printf( "  %s; %.0f s of game time%n", end, w.time - start );
			System.out.println( "  visuals " + new java.util.TreeSet<>( w.seenVisuals ) );
			System.out.println( "  sounds " + w.sounds.size() + ", events " + w.events.size() + ", log " + w.log.size() + ", UI " + w.uiFrames + " frames, " + w.uiBytes + " bytes" );
			unless( end.startsWith( "1 " ), end );
			for (int d = from; d <= 26; d++) {
				File floor = new File( dir, "floors/" + d + "-0.txt" );
				unless( floor.exists(), "never came to depth " + d );
			}
			if (vanilla != null) {
				File floors = new File( dir, "floors" ), again = new File( dir, "again" );
				File unplayed = new File( vanilla, cls + "-" + seed );
				same( new File( unplayed, "1-0.txt" ), new File( floors, "1-0.txt" ), "depth 1" );
				again( floors, again );
				int alike = 0;
				for (int d = 2; d <= 26; d++) {
					same( new File( again, d + "-0.txt" ), new File( floors, d + "-0.txt" ), "depth " + d );
					if (Arrays.equals( Files.readAllBytes( new File( unplayed, d + "-0.txt" ).toPath() ), Files.readAllBytes( new File( floors, d + "-0.txt" ).toPath() ) )) alike++;
				}
				System.out.println( "  26 floors are what the original makes, " + (alike + 1) + " also without having played" );
			}
			for (String e : new String[]{ "descend", "bossSlain", "pickup", "heroHit", "shake", "flash", "levelUp" }) unless( w.events( e ) > 0, "no event " + e );
			unless( w.events( "bossSlain" ) >= 5, "only " + w.events( "bossSlain" ) + " bosses" );
			host.checkOutput();
		}
	}

	/** the way down at the normal speed, and at the highest */
	private static void speed( String cls, String seed, int depth, File vanilla ) throws Exception {
		Thread[] threads = new Thread[2];
		Throwable[] failed = new Throwable[2];
		int[] speeds = { 1, 1000 };
		for (int i = 0; i < 2; i++) {
			int n = i;
			threads[i] = new Thread( () -> {
				File floors = new File( dir, "speed" + speeds[n] );
				try (Host host = new Host( data( "data" + speeds[n], vanilla ) ); Client c = host.connect()) {
					c.debug( "speed " + speeds[n] );
					c.debug( "dumpfloors " + floors );
					c.newGame( cls, seed );
					c.debug( "god on" );
					c.debug( "autoplay on" );
					c.await( "depth " + depth + " at speed " + speeds[n], 900, () -> new File( floors, depth + "-0.txt" ).exists() );
					host.checkOutput();
				} catch (Throwable e) {
					failed[n] = e;
				}
			} );
			threads[i].start();
		}
		for (Thread t : threads) t.join();
		for (Throwable e : failed) if (e != null) throw new Exception( e );
		for (int d = 1; d <= depth; d++) {
			same( new File( vanilla, cls + "-" + seed + "/" + d + "-0.txt" ), new File( dir, "speed1/" + d + "-0.txt" ), "depth " + d + " at speed 1" );
			same( new File( dir, "speed1/" + d + "-0.txt" ), new File( dir, "speed1000/" + d + "-0.txt" ), "depth " + d );
		}
		System.out.println( "  " + depth + " floors are the same at speed 1 and 1000" );
	}
}
