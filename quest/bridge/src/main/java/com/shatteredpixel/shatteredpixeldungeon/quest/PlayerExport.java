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
import com.shatteredpixel.shatteredpixeldungeon.QuickSlot;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Hunger;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.QuestBuffs;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Belongings;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.QuestWands;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSpriteSheet;
import com.shatteredpixel.shatteredpixeldungeon.ui.BuffIndicator;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.watabou.gltextures.SmartTexture;
import com.watabou.gltextures.TextureCache;
import com.watabou.noosa.BitmapText;
import com.watabou.noosa.Image;
import com.watabou.utils.RectF;

/** Writes StatePlayer and Targeting. */
class PlayerExport {

	private final Textures textures;

	private final Out now = new Out( 1024 ), sent = new Out( 1024 );
	private int signature;
	private int age;
	private Image tint;

	private boolean targeting;
	private String prompt = "";
	private boolean targetingSent;

	PlayerExport( Textures textures ) {
		this.textures = textures;
	}

	void clientChanged() {
		sent.clear();
		age = Integer.MAX_VALUE - 1;
		targetingSent = false;
	}

	void export( Out out ) {
		Hero hero = Dungeon.hero;
		if (hero == null) return;
		//what changes in a fight or on the way is sent at once, all else is looked at a few times a second
		int s = hero.HP;
		s = s * 31 + hero.HT;
		s = s * 31 + hero.shielding();
		s = s * 31 + hero.pos;
		s = s * 31 + hero.exp;
		s = s * 31 + (hero.ready ? 1 : 0);
		s = s * 31 + (hero.resting ? 1 : 0);
		s = s * 31 + Dungeon.gold;
		//read once: the thread of the actors can take it away at any moment
		Char target = hero.attackTarget();
		s = s * 31 + (target == null ? -1 : target.pos);
		if (++age >= 12 || s != signature) {
			age = 0;
			signature = s;
			player( hero );
			WorldExport.sendChanged( now, sent, out );
		}
		targeting( out );
	}

	private void player( Hero hero ) {
		Belongings b = hero.belongings;
		now.clear();
		now.begin( Msg.STATE_PLAYER );
		now.i32( Math.max( 0, hero.HP ) ).i32( hero.HT ).i32( hero.shielding() ).i32( hero.lvl ).i32( hero.exp ).i32( hero.maxExp() );
		now.i32( hero.STR() ).i32( Dungeon.gold ).i32( Dungeon.energy ).i32( Dungeon.depth ).i32( hero.pos );
		now.bool( hero.ready ).bool( hero.resting ).u8( hero.heroClass.ordinal() );
		now.f32( QuestBuffs.hunger( hero.buff( Hunger.class ) ) ).i32( hero.viewDistance );
		item( QuestWands.held( listener(), hero ) );
		item( b.secondWep() );
		item( b.armor() );
		item( b.artifact() != null ? b.artifact() : b.misc() != null ? b.misc() : b.ring() );

		now.u8( QuickSlot.SIZE );
		for (int i = 0; i < QuickSlot.SIZE; i++) {
			Item item = Dungeon.quickslot.getItem( i );
			now.bool( item != null );
			frame( item );
			now.i32( item == null ? 0 : item.quantity() );
			now.bool( item != null && item.quantity() > 0 && (!b.lostInventory() || item.keptThroughLostInventory()) );
			//the same that is drawn on it in the bar
			text( item == null ? null : QuestUi.slotStatus( i ) );
			text( item == null ? null : QuestUi.slotLevel( i ) );
			Image icon = item == null ? null : QuestUi.slotIcon( i );
			RectF f = icon == null || icon.texture == null ? null : icon.frame();
			if (f == null) now.i32( -1 ).i16( 0 ).i16( 0 ).i16( 0 ).i16( 0 );
			else VisualExport.frame( now, textures.id( icon.texture ), f, icon.texture.width, icon.texture.height );
			now.str( item == null ? "" : item.title() );
		}

		int at = now.size;
		now.u8( 0 );
		int n = 0;
		if (tint == null) tint = new Image();
		for (Buff buff : hero.buffs()) {
			int icon = buff.icon();
			if (icon == BuffIndicator.NONE || n == 255) continue;
			n++;
			tint.resetColor();
			buff.tintIcon( tint );
			now.i16( icon );
			now.i32( mul( tint.rm + tint.ra ) << 24 | mul( tint.gm + tint.ga ) << 16 | mul( tint.bm + tint.ba ) << 8 | mul( tint.am ) );
			now.f32( Math.max( 0, Math.min( 1, buff.iconFadePercent() ) ) ).str( buff.name() );
		}
		now.data[at] = (byte)n;
		Char target = hero.attackTarget();
		now.i32( target == null ? -1 : target.pos );
		now.end();
	}

	private static int mul( float c ) {
		return c <= 0 ? 0 : c >= 1 ? 255 : Math.round( c * 255 );
	}

	private void item( Item item ) {
		now.bool( item != null );
		frame( item );
		now.str( item == null ? "" : item.title() );
	}

	private void text( BitmapText t ) {
		String s = t == null ? null : t.text();
		now.str( s == null ? "" : s );
		now.i32( t == null ? -1 : 0xFF000000 | mul( t.rm + t.ra ) << 16 | mul( t.gm + t.ga ) << 8 | mul( t.bm + t.ba ) );
	}

	private void frame( Item item ) {
		RectF f = item == null ? null : ItemSpriteSheet.getFrame( item.image() );
		if (f == null) {
			now.i32( -1 ).i16( 0 ).i16( 0 ).i16( 0 ).i16( 0 );
		} else {
			SmartTexture t = TextureCache.get( ItemSpriteSheet.getTex( item.image() ) );
			VisualExport.frame( now, textures.id( t ), f, t.width, t.height );
		}
	}

	static boolean targeting() {
		return listener() != null;
	}

	/** who waits for a cell, or null if it is only the game's usual one; read once, as another thread can change it */
	private static CellSelector.Listener listener() {
		CellSelector s = QuestScenes.selector();
		CellSelector.Listener l = s == null ? null : s.listener;
		return l == QuestScenes.defaultListener() ? null : l;
	}

	private void targeting( Out out ) {
		CellSelector.Listener listener = listener();
		boolean active = listener != null;
		String text = "";
		if (active) {
			text = listener.prompt();
			if (text == null) text = "";
		}
		if (targetingSent && active == targeting && text.equals( prompt )) return;
		targetingSent = true;
		targeting = active;
		prompt = text;
		//the game has no notion of a range that holds for every kind of target
		out.begin( Msg.TARGETING ).bool( active ).str( text ).i32( -1 ).end();
	}

	/** the dungeon is left, and nothing can be aimed at */
	void left( Out out ) {
		if (targeting || !targetingSent) {
			targeting = false;
			prompt = "";
			targetingSent = true;
			out.begin( Msg.TARGETING ).bool( false ).str( "" ).i32( -1 ).end();
		}
	}
}
