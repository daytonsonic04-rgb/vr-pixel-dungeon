/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.watabou.noosa.particles;

import com.watabou.noosa.Visual;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestParticles {

	private QuestParticles() {}

	public static boolean lightMode( Emitter e ) { return e.lightMode; }
	public static Visual target( Emitter e ) { return e.target; }
}
