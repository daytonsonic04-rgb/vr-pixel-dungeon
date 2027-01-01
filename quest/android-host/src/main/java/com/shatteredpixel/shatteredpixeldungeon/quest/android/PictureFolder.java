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

import android.content.ContentResolver;
import android.content.ContentValues;
import android.content.Context;
import android.net.Uri;
import android.provider.MediaStore;

import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeConfig;

import java.io.IOException;
import java.io.OutputStream;

/** The headset's own pictures, in a folder of this game. An app may add to them without asking for a permission. */
class PictureFolder implements BridgeConfig.Pictures {

	static final String FOLDER = "Pictures/VR Pixel Dungeon";

	private final Context context;

	PictureFolder( Context context ) {
		this.context = context;
	}

	@Override
	public void save( String name, byte[] png ) throws IOException {
		ContentResolver resolver = context.getContentResolver();
		ContentValues values = new ContentValues();
		values.put( MediaStore.MediaColumns.DISPLAY_NAME, name );
		values.put( MediaStore.MediaColumns.MIME_TYPE, "image/png" );
		values.put( MediaStore.MediaColumns.RELATIVE_PATH, FOLDER );
		//nobody sees it half written
		values.put( MediaStore.MediaColumns.IS_PENDING, 1 );
		Uri uri = null;
		try {
			uri = resolver.insert( MediaStore.Images.Media.getContentUri( MediaStore.VOLUME_EXTERNAL_PRIMARY ), values );
			if (uri == null) throw new IOException( "the system takes no picture" );
			try (OutputStream out = resolver.openOutputStream( uri )) {
				if (out == null) throw new IOException( "cannot write " + uri );
				out.write( png );
			}
			values.clear();
			values.put( MediaStore.MediaColumns.IS_PENDING, 0 );
			if (resolver.update( uri, values, null, null ) != 1) throw new IOException( "cannot finish " + uri );
		} catch (IOException | RuntimeException e) {
			if (uri != null) {
				try {
					resolver.delete( uri, null, null );
				} catch (RuntimeException ignored) {
					//the system removes unfinished ones itself after a week
				}
			}
			throw e instanceof IOException ? (IOException)e : new IOException( e );
		}
	}
}
