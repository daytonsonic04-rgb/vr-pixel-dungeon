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
import android.app.Application;
import android.os.Bundle;
import android.util.Log;

/**
 * Runs the original game inside the process of the Unity app. All methods are static, may be called from any thread,
 * and never throw: a failure shows up in {@link #status()} and {@link #lastError()}, and in logcat under SPDVR.
 *
 * <pre>
 * var host = new AndroidJavaClass("com.shatteredpixel.shatteredpixeldungeon.quest.android.SpdHost");
 * host.CallStatic("start", activity, 47474, token, 1280, 800, 1.5f, false);
 * string s = host.CallStatic&lt;string&gt;("status");
 * </pre>
 */
public final class SpdHost {

	static final String TAG = "SPDVR";

	/** Android declares an app dead after 5 seconds without an answer */
	private static final long PAUSE_TIMEOUT = 3000;
	private static final long STOP_TIMEOUT = 4000;

	private static final Object LOCK = new Object();
	private static HostApplication app;
	private static String parameters = "";
	private static String startError = "";
	private static boolean watching;

	private SpdHost() { }

	/**
	 * Starts the game on a thread of its own and returns at once. The bridge listens on 127.0.0.1:port, so the client
	 * should retry its connection until status() is "running". Does nothing if the game already runs with the same
	 * parameters, restarts it if they differ, and starts afresh after a stop or a crash.
	 *
	 * @param token   the client must send the same in its Hello, so that no other app can connect
	 * @param w       width of the UI surface in pixels
	 * @param h       height of the UI surface in pixels
	 * @param density the one the client will send in its UiSize, or the first scene is made twice; 0 for the bridge's own
	 * @param debug   allows the bridge's debug commands
	 */
	public static void start( Activity activity, int port, String token, int w, int h, float density, boolean debug ) {
		synchronized (LOCK) {
			try {
				startError = "";
				String wanted = port + "|" + token + "|" + w + "|" + h + "|" + density + "|" + debug;
				if (alive()) {
					if (wanted.equals( parameters )) {
						app.resume();
						return;
					}
					if (!app.stop( STOP_TIMEOUT )) throw new IllegalStateException( "the previous game does not end" );
				}
				GameLauncher launcher = new GameLauncher( port, token == null ? "" : token, density, debug );
				app = new HostApplication( new AndroidPlatform( activity, launcher ), w, h, 0 );
				parameters = wanted;
				app.start();
				watch( activity );
			} catch (Throwable t) {
				startError = Log.getStackTraceString( t );
				LogcatLogger.write( Log.ERROR, "start failed\n" + startError );
			}
		}
	}

	/** The same with the bridge's own density. */
	public static void start( Activity activity, int port, String token, int w, int h, boolean debug ) {
		start( activity, port, token, w, h, 0, debug );
	}

	/** Saves the game and halts its loop. Returns when the save is written, or after three seconds at most. */
	public static void pause() {
		HostApplication a = current();
		if (a != null && !a.pause( PAUSE_TIMEOUT )) {
			Log.w( TAG, "the game is still busy saving" );
		}
	}

	public static void resume() {
		HostApplication a = current();
		if (a != null) a.resume();
	}

	/** Saves the game and ends it for good. A later start() begins at the title again. */
	public static void stop() {
		HostApplication a = current();
		if (a != null && !a.stop( STOP_TIMEOUT )) {
			Log.w( TAG, "the game is still busy ending" );
		}
	}

	/** One of "stopped", "starting", "running", "paused" and "crashed". Also "stopped" when the player chose to exit. */
	public static String status() {
		synchronized (LOCK) {
			if (!startError.isEmpty()) return "crashed";
			if (app == null) return "stopped";
			switch (app.state()) {
				case STARTING:  return "starting";
				case RUNNING:   return "running";
				case PAUSED:    return "paused";
				case CRASHED:   return "crashed";
				default:        return "stopped";
			}
		}
	}

	/** The stack trace of what ended the game, or an empty string. */
	public static String lastError() {
		synchronized (LOCK) {
			if (!startError.isEmpty()) return startError;
			return app == null ? "" : app.lastError();
		}
	}

	/** Numbers for a debug display, as "name=value" lines. */
	public static String info() {
		HostApplication a = current();
		if (a == null) return "";
		return "status=" + status()
				+ "\nframe=" + a.getGraphics().getFrameId()
				+ "\nfps=" + a.getGraphics().getFramesPerSecond()
				+ "\nsize=" + a.getGraphics().getWidth() + "x" + a.getGraphics().getHeight()
				+ "\njavaHeapMB=" + a.getJavaHeap() / (1024 * 1024);
	}

	private static HostApplication current() {
		synchronized (LOCK) {
			return app;
		}
	}

	private static boolean alive() {
		if (app == null) return false;
		HostApplication.State state = app.state();
		return state != HostApplication.State.STOPPED && state != HostApplication.State.CRASHED;
	}

	/**
	 * Follows the life cycle of the Activity as well, so that the game is saved even if the engine is too slow to say
	 * so. Asking twice does no harm.
	 */
	private static void watch( Activity activity ) {
		if (watching) return;
		watching = true;
		activity.getApplication().registerActivityLifecycleCallbacks( new Application.ActivityLifecycleCallbacks() {

			private boolean isOurs( Activity a ) {
				return a.getClass() == activityClass;
			}

			private final Class<?> activityClass = activity.getClass();

			@Override
			public void onActivityPaused( Activity a ) {
				if (isOurs( a )) pause();
			}

			@Override
			public void onActivityResumed( Activity a ) {
				if (isOurs( a )) resume();
			}

			@Override
			public void onActivityDestroyed( Activity a ) {
				if (isOurs( a ) && a.isFinishing()) stop();
			}

			@Override public void onActivityCreated( Activity a, Bundle savedInstanceState ) { }
			@Override public void onActivityStarted( Activity a ) { }
			@Override public void onActivityStopped( Activity a ) { }
			@Override public void onActivitySaveInstanceState( Activity a, Bundle outState ) { }
		} );
	}
}
