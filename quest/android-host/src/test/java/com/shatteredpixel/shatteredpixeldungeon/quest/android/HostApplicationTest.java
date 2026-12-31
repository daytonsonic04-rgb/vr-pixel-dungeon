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

import com.badlogic.gdx.ApplicationAdapter;
import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.LifecycleListener;

import org.junit.After;
import org.junit.Before;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.util.List;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.CountDownLatch;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.atomic.AtomicInteger;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertNotSame;
import static org.junit.Assert.assertTrue;

/** The life cycle, with a small listener instead of the game. */
public class HostApplicationTest {

	@Rule public TemporaryFolder temp = new TemporaryFolder();

	private final List<String> calls = new CopyOnWriteArrayList<>();
	private final List<Throwable> reachedDefaultHandler = new CopyOnWriteArrayList<>();
	private Thread.UncaughtExceptionHandler previous;
	private TestPlatform platform;
	private HostApplication app;

	private class Recorder extends ApplicationAdapter {
		private boolean rendered;
		@Override public void create() { calls.add( "create" ); }
		@Override public void resize( int w, int h ) { calls.add( "resize " + w + "x" + h ); }
		@Override public void pause() { calls.add( "pause" ); }
		@Override public void resume() { calls.add( "resume" ); rendered = false; }
		@Override public void dispose() { calls.add( "dispose" ); }

		@Override
		public void render() {
			if (!rendered) calls.add( "render" );
			rendered = true;
		}
	}

	@Before
	public void setUp() {
		previous = Thread.getDefaultUncaughtExceptionHandler();
		//on Android this handler is the one that kills the process
		Thread.setDefaultUncaughtExceptionHandler( ( t, e ) -> reachedDefaultHandler.add( e ) );
		platform = new TestPlatform( temp.getRoot() );
		platform.game = a -> {
			a.setAudio( new SilentAudio() );
			return new Recorder();
		};
		platform.disposed = () -> calls.add( "disposed" );
		app = new HostApplication( platform, 640, 400, 0 );
	}

	@After
	public void tearDown() {
		app.stop( 5000 );
		Thread.setDefaultUncaughtExceptionHandler( previous );
		assertEquals( List.of(), reachedDefaultHandler );
	}

	private void startAndWait() throws Exception {
		app.start();
		waitFor( HostApplication.State.RUNNING );
		onGameThread( () -> { } );
	}

	private void waitFor( HostApplication.State state ) throws Exception {
		long end = System.nanoTime() + 10_000_000_000L;
		while (app.state() != state) {
			if (System.nanoTime() > end) throw new AssertionError( "still " + app.state() + "\n" + app.lastError() );
			Thread.sleep( 2 );
		}
	}

	private void onGameThread( Runnable r ) throws Exception {
		CountDownLatch done = new CountDownLatch( 1 );
		app.postRunnable( () -> { r.run(); done.countDown(); } );
		assertTrue( done.await( 10, TimeUnit.SECONDS ) );
		//and the frame it was part of
		Thread.sleep( 40 );
	}

	@Test
	public void fullLifeCycleInOrder() throws Exception {
		startAndWait();
		assertTrue( app.pause( 5000 ) );
		assertEquals( HostApplication.State.PAUSED, app.state() );
		assertTrue( app.pause( 5000 ) );
		app.resume();
		app.resume();
		waitFor( HostApplication.State.RUNNING );
		onGameThread( () -> { } );
		assertTrue( app.stop( 5000 ) );
		assertEquals( HostApplication.State.STOPPED, app.state() );
		assertEquals( List.of( "create", "resize 640x400", "render", "pause", "resume", "render", "pause", "dispose",
				"disposed" ), calls );
		assertEquals( "", app.lastError() );
		assertFalse( platform.gl.current );
	}

	@Test
	public void stopWhilePausedDoesNotSaveTwice() throws Exception {
		startAndWait();
		app.pause( 5000 );
		assertTrue( app.stop( 5000 ) );
		assertEquals( List.of( "create", "resize 640x400", "render", "pause", "dispose", "disposed" ), calls );
	}

	@Test
	public void nothingRunsWhilePaused() throws Exception {
		startAndWait();
		app.pause( 5000 );
		AtomicInteger ran = new AtomicInteger();
		app.postRunnable( ran::incrementAndGet );
		long frame = app.getGraphics().getFrameId();
		Thread.sleep( 150 );
		assertEquals( 0, ran.get() );
		assertEquals( frame, app.getGraphics().getFrameId() );
		app.resume();
		onGameThread( () -> { } );
		assertEquals( 1, ran.get() );
	}

	@Test
	public void timeDoesNotJumpOverAPause() throws Exception {
		startAndWait();
		app.pause( 5000 );
		Thread.sleep( 300 );
		float[] max = new float[1];
		app.postRunnable( () -> max[0] = Gdx.graphics.getDeltaTime() );
		app.resume();
		onGameThread( () -> { } );
		assertTrue( "delta " + max[0], max[0] < 0.1f );
	}

	@Test
	public void frameRateIsCapped() throws Exception {
		startAndWait();
		long first = app.getGraphics().getFrameId();
		Thread.sleep( 1000 );
		long frames = app.getGraphics().getFrameId() - first;
		assertTrue( frames + " frames in a second", frames >= 40 && frames <= 64 );
	}

	@Test
	public void resizesBetweenFrames() throws Exception {
		startAndWait();
		onGameThread( () -> Gdx.graphics.setWindowedMode( 1000, 600 ) );
		onGameThread( () -> { } );
		assertEquals( 1000, platform.gl.width );
		assertEquals( 600, app.getGraphics().getHeight() );
		assertTrue( calls.contains( "resize 1000x600" ) );
		assertFalse( app.getGraphics().setWindowedMode( 0, 100 ) );
		assertEquals( 1, platform.gl.contexts.get() );
	}

	@Test
	public void lostContextIsReplaced() throws Exception {
		startAndWait();
		Object version = app.getGraphics().getGLVersion();
		platform.gl.loseContext = true;
		onGameThread( () -> { } );
		onGameThread( () -> { } );
		assertEquals( 2, platform.gl.contexts.get() );
		assertNotSame( version, app.getGraphics().getGLVersion() );
		assertEquals( 2, calls.stream().filter( "resize 640x400"::equals ).count() );
		assertEquals( HostApplication.State.RUNNING, app.state() );
	}

	@Test
	public void crashOnTheGameThreadIsContained() throws Exception {
		startAndWait();
		app.postRunnable( () -> { throw new IllegalStateException( "on purpose" ); } );
		waitFor( HostApplication.State.CRASHED );
		assertTrue( app.lastError(), app.lastError().contains( "IllegalStateException: on purpose" ) );
		//cleaned up, but not saved
		assertTrue( calls.contains( "dispose" ) );
		assertFalse( calls.contains( "pause" ) );
		assertFalse( platform.gl.current );
	}

	@Test
	public void errorsAreContainedToo() throws Exception {
		startAndWait();
		app.postRunnable( this::recurse );
		waitFor( HostApplication.State.CRASHED );
		assertTrue( app.lastError().contains( "StackOverflowError" ) );
	}

	private void recurse() {
		recurse();
	}

	@Test
	public void crashOnAThreadOfTheGameIsContained() throws Exception {
		startAndWait();
		onGameThread( () -> {
			Thread t = new Thread( () -> { throw new IllegalStateException( "on purpose" ); }, "SHPD Actor Thread" );
			t.start();
		} );
		waitFor( HostApplication.State.CRASHED );
		assertTrue( app.lastError(), app.lastError().startsWith( "Thread \"SHPD Actor Thread\"" ) );
	}

	@Test
	public void crashWhilePausedIsNoticed() throws Exception {
		CountDownLatch go = new CountDownLatch( 1 );
		startAndWait();
		onGameThread( () -> new Thread( () -> {
			try { go.await(); } catch (InterruptedException ignored) { }
			throw new IllegalStateException( "on purpose" );
		} ).start() );
		app.pause( 5000 );
		go.countDown();
		waitFor( HostApplication.State.CRASHED );
	}

	@Test
	public void failingStartIsReported() throws Exception {
		platform.game = a -> { throw new UnsatisfiedLinkError( "no gdx" ); };
		app.start();
		waitFor( HostApplication.State.CRASHED );
		assertTrue( app.lastError().contains( "no gdx" ) );
	}

	@Test
	public void lifecycleListenersAreCalled() throws Exception {
		startAndWait();
		app.addLifecycleListener( new LifecycleListener() {
			@Override public void pause() { calls.add( "l.pause" ); }
			@Override public void resume() { calls.add( "l.resume" ); }
			@Override public void dispose() { calls.add( "l.dispose" ); app.removeLifecycleListener( this ); }
		} );
		app.pause( 5000 );
		app.stop( 5000 );
		assertTrue( calls.indexOf( "l.pause" ) < calls.indexOf( "pause" ) );
		assertTrue( calls.indexOf( "l.dispose" ) < calls.indexOf( "dispose" ) );
	}

	@Test
	public void gameThreadCanPauseAndStopItself() throws Exception {
		startAndWait();
		onGameThread( () -> app.pause( 5000 ) );
		waitFor( HostApplication.State.PAUSED );
		app.resume();
		waitFor( HostApplication.State.RUNNING );
		onGameThread( () -> Gdx.app.exit() );
		waitFor( HostApplication.State.STOPPED );
	}
}
