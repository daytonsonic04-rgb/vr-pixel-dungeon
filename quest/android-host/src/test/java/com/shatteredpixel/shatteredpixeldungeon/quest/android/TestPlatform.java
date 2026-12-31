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
import com.badlogic.gdx.ApplicationLogger;
import com.badlogic.gdx.Files;
import com.badlogic.gdx.Net;
import com.badlogic.gdx.Preferences;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.g2d.freetype.FreeType;
import com.badlogic.gdx.utils.Clipboard;
import com.badlogic.gdx.utils.GdxNativesLoader;
import com.badlogic.gdx.utils.Os;
import com.badlogic.gdx.utils.SharedLibraryLoader;

import java.io.File;
import java.io.PrintStream;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.function.Function;

/** Stands in for AndroidPlatform: real natives, assets and files, but a GL that draws nothing. */
class TestPlatform implements HostApplication.Platform {

	final File data;
	final FakeGl gl = new FakeGl();
	final List<String> errors = new CopyOnWriteArrayList<>();
	Function<HostApplication, ApplicationListener> game;
	Runnable disposed = () -> { };

	TestPlatform( File data ) {
		this.data = data;
	}

	@Override
	public void loadNatives() {
		SharedLibraryLoader.os = Os.valueOf( hostOs() );
		GdxNativesLoader.load();
		FreeType.initFreeType();
		//from here on the game takes the paths it takes on Android
		SharedLibraryLoader.os = Os.Android;
	}

	private static String hostOs() {
		String name = System.getProperty( "os.name" );
		return name.contains( "Mac" ) ? "MacOsX" : name.contains( "Windows" ) ? "Windows" : "Linux";
	}

	@Override public GlSurface createSurface() { return gl; }
	@Override public Net net() { return new HostNet( uri -> false ); }
	@Override public int apiVersion() { return 32; }
	@Override public Preferences preferences( String name ) { return new MapPreferences(); }
	@Override public ApplicationListener createGame( HostApplication app ) { return game.apply( app ); }
	@Override public void gameDisposed() { disposed.run(); }

	@Override
	public Files files() {
		File assets = new File( System.getProperty( "spdvr.assets" ) );
		return new Files() {
			@Override
			public FileHandle getFileHandle( String path, FileType type ) {
				switch (type) {
					case Internal: return new Handle( new File( path ), type, assets );
					case Local:    return new Handle( new File( path ), type, data );
					case Absolute: return new Handle( new File( path ), type, null );
					default:       throw new UnsupportedOperationException( type + " " + path );
				}
			}
			@Override public FileHandle classpath( String path ) { return new ClassHandle( path ); }
			@Override public FileHandle internal( String path ) { return getFileHandle( path, FileType.Internal ); }
			@Override public FileHandle external( String path ) { return getFileHandle( path, FileType.External ); }
			@Override public FileHandle absolute( String path ) { return getFileHandle( path, FileType.Absolute ); }
			@Override public FileHandle local( String path ) { return getFileHandle( path, FileType.Local ); }
			@Override public String getExternalStoragePath() { return null; }
			@Override public boolean isExternalStorageAvailable() { return false; }
			@Override public String getLocalStoragePath() { return data.getPath() + "/"; }
			@Override public boolean isLocalStorageAvailable() { return true; }
		};
	}

	private static class ClassHandle extends FileHandle {
		ClassHandle( String path ) { super( path, Files.FileType.Classpath ); }
	}

	/** resolves against a root folder, the way AndroidFileHandle does for local files */
	private static class Handle extends FileHandle {
		private final File root;

		Handle( File file, Files.FileType type, File root ) {
			super( file, type );
			this.root = root;
		}

		@Override public File file() { return root == null ? file : new File( root, file.getPath() ); }
		@Override public FileHandle child( String name ) { return new Handle( new File( file, name ), type, root ); }

		@Override
		public FileHandle sibling( String name ) {
			return new Handle( new File( file.getParentFile(), name ), type, root );
		}

		@Override
		public FileHandle parent() {
			File parent = file.getParentFile();
			return new Handle( parent == null ? new File( "" ) : parent, type, root );
		}

		@Override
		public FileHandle[] list() {
			String[] names = file().list();
			if (names == null) return new FileHandle[0];
			FileHandle[] result = new FileHandle[names.length];
			for (int i = 0; i < names.length; i++) result[i] = child( names[i] );
			return result;
		}

		@Override public boolean exists() { return file().exists(); }
		@Override public boolean isDirectory() { return file().isDirectory(); }
		@Override public long length() { return file().length(); }

		@Override
		public java.io.InputStream read() {
			try {
				return new java.io.FileInputStream( file() );
			} catch (java.io.IOException e) {
				throw new com.badlogic.gdx.utils.GdxRuntimeException( "Error reading file: " + file, e );
			}
		}
	}

	@Override
	public Clipboard clipboard() {
		return new Clipboard() {
			private String s;
			@Override public boolean hasContents() { return s != null; }
			@Override public String getContents() { return s; }
			@Override public void setContents( String content ) { s = content; }
		};
	}

	@Override
	public ApplicationLogger logger() {
		return new ApplicationLogger() {
			private void print( PrintStream out, String tag, String message, Throwable t ) {
				out.println( "[" + tag + "] " + message );
				if (t != null) t.printStackTrace( out );
			}
			@Override public void log( String tag, String message ) { print( System.out, tag, message, null ); }
			@Override public void log( String tag, String message, Throwable t ) { print( System.out, tag, message, t ); }
			@Override public void debug( String tag, String message ) { print( System.out, tag, message, null ); }
			@Override public void debug( String tag, String message, Throwable t ) { print( System.out, tag, message, t ); }

			@Override
			public void error( String tag, String message ) {
				errors.add( tag + ": " + message );
				print( System.out, tag, message, null );
			}

			@Override
			public void error( String tag, String message, Throwable t ) {
				errors.add( tag + ": " + message + ": " + t );
				print( System.out, tag, message, t );
			}
		};
	}

	static class MapPreferences implements Preferences {
		private final TreeMap<String, Object> map = new TreeMap<>();
		private Preferences set( String key, Object value ) { map.put( key, value ); return this; }
		@SuppressWarnings("unchecked")
		private <T> T value( String key, T def ) { return map.containsKey( key ) ? (T) map.get( key ) : def; }
		@Override public Preferences putBoolean( String key, boolean val ) { return set( key, val ); }
		@Override public Preferences putInteger( String key, int val ) { return set( key, val ); }
		@Override public Preferences putLong( String key, long val ) { return set( key, val ); }
		@Override public Preferences putFloat( String key, float val ) { return set( key, val ); }
		@Override public Preferences putString( String key, String val ) { return set( key, val ); }
		@Override public Preferences put( Map<String, ?> vals ) { map.putAll( vals ); return this; }
		@Override public boolean getBoolean( String key ) { return getBoolean( key, false ); }
		@Override public int getInteger( String key ) { return getInteger( key, 0 ); }
		@Override public long getLong( String key ) { return getLong( key, 0 ); }
		@Override public float getFloat( String key ) { return getFloat( key, 0 ); }
		@Override public String getString( String key ) { return getString( key, "" ); }
		@Override public boolean getBoolean( String key, boolean def ) { return value( key, def ); }
		@Override public int getInteger( String key, int def ) { return value( key, def ); }
		@Override public long getLong( String key, long def ) { return value( key, def ); }
		@Override public float getFloat( String key, float def ) { return value( key, def ); }
		@Override public String getString( String key, String def ) { return value( key, def ); }
		@Override public Map<String, ?> get() { return map; }
		@Override public boolean contains( String key ) { return map.containsKey( key ); }
		@Override public void clear() { map.clear(); }
		@Override public void remove( String key ) { map.remove( key ); }
		@Override public void flush() { }
	}
}
