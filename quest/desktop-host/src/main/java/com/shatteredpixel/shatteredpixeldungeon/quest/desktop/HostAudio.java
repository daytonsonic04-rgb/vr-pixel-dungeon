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

import com.badlogic.gdx.audio.AudioDevice;
import com.badlogic.gdx.audio.AudioRecorder;
import com.badlogic.gdx.audio.Music;
import com.badlogic.gdx.audio.Sound;
import com.badlogic.gdx.backends.lwjgl3.audio.Lwjgl3Audio;
import com.badlogic.gdx.files.FileHandle;
import com.shatteredpixel.shatteredpixeldungeon.quest.BridgeAudio;

/** lets the desktop backend use the audio of the bridge; nothing is played here */
class HostAudio implements Lwjgl3Audio {

	private final BridgeAudio audio;

	HostAudio( BridgeAudio audio ) {
		this.audio = audio;
	}

	@Override public void update() {}
	@Override public AudioDevice newAudioDevice( int rate, boolean mono ) { return audio.newAudioDevice( rate, mono ); }
	@Override public AudioRecorder newAudioRecorder( int rate, boolean mono ) { return audio.newAudioRecorder( rate, mono ); }
	@Override public Sound newSound( FileHandle file ) { return audio.newSound( file ); }
	@Override public Music newMusic( FileHandle file ) { return audio.newMusic( file ); }
	@Override public boolean switchOutputDevice( String device ) { return audio.switchOutputDevice( device ); }
	@Override public String[] getAvailableOutputDevices() { return audio.getAvailableOutputDevices(); }
	@Override public void dispose() { audio.dispose(); }
}
