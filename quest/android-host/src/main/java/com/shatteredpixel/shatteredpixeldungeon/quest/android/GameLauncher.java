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

import com.badlogic.gdx.ApplicationListener;
import com.badlogic.gdx.Files;
import com.badlogic.gdx.controllers.Controllers;
import com.badlogic.gdx.utils.GdxRuntimeException;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeConfig;
import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeGame;
import com.shatteredpixel.shatteredpixeldungeon.services.news.News;
import com.shatteredpixel.shatteredpixeldungeon.services.updates.Updates;
import com.shatteredpixel.shatteredpixeldungeon.ui.Button;
import com.watabou.noosa.Game;
import com.watabou.utils.FileUtils;

import java.io.IOException;

/** Does what AndroidLauncher.onCreate does in the original, and connects the bridge. Runs on the game thread. */
class GameLauncher {

	/** the same name as in the original Android version, so that settings can be carried over */
	static final String PREFERENCES = "ShatteredPixelDungeon";

	private final int port;
	private final String token;
	private final float density;
	private final boolean debug;

	/** set before create(); null if pictures cannot be kept */
	BridgeConfig.Pictures pictures;

	private QuestPlatformSupport support;
	private volatile int boundPort;

	GameLauncher( int port, String token, boolean debug ) {
		this( port, token, 0, debug );
	}

	/** @param density the one the client will ask for, 0 for the bridge's own */
	GameLauncher( int port, String token, float density, boolean debug ) {
		this.port = port;
		this.token = token;
		this.density = density;
		this.debug = debug;
	}

	ApplicationListener create( HostApplication app, QuestPlatformSupport.Device device, BackupFolder backups ) {

		Game.version = BuildConfig.GAME_VERSION;
		Game.versionCode = BuildConfig.GAME_VERSION_CODE;

		//the VR app is updated by whoever installed it, and does not call home
		Updates.service = null;
		News.service = null;

		//libGDX's Android controller support needs a view. The Touch controllers belong to Unity, and reach the game
		// through the bridge
		Controllers.preferredManager = "com.badlogic.gdx.controllers.ControllerManagerStub";

		FileUtils.setDefaultFileProperties( Files.FileType.Local, "" );
		SPDSettings.set( app.getPreferences( PREFERENCES ) );

		//what ViewConfiguration.getLongPressTimeout() gives by default
		Button.longClick = 0.4f;

		support = new QuestPlatformSupport( device, backups );

		BridgeConfig config = new BridgeConfig( port, token, debug );
		config.pictures = pictures;
		config.surfaceWidth = app.getGraphics().getWidth();
		config.surfaceHeight = app.getGraphics().getHeight();
		//It has to be the one in the client's UiSize. With any other the first scene is made anew when that arrives, and a
		// window that is shown only once, like the warning about a repaired save, is lost
		if (density > 0) config.density = density;
		BridgeGame game;
		try {
			game = new BridgeGame( support, config );
		} catch (IOException e) {
			throw new GdxRuntimeException( "The bridge cannot use port " + port, e );
		}
		boundPort = game.port();
		app.setAudio( game.audio() );
		return game;
	}

	/** the port in use, 0 before there is one. Differs from the wanted one only if that was 0 */
	int boundPort() {
		return boundPort;
	}

	/** frees the fonts, which are kept in static fields and would point into a dead GL context after a restart */
	void gameDisposed() {
		if (support != null) support.resetGenerators( false );
	}
}
