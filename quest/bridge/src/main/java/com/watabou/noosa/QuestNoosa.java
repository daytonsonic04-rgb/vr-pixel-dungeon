/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.watabou.noosa;

import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.watabou.gltextures.SmartTexture;
import com.watabou.input.PointerEvent;
import com.watabou.utils.RectF;

import java.lang.reflect.Field;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestNoosa {

	private static final Field SHAKE_TIME = Fields.of( Camera.class, "shakeTime" );
	private static final Field SHAKE_DURATION = Fields.of( Camera.class, "shakeDuration" );
	private static final Field SHAKE_POWER = Fields.of( Camera.class, "shakeMagX" );
	private static final Field TEXT_FIELD = Fields.of( TextInput.class, "textField" );
	private static final Field TEXT_STAGE = Fields.of( TextInput.class, "stage" );

	private QuestNoosa() {}

	/** hold the group's monitor while going through its members; may be null */
	public static Gizmo member( Group g, int i ) {
		return g.members.get( i );
	}

	/** the frame itself, not a copy */
	public static RectF frame( Image image ) {
		return image.frame;
	}

	public static int[] data( Tilemap map ) {
		return map.data;
	}

	public static int columns( Tilemap map ) {
		return map.mapWidth;
	}

	/** the part of the texture that shows a tile, or null */
	public static RectF tile( Tilemap map, int tile ) {
		return map.tileset.get( tile );
	}

	public static SmartTexture texture( Tilemap map ) {
		return map.texture;
	}

	public static float skinU( SkinnedBlock b ) { return b.offsetX; }
	public static float skinV( SkinnedBlock b ) { return b.offsetY; }

	public static MovieClip.Animation animation( MovieClip clip ) {
		return clip.curAnim;
	}

	public static float shakeTime( Camera c ) { return Fields.getFloat( SHAKE_TIME, c ); }
	public static float shakeDuration( Camera c ) { return Fields.getFloat( SHAKE_DURATION, c ); }
	public static float shakePower( Camera c ) { return Fields.getFloat( SHAKE_POWER, c ); }

	public static com.badlogic.gdx.scenes.scene2d.ui.TextField field( TextInput input ) {
		return Fields.get( TEXT_FIELD, input );
	}

	public static com.badlogic.gdx.scenes.scene2d.Stage stage( TextInput input ) {
		return Fields.get( TEXT_STAGE, input );
	}

	/**
	 * Draws the members that are not part of the world, which is all that main shows. What fades or flashes the screen
	 * is left out as well, since the client does that to the world, see the "flash" event.
	 */
	public static void drawUi( Group scene, Camera main ) {
		synchronized (scene) {
			for (int i = 0; i < scene.length; i++) {
				Gizmo g = scene.members.get( i );
				if (g != null && g.exists && g.camera() != main && g.isVisible() && !QuestScenes.isFader( g )) {
					g.draw();
				}
			}
		}
	}

	/** where menus that open at the pointer will open next */
	public static void hover( int x, int y ) {
		PointerEvent.addPointerEvent( new PointerEvent( x, y, -1, PointerEvent.Type.HOVER ) );
		PointerEvent.processPointerEvents();
	}
}
