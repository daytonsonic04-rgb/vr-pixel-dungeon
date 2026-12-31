/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest;

import java.io.BufferedInputStream;
import java.io.DataInputStream;
import java.io.IOException;
import java.io.OutputStream;
import java.net.InetAddress;
import java.net.InetSocketAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.ArrayDeque;

/**
 * The socket side. Reading and writing happen on threads of their own; the game thread only swaps buffers with them
 * and never waits. At most two ticks are under way. While that is so freeTick() has nothing to give, and since the
 * exporter compares with what it sent last, whatever happens meanwhile is simply part of the next tick.
 */
class BridgeServer {

	private static final int MAX_QUEUED = 2;
	private static final int MAX_FRAME = 1 << 18;
	private static final int HELLO_TIMEOUT_MS = 5000;

	/** one received message; the payload is little endian and positioned after the type */
	static final class Message {
		final int type;
		final ByteBuffer data;

		Message( int type, ByteBuffer data ) {
			this.type = type;
			this.data = data;
		}

		int u8() { return data.get() & 0xFF; }
		int u16() { return data.getShort() & 0xFFFF; }

		String str() {
			byte[] b = new byte[u16()];
			data.get( b );
			return new String( b, StandardCharsets.UTF_8 );
		}
	}

	private final byte[] token;
	private final ServerSocket server;

	private final Object lock = new Object();
	private Client client;
	private int clients;
	private boolean closed;
	private final ArrayDeque<Message> received = new ArrayDeque<>();

	private class Client {
		final int serial;
		final Socket socket;
		final ArrayDeque<Out> queue = new ArrayDeque<>();
		final ArrayDeque<Out> free = new ArrayDeque<>();

		Client( Socket socket, int serial ) {
			this.socket = socket;
			this.serial = serial;
			for (int i = 0; i < MAX_QUEUED; i++) free.add( new Out( 1 << 16 ) );
		}
	}

	BridgeServer( int port, String token ) throws IOException {
		this.token = token.getBytes( StandardCharsets.UTF_8 );
		server = new ServerSocket();
		server.setReuseAddress( true );
		server.bind( new InetSocketAddress( InetAddress.getByAddress( new byte[]{127, 0, 0, 1} ), port ), 4 );
		start( this::acceptLoop, "SPDVR accept" );
	}

	int port() {
		return server.getLocalPort();
	}

	private static void start( Runnable r, String name ) {
		Thread t = new Thread( r, name );
		t.setDaemon( true );
		t.start();
	}

	// *** for the game thread ***

	/** changes with every client that comes; 0 while there is none */
	int clientSerial() {
		synchronized (lock) {
			return client == null ? 0 : client.serial;
		}
	}

	Message poll() {
		synchronized (lock) {
			return received.poll();
		}
	}

	/** an empty buffer to put a tick into, or null if the client is behind. Hand it back with send() */
	Out freeTick( int serial ) {
		synchronized (lock) {
			if (client == null || client.serial != serial) return null;
			Out out = client.free.poll();
			if (out != null) out.clear();
			return out;
		}
	}

	void send( int serial, Out out ) {
		synchronized (lock) {
			if (client == null || client.serial != serial) return;
			client.queue.add( out );
			lock.notifyAll();
		}
	}

	/** for a client that does not keep up at all. It can come back and gets everything anew */
	void drop( int serial ) {
		synchronized (lock) {
			if (client != null && client.serial == serial) close( client );
		}
	}

	/** waits for what is queued to be written, at most the given time */
	void flush( long ms ) {
		long end = System.nanoTime() + ms * 1_000_000L;
		synchronized (lock) {
			while (client != null && client.free.size() < MAX_QUEUED) {
				long left = (end - System.nanoTime()) / 1_000_000L;
				if (left <= 0) return;
				try {
					lock.wait( left );
				} catch (InterruptedException e) {
					Thread.currentThread().interrupt();
					return;
				}
			}
		}
	}

	void close() {
		synchronized (lock) {
			closed = true;
			if (client != null) close( client );
			lock.notifyAll();
		}
		try {
			server.close();
		} catch (IOException e) {
			//it is over anyway
		}
	}

	/** call with the lock held */
	private void close( Client c ) {
		if (client == c) {
			client = null;
			//what a client asks for last is to quit, and it may leave right after that
			received.removeIf( m -> m.type != Msg.LIFECYCLE || m.data.remaining() < 1 || m.data.get( m.data.position() ) != 2 );
		}
		closeQuietly( c.socket );
		lock.notifyAll();
	}

	private static void closeQuietly( Socket s ) {
		try {
			s.close();
		} catch (IOException e) {
			//nothing to be done
		}
	}

	// *** threads ***

	private void acceptLoop() {
		while (true) {
			Socket socket;
			try {
				socket = server.accept();
			} catch (IOException e) {
				synchronized (lock) {
					if (closed) return;
				}
				try {
					Thread.sleep( 100 );
				} catch (InterruptedException e2) {
					return;
				}
				continue;
			}
			//whoever does not know the token cannot get in the way of the one who does
			start( () -> readLoop( socket ), "SPDVR read" );
		}
	}

	private void readLoop( Socket socket ) {
		Client me = null;
		try {
			socket.setTcpNoDelay( true );
			socket.setSoTimeout( HELLO_TIMEOUT_MS );
			DataInputStream in = new DataInputStream( new BufferedInputStream( socket.getInputStream() ) );

			Message hello = read( in );
			if (hello.type != Msg.HELLO || hello.u16() != Msg.VERSION
					|| !MessageDigest.isEqual( hello.str().getBytes( StandardCharsets.UTF_8 ), token )) {
				closeQuietly( socket );
				return;
			}
			socket.setSoTimeout( 0 );
			synchronized (lock) {
				if (closed) {
					closeQuietly( socket );
					return;
				}
				//most likely the same client, whose old connection has not been noticed to be dead
				if (client != null) close( client );
				me = client = new Client( socket, ++clients );
			}
			Client c = me;
			start( () -> writeLoop( c ), "SPDVR write" );

			while (true) {
				Message m = read( in );
				synchronized (lock) {
					if (client != me) return;
					received.add( m );
				}
			}
		} catch (IOException | RuntimeException e) {
			//gone, or it sent nonsense
		} finally {
			if (me == null) {
				closeQuietly( socket );
			} else {
				synchronized (lock) {
					close( me );
				}
			}
		}
	}

	private static Message read( DataInputStream in ) throws IOException {
		int length = Integer.reverseBytes( in.readInt() );
		if (length < 1 || length > MAX_FRAME) throw new IOException( "bad frame length " + length );
		int type = in.readUnsignedByte();
		byte[] data = new byte[length - 1];
		in.readFully( data );
		return new Message( type, ByteBuffer.wrap( data ).order( ByteOrder.LITTLE_ENDIAN ) );
	}

	private void writeLoop( Client me ) {
		try {
			OutputStream stream = me.socket.getOutputStream();
			while (true) {
				Out next;
				synchronized (lock) {
					while (me.queue.isEmpty() && client == me) lock.wait();
					if (client != me) return;
					next = me.queue.poll();
				}
				stream.write( next.data, 0, next.size );
				synchronized (lock) {
					me.free.add( next );
					lock.notifyAll();
				}
			}
		} catch (IOException | InterruptedException e) {
			synchronized (lock) {
				close( me );
			}
		}
	}
}
