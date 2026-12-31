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
import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.files.FileHandle;
import com.watabou.utils.Bundle;
import com.watabou.utils.FileUtils;

import org.junit.After;
import org.junit.Before;
import org.junit.Rule;
import org.junit.Test;
import org.junit.rules.TemporaryFolder;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.util.Random;
import java.util.TreeSet;

import static org.junit.Assert.assertArrayEquals;
import static org.junit.Assert.assertEquals;
import static org.junit.Assert.assertFalse;
import static org.junit.Assert.assertThrows;
import static org.junit.Assert.assertTrue;

/** The game's own FileUtils and Bundle on {@link SaveFiles}, with a storage that is full after some bytes. */
public class SaveFilesTest {

	private static final int NEVER = Integer.MAX_VALUE;

	@Rule public TemporaryFolder temp = new TemporaryFolder();

	/** how many bytes each opened file takes */
	private int space = NEVER;
	private boolean syncFails;
	private int opened, synced;

	/** writes what still fits, then fails, like a full storage */
	private class Limited extends FileOutputStream {
		private int left = space;

		Limited( File file, boolean append ) throws IOException {
			super( file, append );
			opened++;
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

	@Before
	public void setUp() {
		Files plain = new TestPlatform( temp.getRoot() ).files();
		Gdx.files = new SaveFiles( plain ) {
			@Override
			FileOutputStream open( File file, boolean append ) throws IOException {
				return new Limited( file, append );
			}

			@Override
			void sync( FileOutputStream out ) throws IOException {
				synced++;
				if (syncFails) throw new IOException( "I/O error" );
				super.sync( out );
			}
		};
		FileUtils.setDefaultFileProperties( Files.FileType.Local, "" );
	}

	@After
	public void tearDown() {
		Gdx.files = null;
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

	private File onDisk( String name ) {
		return new File( temp.getRoot(), name );
	}

	private byte[] bytes( String name ) throws IOException {
		return java.nio.file.Files.readAllBytes( onDisk( name ).toPath() );
	}

	private void assertReads( long seed, String name ) throws IOException {
		assertArrayEquals( bundle( seed ).getIntArray( "values" ), FileUtils.bundleFromFile( name ).getIntArray( "values" ) );
	}

	/** FAILS IF: a save that does not fit, or cannot be synced, throws nothing or changes the save before it by a byte. */
	@Test
	public void failedWriteKeepsTheOldSave() throws Exception {
		for (String name : new String[]{ "badges.dat", "game1/game.dat" }) {
			space = NEVER;
			FileUtils.bundleToFile( name, bundle( 1 ) );
			byte[] before = bytes( name );

			//at once, in the middle, and in the last byte, which GZIPOutputStream only writes when it is closed
			FileUtils.bundleToFile( "size.dat", bundle( 2 ) );
			int size = bytes( "size.dat" ).length;
			for (int fits : new int[]{ 0, 5000, size - 1 }) {
				space = fits;
				assertThrows( IOException.class, () -> FileUtils.bundleToFile( name, bundle( 2 ) ) );
				assertArrayEquals( name + " with space for " + fits, before, bytes( name ) );
			}

			space = NEVER;
			syncFails = true;
			assertThrows( IOException.class, () -> FileUtils.bundleToFile( name, bundle( 2 ) ) );
			syncFails = false;
			assertArrayEquals( name + " without a sync", before, bytes( name ) );
			assertReads( 1, name );
		}
	}

	/**
	 * The defect itself, on handles that write as libGDX's do.
	 * FAILS IF: the old save survives here too, as the test above would then prove nothing.
	 */
	@Test
	public void plainHandlesLoseTheOldSave() throws Exception {
		FileUtils.bundleToFile( "game1/game.dat", bundle( 1 ) );
		Files plain = new TestPlatform( temp.getRoot() ).files();
		Gdx.files = new SaveFiles( plain ) {
			@Override
			public FileHandle local( String path ) {
				return new FileHandle( new File( temp.getRoot(), path ) ) {
					@Override
					public OutputStream write( boolean append ) {
						try {
							return new Limited( file(), append );
						} catch (IOException e) {
							throw new AssertionError( e );
						}
					}
				};
			}
		};
		space = 5000;
		FileUtils.bundleToFile( "game1/game.dat", bundle( 2 ) );
		assertEquals( 5000, onDisk( "game1/game.dat" ).length() );
		assertThrows( IOException.class, () -> FileUtils.bundleFromFile( "game1/game.dat" ) );
	}

	/** FAILS IF: a save does not read back equal, is not in the storage folder, is not synced or leaves its temporary file. */
	@Test
	public void saveReplacesTheOldOne() throws Exception {
		for (String name : new String[]{ "badges.dat", "game1/game.dat" }) {
			FileUtils.bundleToFile( name, bundle( 1 ) );
			assertTrue( onDisk( name ).isFile() );
			assertReads( 1, name );
			synced = 0;
			FileUtils.bundleToFile( name, bundle( 2 ) );
			assertEquals( 1, synced );
			assertReads( 2, name );
			assertFalse( onDisk( name + ".spdtmp" ).exists() );
		}
	}

	/** FAILS IF: a new file that did not fit stays behind cut, or closing its stream again deletes what came after it. */
	@Test
	public void failedNewFileIsRemoved() throws Exception {
		space = 5000;
		assertThrows( IOException.class, () -> FileUtils.bundleToFile( "game1/depth1.dat", bundle( 1 ) ) );
		assertFalse( onDisk( "game1/depth1.dat" ).exists() );

		OutputStream out = Gdx.files.local( "game1/depth1.dat" ).write( false );
		assertThrows( IOException.class, () -> out.write( new byte[6000] ) );
		assertThrows( IOException.class, out::close );
		space = NEVER;
		FileUtils.bundleToFile( "game1/depth1.dat", bundle( 1 ) );
		assertThrows( IOException.class, out::close );
		assertReads( 1, "game1/depth1.dat" );
	}

	/** FAILS IF: the game's clean-up at its start leaves a broken temporary file, or changes the good save next to it. */
	@Test
	public void cleanUpRemovesTheBrokenTempFile() throws Exception {
		for (String name : new String[]{ "badges.dat", "game1/game.dat" }) {
			space = NEVER;
			FileUtils.bundleToFile( name, bundle( 1 ) );
			byte[] before = bytes( name );
			//left by an earlier run, so that the failed write does not remove it
			java.nio.file.Files.write( onDisk( name + ".spdtmp" ).toPath(), new byte[]{ 1 } );
			space = 5000;
			assertThrows( IOException.class, () -> FileUtils.bundleToFile( name, bundle( 2 ) ) );
			assertEquals( 5000, onDisk( name + ".spdtmp" ).length() );

			assertTrue( FileUtils.cleanTempFiles() );
			assertFalse( onDisk( name + ".spdtmp" ).exists() );
			assertArrayEquals( before, bytes( name ) );
		}
	}

	/** FAILS IF: a complete temporary file, left when the game ended between delete and rename, does not become the save. */
	@Test
	public void cleanUpRestoresFromTheTempFile() throws Exception {
		FileUtils.bundleToFile( "game1/game.dat", bundle( 1 ) );
		assertTrue( onDisk( "game1/game.dat" ).renameTo( onDisk( "game1/game.dat.spdtmp" ) ) );
		assertTrue( FileUtils.cleanTempFiles() );
		assertReads( 1, "game1/game.dat" );
		assertFalse( onDisk( "game1/game.dat.spdtmp" ).exists() );
	}

	/** FAILS IF: a path is not relative to the storage folder, list() misses files, or a move changes or copies the data. */
	@Test
	public void handlesInSubFolders() throws Exception {
		FileHandle a = Gdx.files.local( "game1/a.dat" );
		a.writeBytes( new byte[]{ 1, 2, 3 }, false );
		Gdx.files.getFileHandle( "game1/b.dat", Files.FileType.Local ).writeBytes( new byte[]{ 4 }, false );
		assertEquals( "game1/a.dat", a.path() );
		assertEquals( Files.FileType.Local, a.type() );
		assertEquals( onDisk( "game1/a.dat" ), a.file() );
		assertEquals( "game1", a.parent().path() );
		assertEquals( "", a.parent().parent().path() );
		assertEquals( "game1/b.dat", a.sibling( "b.dat" ).path() );
		assertEquals( 1, a.sibling( "b.dat" ).length() );

		FileHandle[] root = Gdx.files.local( "" ).list();
		assertEquals( 1, root.length );
		assertEquals( "game1", root[0].path() );
		assertTrue( root[0].isDirectory() );
		TreeSet<String> paths = new TreeSet<>();
		for (FileHandle file : root[0].list()) {
			assertTrue( file.exists() );
			assertEquals( onDisk( file.path() ).lastModified(), file.lastModified() );
			paths.add( file.path() );
		}
		assertEquals( "[game1/a.dat, game1/b.dat]", paths.toString() );

		opened = 0;
		//over another file, and into a folder that does not exist yet
		a.moveTo( a.sibling( "b.dat" ) );
		assertEquals( "renamed, not copied", 0, opened );
		assertFalse( onDisk( "game1/a.dat" ).exists() );
		assertArrayEquals( new byte[]{ 1, 2, 3 }, bytes( "game1/b.dat" ) );
		a.sibling( "b.dat" ).moveTo( Gdx.files.local( "game2/c.dat" ) );
		assertFalse( onDisk( "game1/b.dat" ).exists() );
		assertArrayEquals( new byte[]{ 1, 2, 3 }, bytes( "game2/c.dat" ) );
		//into a folder that does
		Gdx.files.local( "game2/c.dat" ).moveTo( Gdx.files.local( "game1" ) );
		assertArrayEquals( new byte[]{ 1, 2, 3 }, bytes( "game1/c.dat" ) );
		assertTrue( Gdx.files.local( "game1/c.dat" ).delete() );
		assertFalse( onDisk( "game1/c.dat" ).exists() );
	}

	/** FAILS IF: a move that has to copy deletes its source although the copy could not be written or synced. */
	@Test
	public void failedCopyKeepsTheSource() throws Exception {
		Gdx.files.local( "a.dat" ).writeBytes( new byte[]{ 1, 2, 3 }, false );
		syncFails = true;
		//its folder does not exist, so it cannot be renamed
		assertThrows( RuntimeException.class, () -> Gdx.files.local( "a.dat" ).moveTo( Gdx.files.local( "game1/a.dat" ) ) );
		assertArrayEquals( new byte[]{ 1, 2, 3 }, bytes( "a.dat" ) );
		assertFalse( onDisk( "game1/a.dat" ).exists() );
	}

	/**
	 * FAILS IF: appending or buffering loses data, a good stream cannot be closed again, any close() after a failure is
	 * silent, or a failed append deletes what the file held before.
	 */
	@Test
	public void appendsAndBuffers() throws Exception {
		FileHandle file = Gdx.files.local( "game1/log.txt" );
		for (int buffer : new int[]{ 0, 4 }) {
			space = NEVER;
			try (OutputStream out = file.write( false )) { out.write( 'a' ); }
			OutputStream out = buffer == 0 ? file.write( true ) : file.write( true, buffer );
			out.write( "bcdefg".getBytes( StandardCharsets.UTF_8 ) );
			out.write( 'h' );
			out.close();
			out.close();
			out.close();
			assertEquals( "abcdefgh", file.readString() );

			space = 2;
			OutputStream full = buffer == 0 ? file.write( true ) : file.write( true, buffer );
			if (buffer == 0) assertThrows( IOException.class, () -> full.write( new byte[]{ 'i', 'j', 'k' } ) );
			else full.write( new byte[]{ 'i', 'j', 'k' } );
			for (int i = 0; i < 3; i++) assertThrows( IOException.class, full::close );
			assertEquals( "abcdefghij", file.readString() );
		}
	}
}
