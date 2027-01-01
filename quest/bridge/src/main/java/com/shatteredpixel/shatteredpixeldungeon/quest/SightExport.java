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
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.CrystalMimic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.EbonyMimic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.GoldenMimic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSpriteSheet;
import com.shatteredpixel.shatteredpixeldungeon.sprites.QuestSprites;
import com.watabou.gltextures.SmartTexture;
import com.watabou.gltextures.TextureCache;
import com.watabou.utils.RectF;

import java.lang.reflect.Field;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Iterator;
import java.util.LinkedHashMap;
import java.util.Map;

/**
 * Writes Sight: of every creature the player sees, its name, its picture at rest, and, of an enemy, whether it sees and has
 * noticed the hero; of the others that they are none: allies, and those one can talk to. A disguised mimic is listed just as the chest it imitates: until the player sees that it is none.
 */
class SightExport {

	static final int SEES = 1, NOTICED = 2, CHEST = 4, SENSED = 8, FRIEND = 16;

	private static final Field THREAD = Fields.of( GameScene.class, "actorThread" );

	/** a disguised mimic as the player has seen it */
	private static class Chest {
		int pos, image;
		String name;
	}

	private final Textures textures;
	private final WorldExport world;

	private final Out now = new Out( 1024 ), sent = new Out( 1024 );
	private final HashMap<Integer, Boolean> sees = new HashMap<>();
	private final LinkedHashMap<Integer, Chest> chests = new LinkedHashMap<>();
	private final HashSet<Integer> hiding = new HashSet<>();
	private boolean[] view = new boolean[0];
	private int[] cells = new int[0];
	private int seen;
	private int age;
	private boolean wasReady;

	SightExport( Textures textures, WorldExport world ) {
		this.textures = textures;
		this.world = world;
	}

	void clientChanged() {
		sent.clear();
		age = 0;
	}

	void levelChanged() {
		sent.clear();
		sees.clear();
		chests.clear();
		age = 0;
	}

	private static boolean chest( Mob m ) {
		return m instanceof Mimic && m.alignment == Char.Alignment.NEUTRAL;
	}

	private boolean listed( Mob m ) {
		CharSprite s = m.sprite;
		if (s == null || !s.exists) return false;
		if (chest( m )) {
			//the ebony one imitates no chest but a shadow that one has to notice by oneself
			return !(m instanceof EbonyMimic) && world.visited( m.pos );
		}
		if (!s.visible || m.invisible > 0 || !m.isAlive()) return false;
		//exactly those that are in Chars
		return !world.unseen( s.x + s.width() / 2, s.y + s.height() / 2 + QuestSprites.jumpHeight( s ) );
	}

	/** Its cell, or, while it is still seen on its way to one that the client does not know, the one it is seen over. Only for listed ones */
	private int cell( Mob m, Level level ) {
		if (world.told( m.pos )) return m.pos;
		CharSprite s = m.sprite;
		int x = (int)Math.floor( (s.x + s.width() / 2) / 16 ), y = (int)Math.floor( (s.y + s.height() / 2 + QuestSprites.jumpHeight( s )) / 16 );
		int c = x + y * level.width();
		//it moves while this is read, and may have left the level's edge or what is known since it was listed
		return x >= 0 && y >= 0 && x < level.width() && y < level.height() && world.told( c ) ? c : -1;
	}

	/**
	 * Whether the game's other thread waits for the player. "ready" alone does not say so: it stays true while the others
	 * have their turn after a turn of waiting.
	 */
	static boolean waits( Hero hero ) {
		if (!hero.ready || !Actor.processing()) return false;
		Thread t = Fields.get( THREAD, null );
		return t == null || !t.isAlive() || t.getState() == Thread.State.WAITING;
	}

	private static Chest asChest( Mob m ) {
		Chest c = new Chest();
		c.pos = m.pos;
		c.image = m instanceof GoldenMimic ? ItemSpriteSheet.LOCKED_CHEST : m instanceof CrystalMimic ? ItemSpriteSheet.CRYSTAL_CHEST : ItemSpriteSheet.CHEST;
		c.name = m.name();
		return c;
	}

	/** what Mob.act() calls "enemyInFOV", as it would find it if it were the mob's turn */
	private boolean sees( Level level, Mob m, Hero hero, boolean ready ) {
		if (m.state == m.SLEEPING || m.paralysed > 0 || hero.invisible > 0 || !hero.isAlive()) return false;
		//Looking anew uses arrays that the game's other thread uses as well, so only while that one waits. In
		//between counts what it saw in its own last turn
		if (ready) {
			if (view.length != level.length()) view = new boolean[level.length()];
			level.updateFieldOfView( m, view );
			boolean s = view[hero.pos];
			sees.put( m.id(), s );
			return s;
		}
		boolean[] own = m.fieldOfView;
		if (own != null && own.length == level.length()) return own[hero.pos];
		Boolean last = sees.get( m.id() );
		return last != null && last;
	}

	/** what can change at any time while the other thread works, and has to be told again if it was caught half-way */
	private static int passing( Mob m, Hero hero ) {
		boolean[] own = m.fieldOfView;
		return (sensed( m, hero ) ? 1 : 0) + (own != null && hero.pos < own.length && own[hero.pos] ? 2 : 0);
	}

	/** whether the hero only knows of it, by mind vision or through others' eyes: those cells count as in view, too */
	private static boolean sensed( Mob m, Hero hero ) {
		return hero.mindVisionEnemies.contains( m );
	}

	void export( Level level, Out out ) {
		Hero hero = Dungeon.hero;
		if (hero == null) return;
		Mob[] mobs;
		synchronized (level.mobs) {
			mobs = level.mobs.toArray( new Mob[0] );
		}
		hiding.clear();
		int s = hero.pos * 31 + hero.invisible;
		int n = 0;
		for (Mob m : mobs) {
			if (chest( m )) hiding.add( m.id() );
			if (!listed( m )) continue;
			if (chest( m )) {
				if (!chests.containsKey( m.id() )) chests.put( m.id(), asChest( m ) );
				continue;
			}
			//it has shown itself
			chests.remove( m.id() );
			int at = cell( m, level );
			if (at < 0) continue;
			if (cells.length < mobs.length) cells = new int[mobs.length];
			cells[n] = at;
			mobs[n++] = m;
			s = s * 31 + m.id();
			s = s * 31 + at;
			s = s * 31 + System.identityHashCode( m.state );
			s = s * 31 + m.paralysed;
			s = s * 31 + m.alignment.ordinal();
			s = s * 31 + passing( m, hero );
		}
		//One that wakes or dies out of view is still a chest to the player, until he sees its place again
		for (Iterator<Map.Entry<Integer, Chest>> i = chests.entrySet().iterator(); i.hasNext();) {
			Map.Entry<Integer, Chest> e = i.next();
			//A cell can count as in view for a moment, while the other thread works out what is; the client never knew that one
			if (!world.visited( e.getValue().pos ) || level.heroFOV[e.getValue().pos] && !hiding.contains( e.getKey() )) {
				i.remove();
				continue;
			}
			s = s * 31 + e.getKey();
			s = s * 31 + e.getValue().pos;
		}
		boolean ready = waits( hero );
		if (s == seen && ready == wasReady && --age >= 0) return;
		seen = s;
		wasReady = ready;
		age = 30;

		now.clear();
		now.begin( Msg.SIGHT ).i16( n + chests.size() );
		for (int i = 0; i < n; i++) {
			Mob m = mobs[i];
			int bits = 0;
			if (m.alignment != Char.Alignment.ENEMY) bits |= FRIEND;
			else if (sees( level, m, hero, ready )) bits |= SEES;
			if (bits != FRIEND && (m.state == m.HUNTING || m.state == m.FLEEING) && (m.isTargeting( hero ) || m.isTargeting( null ))) bits |= NOTICED;
			if (sensed( m, hero )) bits |= SENSED;
			now.i32( m.id() ).i32( cells[i] ).u8( bits );
			frame( m.sprite.texture, QuestSprites.rest( m.sprite ) );
			now.str( m.name() );
		}
		for (Map.Entry<Integer, Chest> e : chests.entrySet()) {
			Chest c = e.getValue();
			now.i32( e.getKey() ).i32( c.pos ).u8( CHEST );
			frame( TextureCache.get( ItemSpriteSheet.getTex( c.image ) ), ItemSpriteSheet.getFrame( c.image ) );
			now.str( c.name );
		}
		now.end();
		WorldExport.sendChanged( now, sent, out );
	}

	private void frame( SmartTexture t, RectF f ) {
		if (t == null || f == null) {
			now.i32( -1 ).i16( 0 ).i16( 0 ).i16( 0 ).i16( 0 );
		} else {
			VisualExport.frame( now, textures.id( t ), f, t.width, t.height );
		}
	}
}
