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

import com.badlogic.gdx.Files;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.utils.GdxRuntimeException;

import java.io.BufferedOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;

/**
 * The files of the platform, but a local file that could not be written completely says so. The game writes a save to a
 * temporary file and then replaces the good one with it, and Bundle.write only returns false when that writing failed,
 * which nobody looks at: with a full storage, a cut file took the place of the good one. Its caller does close the
 * stream once more, so here every close() after a failure throws, and that is before the good file is deleted.
 */
class SaveFiles implements Files {

	private final Files files;

	SaveFiles( Files files ) {
		this.files = files;
	}

	/** opens a file for writing; tests put a failing one in its place */
	FileOutputStream open( File file, boolean append ) throws IOException {
		return new FileOutputStream( file, append );
	}

	/** has the data written to the storage itself, so that it is there before the old file is deleted */
	void sync( FileOutputStream out ) throws IOException {
		out.getFD().sync();
	}

	@Override
	public FileHandle getFileHandle( String path, FileType type ) {
		return type == FileType.Local ? local( path ) : files.getFileHandle( path, type );
	}

	@Override
	public FileHandle local( String path ) {
		return new Handle( new File( path.replace( '\\', '/' ) ) );
	}

	@Override public FileHandle classpath( String path ) { return files.classpath( path ); }
	@Override public FileHandle internal( String path ) { return files.internal( path ); }
	@Override public FileHandle external( String path ) { return files.external( path ); }
	@Override public FileHandle absolute( String path ) { return files.absolute( path ); }
	@Override public String getExternalStoragePath() { return files.getExternalStoragePath(); }
	@Override public boolean isExternalStorageAvailable() { return files.isExternalStorageAvailable(); }
	@Override public String getLocalStoragePath() { return files.getLocalStoragePath(); }
	@Override public boolean isLocalStorageAvailable() { return files.isLocalStorageAvailable(); }

	/** as AndroidFileHandle for local files: the path stays relative, only file() is in the storage folder */
	private class Handle extends FileHandle {

		Handle( File file ) {
			super( file, FileType.Local );
		}

		@Override
		public File file() {
			return new File( getLocalStoragePath(), file.getPath() );
		}

		@Override
		public FileHandle child( String name ) {
			name = name.replace( '\\', '/' );
			return new Handle( file.getPath().isEmpty() ? new File( name ) : new File( file, name ) );
		}

		@Override
		public FileHandle sibling( String name ) {
			if (file.getPath().isEmpty()) throw new GdxRuntimeException( "Cannot get the sibling of the root." );
			return new Handle( new File( file.getParent(), name.replace( '\\', '/' ) ) );
		}

		@Override
		public FileHandle parent() {
			File parent = file.getParentFile();
			return new Handle( parent == null ? new File( "" ) : parent );
		}

		@Override
		public OutputStream write( boolean append ) {
			parent().mkdirs();
			File target = file();
			boolean isNew = !target.exists();
			try {
				return new SaveStream( target, append, isNew );
			} catch (IOException e) {
				throw writeError( e );
			}
		}

		@Override
		public OutputStream write( boolean append, int bufferSize ) {
			OutputStream stream = write( append );
			//the plain one is silent when it is closed a second time
			return new BufferedOutputStream( stream, bufferSize ) {
				@Override
				public void close() throws IOException {
					try {
						flush();
					} finally {
						stream.close();
					}
				}
			};
		}

		/** the original swallows what close() throws, and moveTo would then delete the only good copy */
		@Override
		public void write( InputStream input, boolean append ) {
			try (InputStream in = input; OutputStream out = write( append )) {
				byte[] buffer = new byte[8192];
				int n;
				while ((n = in.read( buffer )) != -1) out.write( buffer, 0, n );
			} catch (IOException e) {
				throw writeError( e );
			}
		}

		/** the original copies local files, which needs the space twice and is not over in one step */
		@Override
		public void moveTo( FileHandle dest ) {
			if (!dest.isDirectory() && file().renameTo( dest.file() )) return;
			super.moveTo( dest );
		}

		private GdxRuntimeException writeError( IOException e ) {
			return new GdxRuntimeException( "Error writing file: " + file + " (" + type + ")", e );
		}
	}

	private class SaveStream extends OutputStream {

		private final File file;
		private final boolean isNew;
		private final FileOutputStream out;
		private IOException failure;
		private boolean closed;

		SaveStream( File file, boolean append, boolean isNew ) throws IOException {
			this.file = file;
			this.isNew = isNew;
			out = open( file, append );
		}

		@Override
		public void write( int b ) throws IOException {
			write( new byte[]{ (byte) b }, 0, 1 );
		}

		@Override
		public void write( byte[] data, int offset, int length ) throws IOException {
			//nothing may follow a part that is missing
			check();
			if (closed) throw new IOException( "already closed: " + file );
			try {
				out.write( data, offset, length );
			} catch (IOException e) {
				failure = e;
				throw e;
			}
		}

		@Override
		public void flush() throws IOException {
			check();
			if (closed) return;
			try {
				out.flush();
			} catch (IOException e) {
				failure = e;
				throw e;
			}
		}

		@Override
		public void close() throws IOException {
			if (!closed) {
				closed = true;
				try {
					if (failure == null) {
						out.flush();
						sync( out );
					}
				} catch (IOException e) {
					failure = e;
				}
				try {
					out.close();
				} catch (IOException e) {
					if (failure == null) failure = e;
				}
				//a cut file must not pass for a save. One that was there before is not ours to delete
				if (failure != null && isNew) file.delete();
			}
			check();
		}

		private void check() throws IOException {
			if (failure != null) throw new IOException( "not written completely: " + file, failure );
		}
	}
}
