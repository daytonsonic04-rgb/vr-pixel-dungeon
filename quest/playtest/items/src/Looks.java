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
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Whether all that the original draws in the world when things are used gets to the client. Each item is used in the plain
 * way (aimed at a monster three cells away, the first item or button chosen), at normal speed, and the game's own scene is
 * gone through before each frame.
 *
 * FAILS IF a picture (texture and frame), a text or a shape that the game draws where the hero sees it, in at least four
 *   frames, was in no Visuals or Chars message; or something is drawn of a kind that the protocol has no way to send.
 * usage: Looks <data> <out> <part> <parts> [filter regex]
 */
public class Looks {

	static Rig r;
	static final HashMap<String, Integer> got = new HashMap<>();
	static int polygons;

	static void collect() {
		for (World.Visual v : r.w.visuals.values()) {
			if (v.cls == 3) polygons++;
			else if (v.cls == 2) add( "text " + v.text.replace( '\n', ' ' ) );
			else image( v.tex, v.fx, v.fy, v.fw, v.fh );
		}
		for (World.Char c : r.w.chars.values()) image( c.tex, c.fx, c.fy, c.fw, c.fh );
	}

	private static void add( String s ) { got.merge( s, 1, Integer::sum ); }

	private static void image( int tex, int x, int y, int w, int h ) {
		World.Texture t = r.w.textures.get( tex );
		add( "image " + (t == null ? "none" : t.path != null ? t.path : "raw" + t.w + "x" + t.h) + " " + x + "," + y + " " + w + "x" + h );
	}

	/** frames of a fraction of a pixel may be rounded either way */
	private static boolean near( String key ) {
		String[] a = key.split( "[ ,x]+(?=[-0-9]+([ ,x]|$))" );
		for (String g : got.keySet()) {
			String[] b = g.split( "[ ,x]+(?=[-0-9]+([ ,x]|$))" );
			if (a.length != b.length || a.length < 5 || !a[0].equals( b[0] )) continue;
			boolean same = true;
			for (int i = 1; i < a.length; i++) same &= Math.abs( Integer.parseInt( a[i].trim() ) - Integer.parseInt( b[i].trim() ) ) <= 1;
			if (same) return true;
		}
		return false;
	}

	static final HashSet<String> kinds = new HashSet<>();
	static int shown;

	static void look( String name, Explore.Prepare prepare, Explore.Start start ) throws Exception {
		Explore.cases++;
		r.at = name;
		r.eachTick = null;
		prepare.run();
		r.settle( 20 );
		got.clear();
		polygons = 0;
		r.p( "vis", "on" );
		r.eachTick = Looks::collect;
		if (start.run()) {
			Map<String, String> s = r.settle( 20 );
			for (int i = 0; i < 5 && s != null && s.get( "scene" ).equals( "GameScene" ) && Rig.waiting( s ); i++) {
				if (!s.get( "windows" ).isEmpty()) {
					List<Rig.Btn> l = r.windowButtons();
					if (l.isEmpty()) break;
					r.click( l.get( 0 ) );
				} else if (s.get( "aiming" ).equals( "true" )) {
					r.c.cell( Explore.centre + 3, 0 );
				} else {
					List<Rig.Btn> l = Explore.pane();
					if (l.isEmpty()) break;
					r.click( l.get( 0 ) );
				}
				s = r.settle( 20 );
			}
			//what goes on after the turn: gases, fires, signs that fade
			r.tick( 40 );
		}
		r.p( "vis", "off" );
		r.tick( 6 );
		r.eachTick = null;
		int bad = 0;
		for (String l : r.p( "visget" ).split( "\n" )) {
			String[] f = l.split( "\t" );
			if (f.length < 2) continue;
			int n = Integer.parseInt( f[0] );
			shown++;
			if (f.length > 2) kinds.add( f[2] ); else kinds.add( f[1].split( " " )[0] );
			if (n < 4 || got.containsKey( f[1] )) continue;
			if (f[1].startsWith( "image" ) && near( f[1] )) continue;
			//it only moves a character and draws nothing (effects/Pushing.java)
			if (f[1].startsWith( "other Pushing$Effect" )) continue;
			if (f[1].matches( "other (Flare|CircleArc|.*\\$?Flare.*) in .*" ) && polygons > 0) continue;
			r.fault( "drawn in " + n + " frames and never sent: " + f[1] + (f.length > 2 ? " (" + f[2] + ")" : "") );
			bad++;
		}
		r.checkOutput();
		if (bad == 0) System.out.println( "ok " + name );
		System.out.flush();
		Explore.home();
	}

	public static void main( String[] a ) throws Exception {
		System.setProperty( "speed", "1" );
		int part = Integer.parseInt( a[2] ), parts = Integer.parseInt( a[3] );
		String filter = a.length > 4 ? a[4] : ".*";
		Explore.data = new File( a[0] );
		Explore.r = Places.r = r = new Rig( Explore.data, 1.5f );
		long start = System.nanoTime();
		try {
			Explore.restart();
			LinkedHashMap<String, Explore.Prepare> tests = new LinkedHashMap<>();
			for (String l : r.p( "classes", "items.Item" ).split( "\n" )) {
				String cls = l.substring( 0, l.indexOf( '|' ) ), path = l.substring( l.indexOf( '|' ) + 1 );
				if (cls.matches( "Placeholder|.*PlaceHolder|Backpack|Gold|EnergyCrystal|Dewdrop|LostBackpack|WndBag.*|Plant\\$Seed|Artifact|Armor|ClassArmor|Potion|ExoticPotion|Scroll|ExoticScroll|Brew|Elixir|Runestone|Ring|Wand|Trinket|Weapon|MeleeWeapon|MissileWeapon" )) continue;
				if (!path.matches( "items\\.(potions|scrolls|wands|bombs|stones|spells|artifacts|food|quest|weapon\\.(missiles|melee|SpiritBow)).*|plants.*|items\\.(Honeypot|Torch|Ankh|Waterskin|Stylus|KingsCrown|TengusMask|ArcaneResin|LiquidMetal).*" )) continue;
				tests.put( cls, () -> item( cls, path ) );
			}
			String[][] abilities = { { "WARRIOR", "HeroicLeap", "Shockwave", "Endure", "WarriorArmor" }, { "MAGE", "ElementalBlast", "WildMagic", "WarpBeacon", "MageArmor" }, { "ROGUE", "actors.hero.abilities.rogue.SmokeBomb", "DeathMark", "ShadowClone", "RogueArmor" },
					{ "HUNTRESS", "SpectralBlades", "NaturesPower", "SpiritHawk", "HuntressArmor" }, { "DUELIST", "Challenge", "ElementalStrike", "Feint", "DuelistArmor" }, { "CLERIC", "AscendedForm", "Trinity", "PowerOfMany", "ClericArmor" } };
			for (String[] h : abilities) for (int i = 1; i < 5; i++) {
				String ability = i == 4 ? "Ratmogrify" : h[i];
				tests.put( "ability " + h[0] + " " + ability, () -> look( "ability " + h[0] + " " + ability, () -> {
					Places.reset( h[0], "-", ability, h[0].equals( "DUELIST" ) ? "+Rapier" : h[0].equals( "MAGE" ) ? "+MagesStaff" : "+Sword", "+" + h[4] );
					r.p( "mob", "Rat", "" + (Explore.centre + 3) );
				}, () -> {
					for (String l : r.p( "acts", h[4] ).split( "\n" )) if (l.startsWith( "ABILITY|" )) return Explore.start( h[4], l.split( "\\|" )[1] );
					return false;
				} ) );
			}
			for (int i = 0; i < 24; i++) {
				int n = i;
				tests.put( "spell " + n, () -> look( "spell " + n, () -> {
					Places.reset( "CLERIC", n % 2 == 0 ? "PRIEST" : "PALADIN", n < 12 ? "AscendedForm" : "Trinity", "+HolyTome", "+LeatherArmor", "+Sword" );
					r.p( "field", "item:HolyTome", "charge", "20" );
					r.p( "mob", "Rat", "" + (Explore.centre + 3) );
				}, () -> {
					Explore.start( "HolyTome", "CAST" );
					r.settle( 20 );
					List<Rig.Btn> l = new ArrayList<>();
					for (Rig.Btn b : r.windowButtons()) if (b.cls.endsWith( "SpellButton" )) l.add( b );
					if (n >= l.size()) return false;
					r.click( l.get( n ) );
					return true;
				} ) );
			}
			int n = 0;
			for (Map.Entry<String, Explore.Prepare> t : tests.entrySet()) {
				if (!t.getKey().matches( filter ) || n++ % parts != part) continue;
				try {
					t.getValue().run();
				} catch (IllegalStateException e) {
					r.eachTick = null;
					r.fault( e.toString() );
					Explore.restart();
				} catch (java.io.IOException e) {
					r.fault( e + ": " + r.end() );
					Explore.r = r;
					Explore.again();
					Places.r = r = Explore.r;
				}
			}
		} catch (Failure e) {
			r.fault( e.toString() );
			r.checkOutput();
		} finally {
			r.close();
		}
		System.out.println( "kinds of things drawn: " + new java.util.TreeSet<>( kinds ) );
		System.out.println( (r.faults == 0 ? "PASS" : "FAIL " + r.faults + " faults") + ": " + Explore.cases + " uses, " + shown + " looks, " + kinds.size() + " kinds, at most " + r.behind + " ticks behind, " + (System.nanoTime() - start) / 1000000000 + " s" );
		System.exit( r.faults == 0 ? 0 : 1 );
	}

	static void item( String cls, String path ) throws Exception {
		Explore.setup( cls, path, true, false, "" );
		String acts = r.p( "acts", cls );
		boolean worn = path.matches( "items\\.(artifacts|weapon\\.melee).*" );
		if (worn) {
			Explore.setup( cls, path, true, true, "" );
			acts = r.p( "acts", cls );
		}
		for (String x : acts.split( "\n" )) {
			String[] f = x.split( "\\|" );
			if (f.length < 2 || f[0].matches( "DROP|EQUIP|UNEQUIP|INFO.*" )) continue;
			if (f[0].equals( "THROW" ) && (worn || !path.matches( "items\\.(potions|bombs|stones|weapon\\.missiles).*|plants.*|items.Honeypot" ))) continue;
			look( cls + " " + f[0], () -> Explore.setup( cls, path, true, worn, "Rat" ), () -> Explore.start( cls, f[1] ) );
		}
	}
}
