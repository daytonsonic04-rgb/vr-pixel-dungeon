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

import com.badlogic.gdx.Application;
import com.badlogic.gdx.ApplicationListener;
import com.badlogic.gdx.ApplicationLogger;
import com.badlogic.gdx.Audio;
import com.badlogic.gdx.Files;
import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.Graphics;
import com.badlogic.gdx.Input;
import com.badlogic.gdx.LifecycleListener;
import com.badlogic.gdx.Net;
import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.graphics.Cubemap;
import com.badlogic.gdx.graphics.Mesh;
import com.badlogic.gdx.graphics.Texture;
import com.badlogic.gdx.graphics.TextureArray;
import com.badlogic.gdx.graphics.glutils.FrameBuffer;
import com.badlogic.gdx.graphics.glutils.ShaderProgram;
import com.badlogic.gdx.utils.Clipboard;

import java.io.PrintWriter;
import java.io.StringWriter;
import java.util.ArrayList;
import java.util.HashMap;

/**
 * A libGDX application without an Activity or a view. It owns the game thread, on which everything of the game runs,
 * and drives the same life cycle as libGDX's AndroidGraphics. Nothing in here touches an Android class, so that all of
 * it can be tested in a plain JVM; {@link Platform} supplies the rest.
 *
 * Whatever goes wrong on the game thread, or on any thread the game starts, ends the game only. It is logged and kept
 * for {@link #lastError()}, and never reaches the default handler that would kill the process Unity runs in.
 */
class HostApplication implements Application {

	static final int FPS = 60;

	/** order matters: everything from STOPPED on has ended */
	enum State { STARTING, RUNNING, PAUSED, STOPPED, CRASHED }

	/** what differs between the headset and a test */
	interface Platform {
		/** called first on the game thread */
		void loadNatives();
		GlSurface createSurface();
		Files files();
		Net net();
		Clipboard clipboard();
		Preferences preferences( String name );
		ApplicationLogger logger();
		int apiVersion();
		/** called on the game thread once GL and all of Gdx except audio are ready. Must leave an audio in app.setAudio */
		ApplicationListener createGame( HostApplication app );
		/** the game is disposed of, but the GL context is still current */
		void gameDisposed();
	}

	private final Platform platform;
	private final GlSurface surface;
	private final HostGraphics graphics;
	private final HostInput input = new HostInput();
	private final Files files;
	private final Net net;
	private final Clipboard clipboard;
	private volatile Audio audio;

	private ApplicationLogger logger;
	private int logLevel = LOG_INFO;

	private final HashMap<String, Preferences> preferences = new HashMap<>();
	private final ArrayList<LifecycleListener> lifecycleListeners = new ArrayList<>();
	private ArrayList<Runnable> runnables = new ArrayList<>();
	private ArrayList<Runnable> executing = new ArrayList<>();

	private final Object lock = new Object();
	//all guarded by lock
	private State state = State.STARTING;
	private boolean wantPaused;
	private boolean wantStop;
	private Throwable fatal;
	private String lastError = "";

	private final Thread thread;
	private ApplicationListener listener;
	private boolean listenerPaused;

	HostApplication( Platform platform, int width, int height, float density ) {
		this.platform = platform;
		logger = platform.logger();
		files = platform.files();
		net = platform.net();
		clipboard = platform.clipboard();
		surface = platform.createSurface();
		graphics = new HostGraphics( this, surface, width, height, density );

		//threads started by the game (actors, level loading, the bridge) inherit this group and so its handler
		ThreadGroup group = new ThreadGroup( "SPDVR" ) {
			@Override
			public void uncaughtException( Thread t, Throwable e ) {
				threadCrashed( t, e );
			}
		};
		thread = new Thread( group, this::threadMain, "SPDVR Game", 4 * 1024 * 1024 );
	}

	void start() {
		thread.start();
	}

	// *** control, callable from any thread ***

	State state() {
		synchronized (lock) {
			return state;
		}
	}

	String lastError() {
		synchronized (lock) {
			return lastError;
		}
	}

	boolean isGameThread() {
		return Thread.currentThread() == thread;
	}

	/** Asks for a pause, which saves the game. Waits for that at most the given time, returns true if it is done. */
	boolean pause( long timeoutMs ) {
		synchronized (lock) {
			wantPaused = true;
			lock.notifyAll();
			//there is nothing to save before the first frame, and the thread cannot wait for itself
			if (state == State.STARTING || isGameThread()) return state != State.RUNNING;
			return waitWhileRunning( timeoutMs );
		}
	}

	private boolean waitWhileRunning( long timeoutMs ) {
		long end = System.nanoTime() + timeoutMs * 1_000_000L;
		boolean interrupted = false;
		while (state == State.RUNNING) {
			long left = (end - System.nanoTime()) / 1_000_000L;
			if (left <= 0) break;
			try {
				lock.wait( left );
			} catch (InterruptedException e) {
				interrupted = true;
				break;
			}
		}
		if (interrupted) Thread.currentThread().interrupt();
		return state != State.RUNNING;
	}

	void resume() {
		synchronized (lock) {
			wantPaused = false;
			lock.notifyAll();
		}
	}

	/** Saves, disposes of the game and ends the thread. Returns true if it ended in time. */
	boolean stop( long timeoutMs ) {
		exit();
		if (isGameThread()) return false;
		try {
			thread.join( Math.max( 1, timeoutMs ) );
		} catch (InterruptedException e) {
			Thread.currentThread().interrupt();
		}
		return !thread.isAlive();
	}

	@Override
	public void exit() {
		synchronized (lock) {
			wantStop = true;
			lock.notifyAll();
		}
	}

	// *** the game thread ***

	private void threadMain() {
		try {
			startUp();
			loop();
			shutDown();
			finish( State.STOPPED, null );
		} catch (Throwable t) {
			synchronized (lock) {
				//if another thread failed first then this is likely a consequence of it
				if (fatal != null && fatal != t) {
					if (fatal.getSuppressed().length == 0) fatal.addSuppressed( t );
					t = fatal;
				}
				rememberError( Thread.currentThread(), t );
			}
			//the game is in an unknown state, so it is not saved: as in the original, the last save counts
			listenerPaused = true;
			try {
				shutDown();
			} catch (Throwable t2) {
				safeLog( "clean-up after a crash failed too", t2 );
			}
			finish( State.CRASHED, t );
		}
	}

	private void startUp() {
		platform.loadNatives();
		surface.create( graphics.getWidth(), graphics.getHeight() );

		Gdx.app = this;
		Gdx.input = input;
		Gdx.files = files;
		Gdx.net = net;
		graphics.contextCreated();
		logContext();

		listener = platform.createGame( this );
		if (audio == null) throw new IllegalStateException( "no Audio was set" );

		listener.create();
		listener.resize( graphics.getWidth(), graphics.getHeight() );
		synchronized (lock) {
			state = State.RUNNING;
			lock.notifyAll();
		}
		log( "SPDVR", "game started" );
	}

	private void loop() throws Throwable {
		FramePacer pacer = new FramePacer( FPS, FramePacer.SYSTEM );

		while (true) {

			boolean pauseNow;
			boolean resumeNow;
			synchronized (lock) {
				if (fatal != null) throw fatal;
				if (wantStop) return;
				pauseNow = wantPaused && !listenerPaused;
				resumeNow = !wantPaused && listenerPaused;
				if (listenerPaused && !resumeNow) {
					waitForChange();
					continue;
				}
			}

			if (pauseNow) {
				pauseGame();
				setPaused( true );
				continue;
			}
			if (resumeNow) {
				resumeGame();
				setPaused( false );
				pacer.reset();
			}

			if (graphics.applyResize()) {
				listener.resize( graphics.getWidth(), graphics.getHeight() );
			}

			graphics.beginFrame();
			runRunnables();
			listener.render();

			if (!surface.endFrame()) {
				recreateContext();
			}
			//an interrupt must not turn the loop into a busy one
			Thread.interrupted();
			pacer.await();
		}
	}

	private void waitForChange() {
		try {
			lock.wait();
		} catch (InterruptedException e) {
			//just check again
		}
	}

	private void setPaused( boolean paused ) {
		synchronized (lock) {
			state = paused ? State.PAUSED : State.RUNNING;
			lock.notifyAll();
		}
	}

	private void runRunnables() {
		synchronized (this) {
			if (runnables.isEmpty()) return;
			ArrayList<Runnable> swap = executing;
			executing = runnables;
			runnables = swap;
		}
		for (int i = 0; i < executing.size(); i++) {
			executing.get( i ).run();
		}
		executing.clear();
	}

	private void pauseGame() {
		listenerPaused = true;
		for (LifecycleListener l : lifecycleSnapshot()) l.pause();
		//saves the game, and deletes the shaders, so this needs the GL context
		listener.pause();
		log( "SPDVR", "paused" );
	}

	private void resumeGame() {
		if (!surface.resume()) {
			recreateContext();
		}
		listenerPaused = false;
		graphics.skipNextDelta();
		for (LifecycleListener l : lifecycleSnapshot()) l.resume();
		listener.resume();
		log( "SPDVR", "resumed" );
	}

	/** for a lost GL context, the same steps as libGDX takes when Android hands it a new surface */
	private void recreateContext() {
		log( "SPDVR", "the GL context was lost, making a new one" );
		surface.destroy();
		surface.create( graphics.getWidth(), graphics.getHeight() );
		graphics.contextCreated();
		Mesh.invalidateAllMeshes( this );
		Texture.invalidateAllTextures( this );
		Cubemap.invalidateAllCubemaps( this );
		TextureArray.invalidateAllTextureArrays( this );
		ShaderProgram.invalidateAllShaderPrograms( this );
		FrameBuffer.invalidateAllFrameBuffers( this );
		//the game sees that getGLVersion() is another object, and reloads its own textures and buffers
		listener.resize( graphics.getWidth(), graphics.getHeight() );
	}

	private void shutDown() {
		RuntimeException failure = null;
		try {
			if (listener != null) {
				if (!listenerPaused) pauseGame();
				for (LifecycleListener l : lifecycleSnapshot()) l.dispose();
				listener.dispose();
			}
		} catch (RuntimeException e) {
			failure = e;
		}
		listener = null;
		try {
			if (audio != null) audio.dispose();
			platform.gameDisposed();
			Mesh.clearAllMeshes( this );
			Texture.clearAllTextures( this );
			Cubemap.clearAllCubemaps( this );
			TextureArray.clearAllTextureArrays( this );
			ShaderProgram.clearAllShaderPrograms( this );
			FrameBuffer.clearAllFrameBuffers( this );
		} catch (RuntimeException e) {
			if (failure == null) failure = e;
		} finally {
			surface.destroy();
		}
		if (failure != null) throw failure;
	}

	private void finish( State end, Throwable error ) {
		safeLog( end == State.CRASHED ? "the game crashed" : "the game ended", error );
		synchronized (lock) {
			state = end;
			lock.notifyAll();
		}
	}

	/** an uncaught exception on a thread that the game started */
	private void threadCrashed( Thread t, Throwable e ) {
		//thrown to stop a thread, not a fault
		if (e instanceof ThreadDeath) return;
		safeLog( "uncaught exception on thread " + t.getName(), e );
		synchronized (lock) {
			if (state == State.STOPPED || state == State.CRASHED) return;
			rememberError( t, e );
			if (fatal == null) fatal = e;
			lock.notifyAll();
		}
	}

	/** call with the lock held */
	private void rememberError( Thread t, Throwable e ) {
		if (!lastError.isEmpty()) return;
		try {
			StringWriter text = new StringWriter();
			text.append( "Thread \"" ).append( t.getName() ).append( "\": " );
			e.printStackTrace( new PrintWriter( text, true ) );
			lastError = text.toString();
		} catch (Throwable worse) {
			//most likely out of memory
			lastError = e.getClass().getName();
		}
	}

	private void safeLog( String message, Throwable t ) {
		try {
			if (t != null) logger.error( "SPDVR", message, t );
			else logger.log( "SPDVR", message );
		} catch (Throwable ignored) {
			//reporting must never be what breaks the process
		}
	}

	private void logContext() {
		log( "SPDVR", "GL version " + graphics.getGLVersion().getDebugVersionString()
				+ ", surface " + graphics.getWidth() + "x" + graphics.getHeight()
				+ ", density " + graphics.getDensity() );
	}

	private LifecycleListener[] lifecycleSnapshot() {
		synchronized (lifecycleListeners) {
			return lifecycleListeners.toArray( new LifecycleListener[0] );
		}
	}

	// *** com.badlogic.gdx.Application ***

	void setAudio( Audio audio ) {
		this.audio = audio;
		Gdx.audio = audio;
	}

	@Override public ApplicationListener getApplicationListener() { return listener; }
	@Override public Graphics getGraphics() { return graphics; }
	@Override public Audio getAudio() { return audio; }
	@Override public Input getInput() { return input; }
	@Override public Files getFiles() { return files; }
	@Override public Net getNet() { return net; }
	@Override public Clipboard getClipboard() { return clipboard; }
	@Override public ApplicationType getType() { return ApplicationType.Android; }
	@Override public int getVersion() { return platform.apiVersion(); }

	@Override
	public long getJavaHeap() {
		return Runtime.getRuntime().totalMemory() - Runtime.getRuntime().freeMemory();
	}

	@Override public long getNativeHeap() { return getJavaHeap(); }

	@Override
	public Preferences getPreferences( String name ) {
		synchronized (preferences) {
			Preferences prefs = preferences.get( name );
			if (prefs == null) {
				prefs = platform.preferences( name );
				preferences.put( name, prefs );
			}
			return prefs;
		}
	}

	@Override
	public void postRunnable( Runnable runnable ) {
		synchronized (this) {
			runnables.add( runnable );
		}
	}

	@Override
	public void addLifecycleListener( LifecycleListener listener ) {
		synchronized (lifecycleListeners) {
			lifecycleListeners.add( listener );
		}
	}

	@Override
	public void removeLifecycleListener( LifecycleListener listener ) {
		synchronized (lifecycleListeners) {
			lifecycleListeners.remove( listener );
		}
	}

	@Override public void setLogLevel( int logLevel ) { this.logLevel = logLevel; }
	@Override public int getLogLevel() { return logLevel; }
	@Override public void setApplicationLogger( ApplicationLogger applicationLogger ) { logger = applicationLogger; }
	@Override public ApplicationLogger getApplicationLogger() { return logger; }

	@Override
	public void debug( String tag, String message ) {
		if (logLevel >= LOG_DEBUG) logger.debug( tag, message );
	}

	@Override
	public void debug( String tag, String message, Throwable exception ) {
		if (logLevel >= LOG_DEBUG) logger.debug( tag, message, exception );
	}

	@Override
	public void log( String tag, String message ) {
		if (logLevel >= LOG_INFO) logger.log( tag, message );
	}

	@Override
	public void log( String tag, String message, Throwable exception ) {
		if (logLevel >= LOG_INFO) logger.log( tag, message, exception );
	}

	@Override
	public void error( String tag, String message ) {
		if (logLevel >= LOG_ERROR) logger.error( tag, message );
	}

	@Override
	public void error( String tag, String message, Throwable exception ) {
		if (logLevel >= LOG_ERROR) logger.error( tag, message, exception );
	}
}
