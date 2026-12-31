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

import android.util.Log;

import com.badlogic.gdx.ApplicationLogger;

/** Everything goes to logcat under the one tag SPDVR, with libGDX's own tag in front of the message. */
class LogcatLogger implements ApplicationLogger {

	//logcat cuts entries at about 4000 bytes, which would lose the causes at the end of a stack trace
	private static final int MAX_ENTRY = 3000;

	static void write( int priority, String message ) {
		int start = 0;
		do {
			int end = Math.min( message.length(), start + MAX_ENTRY );
			if (end < message.length()) {
				int line = message.lastIndexOf( '\n', end );
				if (line > start) end = line + 1;
			}
			Log.println( priority, SpdHost.TAG, message.substring( start, end ) );
			start = end;
		} while (start < message.length());
	}

	private static String join( String tag, String message ) {
		return SpdHost.TAG.equals( tag ) ? message : tag + ": " + message;
	}

	private static String join( String tag, String message, Throwable t ) {
		return join( tag, message ) + "\n" + Log.getStackTraceString( t );
	}

	@Override
	public void log( String tag, String message ) {
		write( Log.INFO, join( tag, message ) );
	}

	@Override
	public void log( String tag, String message, Throwable exception ) {
		write( Log.INFO, join( tag, message, exception ) );
	}

	@Override
	public void error( String tag, String message ) {
		write( Log.ERROR, join( tag, message ) );
	}

	@Override
	public void error( String tag, String message, Throwable exception ) {
		write( Log.ERROR, join( tag, message, exception ) );
	}

	@Override
	public void debug( String tag, String message ) {
		write( Log.DEBUG, join( tag, message ) );
	}

	@Override
	public void debug( String tag, String message, Throwable exception ) {
		write( Log.DEBUG, join( tag, message, exception ) );
	}
}
