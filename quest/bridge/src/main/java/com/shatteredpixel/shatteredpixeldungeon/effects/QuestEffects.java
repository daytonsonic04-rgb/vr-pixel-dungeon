/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.effects;

import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.watabou.noosa.Visual;

import java.lang.reflect.Field;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestEffects {

	private static final Field TORCH_TARGET = Fields.of( TorchHalo.class, "target" );
	private static final Field SHIELD_TARGET = Fields.of( ShieldHalo.class, "target" );
	private static final Field FLARE_TARGET = Fields.of( Flare.class, "target" );
	private static final Field FLARE_LIGHT = Fields.of( Flare.class, "lightMode" );
	private static final Field FLARE_RAYS = Fields.of( Flare.class, "nRays" );
	private static final Field FLARE_VERTICES = Fields.of( Flare.class, "vertices" );
	private static final Field ARC_LIGHT = Fields.of( CircleArc.class, "lightMode" );
	private static final Field ARC_TRIANGLES = Fields.of( CircleArc.class, "nTris" );
	private static final Field ARC_RADIUS = Fields.of( CircleArc.class, "rad" );

	private QuestEffects() {}

	/** the sprite that an effect is attached to, or null */
	public static CharSprite owner( Visual v ) {
		if (v instanceof EmoIcon) return ((EmoIcon)v).owner;
		if (v instanceof TorchHalo) return Fields.get( TORCH_TARGET, v );
		if (v instanceof ShieldHalo) return Fields.get( SHIELD_TARGET, v );
		if (v instanceof Flare) {
			Object target = Fields.get( FLARE_TARGET, v );
			if (target instanceof CharSprite) return (CharSprite)target;
		}
		return null;
	}

	/** pictures that are always drawn by adding light */
	public static boolean additive( Visual v ) {
		return v instanceof Beam || v instanceof TorchHalo || v instanceof ShieldHalo;
	}

	/** the same for groups */
	public static boolean additive( com.watabou.noosa.Group g ) {
		return g instanceof Lightning || g instanceof Identification || g instanceof Degradation;
	}

	public static boolean lightMode( Flare f ) { return Fields.getBoolean( FLARE_LIGHT, f ); }
	public static int rays( Flare f ) { return Fields.getInt( FLARE_RAYS, f ); }

	/** of a ray's tip, which is where the vertices lie */
	public static float radius( Flare f ) {
		java.nio.FloatBuffer b = Fields.get( FLARE_VERTICES, f );
		return b.get( 4 );
	}

	public static boolean lightMode( CircleArc a ) { return Fields.getBoolean( ARC_LIGHT, a ); }
	public static int triangles( CircleArc a ) { return Fields.getInt( ARC_TRIANGLES, a ); }
	public static float radius( CircleArc a ) { return Fields.getFloat( ARC_RADIUS, a ); }
}
