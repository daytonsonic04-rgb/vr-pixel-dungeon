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

/** What the host decides about the bridge. */
public class BridgeConfig {

	public static final int DEFAULT_PORT = 47474;

	/** 0 picks any free port, see BridgeGame.port() */
	public final int port;
	/** what the client has to say in its Hello */
	public final String token;
	/** allows Debug messages */
	public final boolean debug;

	/** a client may change these with UiSize */
	public int surfaceWidth = 1280;
	public int surfaceHeight = 800;
	public float density = 1f;

	/** where pictures go that the player wants to keep; null if there is no such place */
	public Pictures pictures;

	public interface Pictures {
		void save( String name, byte[] png ) throws java.io.IOException;
	}

	public BridgeConfig( int port, String token, boolean debug ) {
		this.port = port;
		this.token = token == null ? "" : token;
		this.debug = debug;
	}
}
