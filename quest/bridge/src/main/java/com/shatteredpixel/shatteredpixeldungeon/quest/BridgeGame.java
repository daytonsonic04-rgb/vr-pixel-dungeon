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

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.GL20;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.ShatteredPixelDungeon;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.HeroSelectScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.scenes.TitleScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.WelcomeScene;
import com.shatteredpixel.shatteredpixeldungeon.utils.GLog;
import com.watabou.input.KeyBindings;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Game;
import com.watabou.noosa.QuestNoosa;
import com.watabou.utils.DeviceCompat;
import com.watabou.utils.PlatformSupport;
import com.watabou.utils.QuestPlatform;

import java.io.IOException;
import java.util.ArrayDeque;
import java.util.LinkedHashMap;

/**
 * The game, with its UI drawn to a surface that is sent to a client, and its world not drawn at all but described to
 * it. A host makes one, hands audio() to libGDX, and runs it like the original. The size of the host's window does not
 * matter, but it needs a GL context.
 */
public class BridgeGame extends ShatteredPixelDungeon {

	private final BridgeConfig config;
	private final BridgeServer server;
	private final BridgeAudio audio;

	private UiGL gl;
	private UiSurface surface;
	private Exporter exporter;
	private Inputs inputs;
	private Debug debug;

	private Object context;
	/** by the client, and by the system that runs the host */
	private boolean paused;
	private boolean hostPaused;
	private boolean quitting;

	private static final float STEP = 1 / 60f;
	//however fast the game is to go, the client wants to be served
	private static final long MAX_FRAME_NS = 50_000_000L;

	private final ArrayDeque<Runnable> posted = new ArrayDeque<>();

	/** opens the port at once, so that a client can connect while the game is still loading */
	public BridgeGame( PlatformSupport host, BridgeConfig config ) throws IOException {
		super( host );
		this.config = config;
		server = new BridgeServer( config.port, config.token );
		audio = new BridgeAudio();
		platform = new QuestPlatform( host, this::vibrates, config.debug );
	}

	/** the host has to give this to libGDX before create() */
	public BridgeAudio audio() {
		return audio;
	}

	/** the port, in case the configuration asked for any */
	public int port() {
		return server.port();
	}

	private void vibrates( int millis ) {
		if (exporter != null) exporter.events.add( "vibrate", millis, 0, "" );
	}

	//hosts put their own GL there again and again
	private void wrapGL() {
		if (Gdx.gl == gl && Gdx.gl20 == gl) return;
		GL20 raw = Gdx.gl20 == gl ? Gdx.gl : Gdx.gl20;
		if (gl == null) {
			gl = new UiGL( raw );
		} else {
			gl.gl = raw;
		}
		Gdx.gl = Gdx.gl20 = gl;
	}

	@Override
	public void create() {
		wrapGL();
		surface = new UiSurface( gl );
		exporter = new Exporter( server, config, audio, surface );
		surface.listener = exporter;
		context = Gdx.graphics.getGLVersion();
		//the full interface everywhere, unless the player has chosen another
		if (!SPDSettings.contains( SPDSettings.KEY_UI_SIZE )) SPDSettings.interfaceSize( 2 );
		super.create();
		//or the tooltips name keys that the player does not have. The client's actions have codes of their own, see Inputs
		if (!DeviceCompat.hasHardKeyboard()) KeyBindings.setAllBindings( new LinkedHashMap<>() );
		density = config.density;
		inputs = new Inputs( exporter.texts );
		debug = new Debug( this, exporter, inputs, surface );
		size();
	}

	//only that of the surface counts
	@Override
	public void resize( int width, int height ) {
		wrapGL();
		size();
	}

	private void size() {
		if (inputs == null) return;
		if (context != Gdx.graphics.getGLVersion()) {
			context = Gdx.graphics.getGLVersion();
			surface.contextLost();
			//as if the other context had never been, since what it had bound is gone as well
			gl.contextLost();
		}
		super.resize( config.surfaceWidth, config.surfaceHeight );
	}

	@Override
	public void render() {
		wrapGL();
		if (exporter.checkClient()) {
			if (exporter.hasClient()) {
				unpause();
			} else {
				//it may never come back, and the system may end this process as well
				inputs.releaseAll();
				save();
			}
		}
		if (paused) {
			messages();
			if (paused) {
				exporter.send();
				return;
			}
		}
		runPosted();
		surface.bind( width, height );
		//menus have black behind them, the dungeon shows the world of the client
		gl.glClearColor( 0, 0, 0, scene instanceof GameScene ? 0 : 1 );
		super.render();
		gl.gl.glBindFramebuffer( GL20.GL_FRAMEBUFFER, 0 );
		if (quitting) {
			server.flush( 500 );
			finish();
		}
	}

	@Override
	protected void draw() {
		if (scene == null) return;
		gl.startRecording();
		if (scene instanceof GameScene) {
			QuestNoosa.drawUi( scene, Camera.main );
		} else {
			scene.draw();
		}
		surface.drawn( gl.stopRecording() + (scene instanceof GameScene ? 1 : 0) );
		exporter.drawn( System.nanoTime() );
	}

	private final TurnSaves turns = new TurnSaves();

	@Override
	protected void step() {
		if (debug.speed() <= 1) {
			super.step();
			if (!paused) turns.step( scene );
		} else {
			fast( debug.speed() );
		}
		exporter.send();
	}

	/**
	 * More steps than one between two pictures, each as long as at the normal speed and with everything in it, so that
	 * the rules cannot tell the difference. Between them the thread of the actors gets the time that it would have had.
	 */
	private void fast( int steps ) {
		long end = System.nanoTime() + MAX_FRAME_NS;
		float delta = Math.min( 0.2f, Gdx.graphics.getDeltaTime() );
		if (delta <= 0) return;
		for (int i = 0; i < steps && !paused && !quitting; i++) {
			if (i > 0) runPosted();
			timeScale = STEP / delta;
			super.step();
			timeScale = 1;
			if (!QuestScenes.settle( 20 )) return;
			if (System.nanoTime() > end) return;
		}
	}

	/** for a host that can hand over what the game posts to libGDX, without which fast steps would miss it */
	public void post( Runnable r ) {
		synchronized (posted) {
			posted.add( r );
		}
	}

	private void runPosted() {
		int n;
		synchronized (posted) {
			n = posted.size();
		}
		//what these post in turn is for the next step
		for (; n > 0; n--) {
			Runnable r;
			synchronized (posted) {
				r = posted.poll();
			}
			r.run();
		}
	}

	@Override
	protected void switchScene() {
		VrHints.apply();
		if (scene != null) inputs.releaseAll();
		//while the scene is made only its log listens, which keeps for later what comes in
		int heard = Events.logWaiting();
		GLog.update.remove( exporter.events );
		if (scene instanceof WelcomeScene && requestedScene instanceof HeroSelectScene && !GamesInProgress.checkAll().isEmpty()) {
			//a tutorial that was cut off is continued from the title. The welcome only offers a new hero, with no way back
			sceneClass = TitleScene.class;
			requestedScene = new TitleScene();
		}
		debug.beforeScene( requestedScene );
		super.switchScene();
		exporter.events.listenToLog( heard );
		//making it set the scale back
		if (debug.speed() > 1) timeScale = STEP / Math.max( 0.0001f, Math.min( 0.2f, Gdx.graphics.getDeltaTime() ) );
	}

	private final Runnable sceneUpdate = () -> super.update();

	@Override
	protected void update() {
		messages();
		inputs.update( elapsed );
		debug.update();
		QuestScenes.Parts parts = exporter.parts();
		if (scene instanceof InterlevelScene) QuestScenes.updateInterlevel( sceneUpdate );
		else if (parts == null || parts.scene != scene) super.update();
		else QuestScenes.update( parts, sceneUpdate );
		audio.update();
		exporter.watch( elapsed );
		audio.frameDone();
	}

	// *** the client ***

	private void messages() {
		BridgeServer.Message m;
		while ((m = server.poll()) != null) {
			try {
				handle( m );
			} catch (java.nio.BufferUnderflowException e) {
				Gdx.app.error( "SPDVR", "message of type " + m.type + " is too short" );
			}
		}
	}

	private void handle( BridgeServer.Message m ) {
		switch (m.type) {
			case Msg.HANDLE_CELL:
				inputs.cell( m.data.getInt(), m.u8() );
				break;
			case Msg.POINTER:
				inputs.pointer( m.u8(), m.u8(), m.u8(), m.data.getFloat(), m.data.getFloat() );
				break;
			case Msg.SCROLL:
				inputs.scroll( m.data.getFloat(), m.data.getFloat(), m.data.getFloat() );
				break;
			case Msg.GAME_ACTION:
				inputs.action( m.str(), m.u8() != 0 );
				break;
			case Msg.STEP:
				inputs.step( m.data.get(), m.data.get() );
				break;
			case Msg.TEXT:
				inputs.text( m.u8(), m.str() );
				break;
			case Msg.LIFECYCLE:
				switch (m.u8()) {
					case 0:
						if (paused) break;
						inputs.releaseAll();
						inputHandler.processAllEvents();
						save();
						paused = true;
						audio.hold( true );
						break;
					case 1:
						unpause();
						break;
					case 2:
						save();
						quitting = true;
						//a paused game does not come round to it
						if (paused) unpause();
						break;
				}
				break;
			case Msg.UI_SIZE: {
				int w = m.u16(), h = m.u16();
				float d = m.data.getFloat();
				if (w < 160 || h < 160 || w > 4096 || h > 4096 || !(d > 0)) break;
				config.surfaceWidth = w;
				config.surfaceHeight = h;
				if (d != density) {
					config.density = density = d;
					//the scene lays itself out by it
					if (w == width && h == height) seamlessResetScene();
				}
				//on Android a resize makes the scene anew even if the size is the same, as it is for each new client
				if (w != width || h != height) super.resize( w, h );
				break;
			}
			case Msg.QUICK_SLOT:
				inputs.quickSlot( m.u8(), m.u8() );
				break;
			case Msg.PICK_UP:
				inputs.pickUp();
				break;
			case Msg.DEBUG:
				if (config.debug) debug.run( m.str() );
				break;
		}
	}

	private void save() {
		//what the 2D game does when it goes to the background
		if (scene != null) scene.onPause();
		if (exporter != null) exporter.events.add( "saved", 0, 0, "" );
	}

	private void unpause() {
		paused = false;
		audio.hold( hostPaused );
	}

	// *** the host ***

	@Override
	public void pause() {
		wrapGL();
		hostPaused = true;
		audio.hold( true );
		//this saves. Nothing has happened since if the client has paused already, but it does no harm
		super.pause();
		if (exporter != null) exporter.events.add( "saved", 0, 0, "" );
	}

	@Override
	public void resume() {
		hostPaused = false;
		audio.hold( paused );
		super.resume();
	}

	@Override
	public void dispose() {
		//first, because a start that failed has nothing else to close, and the port has to be free for the next one
		server.close();
		super.dispose();
		if (surface != null) surface.dispose();
	}
}
