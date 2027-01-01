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

import java.io.BufferedInputStream;
import java.io.Closeable;
import java.io.DataInputStream;
import java.io.IOException;
import java.io.OutputStream;
import java.net.InetAddress;
import java.net.Socket;
import java.net.SocketTimeoutException;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.util.function.BooleanSupplier;

/** A client of the bridge, which decodes every message into a World. */
class Client implements Closeable {

	/** a host that sends nothing for that long hangs, however busy the machine is */
	private static final long SILENCE = 60_000_000_000L;

	static Client last;

	final World world = new World();
	Meter meter;
	private final Socket socket;
	private final DataInputStream in;
	private final OutputStream out;

	Client( int port, String token ) throws IOException {
		last = this;
		socket = new Socket( InetAddress.getByName( "127.0.0.1" ), port );
		socket.setTcpNoDelay( true );
		in = new DataInputStream( new BufferedInputStream( socket.getInputStream(), 1 << 16 ) );
		out = socket.getOutputStream();
		send( 1, b().putShort( (short)1 ), token );
	}

	private static ByteBuffer b() {
		return ByteBuffer.allocate( 64 ).order( ByteOrder.LITTLE_ENDIAN );
	}

	private void send( int type, ByteBuffer head, String s, int... tail ) throws IOException {
		byte[] text = s == null ? null : s.getBytes( StandardCharsets.UTF_8 );
		int n = 1 + head.position() + (text == null ? 0 : 2 + text.length) + tail.length;
		ByteBuffer m = ByteBuffer.allocate( 4 + n ).order( ByteOrder.LITTLE_ENDIAN );
		m.putInt( n ).put( (byte)type ).put( head.array(), 0, head.position() );
		if (text != null) m.putShort( (short)text.length ).put( text );
		for (int t : tail) m.put( (byte)t );
		out.write( m.array() );
	}

	void cell( int cell, int button ) throws IOException { send( 2, b().putInt( cell ).put( (byte)button ), null ); }

	void pointer( int phase, float x, float y ) throws IOException { pointer( phase, 0, x, y ); }

	void pointer( int phase, int button, float x, float y ) throws IOException {
		send( 3, b().put( (byte)phase ).put( (byte)0 ).put( (byte)button ).putFloat( x ).putFloat( y ), null );
	}

	void click( float x, float y ) throws IOException {
		pointer( 0, x, y );
		ticks( 3 );
		pointer( 1, x, y );
		ticks( 3 );
	}

	void scroll( float x, float y, float amount ) throws IOException { send( 4, b().putFloat( x ).putFloat( y ).putFloat( amount ), null ); }
	void action( String name, boolean pressed ) throws IOException { send( 5, b(), name, pressed ? 1 : 0 ); }

	void tap( String name ) throws IOException {
		action( name, true );
		action( name, false );
	}

	void step( int dx, int dy ) throws IOException { send( 6, b().put( (byte)dx ).put( (byte)dy ), null ); }
	void text( int kind, String s ) throws IOException { send( 7, b().put( (byte)kind ), s ); }
	void lifecycle( int what ) throws IOException { send( 8, b().put( (byte)what ), null ); }
	void uiSize( int w, int h, float density ) throws IOException { send( 9, b().putShort( (short)w ).putShort( (short)h ).putFloat( density ), null ); }
	void quickSlot( int slot, int mode ) throws IOException { send( 10, b().put( (byte)slot ).put( (byte)mode ), null ); }
	void pickUp() throws IOException { send( 12, b(), null ); }
	void debugOnly( String command ) throws IOException { send( 100, b(), command ); }

	/** sends a command and waits for its answer, which has to be a good one */
	String debug( String command ) throws IOException {
		int answered = world.debugAnswers.size();
		debugOnly( command );
		await( command, 60, () -> world.debugAnswers.size() > answered );
		String a = world.debugAnswers.get( answered );
		if (!a.startsWith( "1 " )) throw new Failure( "refused: " + a );
		return a.substring( 2 );
	}

	/** Until the host has done all that was sent so far. Ticks alone do not tell: old ones may still wait to be read. */
	void sync() throws IOException {
		debug( "stats" );
		ticks( 3 );
	}

	/** reads one message; false if none came within the time */
	private boolean read( int timeoutMs ) throws IOException {
		if (in.available() < 4) {
			socket.setSoTimeout( Math.max( 1, timeoutMs ) );
			in.mark( 1 );
			try {
				if (in.read() < 0) throw new IOException( "the host closed the connection" );
			} catch (SocketTimeoutException e) {
				return false;
			}
			in.reset();
		}
		socket.setSoTimeout( 10000 );
		int n = Integer.reverseBytes( in.readInt() );
		Failure.unless( n >= 1 && n < 64 << 20, "frame length " + n );
		int type = in.readUnsignedByte();
		byte[] data = new byte[n - 1];
		in.readFully( data );
		if (meter != null) meter.read( type, n + 4 );
		world.message( type, ByteBuffer.wrap( data ).order( ByteOrder.LITTLE_ENDIAN ) );
		return true;
	}

	/** takes whole ticks until the condition holds */
	void await( String what, double seconds, BooleanSupplier condition ) throws IOException {
		long end = System.nanoTime() + (long)(seconds * 1e9);
		long heard = System.nanoTime();
		while (true) {
			if (world.betweenTicks && condition.getAsBoolean()) return;
			long left = (end - System.nanoTime()) / 1_000_000;
			if (left <= 0) throw new Failure( "timeout after " + seconds + " s: " + what + " (" + world.summary() + ")" );
			if (read( (int)Math.min( left, 30000 ) )) heard = System.nanoTime();
			else if (System.nanoTime() - heard > SILENCE) throw new Failure( "the host is silent while waiting for " + what + " (" + world.summary() + ")" );
		}
	}

	void ticks( int n ) throws IOException {
		int until = world.ticks + n;
		await( n + " ticks", 20, () -> world.ticks >= until );
	}

	void seconds( double s ) throws IOException {
		long end = System.nanoTime() + (long)(s * 1e9);
		await( "time", s + 20, () -> System.nanoTime() >= end );
	}

	/** in the dungeon, the hero can act, and no window is in the way */
	void ready() throws IOException {
		await( "the hero to be ready", 60, () -> world.inGame && world.levelSerial > 0 && world.ready && world.chars.size() > 0 && world.region( 1 ) != null );
		//the buttons of the toolbar notice it a frame later
		ticks( 3 );
	}

	/** starts a game and goes through the introduction */
	void newGame( String cls, String seed ) throws IOException {
		int serial = world.levelSerial;
		debug( "newgame " + cls + " " + seed );
		enter( serial );
	}

	/** goes on with what was saved */
	void load( int slot ) throws IOException {
		int serial = world.levelSerial;
		debug( "load " + slot );
		enter( serial );
	}

	void goTo( int depth ) throws IOException {
		int serial = world.levelSerial;
		debug( "goto " + depth );
		enter( serial );
		Failure.unless( world.depth == depth, "went to " + depth + " and got to " + world.depth );
	}

	/** taps on until a new level is there */
	private void enter( int serial ) throws IOException {
		long end = System.nanoTime() + 90_000_000_000L;
		while (world.levelSerial == serial || !world.inGame || !world.ready) {
			Failure.unless( System.nanoTime() < end, "no new level: " + world.summary() );
			if (world.scene.equals( "InterlevelScene" )) tap( "wait" );
			ticks( 6 );
		}
		//the picture may come later than the world
		await( "the picture of the dungeon", 60, () -> world.region( 1 ) != null );
		ticks( 3 );
	}

	/** closes windows with the back key */
	void closeWindows() throws IOException {
		for (int i = 0; i < 10 && world.topWindow() != null; i++) {
			//pressed twice for one window, the key opens the game's menu
			World.Region top = world.topWindow();
			tap( "back" );
			long end = System.nanoTime() + 5_000_000_000L;
			await( "a window to close", 20, () -> world.topWindow() == null || world.topWindow().id != top.id || System.nanoTime() > end );
			sync();
			ticks( 6 );
		}
		Failure.unless( world.topWindow() == null, "a window stays open: " + world.topWindow() );
	}

	@Override
	public void close() throws IOException {
		socket.close();
	}
}
