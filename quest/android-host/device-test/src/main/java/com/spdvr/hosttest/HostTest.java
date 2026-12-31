/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.spdvr.hosttest;

import android.app.Activity;
import android.graphics.Bitmap;
import android.opengl.GLES30;
import android.opengl.GLSurfaceView;
import android.os.Bundle;
import android.util.Log;

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.g2d.BitmapFont;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.messages.Languages;
import com.shatteredpixel.shatteredpixeldungeon.quest.android.SpdHost;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.watabou.noosa.Game;

import java.io.BufferedInputStream;
import java.io.DataInputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.net.InetAddress;
import java.net.Socket;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.Arrays;
import java.util.HashSet;
import java.util.concurrent.Callable;
import java.util.concurrent.FutureTask;
import java.util.concurrent.TimeUnit;

import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;

/**
 * Tries SpdHost on a device, next to a renderer of its own as Unity has one. Every check logs PASS or FAIL under the tag
 * SPDVRTEST, the last line is DONE. The conditions are listed in run.sh.
 */
public class HostTest extends Activity {

	private static final String TAG = "SPDVRTEST";
	private static final int PORT = 47491;
	private static final String TOKEN = "device-test";

	private GLSurfaceView view;
	private volatile int ownFrames, ownErrors;
	private volatile boolean ownPaused;

	@Override
	protected void onCreate( Bundle state ) {
		super.onCreate( state );
		view = new GLSurfaceView( this );
		view.setEGLContextClientVersion( 3 );
		view.setRenderer( new Own() );
		setContentView( view );
		String phase = getIntent().getStringExtra( "phase" );
		new Thread( () -> {
			try {
				if ("again".equals( phase )) again(); else first();
			} catch (Throwable t) {
				check( "no exception in the test", false, Log.getStackTraceString( t ) + SpdHost.lastError() );
			}
			Log.i( TAG, "DONE " + phase );
		}, "test" ).start();
	}

	@Override protected void onPause() { super.onPause(); ownPaused = true; view.onPause(); }
	@Override protected void onResume() { super.onResume(); ownPaused = false; view.onResume(); }

	/** draws a colour that changes, and looks whether that is what it gets */
	private class Own implements GLSurfaceView.Renderer {
		private final ByteBuffer pixel = ByteBuffer.allocateDirect( 4 ).order( ByteOrder.nativeOrder() );
		@Override public void onSurfaceCreated( GL10 gl, EGLConfig config ) {}
		@Override public void onSurfaceChanged( GL10 gl, int w, int h ) { GLES30.glViewport( 0, 0, w, h ); }
		@Override public void onDrawFrame( GL10 gl ) {
			int c = ownFrames % 200;
			GLES30.glClearColor( c / 255f, 0.2f, 0.4f, 1 );
			GLES30.glClear( GLES30.GL_COLOR_BUFFER_BIT );
			pixel.clear();
			GLES30.glReadPixels( 5, 5, 1, 1, GLES30.GL_RGBA, GLES30.GL_UNSIGNED_BYTE, pixel );
			if (Math.abs( (pixel.get( 0 ) & 0xFF) - c ) > 1 || GLES30.glGetError() != 0) ownErrors++;
			ownFrames++;
		}
	}

	private static void check( String name, boolean ok, String detail ) {
		Log.println( ok ? Log.INFO : Log.ERROR, TAG, (ok ? "PASS " : "FAIL ") + name + " | " + detail );
	}

	private interface Condition { boolean met() throws Exception; }

	private static boolean within( int ms, Condition c ) throws Exception {
		long end = System.nanoTime() + ms * 1_000_000L;
		while (!c.met()) {
			if (System.nanoTime() > end) return false;
			Thread.sleep( 5 );
		}
		return true;
	}

	private static String scene() { return String.valueOf( Game.scene() ); }

	private static <T> T onGame( Callable<T> c ) throws Exception {
		FutureTask<T> f = new FutureTask<>( c );
		Gdx.app.postRunnable( f );
		return f.get( 30, TimeUnit.SECONDS );
	}

	private boolean start( String name ) throws Exception {
		long t = System.nanoTime();
		SpdHost.start( this, PORT, TOKEN, 1280, 800, true );
		long returned = (System.nanoTime() - t) / 1_000_000;
		boolean ok = within( 20_000, () -> !SpdHost.status().equals( "starting" ) ) && SpdHost.status().equals( "running" );
		check( name, ok, "start() took " + returned + " ms, running after " + (System.nanoTime() - t) / 1_000_000
				+ " ms, status " + SpdHost.status() + " " + SpdHost.lastError() );
		return ok;
	}

	private void picture( String name, Client c ) throws Exception {
		int[] argb = new int[c.w * c.h];
		HashSet<Integer> colours = new HashSet<>();
		int drawn = 0;
		synchronized (c) {
			for (int i = 0; i < argb.length; i++) {
				int r = c.ui[i * 4] & 0xFF, g = c.ui[i * 4 + 1] & 0xFF, b = c.ui[i * 4 + 2] & 0xFF, a = c.ui[i * 4 + 3] & 0xFF;
				argb[i] = a << 24 | r << 16 | g << 8 | b;
				if (a > 0) drawn++;
				if (colours.size() < 5000) colours.add( argb[i] );
			}
		}
		File f = new File( getExternalFilesDir( null ), name + ".png" );
		try (FileOutputStream out = new FileOutputStream( f )) {
			Bitmap.createBitmap( argb, c.w, c.h, Bitmap.Config.ARGB_8888 ).compress( Bitmap.CompressFormat.PNG, 100, out );
		}
		check( "UI drawn: " + name, drawn > argb.length / 50 && colours.size() > 50,
				c.w + "x" + c.h + ", " + 100L * drawn / argb.length + "% not empty, " + colours.size() + " colours" );
	}

	private void speed( String name, Client c, int ms ) throws Exception {
		long f0 = Gdx.graphics.getFrameId(), t0 = System.nanoTime();
		int own = ownFrames;
		c.longestGap = 0;
		Thread.sleep( ms );
		double s = (System.nanoTime() - t0) / 1e9, fps = (Gdx.graphics.getFrameId() - f0) / s;
		check( "speed: " + name, fps >= 55, String.format( "%.1f game frames/s, longest gap between ticks %d ms, own renderer %.1f/s",
				fps, c.longestGap / 1_000_000, (ownFrames - own) / s ) );
	}

	private void first() throws Exception {
		if (!start( "starts" )) return;
		check( "GLES 3 context", Gdx.graphics.getGLVersion().getMajorVersion() == 3, Gdx.graphics.getGLVersion().getDebugVersionString() );
		check( "Android version", Gdx.app.getVersion() >= 32, "" + Gdx.app.getVersion() );

		Client c = new Client();
		check( "client connects", within( 10_000, () -> c.seen[1] > 0 && c.seen[22] > 10 ), Arrays.toString( c.seen ) );
		Thread.sleep( 3000 );
		picture( "title", c );

		String bad = onGame( () -> {
			StringBuilder missing = new StringBuilder();
			for (Languages l : Languages.values()) {
				Game.platform.setupFontGenerators( 512, false );
				BitmapFont font = Game.platform.getFont( 20, l.nativeName(), false, false );
				for (char ch : l.nativeName().toCharArray()) {
					BitmapFont.Glyph g = font.getData().getGlyph( ch );
					if (ch != ' ' && (g == null || g == font.getData().missingGlyph || g.width == 0)) missing.append( l ).append( ch ).append( ' ' );
				}
			}
			return missing.toString();
		} );
		check( "every language's name has glyphs", bad.isEmpty(), Languages.values().length + " languages, missing: " + bad );

		c.debug( "newgame WARRIOR AAA-AAA-AAA" );
		//a new game shows a story first, which waits for its button
		check( "the story", within( 30_000, () -> Game.scene() instanceof InterlevelScene ), scene() );
		Thread.sleep( 2000 );
		picture( "story", c );
		check( "a level", within( 30_000, () -> {
			if (Game.scene() instanceof GameScene) return c.seen[5] > 0 && c.seen[9] > 0 && c.seen[6] > 0;
			c.tap( 640, 662 );
			Thread.sleep( 500 );
			return false;
		} ), scene() + ", events: " + c.events );
		Thread.sleep( 2000 );
		speed( "in the dungeon", c, 10_000 );
		check( "that was the dungeon", Game.scene() instanceof GameScene && !onGame( GameScene::showingWindow ), scene() );
		picture( "dungeon", c );

		c.action( "inventory" );
		Thread.sleep( 1500 );
		check( "the inventory is open", onGame( GameScene::showingWindow ), scene() );
		speed( "with a window", c, 5000 );
		picture( "inventory", c );

		c.uiSize( 1600, 1000, 2.5f );
		check( "UI size", within( 10_000, () -> c.w == 1600 && c.h == 1000 ), c.w + "x" + c.h );

		File save = new File( getFilesDir(), "spd/game1/game.dat" );
		save.setLastModified( 1000 );
		long t = System.nanoTime();
		SpdHost.pause();
		long ms = (System.nanoTime() - t) / 1_000_000;
		check( "pause saves", SpdHost.status().equals( "paused" ) && save.length() > 0 && save.lastModified() > 1000,
				ms + " ms, " + save.length() + " bytes, " + SpdHost.status() );
		long frame = Gdx.graphics.getFrameId();
		Thread.sleep( 500 );
		check( "paused means halted", Gdx.graphics.getFrameId() <= frame + 1, "" + (Gdx.graphics.getFrameId() - frame) );
		SpdHost.resume();
		check( "resume", within( 5000, () -> SpdHost.status().equals( "running" ) && Gdx.graphics.getFrameId() > frame + 30 ), SpdHost.status() );

		//run.sh puts the headset to sleep here, as taking it off does, and wakes it again
		Log.i( TAG, "BACKGROUND" );
		check( "Android's pause", within( 10_000, () -> ownPaused && SpdHost.status().equals( "paused" ) ), SpdHost.status() );
		check( "Android's resume", within( 20_000, () -> !ownPaused && SpdHost.status().equals( "running" ) ), SpdHost.status() );
		int ticks = c.seen[22];
		check( "connection outlives the background", within( 5000, () -> c.seen[22] > ticks + 30 ), "" + (c.seen[22] - ticks) );

		Gdx.app.postRunnable( () -> { throw new IllegalStateException( "on purpose" ); } );
		check( "a crash is reported", within( 10_000, () -> SpdHost.status().equals( "crashed" ) )
				&& SpdHost.lastError().contains( "on purpose" ), SpdHost.lastError().split( "\n" )[0] );
		int own = ownFrames;
		check( "the own renderer survives it", within( 3000, () -> ownFrames > own + 30 ), "" + (ownFrames - own) );
		start( "starts again after a crash" );
		check( "own renderer's pictures", ownErrors == 0 && ownFrames > 500, ownErrors + " wrong of " + ownFrames );
		SpdHost.stop();
		check( "stop", SpdHost.status().equals( "stopped" ), SpdHost.status() );
		if (start( "starts again after a stop" )) resumeGame();
	}

	//run.sh has killed the process in between
	private void again() throws Exception {
		if (start( "starts after the process was killed" )) resumeGame();
		SpdHost.stop();
	}

	private void resumeGame() throws Exception {
		Client c = new Client();
		String found = onGame( () -> {
			GamesInProgress.Info info = GamesInProgress.check( 1 );
			if (info == null) return "no save";
			GamesInProgress.curSlot = 1;
			Dungeon.hero = null;
			InterlevelScene.mode = InterlevelScene.Mode.CONTINUE;
			Game.switchScene( InterlevelScene.class );
			return info.heroClass + ", depth " + info.depth;
		} );
		check( "the saved game loads", within( 20_000, () -> c.seen[5] > 0 && c.seen[9] > 0 ) && found.startsWith( "WARRIOR" ), found );
	}

	/** a minimal client of the bridge */
	private static class Client {
		final int[] seen = new int[256];
		final StringBuffer events = new StringBuffer();
		volatile int w, h;
		volatile long longestGap;
		byte[] ui = new byte[0];
		private final Socket socket = new Socket( InetAddress.getByName( "127.0.0.1" ), PORT );
		private final DataInputStream in = new DataInputStream( new BufferedInputStream( socket.getInputStream(), 1 << 16 ) );

		Client() throws IOException {
			socket.setTcpNoDelay( true );
			byte[] t = TOKEN.getBytes( StandardCharsets.UTF_8 );
			send( 1, buffer( 4 + t.length ).putShort( (short) 1 ).putShort( (short) t.length ).put( t ) );
			Thread r = new Thread( this::read, "client" );
			r.setDaemon( true );
			r.start();
		}

		static ByteBuffer buffer( int n ) { return ByteBuffer.allocate( n ).order( ByteOrder.LITTLE_ENDIAN ); }

		synchronized void send( int type, ByteBuffer payload ) throws IOException {
			byte[] p = payload.array();
			socket.getOutputStream().write( buffer( 5 + p.length ).putInt( 1 + p.length ).put( (byte) type ).put( p ).array() );
		}

		void debug( String s ) throws IOException {
			byte[] t = s.getBytes( StandardCharsets.UTF_8 );
			send( 100, buffer( 2 + t.length ).putShort( (short) t.length ).put( t ) );
		}

		void action( String s ) throws IOException {
			byte[] t = s.getBytes( StandardCharsets.UTF_8 );
			for (int pressed = 1; pressed >= 0; pressed--) {
				send( 5, buffer( 3 + t.length ).putShort( (short) t.length ).put( t ).put( (byte) pressed ) );
			}
		}

		void tap( float x, float y ) throws IOException {
			for (int phase = 0; phase <= 1; phase++) {
				send( 3, buffer( 11 ).put( (byte) phase ).put( (byte) 0 ).put( (byte) 0 ).putFloat( x ).putFloat( y ) );
			}
		}

		void uiSize( int w, int h, float d ) throws IOException {
			send( 9, buffer( 8 ).putShort( (short) w ).putShort( (short) h ).putFloat( d ) );
		}

		private void read() {
			long last = 0;
			try {
				while (true) {
					byte[] frame = new byte[Integer.reverseBytes( in.readInt() )];
					in.readFully( frame );
					ByteBuffer b = ByteBuffer.wrap( frame ).order( ByteOrder.LITTLE_ENDIAN );
					int type = b.get() & 0xFF;
					if (type == 15) image( b, frame );
					if (type == 18) {
						byte[] name = new byte[b.getShort()];
						b.get( name );
						int x = b.getInt();
						b.getInt();
						byte[] s = new byte[b.getShort()];
						b.get( s );
						events.append( new String( name ) ).append( ' ' ).append( x ).append( ' ' ).append( new String( s ) ).append( "; " );
					}
					if (type == 22) {
						long now = System.nanoTime();
						if (last != 0) longestGap = Math.max( longestGap, now - last );
						last = now;
					}
					seen[type]++;
				}
			} catch (IOException e) {
				Log.i( TAG, "client ended: " + e );
			} catch (RuntimeException e) {
				check( "messages can be read", false, Log.getStackTraceString( e ) );
			}
		}

		private synchronized void image( ByteBuffer b, byte[] frame ) {
			int sw = b.getShort() & 0xFFFF, sh = b.getShort() & 0xFFFF, x = b.getShort() & 0xFFFF, y = b.getShort() & 0xFFFF;
			int iw = b.getShort() & 0xFFFF, ih = b.getShort() & 0xFFFF, encoding = b.get(), size = b.getInt();
			if (sw != w || sh != h) {
				ui = new byte[sw * sh * 4];
				w = sw;
				h = sh;
			}
			byte[] raw = new byte[size];
			if (encoding == 0) b.get( raw ); else unpack( frame, b.position(), raw );
			for (int row = 0; row < ih; row++) System.arraycopy( raw, row * iw * 4, ui, ((y + row) * w + x) * 4, iw * 4 );
		}

		/** an LZ4 block */
		private static void unpack( byte[] in, int i, byte[] out ) {
			int o = 0;
			while (i < in.length) {
				int token = in[i++] & 0xFF, n = token >> 4, more;
				if (n == 15) do { more = in[i++] & 0xFF; n += more; } while (more == 255);
				System.arraycopy( in, i, out, o, n );
				i += n;
				o += n;
				if (i >= in.length) break;
				int from = o - ((in[i] & 0xFF) | (in[i + 1] & 0xFF) << 8);
				i += 2;
				n = token & 15;
				if (n == 15) do { more = in[i++] & 0xFF; n += more; } while (more == 255);
				for (n += 4; n > 0; n--) out[o++] = out[from++];
			}
			if (o != out.length) throw new IllegalStateException( "LZ4: " + o + " of " + out.length );
		}
	}
}
