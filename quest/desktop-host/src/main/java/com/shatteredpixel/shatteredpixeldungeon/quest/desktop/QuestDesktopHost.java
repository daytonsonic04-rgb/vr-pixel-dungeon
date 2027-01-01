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

import com.badlogic.gdx.backends.lwjgl3.Lwjgl3Application;
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3ApplicationConfiguration;
import com.badlogic.gdx.backends.lwjgl3.audio.Lwjgl3Audio;
import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeConfig;
import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeGame;

import java.io.File;

/**
 * Runs the game without a window of its own, for a client on the same machine. System properties: spdvr.port (47474;
 * 0 takes any), spdvr.token (empty), spdvr.debug (false), spdvr.data (required), spdvr.width, spdvr.height,
 * spdvr.density and spdvr.fps.
 */
public class QuestDesktopHost {

	public static void main( String[] args ) throws Exception {
		String data = System.getProperty( "spdvr.data" );
		if (data == null || data.isEmpty()) {
			System.err.println( "-Dspdvr.data=<folder> is required" );
			System.exit( 2 );
		}
		Lwjgl3ApplicationConfiguration config = HostSetup.prepare( new File( data ) );

		BridgeConfig bridge = new BridgeConfig( Integer.getInteger( "spdvr.port", 47474 ),
				System.getProperty( "spdvr.token", "" ), Boolean.getBoolean( "spdvr.debug" ) );
		bridge.surfaceWidth = Integer.getInteger( "spdvr.width", bridge.surfaceWidth );
		bridge.surfaceHeight = Integer.getInteger( "spdvr.height", bridge.surfaceHeight );
		bridge.density = Float.parseFloat( System.getProperty( "spdvr.density", "1" ) );

		File pictures = new File( data, "Pictures" );
		bridge.pictures = ( name, png ) -> {
			java.nio.file.Files.createDirectories( pictures.toPath() );
			java.nio.file.Files.write( new File( pictures, name ).toPath(), png );
		};

		BridgeGame game = new BridgeGame( new HostSetup.Platform(), bridge );
		//scripts wait for this line
		System.out.println( "SPDVR host on port " + game.port() );
		System.out.flush();

		Thread.setDefaultUncaughtExceptionHandler( ( thread, e ) -> {
			e.printStackTrace();
			Runtime.getRuntime().halt( 1 );
		} );
		try {
			new Lwjgl3Application( game, config ) {
				@Override
				public Lwjgl3Audio createAudio( Lwjgl3ApplicationConfiguration c ) {
					return new HostAudio( game.audio() );
				}

				@Override
				public void postRunnable( Runnable r ) {
					//this looks for game controllers and posts itself again, so it only needs to come round once a frame
					if (r.getClass().getName().endsWith( "ControllerMonitor" )) super.postRunnable( r );
					else game.post( r );
				}
			};
		} catch (Throwable e) {
			e.printStackTrace();
			Runtime.getRuntime().halt( 1 );
		}
		System.exit( 0 );
	}
}
