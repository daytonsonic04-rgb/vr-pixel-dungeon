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

import com.watabou.utils.Bundle;

import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.nio.file.Files;
import java.util.Random;
import java.util.zip.GZIPOutputStream;

import static org.junit.Assert.assertArrayEquals;
import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertNotNull;
import static org.junit.Assert.assertNull;
import static org.junit.Assert.assertThrows;
import static org.junit.Assert.assertTrue;

public class BackupFolderTest {

	@Rule public TemporaryFolder temp = new TemporaryFolder();

	private static void write( BackupFolder folder, int value ) throws Exception {
		try (OutputStream out = folder.write( "backup.dat" )) {
			out.write( value );
		}
	}

	private static int read( BackupFolder folder ) throws Exception {
		try (InputStream in = folder.read( "backup.dat" )) {
			return in.read();
		}
	}

	/** what WndAndroidLocalBackupRestore does to show the name */
	private static String shown( String name ) {
		return name.substring( name.indexOf( "%3A" ) + 3 ).replaceAll( "%20", " " );
	}

	@Test
	public void writesAndReads() throws Exception {
		File storage = temp.getRoot();
		BackupFolder folder = new BackupFolder( storage.getAbsolutePath(), new File( storage, "Documents" ), null );
		assertNull( folder.find() );
		assertNull( folder.read( "backup.dat" ) );
		assertEquals( "Documents/VR Pixel Dungeon Backups", shown( folder.create() ) );
		assertEquals( folder.create(), folder.find() );
		assertNull( folder.read( "backup.dat" ) );
		write( folder, 7 );
		assertEquals( 7, read( folder ) );
	}

	/** FAILS IF: a backup made before the game was renamed can no longer be read, or wins over a newer one */
	@Test
	public void readsTheBackupOfTheOldName() throws Exception {
		File storage = temp.getRoot();
		File documents = new File( storage, "Documents" );
		BackupFolder folder = new BackupFolder( storage.getAbsolutePath(), documents, null );
		File old = new File( documents, "Shattered Backups/backup.dat" );
		assertTrue( old.getParentFile().mkdirs() );
		try (FileOutputStream out = new FileOutputStream( old )) {
			out.write( 5 );
		}
		assertTrue( old.setLastModified( System.currentTimeMillis() - 100_000 ) );
		folder.create();
		assertEquals( 5, read( folder ) );
		write( folder, 6 );
		assertEquals( 6, read( folder ) );
	}

	@Test
	public void fallsBackWhenTheFirstFileIsNotOurs() throws Exception {
		File storage = temp.getRoot();
		File documents = new File( storage, "Documents" );
		File own = new File( storage, "Android/data/x/files" );
		BackupFolder folder = new BackupFolder( storage.getAbsolutePath(), documents, own );
		folder.create();
		write( folder, 1 );
		File foreign = new File( documents, "VR Pixel Dungeon Backups/backup.dat" );
		assertTrue( foreign.setLastModified( System.currentTimeMillis() - 100_000 ) );
		assertTrue( foreign.setReadable( false, false ) && foreign.setWritable( false, false ) );

		assertNull( folder.read( "backup.dat" ) );
		write( folder, 2 );
		assertEquals( 2, read( folder ) );
		assertNotNull( folder.find() );
	}

	@Test
	public void survivesNoStorage() {
		BackupFolder folder = new BackupFolder( "/sdcard", null, null );
		assertNull( folder.create() );
		assertNull( folder.write( "backup.dat" ) );
	}

	/** how many bytes each opened file takes */
	private int space = Integer.MAX_VALUE;

	/** writes what still fits, then fails, like a full storage */
	private class Limited extends FileOutputStream {
		private int left = space;

		Limited( File file, boolean append ) throws IOException {
			super( file, append );
		}

		@Override
		public void write( byte[] data, int offset, int length ) throws IOException {
			int n = Math.min( left, length );
			super.write( data, offset, n );
			left -= n;
			if (n < length) throw new IOException( "No space left on device" );
		}

		//FileOutputStream does not lead these to the one above
		@Override public void write( byte[] data ) throws IOException { write( data, 0, data.length ); }
		@Override public void write( int b ) throws IOException { write( new byte[]{ (byte) b }, 0, 1 ); }
	}

	private BackupFolder limited( File... roots ) {
		return new BackupFolder( temp.getRoot().getAbsolutePath(), roots ) {
			@Override
			FileOutputStream open( File file, boolean append ) throws IOException {
				return new Limited( file, append );
			}
		};
	}

	/** too random to be compressed to less than the space the tests leave */
	private static Bundle bundle( long seed ) {
		Random random = new Random( seed );
		int[] values = new int[5000];
		for (int i = 0; i < values.length; i++) values[i] = random.nextInt();
		Bundle bundle = new Bundle();
		bundle.put( "values", values );
		return bundle;
	}

	/** as WndAndroidLocalBackupRestore does it: what Bundle.write returns is not looked at */
	private static void backup( BackupFolder folder, long seed ) throws Exception {
		try (OutputStream out = folder.write( "backup.dat" )) {
			Bundle.write( bundle( seed ), out );
		}
	}

	private static void assertReads( BackupFolder folder, long seed ) throws Exception {
		try (InputStream in = folder.read( "backup.dat" )) {
			assertArrayEquals( bundle( seed ).getIntArray( "values" ), Bundle.read( in ).getIntArray( "values" ) );
		}
	}

	private static File inFolder( File root ) {
		return new File( root, "VR Pixel Dungeon Backups/backup.dat" );
	}

	/** the backup is there, and nothing else is */
	private static void assertAlone( File root ) {
		assertArrayEquals( new String[]{ "backup.dat" }, inFolder( root ).getParentFile().list() );
	}

	/** FAILS IF: a backup that does not fit throws nothing, changes the old one by a byte or leaves its temporary file. */
	@Test
	public void fullStorageKeepsTheOldBackup() throws Exception {
		File root = temp.getRoot();
		BackupFolder folder = limited( root );
		backup( folder, 2 );
		int size = (int) inFolder( root ).length();
		backup( folder, 1 );
		byte[] before = Files.readAllBytes( inFolder( root ).toPath() );

		//at once, in the middle, and in the last byte, which GZIPOutputStream only writes when it is closed
		for (int fits : new int[]{ 0, size / 2, size - 1 }) {
			space = fits;
			assertThrows( "space for " + fits, Exception.class, () -> backup( folder, 2 ) );
			assertArrayEquals( "space for " + fits, before, Files.readAllBytes( inFolder( root ).toPath() ) );
			assertAlone( root );
		}
		assertReads( folder, 1 );
	}

	/**
	 * The window may fail before it writes, or after Bundle.write has only put out the header of the compression.
	 * FAILS IF: closing then is silent, changes the old backup by a byte or leaves the temporary file.
	 */
	@Test
	public void unfinishedBackupKeepsTheOldOne() throws Exception {
		File root = temp.getRoot();
		BackupFolder folder = limited( root );
		backup( folder, 1 );
		byte[] before = Files.readAllBytes( inFolder( root ).toPath() );
		for (boolean header : new boolean[]{ false, true }) {
			OutputStream out = folder.write( "backup.dat" );
			if (header) new GZIPOutputStream( out );
			assertThrows( IOException.class, out::close );
			assertThrows( IOException.class, out::close );
			assertArrayEquals( before, Files.readAllBytes( inFolder( root ).toPath() ) );
			assertAlone( root );
		}
	}

	/** FAILS IF: a good backup throws, does not replace the old one, does not read back equal or leaves its temporary file. */
	@Test
	public void goodBackupReplacesTheOldOne() throws Exception {
		File root = temp.getRoot();
		BackupFolder folder = limited( root );
		for (int seed = 1; seed <= 2; seed++) {
			backup( folder, seed );
			assertReads( folder, seed );
			assertAlone( root );
		}
	}

	/**
	 * The first file can be read here, so that only its age decides, and its folder would allow to replace it.
	 * FAILS IF: the backup is not in the second folder, read() does not find it, or the first file changes.
	 */
	@Test
	public void fileThatIsNotWritableSendsTheBackupToTheSecondFolder() throws Exception {
		File documents = temp.newFolder( "documents" ), own = temp.newFolder( "own" );
		BackupFolder folder = limited( documents, own );
		backup( folder, 1 );
		byte[] before = Files.readAllBytes( inFolder( documents ).toPath() );
		assertTrue( inFolder( documents ).setLastModified( System.currentTimeMillis() - 100_000 ) );
		assertTrue( inFolder( documents ).setWritable( false, false ) );

		backup( folder, 2 );
		assertTrue( inFolder( own ).isFile() );
		assertReads( folder, 2 );
		assertArrayEquals( before, Files.readAllBytes( inFolder( documents ).toPath() ) );
		assertAlone( documents );
		assertAlone( own );
	}

	/** FAILS IF: any close() is silent although the file could not be renamed, or the temporary file stays. */
	@Test
	public void failedRenameIsReported() throws Exception {
		File root = temp.getRoot();
		OutputStream out = limited( root ).write( "backup.dat" );
		out.write( 1 );
		//a folder that holds something cannot be replaced by a file
		assertTrue( new File( inFolder( root ), "x" ).mkdirs() );
		assertThrows( IOException.class, out::close );
		assertThrows( IOException.class, out::close );
		assertTrue( inFolder( root ).isDirectory() );
		assertAlone( root );
	}
}
