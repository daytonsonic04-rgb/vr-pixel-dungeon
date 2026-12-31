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

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.zip.GZIPInputStream;

/**
 * Where the game's "backup and restore" window keeps its file. The first choice is the shared Documents folder, which
 * outlives an uninstall and shows up over USB, and into which an app may write its own files without a permission.
 * The second is the app's own external folder. Of files made by a previous install Android hides the first kind from
 * us, so reading takes the newest one that can be opened, and writing falls back in the same way.
 */
class BackupFolder {

	static final String NAME = "VR Pixel Dungeon Backups";
	/** the name before the game was renamed. Only read from */
	private static final String OLD_NAME = "Shattered Backups";

	/** WndAndroidLocalBackupRestore shows what follows this, as it expects a document URI */
	private static final String PREFIX = "file%3A";

	private final File[] roots;
	private final String storageRoot;

	/** @param storageRoot cut from the path shown to the user */
	BackupFolder( String storageRoot, File... roots ) {
		this.storageRoot = storageRoot;
		this.roots = roots;
	}

	/** opens a file for writing; tests put a failing one in its place */
	FileOutputStream open( File file, boolean append ) throws IOException {
		return new FileOutputStream( file, append );
	}

	/** the name of the folder in use, or null if there is none yet */
	String find() {
		for (File root : roots) {
			if (root == null) continue;
			File dir = new File( root, NAME );
			if (dir.isDirectory()) return name( dir );
		}
		return null;
	}

	String create() {
		for (File root : roots) {
			if (root == null) continue;
			File dir = new File( root, NAME );
			if (dir.isDirectory() || dir.mkdirs()) return name( dir );
		}
		return null;
	}

	private String name( File dir ) {
		String path = dir.getAbsolutePath();
		if (path.startsWith( storageRoot )) path = path.substring( storageRoot.length() );
		if (path.startsWith( "/" )) path = path.substring( 1 );
		return PREFIX + path.replace( " ", "%20" );
	}

	InputStream read( String fileName ) {
		InputStream best = null;
		long bestTime = Long.MIN_VALUE;
		for (File root : roots) for (String name : new String[]{ NAME, OLD_NAME }) {
			if (root == null) continue;
			File file = new File( new File( root, name ), fileName );
			if (!file.isFile() || (best != null && file.lastModified() <= bestTime)) continue;
			try {
				InputStream in = new FileInputStream( file );
				if (best != null) best.close();
				best = in;
				bestTime = file.lastModified();
			} catch (IOException e) {
				//belongs to an earlier install, or was removed just now
			}
		}
		return best;
	}

	/**
	 * The old file is only replaced when the stream is closed after everything was written. The window does not look at
	 * what Bundle.write returns, but closes the stream once more, so every close() after a failure throws.
	 */
	OutputStream write( String fileName ) {
		for (File root : roots) {
			if (root == null) continue;
			File dir = new File( root, NAME );
			if (!dir.isDirectory() && !dir.mkdirs()) continue;
			try {
				File target = new File( dir, fileName );
				//fails for the file of an earlier install, which could not be replaced at the end either
				boolean isNew = !target.exists();
				open( target, true ).close();
				if (isNew) target.delete();
				return new BackupStream( target, new File( dir, fileName + ".tmp" ) );
			} catch (IOException e) {
				//try the next one
			}
		}
		return null;
	}

	private class BackupStream extends OutputStream {

		private final File target, temp;
		private final FileOutputStream out;
		private IOException failure;
		private boolean closed;

		BackupStream( File target, File temp ) throws IOException {
			this.target = target;
			this.temp = temp;
			out = open( temp, false );
		}

		@Override
		public void write( int b ) throws IOException {
			write( new byte[]{ (byte) b }, 0, 1 );
		}

		@Override
		public void write( byte[] data, int offset, int length ) throws IOException {
			//nothing may follow a part that is missing
			check();
			if (closed) throw new IOException( "already closed: " + target );
			try {
				out.write( data, offset, length );
			} catch (IOException e) {
				failure = e;
				throw e;
			}
		}

		@Override
		public void close() throws IOException {
			if (!closed) {
				closed = true;
				try (FileOutputStream file = out) {
					if (failure == null) file.getFD().sync();
				} catch (IOException e) {
					if (failure == null) failure = e;
				}
				try {
					if (failure == null) {
						checkComplete();
						if (!temp.renameTo( target )) throw new IOException( "cannot be replaced" );
					}
				} catch (IOException e) {
					failure = e;
				}
				if (failure != null) temp.delete();
			}
			check();
		}

		/** the window also closes the stream when it failed before or while writing, which is no failure of the file */
		private void checkComplete() throws IOException {
			if (temp.length() == 0) throw new IOException( "nothing was written" );
			try (InputStream in = new FileInputStream( temp )) {
				if (in.read() != 0x1f || in.read() != 0x8b) return;
			}
			//compressed, as every backup of the game: reading to the end fails if a part is missing
			try (InputStream in = new GZIPInputStream( new FileInputStream( temp ) )) {
				byte[] buffer = new byte[8192];
				while (in.read( buffer ) != -1);
			}
		}

		private void check() throws IOException {
			if (failure != null) throw new IOException( "not written completely: " + target, failure );
		}
	}
}
