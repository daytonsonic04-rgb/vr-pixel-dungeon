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

import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.blobs.Blob;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Berserk;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Combo;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Invisibility;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Momentum;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.MonkEnergy;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Preparation;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.SnipersMark;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.spells.ClericSpell;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.npcs.Blacksmith;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.npcs.Ghost;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.npcs.Imp;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.npcs.Wandmaker;
import com.shatteredpixel.shatteredpixeldungeon.items.Heap;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.KindOfWeapon;
import com.shatteredpixel.shatteredpixeldungeon.items.Recipe;
import com.shatteredpixel.shatteredpixeldungeon.items.armor.MailArmor;
import com.shatteredpixel.shatteredpixeldungeon.items.artifacts.HolyTome;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.CrystalKey;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.GoldenKey;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.IronKey;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.Key;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.WornKey;
import com.shatteredpixel.shatteredpixeldungeon.items.quest.Pickaxe;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.WandOfBlastWave;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.WandOfRegrowth;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.Longsword;
import com.shatteredpixel.shatteredpixeldungeon.journal.Notes;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.traps.Trap;
import com.shatteredpixel.shatteredpixeldungeon.plants.Plant;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.ui.ActionIndicator;

import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.util.ArrayList;

/** Situations for the tests of places, people and what heroes can do. */
class Special {

	static void quest( Class<?> q, String name, Object value ) throws Exception {
		Field f = Probe.field( q, name );
		f.set( null, value );
	}

	static String run( String[] c ) throws Exception {
		Hero hero = Dungeon.hero;
		switch (c[0]) {
			case "freeslots":
				for (int i = 1; i <= 6; i++) Dungeon.deleteGame( i, true );
				return "";
			case "sale": {
				Heap h = Dungeon.level.drop( Probe.make( c[1], 1, true, "" ), Integer.parseInt( c[2] ) );
				h.type = Heap.Type.FOR_SALE;
				h.sprite.link( h );
				h.seen = true;
				return "";
			}
			case "key": {
				Key k = c[1].equals( "iron" ) ? new IronKey( Dungeon.depth ) : c[1].equals( "golden" ) ? new GoldenKey( Dungeon.depth )
						: c[1].equals( "crystal" ) ? new CrystalKey( Dungeon.depth ) : new WornKey( Dungeon.depth );
				Notes.add( k );
				return "";
			}
			case "nokeys":
				for (Notes.KeyRecord k : new ArrayList<>( Notes.getRecords( Notes.KeyRecord.class ) )) while (Notes.remove( (Key)Probe.get( k, "key" ) )) ;
				return "";
			case "blob": {
				@SuppressWarnings("unchecked") Class<? extends Blob> b = (Class<? extends Blob>)Probe.find( c[1] );
				GameScene.add( Blob.seed( Integer.parseInt( c[2] ), Integer.parseInt( c[3] ), b ) );
				return "";
			}
			case "plant": Dungeon.level.plant( (Plant.Seed)Probe.make( c[1], 1, true, "" ), Integer.parseInt( c[2] ) ); return "";
			case "trap": {
				Trap t = (Trap)Class.forName( Probe.BASE + "levels.traps." + c[1] ).getDeclaredConstructor().newInstance();
				int cell = Integer.parseInt( c[2] );
				Level.set( cell, com.shatteredpixel.shatteredpixeldungeon.levels.Terrain.TRAP );
				Dungeon.level.setTrap( t.reveal(), cell );
				Probe.refreshMap();
				return "";
			}
			case "ghost":
				quest( Ghost.Quest.class, "spawned", true );
				quest( Ghost.Quest.class, "type", 1 );
				quest( Ghost.Quest.class, "given", !c[1].equals( "new" ) );
				quest( Ghost.Quest.class, "processed", c[1].equals( "done" ) );
				Ghost.Quest.weapon = new Longsword();
				Ghost.Quest.armor = new MailArmor();
				return "";
			case "wandmaker":
				quest( Wandmaker.Quest.class, "spawned", true );
				quest( Wandmaker.Quest.class, "type", Integer.parseInt( c[2] ) );
				quest( Wandmaker.Quest.class, "given", !c[1].equals( "new" ) );
				Wandmaker.Quest.wand1 = new WandOfRegrowth();
				Wandmaker.Quest.wand2 = new WandOfBlastWave();
				return "";
			case "smith":
				Blacksmith.Quest.reset();
				quest( Blacksmith.Quest.class, "spawned", true );
				quest( Blacksmith.Quest.class, "type", 1 );
				Blacksmith.Quest.generateRewards( false );
				if (!c[1].equals( "new" )) quest( Blacksmith.Quest.class, "given", true );
				if (c[1].equals( "done" ) || c[1].equals( "smithing" )) {
					quest( Blacksmith.Quest.class, "completed", true );
					Blacksmith.Quest.favor = 9000;
					Blacksmith.Quest.freePickaxe = true;
					Blacksmith.Quest.pickaxe = new Pickaxe();
				}
				if (c[1].equals( "smithing" )) Blacksmith.Quest.smiths = 1;
				return "";
			case "imp":
				Imp.Quest.reset();
				quest( Imp.Quest.class, "spawned", true );
				quest( Imp.Quest.class, "given", !c[1].equals( "new" ) );
				quest( Imp.Quest.class, "completed", c[1].equals( "done" ) );
				quest( Imp.Quest.class, "score", 4000 );
				quest( Imp.Quest.class, "oldQuest", c[1].equals( "old" ) );
				Imp.Quest.reward = null;
				return "";
			case "second": {
				hero.belongings.secondWep = (KindOfWeapon)Probe.make( c[1], 1, true, "" );
				hero.belongings.secondWep.activate( hero );
				Item.updateQuickslot();
				return "";
			}
			case "action": {
				Mob enemy = Dungeon.level.mobs.isEmpty() ? null : Dungeon.level.mobs.iterator().next();
				switch (c[1]) {
					case "berserk": {
						Berserk b = Buff.affect( hero, Berserk.class );
						Probe.set( b, "power", 1.1f );
						ActionIndicator.setAction( b );
						break;
					}
					case "combo":
						for (int i = 0; i < 10; i++) Buff.affect( hero, Combo.class ).hit( enemy );
						Buff.affect( hero, Combo.class ).addTime( 50 );
						break;
					case "preparation": {
						Buff.affect( hero, Invisibility.class, 50 );
						Preparation p = Buff.affect( hero, Preparation.class );
						Probe.set( p, "turnsInvis", 9 );
						ActionIndicator.setAction( p );
						break;
					}
					case "momentum": {
						Momentum m = Buff.affect( hero, Momentum.class );
						for (int i = 0; i < 10; i++) m.gainStack();
						break;
					}
					case "mark": Buff.prolong( hero, SnipersMark.class, 20 ).set( enemy.id(), 1 ); break;
					case "monk": {
						MonkEnergy e = Buff.affect( hero, MonkEnergy.class );
						e.energy = 20;
						ActionIndicator.setAction( e );
						break;
					}
					case "tome":
						((HolyTome)Probe.item( "HolyTome" )).setQuickSpell( ClericSpell.getSpellList( hero, 1 ).get( 0 ) );
						break;
				}
				return "";
			}
			case "recipes": {
				//class of the recipe | cost | class*count ... -> output
				StringBuilder b = new StringBuilder();
				for (String list : new String[]{ "oneIngredientRecipes", "twoIngredientRecipes", "threeIngredientRecipes" }) {
					for (Recipe r : (Recipe[])Probe.getStatic( Recipe.class, list )) {
						b.append( r.getClass().getName().substring( Probe.BASE.length() ) ).append( '|' );
						if (r instanceof Recipe.SimpleRecipe) {
							for (Item i : ((Recipe.SimpleRecipe)r).getIngredients()) for (int n = 0; n < i.quantity(); n++) b.append( i.getClass().getName().substring( i.getClass().getName().lastIndexOf( '.' ) + 1 ) ).append( ' ' );
							b.append( '|' ).append( ((Recipe.SimpleRecipe)r).sampleOutput( null ).getClass().getSimpleName() );
						}
						b.append( '\n' );
					}
				}
				return b.toString();
			}
			case "goodrecipes": {
				ArrayList<Item> l = new ArrayList<>();
				for (int i = 1; i < c.length; i++) {
					String[] f = c[i].split( "\\*" );
					l.add( Probe.make( f[0], f.length > 1 ? Integer.parseInt( f[1] ) : 1, true, "" ) );
				}
				StringBuilder b = new StringBuilder();
				for (Recipe r : Recipe.findRecipes( l )) b.append( r.getClass().getName().substring( Probe.BASE.length() ) ).append( '|' ).append( r.sampleOutput( l ).getClass().getSimpleName() ).append( '\n' );
				return b.toString();
			}
			case "slotted": {
				Item i = Dungeon.quickslot.getItem( Integer.parseInt( c[1] ) );
				return i == null ? "" : i.getClass().getSimpleName();
			}
			case "call": {
				//call <hero|level|item:X> <method>
				Object o = c[1].equals( "hero" ) ? hero : c[1].equals( "level" ) ? Dungeon.level : Probe.item( c[1].substring( 5 ) );
				Method m = o.getClass().getMethod( c[2] );
				return String.valueOf( m.invoke( o ) );
			}
			default:
				throw new IllegalArgumentException( "unknown command " + c[0] );
		}
	}
}
