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

import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.GL20;
import com.badlogic.gdx.graphics.Pixmap;
import com.badlogic.gdx.graphics.PixmapIO;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.tiles.DungeonTilemap;
import com.watabou.glwrap.Texture;
import com.watabou.noosa.QuestNoosa;

import java.nio.ByteBuffer;
import java.nio.ByteOrder;

/**
 * The whole floor as the original draws it, which nobody sees here otherwise: the client has its own. For comparing.
 * It is drawn by the game's own objects to a target of its own, at one pixel for each of the art's.
 */
class WorldPicture {

	private WorldPicture() {}

	/** a window alone, as it is on the surface but of twice the size, as a PNG file. Between two frames */
	static byte[] window( UiSurface surface, com.shatteredpixel.shatteredpixeldungeon.ui.Window window ) throws java.io.IOException {
		com.watabou.noosa.Camera c = window.camera;
		int w = (int)(c.width * c.zoom), h = (int)(c.height * c.zoom), all = surface.height();
		GL20 gl = surface.gl().gl;
		int texture = gl.glGenTexture(), framebuffer = gl.glGenFramebuffer();
		ByteBuffer pixels = ByteBuffer.allocateDirect( w * h * 4 ).order( ByteOrder.nativeOrder() );
		try {
			gl.glBindTexture( GL20.GL_TEXTURE_2D, texture );
			gl.glTexImage2D( GL20.GL_TEXTURE_2D, 0, GL20.GL_RGBA, surface.width(), all, 0, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, null );
			gl.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MIN_FILTER, GL20.GL_NEAREST );
			gl.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MAG_FILTER, GL20.GL_NEAREST );
			gl.glBindFramebuffer( GL20.GL_FRAMEBUFFER, framebuffer );
			gl.glFramebufferTexture2D( GL20.GL_FRAMEBUFFER, GL20.GL_COLOR_ATTACHMENT0, GL20.GL_TEXTURE_2D, texture, 0 );
			int status = gl.glCheckFramebufferStatus( GL20.GL_FRAMEBUFFER );
			if (status != GL20.GL_FRAMEBUFFER_COMPLETE) throw new java.io.IOException( "framebuffer is incomplete: " + status );
			Texture.clear();
			gl.glViewport( 0, 0, surface.width(), all );
			gl.glDisable( GL20.GL_SCISSOR_TEST );
			gl.glClearColor( 0, 0, 0, 1 );
			gl.glClear( GL20.GL_COLOR_BUFFER_BIT );
			QuestNoosa.drawAlone( window );
			gl.glPixelStorei( GL20.GL_PACK_ALIGNMENT, 1 );
			gl.glReadPixels( c.x, all - c.y - h, w, h, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, pixels );
		} finally {
			gl.glDeleteFramebuffer( framebuffer );
			gl.glDeleteTexture( texture );
			Texture.clear();
			surface.bind( surface.width(), all );
		}
		Pixmap picture = new Pixmap( 2 * w, 2 * h, Pixmap.Format.RGB888 );
		try {
			ByteBuffer to = picture.getPixels();
			for (int y = 0; y < 2 * h; y++) for (int x = 0; x < 2 * w; x++) {
				int from = ((h - 1 - y / 2) * w + x / 2) * 4;
				to.put( pixels.get( from ) ).put( pixels.get( from + 1 ) ).put( pixels.get( from + 2 ) );
			}
			to.rewind();
			java.io.ByteArrayOutputStream file = new java.io.ByteArrayOutputStream( 1 << 17 );
			PixmapIO.PNG png = new PixmapIO.PNG();
			try {
				png.setFlipY( false );
				png.write( file, picture );
			} finally {
				png.dispose();
			}
			return file.toByteArray();
		} finally {
			picture.dispose();
		}
	}

	/** Between two frames, when nothing is being drawn. Leaves everything as it was. Returns the size */
	static String write( UiGL ui, GameScene scene, FileHandle file ) {
		QuestScenes.Parts p = QuestScenes.parts( scene );
		if (p == null) throw new IllegalStateException( "the scene is not complete" );
		int w = Dungeon.level.width() * DungeonTilemap.SIZE, h = Dungeon.level.height() * DungeonTilemap.SIZE;
		GL20 gl = ui.gl;
		int texture = gl.glGenTexture(), framebuffer = gl.glGenFramebuffer();
		ByteBuffer pixels = ByteBuffer.allocateDirect( w * h * 4 ).order( ByteOrder.nativeOrder() );
		try {
			gl.glBindTexture( GL20.GL_TEXTURE_2D, texture );
			gl.glTexImage2D( GL20.GL_TEXTURE_2D, 0, GL20.GL_RGBA, w, h, 0, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, null );
			gl.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MIN_FILTER, GL20.GL_NEAREST );
			gl.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MAG_FILTER, GL20.GL_NEAREST );
			gl.glBindFramebuffer( GL20.GL_FRAMEBUFFER, framebuffer );
			gl.glFramebufferTexture2D( GL20.GL_FRAMEBUFFER, GL20.GL_COLOR_ATTACHMENT0, GL20.GL_TEXTURE_2D, texture, 0 );
			int status = gl.glCheckFramebufferStatus( GL20.GL_FRAMEBUFFER );
			if (status != GL20.GL_FRAMEBUFFER_COMPLETE) throw new IllegalStateException( "framebuffer " + w + "x" + h + " is incomplete: " + status );
			//the game remembers what it bound last
			Texture.clear();

			gl.glViewport( 0, 0, w, h );
			gl.glDisable( GL20.GL_SCISSOR_TEST );
			gl.glClearColor( 0, 0, 0, 1 );
			gl.glClear( GL20.GL_COLOR_BUFFER_BIT );

			//the exporter takes the fog's changes away before they are drawn, so all of it is drawn anew
			p.fog.updateFog();
			QuestNoosa.drawWorld( scene, w, h );

			gl.glPixelStorei( GL20.GL_PACK_ALIGNMENT, 1 );
			gl.glReadPixels( 0, 0, w, h, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, pixels );
		} finally {
			//drawing took them in turn, and the exporter may not have seen them yet
			p.fog.updateFog();
			gl.glBindFramebuffer( GL20.GL_FRAMEBUFFER, 0 );
			gl.glDeleteFramebuffer( framebuffer );
			gl.glDeleteTexture( texture );
			Texture.clear();
			//the viewport and the clear colour are set again before each frame
		}

		Pixmap picture = new Pixmap( w, h, Pixmap.Format.RGBA8888 );
		try {
			ByteBuffer to = picture.getPixels();
			byte[] row = new byte[w * 4];
			//GL's rows count from the bottom
			for (int y = h - 1; y >= 0; y--) {
				pixels.position( y * w * 4 );
				pixels.get( row );
				to.put( row );
			}
			to.rewind();
			PixmapIO.writePNG( file, picture );
		} finally {
			picture.dispose();
		}
		return w + "x" + h;
	}
}
