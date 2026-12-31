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
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * What a player does by pointing at the world, and what heroes can do without an item: shops, people with quests, chests, keys and
 * doors, wells, the alchemy pot and each recipe, tags, armour abilities, spells of the cleric, quickslots, picking up.
 *
 * FAILS IF anything that Explore fails for happens; or something comes out that the game's source says otherwise: a door or
 *   chest opens without its key or does not open with it, a bought or sold thing or its gold is wrong, a recipe gives
 *   something else than the game's own table says, a quickslot does not hold, throw or aim as told.
 * usage: Places <data> <out> [filter regex]
 */
public class Places {

	static Rig r;
	static final Map<String, Explore.Prepare> tests = new LinkedHashMap<>();
	static int failures;

	static int c( int dx, int dy ) { return Explore.centre + dx + dy * Explore.width; }
	static String s( int cell ) { return Integer.toString( cell ); }

	static void reset( String cls, String sub, String ability, String... items ) throws Exception {
		String[] a = r.p( "reset", "30" ).split( " " );
		Explore.centre = Integer.parseInt( a[0] );
		Explore.width = Integer.parseInt( a[1] );
		r.p( "hero", cls, sub, ability, "3" );
		r.p( "nokeys" );
		for (String i : items) {
			boolean equip = i.startsWith( "+" );
			r.p( "give", equip ? i.substring( 1 ) : i, "3", "1", equip ? "equip" : "" );
		}
		r.tick( 3 );
	}

	static final String[] STUFF = { "LeatherArmor", "Sword", "Sword", "Mace", "WandOfFrost", "ScrollOfRage", "PotionOfHaste", "Sungrass$Seed", "MeatPie", "Dart", "Waterskin" };

	static String[] with( String... more ) {
		List<String> l = new ArrayList<>( Arrays.asList( STUFF ) );
		l.addAll( Arrays.asList( more ) );
		return l.toArray( new String[0] );
	}

	static boolean cell( int cell ) throws Exception { r.c.cell( cell, 0 ); return true; }

	static void explore( String name, Explore.Prepare p, Explore.Start s, int limit ) {
		tests.put( name, () -> Explore.explore( name, p, s, limit ) );
	}

	static void expect( boolean ok, String what ) {
		if (!ok) r.fault( what );
	}

	static Map<String, String> settled( String what ) throws Exception {
		Map<String, String> s = r.settle( 25 );
		if (s == null) throw new IllegalStateException( what + " does not come to rest: " + r.state() );
		r.check( s );
		r.checkOutput();
		return s;
	}

	static boolean tag() throws Exception {
		Rig.Btn b = null;
		for (Rig.Btn x : r.ui()) if (x.root.equals( "ActionIndicator" ) && Rig.button( x )) b = x;
		if (b == null) { r.fault( "no action tag" ); return false; }
		boolean region = false;
		for (World.Region g : r.w.regions) region |= g.kind == 6 && g.cls.equals( "ActionIndicator" );
		for (int i = 0; i < 60 && !region; i++) {
			r.tick( 5 );
			for (World.Region g : r.w.regions) region |= g.kind == 6 && g.cls.equals( "ActionIndicator" );
		}
		if (!region) r.fault( "the action tag has no region: " + r.w.regions );
		r.click( b );
		return true;
	}

	static Rig.Btn find( String cls, String item, String label ) throws Exception {
		for (Rig.Btn b : r.ui()) if (Rig.button( b ) && b.cls.startsWith( cls ) && (item == null || b.item.equals( item )) && (label == null || b.label.contains( label ))) return b;
		return null;
	}

	/** goes through the bags as a player does until it finds it */
	static Rig.Btn inBag( String item ) throws Exception {
		boolean window = !r.state().get( "windows" ).isEmpty();
		Rig.Btn b = find( window ? "WndBag$" : "InventoryPane$InventoryPaneSlot", item, null );
		for (int i = 0; b == null && i < 6; i++) {
			List<Rig.Btn> tabs = new ArrayList<>();
			for (Rig.Btn t : r.ui()) if (Rig.button( t ) && (window ? t.window && t.cls.contains( "Tab" ) : t.root.equals( "InventoryPane" ) && t.cls.contains( "BagButton" ))) tabs.add( t );
			if (i >= tabs.size()) break;
			r.click( tabs.get( i ) );
			settled( "bag " + i );
			b = find( window ? "WndBag$" : "InventoryPane$InventoryPaneSlot", item, null );
		}
		return b;
	}

	static void press( Rig.Btn b, String what ) throws Exception {
		if (b == null) throw new IllegalStateException( "nothing to press for " + what + " among " + r.ui() );
		r.click( b );
	}

	static String items() throws Exception { return "\n" + r.p( "items" ); }

	static boolean has( String cls ) throws Exception { return items().contains( "\n" + cls + "|" ); }

	static int count( String cls ) throws Exception {
		for (String l : r.p( "items" ).split( "\n" )) if (l.startsWith( cls + "|" )) return Integer.parseInt( l.split( "\\|" )[1] );
		return 0;
	}

	static void define() throws Exception {
		// *** people ***
		explore( "shopkeeper", () -> { reset( "WARRIOR", "-", "-", with() ); r.p( "mob", "Shopkeeper", s( c( 2, 0 ) ), "ASIS" ); }, () -> cell( c( 2, 0 ) ), 60 );
		explore( "shopkeeper without the pane", () -> { reset( "WARRIOR", "-", "-", with() ); r.p( "mob", "Shopkeeper", s( c( 2, 0 ) ), "ASIS" ); hidePane(); }, () -> cell( c( 2, 0 ) ), 40 );
		explore( "for sale", () -> { reset( "WARRIOR", "-", "-", with() ); r.p( "mob", "Shopkeeper", s( c( 2, 0 ) ), "ASIS" ); r.p( "sale", "PotionOfHealing", s( c( -2, 0 ) ) ); }, () -> cell( c( -2, 0 ) ), 30 );
		explore( "steal", () -> { reset( "ROGUE", "-", "-", with( "+MasterThievesArmband" ) ); r.p( "mob", "Shopkeeper", s( c( 2, 0 ) ), "ASIS" ); r.p( "sale", "PotionOfHealing", s( c( -2, 0 ) ) ); }, () -> cell( c( -2, 0 ) ), 30 );
		for (String q : new String[]{ "new", "given", "done" }) explore( "ghost " + q, () -> { reset( "WARRIOR", "-", "-" ); r.p( "ghost", q ); r.p( "mob", "Ghost", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 30 );
		for (int t = 1; t <= 3; t++) {
			String type = "" + t, item = new String[]{ "CorpseDust", "Embers", "Rotberry$Seed" }[t - 1];
			explore( "wandmaker new " + t, () -> { reset( "WARRIOR", "-", "-" ); r.p( "wandmaker", "new", type ); r.p( "mob", "Wandmaker", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 10 );
			explore( "wandmaker given " + t, () -> { reset( "WARRIOR", "-", "-" ); r.p( "wandmaker", "given", type ); r.p( "mob", "Wandmaker", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 10 );
			explore( "wandmaker done " + t, () -> { reset( "WARRIOR", "-", "-", item ); r.p( "wandmaker", "given", type ); r.p( "mob", "Wandmaker", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 20 );
		}
		for (String q : new String[]{ "new", "given", "done", "smithing" }) explore( "blacksmith " + q, () -> { reset( "WARRIOR", "-", "-", with() ); r.p( "smith", q ); r.p( "mob", "Blacksmith", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 80 );
		for (String q : new String[]{ "new", "given", "done", "old" }) explore( "imp " + q, () -> { reset( "WARRIOR", "-", "-", "DwarfToken", "DwarfToken" ); r.p( "imp", q ); r.p( "mob", "Imp", s( c( 1, 0 ) ), "ASIS" ); }, () -> cell( c( 1, 0 ) ), 20 );
		explore( "rat king with the crown", () -> { reset( "WARRIOR", "-", "-", "+PlateArmor", "KingsCrown" ); r.p( "mob", "RatKing", s( c( 1, 0 ) ), "PASSIVE" ); }, () -> cell( c( 1, 0 ) ), 20 );

		//that what comes out of it is right, not only that it ends
		tests.put( "outcome buy, steal, sell, buy back", () -> {
			for (int steal = 0; steal < 2; steal++) {
				Explore.cases++;
				reset( steal == 0 ? "WARRIOR" : "ROGUE", "-", "-", steal == 0 ? "Sword" : "+MasterThievesArmband" );
				r.p( "mob", "Shopkeeper", s( c( 2, 0 ) ), "ASIS" );
				r.p( "sale", "PotionOfHealing", s( c( -2, 0 ) ) );
				r.tick( 10 );
				boolean told = false;
				for (World.Heap h : r.w.heaps) told |= h.cell == c( -2, 0 ) && h.type == 1;
				expect( told, "Heaps does not say that it is for sale" );
				int gold = r.w.gold;
				r.c.cell( c( -2, 0 ), 0 );
				settled( "the offer" );
				List<Rig.Btn> l = r.windowButtons();
				String label = l.get( steal ).label;
				r.click( l.get( steal ) );
				settled( "taken" );
				r.tick( 10 );
				System.out.println( "    '" + label + "': gold " + gold + " to " + r.w.gold + ", potions " + count( "PotionOfHealing" ) );
				if (steal == 0) expect( count( "PotionOfHealing" ) == 1 && r.w.gold < gold, "not bought: " + r.w.gold + " of " + gold );
				//it can fail, and then the shopkeeper goes
				else expect( r.w.gold == gold && (count( "PotionOfHealing" ) == 1 || !r.p( "mobs" ).contains( "Shopkeeper" )), "neither stolen nor caught: " + r.p( "mobs" ) );
				if (steal == 1) continue;
				gold = r.w.gold;
				r.c.cell( c( 2, 0 ), 0 );
				settled( "the shopkeeper" );
				r.click( r.windowButtons().get( 0 ) );
				settled( "what to sell" );
				press( inBag( "Sword" ), "the sword" );
				settled( "the price" );
				for (Rig.Btn b : r.windowButtons()) if (b.sup.equals( "RedButton" )) { r.click( b ); break; }
				settled( "sold" );
				r.escape();
				r.tick( 10 );
				expect( !has( "Sword" ) && r.w.gold > gold, "not sold: gold " + gold + " to " + r.w.gold );
				int after = r.w.gold;
				r.c.cell( c( 2, 0 ), 0 );
				settled( "the shopkeeper again" );
				l = r.windowButtons();
				System.out.println( "    he offers " + l );
				//sell, talk, and then what he has bought
				r.click( l.get( 2 ) );
				settled( "buying back" );
				r.tick( 10 );
				expect( has( "Sword" ) && r.w.gold < after, "not bought back: gold " + after + " to " + r.w.gold );
			}
		} );
		String[][] rewards = { { "ghost", "done", "Ghost", "", "Longsword MailArmor" }, { "wandmaker", "given 1", "Wandmaker", "CorpseDust", "WandOfRegrowth WandOfBlastWave" },
				{ "wandmaker", "given 2", "Wandmaker", "Embers", "WandOfRegrowth WandOfBlastWave" }, { "wandmaker", "given 3", "Wandmaker", "Rotberry$Seed", "WandOfRegrowth WandOfBlastWave" }, { "smith", "smithing", "Blacksmith", "", "" } };
		for (String[] q : rewards) for (int i = 0; i < 2; i++) {
			int which = i;
			tests.put( "outcome " + q[0] + " " + q[1] + " " + i, () -> {
				Explore.cases++;
				reset( "WARRIOR", "-", "-", q[3].isEmpty() ? new String[0] : new String[]{ q[3] } );
				r.p( concat( q[0], q[1].split( " " ) ) );
				r.p( "mob", q[2], s( c( 1, 0 ) ), "ASIS" );
				r.tick( 5 );
				r.c.cell( c( 1, 0 ), 0 );
				settled( "talking" );
				Rig.Btn b = r.windowButtons().get( which );
				String item = b.item;
				r.click( b );
				settled( "looking at it" );
				press( r.windowButtons().get( 0 ), "yes" );
				Map<String, String> s = settled( "taken" );
				expect( !Rig.waiting( s ), "still waits " + s );
				expect( !item.isEmpty() && has( item ) && (q[4].isEmpty() || q[4].contains( item )), "chose '" + item + "' and has " + r.p( "items" ).replace( "\n", " " ) );
				//he takes one, and the test gives three of what can be stacked
				if (!q[3].isEmpty()) expect( count( q[3].substring( q[3].lastIndexOf( '$' ) + 1 ) ) == (q[3].contains( "Seed" ) ? 2 : 0), "still has what was brought" );
			} );
		}

		// *** what a hero can do ***
		String[][] tags = { { "WARRIOR", "BERSERKER", "berserk", "+Sword" }, { "WARRIOR", "GLADIATOR", "combo", "+Sword" }, { "ROGUE", "ASSASSIN", "preparation", "+Dagger" },
				{ "ROGUE", "FREERUNNER", "momentum", "+Dagger" }, { "HUNTRESS", "SNIPER", "mark", "SpiritBow" }, { "DUELIST", "MONK", "monk", "+Rapier" }, { "CLERIC", "PRIEST", "tome", "+HolyTome" } };
		for (String[] t : tags) for (int d : new int[]{ 1, 3 }) explore( "tag " + t[2] + " at " + d, () -> {
			reset( t[0], t[1], "-", t[3], "Dart" );
			r.p( "mob", "Rat", s( c( d, 0 ) ) );
			r.p( "action", t[2] );
			r.tick( 6 );
		}, Places::tag, 60 );
		explore( "tag second weapon", () -> { reset( "DUELIST", "CHAMPION", "-", "+Rapier" ); r.p( "second", "Greataxe" ); r.tick( 6 ); }, Places::tag, 5 );
		String[][] abilities = { { "WARRIOR", "HeroicLeap", "Shockwave", "Endure" }, { "MAGE", "ElementalBlast", "WildMagic", "WarpBeacon" }, { "ROGUE", "actors.hero.abilities.rogue.SmokeBomb", "DeathMark", "ShadowClone" },
				{ "HUNTRESS", "SpectralBlades", "NaturesPower", "SpiritHawk" }, { "DUELIST", "Challenge", "ElementalStrike", "Feint" }, { "CLERIC", "AscendedForm", "Trinity", "PowerOfMany" } };
		String[] armors = { "WarriorArmor", "MageArmor", "RogueArmor", "HuntressArmor", "DuelistArmor", "ClericArmor" }, weapons = { "+Sword", "+MagesStaff", "+Dagger", "SpiritBow", "+Rapier", "+HolyTome" };
		for (int i = 0; i < 6; i++) for (int k = 1; k < 5; k++) {
			String cls = abilities[i][0], ability = k == 4 ? "Ratmogrify" : abilities[i][k], armor = armors[i], weapon = weapons[i];
			for (int d : new int[]{ 1, 3 }) if (k < 4 || d == 1) explore( "ability " + cls + " " + ability + " at " + d, () -> {
				reset( cls, "-", ability, weapon, "+" + armor );
				r.p( "mob", "Rat", s( c( d, 0 ) ) );
				r.tick( 3 );
			}, () -> {
				for (String l : r.p( "acts", armor ).split( "\n" )) if (l.startsWith( "ABILITY|" )) return Explore.start( armor, l.split( "\\|" )[1] );
				r.fault( "no ability in " + r.p( "acts", armor ) );
				return false;
			}, 60 );
		}
		for (String ally : new String[]{ "ShadowClone:ROGUE:RogueArmor", "SpiritHawk:HUNTRESS:HuntressArmor", "PowerOfMany:CLERIC:ClericArmor" }) {
			String[] a = ally.split( ":" );
			tests.put( "direct " + a[0], () -> {
				Explore.cases++;
				reset( a[1], "-", a[0], "+" + a[2] );
				r.at = "direct " + a[0];
				for (int n = 0; n < 2; n++) {
					//the second use tells the ally of the first where to go
					r.p( "field", "item:" + a[2], "charge", "100" );
					String label = "";
					for (String l : r.p( "acts", a[2] ).split( "\n" )) if (l.startsWith( "ABILITY|" )) label = l.split( "\\|" )[1];
					Explore.start( a[2], label );
					Map<String, String> s = settled( "use " + n );
					if (s.get( "aiming" ).equals( "true" )) {
						System.out.println( "    aims with " + s.get( "listener" ) + ": " + s.get( "prompt" ) );
						r.c.cell( c( -2, n ), 0 );
						settled( "aimed" );
					}
				}
				expect( r.p( "mobs" ).contains( "ALLY" ), "there is no ally: " + r.p( "mobs" ) );
			} );
		}
		for (String[] h : new String[][]{ { "PRIEST", "AscendedForm" }, { "PALADIN", "Trinity" }, { "PRIEST", "PowerOfMany" } }) {
			for (int n = 0; n < 24; n++) {
				int spell = n;
				tests.put( "spell " + h[0] + " " + h[1] + " " + n, () -> spell( h[0], h[1], spell ) );
			}
		}

		// *** things in the world ***
		String[][] heaps = { { "CHEST", "" }, { "LOCKED_CHEST", "golden" }, { "CRYSTAL_CHEST", "crystal" }, { "TOMB", "" }, { "SKELETON", "" }, { "REMAINS", "" } };
		for (String[] h : heaps) for (int key = h[1].isEmpty() ? 1 : 0; key < 2; key++) {
			boolean with = key == 1;
			tests.put( "open " + h[0] + (with ? "" : " without its key"), () -> {
				Explore.cases++;
				reset( "WARRIOR", "-", "-" );
				r.p( "drop", "Sword", s( c( -3, 0 ) ), h[0] );
				if (with && !h[1].isEmpty()) r.p( "key", h[1] );
				r.tick( 10 );
				boolean told = false;
				for (World.Heap x : r.w.heaps) told |= x.cell == c( -3, 0 );
				expect( told, "the heap is not in Heaps" );
				r.c.cell( c( -3, 0 ), 0 );
				Map<String, String> s = settled( "opening" );
				if (Rig.waiting( s )) { System.out.println( "    asks " + s.get( "windows" ) ); press( r.windowButtons().get( 0 ), "the first answer" ); settled( "answered" ); }
				boolean open = !r.p( "heaps" ).contains( h[0] );
				expect( open == with, "opened " + open + " with the key " + with + ": " + r.p( "heaps" ) );
				r.tick( 10 );
				for (World.Heap x : r.w.heaps) if (x.cell == c( -3, 0 )) expect( (x.type == 0) == open, "Heaps says type " + x.type + " after opening " + open );
				if (open && !r.p( "mobs" ).contains( "ENEMY" )) {
					r.c.cell( c( -3, 0 ), 0 );
					settled( "taking" );
					expect( has( "Sword" ), "the sword was not picked up, heaps " + r.p( "heaps" ) );
				}
			} );
		}
		String[][] doors = { { "10", "iron" }, { "31", "crystal" }, { "21", "worn" } };
		for (String[] d : doors) for (int key = 0; key < 2; key++) {
			boolean with = key == 1;
			tests.put( "unlock " + d[1] + (with ? "" : " without its key"), () -> {
				Explore.cases++;
				reset( "WARRIOR", "-", "-" );
				int door = c( 0, -Probe.R );
				r.p( "set", s( door ), d[0] );
				if (with) r.p( "key", d[1] );
				r.tick( 5 );
				r.c.cell( door, 0 );
				Map<String, String> s = settled( "unlocking" );
				boolean open = !(" " + r.p( "findterrain", d[0] )).contains( " " + door + " " );
				expect( open == with, "opened " + open + " with the key " + with );
				expect( (r.w.terrain[door] & 255) != Integer.parseInt( d[0] ) == open, "Cells says " + r.w.terrain[door] );
				expect( !Rig.waiting( s ), "waits: " + s );
			} );
		}
		for (String w : new String[]{ "WaterOfHealth", "WaterOfAwareness" }) {
			tests.put( "well " + w, () -> {
				Explore.cases++;
				reset( "WARRIOR", "-", "-" );
				r.p( "set", s( c( 2, 0 ) ), "24" );
				r.p( "blob", w, s( c( 2, 0 ) ), "1" );
				r.c.cell( c( 2, 0 ), 0 );
				settled( "drinking" );
				expect( (" " + r.p( "findterrain", "3" )).contains( " " + c( 2, 0 ) + " " ), "the well is not used up" );
				r.tick( 5 );
				expect( r.w.terrain[c( 2, 0 )] == 3, "Cells says " + r.w.terrain[c( 2, 0 )] );
			} );
			tests.put( "throw into " + w, () -> {
				Explore.cases++;
				reset( "WARRIOR", "-", "-" );
				r.p( "give", "Sword", "1", "0" );
				r.p( "set", s( c( 2, 0 ) ), "24" );
				r.p( "blob", w, s( c( 2, 0 ) ), "1" );
				Explore.start( "Sword", "THROW" );
				settled( "aiming" );
				r.c.cell( c( 2, 0 ), 0 );
				settled( "thrown" );
				//awareness identifies it, health takes a curse from it (ScrollOfRemoveCurse.uncursable), and both are used up
				expect( r.p( "findterrain", "24" ).trim().isEmpty(), "wells left: " + r.p( "findterrain", "24" ) );
			} );
		}
		tests.put( "take, drop and take again", () -> {
			Explore.cases++;
			reset( "WARRIOR", "-", "-", "Sword" );
			Explore.start( "Sword", "DROP" );
			settled( "dropping" );
			expect( !has( "Sword" ), "still there" );
			r.c.pickUp();
			settled( "taking with PickUp" );
			expect( has( "Sword" ), "PickUp did not take it" );
			Explore.start( "Sword", "DROP" );
			settled( "dropping" );
			r.c.cell( Explore.centre, 0 );
			settled( "taking by pointing at one's own cell" );
			expect( has( "Sword" ), "a click on the own cell did not take it" );
			Explore.start( "Sword", "THROW" );
			settled( "aiming" );
			r.c.cell( c( 3, 0 ), 0 );
			settled( "thrown" );
			r.c.cell( c( 3, 0 ), 0 );
			settled( "fetching" );
			expect( has( "Sword" ), "it was not fetched" );
		} );

		// *** quickslots and the pane ***
		tests.put( "quickslot", () -> {
			Explore.cases++;
			reset( "WARRIOR", "-", "-", "ThrowingKnife", "WandOfFrost" );
			r.p( "mob", "Rat", s( c( 3, 0 ) ) );
			r.c.quickSlot( 0, 1 );
			Map<String, String> s = settled( "long press" );
			expect( s.get( "selecting" ).equals( "true" ), "a long press on a slot does not ask for an item: " + s );
			press( inBag( "ThrowingKnife" ), "the knives" );
			settled( "chosen" );
			expect( r.p( "slotted", "0" ).equals( "ThrowingKnife" ), "the slot holds '" + r.p( "slotted", "0" ) + "'" );
			r.tick( 20 );
			expect( r.w.slots[0].has, "StatePlayer has nothing in slot 0" );
			int knives = count( "ThrowingKnife" );
			r.c.quickSlot( 0, 0 );
			s = settled( "use" );
			expect( s.get( "aiming" ).equals( "true" ) && r.w.aim == 1, "aim " + r.w.aim + " " + s );
			r.c.cell( c( 3, 0 ), 0 );
			settled( "thrown" );
			expect( count( "ThrowingKnife" ) == knives - 1, "no knife was thrown" );
			r.c.quickSlot( 0, 0 );
			settled( "use again" );
			r.c.quickSlot( 0, 0 );
			settled( "aimed by itself" );
			expect( count( "ThrowingKnife" ) == knives - 2, "the second use did not throw at the last target" );
			//the pane in place of the slot: hold an item
			Rig.Btn b = inBag( "ThrowingKnife" );
			r.c.pointer( 3, b.cx(), b.cy() );
			r.c.pointer( 0, b.cx(), b.cy() );
			r.tick( 100 );
			r.c.pointer( 1, b.cx(), b.cy() );
			settled( "held" );
			expect( !Rig.waiting( r.state() ), "holding an item opened " + r.state() );
			for (int n = 1; n < 6; n++) {
				r.c.quickSlot( n, 1 );
				s = settled( "long press " + n );
				expect( s.get( "selecting" ).equals( "true" ), "slot " + n + " cannot be set: " + s );
				r.c.tap( "back" );
				settled( "back" );
			}
		} );
		tests.put( "every press counts", () -> {
			//at normal speed, held as long as people do, and next to nothing
			Explore.cases++;
			reset( "WARRIOR", "-", "-", "ScrollOfRage", "Sword" );
			r.speed( 1 );
			int lost = 0, held = 0;
			for (int i = 0; i < 300; i++) {
				Rig.Btn b = inBag( "Sword" );
				r.c.pointer( 3, b.cx(), b.cy() );
				r.tick( 1 );
				long down = System.nanoTime();
				r.c.pointer( 0, b.cx(), b.cy() );
				if (i % 3 > 0) r.tick( i % 3 == 1 ? 1 : 6 );
				r.c.pointer( 1, b.cx(), b.cy() );
				double t = (System.nanoTime() - down) / 1e9;
				r.tick( 4 );
				String w = settled( "press " + i ).get( "windows" );
				//at 0.5 s it is a long press, which does something else
				if (t > 0.35) held++;
				else if (!w.equals( "WndUseItem" )) { lost++; System.out.println( "    press " + i + ", held " + t + " s, opened '" + w + "'" ); }
				Explore.home();
			}
			System.out.println( "    300 presses, " + held + " not judged as the machine made them long, " + lost + " lost" );
			expect( lost == 0, lost + " presses did nothing" );
			r.speed( Explore.SPEED );
		} );
		tests.put( "every back counts", () -> {
			Explore.cases++;
			reset( "DUELIST", "CHAMPION", "-", "+HandAxe" );
			r.p( "mob", "Rat", s( c( 1, 0 ) ) );
			r.speed( 1 );
			String label = "";
			for (String l : r.p( "acts", "HandAxe" ).split( "\n" )) if (l.startsWith( "ABILITY|" )) label = l.split( "\\|" )[1];
			int lost = 0;
			for (int i = 0; i < 150; i++) {
				Explore.start( "HandAxe", label );
				Map<String, String> s = settled( "aiming " + i );
				if (!s.get( "aiming" ).equals( "true" )) throw new IllegalStateException( "does not aim: " + s );
				r.c.tap( "back" );
				r.tick( 6 );
				if (Rig.waiting( settled( "back " + i ) )) { lost++; System.out.println( "    back " + i + " did nothing" ); }
				Explore.home();
			}
			System.out.println( "    150 times back while aiming, " + lost + " lost" );
			expect( lost == 0, lost + " did nothing" );
			r.speed( Explore.SPEED );
		} );
		tests.put( "every press counts at the pot", () -> {
			Explore.cases++;
			reset( "WARRIOR", "-", "-", "ScrollOfRage", "Sword" );
			r.speed( 1 );
			enterAlchemy();
			int lost = 0, held = 0;
			double sum = 0, most = 0;
			for (int i = 0; i < 150; i++) {
				Rig.Btn b = null;
				for (Rig.Btn x : r.ui()) if (x.root.equals( "AlchemyScene$InputButton" ) && Rig.button( x )) { b = x; break; }
				r.c.pointer( 3, b.cx(), b.cy() );
				r.tick( 1 );
				int before = r.w.ticks;
				long down = System.nanoTime();
				r.c.pointer( 0, b.cx(), b.cy() );
				if (i % 3 > 0) r.c.ticks( i % 3 == 1 ? 1 : 6 );
				r.c.pointer( 1, b.cx(), b.cy() );
				double t = (System.nanoTime() - down) / 1e9;
				//how long it takes until the game shows it
				String w = "";
				while (w.isEmpty() && System.nanoTime() - down < 3e9) { r.c.ticks( 1 ); w = r.state().get( "windows" ); }
				double shown = (System.nanoTime() - down) / 1e9;
				if (t > 0.35) held++;
				else if (!w.contains( "WndBag" )) { lost++; System.out.println( "    press " + i + ", held " + t + " s and " + (r.w.ticks - before) + " ticks, opened '" + w + "'" ); }
				else { sum += shown; most = Math.max( most, shown ); }
				for (int n = 0; n < 5 && !r.state().get( "windows" ).isEmpty(); n++) { r.c.tap( "back" ); r.settle( 10 ); }
			}
			System.out.printf( "    150 presses, %d not judged as the machine made them long, %d lost, the bag came after %.3f s on average, %.3f s at most, %d ticks behind%n", held, lost, sum / Math.max( 1, 150 - held - lost ), most, r.behind );
			expect( lost == 0, lost + " presses did nothing" );
			leaveAlchemy();
			r.speed( Explore.SPEED );
		} );
		tests.put( "quickslot without the pane", () -> {
			Explore.cases++;
			reset( "WARRIOR", "-", "-", "ThrowingKnife" );
			hidePane();
			r.c.quickSlot( 0, 1 );
			Map<String, String> s = settled( "long press" );
			expect( s.get( "windows" ).startsWith( "WndBag" ), "not the bag: " + s );
			press( inBag( "ThrowingKnife" ), "the knives" );
			settled( "chosen" );
			expect( r.p( "slotted", "0" ).equals( "ThrowingKnife" ), "the slot holds '" + r.p( "slotted", "0" ) + "'" );
		} );
		tests.put( "item menu", () -> {
			Explore.cases++;
			for (int way = 0; way < 2; way++) {
				reset( "WARRIOR", "-", "-", "ThrowingKnife", "PotionOfHaste" );
				Rig.Btn b = inBag( "ThrowingKnife" );
				r.click( b.cx(), b.cy(), 1 );
				r.tick( 20 );
				//it is a part of the pane, whose region grows with it. The VR client never sends button 1 there
				List<Rig.Btn> in = new ArrayList<>();
				for (Rig.Btn x : r.ui()) if (x.root.equals( "InventoryPane" ) && x.sup.equals( "RedButton" ) && Rig.button( x )) in.add( x );
				expect( !in.isEmpty(), "a right click on an item opens nothing: " + r.ui() );
				if (in.isEmpty()) return;
				r.check( r.state() );
				if (way == 0) {
					for (Rig.Btn x : in) if (x.label.equalsIgnoreCase( "THROW" )) { r.click( x ); break; }
					Map<String, String> s = settled( "menu" );
					expect( s.get( "aiming" ).equals( "true" ), "THROW in the menu does not aim: " + s );
					r.c.cell( c( 3, 0 ), 0 );
				} else {
					r.c.tap( "back" );
				}
				r.tick( 20 );
				for (World.Region g : r.w.regions) if (g.cls.equals( "RightClickMenu" )) System.out.println( "    back leaves the item menu open, and opens " + r.state().get( "windows" ) );
				Explore.home();
			}
		} );
		tests.put( "quick bag", () -> {
			Explore.cases++;
			reset( "WARRIOR", "-", "-", STUFF );
			r.c.action( "inventory", true );
			r.tick( 60 );
			r.c.action( "inventory", false );
			Map<String, String> s = settled( "holding the inventory key" );
			expect( s.get( "windows" ).startsWith( "WndQuickBag" ), "opened " + s );
		} );

		// *** alchemy ***
		LinkedHashMap<String, String> by = new LinkedHashMap<>();
		by.put( "ScrollToStone", "ScrollOfRage" );
		by.put( "PotionToExotic", "PotionOfHaste" );
		by.put( "ScrollToExotic", "ScrollOfRage" );
		by.put( "ArcaneResin$Recipe", "WandOfFrost" );
		by.put( "LiquidMetal$Recipe", "ThrowingKnife" );
		by.put( "TrinketCatalyst$Recipe", "TrinketCatalyst" );
		by.put( "UpgradeTrinket", "RatSkull" );
		by.put( "oneMeat", "MysteryMeat" );
		by.put( "twoMeat", "MysteryMeat MysteryMeat" );
		by.put( "threeMeat", "MysteryMeat MysteryMeat MysteryMeat" );
		by.put( "CookFruit", "Blandfruit Sungrass$Seed" );
		by.put( "UnstableBrew$Recipe", "PotionOfHaste Sungrass$Seed" );
		by.put( "UnstableSpell$Recipe", "ScrollOfRage StoneOfFear" );
		by.put( "Alchemize$Recipe", "Sungrass$Seed StoneOfFear" );
		by.put( "SeedToPotion", "Sungrass$Seed Sungrass$Seed Firebloom$Seed" );
		by.put( "MeatPie$Recipe", "Pasty Food MysteryMeat" );
		for (String l : r.p( "recipes" ).split( "\n" )) {
			String[] f = l.split( "\\|", -1 );
			String in = f[1].trim();
			//these go in as a whole stack
			boolean stack = in.startsWith( "LiquidMetal LiquidMetal" );
			if (stack) in = "LiquidMetal*" + in.split( " " ).length;
			if (in.isEmpty()) for (Map.Entry<String, String> e : by.entrySet()) if (f[0].endsWith( e.getKey() )) in = e.getValue();
			if (f[0].endsWith( "EnhanceBomb" )) {
				for (String x : "PotionOfFrost ScrollOfMirrorImage PotionOfLiquidFlame ScrollOfRage PotionOfInvisibility ScrollOfRecharging PotionOfHealing ScrollOfRemoveCurse GooBlob MetalShard".split( " " )) {
					String both = "Bomb " + x;
					tests.put( "brew " + f[0] + " " + x, () -> brew( f[0], both ) );
				}
				continue;
			}
			String ingredients = in;
			tests.put( "brew " + f[0], () -> brew( f[0], ingredients ) );
		}
		tests.put( "alchemy: repeat, take back, energize", Places::alchemy );
	}

	static void hidePane() throws Exception {
		if (r.state().get( "pane" ).equals( "true" )) r.c.tap( "inventory" );
		r.settle( 10 );
	}

	static void showPane() throws Exception {
		Map<String, String> s = r.state();
		if ("false".equals( s.get( "pane" ) )) { r.c.tap( "inventory" ); r.settle( 10 ); }
	}

	static void spell( String sub, String ability, int n ) throws Exception {
		String name = "spell " + sub + " " + ability + " " + n;
		String[] which = new String[1];
		int[] many = new int[1];
		Explore.Prepare prepare = () -> {
			reset( "CLERIC", sub, ability, "+HolyTome", "LeatherArmor", "Sword" );
			r.p( "field", "item:HolyTome", "charge", "20" );
			r.p( "give", "ScrollOfRage", "2", "0" );
			r.p( "mob", "Rat", s( c( 3, 0 ) ) );
			r.tick( 3 );
		};
		r.at = name;
		prepare.run();
		Explore.start( "HolyTome", "CAST" );
		settled( "the spells" );
		for (Rig.Btn b : r.windowButtons()) if (b.cls.endsWith( "SpellButton" )) many[0]++;
		Explore.home();
		if (n >= many[0]) return;
		Explore.explore( name, prepare, () -> {
			Explore.start( "HolyTome", "CAST" );
			if (r.settle( 20 ) == null) return true;
			List<Rig.Btn> l = new ArrayList<>();
			for (Rig.Btn b : r.windowButtons()) if (b.cls.endsWith( "SpellButton" )) l.add( b );
			r.click( l.get( n ) );
			return true;
		}, 30 );
	}

	/** through the pot, as in the game: put each ingredient in, combine, leave */
	static void enterAlchemy() throws Exception {
		r.p( "set", s( c( 2, 0 ) ), "28" );
		r.tick( 3 );
		r.c.cell( c( 2, 0 ), 0 );
		Map<String, String> s = settled( "walking to the pot" );
		if (!s.get( "scene" ).equals( "AlchemyScene" )) throw new IllegalStateException( "the pot leads to " + s );
		expect( r.w.scene.equals( "AlchemyScene" ) && !r.w.inGame && r.w.region( 0 ) != null, "the client sees " + r.w.scene + " " + r.w.regions );
	}

	static void put( String item ) throws Exception {
		//an empty one, as a full one gives back what is in it
		Rig.Btn free = null;
		for (Rig.Btn b : r.ui()) if (b.root.equals( "AlchemyScene$InputButton" ) && Rig.button( b ) && (b.item.isEmpty() || b.item.contains( "Placeholder" ) || b.item.startsWith( "AlchemyScene" ) || b.item.equals( "WndBag$Placeholder" ))) { free = b; break; }
		press( free, "an empty place for " + item );
		Map<String, String> s = settled( "the bag" );
		expect( s.get( "windows" ).contains( "WndBag" ), "no bag but " + s );
		Rig.Btn b = find( "WndBag$", item, null );
		if (b == null) {
			//in another bag
			for (Rig.Btn t : r.windowButtons()) {
				if (!t.cls.contains( "Tab" )) continue;
				r.click( t );
				settled( "another bag" );
				b = find( "WndBag$", item, null );
				if (b != null) break;
			}
		}
		press( b, item + " in the bag" );
		settled( item + " put in" );
	}

	static void brew( String recipe, String ingredients ) throws Exception {
		Explore.cases++;
		String[] in = ingredients.split( " " );
		if (ingredients.isEmpty()) throw new IllegalStateException( "no ingredients known for " + recipe );
		List<String> good = new ArrayList<>( Arrays.asList( r.p( concat( "goodrecipes", in ) ).split( "\n" ) ) );
		int which = -1;
		for (int i = 0; i < good.size(); i++) if (good.get( i ).startsWith( recipe + "|" )) which = i;
		if (which == -1) throw new IllegalStateException( ingredients + " is not for " + recipe + " but " + good );
		String output = good.get( which ).split( "\\|", -1 )[1];
		reset( "WARRIOR", "-", "-" );
		for (String x : new java.util.LinkedHashSet<>( Arrays.asList( in ) )) r.p( "give", x.replaceAll( "\\*.*", "" ), x.contains( "*" ) ? x.substring( x.indexOf( '*' ) + 1 ) : "3", "1" );
		for (int i = 0; i < in.length; i++) in[i] = in[i].replaceAll( "\\*.*", "" );
		int max = 1;
		for (String x : in) if (count( x.substring( x.lastIndexOf( '$' ) + 1 ) ) == 1) max = Math.max( max, java.util.Collections.frequency( Arrays.asList( in ), x ) );
		for (int i = 1; i < max; i++) for (String x : new java.util.LinkedHashSet<>( Arrays.asList( in ) )) r.p( "give", x, "3", "1" );
		enterAlchemy();
		for (String x : in) put( x );
		List<Rig.Btn> combine = new ArrayList<>();
		for (Rig.Btn b : r.ui()) if (b.root.equals( "AlchemyScene$CombineButton" ) && Rig.button( b )) combine.add( b );
		expect( combine.size() == good.size(), good.size() + " recipes and " + combine.size() + " buttons: " + combine );
		String before = r.p( "items" );
		press( which < combine.size() ? combine.get( which ) : null, "combining" );
		Map<String, String> s = settled( "combined" );
		String after = r.p( "items" );
		System.out.println( "    " + ingredients + " -> " + output + (Rig.waiting( s ) || !s.get( "windows" ).isEmpty() ? ", then " + s.get( "windows" ) : "") );
		if (!s.get( "windows" ).isEmpty()) {
			//a trinket is chosen: look at one, take it
			List<Rig.Btn> l = r.windowButtons();
			System.out.println( "    " + l );
			press( l.get( 0 ), "the first" );
			s = settled( "looking" );
			l = r.windowButtons();
			System.out.println( "    " + s.get( "windows" ) + " " + l );
			if (!l.isEmpty()) press( l.get( 0 ), "taking it" );
			s = settled( "taken" );
			after = r.p( "items" );
		} else {
			boolean changed = !after.equals( before );
			expect( changed && (after + "\n").matches( "(?s).*(^|\n)" + output + "\\|.*" ) || output.matches( "WndBag.*|Placeholder|.*\\$.*|Item|" ), "no " + output + " in " + after.replace( "\n", " " ) );
			if (output.isEmpty()) System.out.println( "    got " + after.replace( "\n", " " ) );
		}
		leaveAlchemy();
	}

	static String[] concat( String a, String[] b ) {
		List<String> l = new ArrayList<>( Arrays.asList( a ) );
		l.addAll( Arrays.asList( b ) );
		return l.toArray( new String[0] );
	}

	static void leaveAlchemy() throws Exception {
		Map<String, String> s = r.state();
		for (int i = 0; i < 6 && s.get( "scene" ).equals( "AlchemyScene" ); i++) {
			r.c.tap( "back" );
			s = settled( "leaving" );
		}
		expect( s.get( "scene" ).equals( "GameScene" ), "back does not lead out of the alchemy: " + s );
	}

	static void alchemy() throws Exception {
		Explore.cases++;
		reset( "WARRIOR", "-", "-", "MysteryMeat", "PotionOfHaste", "ScrollOfRage" );
		enterAlchemy();
		put( "MysteryMeat" );
		press( find( "AlchemyScene$CombineButton", null, null ), "combining" );
		settled( "combined" );
		int stewed = count( "StewedMeat" );
		//the repeat button puts the same in again
		List<Rig.Btn> icons = new ArrayList<>();
		for (Rig.Btn b : r.ui()) if (b.sup.equals( "IconButton" ) && b.root.startsWith( "AlchemyScene$" ) && Rig.button( b )) icons.add( b );
		System.out.println( "    buttons after brewing: " + icons );
		boolean again = false;
		for (Rig.Btn b : icons) {
			r.click( b );
			settled( "pressed " + b );
			Map<String, String> s = r.state();
			if (!s.get( "windows" ).isEmpty()) { System.out.println( "    " + b.root + " opens " + s.get( "windows" ) ); energize( s ); continue; }
			Rig.Btn go = find( "AlchemyScene$CombineButton", null, null );
			if (go != null) { r.click( go ); settled( "again" ); again = true; }
		}
		expect( again && count( "StewedMeat" ) == stewed + 1, "the same was not brewed again: " + stewed + " and " + count( "StewedMeat" ) );
		//put something in and leave: it has to come back
		int potions = count( "PotionOfHaste" );
		put( "PotionOfHaste" );
		expect( count( "PotionOfHaste" ) == potions - 1, "the potion is still in the bag" );
		leaveAlchemy();
		expect( count( "PotionOfHaste" ) == potions, "what was put in was lost: " + potions + " and " + count( "PotionOfHaste" ) );
	}

	private static void energize( Map<String, String> s ) throws Exception {
		Rig.Btn b = find( "WndBag$", "ScrollOfRage", null );
		if (b == null) for (Rig.Btn t : r.windowButtons()) {
			if (!t.cls.contains( "Tab" )) continue;
			r.click( t );
			settled( "another bag" );
			b = find( "WndBag$", "ScrollOfRage", null );
			if (b != null) break;
		}
		int before = count( "ScrollOfRage" );
		press( b, "a scroll to energize" );
		settled( "energizing" );
		press( find( "WndEnergizeItem", null, null ), "one" );
		settled( "energized" );
		expect( count( "ScrollOfRage" ) < before, "no scroll was turned into energy" );
		for (int i = 0; i < 4 && !r.state().get( "windows" ).isEmpty(); i++) { r.c.tap( "back" ); settled( "back" ); }
	}

	public static void main( String[] a ) throws Exception {
		String filter = a.length > 2 ? a[2] : ".*";
		Explore.data = new File( a[0] );
		Explore.r = r = new Rig( Explore.data, 1.5f );
		long start = System.nanoTime();
		int n = 0;
		try {
			Explore.restart();
			define();
			for (Map.Entry<String, Explore.Prepare> t : tests.entrySet()) {
				if (!t.getKey().matches( filter )) continue;
				n++;
				r.at = t.getKey();
				int before = r.faults;
				try {
					showPane();
					t.getValue().run();
				} catch (IllegalStateException | IndexOutOfBoundsException | NullPointerException e) {
					r.fault( e.toString() + " " + Arrays.toString( Arrays.copyOf( e.getStackTrace(), 4 ) ) );
				}
				r.checkOutput();
				if (r.faults == before) System.out.println( "ok " + t.getKey() );
				Explore.home();
			}
		} catch (Failure e) {
			r.fault( e.toString() );
			r.checkOutput();
		} catch (java.io.IOException e) {
			r.fault( e + ": " + r.end() );
		} finally {
			r.close();
		}
		System.out.println( (r.faults == 0 ? "PASS" : "FAIL " + r.faults + " faults") + ": " + n + " tests, " + Explore.paths + " ways, at most " + r.behind + " ticks behind, " + (System.nanoTime() - start) / 1000000000 + " s" );
		System.exit( r.faults == 0 ? 0 : 1 );
	}
}
