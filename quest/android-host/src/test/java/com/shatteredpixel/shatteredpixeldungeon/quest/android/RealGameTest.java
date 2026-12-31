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

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.Input;
import com.badlogic.gdx.audio.Music;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.messages.Languages;
import com.shatteredpixel.shatteredpixeldungeon.messages.Messages;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.NewsScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.TitleScene;
import com.watabou.input.KeyEvent;
import com.watabou.noosa.Game;
import com.watabou.noosa.Scene;
import com.watabou.utils.DeviceCompat;

import org.junit.After;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.io.BufferedInputStream;
import java.io.DataInputStream;
import java.io.File;
import java.io.IOException;
import java.net.InetAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertThrows;
import static org.junit.Assert.assertTrue;

/** The real game on the real host code; only GL and the Android services are stand-ins. */
public class RealGameTest {

	@Rule public TemporaryFolder temp = new TemporaryFolder();

	private TestPlatform platform;
	private HostApplication app;
	private GameLauncher launcher;

	private void launch() throws Exception {
		launch( 0 );
	}

	private void launch( float density ) throws Exception {
		platform = new TestPlatform( temp.getRoot() );
		launcher = new GameLauncher( 0, "test", density, true );
		platform.game = a -> launcher.create( a, () -> false, new BackupFolder( "", temp.getRoot() ) );
		platform.disposed = launcher::gameDisposed;
		app = new HostApplication( platform, 1280, 800, 0 );
		app.start();
		waitUntil( "a scene", () -> Game.instance != null && app.state() == HostApplication.State.RUNNING && Game.scene() != null );
	}

	private interface Condition { boolean met(); }

	private void waitUntil( String what, Condition condition ) throws Exception {
		long end = System.nanoTime() + 30_000_000_000L;
		while (!condition.met()) {
			if (app.state() == HostApplication.State.CRASHED) throw new AssertionError( app.lastError() );
			if (System.nanoTime() > end) throw new AssertionError( "timed out waiting for " + what + ", scene " + Game.scene() );
			Thread.sleep( 5 );
		}
	}

	private void onGameThread( Runnable r ) throws Exception {
		CountDownLatch done = new CountDownLatch( 1 );
		app.postRunnable( () -> { r.run(); done.countDown(); } );
		assertTrue( app.lastError(), done.await( 20, TimeUnit.SECONDS ) );
	}

	private void show( Class<? extends Scene> scene ) throws Exception {
		onGameThread( () -> Game.switchScene( scene ) );
		waitUntil( scene.getSimpleName(), () -> Game.scene() != null && Game.scene().getClass() == scene );
		frames( 5 );
	}

	private void frames( int n ) throws Exception {
		long until = app.getGraphics().getFrameId() + n;
		waitUntil( n + " frames", () -> app.getGraphics().getFrameId() >= until );
	}

	private void stop() {
		assertTrue( "did not end\n" + app.lastError(), app.stop( 10_000 ) );
		assertEquals( app.lastError(), HostApplication.State.STOPPED, app.state() );
		assertEquals( List.of(), new ArrayList<>( platform.gl.violations ) );
		assertEquals( List.of(), platform.errors );
	}

	private void newGame() throws Exception {
		onGameThread( () -> {
			GamesInProgress.curSlot = 1;
			GamesInProgress.selectedClass = HeroClass.WARRIOR;
			Dungeon.hero = null;
			Dungeon.daily = Dungeon.dailyReplay = false;
			Dungeon.initSeed();
			InterlevelScene.mode = InterlevelScene.Mode.DESCEND;
			Game.switchScene( InterlevelScene.class );
		} );
		enterLevel();
	}

	private void enterLevel() throws Exception {
		waitUntil( "the level", () -> {
			//a new game first shows its story, and goes on when a key is released
			app.postRunnable( () -> {
				if (Game.scene() instanceof InterlevelScene) {
					KeyEvent.addKeyEvent( new KeyEvent( Input.Keys.F12, true ) );
					KeyEvent.addKeyEvent( new KeyEvent( Input.Keys.F12, false ) );
				}
			} );
			return Game.scene() instanceof GameScene;
		} );
		frames( 30 );
	}

	@After
	public void endGame() {
		if (app != null) app.stop( 10_000 );
	}

	@Test
	public void savesOnPauseAndContinuesAfterARestart() throws Exception {
		launch();
		assertTrue( DeviceCompat.isAndroid() );
		assertEquals( 1280, Game.width );
		show( TitleScene.class );
		assertTrue( platform.gl.draws.get() > 0 );
		newGame();

		File save = new File( temp.getRoot(), "game1/game.dat" );
		assertTrue( app.pause( 10_000 ) );
		assertTrue( "no save after a pause", save.length() > 0 );
		assertTrue( new File( temp.getRoot(), "game1/depth1.dat" ).length() > 0 );

		assertTrue( save.setLastModified( 1000 ) );
		app.resume();
		waitUntil( "running", () -> app.state() == HostApplication.State.RUNNING );
		frames( 30 );
		assertTrue( Game.scene() instanceof GameScene );

		long seed = Dungeon.seed;
		int pos = Dungeon.hero.pos;
		int[] map = Dungeon.level.map.clone();
		stop();
		assertTrue( "no save when stopped", save.lastModified() > 1000 );

		//in the same process, so with everything static still in place
		launch();
		onGameThread( () -> {
			Dungeon.hero = null;
			Dungeon.level = null;
			GamesInProgress.curSlot = 1;
			InterlevelScene.mode = InterlevelScene.Mode.CONTINUE;
			Game.switchScene( InterlevelScene.class );
		} );
		enterLevel();
		assertEquals( seed, Dungeon.seed );
		assertEquals( pos, Dungeon.hero.pos );
		assertEquals( HeroClass.WARRIOR, Dungeon.hero.heroClass );
		org.junit.Assert.assertArrayEquals( map, Dungeon.level.map );
		stop();
	}

	/** the client is silent during a pause, so a track must go on where it was, and not be over by the clock */
	@Test
	public void musicStandsStillDuringAPause() throws Exception {
		launch();
		Music[] track = new Music[1];
		boolean[] over = new boolean[1];
		onGameThread( () -> {
			track[0] = Gdx.audio.newMusic( Gdx.files.internal( "music/theme_1.ogg" ) );
			track[0].setOnCompletionListener( m -> over[0] = true );
			track[0].play();
		} );
		frames( 10 );
		float before = track[0].getPosition();
		assertTrue( "the track does not play", before > 0 );
		assertTrue( app.pause( 10_000 ) );
		Thread.sleep( 1500 );
		float after = track[0].getPosition();
		assertTrue( "the track went on during the pause: " + before + " to " + after, after - before < 1 );
		app.resume();
		waitUntil( "running", () -> app.state() == HostApplication.State.RUNNING );
		float resumed = track[0].getPosition();
		assertTrue( "the pause was counted afterwards: " + before + " to " + resumed, resumed - before < 1 );
		waitUntil( "the track to go on", () -> track[0].getPosition() > resumed );
		assertTrue( track[0].isPlaying() && !over[0] );
		stop();
	}

	/**
	 * FAILS IF: Game.density is not 1.5 before a client connects, or the first scene is made a second time when the
	 * client's UiSize arrives. 1.5 is what UiSystem.Init makes of the default for the 1280 wide surface.
	 */
	@Test
	public void startsWithTheDensityOfTheClient() throws Exception {
		launch( 1.5f );
		assertEquals( 1.5f, Game.density, 0 );
		Scene first = Game.scene();
		try (Client client = new Client( launcher.boundPort(), "test" )) {
			client.send( 9, ByteBuffer.allocate( 8 ).order( ByteOrder.LITTLE_ENDIAN )
					.putShort( (short) 1280 ).putShort( (short) 800 ).putFloat( 1.5f ).array() );
			client.readUntil( 22 );
			frames( 10 );
			assertTrue( "the scene was made anew", first == Game.scene() );
			assertEquals( 1.5f, Game.density, 0 );
		}
		stop();
	}

	@Test
	public void survivesALostContextAndResizeInGame() throws Exception {
		launch();
		newGame();
		platform.gl.loseContext = true;
		waitUntil( "a new context", () -> platform.gl.contexts.get() == 2 );
		frames( 30 );
		assertTrue( Game.scene() instanceof GameScene );
		try (Client client = new Client( launcher.boundPort(), "test" )) {
			client.readUntil( 22 );
			client.send( 9, ByteBuffer.allocate( 8 ).order( ByteOrder.LITTLE_ENDIAN )
					.putShort( (short) 1600 ).putShort( (short) 1000 ).putFloat( 2f ).array() );
			waitUntil( "the new size", () -> Game.width == 1600 && Game.height == 1000 );
			client.readUntil( 15 );  //UiFrame
			frames( 30 );
			assertTrue( Game.scene() instanceof GameScene );
		}
		stop();
	}

	/** reads whole frames; the first four bytes are the length, in little endian */
	private static class Client implements AutoCloseable {
		final Socket socket;
		final DataInputStream in;
		final Map<Integer, Integer> seen = new TreeMap<>();

		Client( int port, String token ) throws IOException {
			socket = new Socket( InetAddress.getLoopbackAddress(), port );
			socket.setSoTimeout( 10_000 );
			in = new DataInputStream( new BufferedInputStream( socket.getInputStream() ) );
			byte[] t = token.getBytes( StandardCharsets.UTF_8 );
			send( 1, ByteBuffer.allocate( 4 + t.length ).order( ByteOrder.LITTLE_ENDIAN )
					.putShort( (short) 1 ).putShort( (short) t.length ).put( t ).array() );
		}

		void send( int type, byte... payload ) throws IOException {
			ByteBuffer b = ByteBuffer.allocate( 5 + payload.length ).order( ByteOrder.LITTLE_ENDIAN );
			b.putInt( 1 + payload.length ).put( (byte) type ).put( payload );
			socket.getOutputStream().write( b.array() );
		}

		void readUntil( int type ) throws IOException {
			while (true) {
				byte[] frame = new byte[Integer.reverseBytes( in.readInt() )];
				in.readFully( frame );
				seen.merge( (int) frame[0], 1, Integer::sum );
				if (frame[0] == type) return;
			}
		}

		@Override
		public void close() throws IOException {
			socket.close();
		}
	}

	@Test
	public void bridgeServesAClientAndSavesForIt() throws Exception {
		launch();
		try (Client wrong = new Client( launcher.boundPort(), "guess" )) {
			assertThrows( IOException.class, () -> wrong.readUntil( 1 ) );
		}
		newGame();
		try (Client client = new Client( launcher.boundPort(), "test" )) {
			client.readUntil( 1 );   //HelloAck
			client.readUntil( 5 );   //Level
			client.readUntil( 9 );   //Chars
			client.readUntil( 22 );  //TickEnd
			assertTrue( client.seen.toString(), client.seen.containsKey( 2 ) && client.seen.containsKey( 6 ) );

			File save = new File( temp.getRoot(), "game1/game.dat" );
			assertTrue( !save.exists() || save.setLastModified( 1000 ) );
			client.send( 8, (byte) 0 );
			waitUntil( "a save", () -> save.exists() && save.lastModified() > 1000 );
			client.send( 8, (byte) 1 );

			//the client asks to quit: the host has to come to an end by itself
			client.send( 8, (byte) 2 );
			waitUntil( "the end", () -> app.state() == HostApplication.State.STOPPED );
		}
		stop();
	}

	@Test
	public void portIsFreeAgainAfterACrash() throws Exception {
		launch();
		int port = launcher.boundPort();
		app.postRunnable( () -> { throw new IllegalStateException( "on purpose" ); } );
		long end = System.nanoTime() + 20_000_000_000L;
		while (app.state() != HostApplication.State.CRASHED && System.nanoTime() < end) Thread.sleep( 5 );
		assertEquals( HostApplication.State.CRASHED, app.state() );
		new ServerSocket( port, 1, InetAddress.getLoopbackAddress() ).close();
	}

	@Test
	public void everyLanguageGetsAFont() throws Exception {
		launch();
		for (Languages language : Languages.values()) {
			onGameThread( () -> {
				SPDSettings.language( language );
				Messages.setup( language );
				Game.platform.resetGenerators();
			} );
			show( TitleScene.class );
		}
		stop();
	}

	@Test
	public void newsWithoutAServiceIsSafe() throws Exception {
		launch();
		show( NewsScene.class );
		stop();
	}

	@Test
	public void backupFolderIsOffered() throws Exception {
		launch();
		onGameThread( () -> {
			assertEquals( null, Game.platform.getExternalDataFolder( "" ) );
			String[] name = new String[1];
			Game.platform.createExternalDataFolder( "VR Pixel Dungeon Backups", f -> name[0] = f );
			assertEquals( name[0], Game.platform.getExternalDataFolder( "" ) );
			assertFalse( name[0].isEmpty() );
		} );
		stop();
	}
}
