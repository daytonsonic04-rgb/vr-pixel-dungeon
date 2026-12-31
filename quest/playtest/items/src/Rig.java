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

import java.io.BufferedReader;
import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.LinkedBlockingQueue;
import java.util.concurrent.TimeUnit;

/** A host with a probe in it, and a client that plays on it like the VR one does. */
class Rig {

	static final String TOKEN = "items";

	/** something that can be clicked, as the game sees it */
	static class Btn {
		int top, x, y, w, h;
		String root, cls, sup, item, label;
		boolean window, on, enabled;
		float cx() { return x + w / 2f; }
		float cy() { return y + h / 2f; }
		@Override public String toString() { return root + "/" + cls + "<" + sup + "[" + item + "]'" + label + "'@" + x + "," + y + " " + w + "x" + h + (on ? "" : " off"); }
	}

	final Process process;
	final OutputStream in;
	final LinkedBlockingQueue<String> answers = new LinkedBlockingQueue<>();
	final List<String> output = new ArrayList<>();
	final Client c;
	final World w;
	private int serial;
	int faults;
	final StringBuilder faultLog = new StringBuilder();
	int speed = 1;
	String at = "";

	Rig( File data, float density ) throws Exception {
		String jar = System.getProperty( "spdvr.jar" );
		List<String> cmd = new ArrayList<>( Arrays.asList( System.getProperty( "java.home" ) + "/bin/java", "-Xmx768m", "-Djava.awt.headless=true", "-XstartOnFirstThread",
				"-Dfile.encoding=UTF-8", "-Dspdvr.port=0", "-Dspdvr.token=" + TOKEN, "-Dspdvr.debug=true", "-Dspdvr.data=" + data, "-Dspdvr.jar=" + jar, "-Dspdvr.fps=" + System.getProperty( "fps", "120" ),
				"-cp", System.getProperty( "java.class.path" ), "com.shatteredpixel.shatteredpixeldungeon.quest.desktop.Probe" ) );
		process = new ProcessBuilder( cmd ).redirectErrorStream( true ).start();
		Runtime.getRuntime().addShutdownHook( new Thread( process::destroyForcibly ) );
		in = process.getOutputStream();
		BufferedReader r = new BufferedReader( new InputStreamReader( process.getInputStream(), "UTF-8" ) );
		int port = -1;
		for (String line; port == -1 && (line = r.readLine()) != null; ) {
			output.add( line );
			if (line.startsWith( "SPDVR host on port " )) port = Integer.parseInt( line.substring( 19 ).trim() );
		}
		if (port == -1) throw new Failure( "the host did not start: " + output );
		Thread t = new Thread( () -> {
			try {
				for (String line; (line = r.readLine()) != null; ) {
					if (line.startsWith( "@@" )) answers.add( line.substring( 2 ) );
					else synchronized (output) { output.add( line ); }
				}
			} catch (IOException e) {
				//it has ended
			}
		} );
		t.setDaemon( true );
		t.start();
		c = new Client( port, TOKEN );
		w = c.world;
		c.uiSize( 1280, 800, density );
		tick( 5 );
	}

	/** is told of each tick, once all its messages are in */
	Runnable eachTick;
	private InputStream from;
	private int told = -1;
	/** the most ticks that were waiting to be read at once: if there are many then the client is too slow to judge the host */
	int behind;

	/** at least so many ticks, and then all that have come: otherwise the client falls behind and what it knows is old */
	void tick( int n ) throws IOException {
		if (from == null) {
			try {
				java.lang.reflect.Field f = Client.class.getDeclaredField( "in" );
				f.setAccessible( true );
				from = (InputStream)f.get( c );
			} catch (ReflectiveOperationException e) {
				throw new IllegalStateException( e );
			}
		}
		int until = w.ticks + n;
		long[] late = new long[1];
		c.await( n + " ticks", 60, () -> {
			if (w.ticks != told && eachTick != null) eachTick.run();
			told = w.ticks;
			try {
				if (w.ticks < until) return false;
				if (late[0] == 0) late[0] = System.nanoTime() + 200_000_000L;
				//a host that is faster than we can read is given up on, "behind" tells
				if (from.available() > 0 && System.nanoTime() < late[0]) return false;
			} catch (IOException e) {
				//reading will say so
				return false;
			}
			behind = Math.max( behind, w.ticks - until );
			return true;
		} );
	}

	/** asks the probe */
	String p( String... cmd ) throws Exception {
		String id = Integer.toString( ++serial );
		in.write( (id + "\t" + String.join( "\t", cmd ) + "\n").getBytes( StandardCharsets.UTF_8 ) );
		in.flush();
		long end = System.nanoTime() + 30_000_000_000L;
		while (true) {
			String a = answers.poll( 200, TimeUnit.MILLISECONDS );
			if (a == null) {
				if (System.nanoTime() > end || !process.isAlive()) throw new Failure( "the game thread does not answer to " + String.join( " ", cmd ) + (process.isAlive() ? "\n" + threads() : ", " + end()) );
				//it must not wait for us to take its ticks
				tick( 1 );
				continue;
			}
			String[] s = a.split( "\t", 3 );
			if (!s[0].equals( id )) continue;
			String text = s.length > 2 ? s[2].replace( '\u0001', '\n' ) : "";
			if (s[1].equals( "error" )) throw new IllegalStateException( "probe " + String.join( " ", cmd ) + ": " + text );
			return text;
		}
	}

	String tail( int n ) {
		synchronized (output) { return String.join( "\n", output.subList( Math.max( 0, output.size() - n ), output.size() ) ); }
	}

	String threads() {
		try {
			Process p = new ProcessBuilder( System.getProperty( "java.home" ) + "/bin/jstack", "" + process.pid() ).redirectErrorStream( true ).start();
			return new String( p.getInputStream().readAllBytes(), StandardCharsets.UTF_8 );
		} catch (IOException e) {
			return "no threads: " + e;
		}
	}

	Map<String, String> state() throws Exception {
		Map<String, String> m = new LinkedHashMap<>();
		for (String l : p( "state" ).split( "\n" )) {
			int i = l.indexOf( '=' );
			m.put( l.substring( 0, i ), l.substring( i + 1 ) );
		}
		return m;
	}

	List<Btn> ui() throws Exception {
		List<Btn> list = new ArrayList<>();
		for (String l : p( "ui" ).split( "\n" )) {
			if (l.isEmpty()) continue;
			String[] f = l.split( "\t", -1 );
			Btn b = new Btn();
			b.top = Integer.parseInt( f[0] );
			b.root = f[1];
			b.window = f[2].equals( "true" );
			b.cls = f[3];
			b.sup = f[4];
			String[] r = f[5].split( "," );
			b.x = Integer.parseInt( r[0] );
			b.y = Integer.parseInt( r[1] );
			b.w = Integer.parseInt( r[2] );
			b.h = Integer.parseInt( r[3] );
			b.on = f[6].equals( "true" );
			b.enabled = f[7].equals( "true" );
			b.item = f[8];
			b.label = f[9];
			list.add( b );
		}
		return list;
	}

	/** without the areas behind everything, which only close it */
	static boolean button( Btn b ) {
		return b.on && b.w > 0 && b.h > 0 && !(b.cls.equals( b.root ) && (b.window || b.cls.startsWith( "GameScene" ))) && !b.cls.equals( "InventoryPane" ) && !b.cls.equals( "Toolbar" );
	}

	/** those of the topmost window */
	List<Btn> windowButtons() throws Exception {
		List<Btn> all = ui(), mine = new ArrayList<>();
		int top = -1;
		for (Btn b : all) if (b.window) top = Math.max( top, b.top );
		for (Btn b : all) if (b.top == top && button( b )) mine.add( b );
		return mine;
	}

	void click( float x, float y ) throws IOException { click( x, y, 0 ); }

	/** as the VR client does it: the ray hovers there before the trigger is pulled */
	void click( float x, float y, int button ) throws IOException {
		c.pointer( 3, x, y );
		tick( 1 );
		c.pointer( 0, button, x, y );
		//held for half a second it is another kind of click, and at high speed that is not long: so no waiting for the newest
		c.ticks( 1 );
		c.pointer( 1, button, x, y );
		tick( 2 );
	}

	void click( Btn b ) throws IOException { click( b.cx(), b.cy(), 0 ); }

	void speed( int n ) throws IOException {
		if (n != speed) c.debug( "speed " + n );
		speed = n;
	}

	void fault( String s ) {
		faults++;
		String line = "FAULT " + at + ": " + s;
		faultLog.append( line ).append( '\n' );
		System.out.println( line );
		System.out.flush();
	}

	private int read;

	void checkOutput() {
		synchronized (output) {
			for (; read < output.size(); read++) {
				String l = output.get( read );
				if (l.contains( "Exception" ) || l.contains( "Error:" ) || l.contains( "SPDVR]" )) {
					fault( "the host reports " + String.join( " / ", output.subList( read, Math.min( output.size(), read + 12 ) ) ) );
					read = output.size();
				}
			}
		}
	}

	static boolean waiting( Map<String, String> s ) {
		return !s.get( "windows" ).isEmpty() || "true".equals( s.get( "aiming" ) ) || "true".equals( s.get( "selecting" ) );
	}

	static boolean idle( Map<String, String> s ) {
		return s.get( "scene" ).equals( "GameScene" ) && "true".equals( s.get( "ready" ) ) && s.get( "act" ).isEmpty() && s.get( "resting" ).equals( "false" );
	}

	/** what the game waits for, once nothing moves on by itself; null if it does not come to that */
	Map<String, String> settle( double seconds ) throws Exception {
		long end = System.nanoTime() + (long)(seconds * 1e9);
		Map<String, String> last = null;
		int same = 0;
		while (System.nanoTime() < end) {
			tick( 2 );
			Map<String, String> s = state();
			String scene = s.get( "scene" );
			boolean rest = s.get( "switching" ).equals( "false" ) && !scene.equals( "InterlevelScene" ) && (!scene.equals( "GameScene" ) || waiting( s ) || idle( s ) || "false".equals( s.get( "alive" ) ));
			if (scene.equals( "InterlevelScene" ) && !s.get( "windows" ).isEmpty()) rest = true;
			if (scene.equals( "InterlevelScene" )) c.tap( "wait" );
			if (rest && s.equals( last )) same++; else same = 0;
			last = s;
			if (same >= 3) return s;
		}
		return null;
	}

	/** whether the client knows what the game knows, when that waits for the player */
	void check( Map<String, String> s ) throws Exception {
		//the picture and its regions are made by another thread and come a little later, and how much is worth knowing
		long start = System.nanoTime();
		List<String> wrong, first = null;
		int from = w.ticks, frames = w.counts[15];
		while (true) {
			tick( 2 );
			wrong = wrong( s );
			if (first == null) first = wrong;
			double t = (System.nanoTime() - start) / 1e9;
			if (wrong.isEmpty()) {
				if (t > 0.5) System.out.printf( "  late by %.2f s, %d ticks, %d UI pictures: %s: %s%n", t, w.ticks - from, w.counts[15] - frames, at, first.get( 0 ) );
				if (t > slowest) { slowest = t; System.out.printf( "  the client knew after %.2f s: %s%n", t, at ); }
				return;
			}
			if (t > 4) break;
		}
		for (String x : wrong) fault( x );
	}

	double slowest;

	private List<String> wrong( Map<String, String> s ) throws Exception {
		List<String> wrong = new ArrayList<>();
		List<Btn> ui = ui();
		if (s.get( "scene" ).equals( "GameScene" )) {
			boolean aiming = s.get( "aiming" ).equals( "true" ), selecting = s.get( "selecting" ).equals( "true" );
			if (aiming != w.targeting) wrong.add( "aiming " + aiming + " (" + s.get( "listener" ) + ") but Targeting says " + w.targeting );
			if (aiming && !s.get( "prompt" ).equals( w.prompt.replace( '\n', ' ' ) )) wrong.add( "the prompt is '" + s.get( "prompt" ) + "' but Targeting says '" + w.prompt + "'" );
			if (aiming && w.prompt.isEmpty()) wrong.add( "a target is asked for without a word: " + s.get( "listener" ) );
			if (aiming && w.aim == 0 && !s.get( "listener" ).contains( "Toolbar" )) wrong.add( "Hints does not know how " + s.get( "listener" ) + " aims" );
			if (selecting != w.choosingItem) wrong.add( "choosing an item " + selecting + " but Hints says " + w.choosingItem );
			if (selecting && w.region( 8 ) == null) wrong.add( "an item is to be chosen and the pane has no region" );
		}
		if (s.get( "text" ).equals( "true" ) != w.textActive) wrong.add( "text field " + s.get( "text" ) + " but TextInput says " + w.textActive );
		String[] windows = s.get( "windows" ).isEmpty() ? new String[0] : s.get( "windows" ).split( "," );
		if (w.inGame) {
			int n = 0;
			for (World.Region r : w.regions) if (r.kind == 7) n++;
			if (n != windows.length) wrong.add( "windows " + s.get( "windows" ) + " but regions " + w.regions );
		}
		int top = -1;
		for (Btn b : ui) if (b.window) top = Math.max( top, b.top );
		World.Region topRegion = w.topWindow();
		for (Btn b : ui) {
			if (!button( b ) || windows.length > 0 && b.top != top) continue;
			//the camera of the UI is up to a virtual pixel larger than the surface
			if (b.x < -3 || b.y < -3 || b.x + b.w > 1283 || b.y + b.h > 803) wrong.add( "off the surface: " + b );
			if (!w.inGame) continue;
			boolean in = false;
			if (windows.length > 0) in = topRegion != null && in( topRegion, b );
			else for (World.Region r : w.regions) in |= in( r, b );
			if (!in) wrong.add( "no region holds " + b + ", there are " + w.regions );
		}
		return wrong;
	}

	private static boolean in( World.Region r, Btn b ) {
		return b.cx() >= r.x && b.cy() >= r.y && b.cx() < r.x + r.w && b.cy() < r.y + r.h;
	}

	/** the B button, until nothing waits any more */
	Map<String, String> escape() throws Exception {
		Map<String, String> s = settle( 20 );
		int refused = 0;
		for (int i = 0; i < 12 && s != null && s.get( "scene" ).equals( "GameScene" ) && waiting( s ); i++) {
			Map<String, String> before = s;
			if (s.get( "windows" ).endsWith( "RewardWindow" )) {
				//what the blacksmith made has to be taken, there is no other way out of that in the original either
				click( windowButtons().get( 0 ) );
				s = settle( 20 );
				continue;
			}
			c.tap( "back" );
			s = settle( 20 );
			//a few windows want an answer, in the original as well. What they are is written down where it was tried first
			if (s != null && s.equals( before )) {
				List<Btn> b = windowButtons();
				if (b.isEmpty()) return s;
				click( b.get( refused++ % b.size() ) );
				s = settle( 20 );
			}
		}
		return s;
	}

	void newGame( String cls, String seed ) throws Exception {
		c.newGame( cls, seed );
		c.debug( "god off" );
		c.closeWindows();
	}

	/** what is known about a host that has gone */
	String end() {
		try {
			process.waitFor( 3, TimeUnit.SECONDS );
		} catch (InterruptedException e) {
			//then without
		}
		return (process.isAlive() ? "the host still runs\n" + threads() : "the host ended with " + process.exitValue()) + ", its last words: " + tail( 40 );
	}

	void close() {
		process.destroy();
		try {
			if (!process.waitFor( 5, TimeUnit.SECONDS )) process.destroyForcibly();
		} catch (InterruptedException e) {
			process.destroyForcibly();
		}
	}
}
