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

import com.shatteredpixel.shatteredpixeldungeon.Assets;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.effects.BannerSprites;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.QuestWands;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.QuestSprites;
import com.shatteredpixel.shatteredpixeldungeon.ui.Banner;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.shatteredpixel.shatteredpixeldungeon.ui.Toolbar;
import com.shatteredpixel.shatteredpixeldungeon.utils.GLog;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.Scene;
import com.watabou.noosa.Visual;
import com.watabou.utils.RectF;
import com.watabou.utils.Signal;

import java.util.ArrayList;

/**
 * Notices what happens once, by watching the game each frame, and keeps it until it can be sent. Other threads may add
 * as well.
 */
class Events implements Signal.Listener<String> {

	private static final int LIMIT = 1 << 20;

	private final BridgeAudio audio;

	private final Out pending = new Out( 4096 );
	private boolean listening;

	//as of the last frame
	private Hero hero;
	private int hp, level;
	private boolean alive;
	private int target = -1;
	private boolean swung;
	private float shake;
	private float pickup;
	private Visual fader;
	private boolean bossSlain;
	private int wandAsks = -1;

	Events( BridgeAudio audio ) {
		this.audio = audio;
	}

	void clientChanged( boolean present ) {
		synchronized (pending) {
			pending.clear();
			listening = present;
		}
		hero = null;
		wandAsks = -1;
	}

	/** false if the client has stopped to take anything */
	boolean keepsUp() {
		synchronized (pending) {
			return pending.size < LIMIT;
		}
	}

	void add( String name, int a, int b, String s ) {
		synchronized (pending) {
			if (listening) pending.begin( Msg.EVENT ).str( name ).i32( a ).i32( b ).str( s ).end();
		}
	}

	void drain( Out out ) {
		synchronized (pending) {
			if (pending.size > 0) out.bytes( pending.data, 0, pending.size );
			pending.clear();
		}
	}

	// *** log ***

	/** listens next to the log of the scene, which claims the signal for itself whenever one is made */
	void listenToLog( int alreadyHeard ) {
		GLog.update.add( this );
		ArrayList<String> waiting = QuestUi.logPending();
		synchronized (waiting) {
			if (alreadyHeard > waiting.size()) alreadyHeard = 0;
			for (int i = alreadyHeard; i < waiting.size(); i++) onSignal( waiting.get( i ) );
		}
	}

	static int logWaiting() {
		ArrayList<String> waiting = QuestUi.logPending();
		synchronized (waiting) {
			return waiting.size();
		}
	}

	@Override
	public boolean onSignal( String text ) {
		if (text == null || text.equals( GLog.NEW_LINE )) return false;
		int colour = CharSprite.DEFAULT;
		if (text.startsWith( GLog.POSITIVE )) {
			text = text.substring( GLog.POSITIVE.length() );
			colour = CharSprite.POSITIVE;
		} else if (text.startsWith( GLog.NEGATIVE )) {
			text = text.substring( GLog.NEGATIVE.length() );
			colour = CharSprite.NEGATIVE;
		} else if (text.startsWith( GLog.WARNING )) {
			text = text.substring( GLog.WARNING.length() );
			colour = CharSprite.WARNING;
		} else if (text.startsWith( GLog.HIGHLIGHT )) {
			text = text.substring( GLog.HIGHLIGHT.length() );
			colour = CharSprite.NEUTRAL;
		}
		synchronized (pending) {
			if (listening) pending.begin( Msg.LOG ).str( text ).i32( 0xFF000000 | colour ).end();
		}
		return false;
	}

	// *** watching ***

	void sceneChanged( Scene scene ) {
		if (scene instanceof InterlevelScene) {
			InterlevelScene.Mode mode = InterlevelScene.mode;
			int to = Dungeon.depth;
			if (InterlevelScene.curTransition != null) to = InterlevelScene.curTransition.destDepth;
			if (mode == InterlevelScene.Mode.DESCEND) {
				add( "descend", Dungeon.hero == null ? 1 : to, 0, "" );
			} else if (mode == InterlevelScene.Mode.ASCEND) {
				add( "ascend", to, 0, "" );
			} else if (mode == InterlevelScene.Mode.FALL) {
				add( "fall", Dungeon.depth + 1, 0, "" );
			}
		}
		target = -1;
		swung = false;
		pickup = 0;
		bossSlain = false;
		//a new camera, which does not shake yet
		shake = 0;
	}

	private RectF bossFrame;

	/** the sound alone will not do: a duel won plays it too */
	private boolean bossBanner( Scene scene ) {
		synchronized (scene) {
			for (int i = 0; i < scene.length; i++) {
				Gizmo g = QuestNoosa.member( scene, i );
				if (!(g instanceof Banner) || !g.exists) continue;
				if (bossFrame == null) bossFrame = QuestNoosa.frame( BannerSprites.get( BannerSprites.Type.BOSS_SLAIN ) );
				RectF f = QuestNoosa.frame( (Banner)g );
				if (f != null && f.left == bossFrame.left && f.top == bossFrame.top) return true;
			}
		}
		return false;
	}

	/** parts is null outside the dungeon */
	void watch( QuestScenes.Parts parts ) {
		Camera main = Camera.main;
		if (main != null) {
			float time = QuestNoosa.shakeTime( main );
			if (time > shake + 0.001f) {
				add( "shake", Math.round( QuestNoosa.shakePower( main ) * 1000 ), Math.round( time * 1000 ), "" );
			}
			shake = time;
		}
		CellSelector selector = parts == null ? null : QuestScenes.selector();
		int asks = selector == null ? -1 : QuestWands.asksAbout( selector.listener );
		if (asks != wandAsks) add( "wandAsks", asks, 0, "" );
		wandAsks = asks;
		if (parts == null) return;

		if (main != null) {
			Visual followed = main.followTarget();
			if (followed instanceof CharSprite) {
				Char ch = ((CharSprite)followed).ch;
				if (ch != null && ch != Dungeon.hero) {
					add( "focus", ch.id(), -1, "" );
					//so that asking for the same one again is noticed; nobody sees where this camera looks
					main.panFollow( null, 5f );
				}
			}
		}

		Visual f = QuestScenes.fader();
		if (f != fader) {
			fader = f;
			//its colour is in the texture
			if (f != null && f instanceof com.watabou.noosa.Image && ((com.watabou.noosa.Image)f).texture.bitmap != null) {
				add( "flash", ((com.watabou.noosa.Image)f).texture.getPixel( 0, 0 ), QuestScenes.faderLight( f ) ? 1 : 0, "" );
			}
		}

		float left = QuestUi.pickupLeft( (Toolbar)parts.toolbar );
		if (left > pickup) add( "pickup", 0, 0, "" );
		pickup = left;

		boolean slain = bossBanner( parts.scene );
		if (slain && !bossSlain) add( "bossSlain", 0, 0, "" );
		bossSlain = slain;

		Hero h = Dungeon.hero;
		if (h == null) return;
		if (h != hero) {
			hero = h;
			hp = h.HP;
			level = h.lvl;
			alive = h.isAlive();
		}
		if (h.HP < hp) add( "heroHurt", hp - h.HP, 0, "" );
		hp = h.HP;
		if (h.lvl > level) add( "levelUp", h.lvl, 0, "" );
		level = h.lvl;
		if (alive && !h.isAlive()) add( "heroDied", 0, 0, "" );
		alive = h.isAlive();

		//a blow lands when its animation ends, and that is when the hero forgets about the target
		Char attacked = h.attackTarget(); //read once: the thread of the actors can take it away at any moment
		if (attacked != null) {
			target = attacked.pos;
			if (h.sprite != null && QuestSprites.animation( h.sprite ) == 2) swung = true;
		} else {
			if (target != -1 && swung) {
				add( audio.playedRecently( Assets.Sounds.MISS ) ? "heroMiss" : "heroHit", target, 0, "" );
			}
			target = -1;
			swung = false;
		}
	}
}
