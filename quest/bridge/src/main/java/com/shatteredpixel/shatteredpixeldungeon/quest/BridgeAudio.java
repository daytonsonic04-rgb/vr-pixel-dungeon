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

import com.badlogic.gdx.Audio;
import com.badlogic.gdx.audio.AudioDevice;
import com.badlogic.gdx.audio.AudioRecorder;
import com.badlogic.gdx.audio.Music;
import com.badlogic.gdx.audio.Sound;
import com.badlogic.gdx.files.FileHandle;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.watabou.noosa.audio.Sample;

import java.io.IOException;
import java.io.InputStream;
import java.util.ArrayList;
import java.util.HashMap;

/** Plays nothing itself, but tells the client what to play. */
public class BridgeAudio implements Audio {

	/** ops of the Music message */
	static final int PLAY = 0, STOP = 1, PAUSE = 2, RESUME = 3, VOLUME = 4;

	private static final int MAX_SOUNDS = 256;

	private final Out sounds = new Out( 4096 );
	private int soundCount;
	private boolean listening;

	//the last sounds of a frame, by which some events are told apart
	private final ArrayList<String> recent = new ArrayList<>();

	private final HashMap<String, Float> lengths = new HashMap<>();
	private final ArrayList<RemoteMusic> musics = new ArrayList<>();

	//what the client was told, and what is wanted
	private RemoteMusic current;
	private int sentStart = -1;
	private boolean sentPaused;
	private boolean sentLoop;
	private float sentVolume;
	private int starts;

	//tracks stand still while the game is paused, as the client is silent then
	private boolean held;
	private long heldAt;
	private long lost;

	// *** for the exporter, on the game thread ***

	void clientChanged( boolean present ) {
		synchronized (sounds) {
			sounds.clear();
			soundCount = 0;
			listening = present;
		}
		sentStart = -1;
	}

	/** stops the clock of the tracks, or lets it go on */
	synchronized void hold( boolean hold ) {
		if (hold == held) return;
		if (hold) heldAt = System.nanoTime();
		else lost += System.nanoTime() - heldAt;
		held = hold;
	}

	/** call with the lock on this held */
	private long clock() {
		return (held ? heldAt : System.nanoTime()) - lost;
	}

	/** tracks end by the clock, whether a client is there or not */
	void update() {
		//with the sounds off, those not heard still tell a miss from a hit: see RemoteSound.play
		if (!Sample.INSTANCE.isEnabled()) Sample.INSTANCE.enable( true );
		for (int i = musics.size() - 1; i >= 0; i--) {
			//a listener may well dispose of others
			if (i < musics.size()) musics.get( i ).checkEnd();
		}
	}

	boolean playedRecently( String asset ) {
		synchronized (recent) {
			return recent.contains( asset );
		}
	}

	void frameDone() {
		synchronized (recent) {
			recent.clear();
		}
	}

	void export( Out out ) {
		synchronized (sounds) {
			if (sounds.size > 0) {
				out.bytes( sounds.data, 0, sounds.size );
				sounds.clear();
				soundCount = 0;
			}
		}
		synchronized (this) {
			RemoteMusic m = current;
			int start = m == null ? 0 : m.start;
			if (start != sentStart) {
				if (m == null) {
					music( out, STOP, "", false, 0 );
				} else {
					music( out, PLAY, m.asset, m.looping, m.volume );
				}
				sentStart = start;
				sentPaused = false;
				sentLoop = m != null && m.looping;
				sentVolume = m == null ? 0 : m.volume;
			}
			if (m == null) return;
			if (m.volume != sentVolume || m.looping != sentLoop) {
				music( out, VOLUME, m.asset, m.looping, m.volume );
				sentVolume = m.volume;
				sentLoop = m.looping;
			}
			if (!m.playing != sentPaused) {
				sentPaused = !m.playing;
				music( out, sentPaused ? PAUSE : RESUME, m.asset, m.looping, m.volume );
			}
		}
	}

	private static void music( Out out, int op, String asset, boolean loop, float volume ) {
		out.begin( Msg.MUSIC ).u8( op ).str( asset ).bool( loop ).f32( volume ).end();
	}

	private void sound( String asset, float volume, float pitch, float pan ) {
		synchronized (recent) {
			if (recent.size() < 64) recent.add( asset );
		}
		if (volume <= 0) return;
		synchronized (sounds) {
			//this many at once only pile up if the client hangs, and then nobody wants to hear them later
			if (!listening || soundCount >= MAX_SOUNDS) return;
			soundCount++;
			sounds.begin( Msg.SOUND ).str( asset ).f32( volume ).f32( pitch ).f32( pan ).i32( -1 ).end();
		}
	}

	// *** com.badlogic.gdx.Audio ***

	@Override
	public Sound newSound( FileHandle file ) {
		return new RemoteSound( file.path() );
	}

	@Override
	public Music newMusic( FileHandle file ) {
		RemoteMusic m = new RemoteMusic( file );
		synchronized (this) {
			musics.add( m );
		}
		return m;
	}

	@Override
	public AudioDevice newAudioDevice( int samplingRate, boolean isMono ) {
		throw new UnsupportedOperationException( "no raw audio" );
	}

	@Override
	public AudioRecorder newAudioRecorder( int samplingRate, boolean isMono ) {
		throw new UnsupportedOperationException( "no audio recording" );
	}

	@Override
	public boolean switchOutputDevice( String device ) {
		return false;
	}

	@Override
	public String[] getAvailableOutputDevices() {
		return new String[0];
	}

	@Override
	public void dispose() {}

	private class RemoteSound implements Sound {

		private final String asset;
		private long plays;

		RemoteSound( String asset ) {
			this.asset = asset;
		}

		@Override
		public long play( float volume, float pitch, float pan ) {
			sound( asset, SPDSettings.soundFx() ? volume : 0, pitch, pan );
			return ++plays;
		}

		@Override public long play() { return play( 1 ); }
		@Override public long play( float volume ) { return play( volume, 1, 0 ); }

		//the game loops no sounds, and all of them are short, so there is nothing to change about a playing one
		@Override public long loop() { return play(); }
		@Override public long loop( float volume ) { return play( volume ); }
		@Override public long loop( float volume, float pitch, float pan ) { return play( volume, pitch, pan ); }
		@Override public void stop() {}
		@Override public void pause() {}
		@Override public void resume() {}
		@Override public void dispose() {}
		@Override public void stop( long id ) {}
		@Override public void pause( long id ) {}
		@Override public void resume( long id ) {}
		@Override public void setLooping( long id, boolean looping ) {}
		@Override public void setPitch( long id, float pitch ) {}
		@Override public void setVolume( long id, float volume ) {}
		@Override public void setPan( long id, float pan, float volume ) {}
	}

	private class RemoteMusic implements Music {

		private final FileHandle file;
		private final String asset;
		private boolean looping;
		private boolean playing;
		private float volume = 1;
		private int start;
		//seconds played before the last play(), and when that was
		private float played;
		private long since;
		private OnCompletionListener listener;

		RemoteMusic( FileHandle file ) {
			this.file = file;
			asset = file.path();
		}

		@Override
		public void play() {
			synchronized (BridgeAudio.this) {
				if (playing) return;
				playing = true;
				since = clock();
				if (current != this || start == 0) {
					played = 0;
					start = ++starts;
					current = this;
				}
			}
		}

		@Override
		public void pause() {
			synchronized (BridgeAudio.this) {
				if (!playing) return;
				played = getPosition();
				playing = false;
			}
		}

		@Override
		public void stop() {
			synchronized (BridgeAudio.this) {
				playing = false;
				played = 0;
				start = 0;
				if (current == this) current = null;
			}
		}

		void checkEnd() {
			OnCompletionListener l;
			synchronized (BridgeAudio.this) {
				if (!playing || looping) return;
				//a little rest, for the client starts a little later
				if (getPosition() < length( file ) + 0.25f) return;
				stop();
				l = listener;
			}
			if (l != null) l.onCompletion( this );
		}

		@Override public boolean isPlaying() { return playing; }
		@Override public void setLooping( boolean looping ) { this.looping = looping; }
		@Override public boolean isLooping() { return looping; }
		@Override public void setVolume( float volume ) { this.volume = volume; }
		@Override public float getVolume() { return volume; }
		@Override public void setPan( float pan, float volume ) { this.volume = volume; }
		@Override public void setPosition( float position ) {}

		@Override
		public float getPosition() {
			synchronized (BridgeAudio.this) {
				return playing ? played + (clock() - since) / 1e9f : played;
			}
		}

		@Override
		public void dispose() {
			synchronized (BridgeAudio.this) {
				stop();
				musics.remove( this );
			}
		}

		@Override
		public void setOnCompletionListener( OnCompletionListener listener ) {
			this.listener = listener;
		}
	}

	// *** how long is a track ***

	private float length( FileHandle file ) {
		Float known = lengths.get( file.path() );
		if (known == null) {
			known = Float.POSITIVE_INFINITY;
			lengths.put( file.path(), known );
			Thread t = new Thread( () -> {
				float seconds = 0;
				try {
					seconds = oggLength( file );
				} catch (IOException | RuntimeException e) {
					//handled below
				}
				synchronized (BridgeAudio.this) {
					//should it not be readable, then two minutes are better than silence for good
					lengths.put( file.path(), seconds > 0 ? seconds : 120f );
				}
			}, "SPDVR track length" );
			t.setDaemon( true );
			t.start();
		}
		return known;
	}

	/** in seconds: the sample position in the last Ogg page, over the rate in the Vorbis header */
	static float oggLength( FileHandle file ) throws IOException {
		byte[] b = new byte[1 << 16];
		int rate = 0;
		long samples = 0;
		try (InputStream in = file.read()) {
			int kept = 0;
			boolean first = true;
			while (true) {
				int n = in.read( b, kept, b.length - kept );
				if (n <= 0) break;
				int end = kept + n;
				if (first) {
					//"\1vorbis", u32 version, u8 channels, u32 rate
					for (int i = 0; i + 16 <= end && rate == 0; i++) {
						if (b[i] == 1 && b[i + 1] == 'v' && b[i + 2] == 'o' && b[i + 3] == 'r' && b[i + 4] == 'b') {
							rate = (int)le( b, i + 12, 4 );
						}
					}
					first = rate == 0;
				}
				for (int i = 0; i + 14 <= end; i++) {
					if (b[i] == 'O' && b[i + 1] == 'g' && b[i + 2] == 'g' && b[i + 3] == 'S' && b[i + 4] == 0) {
						long at = le( b, i + 6, 8 );
						if (at > samples) samples = at;
					}
				}
				kept = Math.min( 13, end );
				System.arraycopy( b, end - kept, b, 0, kept );
			}
		}
		return rate <= 0 ? 0 : samples / (float)rate;
	}

	private static long le( byte[] b, int at, int n ) {
		long v = 0;
		for (int i = n - 1; i >= 0; i--) v = v << 8 | b[at + i] & 0xFF;
		return v;
	}
}
