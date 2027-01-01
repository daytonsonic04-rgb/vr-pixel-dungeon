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

	/**
	 * Draws what drawUi leaves out, as the original would: the world from its upper left corner on, w by h, at a zoom of 1.
	 * The camera stays the same object, since everything in the world holds on to it, and is then put back.
	 */
	public static void drawWorld( Group scene, int w, int h ) {
		Camera c = Camera.main;
		synchronized (c) {
			int x = c.x, y = c.y, width = c.width, height = c.height, screenWidth = c.screenWidth, screenHeight = c.screenHeight;
			float zoom = c.zoom, scrollX = c.scroll.x, scrollY = c.scroll.y, shakeX = c.shakeX, shakeY = c.shakeY;
			float invW2 = Camera.invW2, invH2 = Camera.invH2;
			boolean fullScreen = c.fullScreen;
			float[] matrix = c.matrix.clone();
			try {
				c.x = c.y = 0;
				c.width = c.screenWidth = w;
				c.height = c.screenHeight = h;
				c.zoom = 1;
				c.scroll.set( 0, 0 );
				c.shakeX = c.shakeY = 0;
				c.fullScreen = true;
				Camera.invW2 = 2f / w;
				Camera.invH2 = 2f / h;
				c.updateMatrix();
				NoosaScript.get().resetCamera();
				synchronized (scene) {
					for (int i = 0; i < scene.length; i++) {
						Gizmo g = scene.members.get( i );
						if (g != null && g.exists && g.camera() == c && g.isVisible() && !QuestScenes.isFader( g )) g.draw();
					}
				}
			} finally {
				c.x = x;
				c.y = y;
				c.width = width;
				c.height = height;
				c.screenWidth = screenWidth;
				c.screenHeight = screenHeight;
				c.zoom = zoom;
				c.scroll.set( scrollX, scrollY );
				c.shakeX = shakeX;
				c.shakeY = shakeY;
				c.fullScreen = fullScreen;
				Camera.invW2 = invW2;
				Camera.invH2 = invH2;
				System.arraycopy( matrix, 0, c.matrix, 0, matrix.length );
				NoosaScript.get().resetCamera();
			}
		}
	}

	/** draws a window at once, also if it was resized since the last frame */
	public static void drawAlone( Gizmo g ) {
		g.camera.updateMatrix();
		NoosaScript.get().resetCamera();
		g.draw();
		NoosaScript.get().resetCamera();
	}

	/** where menus that open at the pointer will open next */
	public static void hover( int x, int y ) {
		PointerEvent.addPointerEvent( new PointerEvent( x, y, -1, PointerEvent.Type.HOVER ) );
		PointerEvent.processPointerEvents();
	}
}
