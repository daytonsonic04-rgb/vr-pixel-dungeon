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

import java.util.Arrays;

/** A small compressor for the LZ4 block format. One instance per thread. */
public final class Lz4 {

	private static final int HASH_BITS = 14;
	private static final int MIN_MATCH = 4;
	//the format wants the last 5 bytes to be literals, and no match to start in the last 12
	private static final int LAST_LITERALS = 5;
	private static final int MATCH_LIMIT = 12;

	private final int[] table = new int[1 << HASH_BITS];

	public static int maxSize( int n ) {
		return n + n / 255 + 16;
	}

	private static int read( byte[] b, int i ) {
		return (b[i] & 0xFF) | (b[i + 1] & 0xFF) << 8 | (b[i + 2] & 0xFF) << 16 | b[i + 3] << 24;
	}

	/** compresses src[0..n) to dst at the given offset, where maxSize(n) must fit. Returns the end offset. */
	public int compress( byte[] src, int n, byte[] dst, int at ) {
		int anchor = 0;
		if (n >= MATCH_LIMIT + 1) {
			Arrays.fill( table, -1 );
			int lastStart = n - MATCH_LIMIT;
			int matchEnd = n - LAST_LITERALS;
			int i = 0;
			int misses = 0;
			while (i <= lastStart) {
				int v = read( src, i );
				int h = v * -1640531535 >>> 32 - HASH_BITS;
				int ref = table[h];
				table[h] = i;
				if (ref < 0 || i - ref > 65535 || read( src, ref ) != v) {
					//skips faster through what does not compress
					i += 1 + (misses++ >> 6);
					continue;
				}
				misses = 0;
				int start = i;
				while (start > anchor && ref > 0 && src[start - 1] == src[ref - 1]) {
					start--;
					ref--;
				}
				int offset = start - ref;
				int end = i + MIN_MATCH;
				while (end < matchEnd && src[end] == src[end - offset]) end++;

				at = sequence( src, anchor, start - anchor, dst, at, end - start - MIN_MATCH );
				dst[at++] = (byte)offset;
				dst[at++] = (byte)(offset >> 8);
				at = extra( dst, at, end - start - MIN_MATCH );

				anchor = i = end;
			}
		}
		return sequence( src, anchor, n - anchor, dst, at, 0 );
	}

	private static int sequence( byte[] src, int from, int literals, byte[] dst, int at, int match ) {
		dst[at++] = (byte)(Math.min( literals, 15 ) << 4 | Math.min( match, 15 ));
		at = extra( dst, at, literals );
		System.arraycopy( src, from, dst, at, literals );
		return at + literals;
	}

	private static int extra( byte[] dst, int at, int length ) {
		if (length < 15) return at;
		length -= 15;
		while (length >= 255) {
			dst[at++] = (byte)255;
			length -= 255;
		}
		dst[at++] = (byte)length;
		return at;
	}
}
