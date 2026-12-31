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

import org.junit.Test;

import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertTrue;

public class FramePacerTest {

	/** a clock on which every sleep comes back late, or early, by a fixed amount */
	private static class FakeClock implements FramePacer.Clock {
		long now = 5_000;
		long sleepError;

		@Override public long nanoTime() { return now; }
		@Override public void sleep( long nanos ) { now += Math.max( 1, nanos + sleepError ); }
	}

	private static long run( FakeClock clock, FramePacer pacer, int frames, long work ) {
		long start = clock.now;
		for (int i = 0; i < frames; i++) {
			clock.now += work;
			pacer.await();
		}
		return clock.now - start;
	}

	@Test
	public void holdsTheRate() {
		FakeClock clock = new FakeClock();
		long time = run( clock, new FramePacer( 60, clock ), 600, 3_000_000 );
		assertEquals( 10.0, time / 1e9, 0.01 );
	}

	@Test
	public void lateWakeUpsDoNotAddUp() {
		FakeClock clock = new FakeClock();
		clock.sleepError = 2_000_000;
		long time = run( clock, new FramePacer( 60, clock ), 600, 3_000_000 );
		assertEquals( 10.0, time / 1e9, 0.02 );
	}

	@Test
	public void earlyWakeUpsAreWaitedOut() {
		FakeClock clock = new FakeClock();
		clock.sleepError = -1_000_000;
		long time = run( clock, new FramePacer( 60, clock ), 600, 3_000_000 );
		assertTrue( time / 1e9 >= 9.99 );
	}

	@Test
	public void doesNotRushAfterAStall() {
		FakeClock clock = new FakeClock();
		FramePacer pacer = new FramePacer( 60, clock );
		run( clock, pacer, 10, 0 );
		clock.now += 2_000_000_000L;
		pacer.await();
		long time = run( clock, pacer, 60, 0 );
		assertEquals( 1.0, time / 1e9, 0.02 );
	}

	@Test
	public void slowFramesAreNotDelayedFurther() {
		FakeClock clock = new FakeClock();
		long time = run( clock, new FramePacer( 60, clock ), 100, 50_000_000 );
		assertEquals( 5.0, time / 1e9, 0.02 );
	}
}
