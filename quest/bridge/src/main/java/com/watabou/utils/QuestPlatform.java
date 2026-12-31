/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.watabou.utils;

import com.badlogic.gdx.graphics.g2d.BitmapFont;
import com.badlogic.gdx.graphics.g2d.freetype.FreeTypeFontGenerator;

import java.io.InputStream;
import java.io.OutputStream;

/**
 * What the game takes for its platform when it runs behind the bridge. The host's own support does the work, above all
 * for fonts, but vibration goes to the client, and so does the keyboard, which is part of the VR world.
 */
public class QuestPlatform extends PlatformSupport {

	public interface Client {
		void vibrate( int millis );
	}

	private final PlatformSupport host;
	private final Client client;
	private final boolean debug;

	public QuestPlatform( PlatformSupport host, Client client, boolean debug ) {
		this.host = host;
		this.client = client;
		this.debug = debug;
	}

	//the controllers always can
	@Override public boolean supportsVibration() { return true; }
	@Override public void vibrate( int millis ) { client.vibrate( millis ); }

	//the bridge looks for an active text field itself, see TextInput in the protocol
	@Override public void setOnscreenKeyboardVisible( boolean value, boolean multiline ) {}

	//there is no window that could fill a screen, nor bars or cutouts
	@Override public boolean supportsFullScreen() { return false; }
	@Override public RectF getSafeInsets( int level ) { return new RectF(); }
	@Override public RectF getDisplayCutout() { return new RectF(); }

	@Override public void updateDisplaySize() { host.updateDisplaySize(); }
	@Override public void updateSystemUI() { host.updateSystemUI(); }
	@Override public boolean connectedToUnmeteredNetwork() { return host.connectedToUnmeteredNetwork(); }
	@Override public void setHonorSilentSwitch( boolean value ) { host.setHonorSilentSwitch( value ); }

	//test bots press every button they meet, and must never open pages on the user's computer
	@Override
	public boolean openURI( String uri ) {
		if (debug) {
			System.err.println( "debug: link not opened: " + uri );
			return true;
		}
		return host.openURI( uri );
	}

	@Override public String getExternalDataFolder( String name ) { return host.getExternalDataFolder( name ); }

	@Override
	public void createExternalDataFolder( String name, FolderCreationCallback callback ) {
		host.createExternalDataFolder( name, callback );
	}

	@Override
	public InputStream readExternalDataFile( String folder, String file ) {
		return host.readExternalDataFile( folder, file );
	}

	@Override
	public OutputStream writeExternalDataFile( String folder, String file ) {
		return host.writeExternalDataFile( folder, file );
	}

	@Override public void setupFontGenerators( int pageSize, boolean systemFont ) { host.setupFontGenerators( pageSize, systemFont ); }
	@Override public void resetGenerators() { host.resetGenerators(); }
	@Override public void resetGenerators( boolean setupAfter ) { host.resetGenerators( setupAfter ); }
	@Override public void reloadGenerators() { host.reloadGenerators(); }
	@Override protected FreeTypeFontGenerator getGeneratorForString( String input ) { return host.getGeneratorForString( input ); }
	@Override public String[] splitforTextBlock( String text, boolean multiline ) { return host.splitforTextBlock( text, multiline ); }

	@Override
	public BitmapFont getFont( int size, String text, boolean flipped, boolean border ) {
		return host.getFont( size, text, flipped, border );
	}
}
