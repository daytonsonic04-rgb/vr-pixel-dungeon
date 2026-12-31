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

import java.io.File;
import java.util.ArrayDeque;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;

/**
 * Uses every kind of item by every action it has, through the inventory as a VR player does, and goes every way from
 * there: cancels, aims at a monster, at oneself, at the floor and at a wall, picks items, presses each button.
 *
 * FAILS IF the client is not told what the game waits for (Targeting with its prompt and Hints with how one aims,
 *   Hints for choosing an item, TextInput, a window region for each window), or is told so when it does not; a button
 *   that can be pressed lies in no region or off the surface; an action cannot be started, does not come to an end
 *   within 25 s of real time (some minutes of game time), or cannot be left with the back button; the game reports an exception, hangs or stops.
 * usage: Explore <data> <out> <part> <parts> [filter regex]
 */
public class Explore {

	static Rig r;
	static int cases, paths, waits;
	static final String[] EXTRAS = { "LeatherArmor", "Sword", "WandOfFrost", "ScrollOfRage", "PotionOfHaste", "Sungrass$Seed", "RingOfMight", "StoneOfFear", "MeatPie", "Dart", "GooBlob", "Waterskin" };

	static String extrasFor( String cls ) { return cls; }

	/** which hero uses it best: class, subclass, ability */
	static String[] heroFor( String cls, String path ) {
		if (path.startsWith( "items.weapon.melee." ) && !cls.equals( "MagesStaff" )) return new String[]{ "DUELIST", "CHAMPION", "-" };
		if (cls.equals( "MagesStaff" ) || path.startsWith( "items.wands." )) return new String[]{ "MAGE", "BATTLEMAGE", "-" };
		if (cls.equals( "CloakOfShadows" )) return new String[]{ "ROGUE", "ASSASSIN", "-" };
		if (cls.equals( "SpiritBow" )) return new String[]{ "HUNTRESS", "SNIPER", "-" };
		if (cls.equals( "HolyTome" )) return new String[]{ "CLERIC", "PRIEST", "-" };
		return new String[]{ "WARRIOR", "-", "-" };
	}

	static int centre, width;

	static void setup( String cls, String path, boolean known, boolean equip, String mob ) throws Exception {
		String[] a = r.p( "reset", "30" ).split( " " );
		centre = Integer.parseInt( a[0] );
		width = Integer.parseInt( a[1] );
		String[] h = heroFor( cls, path );
		r.p( "hero", h[0], h[1], h[2], "3" );
		for (String x : EXTRAS) {
			//its own class is looked for by name
			if (!x.equals( cls )) r.p( "give", x, "3", x.equals( "LeatherArmor" ) || x.startsWith( "ScrollOfR" ) || x.startsWith( "PotionOfH" ) || x.startsWith( "Ring" ) ? "0" : "1" );
		}
		if (path.startsWith( "items.weapon.missiles.darts" )) r.p( "give", "Crossbow", "1", "1", "equip" );
		r.p( "give", cls, "3", known ? "1" : "0", equip ? "equip" : "" );
		if (!mob.isEmpty()) r.p( "mob", mob, Integer.toString( centre + 3 ) );
		//as after some turns
		r.tick( 3 );
	}

	/** opens the item's window and presses the button of the action. False if there is none */
	static boolean start( String cls, String label ) throws Exception {
		r.p( "bag", cls );
		r.tick( 2 );
		Rig.Btn slot = null;
		for (Rig.Btn b : r.ui()) if (b.root.equals( "InventoryPane" ) && b.item.equals( cls ) && Rig.button( b )) slot = b;
		if (slot == null) { r.fault( "the item is not in the pane, or cannot be pressed" ); return false; }
		r.click( slot );
		Map<String, String> s = r.settle( 15 );
		if (s == null || !s.get( "windows" ).equals( "WndUseItem" )) { r.fault( "a click on " + slot + " opened " + s + ", now " + r.ui() ); return false; }
		r.check( s );
		for (Rig.Btn b : r.windowButtons()) {
			if (b.label.equals( label ) && b.sup.equals( "RedButton" )) { r.click( b ); return true; }
		}
		r.fault( "the window has no button '" + label + "': " + r.windowButtons() );
		return false;
	}

	static String signature( Map<String, String> s ) {
		return s.get( "scene" ) + " " + s.get( "windows" ) + " " + s.get( "listener" ) + " " + s.get( "prompt" ) + " " + s.get( "selecting" );
	}

	static boolean isBag( String windows ) {
		String top = windows.substring( windows.lastIndexOf( ',' ) + 1 );
		return top.startsWith( "WndBag" ) || top.startsWith( "WndQuickBag" );
	}

	static List<String> choices( Map<String, String> s ) throws Exception {
		List<String> l = new ArrayList<>();
		l.add( "back" );
		if (!s.get( "windows" ).isEmpty()) {
			List<Rig.Btn> b = r.windowButtons();
			boolean bag = isBag( s.get( "windows" ) );
			int n = 0;
			for (int i = 0; i < b.size() && n < (bag ? 2 : 9); i++) {
				if (bag && b.get( i ).item.isEmpty()) continue;
				l.add( "btn:" + i );
				n++;
			}
		} else if ("true".equals( s.get( "aiming" ) )) {
			l.addAll( Arrays.asList( "cell:3", "cell:0", "cell:" + (2 * width), "cell:" + (-Probe.R * width), "step" ) );
		} else if ("true".equals( s.get( "selecting" ) )) {
			int n = 0;
			List<Rig.Btn> b = pane();
			for (int i = 0; i < b.size() && n < 3; i++, n++) l.add( "slot:" + i );
			if (n == 0) { System.out.println( "  no item can be chosen for " + signature( s ) ); if (Boolean.getBoolean( "debug" )) for (Rig.Btn x : r.ui()) if (x.root.equals( "InventoryPane" )) System.out.println( "    " + x ); }
		}
		return l;
	}

	static List<Rig.Btn> pane() throws Exception {
		List<Rig.Btn> l = new ArrayList<>();
		for (Rig.Btn b : r.ui()) if (b.root.equals( "InventoryPane" ) && !b.item.isEmpty() && Rig.button( b )) l.add( b );
		return l;
	}

	static void choose( String how ) throws Exception {
		if (how.equals( "back" )) r.c.tap( "back" );
		else if (how.equals( "step" )) r.c.step( -1, 0 );
		else if (how.startsWith( "cell:" )) r.c.cell( centre + Integer.parseInt( how.substring( 5 ) ), 0 );
		else {
			int n = Integer.parseInt( how.substring( how.indexOf( ':' ) + 1 ) );
			List<Rig.Btn> l = how.startsWith( "btn:" ) ? r.windowButtons() : pane();
			//the scroll that it reads is another one each time
			if (n >= l.size() && r.at.startsWith( "UnstableSpellbook" )) { System.out.println( "  another scroll this time: " + r.at ); return; }
			if (n >= l.size()) { r.fault( "button " + n + " has gone, there are " + l ); return; }
			r.click( l.get( n ) );
		}
	}

	/** back into the dungeon from wherever it led. Returns false if a new game was needed */
	static void home() throws Exception {
		Map<String, String> s = r.escape();
		if (s == null) {
			r.fault( "does not come to rest at the end: " + r.state() + "\n" );
			restart();
			return;
		}
		if (!s.get( "scene" ).equals( "GameScene" )) {
			r.c.tap( "back" );
			s = r.settle( 20 );
		}
		if (s == null || !s.get( "scene" ).equals( "GameScene" ) || !s.get( "alive" ).equals( "true" )) { restart(); return; }
		if (Rig.waiting( s )) { r.fault( "cannot be left: " + s ); restart(); }
	}

	static int games;

	static void restart() throws Exception {
		games++;
		System.out.println( "  (new game " + games + ")" );
		r.speed( 1 );
		r.p( "freeslots" );
		r.newGame( "WARRIOR", "ITE-MSI-TEM" );
		r.speed( SPEED );
	}

	/** goes on with another host */
	static void again() throws Exception {
		int faults = r.faults;
		r.close();
		r = new Rig( data, 1.5f );
		r.faults = faults;
		restart();
	}

	static final int SPEED = Integer.getInteger( "speed", 6 );
	static File data;

	interface Prepare { void run() throws Exception; }
	interface Start { boolean run() throws Exception; }

	static void explore( String cls, String path, String action, String label, boolean known, boolean equip, String mob ) throws Exception {
		explore( cls + (equip ? " worn" : "") + (known ? "" : " unknown") + " " + action, () -> setup( cls, path, known, equip, mob ), () -> start( cls, label ), 60 );
	}

	//how often each kind of waiting was gone through from end to end, as throwing is the same for a hundred things
	static final HashMap<String, Integer> done = new HashMap<>();

	/** goes every way from the start, always from the beginning. A way is the list of choices made */
	static void explore( String name, Prepare prepare, Start start, int limit ) throws Exception {
		cases++;
		HashSet<String> seen = new HashSet<>();
		ArrayDeque<List<String>> todo = new ArrayDeque<>();
		todo.add( new ArrayList<>() );
		StringBuilder tree = new StringBuilder();
		while (!todo.isEmpty() && limit-- > 0) {
			List<String> way = todo.poll();
			paths++;
			r.at = name + " " + way;
			prepare.run();
			if (!start.run()) { home(); return; }
			Map<String, String> before = null, s = r.settle( 25 );
			for (String step : way) {
				if (s == null) break;
				before = s;
				choose( step );
				s = r.settle( 25 );
			}
			r.checkOutput();
			if (s == null) {
				r.fault( "does not come to rest: " + r.state() + ", the client sees " + r.w.summary() );
				home();
				continue;
			}
			r.check( s );
			String sig = signature( s );
			if (!way.isEmpty() && way.get( way.size() - 1 ).equals( "back" ) && sig.equals( signature( before ) ) && Rig.waiting( s )) tree.append( "    back is refused by " ).append( sig ).append( '\n' );
			boolean waits = s.get( "scene" ).equals( "GameScene" ) && Rig.waiting( s );
			if (!way.isEmpty() || waits) tree.append( "    " ).append( way ).append( " -> " ).append( waits ? sig : s.get( "scene" ).equals( "GameScene" ) ? "done" + (s.get( "alive" ).equals( "true" ) ? "" : ", dead") : s.get( "scene" ) ).append( '\n' );
			if (waits && seen.add( sig ) && way.size() < 6) {
				Explore.waits++;
				int often = done.merge( sig, 1, Integer::sum );
				for (String x : choices( s )) {
					if (often > 3 && !x.matches( "back|cell:3|btn:0|slot:0" )) continue;
					List<String> next = new ArrayList<>( way );
					next.add( x );
					todo.add( next );
				}
			}
			home();
		}
		if (!todo.isEmpty()) tree.append( "    (stopped, " + todo.size() + " ways left)\n" );
		System.out.println( "CASE " + name + "\n" + tree );
		System.out.flush();
	}

	public static void main( String[] a ) throws Exception {
		data = new File( a[0] );
		int part = Integer.parseInt( a[2] ), parts = Integer.parseInt( a[3] );
		String filter = a.length > 4 ? a[4] : ".*";
		String actionFilter = a.length > 5 ? a[5] : ".*";
		r = new Rig( data, 1.5f );
		long start = System.nanoTime();
		try {
			restart();
			List<String> classes = new ArrayList<>();
			for (String l : r.p( "classes", "items.Item" ).split( "\n" )) classes.add( l );
			int n = 0;
			for (String l : classes) {
				String cls = l.substring( 0, l.indexOf( '|' ) ), path = l.substring( l.indexOf( '|' ) + 1 );
				if (!cls.matches( filter ) || n++ % parts != part || cls.compareTo( System.getProperty( "from", "" ) ) < 0) continue;
				if (cls.matches( "Placeholder|.*PlaceHolder|Backpack|Gold|EnergyCrystal|Dewdrop|LostBackpack|WndBag.*" )) { System.out.println( "SKIP " + cls + " (never in a bag)" ); continue; }
				if (cls.matches( "Plant\\$Seed|Artifact|Armor|ClassArmor|Potion|ExoticPotion|Scroll|ExoticScroll|Brew|Elixir|Runestone|Ring|Wand|Trinket|Weapon|MeleeWeapon|MissileWeapon|Key|Spell|TargetedSpell|InventorySpell|Food|Bag|Item" ) && !cls.equals( "Food" )) { System.out.println( "SKIP " + cls + " (only the base of others, the game never makes one)" ); continue; }
				for (int equip = 0; equip < 2; equip++) {
					String acts;
					try {
						setup( cls, path, true, equip == 1, "" );
						if (equip == 1 && !r.p( "items" ).matches( "(?s).*(^|\n)" + java.util.regex.Pattern.quote( cls.substring( cls.lastIndexOf( '$' ) + 1 ) ) + "\\|[^\n]*\\|true.*" )) break;
						acts = r.p( "acts", cls );
					} catch (IllegalStateException e) {
						System.out.println( "SKIP " + cls + ": " + e.getMessage().split( "\n" )[0] );
						break;
					}
					for (String x : acts.split( "\n" )) {
						if (x.isEmpty()) continue;
						String[] f = x.split( "\\|" );
						if (!f[0].matches( actionFilter )) continue;
						//how to drop, throw and put on is the same for all, so a few of each kind do
						boolean common = f[0].matches( "DROP|THROW|EQUIP|UNEQUIP" );
						if (common && !(f[0].equals( "THROW" ) && path.matches( "items\\.(potions|bombs|stones|weapon\\.missiles).*|plants.*|items.Honeypot" ) && equip == 0) && n % 12 != 0) continue;
						try {
							explore( cls, path, f[0], f[1], true, equip == 1, "Rat" );
							//unknown ones ask before they are lost
							if (path.matches( "items\\.(potions|scrolls)\\..*" ) && !path.matches( ".*(brews|elixirs).*" ) && f[0].matches( "READ|DRINK" )) explore( cls, path, f[0], f[1], false, false, "Rat" );
						} catch (IllegalStateException e) {
							r.fault( e.toString() );
							restart();
						} catch (java.io.IOException e) {
							r.fault( e + ": " + r.end() );
							again();
						}
					}
				}
			}
		} catch (Failure e) {
			r.fault( e.toString() );
			r.checkOutput();
		} finally {
			r.close();
		}
		System.out.println( (r.faults == 0 ? "PASS" : "FAIL " + r.faults + " faults") + ": " + cases + " cases, " + paths + " ways, " + waits + " kinds of waiting, " + games + " games, at most " + r.behind + " ticks behind, " + (System.nanoTime() - start) / 1000000000 + " s" );
		System.exit( r.faults == 0 ? 0 : 1 );
	}
}
