/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest.desktop;

import java.io.IOException;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

import static com.shatteredpixel.shatteredpixeldungeon.quest.desktop.Failure.unless;

/** What the bridge costs: bytes, ticks and their gaps as a client sees them, time and allocations of the host's threads. */
class Meter {

	private static final int UI_FRAME = 15, TICK_END = 22;
	/** as jstack -e prints them */
	private static final Pattern THREAD = Pattern.compile( "^\"([^\"]*)\".* cpu=([0-9.,]+)ms(?:.* allocated=([0-9.,]+)([BKMG]))?.*" );

	private final Host host;
	private final Client client;

	private long[] bytes;
	private List<Integer> perTick;
	private int now, frames;
	private long lastTick, longestGap;

	Meter( Host host, Client client ) {
		this.host = host;
		this.client = client;
	}

	/** each message as it was on the wire */
	void read( int type, int length ) {
		if (bytes == null) return;
		bytes[type] += length;
		if (type == UI_FRAME) frames++;
		else now += length;
		if (type == TICK_END) {
			perTick.add( now );
			now = 0;
			long t = System.nanoTime();
			longestGap = Math.max( longestGap, t - lastTick );
			lastTick = t;
		}
	}

	/** milliseconds of processor time and megabytes allocated so far: of the game's thread, and of all together */
	private double[] threads( java.util.Map<String, Double> each ) {
		double[] sum = new double[4];
		for (String l : host.threads( "-e" ).split( "\n" )) {
			Matcher m = THREAD.matcher( l );
			if (!m.find()) continue;
			double ms = Double.parseDouble( m.group( 2 ).replace( ",", "" ) );
			//those of the virtual machine itself allocate nothing
			double mb = m.group( 3 ) == null ? 0 : Double.parseDouble( m.group( 3 ).replace( ",", "" ) ) * (m.group( 4 ).equals( "G" ) ? 1024 : m.group( 4 ).equals( "M" ) ? 1 : m.group( 4 ).equals( "K" ) ? 1 / 1024. : 1 / 1048576.);
			if (l.contains( "\" #1 " )) { sum[0] = ms; sum[1] = mb; }
			sum[2] += ms;
			each.merge( m.group( 1 ).replaceAll( "[#0-9]+$", "" ), ms, Double::sum );
			sum[3] += mb;
		}
		unless( sum[0] > 0, "jstack does not tell the time of the game's thread" );
		return sum;
	}

	interface Play { void run() throws IOException; }

	/**
	 * Measures while something is played, and fails if a limit is passed: megabytes a second of the world and of the UI,
	 * kilobytes of the world in one tick, percent of one core for the game's thread, megabytes a second allocated by it.
	 */
	void measure( String what, double world, double ui, double tick, double cpu, double allocated, Play play ) throws IOException {
		client.sync();
		java.util.Map<String, Double> then = new java.util.HashMap<>(), since = new java.util.HashMap<>();
		double[] before = threads( then );
		//what piled up while jstack ran is not part of it
		client.sync();
		client.ticks( 30 );
		bytes = new long[256];
		perTick = new ArrayList<>();
		now = frames = 0;
		longestGap = 0;
		long start = lastTick = System.nanoTime();
		play.run();
		double s = (System.nanoTime() - start) / 1e9;
		long[] b = bytes;
		bytes = null;
		double[] after = threads( since );
		double all = (System.nanoTime() - start) / 1e9;

		long sum = 0;
		StringBuilder types = new StringBuilder();
		for (int i = 0; i < b.length; i++) {
			if (i != UI_FRAME) sum += b[i];
			if (b[i] / s > 1024) types.append( String.format( " %d:%.0f", i, b[i] / s / 1024 ) );
		}
		int[] t = perTick.stream().mapToInt( i -> i ).sorted().toArray();
		double worldRate = sum / s / 1048576, uiRate = b[UI_FRAME] / s / 1048576, p95 = t[t.length * 95 / 100] / 1024.;
		double load = (after[0] - before[0]) / all / 10, alloc = (after[1] - before[1]) / all;
		System.out.printf( "  %s: %.1f ticks/s, longest gap %.0f ms; world %.2f MB/s, a tick avg %.1f p95 %.1f max %.1f KB; UI %.2f MB/s in %.0f frames/s; game thread %.0f%% of a core, %.1f MB/s allocated; all threads %.0f%%, %.1f MB/s%n",
				what, t.length / s, longestGap / 1e6, worldRate, Arrays.stream( t ).average().orElse( 0 ) / 1024, p95, t[t.length - 1] / 1024., uiRate, frames / s,
				load, alloc, (after[2] - before[2]) / all / 10, (after[3] - before[3]) / all );
		System.out.println( "    KB/s by message:" + types );
		since.replaceAll( ( name, ms ) -> (ms - then.getOrDefault( name, 0. )) / all / 10 );
		StringBuilder busy = new StringBuilder();
		since.entrySet().stream().sorted( ( x, y ) -> Double.compare( y.getValue(), x.getValue() ) ).limit( 5 )
				.forEach( e -> busy.append( String.format( ", %s %.0f%%", e.getKey(), e.getValue() ) ) );
		System.out.println( "    busiest threads" + busy );
		List<String> over = new ArrayList<>();
		if (t.length / s < 55) over.add( "only " + t.length / s + " ticks a second" );
		if (longestGap > 250_000_000) over.add( "nothing for " + longestGap / 1_000_000 + " ms" );
		if (worldRate > world) over.add( "world " + worldRate + " MB/s, limit " + world );
		if (uiRate > ui) over.add( "UI " + uiRate + " MB/s, limit " + ui );
		if (p95 > tick) over.add( "ticks of " + p95 + " KB, limit " + tick );
		if (load > cpu) over.add( "the game's thread takes " + load + "% of a core, limit " + cpu );
		if (alloc > allocated) over.add( alloc + " MB/s allocated, limit " + allocated );
		if (!over.isEmpty()) failures.add( what + ": " + String.join( "; ", over ) );
	}

	/** all are measured before the first failure is reported */
	final List<String> failures = new ArrayList<>();
}
