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

import com.badlogic.gdx.graphics.GL20;
import com.badlogic.gdx.graphics.glutils.GLVersion;

/** The offscreen GL context the game draws to. Only ever used from the game thread. */
interface GlSurface {

	/** makes a context and a surface, and makes them current on this thread */
	void create( int width, int height );

	/** swaps the surface for one of another size, keeping the context */
	void resize( int width, int height );

	/** ends a frame. Returns false if the context was lost, after which destroy and create must be called */
	boolean endFrame();

	/** checks the context after a pause. Returns false if it was lost */
	boolean resume();

	void destroy();

	GL20 gl();

	/** a new object for each new context: the game reloads its GPU data when this reference changes */
	GLVersion version();
}
