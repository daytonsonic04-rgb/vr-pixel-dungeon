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

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.GL20;

import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.IntBuffer;

/** The offscreen surface the UI is drawn to, and the way of its pixels to the client. */
class UiSurface {

	//at most 30 a second. A little less than 1/30 s, or a 60 Hz loop would often wait for a third frame
	private static final long INTERVAL_NS = 30_000_000L;
	private static final int TILE = 32;

	private final UiGL gl;
	/** to be set before the first capture */
	Listener listener;

	private int framebuffer;
	private int texture;
	private int width, height;

	private ByteBuffer pixels;
	private IntBuffer pixelInts;

	private long drawnHash;
	private long sentHash;
	private boolean sentAny;
	private long lastCapture;

	//for the worker. One capture at a time is with it
	private final Object lock = new Object();
	private int[] captured = new int[0];
	private int[] shown = new int[0];
	private int capturedW, capturedH, shownW, shownH;
	private boolean full = true;
	private boolean busy;
	private boolean pending;
	private boolean stop;
	private int generation;
	private Thread worker;

	//counts for tests
	int captures;
	int skippedWrongly;
	boolean verify;

	interface Listener {
		/** the picture is taken and goes to the worker next */
		void captured();

		/** on the worker, frames holds UiFrame messages, or none if no pixel changed */
		void uiFrames( Out frames, int generation );
	}

	UiSurface( UiGL gl ) {
		this.gl = gl;
	}

	/** the floor as the original draws it, see WorldPicture */
	String worldPicture( com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene scene, com.badlogic.gdx.files.FileHandle file ) {
		try {
			return WorldPicture.write( gl, scene, file );
		} finally {
			bind( width, height );
		}
	}

	UiGL gl() {
		return gl;
	}

	int width() {
		return width;
	}

	int height() {
		return height;
	}

	/** makes the surface the target of all drawing */
	void bind( int w, int h ) {
		if (framebuffer == 0 || w != width || h != height) {
			release();
			width = w;
			height = h;
			int oldTexture = gl.glGenTexture();
			texture = oldTexture;
			GL20 raw = gl.gl;
			raw.glBindTexture( GL20.GL_TEXTURE_2D, texture );
			raw.glTexImage2D( GL20.GL_TEXTURE_2D, 0, GL20.GL_RGBA, w, h, 0, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, null );
			raw.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MIN_FILTER, GL20.GL_NEAREST );
			raw.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_MAG_FILTER, GL20.GL_NEAREST );
			raw.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_WRAP_S, GL20.GL_CLAMP_TO_EDGE );
			raw.glTexParameteri( GL20.GL_TEXTURE_2D, GL20.GL_TEXTURE_WRAP_T, GL20.GL_CLAMP_TO_EDGE );
			framebuffer = raw.glGenFramebuffer();
			raw.glBindFramebuffer( GL20.GL_FRAMEBUFFER, framebuffer );
			raw.glFramebufferTexture2D( GL20.GL_FRAMEBUFFER, GL20.GL_COLOR_ATTACHMENT0, GL20.GL_TEXTURE_2D, texture, 0 );
			int status = raw.glCheckFramebufferStatus( GL20.GL_FRAMEBUFFER );
			if (status != GL20.GL_FRAMEBUFFER_COMPLETE) {
				throw new IllegalStateException( "UI framebuffer " + w + "x" + h + " is incomplete: " + status );
			}
			//the game remembers what it bound last
			com.watabou.glwrap.Texture.clear();
			pixels = ByteBuffer.allocateDirect( w * h * 4 ).order( ByteOrder.nativeOrder() );
			pixelInts = pixels.asIntBuffer();
			sentAny = false;
		} else {
			gl.gl.glBindFramebuffer( GL20.GL_FRAMEBUFFER, framebuffer );
		}
		gl.gl.glViewport( 0, 0, width, height );
	}

	private void release() {
		if (framebuffer != 0) {
			gl.gl.glDeleteFramebuffer( framebuffer );
			gl.gl.glDeleteTexture( texture );
			framebuffer = texture = 0;
		}
	}

	/** the GL context is gone and with it the objects */
	void contextLost() {
		framebuffer = texture = 0;
	}

	void drawn( long hash ) {
		drawnHash = hash;
	}

	/** the next capture is sent as a whole. Returns its generation; captures of older ones are to be ignored */
	int restart() {
		synchronized (lock) {
			full = true;
			sentAny = false;
			return ++generation;
		}
	}

	/** whether the client has, or is about to get, the picture as it was drawn last */
	boolean settled() {
		synchronized (lock) {
			return sentAny && drawnHash == sentHash && !busy;
		}
	}

	/** Reads the surface if it changed and it is time to. Call right after drawing. Returns true if it did. */
	boolean capture( long now ) {
		if (now - lastCapture < INTERVAL_NS) return false;
		boolean same = sentAny && drawnHash == sentHash;
		if (same && !verify) return false;
		synchronized (lock) {
			if (busy) return false;
			if (captured.length < width * height) captured = new int[width * height];
		}
		lastCapture = now;

		gl.gl.glPixelStorei( GL20.GL_PACK_ALIGNMENT, 1 );
		pixels.clear();
		gl.gl.glReadPixels( 0, 0, width, height, GL20.GL_RGBA, GL20.GL_UNSIGNED_BYTE, pixels );
		pixelInts.clear();
		pixelInts.get( captured, 0, width * height );
		if (same) {
			//only when verifying: the hash promised that nothing changed
			if (differs()) {
				skippedWrongly++;
				Gdx.app.error( "SPDVR", "the UI changed without its hash" );
			}
			return false;
		}
		captures++;
		sentHash = drawnHash;
		sentAny = true;
		listener.captured();

		synchronized (lock) {
			capturedW = width;
			capturedH = height;
			busy = pending = true;
			if (worker == null) {
				worker = new Thread( this::work, "SPDVR UI" );
				worker.setDaemon( true );
				worker.start();
			}
			lock.notifyAll();
		}
		return true;
	}

	private boolean differs() {
		if (shownW != width || shownH != height) return false;
		for (int i = 0; i < width * height; i++) if (captured[i] != shown[i]) return true;
		return false;
	}

	void dispose() {
		synchronized (lock) {
			stop = true;
			lock.notifyAll();
		}
		release();
	}

	// *** the worker ***

	private void work() {
		Lz4 lz4 = new Lz4();
		Out out = new Out( 1 << 18 );
		byte[] raw = new byte[1 << 18];
		while (true) {
			boolean whole;
			int gen;
			synchronized (lock) {
				while (!pending && !stop) {
					try {
						lock.wait();
					} catch (InterruptedException e) {
						return;
					}
				}
				if (stop) return;
				pending = false;
				whole = full;
				full = false;
				gen = generation;
			}

			int w = capturedW, h = capturedH;
			whole |= w != shownW || h != shownH;
			out.clear();
			int tilesX = (w + TILE - 1) / TILE;
			int tilesY = (h + TILE - 1) / TILE;
			boolean[] dirty = new boolean[tilesX * tilesY];
			for (int ty = 0; ty < tilesY; ty++) {
				for (int tx = 0; tx < tilesX; tx++) {
					dirty[ty * tilesX + tx] = whole || tileDiffers( tx, ty, w, h );
				}
			}
			for (int ty = 0; ty < tilesY; ty++) {
				for (int tx = 0; tx < tilesX; tx++) {
					if (!dirty[ty * tilesX + tx]) continue;
					int endX = tx + 1;
					while (endX < tilesX && dirty[ty * tilesX + endX]) endX++;
					int endY = ty + 1;
					while (endY < tilesY && all( dirty, endY * tilesX + tx, endX - tx )) endY++;
					for (int y = ty; y < endY; y++) {
						for (int x = tx; x < endX; x++) dirty[y * tilesX + x] = false;
					}
					int x = tx * TILE, y = ty * TILE;
					int rw = Math.min( endX * TILE, w ) - x, rh = Math.min( endY * TILE, h ) - y;
					if (raw.length < rw * rh * 4) raw = new byte[rw * rh * 4];
					write( out, lz4, raw, w, h, x, y, rw, rh );
				}
			}

			int[] swap = shown;
			shown = captured;
			captured = swap;
			shownW = w;
			shownH = h;
			listener.uiFrames( out, gen );
			synchronized (lock) {
				busy = false;
			}
		}
	}

	private static boolean all( boolean[] flags, int from, int n ) {
		for (int i = from; i < from + n; i++) if (!flags[i]) return false;
		return true;
	}

	//tiles count from the top, but GL's rows from the bottom
	private boolean tileDiffers( int tx, int ty, int w, int h ) {
		int x0 = tx * TILE, x1 = Math.min( x0 + TILE, w );
		int y1 = Math.min( (ty + 1) * TILE, h );
		for (int y = ty * TILE; y < y1; y++) {
			int row = (h - 1 - y) * w;
			for (int i = row + x0; i < row + x1; i++) {
				if (captured[i] != shown[i]) return true;
			}
		}
		return false;
	}

	private void write( Out out, Lz4 lz4, byte[] raw, int w, int h, int x, int y, int rw, int rh ) {
		boolean little = ByteOrder.nativeOrder() == ByteOrder.LITTLE_ENDIAN;
		int at = 0;
		for (int r = y; r < y + rh; r++) {
			int row = (h - 1 - r) * w + x;
			for (int i = row; i < row + rw; i++) {
				int p = little ? captured[i] : Integer.reverseBytes( captured[i] );
				raw[at++] = (byte)p;
				raw[at++] = (byte)(p >> 8);
				raw[at++] = (byte)(p >> 16);
				raw[at++] = (byte)(p >> 24);
			}
		}
		out.begin( Msg.UI_FRAME ).i16( w ).i16( h ).i16( x ).i16( y ).i16( rw ).i16( rh );
		int encoding = out.size;
		out.u8( 1 ).i32( at );
		out.reserve( Lz4.maxSize( at ) );
		int end = lz4.compress( raw, at, out.data, out.size );
		if (end - out.size < at) {
			out.size = end;
		} else {
			out.data[encoding] = 0;
			out.bytes( raw, 0, at );
		}
		out.end();
	}
}
