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

import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.SPDAction;
import com.shatteredpixel.shatteredpixeldungeon.Statistics;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Necromancer;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Pylon;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.YogDzewa;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.YogFist;
import com.shatteredpixel.shatteredpixeldungeon.items.Amulet;
import com.shatteredpixel.shatteredpixeldungeon.items.Dewdrop;
import com.shatteredpixel.shatteredpixeldungeon.items.Gold;
import com.shatteredpixel.shatteredpixeldungeon.items.Heap;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.KindOfWeapon;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.CrystalKey;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.IronKey;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.Key;
import com.shatteredpixel.shatteredpixeldungeon.items.keys.WornKey;
import com.shatteredpixel.shatteredpixeldungeon.items.potions.PotionOfLiquidFlame;
import com.shatteredpixel.shatteredpixeldungeon.items.scrolls.ScrollOfMagicMapping;
import com.shatteredpixel.shatteredpixeldungeon.journal.Notes;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.Sword;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.Terrain;
import com.shatteredpixel.shatteredpixeldungeon.levels.features.LevelTransition;
import com.shatteredpixel.shatteredpixeldungeon.scenes.AmuletScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.scenes.RankingsScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.SurfaceScene;
import com.shatteredpixel.shatteredpixeldungeon.ui.StyledButton;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndOptions;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.Scene;
import com.watabou.utils.PathFinder;

import java.util.ArrayList;
import java.util.Arrays;

/**
 * Plays the game by itself, for tests. Everything it does goes through the input that a client uses. It decides by what
 * the player can see, but it is no good player: it fights whatever comes, so it needs "god on" to get far.
 */
class Bot {

	private static final int PATIENCE = 3;
	private static final int EXPLORE = 250;
	/** the quickslot with scrolls of magic mapping, for when searching takes too long */
	private static final int MAPS = 5;
	/** and the one with something against grass */
	private static final int FIRE = 4;

	private final Inputs inputs;

	private Level level;
	private int decisions;
	private int[] tried;
	/** the same for attacks, and forgotten whenever one of them did something */
	private int[] fought;
	private long health;
	/** decisions since anybody was hurt, and since the hero moved */
	private int unharmed, still;
	private int stood = -1;
	private int[] searched;
	private int lastTarget = -1, lastPos = -1;
	private int windowTries;
	private float wait;
	private float idle;
	private float releaseX, releaseY;
	private boolean release;
	private boolean ending;
	private boolean stuck;
	private int lastFire;
	private int searches, searchesBefore;
	private int maps;
	private final StringBuilder path = new StringBuilder();

	/** with god mode it gets what it needs to fight, on every floor */
	private final boolean armed;

	Bot( Inputs inputs, boolean armed ) {
		this.inputs = inputs;
		this.armed = armed;
	}

	/** no use to be immortal if every fight takes forever */
	private static void arm() {
		KindOfWeapon w = Dungeon.hero.belongings.weapon();
		if (w == null) {
			//a trap that disarms took it
			w = new Sword();
			Dungeon.hero.belongings.weapon = w;
			w.activate( Dungeon.hero );
		}
		if (w.level() < 40) {
			w.upgrade( 40 );
			w.identify();
		}
		Dungeon.hero.STR = Math.max( Dungeon.hero.STR, 30 );
		if (Dungeon.hero.belongings.getItem( ScrollOfMagicMapping.class ) == null) {
			Item m = new ScrollOfMagicMapping().quantity( 30 ).identify();
			if (m.collect()) Dungeon.quickslot.setSlot( MAPS, m );
			Item f = new PotionOfLiquidFlame().quantity( 60 ).identify();
			if (f.collect()) Dungeon.quickslot.setSlot( FIRE, f );
		}
	}

	/** what it knew when it gave up, in the output of the host */
	private boolean giveUp( String why ) {
		stuck = true;
		StringBuilder b = new StringBuilder( "bot: " + why + ", decisions " + decisions + ", locked " + Dungeon.level.locked + ", hero " + Dungeon.hero.pos + ", last " + lastTarget + ", exit " + Dungeon.level.exit() + "\n" );
		int w = Dungeon.level.width();
		for (int c = 0; c < Dungeon.level.length(); c++) {
			Level l = Dungeon.level;
			int t = l.map[c];
			char x = c == Dungeon.hero.pos ? '@' : c == l.exit() ? '>' : l.heaps.get( c ) != null ? '*' : t == Terrain.SECRET_DOOR ? '?' : t == Terrain.LOCKED_DOOR ? 'L'
					: t == Terrain.CRYSTAL_DOOR ? 'C' : t == Terrain.DOOR || t == Terrain.OPEN_DOOR ? '+' : Actor.findChar( c ) != null ? 'M' : l.pit[c] ? ':' : l.avoid[c] ? '^' : l.passable[c] ? '.' : l.solid[c] ? '#' : 'o';
			b.append( known( c, l ) ? x : x == '#' ? ' ' : x == '.' ? ',' : x );
			if (c % w == w - 1) b.append( '\n' );
		}
		System.err.print( b );
		for (String l : QuestScenes.actors().split( "\n" )) System.err.println( "bot: " + l );
		b.setLength( 0 );
		for (Object o : Dungeon.hero.buffs()) b.append( ' ' ).append( o.getClass().getSimpleName() );
		System.err.println( "bot: buffs" + b + ", ready " + Dungeon.hero.ready + ", window " + Inputs.top( Window.class ) );
		for (Mob m : Dungeon.level.mobs.toArray( new Mob[0] )) System.err.println( "bot: " + m.getClass().getSimpleName() + " at " + m.pos + " " + m.HP + "/" + m.HT + " " + m.alignment + " seen " + Dungeon.level.heroFOV[m.pos] );
		return false;
	}

	boolean reachedEnding() {
		return ending;
	}

	String summary() {
		return (ending ? "reached an ending" : stuck ? "got stuck" : "the hero died") + " at depth " + Dungeon.depth
				+ ", deepest " + Statistics.deepestFloor + ", searches " + searches + ", maps " + maps + ", way " + path;
	}

	/** once a frame; false when it is over */
	boolean update() {
		if (release) {
			release = false;
			inputs.pointer( 1, 0, 0, releaseX, releaseY );
			return true;
		}
		Scene scene = Game.scene();
		if (Game.switchingScene() || scene == null) return true;
		if ((wait -= Game.elapsed) > 0) return true;

		if (scene instanceof RankingsScene || scene instanceof SurfaceScene) {
			ending = true;
			return false;
		}
		if (scene instanceof InterlevelScene) {
			//goes on once there is something to go on from
			inputs.tap( SPDAction.WAIT );
			wait = 0.5f;
			return true;
		}
		if (scene instanceof AmuletScene) {
			//the first of its two buttons ends the game
			ArrayList<StyledButton> buttons = buttons( scene );
			if (!buttons.isEmpty()) click( buttons.get( 0 ) );
			wait = 1;
			return true;
		}
		if (!(scene instanceof GameScene) || Dungeon.hero == null || Dungeon.level == null) {
			stuck = true;
			return false;
		}
		if (!Dungeon.hero.isAlive()) return false;

		Window window = Inputs.top( Window.class );
		if (window != null) {
			window( window );
			return true;
		}
		windowTries = 0;
		if (!Debug.heroTurn()) {
			//an animation that never ends would hang the game for a player as well
			return progress();
		}
		return progress() && decide();
	}

	private long state;

	/** false if nothing has changed for two minutes of the game's time */
	private boolean progress() {
		long now = Dungeon.depth * 31L + Dungeon.hero.pos;
		for (Mob m : Dungeon.level.mobs.toArray( new Mob[0] )) now = now * 31 + m.HP + m.pos;
		for (int c = 0; c < Dungeon.level.length(); c++) if (known( c, Dungeon.level )) now++;
		now = now * 31 + Dungeon.level.heaps.size;
		if (now != state) {
			state = now;
			idle = 0;
		} else if ((idle += Game.elapsed) > 120) {
			return giveUp( "nothing happens" );
		}
		return true;
	}

	// *** windows and buttons ***

	private static ArrayList<StyledButton> buttons( Group g ) {
		ArrayList<StyledButton> all = new ArrayList<>();
		synchronized (g) {
			for (int i = 0; i < g.length; i++) {
				Gizmo m = QuestNoosa.member( g, i );
				if (m instanceof StyledButton && m.isActive() && m.visible) all.add( (StyledButton)m );
			}
		}
		return all;
	}

	private void click( StyledButton b ) {
		Camera c = b.camera();
		releaseX = (b.centerX() - c.scroll.x) * c.zoom + c.x;
		releaseY = (b.centerY() - c.scroll.y) * c.zoom + c.y;
		inputs.pointer( 0, 0, 0, releaseX, releaseY );
		release = true;
	}

	private void window( Window w ) {
		windowTries++;
		wait = 0.2f;
		ArrayList<StyledButton> buttons = buttons( w );
		//a question is about what the bot was about to do, so the answer is yes
		if (!buttons.isEmpty() && (w instanceof WndOptions || windowTries > 3)) {
			click( buttons.get( windowTries / 2 % buttons.size() ) );
		} else {
			inputs.tap( SPDAction.BACK );
		}
	}

	// *** the dungeon ***

	private boolean known( int c ) {
		return known( c, level );
	}

	private static boolean known( int c, Level level ) {
		return level.visited[c] || level.mapped[c];
	}

	private boolean decide() {
		Hero hero = Dungeon.hero;
		if (level != Dungeon.level) {
			level = Dungeon.level;
			if (armed) arm();
			decisions = 0;
			lastFire = -5;
			searchesBefore = searches;
			tried = new int[level.length()];
			fought = new int[level.length()];
			searched = new int[level.length()];
			lastTarget = -1;
			path.append( Dungeon.depth ).append( ' ' );
		}
		decisions++;
		if (decisions % 1000 == 0) {
			StringBuilder b = new StringBuilder( "bot: depth " + Dungeon.depth + " after " + decisions + ":" );
			for (Mob m : level.mobs.toArray( new Mob[0] )) if (quarry( m )) b.append( ' ' ).append( m.getClass().getSimpleName() ).append( ' ' ).append( m.HP ).append( " at " ).append( level.distance( m.pos, hero.pos ) );
			System.err.println( b.append( ", " ).append( level.mobs.size() ).append( " mobs" ) );
		}
		if (decisions > (level.locked ? 10000 : 6000)) {
			return giveUp( "too long on one floor" );
		}

		//a fight moves on, so what was in the way may be gone
		if (level.locked && decisions % 100 == 0) Arrays.fill( tried, 0 );

		int[] dist = distances( hero.pos );

		long hp = 0;
		for (Mob m : level.mobs.toArray( new Mob[0] )) hp = hp * 31 + m.id() * 7 + m.HP;
		if (hp != health) {
			Arrays.fill( fought, 0 );
			unharmed = 0;
		} else {
			unharmed++;
		}
		health = hp;
		still = hero.pos == stood ? still + 1 : 0;
		stood = hero.pos;

		//fight, nearest first
		Mob best = null;
		Mob untouchable = null;
		Mob last = null;
		for (Mob m : level.mobs.toArray( new Mob[0] )) {
			if (m.alignment != Char.Alignment.ENEMY || !m.isAlive() || !level.heroFOV[m.pos] && !quarry( m )) continue;
			if (untouchable( m )) {
				untouchable = m;
				continue;
			}
			if (!level.heroFOV[m.pos]) continue;
			if (near( dist, m.pos ) == Integer.MAX_VALUE || fought[m.pos] > 12) continue;
			//those that call others first, as long as they can be got at
			if (m instanceof Necromancer && fought[m.pos] > 2) {
				if (last == null) last = m;
				continue;
			}
			if (best == null || rank( m ) > rank( best ) || rank( m ) == rank( best ) && near( dist, m.pos ) < near( dist, best.pos )) best = m;
		}
		Item fire = Dungeon.quickslot.getItem( FIRE );
		boolean aiming = GameScene.cancelCellSelector();
		for (Mob m : level.mobs.toArray( new Mob[0] )) {
			//the grass hides it as well, but not where it is
			if (!inGrass( m ) || m.isInvulnerable( Hero.class ) || level.distance( hero.pos, m.pos ) > 6) continue;
			if (aiming || !(fire instanceof PotionOfLiquidFlame) || fire.quantity() == 0) continue;
			if (decisions - lastFire < 4) {
				if (best == null) {
					inputs.tap( SPDAction.WAIT );
					return true;
				}
				break;
			}
			lastFire = decisions;
			inputs.quickSlot( FIRE, 0 );
			inputs.cell( m.pos, 0 );
			return true;
		}
		if (best == null) best = last;
		if (best != null && !level.locked && !level.adjacent( best.pos, hero.pos ) && unharmed > 40) {
			//it cannot be got at, or comes and goes, so it does something else for a while
			if (unharmed > 200) unharmed = 0;
			best = null;
		}
		if (level.locked && (best == null || !level.adjacent( best.pos, hero.pos ))) {
			//Those around would only become more on the way to the one that matters, as Yog calls new ones all the time
			Mob close = null;
			for (Mob m : level.mobs.toArray( new Mob[0] )) {
				if (m.alignment != Char.Alignment.ENEMY || !m.isAlive() || !level.adjacent( m.pos, hero.pos ) || untouchable( m )) continue;
				if (fought[m.pos] <= 12 && (close == null || m.HP < close.HP)) close = m;
			}
			if (close != null) {
				act( close.pos, fought );
				return true;
			}
		}
		if (best != null && still > 2) {
			//no use to try to walk when they are all around
			act( best.pos, fought );
			return true;
		}
		if (best != null && quarry( best )) {
			act( best.pos, fought );
			return true;
		}
		//others keep coming until these are dead. A player knows where they are, or follows the sparks to a pylon
		for (Mob m : level.mobs.toArray( new Mob[0] )) {
			if (!quarry( m ) || level.heroFOV[m.pos] || untouchable( m )) continue;
			int to = -1;
			for (int c = 0; c < dist.length; c++) {
				if (dist[c] == Integer.MAX_VALUE || c == hero.pos || tried[c] > PATIENCE || Actor.findChar( c ) != null) continue;
				if (level.distance( c, m.pos ) > 1 && !frontier( c )) continue;
				if (to == -1 || way( c, m.pos, dist ) < way( to, m.pos, dist )) to = c;
			}
			if (to != -1) {
				act( to );
				return true;
			}
		}
		if (best != null) {
			act( best.pos, fought );
			return true;
		}
		if (untouchable != null && level.locked) {
			//it may only be so where it is now, and follow. The fists of Yog are, near Yog
			int from = untouchable.pos;
			for (Mob m : level.mobs.toArray( new Mob[0] )) if (m instanceof YogDzewa) from = m.pos;
			//they come after the hero, but only while they see him, so he shows himself and then leaves
			int away = decisions / 25 % 2 == 0 ? 6 : 10;
			int spot = -1;
			for (int c = 0; c < dist.length; c++) {
				if (dist[c] == Integer.MAX_VALUE || Actor.findChar( c ) != null && c != hero.pos || leave( c ) || tried[c] > PATIENCE) continue;
				int off = Math.abs( level.distance( c, from ) - away ), best0 = spot == -1 ? 0 : Math.abs( level.distance( spot, from ) - away );
				if (spot == -1 || off < best0 || off == best0 && dist[c] < dist[spot]) spot = c;
			}
			if (spot != -1 && spot != hero.pos) {
				act( spot );
			} else {
				inputs.tap( SPDAction.WAIT );
			}
			return true;
		}

		//things to take
		int target = -1;
		for (Heap h : level.heaps.valueList()) {
			if (!h.seen || !known( h.pos ) || !wants( h ) || h.type == Heap.Type.FOR_SALE || h.type == Heap.Type.CRYSTAL_CHEST
					|| h.type == Heap.Type.LOCKED_CHEST || tried[h.pos] > PATIENCE) continue;
			int d = h.type == Heap.Type.HEAP ? dist[h.pos] : near( dist, h.pos );
			if (d != Integer.MAX_VALUE && (target == -1 || d < near( dist, target ))) target = h.pos;
		}
		if (target != -1) {
			act( target );
			return true;
		}

		//leave when it has seen enough
		int exit = level.exit();
		LevelTransition out = exit < 0 ? null : level.getTransition( exit );
		boolean canLeave = out != null && !level.locked && Dungeon.depth < 26 && known( exit ) && near( dist, exit ) != Integer.MAX_VALUE
				&& (level.map[exit] != Terrain.LOCKED_EXIT || Notes.keyCount( new WornKey( Dungeon.depth ) ) > 0)
				&& (level.map[exit] == Terrain.EXIT || level.map[exit] == Terrain.UNLOCKED_EXIT || level.map[exit] == Terrain.LOCKED_EXIT);
		if (canLeave && decisions > EXPLORE && tried[exit] < 40) {
			act( exit );
			return true;
		}

		//doors to open, and places to see
		int door = -1, frontier = -1;
		for (int c = 0; c < dist.length; c++) {
			if (!known( c )) continue;
			int t = level.map[c];
			if (t == Terrain.LOCKED_DOOR && Notes.keyCount( new IronKey( Dungeon.depth ) ) > 0
					|| t == Terrain.CRYSTAL_DOOR && Notes.keyCount( new CrystalKey( Dungeon.depth ) ) > 0) {
				if (tried[c] <= PATIENCE && near( dist, c ) != Integer.MAX_VALUE) door = c;
			}
			if (dist[c] == Integer.MAX_VALUE || c == hero.pos || tried[c] > PATIENCE || leave( c ) || !frontier( c )) continue;
			if (frontier == -1 || dist[c] < dist[frontier]) frontier = c;
		}
		if (door != -1 || frontier != -1) {
			act( door != -1 ? door : frontier );
			return true;
		}
		if (canLeave && tried[exit] < 40) {
			act( exit );
			return true;
		}
		if (level.locked) {
			//somebody will come
			inputs.tap( SPDAction.WAIT );
			return true;
		}

		//nothing left, so there must be something hidden
		Item map = Dungeon.quickslot.getItem( MAPS );
		//over a trap if there is no other way
		for (int c = 0; c < dist.length; c++) {
			if (!known( c ) || !level.avoid[c] || level.pit[c] || level.solid[c] || tried[c] > PATIENCE || near( dist, c ) == Integer.MAX_VALUE) continue;
			for (int i : PathFinder.NEIGHBOURS8) {
				int n = c + i;
				if (known( n ) && level.passable[n] && dist[n] == Integer.MAX_VALUE) {
					act( c );
					return true;
				}
			}
		}
		if (searches - searchesBefore > 25 && map instanceof ScrollOfMagicMapping && map.quantity() > 0) {
			searchesBefore = searches;
			maps++;
			inputs.quickSlot( MAPS, 0 );
			Arrays.fill( tried, 0 );
			wait = 0.5f;
			return true;
		}
		if (decisions > 3000) {
			return giveUp( "no way on" );
		}
		int spot = -1;
		for (int c = 0; c < dist.length; c++) {
			if (dist[c] == Integer.MAX_VALUE || leave( c ) || Actor.findChar( c ) != null && c != hero.pos) continue;
			if (spot == -1 || cost( c, dist ) < cost( spot, dist )) spot = c;
		}
		if (spot == -1 || spot == hero.pos || tried[spot] > PATIENCE) {
			searches++;
			for (int c = 0; c < dist.length; c++) if (level.distance( c, hero.pos ) <= (hero.heroClass == HeroClass.ROGUE ? 2 : 1)) searched[c]++;
			//the first asks where to look, the second takes that as looking around
			inputs.tap( SPDAction.EXAMINE );
			inputs.tap( SPDAction.EXAMINE );
			wait = 0.1f;
			lastTarget = -1;
			//what it could not get to before may be open now
			if (searches % 10 == 0) Arrays.fill( tried, 0 );
		} else {
			act( spot );
		}
		return true;
	}

	private static int rank( Mob m ) {
		return quarry( m ) ? 2 : m instanceof Necromancer ? 1 : 0;
	}

	/** what has to die for the fight to end */
	private static boolean quarry( Mob m ) {
		return m instanceof Pylon && m.alignment == Char.Alignment.ENEMY || m instanceof YogDzewa || m instanceof YogFist;
	}

	/** a full backpack would have no place for what matters */
	private static boolean wants( Heap h ) {
		if (h.type != Heap.Type.HEAP) return true;
		Item i = h.peek();
		if (i instanceof Dewdrop) return Dungeon.hero.HP < Dungeon.hero.HT;
		return i instanceof Gold || i instanceof Key || i instanceof Amulet || Dungeon.hero.belongings.backpack.items.size() < 12;
	}

	/** going to a cell with something on it means to pick that up */
	private boolean leave( int c ) {
		Heap h = level.heaps.get( c );
		return h != null && h.seen && !wants( h );
	}

	/** where it is now */
	private boolean untouchable( Mob m ) {
		if (m instanceof YogDzewa) {
			//it is before it has seen the hero as well, but then it has to be gone to
			for (Mob f : level.mobs.toArray( new Mob[0] )) if (f instanceof YogFist && f.isAlive()) return true;
			return false;
		}
		if (m.isInvulnerable( Hero.class )) return true;
		return false;
	}

	/** the grass around it protects this one */
	private boolean inGrass( Mob m ) {
		if (!(m instanceof YogFist.SoiledFist)) return false;
		int grass = 0;
		for (int i : PathFinder.NEIGHBOURS9) if (level.map[m.pos + i] == Terrain.FURROWED_GRASS || level.map[m.pos + i] == Terrain.HIGH_GRASS) grass++;
		return grass >= 3;
	}

	private int way( int c, int to, int[] dist ) {
		return dist[c] + 2 * level.distance( c, to );
	}

	/** dead ends and long walls first, and not where it has searched */
	private int cost( int c, int[] dist ) {
		int walls = 0;
		for (int dy = -1; dy <= 1; dy++) {
			for (int dx = -1; dx <= 1; dx++) {
				int n = c + dx + dy * level.width();
				if (n >= 0 && n < level.length() && level.solid[n]) walls++;
			}
		}
		return searched[c] * 200 + dist[c] - walls * 8;
	}

	private void act( int cell ) {
		act( cell, tried );
	}

	private void act( int cell, int[] tried ) {
		if (Dungeon.hero.rooted && !level.adjacent( cell, Dungeon.hero.pos )) {
			//trying to walk takes no time, so the roots would never be gone
			inputs.tap( SPDAction.WAIT );
			return;
		}
		//counts only what does not get it anywhere
		if (cell == lastTarget && Dungeon.hero.pos == lastPos) tried[cell]++;
		lastTarget = cell;
		lastPos = Dungeon.hero.pos;
		inputs.cell( cell, 0 );
	}

	private boolean frontier( int c ) {
		//stairs lead away from here
		if (level.getTransition( c ) != null) return false;
		int w = level.width();
		int x = c % w, y = c / w;
		for (int dy = -1; dy <= 1; dy++) {
			for (int dx = -1; dx <= 1; dx++) {
				if (x + dx < 0 || y + dy < 0 || x + dx >= w || y + dy >= level.height()) continue;
				int n = c + dx + dy * w;
				if (!known( n ) && level.discoverable[n]) return true;
			}
		}
		return false;
	}

	/** steps to a cell, or to one next to it */
	private int near( int[] dist, int cell ) {
		int best = dist[cell];
		int w = level.width();
		for (int dy = -1; dy <= 1; dy++) {
			for (int dx = -1; dx <= 1; dx++) {
				int n = cell + dx + dy * w;
				if (n >= 0 && n < dist.length && level.distance( n, cell ) <= 1 && dist[n] < best) best = dist[n];
			}
		}
		return best;
	}

	/** steps over what the hero knows and would walk on */
	private int[] distances( int from ) {
		int w = level.width();
		int[] dist = new int[level.length()];
		Arrays.fill( dist, Integer.MAX_VALUE );
		int[] queue = new int[dist.length];
		int head = 0, tail = 0;
		dist[from] = 0;
		queue[tail++] = from;
		while (head < tail) {
			int c = queue[head++];
			int x = c % w;
			for (int dy = -w; dy <= w; dy += w) {
				for (int dx = -1; dx <= 1; dx++) {
					if (x + dx < 0 || x + dx >= w) continue;
					int n = c + dx + dy;
					if (n < 0 || n >= dist.length || dist[n] != Integer.MAX_VALUE || !known( n ) || !level.passable[n]) continue;
					Char ch = Actor.findChar( n );
					if (ch != null && ch.alignment == Char.Alignment.NEUTRAL && level.heroFOV[n]) continue;
					dist[n] = dist[c] + 1;
					queue[tail++] = n;
				}
			}
		}
		return dist;
	}
}
