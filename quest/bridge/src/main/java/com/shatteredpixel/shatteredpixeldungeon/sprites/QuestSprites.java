/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.sprites;

import com.shatteredpixel.shatteredpixeldungeon.actors.hero.abilities.cleric.PowerOfMany;
import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.watabou.noosa.MovieClip;
import com.watabou.noosa.QuestNoosa;

import java.lang.reflect.Field;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestSprites {

	private static final Field DROP_INTERVAL = Fields.of( ItemSprite.class, "dropInterval" );
	private static final Field FRAME = Fields.of( com.watabou.noosa.MovieClip.class, "curFrame" );
	private static final Field TIMER = Fields.of( com.watabou.noosa.MovieClip.class, "frameTimer" );
	private static final Field FINISHED = Fields.of( com.watabou.noosa.MovieClip.class, "finished" );
	private static final Field ANIM = Fields.of( com.watabou.noosa.MovieClip.class, "curAnim" );
	private static final Field GOO_BURST = Fields.of( GooSprite.class, "pumpAttack" );
	private static final Field TRICKSTER_THROW = Fields.of( GnollTricksterSprite.class, "cast" );
	private static final Field MONK_KICK = Fields.of( MonkSprite.class, "kick" );
	private static final Field SENIOR_KICK = Fields.of( SeniorSprite.class, "kick" );
	private static final Field EARTH_ARMOR = Fields.of( GnollGuardSprite.class, "earthArmor" );
	private static final Field JUMP = Fields.of( CharSprite.class, "jumpTweener" );

	private QuestSprites() {}

	/** as in the Chars message: 0 idle, 1 run, 2 attack, 3 operate, 4 zap, 5 die, 6 other */
	public static int animation( CharSprite s ) {
		MovieClip.Animation a = QuestNoosa.animation( s );
		if (a == null || a == s.idle) return 0;
		if (a == s.run) return 1;
		if (a == s.attack) return 2;
		if (a == s.operate) return 3;
		if (a == s.zap) return 4;
		if (a == s.die) return 5;
		// blows that only their own classes know
		if (s instanceof GooSprite && a == Fields.get( GOO_BURST, s )) return 4;
		if (s instanceof GnollTricksterSprite && a == Fields.get( TRICKSTER_THROW, s )) return 4;
		if (s instanceof MonkSprite && a == Fields.get( MONK_KICK, s )) return 2;
		if (s instanceof SeniorSprite && a == Fields.get( SENIOR_KICK, s )) return 2;
		return 6;
	}

	/** the first picture of a character that does nothing, or null */
	public static com.watabou.utils.RectF rest( CharSprite s ) {
		MovieClip.Animation a = s.idle;
		return a == null || a.frames == null || a.frames.length == 0 ? null : a.frames[0];
	}

	/** wears the armour of earth that a sapper gives a gnoll guard; no CharSprite.State, those count from 0 */
	private static final int EARTH = 1 << 30;

	/** bits by CharSprite.State, and EARTH */
	public static int states( CharSprite s ) {
		int bits = 0;
		if (s.burning != null) bits |= bit( CharSprite.State.BURNING );
		if (s.levitation != null) bits |= bit( CharSprite.State.LEVITATING );
		if (s.invisible != null) bits |= bit( CharSprite.State.INVISIBLE );
		if (s.paused) bits |= bit( CharSprite.State.PARALYSED );
		if (s.iceBlock != null) bits |= bit( CharSprite.State.FROZEN );
		if (s.light != null) bits |= bit( CharSprite.State.ILLUMINATED );
		if (s.chilled != null) bits |= bit( CharSprite.State.CHILLED );
		if (s.darkBlock != null) bits |= bit( CharSprite.State.DARKENED );
		if (s.marked != null) bits |= bit( CharSprite.State.MARKED );
		if (s.healing != null) bits |= bit( CharSprite.State.HEALING );
		if (s.shield != null) bits |= bit( CharSprite.State.SHIELDED );
		if (s.hearts != null) bits |= bit( CharSprite.State.HEARTS );
		if (s.glowBlock != null) bits |= bit( CharSprite.State.GLOWING );
		if (s.aura != null) bits |= bit( CharSprite.State.AURA );
		if (s instanceof GnollGuardSprite && Fields.get( EARTH_ARMOR, s ) != null) bits |= EARTH;
		return bits;
	}

	private static int bit( CharSprite.State s ) {
		return 1 << s.ordinal();
	}

	public static boolean sleeping( CharSprite s ) {
		return s.sleeping;
	}

	/** how far a jump has taken the sprite up on the screen, in px; the shadow stays behind by 0.8 of that */
	public static float jumpHeight( CharSprite s ) {
		Object jump = Fields.get( JUMP, s );
		if (jump == null || s.shadowOffset <= 0.25f) return 0;
		return (s.shadowOffset - 0.25f) / 0.8f;
	}

	/** the same for an item that hops onto its heap, or NaN if it does not */
	public static float dropHeight( ItemSprite s ) {
		if (Fields.getFloat( DROP_INTERVAL, s ) <= 0) return Float.NaN;
		return Math.max( 0, (s.shadowOffset - 0.5f) / 0.8f );
	}

	/** drawn by adding light */
	public static boolean additive( CharSprite s ) {
		return s instanceof GhostSprite || s instanceof PowerOfMany.LightAllySprite;
	}

	/** for reports of a game that hangs */
	public static String state( CharSprite s ) {
		com.watabou.noosa.tweeners.Tweener j = Fields.get( JUMP, s );
		Object anim = Fields.get( ANIM, s );
		return s.getClass().getSimpleName() + " exists " + s.exists + " alive " + s.alive + " active " + s.active + " paused " + s.paused
				+ " looping " + s.looping() + " attack " + (anim == s.attack) + " idle " + (anim == s.idle) + " callback " + (s.animCallback != null)
				+ " jump " + (j == null ? "none" : j.elapsed + "/" + j.interval + " exists " + j.exists + " active " + j.active + " parent " + (j.parent != null))
				+ " frame " + Fields.getInt( FRAME, s ) + " timer " + Fields.getFloat( TIMER, s ) + " finished " + Fields.getBoolean( FINISHED, s )
				+ (s.parent == null ? "" : " in " + s.parent.getClass().getName() + " exists " + s.parent.exists + " active " + s.parent.active
				+ " at " + s.parent.indexOf( s ) + " of " + s.parent.length + "/" + s.parent.countLiving());
	}
}
