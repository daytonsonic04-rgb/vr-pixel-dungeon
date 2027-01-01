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
import com.badlogic.gdx.InputProcessor;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndSettings;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndGame;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.SPDAction;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.QuestWands;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.shatteredpixel.shatteredpixeldungeon.ui.RightClickMenu;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.watabou.input.GameAction;
import com.watabou.input.KeyBindings;
import com.watabou.input.KeyEvent;
import com.watabou.input.PointerEvent;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.QuestNoosa;

import java.util.HashMap;
import java.util.HashSet;

/** Turns messages of the client into what the player would have done in the 2D game. For the game thread. */
class Inputs {

	//codes that no key or button has, one for each action
	private static final int FIRST_KEY = 5000;

	//a step asked for just before the hero is ready is a step, not a mistake
	private static final float STEP_PATIENCE = 0.25f;

	private static final GameAction[][] STEPS = {
			{ SPDAction.NW, SPDAction.N, SPDAction.NE },
			{ SPDAction.W, null, SPDAction.E },
			{ SPDAction.SW, SPDAction.S, SPDAction.SE }
	};

	/** instead of a mouse button: the trigger, with what is in the hand pointed there */
	private static final int POINTED = 3;

	private final Texts texts;

	private final HashMap<String, GameAction> actions = new HashMap<>();
	private final HashSet<GameAction> held = new HashSet<>();
	private final HashMap<Integer, float[]> pointers = new HashMap<>();

	private GameAction step;
	private float stepLeft;
	private int stepX, stepY;

	Inputs( Texts texts ) {
		this.texts = texts;
		for (GameAction a : GameAction.allActions()) {
			actions.put( a.name(), a );
			if (a != GameAction.NONE) KeyBindings.addHardBinding( FIRST_KEY + a.code(), a );
		}
	}

	/** nobody is there anymore to let go */
	void releaseAll() {
		for (GameAction a : held) KeyEvent.addKeyEvent( new KeyEvent( FIRST_KEY + a.code(), false ) );
		held.clear();
		InputProcessor in = Gdx.input.getInputProcessor();
		for (int id : pointers.keySet()) {
			float[] p = pointers.get( id );
			in.touchCancelled( (int)p[0], (int)p[1], id, (int)p[2] );
		}
		pointers.clear();
		step = null;
		QuestWands.forget();
	}

	/** what was put into the queue before has to happen before */
	private static void flush() {
		Game.inputHandler.processAllEvents();
	}

	private static boolean inDungeon() {
		return Game.scene() instanceof GameScene && Dungeon.hero != null && Dungeon.level != null && !Game.switchingScene()
				&& QuestScenes.selector() != null;
	}

	void key( GameAction a, boolean pressed ) {
		//a click that is still waiting may open that window
		flush();
		//the window of the key bindings that waits for a key would take our codes for one, and they have no names
		if (KeyBindings.bindingKey) {
			if (pressed && a == GameAction.BACK) {
				Window window = top( Window.class );
				if (window != null) window.onBackPressed();
			}
			return;
		}
		KeyEvent.addKeyEvent( new KeyEvent( FIRST_KEY + a.code(), pressed ) );
	}

	void tap( GameAction a ) {
		key( a, true );
		key( a, false );
	}

	void action( String name, boolean pressed ) {
		GameAction a = actions.get( name );
		if (a == null || a == GameAction.NONE) return;
		if (pressed) {
			if (!held.add( a )) return;
		} else {
			if (!held.remove( a )) return;
		}
		key( a, pressed );
	}

	void step( int dx, int dy ) {
		GameAction a = STEPS[1 + Integer.signum( dy )][1 + Integer.signum( dx )];
		if (a == null) return;
		if (!inDungeon() || Dungeon.hero.ready || GameScene.interfaceBlockingHero()) {
			step = null;
			take( a, dx, dy );
		} else {
			step = a;
			stepX = dx;
			stepY = dy;
			stepLeft = STEP_PATIENCE;
		}
	}

	/** The menu and the settings take every key for themselves, but the hero may walk while they are open. */
	private void take( GameAction a, int dx, int dy ) {
		flush();
		if (!inDungeon() || !onlyMenu()) {
			tap( a );
			return;
		}
		Hero hero = Dungeon.hero;
		if (!hero.ready || QuestScenes.selector().listener != QuestScenes.defaultListener()) return;
		hero.resting = false;
		int w = Dungeon.level.width(), x = hero.pos % w + Integer.signum( dx ), y = hero.pos / w + Integer.signum( dy );
		if (x < 0 || y < 0 || x >= w || y >= Dungeon.level.height()) return;
		if (hero.handle( x + y * w )) hero.next();
	}

	/** windows are open, and none but the menu or the settings */
	private static boolean onlyMenu() {
		boolean any = false;
		Group scene = Game.scene();
		synchronized (scene) {
			for (int i = 0; i < scene.length; i++) {
				Gizmo g = QuestNoosa.member( scene, i );
				if (!(g instanceof Window) || !g.exists || !g.visible) continue;
				if (!(g instanceof WndGame) && !(g instanceof WndSettings)) return false;
				any = true;
			}
		}
		return any;
	}

	/** once a frame */
	void update( float elapsed ) {
		if (step == null) return;
		if (!inDungeon() || (stepLeft -= elapsed) < 0) {
			step = null;
		} else if (Dungeon.hero.ready) {
			take( step, stepX, stepY );
			step = null;
		}
	}

	void pointer( int phase, int id, int button, float fx, float fy ) {
		if (Float.isNaN( fx ) || Float.isNaN( fy )) return;
		InputProcessor in = Gdx.input.getInputProcessor();
		int x = (int)Math.max( 0, Math.min( Game.width - 1, fx ) ), y = (int)Math.max( 0, Math.min( Game.height - 1, fy ) );
		switch (phase) {
			case 0:
				texts.touched( x, y );
				//menus open where the pointer is, and a touch does not say so by itself
				if (id == 0) in.mouseMoved( x, y );
				pointers.put( id, new float[]{ x, y, button } );
				in.touchDown( x, y, id, button );
				break;
			case 1: {
				float[] down = pointers.remove( id );
				if (down == null) break;
				//clicks go before keys in the queue, so a key from before this one would reach the window that it opens
				flush();
				in.touchUp( x, y, id, (int)down[2] );
				break;
			}
			case 2: {
				float[] down = pointers.get( id );
				if (down == null) break;
				down[0] = x;
				down[1] = y;
				in.touchDragged( x, y, id );
				break;
			}
			case 3:
				in.mouseMoved( x, y );
				break;
			case 4: {
				float[] down = pointers.remove( id );
				if (down != null) in.touchCancelled( x, y, id, (int)down[2] );
				break;
			}
		}
	}

	void scroll( float x, float y, float amount ) {
		flush();
		QuestNoosa.hover( (int)x, (int)y );
		Gdx.input.getInputProcessor().scrolled( 0, amount );
	}

	/** the topmost of a kind, or null */
	static <T extends Gizmo> T top( Class<T> kind ) {
		Group scene = Game.scene();
		if (scene == null) return null;
		synchronized (scene) {
			for (int i = scene.length - 1; i >= 0; i--) {
				Gizmo g = QuestNoosa.member( scene, i );
				if (g != null && g.exists && g.visible && kind.isInstance( g )) return kind.cast( g );
			}
		}
		return null;
	}

	void cell( int cell, int button ) {
		if (!inDungeon() || cell < 0 || cell >= Dungeon.level.length()) return;
		flush();
		RightClickMenu menu = top( RightClickMenu.class );
		if (menu != null) {
			//it goes away when the pointer leaves it, and so it has
			menu.destroy();
			menu.killAndErase();
		}
		Window window = top( Window.class );
		if (window != null) {
			//what a click next to it does
			window.onBackPressed();
			return;
		}
		if (!inDungeon()) return;
		//a click ends a rest as well
		CellSelector selector = QuestScenes.selector();
		if (button == POINTED && QuestWands.pull( cell, selector.listener, selector.listener == QuestScenes.defaultListener() )) return;
		QuestWands.forget();
		if (button == PointerEvent.LEFT || button == POINTED) {
			GameScene.handleCell( cell );
		} else {
			//what opens at the pointer would do so where that was last, perhaps outside
			QuestNoosa.hover( Game.width / 2, Game.height / 2 );
			selector.select( cell, button );
		}
	}

	private static final GameAction[] SLOTS = { SPDAction.QUICKSLOT_1, SPDAction.QUICKSLOT_2, SPDAction.QUICKSLOT_3,
			SPDAction.QUICKSLOT_4, SPDAction.QUICKSLOT_5, SPDAction.QUICKSLOT_6 };

	void quickSlot( int slot, int mode ) {
		if (!inDungeon() || slot >= SLOTS.length) return;
		if (mode == 0) {
			tap( SLOTS[slot] );
		} else {
			flush();
			if (inDungeon() && Dungeon.hero.ready && !GameScene.interfaceBlockingHero()) QuestUi.longClick( slot );
		}
	}

	void pickUp() {
		if (!inDungeon()) return;
		flush();
		if (!inDungeon() || GameScene.interfaceBlockingHero()) return;
		if (Dungeon.hero.ready && Dungeon.level.heaps.get( Dungeon.hero.pos ) != null
				&& Dungeon.hero.handle( Dungeon.hero.pos )) {
			Dungeon.hero.next();
		}
	}

	void text( int kind, String text ) {
		flush();
		texts.type( kind, text );
	}
}
