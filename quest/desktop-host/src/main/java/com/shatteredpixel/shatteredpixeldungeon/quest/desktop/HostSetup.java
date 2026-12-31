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

import com.badlogic.gdx.Files;
import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3ApplicationConfiguration;
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3FileHandle;
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3Preferences;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.desktop.DesktopPlatformSupport;
import com.watabou.noosa.Game;
import com.watabou.utils.FileUtils;

import java.io.File;
import java.io.IOException;
import java.util.Properties;

/** What the DesktopLauncher of the original does before it starts libGDX, but for an invisible window and other saves. */
public final class HostSetup {

	private HostSetup() {}

	/** Everything the game stores goes to the given folder, and nowhere else. */
	public static Lwjgl3ApplicationConfiguration prepare( File data ) throws IOException {
		data = data.getCanonicalFile();
		File real = new File( System.getProperty( "user.home" ), "Library/Application Support/Shattered Pixel Dungeon" ).getCanonicalFile();
		if (data.toPath().startsWith( real.toPath() )) {
			throw new IllegalArgumentException( "these are the saves of the real game: " + data );
		}
		if (!data.isDirectory() && !data.mkdirs()) throw new IOException( "cannot create " + data );

		Properties version = new Properties();
		try (java.io.InputStream in = HostSetup.class.getResourceAsStream( "/spdvr-version.properties" )) {
			if (in == null) throw new IOException( "spdvr-version.properties is missing" );
			version.load( in );
		}
		Game.version = version.getProperty( "name" );
		Game.versionCode = Integer.parseInt( version.getProperty( "code" ) );

		String base = data.getPath() + "/";
		Lwjgl3ApplicationConfiguration config = new Lwjgl3ApplicationConfiguration();
		config.setTitle( "SPDVR host" );
		config.setPreferencesConfig( base, Files.FileType.Absolute );
		Preferences prefs = new Lwjgl3Preferences( new Lwjgl3FileHandle( base + SPDSettings.DEFAULT_PREFS_FILE, Files.FileType.Absolute ) );
		SPDSettings.set( prefs );
		FileUtils.setDefaultFileProperties( Files.FileType.Absolute, base );

		config.setWindowedMode( 320, 200 );
		config.setInitialVisible( false );
		config.useVsync( false );
		config.setForegroundFPS( Integer.getInteger( "spdvr.fps", 60 ) );
		//an unseen window never has the focus
		config.setIdleFPS( Integer.getInteger( "spdvr.fps", 60 ) );
		return config;
	}

	/** the fonts of the desktop game without its care for the window */
	public static class Platform extends DesktopPlatformSupport {
		@Override public void updateDisplaySize() {}
		@Override public void updateSystemUI() {}
	}
}
