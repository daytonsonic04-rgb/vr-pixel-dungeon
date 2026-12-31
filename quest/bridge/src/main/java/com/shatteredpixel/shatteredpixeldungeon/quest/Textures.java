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

import com.badlogic.gdx.graphics.Pixmap;
import com.watabou.gltextures.QuestTextures;
import com.watabou.gltextures.SmartTexture;

import java.nio.ByteBuffer;
import java.util.HashMap;
import java.util.IdentityHashMap;
import java.util.Iterator;

/**
 * Gives textures their ids, and announces each before its first use. Files keep their id for good, although the game
 * loads them anew from time to time; the client has them too, so only their path is sent.
 */
class Textures {

	private static class Entry {
		int id;
		String path;
		int client;
	}

	private final Out out;

	private final IdentityHashMap<SmartTexture, Entry> known = new IdentityHashMap<>();
	private final HashMap<String, Entry> files = new HashMap<>();
	private int lastId;
	private int client;

	/** announcements go to out, which has to be sent before whatever uses the ids */
	Textures( Out out ) {
		this.out = out;
	}

	void clientChanged() {
		client++;
	}

	int id( SmartTexture t ) {
		if (t == null) return -1;
		Entry e = known.get( t );
		if (e == null) {
			Object key = QuestTextures.key( t );
			boolean file = key instanceof String && ((String)key).endsWith( ".png" );
			e = file ? files.get( key ) : null;
			if (e == null) {
				e = new Entry();
				e.id = ++lastId;
				if (file) {
					e.path = (String)key;
					files.put( e.path, e );
				}
			}
			known.put( t, e );
		}
		if (e.client != client) {
			if (e.path == null && (t.bitmap == null || t.bitmap.isDisposed())) return -1;
			e.client = client;
			out.begin( Msg.TEXTURE ).i32( e.id );
			if (e.path != null) {
				out.u8( 0 ).str( e.path ).i16( t.width ).i16( t.height );
			} else {
				out.u8( 1 ).i16( t.width ).i16( t.height );
				pixels( t.bitmap );
			}
			out.end();
		}
		return e.id;
	}

	private void pixels( Pixmap map ) {
		int w = map.getWidth(), h = map.getHeight();
		if (map.getFormat() == Pixmap.Format.RGBA8888) {
			ByteBuffer b = map.getPixels().duplicate();
			b.clear();
			out.reserve( w * h * 4 );
			b.get( out.data, out.size, w * h * 4 );
			out.size += w * h * 4;
		} else {
			for (int y = 0; y < h; y++) {
				for (int x = 0; x < w; x++) {
					int c = map.getPixel( x, y );
					out.u8( c >>> 24 ).u8( c >> 16 ).u8( c >> 8 ).u8( c );
				}
			}
		}
	}

	/** forgets what the game has thrown away */
	void clean() {
		for (Iterator<java.util.Map.Entry<SmartTexture, Entry>> i = known.entrySet().iterator(); i.hasNext(); ) {
			java.util.Map.Entry<SmartTexture, Entry> k = i.next();
			if (k.getKey().bitmap == null) {
				Entry e = k.getValue();
				if (e.path == null && e.client == client) out.begin( Msg.TEXTURE_GONE ).i32( e.id ).end();
				i.remove();
			}
		}
	}
}
