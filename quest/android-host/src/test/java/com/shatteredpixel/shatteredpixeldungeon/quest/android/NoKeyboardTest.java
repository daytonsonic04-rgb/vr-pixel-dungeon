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

import com.badlogic.gdx.Input;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDAction;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.ui.Button;
import com.shatteredpixel.shatteredpixeldungeon.ui.RenderedTextBlock;
import com.shatteredpixel.shatteredpixeldungeon.ui.Tooltip;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndJournal;
import com.watabou.input.GameAction;
import com.watabou.input.KeyEvent;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.QuestNoosa;
import com.watabou.utils.Point;

import org.junit.After;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.io.IOException;
import java.io.InputStream;
import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.net.InetAddress;
import java.net.Socket;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.List;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertTrue;

/**
 * There is no keyboard on the headset, so nothing may name its keys, and the actions of the client work without them.
 *
 * FAILS IF: hovering the journal, inventory, wait or search button over the bridge shows no tooltip, or one with a key in
 * brackets or "None", in the first start or in a second one of the same process; or the actions "journal" and "back",
 * pressed and released over the bridge, do not open and close the journal; or keybinds.dat is written.
 */
public class NoKeyboardTest {

	@Rule public TemporaryFolder temp = new TemporaryFolder();

	private TestPlatform platform;
	private HostApplication app;
	private GameLauncher launcher;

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

	private void frames( int n ) throws Exception {
		long until = app.getGraphics().getFrameId() + n;
		waitUntil( n + " frames", () -> app.getGraphics().getFrameId() >= until );
	}

	private void enterLevel() throws Exception {
		platform = new TestPlatform( temp.getRoot() );
		launcher = new GameLauncher( 0, "test", true );
		platform.game = a -> launcher.create( a, () -> false, new BackupFolder( "", temp.getRoot() ) );
		platform.disposed = launcher::gameDisposed;
		app = new HostApplication( platform, 1280, 800, 0 );
		app.start();
		waitUntil( "a scene", () -> Game.instance != null && app.state() == HostApplication.State.RUNNING && Game.scene() != null );
		onGameThread( () -> {
			//or the toolbar is hidden
			SPDSettings.intro( false );
			GamesInProgress.curSlot = 1;
			GamesInProgress.selectedClass = HeroClass.WARRIOR;
			Dungeon.hero = null;
			Dungeon.daily = Dungeon.dailyReplay = false;
			Dungeon.initSeed();
			InterlevelScene.mode = InterlevelScene.Mode.DESCEND;
			Game.switchScene( InterlevelScene.class );
		} );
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

	/** says what the real client says, and throws away what it is told */
	private static class Client implements AutoCloseable {
		final Socket socket;

		Client( int port ) throws IOException {
			socket = new Socket( InetAddress.getLoopbackAddress(), port );
			byte[] t = "test".getBytes( StandardCharsets.UTF_8 );
			send( 1, buffer( 4 + t.length ).putShort( (short) 1 ).putShort( (short) t.length ).put( t ) );
			Thread reader = new Thread( () -> {
				byte[] b = new byte[1 << 16];
				try {
					InputStream in = socket.getInputStream();
					while (in.read( b ) >= 0);
				} catch (IOException e) {
					//closed
				}
			} );
			reader.setDaemon( true );
			reader.start();
		}

		static ByteBuffer buffer( int size ) {
			return ByteBuffer.allocate( size ).order( ByteOrder.LITTLE_ENDIAN );
		}

		void send( int type, ByteBuffer payload ) throws IOException {
			byte[] p = payload.array();
			socket.getOutputStream().write( buffer( 5 + p.length ).putInt( 1 + p.length ).put( (byte) type ).put( p ).array() );
		}

		void hover( Point p ) throws IOException {
			send( 3, buffer( 11 ).put( (byte) 3 ).put( (byte) 0 ).put( (byte) 0 ).putFloat( p.x ).putFloat( p.y ) );
		}

		void action( String name, boolean pressed ) throws IOException {
			byte[] n = name.getBytes( StandardCharsets.UTF_8 );
			send( 5, buffer( 3 + n.length ).putShort( (short) n.length ).put( n ).put( (byte) (pressed ? 1 : 0) ) );
		}

		@Override
		public void close() throws IOException {
			socket.close();
		}
	}

	// *** what is in the scene, for the game thread ***

	private static Button button( Group g, GameAction action ) {
		for (int i = 0; i < g.length; i++) {
			Gizmo m = QuestNoosa.member( g, i );
			if (m == null || !m.exists || !m.visible) continue;
			if (m instanceof Button && ((Button) m).keyAction() == action && hoverText( (Button) m ) != null) return (Button) m;
			if (m instanceof Group) {
				Button b = button( (Group) m, action );
				if (b != null) return b;
			}
		}
		return null;
	}

	private static String hoverText( Button b ) {
		for (Class<?> c = b.getClass(); ; c = c.getSuperclass()) {
			try {
				Method m = c.getDeclaredMethod( "hoverText" );
				m.setAccessible( true );
				return (String) m.invoke( b );
			} catch (NoSuchMethodException e) {
				//Button has it at the latest
			} catch (ReflectiveOperationException e) {
				throw new AssertionError( e );
			}
		}
	}

	private static <T extends Gizmo> T top( Class<T> kind ) {
		Group scene = Game.scene();
		for (int i = scene.length - 1; i >= 0; i--) {
			Gizmo g = QuestNoosa.member( scene, i );
			if (g != null && g.exists && kind.isInstance( g )) return kind.cast( g );
		}
		return null;
	}

	private static String tooltip() {
		Tooltip tip = top( Tooltip.class );
		if (tip == null) return null;
		try {
			Field text = Tooltip.class.getDeclaredField( "text" );
			text.setAccessible( true );
			return ((RenderedTextBlock) text.get( tip )).text();
		} catch (ReflectiveOperationException e) {
			throw new AssertionError( e );
		}
	}

	// *** the test ***

	private void tooltipsNameNoKey( Client client ) throws Exception {
		for (GameAction action : new GameAction[]{ SPDAction.JOURNAL, SPDAction.INVENTORY, SPDAction.WAIT, SPDAction.EXAMINE }) {
			Point[] at = new Point[1];
			String[] expected = new String[1], shown = new String[1];
			onGameThread( () -> {
				Button b = button( Game.scene(), action );
				if (b == null) return;
				expected[0] = hoverText( b );
				at[0] = b.camera().cameraToScreen( b.centerX(), b.centerY() );
			} );
			assertTrue( "no button for " + action.name(), at[0] != null );
			client.hover( at[0] );
			long end = System.nanoTime() + 5_000_000_000L;
			while ((shown[0] == null || !shown[0].startsWith( expected[0] )) && System.nanoTime() < end) {
				frames( 2 );
				onGameThread( () -> shown[0] = tooltip() );
			}
			System.out.println( "tooltip of " + action.name() + ": " + shown[0] );
			assertTrue( "no tooltip for " + action.name() + ", but " + shown[0], shown[0] != null && shown[0].startsWith( expected[0] ) );
			assertFalse( "names a key: " + shown[0], shown[0].contains( "_(" ) || shown[0].contains( "None" ) );
		}
	}

	private void press( Client client, String action ) throws Exception {
		client.action( action, true );
		client.action( action, false );
	}

	private void actionsWork( Client client ) throws Exception {
		boolean[] open = new boolean[1];
		press( client, "journal" );
		waitUntil( "the journal", () -> { look( open ); return open[0]; } );
		press( client, "back" );
		waitUntil( "the journal to close", () -> { look( open ); return !open[0]; } );
	}

	private void look( boolean[] open ) {
		try {
			onGameThread( () -> open[0] = top( WndJournal.class ) != null );
		} catch (Exception e) {
			throw new AssertionError( e );
		}
	}

	@Test
	public void namesNoKeyAndStillObeysTheClient() throws Exception {
		//the second start finds everything static from the first
		for (int start = 0; start < 2; start++) {
			enterLevel();
			try (Client client = new Client( launcher.boundPort() )) {
				actionsWork( client );
				tooltipsNameNoKey( client );
			}
			assertTrue( "did not end\n" + app.lastError(), app.stop( 10_000 ) );
			assertEquals( app.lastError(), HostApplication.State.STOPPED, app.state() );
			assertEquals( List.of(), platform.errors );
		}
		assertFalse( "the empty map was saved", new java.io.File( temp.getRoot(), "keybinds.dat" ).exists() );
	}
}
