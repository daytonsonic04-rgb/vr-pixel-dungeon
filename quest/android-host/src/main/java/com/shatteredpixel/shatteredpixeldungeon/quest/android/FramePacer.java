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

import java.util.concurrent.locks.LockSupport;

/**
 * Caps a loop at a fixed rate without drifting. Works out an absolute deadline for each frame, so one short
 * oversleep is paid back by the next frame; after a real stall it starts afresh instead of rushing to catch up.
 */
class FramePacer {

	interface Clock {
		long nanoTime();
		void sleep( long nanos );
	}

	static final Clock SYSTEM = new Clock() {
		@Override
		public long nanoTime() {
			return System.nanoTime();
		}

		@Override
		public void sleep( long nanos ) {
			LockSupport.parkNanos( nanos );
		}
	};

	private final Clock clock;
	private long frameNanos;
	private long next;
	private boolean started;

	FramePacer( int fps, Clock clock ) {
		this.clock = clock;
		setFps( fps );
	}

	void setFps( int fps ) {
		frameNanos = 1_000_000_000L / Math.max( 1, fps );
	}

	/** forget the schedule, e.g. after a pause */
	void reset() {
		started = false;
	}

	/** call once at the end of each frame, returns when the next one is due */
	void await() {
		long now = clock.nanoTime();
		if (!started) {
			started = true;
			next = now;
		}
		next += frameNanos;
		if (now - next > frameNanos) {
			next = now;
			return;
		}
		//parking can return early, so it has to be repeated
		while (now < next && !Thread.currentThread().isInterrupted()) {
			clock.sleep( next - now );
			now = clock.nanoTime();
		}
	}
}
