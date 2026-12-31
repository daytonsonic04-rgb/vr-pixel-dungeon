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
import java.io.Closeable;
import java.io.File;
import java.io.IOException;
import java.io.InputStreamReader;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.concurrent.TimeUnit;

/** a host process of its own, on a free port and with a new folder for its saves */
class Host implements Closeable {

	static final String TOKEN = "t0k\u00e9n";

	final Process process;
	final int port;
	final File data;
	final List<String> output = new ArrayList<>();
	static Host last;

	Host( File data, String... flags ) throws IOException {
		this.data = data;
		last = this;
		List<String> cmd = new ArrayList<>( Arrays.asList( System.getProperty( "java.home" ) + "/bin/java", "-Xmx768m", "-Djava.awt.headless=true" ) );
		if (System.getProperty( "os.name" ).contains( "Mac" )) cmd.add( "-XstartOnFirstThread" );
		cmd.addAll( Arrays.asList( "-Dfile.encoding=UTF-8", "-Dspdvr.port=0", "-Dspdvr.token=" + TOKEN, "-Dspdvr.debug=true", "-Dspdvr.data=" + data ) );
		cmd.addAll( Arrays.asList( flags ) );
		//such as the hash mode that test-bridge.sh sets to compare floors
		for (String a : java.lang.management.ManagementFactory.getRuntimeMXBean().getInputArguments()) if (a.startsWith( "-XX:" )) cmd.add( a );
		cmd.addAll( Arrays.asList( "-cp", System.getProperty( "spdvr.jar" ), "com.shatteredpixel.shatteredpixeldungeon.quest.desktop.QuestDesktopHost" ) );
		process = new ProcessBuilder( cmd ).redirectErrorStream( true ).start();
		Runtime.getRuntime().addShutdownHook( new Thread( process::destroyForcibly ) );

		BufferedReader r = new BufferedReader( new InputStreamReader( process.getInputStream(), "UTF-8" ) );
		int found = -1;
		for (String line; found == -1 && (line = r.readLine()) != null; ) {
			output.add( line );
			if (line.startsWith( "SPDVR host on port " )) found = Integer.parseInt( line.substring( 19 ).trim() );
		}
		Failure.unless( found != -1, "the host did not start: " + output );
		port = found;
		Thread t = new Thread( () -> {
			try {
				for (String line; (line = r.readLine()) != null; ) synchronized (output) { output.add( line ); }
			} catch (IOException e) {
				//it has ended
			}
		} );
		t.setDaemon( true );
		t.start();
	}

	Client connect() throws IOException {
		return new Client( port, TOKEN );
	}

	/** the game reports what goes wrong to its log and carries on, but a test should not */
	void checkOutput() {
		synchronized (output) {
			for (String l : output) {
				if (l.contains( "Exception" ) || l.contains( "SPDVR]" ) || l.contains( "Error:" )) throw new Failure( "the host reports: " + String.join( "\n", output ) );
			}
		}
	}

	@Override
	public void close() throws IOException {
		process.destroy();
		try {
			if (!process.waitFor( 5, TimeUnit.SECONDS )) process.destroyForcibly();
		} catch (InterruptedException e) {
			process.destroyForcibly();
		}
	}

	/** what its threads are at, by the jstack that comes with the JDK */
	String threads( String... options ) {
		try {
			List<String> cmd = new ArrayList<>( Arrays.asList( System.getProperty( "java.home" ) + "/bin/jstack" ) );
			cmd.addAll( Arrays.asList( options ) );
			cmd.add( "" + process.pid() );
			Process p = new ProcessBuilder( cmd ).redirectErrorStream( true ).start();
			return new String( p.getInputStream().readAllBytes(), java.nio.charset.StandardCharsets.UTF_8 );
		} catch (IOException e) {
			return "no threads: " + e;
		}
	}
}
