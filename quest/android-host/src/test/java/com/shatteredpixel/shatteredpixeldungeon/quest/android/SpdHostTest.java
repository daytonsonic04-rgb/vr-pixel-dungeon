/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest.android;

import android.app.Activity;
import android.content.ComponentName;
import android.content.Context;
import android.content.Intent;
import android.opengl.EGL14;
import android.opengl.EGLConfig;
import android.opengl.EGLDisplay;
import android.opengl.GLES20;

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.g2d.freetype.FreeType;
import com.badlogic.gdx.utils.GdxNativesLoader;
import com.badlogic.gdx.utils.Os;
import com.badlogic.gdx.utils.SharedLibraryLoader;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.watabou.input.KeyEvent;
import com.watabou.noosa.Game;
import com.watabou.utils.FileUtils;

import org.junit.After;
import org.junit.Before;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.Robolectric;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.Shadows;
import org.robolectric.android.controller.ActivityController;
import org.robolectric.annotation.Config;
import org.robolectric.annotation.Implementation;
import org.robolectric.annotation.Implements;
import org.robolectric.shadows.ShadowEGL14;
import org.robolectric.shadows.ShadowGLES20;

import java.io.File;
import java.lang.reflect.Field;
import java.nio.IntBuffer;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertTrue;

/**
 * SpdHost as Unity calls it, on the framework code of Android 12L (API 32) with the packed assets: real AssetManager,
 * SharedPreferences, org.json and files, but EGL and GL are pretended by Robolectric.
 */
@RunWith(RobolectricTestRunner.class)
@Config(sdk = 32, shadows = { SpdHostTest.Egl.class, SpdHostTest.Gles.class })
public class SpdHostTest {

	@Implements(EGL14.class)
	public static class Egl extends ShadowEGL14 {
		@Implementation
		protected static boolean eglBindAPI( int api ) {
			return api == EGL14.EGL_OPENGL_ES_API;
		}

		@Implementation
		protected static boolean eglGetConfigAttrib( EGLDisplay d, EGLConfig c, int attribute, int[] value, int offset ) {
			value[offset] = 8;
			return true;
		}
	}

	@Implements(GLES20.class)
	public static class Gles extends ShadowGLES20 {
		@Implementation
		protected static String glGetString( int name ) {
			return name == GLES20.GL_VERSION ? "OpenGL ES 3.2 pretended" : "";
		}

		@Implementation
		protected static void glGetShaderiv( int shader, int name, IntBuffer out ) {
			out.put( out.position(), name == GLES20.GL_COMPILE_STATUS ? 1 : 0 );
		}

		@Implementation
		protected static void glGetProgramiv( int program, int name, IntBuffer out ) {
			out.put( out.position(), name == GLES20.GL_LINK_STATUS ? 1 : 0 );
		}
	}

	private ActivityController<Activity> controller;

	@Before
	public void setUp() throws Exception {
		//as in a new process
		Field app = SpdHost.class.getDeclaredField( "app" );
		app.setAccessible( true );
		app.set( null, null );
		Field watching = SpdHost.class.getDeclaredField( "watching" );
		watching.setAccessible( true );
		watching.set( null, false );
		Field startError = SpdHost.class.getDeclaredField( "startError" );
		startError.setAccessible( true );
		startError.set( null, "" );

		//this machine's own ones; SpdHost then finds them loaded already
		if (SharedLibraryLoader.os != Os.Android) {
			String name = System.getProperty( "os.name" );
			SharedLibraryLoader.os = name.contains( "Mac" ) ? Os.MacOsX : name.contains( "Windows" ) ? Os.Windows : Os.Linux;
			GdxNativesLoader.load();
			FreeType.initFreeType();
			SharedLibraryLoader.os = Os.Android;
		}
		controller = Robolectric.buildActivity( Activity.class ).setup();
	}

	@After
	public void stop() {
		SpdHost.stop();
	}

	private interface Condition { boolean met(); }

	private static void waitUntil( String what, Condition condition ) throws Exception {
		long end = System.nanoTime() + 60_000_000_000L;
		while (!condition.met()) {
			if (SpdHost.status().equals( "crashed" )) throw new AssertionError( SpdHost.lastError() );
			if (System.nanoTime() > end) throw new AssertionError( "timed out waiting for " + what + "\n" + SpdHost.info() );
			Thread.sleep( 10 );
		}
	}

	private void start() throws Exception {
		SpdHost.start( controller.get(), 0, "token", 1280, 800, true );
		waitUntil( "the game", () -> SpdHost.status().equals( "running" ) && Game.scene() != null );
	}

	@Test
	public void playsSavesAndEnds() throws Exception {
		assertEquals( "stopped", SpdHost.status() );
		assertEquals( "", SpdHost.lastError() );
		start();
		assertEquals( BuildConfig.GAME_VERSION, Game.version );
		assertEquals( 32, Gdx.app.getVersion() );

		//assets as they are in the aar: every one the game lists can be opened
		assertTrue( Gdx.files.internal( "messages/misc/misc.properties" ).exists() );
		assertTrue( Gdx.files.internal( "sprites" ).isDirectory() );

		Gdx.app.postRunnable( () -> {
			GamesInProgress.curSlot = 1;
			GamesInProgress.selectedClass = HeroClass.MAGE;
			Dungeon.hero = null;
			Dungeon.daily = Dungeon.dailyReplay = false;
			Dungeon.initSeed();
			InterlevelScene.mode = InterlevelScene.Mode.DESCEND;
			Game.switchScene( InterlevelScene.class );
		} );
		waitUntil( "the level", () -> {
			Gdx.app.postRunnable( () -> {
				if (Game.scene() instanceof InterlevelScene) {
					KeyEvent.addKeyEvent( new KeyEvent( com.badlogic.gdx.Input.Keys.F12, true ) );
					KeyEvent.addKeyEvent( new KeyEvent( com.badlogic.gdx.Input.Keys.F12, false ) );
				}
			} );
			return Game.scene() instanceof GameScene;
		} );

		//Android pauses the Activity, and nobody else says a word
		controller.pause();
		assertEquals( "paused", SpdHost.status() );
		File saves = new File( controller.get().getFilesDir(), AndroidPlatform.SAVE_FOLDER );
		assertTrue( new File( saves, "game1/game.dat" ).length() > 0 );
		//written and read by Android's own org.json
		assertEquals( HeroClass.MAGE, GamesInProgress.check( 1 ).heroClass );
		assertNotNull( FileUtils.bundleFromFile( "game1/game.dat" ) );

		controller.resume();
		waitUntil( "a running game", () -> SpdHost.status().equals( "running" ) );
		//as Unity does, in addition
		SpdHost.resume();
		SpdHost.pause();
		assertEquals( "paused", SpdHost.status() );
		SpdHost.resume();

		SPDSettings.brightness( 1 );
		assertTrue( controller.get().getSharedPreferences( GameLauncher.PREFERENCES, Context.MODE_PRIVATE )
				.getAll().containsValue( 1 ) );

		SpdHost.stop();
		assertEquals( "stopped", SpdHost.status() );
		assertEquals( "", SpdHost.lastError() );

		start();
		SpdHost.start( controller.get(), 0, "token", 1280, 800, true );
		assertEquals( "running", SpdHost.status() );
	}

	@Test
	public void crashIsReportedAndCanBeRestarted() throws Exception {
		start();
		Gdx.app.postRunnable( () -> { throw new IllegalStateException( "on purpose" ); } );
		long end = System.nanoTime() + 20_000_000_000L;
		while (!SpdHost.status().equals( "crashed" ) && System.nanoTime() < end) Thread.sleep( 10 );
		assertEquals( "crashed", SpdHost.status() );
		assertTrue( SpdHost.lastError().contains( "on purpose" ) );
		start();
		assertEquals( "", SpdHost.lastError() );
	}

	@Test
	public void badCallsNeverThrow() {
		SpdHost.start( null, 0, null, -5, 0, false );
		assertEquals( "crashed", SpdHost.status() );
		assertFalse( SpdHost.lastError().isEmpty() );
		SpdHost.pause();
		SpdHost.resume();
		SpdHost.stop();
	}

	@Test
	public void opensLinksInTheBrowser() throws Exception {
		start();
		Shadows.shadowOf( controller.get().getPackageManager() ).addActivityIfNotPresent( new ComponentName( "x", "x.y" ) );
		assertTrue( Gdx.net.openURI( "https://shatteredpixel.com" ) );
		Intent intent = Shadows.shadowOf( controller.get().getApplication() ).getNextStartedActivity();
		assertEquals( "https://shatteredpixel.com", intent.getDataString() );
	}
}
