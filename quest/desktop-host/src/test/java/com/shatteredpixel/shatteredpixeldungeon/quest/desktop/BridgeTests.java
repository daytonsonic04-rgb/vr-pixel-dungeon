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

	private static final int EMPTY = 1, WALL = 4, SECRET_DOOR = 16, SECRET_TRAP = 17;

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

	private static final HashSet<Integer> wallTiles = new HashSet<>(), secretTiles = new HashSet<>();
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
			int tiles = (w.base[i] & 0xFFFF) << 16 | w.raised[i] & 0xFFFF;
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
			if (!seen) unless( w.feature[pos] < 0 || w.feature[pos] >= 128 || w.known( pos ) && w.terrain[pos] != EMPTY, when + ": the tile gives a hidden trap away at " + pos );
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
			host.checkOutput();
		}
	}

	private static void hints() throws Exception {
		try (Host host = new Host( new File( dir, "data" ) ); Client c = host.connect()) {
			World w = c.world;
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
