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
import com.shatteredpixel.shatteredpixeldungeon.Statistics;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Combo;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Preparation;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.spells.MindForm;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.spells.TargetedClericSpell;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.artifacts.LloydsBeacon;
import com.shatteredpixel.shatteredpixeldungeon.items.artifacts.MasterThievesArmband;
import com.shatteredpixel.shatteredpixeldungeon.items.potions.exotic.PotionOfDragonsBreath;
import com.shatteredpixel.shatteredpixeldungeon.items.spells.TargetedSpell;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.Wand;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.SpiritBow;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.MeleeWeapon;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.shatteredpixel.shatteredpixeldungeon.ui.InventoryPane;
import com.shatteredpixel.shatteredpixeldungeon.ui.Toolbar;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndMonkAbilities;

import java.util.HashMap;

/** Writes Hints: what the game knows about the player's options and shows in no other message. */
class HintsExport {

	private static final int UNKNOWN = 0, THROW = 1, ZAP = 2, MELEE = 3, PLACE = 4;

	/** the class that a listener was written in tells what it is for, whatever the language of its prompt */
	private static int aimOf( Class<?> listener ) {
		for (Class<?> c = listener; c != null; c = c.getEnclosingClass()) {
			if (c == Toolbar.class) return UNKNOWN; //only looks at things
			if (c == Item.class || c == SpiritBow.class) return THROW;
			if (c == Wand.class || c == TargetedSpell.class || c == TargetedClericSpell.class || c == MindForm.class
					|| c == PotionOfDragonsBreath.class || c == LloydsBeacon.class) return ZAP;
			if (c == MeleeWeapon.class || c == Combo.class || c == Preparation.class || c == WndMonkAbilities.class
					|| c == MasterThievesArmband.class) return MELEE;
		}
		return PLACE;
	}

	private final HashMap<Class<?>, Integer> aims = new HashMap<>();

	private final Out now = new Out( 128 ), sent = new Out( 128 );
	private int[] able = new int[16];
	private int count;
	private int seen;
	private int age;

	void clientChanged() {
		sent.clear();
		age = 0;
	}

	private int aim() {
		if (!PlayerExport.targeting()) return UNKNOWN;
		CellSelector s = QuestScenes.selector();
		CellSelector.Listener l = s == null ? null : s.listener;
		if (l == null) return UNKNOWN;
		Integer aim = aims.get( l.getClass() );
		if (aim == null) aims.put( l.getClass(), aim = aimOf( l.getClass() ) );
		return aim;
	}

	/** null for those the player is not to know about */
	private static boolean known( Mob m ) {
		CharSprite sprite = m.sprite;
		return sprite != null && sprite.visible && sprite.exists
				&& !(m instanceof Mimic && m.alignment == Char.Alignment.NEUTRAL);
	}

	void export( QuestScenes.Parts parts, Out out ) {
		Hero hero = Dungeon.hero;
		if (hero == null) return;
		//A weapon with reach makes the game look for a way in the arrays that its other thread uses as well. That one
		//waits for the player then, which is also when the game itself asks. In between the last answer holds.
		if (SightExport.waits( hero )) {
			int s = hero.pos * 31 + System.identityHashCode( hero.belongings.attackingWeapon() );
			Mob[] mobs;
			synchronized (Dungeon.level.mobs) {
				mobs = Dungeon.level.mobs.toArray( new Mob[0] );
			}
			for (Mob m : mobs) {
				if (known( m )) s = s * 31 + m.id() * 8191 + m.pos;
			}
			if (s != seen || --age < 0) {
				seen = s;
				age = 30;
				count = 0;
				for (Mob m : mobs) {
					if (!known( m ) || !hero.canAttack( m )) continue;
					if (count == able.length) able = java.util.Arrays.copyOf( able, count * 2 );
					able[count++] = m.id();
				}
			}
		}
		now.clear();
		now.begin( Msg.HINTS ).u8( aim() ).bool( ((InventoryPane)parts.inventory) != null && ((InventoryPane)parts.inventory).isSelecting() );
		now.bool( Statistics.amuletObtained ).i16( count );
		for (int i = 0; i < count; i++) now.i32( able[i] );
		now.end();
		WorldExport.sendChanged( now, sent, out );
	}
}
