/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.items.wands;

import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.MagicImmune;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.abilities.mage.WildMagic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.MagesStaff;
import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuickSlotButton;

import java.lang.reflect.Field;

/**
 * Wands in the hand of the player: the staff, and a wand from the bag while it is aimed. Whoever points one at an enemy
 * and pulls the trigger is asked first, and shoots with the second pull. For the game thread.
 */
public class QuestWands {

	private static final Field CURRENT = Fields.of( Item.class, "curItem" );
	private static final Field IN_STAFF = Fields.of( MagesStaff.class, "wand" );

	//the one that is aimed or shooting
	private static Wand drawn;

	/** the wand that waits for a cell, or null */
	private static Wand aimed( CellSelector.Listener listener ) {
		if (listener == null || listener != Wand.zapper) return null;
		Object item = Fields.get( CURRENT, null );
		return item instanceof Wand ? (Wand)item : null;
	}

	private static Wand inStaff( Item weapon ) {
		return weapon instanceof MagesStaff ? Fields.<Wand>get( IN_STAFF, weapon ) : null;
	}

	/** what to show in the weapon hand */
	public static Item held( CellSelector.Listener listener, Hero hero ) {
		Item weapon = hero.belongings.weapon();
		Wand now = aimed( listener );
		if (now != null) drawn = now;
		else if (hero.ready && !GameScene.interfaceBlockingHero()) drawn = null;
		return drawn == null || drawn == inStaff( weapon ) || !hero.belongings.contains( drawn ) ? weapon : drawn;
	}

	/** the game would only say that nothing happens */
	private static boolean useless( Wand wand, Hero hero ) {
		if (hero.buff( WildMagic.WildMagicTracker.class ) != null) return false;
		return hero.buff( MagicImmune.class ) != null || wand.curChargeKnown && wand.curCharges < wand.chargesPerCast();
	}

	/** Who would be shot at from here with this, or null: then the trigger is a click like any other. */
	private static Mob target( int cell, Item item, Wand wand, Hero hero ) {
		if (wand == null || useless( wand, hero )) return null;
		Char there = Actor.findChar( cell );
		if (!(there instanceof Mob) || there.alignment != Char.Alignment.ENEMY || there.sprite == null || !there.sprite.visible) return null;
		//as the game aims by itself; a wall or somebody else can be in the way
		return QuickSlotButton.autoAim( there, item ) == -1 ? null : (Mob)there;
	}

	//the first pull of the trigger waits for the second
	private static final long WAIT = 5_000_000_000L;
	private static Mob waiting;
	private static Wand ready;
	private static int from, at;
	private static long until;
	private static CellSelector.Listener during;

	public static void forget() {
		waiting = null;
		ready = null;
		during = null;
	}

	/** Each frame: the enemy who would be shot at with the next pull, or -1. Whatever else happens ends the waiting. */
	public static int asksAbout( CellSelector.Listener listener ) {
		if (waiting == null) return -1;
		Hero hero = Dungeon.hero;
		if (hero == null || !hero.ready || hero.pos != from || !waiting.isAlive() || waiting.pos != at || listener != during
				|| GameScene.interfaceBlockingHero() || System.nanoTime() - until > 0) {
			forget();
			return -1;
		}
		return waiting.id();
	}

	/**
	 * The trigger with a wand in the hand, pointed at a cell. The first pull on an enemy only asks, the second on the same
	 * one shoots. False when there is nothing to shoot with or at: then it is a click like any other.
	 */
	public static boolean pull( int cell, CellSelector.Listener listener, boolean usual ) {
		Hero hero = Dungeon.hero;
		if (!hero.ready || GameScene.interfaceBlockingHero()) return false;
		Item weapon = hero.belongings.weapon();
		//what is being aimed for something else is not ours
		Item item = usual ? weapon : aimed( listener );
		Wand wand = usual ? inStaff( weapon ) : (Wand)item;
		Mob there = target( cell, item, wand, hero );
		boolean again = there != null && asksAbout( listener ) == there.id() && ready == wand;
		forget();
		if (there == null) return false;
		if (!again) {
			waiting = there;
			ready = wand;
			from = hero.pos;
			at = there.pos;
			until = System.nanoTime() + WAIT;
			during = listener;
			return true;
		}
		int aim = QuickSlotButton.autoAim( there, item );
		if (usual) item.execute( hero, Wand.AC_ZAP );
		//it says so itself when it cannot be used
		if (aimed( QuestScenes.selector().listener ) != null) GameScene.handleCell( aim );
		return true;
	}
}
