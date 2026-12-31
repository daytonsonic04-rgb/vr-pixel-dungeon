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

import com.badlogic.gdx.Audio;
import com.badlogic.gdx.audio.AudioDevice;
import com.badlogic.gdx.audio.AudioRecorder;
import com.badlogic.gdx.audio.Music;
import com.badlogic.gdx.audio.Sound;
import com.badlogic.gdx.files.FileHandle;

import java.lang.reflect.InvocationHandler;
import java.lang.reflect.Proxy;

class SilentAudio implements Audio {

	private static final InvocationHandler NOTHING = ( proxy, method, args ) -> {
		Class<?> type = method.getReturnType();
		if (type == boolean.class) return false;
		if (type == long.class) return 0L;
		if (type == float.class) return 0f;
		return null;
	};

	@Override public AudioDevice newAudioDevice( int samplingRate, boolean isMono ) { return null; }
	@Override public AudioRecorder newAudioRecorder( int samplingRate, boolean isMono ) { return null; }

	@Override
	public Sound newSound( FileHandle file ) {
		return (Sound) Proxy.newProxyInstance( Sound.class.getClassLoader(), new Class<?>[]{ Sound.class }, NOTHING );
	}

	@Override
	public Music newMusic( FileHandle file ) {
		return (Music) Proxy.newProxyInstance( Music.class.getClassLoader(), new Class<?>[]{ Music.class }, NOTHING );
	}

	@Override public boolean switchOutputDevice( String deviceIdentifier ) { return false; }
	@Override public String[] getAvailableOutputDevices() { return new String[0]; }
	@Override public void dispose() { }
}
