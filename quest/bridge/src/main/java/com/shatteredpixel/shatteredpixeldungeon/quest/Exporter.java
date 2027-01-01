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

import com.shatteredpixel.shatteredpixeldungeon.ui.Toolbar;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.Rankings;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.watabou.noosa.Game;
import com.watabou.noosa.Scene;

/**
 * Tells the client once a frame what is new. Everything runs on the game thread, except for uiFrames(). The state is
 * compared with what the client has, so if it cannot take a tick now, it gets the sum of the changes later.
 */
class Exporter implements UiSurface.Listener {

	private static final int UI_LIMIT = 8 << 20;

	private final BridgeServer server;
	private final BridgeConfig config;
	private final BridgeAudio audio;
	private final UiSurface surface;

	final Events events;
	final Texts texts = new Texts();
	private final Out textureOut = new Out( 1 << 14 );
	private final Out body = new Out( 1 << 16 );
	private final Textures textures = new Textures( textureOut );
	private final VisualExport visuals = new VisualExport( textures );
	private final WorldExport world = new WorldExport( textures, visuals );
	private final PlayerExport player = new PlayerExport( textures );
	private final HintsExport hints = new HintsExport();
	private final SightExport sight = new SightExport( textures, world );
	private final Regions regions = new Regions( visuals );

	private int client;
	private boolean greeted;
	private Scene scene;
	private boolean sceneSent;
	private QuestScenes.Parts parts;
	private Level level;
	private int tick;
	private float sinceTick;

	//the regions of a picture go with it
	private final Out regionsNow = new Out( 1024 ), regionsCaptured = new Out( 1024 ), regionsSent = new Out( 1024 );
	private final Object uiLock = new Object();
	private final Out ui = new Out( 1 << 16 );
	private final Out uiRegions = new Out( 1024 );
	private int uiGeneration;

	Exporter( BridgeServer server, BridgeConfig config, BridgeAudio audio, UiSurface surface ) {
		this.server = server;
		this.config = config;
		this.audio = audio;
		this.surface = surface;
		events = new Events( audio );
	}

	QuestScenes.Parts parts() {
		return parts;
	}

	/** Returns true if another client has come, or the last one gone, since the last call. */
	boolean checkClient() {
		int serial = server.clientSerial();
		if (serial == client) return false;
		client = serial;
		greeted = false;
		sceneSent = false;
		events.clientChanged( serial != 0 );
		audio.clientChanged( serial != 0 );
		textures.clientChanged();
		visuals.clientChanged();
		world.clientChanged();
		player.clientChanged();
		hints.clientChanged();
		sight.clientChanged();
		texts.clientChanged();
		restartUi();
		return true;
	}

	boolean hasClient() {
		return client != 0;
	}

	private void restartUi() {
		synchronized (uiLock) {
			ui.clear();
			uiRegions.clear();
			regionsSent.clear();
			uiGeneration = surface.restart();
		}
	}

	/** after the scene was drawn, and before anything in it moves on */
	void drawn( long now ) {
		if (client == 0) return;
		if (!surface.capture( now ) && tick % 8 == 0 && surface.settled()) {
			//something that cannot be seen itself, or not yet
			regionsNow.clear();
			regions.write( parts, regionsNow );
			synchronized (uiLock) {
				if (uiRegions.size == 0 && !WorldExport.same( regionsNow, regionsSent )) {
					uiRegions.bytes( regionsNow.data, 0, regionsNow.size );
				}
			}
		}
	}

	@Override
	public void captured() {
		//the worker has nothing to do, so it does not read this now
		regionsCaptured.clear();
		regions.write( parts, regionsCaptured );
	}

	@Override
	public void uiFrames( Out frames, int generation ) {
		synchronized (uiLock) {
			if (generation != uiGeneration) return;
			if (ui.size + frames.size > UI_LIMIT) {
				ui.clear();
				uiRegions.clear();
				uiGeneration = surface.restart();
				return;
			}
			ui.bytes( frames.data, 0, frames.size );
			uiRegions.clear();
			uiRegions.bytes( regionsCaptured.data, 0, regionsCaptured.size );
		}
	}

	//the picture of a run comes once, when the original's game over stands there, or after a won game at the rankings
	private static final float AFTER_BANNER = 3, AFTER_WIN = 0.8f;
	private boolean runShown, won;
	private float runWait;

	private void runEnd( float elapsed ) {
		if (runShown || Game.switchingScene() || scene == null) return;
		boolean over = scene instanceof GameScene
				? Dungeon.hero != null && !Dungeon.hero.isAlive() && Inputs.top( com.shatteredpixel.shatteredpixeldungeon.ui.Banner.class ) != null
				: won && scene instanceof com.shatteredpixel.shatteredpixeldungeon.scenes.RankingsScene;
		//nothing is put over what the player has opened himself
		if (!over || Inputs.top( com.shatteredpixel.shatteredpixeldungeon.ui.Window.class ) != null) {
			runWait = 0;
			return;
		}
		if ((runWait += elapsed) < (won ? AFTER_WIN : AFTER_BANNER)) return;
		runShown = true;
		won = false;
		try {
			Rankings r = Rankings.INSTANCE;
			Rankings.Record rec = !Dungeon.daily ? r.lastRecord >= 0 && r.lastRecord < r.records.size() ? r.records.get( r.lastRecord ) : null
					: Dungeon.dailyReplay ? r.latestDailyReplay : r.latestDaily;
			if (rec != null) ((com.shatteredpixel.shatteredpixeldungeon.scenes.PixelScene)scene).addToFront( new WndRun( rec, surface, config.pictures ) );
		} catch (RuntimeException e) {
			//the game goes on without it
			com.badlogic.gdx.Gdx.app.error( "SPDVR", "no picture of the run", e );
		}
	}

	private void checkScene() {
		Scene now = Game.scene();
		if (now == scene) return;
		won = scene instanceof com.shatteredpixel.shatteredpixeldungeon.scenes.SurfaceScene || scene instanceof com.shatteredpixel.shatteredpixeldungeon.scenes.AmuletScene;
		runShown = false;
		runWait = 0;
		scene = now;
		sceneSent = false;
		parts = now instanceof GameScene && Dungeon.level != null ? QuestScenes.parts( (GameScene)now ) : null;
		if (parts != null) {
			level = Dungeon.level;
			QuestScenes.detachPointer( QuestScenes.selector() );
			world.begin( level );
			sight.levelChanged();
		}
		events.sceneChanged( now );
	}

	/** after every step of the game */
	void watch( float elapsed ) {
		checkScene();
		if (parts != null) QuestUi.keepBar( (Toolbar)parts.toolbar, elapsed );
		runEnd( elapsed );
		events.watch( parts );
		sinceTick += elapsed;
	}

	/** once a frame */
	void send() {
		checkScene();
		texts.watch();
		if (client == 0) return;

		Out out = server.freeTick( client );
		if (out == null) {
			if (!events.keepsUp()) server.drop( client );
			return;
		}

		if (!greeted) {
			greeted = true;
			out.begin( Msg.HELLO_ACK ).i16( Msg.VERSION ).str( Game.version ).bool( config.debug ).end();
		}
		if (!sceneSent) {
			sceneSent = true;
			boolean inGame = parts != null;
			out.begin( Msg.SCENE ).str( scene == null ? "" : visuals.name( scene.getClass() ) ).bool( inGame ).bool( inGame ).end();
		}

		textureOut.clear();
		body.clear();
		if (parts != null) {
			int[] fog = world.currentFog( parts );
			//its numbers for visuals are used by the heaps
			visuals.export( parts, level, fog, body );
			//but the level has to be there before
			Out first = worldOut;
			first.clear();
			world.export( parts, tick, first );
			player.export( body );
			hints.export( parts, body );
			sight.export( level, body );
			if (tick % 120 == 0) textures.clean();
			out.bytes( textureOut.data, 0, textureOut.size );
			out.bytes( first.data, 0, first.size );
		} else {
			player.left( body );
		}
		out.bytes( body.data, 0, body.size );
		texts.export( out );

		synchronized (uiLock) {
			if (ui.size > 0) out.bytes( ui.data, 0, ui.size );
			ui.clear();
			if (uiRegions.size > 0) WorldExport.sendChanged( uiRegions, regionsSent, out );
			uiRegions.clear();
		}
		audio.export( out );
		events.drain( out );
		out.begin( Msg.TICK_END ).i32( ++tick ).f32( sinceTick ).end();
		sinceTick = 0;
		server.send( client, out );
	}

	private final Out worldOut = new Out( 1 << 16 );
}
