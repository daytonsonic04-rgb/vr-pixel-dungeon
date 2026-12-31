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

/** A growing little endian buffer that holds whole protocol frames. Reused, so that writing makes no garbage. */
public final class Out {

	public byte[] data;
	public int size;
	private int frame = -1;

	public Out( int capacity ) {
		data = new byte[capacity];
	}

	public void clear() {
		size = 0;
		frame = -1;
	}

	private void need( int n ) {
		if (size + n > data.length) {
			byte[] bigger = new byte[Math.max( data.length * 2, size + n )];
			System.arraycopy( data, 0, bigger, 0, size );
			data = bigger;
		}
	}

	/** room for at least n more bytes, for whoever writes into data directly */
	public void reserve( int n ) {
		need( n );
	}

	/** starts a frame of the given type; every frame must be closed by end() or dropped by cancel() */
	public Out begin( int type ) {
		if (frame != -1) throw new IllegalStateException( "frame still open" );
		need( 5 );
		frame = size;
		size += 4;
		data[size++] = (byte)type;
		return this;
	}

	public void end() {
		setI32( frame, size - frame - 4 );
		frame = -1;
	}

	public void cancel() {
		size = frame;
		frame = -1;
	}

	/** offset of the payload of the open frame */
	public int payload() {
		return frame + 5;
	}

	public Out u8( int v ) {
		need( 1 );
		data[size++] = (byte)v;
		return this;
	}

	public Out bool( boolean v ) {
		return u8( v ? 1 : 0 );
	}

	public Out i16( int v ) {
		need( 2 );
		data[size++] = (byte)v;
		data[size++] = (byte)(v >> 8);
		return this;
	}

	public Out i32( int v ) {
		need( 4 );
		setI32( size, v );
		size += 4;
		return this;
	}

	public Out f32( float v ) {
		return i32( Float.floatToRawIntBits( v ) );
	}

	public void setI32( int at, int v ) {
		data[at] = (byte)v;
		data[at + 1] = (byte)(v >> 8);
		data[at + 2] = (byte)(v >> 16);
		data[at + 3] = (byte)(v >> 24);
	}

	public void setI16( int at, int v ) {
		data[at] = (byte)v;
		data[at + 1] = (byte)(v >> 8);
	}

	public Out bytes( byte[] src, int from, int n ) {
		need( n );
		System.arraycopy( src, from, data, size, n );
		size += n;
		return this;
	}

	/** u16 length and UTF-8, encoded in place. A text that is too long is cut at a character. */
	public Out str( String s ) {
		if (s == null) s = "";
		int chars = s.length();
		need( 2 + Math.min( chars * 3, 65535 ) );
		int at = size;
		size += 2;
		int limit = size + 65535;
		for (int i = 0; i < chars; i++) {
			int c = s.charAt( i );
			if (Character.isHighSurrogate( (char)c ) && i + 1 < chars && Character.isLowSurrogate( s.charAt( i + 1 ) )) {
				c = Character.toCodePoint( (char)c, s.charAt( ++i ) );
			} else if (c >= 0xD800 && c < 0xE000) {
				c = '?';
			}
			int n = c < 0x80 ? 1 : c < 0x800 ? 2 : c < 0x10000 ? 3 : 4;
			if (size + n > limit) break;
			if (n == 1) {
				data[size++] = (byte)c;
			} else {
				if (n == 2) {
					data[size++] = (byte)(0xC0 | c >> 6);
				} else {
					if (n == 3) {
						data[size++] = (byte)(0xE0 | c >> 12);
					} else {
						data[size++] = (byte)(0xF0 | c >> 18);
						data[size++] = (byte)(0x80 | c >> 12 & 0x3F);
					}
					data[size++] = (byte)(0x80 | c >> 6 & 0x3F);
				}
				data[size++] = (byte)(0x80 | c & 0x3F);
			}
		}
		setI16( at, size - at - 2 );
		return this;
	}
}
