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

import android.content.Context;
import android.content.ContextWrapper;
import android.content.Intent;
import android.net.ConnectivityManager;
import android.net.Uri;
import android.os.Build;
import android.os.Environment;

import com.badlogic.gdx.ApplicationListener;
import com.badlogic.gdx.ApplicationLogger;
import com.badlogic.gdx.Files;
import com.badlogic.gdx.Net;
import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.backends.android.AndroidClipboard;
import com.badlogic.gdx.backends.android.AndroidPreferences;
import com.badlogic.gdx.backends.android.DefaultAndroidFiles;
import com.badlogic.gdx.graphics.g2d.freetype.FreeType;
import com.badlogic.gdx.utils.Clipboard;
import com.badlogic.gdx.utils.GdxNativesLoader;

import java.io.File;

/** The Android side of {@link HostApplication}. Holds the application context only, never the Activity. */
class AndroidPlatform implements HostApplication.Platform {

	/** saves go to files/spd: Unity keeps things of its own in files, and the game tidies up what it finds in its root */
	static final String SAVE_FOLDER = "spd";

	private final Context context;
	private final GameLauncher launcher;

	AndroidPlatform( Context context, GameLauncher launcher ) {
		this.context = context.getApplicationContext();
		this.launcher = launcher;
	}

	@Override
	public void loadNatives() {
		GdxNativesLoader.load();
		FreeType.initFreeType();
	}

	@Override
	public GlSurface createSurface() {
		return new EglSurface();
	}

	@Override
	public Files files() {
		ContextWrapper wrapper = new ContextWrapper( context ) {
			@Override
			public File getFilesDir() {
				File dir = new File( super.getFilesDir(), SAVE_FOLDER );
				dir.mkdirs();
				return dir;
			}
		};
		return new SaveFiles( new DefaultAndroidFiles( context.getAssets(), wrapper, true ) );
	}

	@Override
	public Net net() {
		return new HostNet( this::openUri );
	}

	private boolean openUri( String uri ) {
		try {
			Intent intent = new Intent( Intent.ACTION_VIEW, Uri.parse( uri ) );
			intent.addFlags( Intent.FLAG_ACTIVITY_NEW_TASK );
			context.startActivity( intent );
			return true;
		} catch (RuntimeException e) {
			//no browser, or not allowed to
			logger().error( SpdHost.TAG, "cannot open " + uri, e );
			return false;
		}
	}

	@Override
	public Clipboard clipboard() {
		Clipboard system = new AndroidClipboard( context );
		//Android can refuse access while another window has the focus, which must not break a text field
		return new Clipboard() {
			private String own;

			@Override
			public boolean hasContents() {
				return getContents() != null;
			}

			@Override
			public String getContents() {
				try {
					String s = system.getContents();
					return s != null ? s : own;
				} catch (RuntimeException e) {
					return own;
				}
			}

			@Override
			public void setContents( String content ) {
				own = content;
				try {
					system.setContents( content );
				} catch (RuntimeException e) {
					logger().error( SpdHost.TAG, "clipboard not available", e );
				}
			}
		};
	}

	@Override
	public Preferences preferences( String name ) {
		return new AndroidPreferences( context.getSharedPreferences( name, Context.MODE_PRIVATE ) );
	}

	@Override
	public ApplicationLogger logger() {
		return new LogcatLogger();
	}

	@Override
	public int apiVersion() {
		return Build.VERSION.SDK_INT;
	}

	@Override
	public ApplicationListener createGame( HostApplication app ) {
		launcher.pictures = new PictureFolder( context );
		return launcher.create( app, this::unmeteredNetwork, backupFolder() );
	}

	@Override
	public void gameDisposed() {
		launcher.gameDisposed();
	}

	@SuppressWarnings("deprecation") //its replacement returns a folder that is ours alone
	private BackupFolder backupFolder() {
		return new BackupFolder(
				Environment.getExternalStorageDirectory().getAbsolutePath(),
				Environment.getExternalStoragePublicDirectory( Environment.DIRECTORY_DOCUMENTS ),
				context.getExternalFilesDir( null ) );
	}

	private boolean unmeteredNetwork() {
		try {
			ConnectivityManager manager = (ConnectivityManager) context.getSystemService( Context.CONNECTIVITY_SERVICE );
			return !manager.isActiveNetworkMetered();
		} catch (RuntimeException e) {
			//without the ACCESS_NETWORK_STATE permission. Only news and update checks ask, and both are off
			return false;
		}
	}
}
