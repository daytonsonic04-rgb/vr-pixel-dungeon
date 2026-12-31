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
import com.badlogic.gdx.files.FileHandle;
import com.shatteredpixel.shatteredpixeldungeon.Badges;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.Statistics;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Hunger;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Invulnerability;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.QuestBuffs;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.Amulet;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.journal.Journal;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.Terrain;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.InterlevelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.PixelScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.SurfaceScene;
import com.shatteredpixel.shatteredpixeldungeon.ui.ActionIndicator;
import com.watabou.utils.FileUtils;
import com.watabou.noosa.Game;
import com.watabou.noosa.Scene;
import com.watabou.utils.Reflection;

import java.util.Locale;

/**
 * Commands for tests and development, see the protocol. Each is answered with a "debug" event: a is 1 if it worked, and
 * s says what happened. Those that reach into the dungeon wait until it is the hero's turn.
 */
class Debug {

	private static final String BASE = "com.shatteredpixel.shatteredpixeldungeon.";
	private static final String[] MOBS = { "actors.mobs.", "actors.mobs.npcs.", "actors.hero.abilities.huntress.SpiritHawk$" };
	private static final String[] ITEMS = { "items.", "items.armor.", "items.armor.curses.", "items.armor.glyphs.",
			"items.artifacts.", "items.bags.", "items.bombs.", "items.food.", "items.journal.", "items.keys.", "items.potions.",
			"items.potions.brews.", "items.potions.elixirs.", "items.potions.exotic.", "items.quest.", "items.remains.",
			"items.rings.", "items.scrolls.", "items.scrolls.exotic.", "items.spells.", "items.stones.", "items.trinkets.",
			"items.wands.", "items.weapon.", "items.weapon.melee.", "items.weapon.missiles.", "items.weapon.missiles.darts.",
			"plants." };

	private final BridgeGame game;
	private final Exporter exporter;
	private final Inputs inputs;
	private final UiSurface surface;

	private String waiting;
	private float waited;
	private boolean god;
	private int speed = 1;
	private String floors;
	private Bot bot;

	Debug( BridgeGame game, Exporter exporter, Inputs inputs, UiSurface surface ) {
		this.game = game;
		this.exporter = exporter;
		this.inputs = inputs;
		this.surface = surface;
	}

	/** how many steps to take where the normal speed is one */
	int speed() {
		return speed;
	}

	//it was split at spaces, which a path may have
	private static String path( String[] c ) {
		return String.join( " ", java.util.Arrays.copyOfRange( c, 1, c.length ) );
	}

	/** before GameScene.create, which lets fall what was dropped into a chasm above, with all that this sets off */
	void beforeScene( Scene scene ) {
		if (floors == null || Dungeon.level == null) return;
		//what the game was when the hero left a floor, so that the original can make the next one from the same
		FileHandle left = Gdx.files.absolute( floors + "/left.dat" );
		if (scene instanceof InterlevelScene && Dungeon.hero != null && Dungeon.hero.isAlive()) {
			//it does so itself a moment later
			Dungeon.saveGame( GamesInProgress.curSlot );
			FileUtils.getFileHandle( GamesInProgress.gameFile( GamesInProgress.curSlot ) ).copyTo( left );
		}
		if (!(scene instanceof GameScene)) return;
		String floor = floors + "/" + Dungeon.depth + "-" + Dungeon.branch;
		FileHandle f = Gdx.files.absolute( floor + ".txt" );
		if (f.exists()) return;
		f.writeString( LevelDump.dump( Dungeon.level ), false, "UTF-8" );
		if (left.exists()) left.moveTo( Gdx.files.absolute( floor + ".dat" ) );
	}

	void answer( boolean ok, String text ) {
		exporter.events.add( "debug", ok ? 1 : 0, 0, text );
	}

	/** Several can be sent at once; they are done one after another. */
	void run( String command ) {
		commands.add( command.trim() );
	}

	private final java.util.ArrayDeque<String> commands = new java.util.ArrayDeque<>();

	static boolean heroTurn() {
		return Game.scene() instanceof GameScene && !Game.switchingScene() && Dungeon.hero != null && Dungeon.level != null
				&& Dungeon.hero.ready && Dungeon.hero.sprite != null;
	}

	/** once a frame, before the game's own update */
	void update() {
		while (waiting != null || !commands.isEmpty()) {
			if (waiting == null) {
				waiting = commands.poll();
				waited = 0;
			}
			String name = waiting.split( " " )[0];
			boolean now = name.equals( "newgame" ) || name.equals( "scene" ) || name.equals( "speed" ) || name.equals( "autoplay" )
					|| name.equals( "verifyui" ) || name.equals( "god" ) || name.equals( "stats" )
					|| name.equals( "load" ) || name.equals( "asktext" )
					|| name.equals( "dumpfloors" );
			if (Game.switchingScene() || !now && !heroTurn()) {
				waited += Game.elapsed;
				if (waited > 20) {
					answer( false, waiting + ": the hero did not get ready" );
					waiting = null;
					continue;
				}
				break;
			}
			String c = waiting;
			waiting = null;
			try {
				String result = execute( c.split( "\\s+" ) );
				answer( true, c + (result.isEmpty() ? "" : ": " + result) );
			} catch (Exception e) {
				answer( false, c + ": " + e );
			}
		}
		if (god && heroTurn()) keepAlive();
		if (bot != null && !bot.update()) {
			answer( bot.reachedEnding(), "autoplay ended: " + bot.summary() );
			bot = null;
		}
	}

	private static void keepAlive() {
		Dungeon.hero.HP = Dungeon.hero.HT;
		QuestBuffs.satisfy( Dungeon.hero.buff( Hunger.class ) );
		Invulnerability b = Dungeon.hero.buff( Invulnerability.class );
		if (b == null || b.cooldown() < 20) Buff.prolong( Dungeon.hero, Invulnerability.class, 100 );
	}

	private String execute( String[] c ) throws Exception {
		switch (c[0]) {
			case "newgame":
				return newGame( HeroClass.valueOf( c[1].toUpperCase( Locale.ROOT ) ), c.length > 2 ? c[2] : "", c.length > 3 && c[3].equals( "intro" ) );
			case "goto":
				goTo( Integer.parseInt( c[1] ), c.length > 2 ? Integer.parseInt( c[2] ) : 0 );
				return "";
			case "god":
				god = c[1].equals( "on" );
				if (!god && Dungeon.hero != null) Buff.detach( Dungeon.hero, Invulnerability.class );
				return "";
			case "give":
				return give( c[1], c.length > 2 ? Integer.parseInt( c[2] ) : 1 );
			case "reveal":
				reveal( true );
				return "";
			case "map":
				reveal( false );
				return "";
			case "spawn":
				return spawn( c[1], Integer.parseInt( c[2] ) );
			case "kill": {
				int n = 0;
				for (Mob m : Dungeon.level.mobs.toArray( new Mob[0] )) {
					if (m.alignment != Char.Alignment.ENEMY) continue;
					m.die( Dungeon.hero );
					n++;
				}
				return Integer.toString( n );
			}
			case "load":
				Badges.loadGlobal();
				Journal.loadGlobal();
				GamesInProgress.curSlot = Integer.parseInt( c[1] );
				if (GamesInProgress.check( GamesInProgress.curSlot ) == null) throw new IllegalArgumentException( "nothing saved" );
				Dungeon.hero = null;
				Dungeon.daily = Dungeon.dailyReplay = false;
				ActionIndicator.clearAction();
				InterlevelScene.mode = InterlevelScene.Mode.CONTINUE;
				Game.switchScene( InterlevelScene.class );
				return "";
			case "badge":
				//only its picture: nothing is unlocked
				PixelScene.showBadge( Badges.Badge.valueOf( c[1] ) );
				return "";
			case "asktext":
				askText( c.length > 1 && c[1].equals( "multi" ) );
				return "";
			case "scene":
				Game.switchScene( Class.forName( BASE + "scenes." + c[1] ).asSubclass( Scene.class ) );
				return "";
			case "win":
				win();
				return "";
			case "autoplay":
				if (c[1].equals( "on" )) {
					bot = new Bot( inputs, god );
				} else {
					bot = null;
				}
				return "";
			case "dumplevel": {
				Gdx.files.absolute( path( c ) ).writeString( LevelDump.dump( Dungeon.level ), false, "UTF-8" );
				return "";
			}
			case "dumpstate":
				Gdx.files.absolute( path( c ) ).writeString( LevelDump.state( Dungeon.level ), false, "UTF-8" );
				return "";
			case "speed":
				speed = Math.max( 1, Integer.parseInt( c[1] ) );
				return "";
			case "dumpfloors":
				//every floor as it is when the hero comes to it for the first time
				floors = path( c );
				return "";
			case "verifyui":
				surface.verify = c[1].equals( "on" );
				return "";
			case "stats":
				return "frames=" + Gdx.graphics.getFrameId() + " captures=" + surface.captures + " wrong=" + surface.skippedWrongly;
			default:
				throw new IllegalArgumentException( "unknown command" );
		}
	}

	/** a window that asks for text; what it gets comes as another answer */
	private void askText( boolean multi ) {
		((com.shatteredpixel.shatteredpixeldungeon.scenes.PixelScene)Game.scene()).addToFront(
				new com.shatteredpixel.shatteredpixeldungeon.windows.WndTextInput( "Text", "Say something", "abc", 20, multi, "Ok", "No" ) {
			@Override
			public void onSelect( boolean positive, String text ) {
				answer( true, "text " + positive + ": " + text );
			}
		} );
	}

	/** as the button in HeroSelectScene does it */
	private String newGame( HeroClass cls, String seed, boolean intro ) {
		//as the scenes before it do. What a player has read decides which pages lie on the floors
		Badges.loadGlobal();
		Journal.loadGlobal();
		int slot = GamesInProgress.firstEmpty();
		if (slot == -1) throw new IllegalStateException( "no free slot" );
		GamesInProgress.curSlot = slot;
		GamesInProgress.selectedClass = cls;
		SPDSettings.intro( intro );
		SPDSettings.customSeed( seed );
		Runnable start = () -> {
			Dungeon.hero = null;
			Dungeon.daily = Dungeon.dailyReplay = false;
			Dungeon.initSeed();
			ActionIndicator.clearAction();
			InterlevelScene.mode = InterlevelScene.Mode.DESCEND;
		};
		if (Game.scene() instanceof GameScene) {
			//the old game has to be left first, or its scene would miss its hero
			Game.switchScene( InterlevelScene.class, new Game.SceneChangeCallback() {
				@Override public void beforeCreate() { start.run(); }
				@Override public void afterCreate() {}
			} );
		} else {
			start.run();
			Game.switchScene( InterlevelScene.class );
		}
		return "slot " + slot;
	}

	/** generates what is missing on the way first, as levels depend on what was in those before */
	private void goTo( int depth, int branch ) {
		if (depth < 1 || depth > 26) throw new IllegalArgumentException( "no such depth" );
		InterlevelScene.mode = InterlevelScene.Mode.RETURN;
		InterlevelScene.returnDepth = depth;
		InterlevelScene.returnBranch = branch;
		InterlevelScene.returnPos = -1;
		Game.switchScene( InterlevelScene.class, new Game.SceneChangeCallback() {
			@Override
			public void beforeCreate() {
				//the old scene is gone, and its actors with it
				Level level = Dungeon.level;
				int d = Dungeon.depth, b = Dungeon.branch;
				try {
					Dungeon.saveAll();
					for (int i = 1; i < depth + (branch == 0 ? 0 : 1); i++) {
						if (Dungeon.levelHasBeenGenerated( i, 0 )) continue;
						Dungeon.depth = i;
						Dungeon.branch = 0;
						Dungeon.level = Dungeon.newLevel();
						Dungeon.saveLevel( GamesInProgress.curSlot );
					}
				} catch (Exception e) {
					Game.reportException( e );
				}
				Dungeon.depth = d;
				Dungeon.branch = b;
				Dungeon.level = level;
			}

			@Override
			public void afterCreate() {}
		} );
	}

	private String give( String name, int quantity ) throws Exception {
		Item item = (Item)Reflection.newInstanceUnhandled( find( name, ITEMS, Item.class ) );
		if (item.stackable) item.quantity( quantity );
		boolean taken = item.collect();
		if (!taken) Dungeon.level.drop( item, Dungeon.hero.pos ).sprite.drop();
		return item.getClass().getSimpleName() + (taken ? "" : " (dropped)");
	}

	private static <T> Class<? extends T> find( String name, String[] packages, Class<T> kind ) throws ClassNotFoundException {
		for (String p : packages) {
			try {
				return Class.forName( BASE + p + name ).asSubclass( kind );
			} catch (ClassNotFoundException | NoClassDefFoundError e) {
				//another package then; the error is for names that differ by case only
			}
		}
		throw new ClassNotFoundException( name );
	}

	/** without the secrets this is less than a scroll of magic mapping does */
	private static void reveal( boolean secrets ) {
		Level level = Dungeon.level;
		for (int i = 0; i < level.length(); i++) {
			if (!level.discoverable[i]) continue;
			level.mapped[i] = true;
			if (secrets && (Terrain.flags[level.map[i]] & Terrain.SECRET) != 0) level.discover( i );
		}
		GameScene.updateFog();
	}

	private static String spawn( String name, int cell ) throws Exception {
		Level level = Dungeon.level;
		if (cell < 0 || cell >= level.length() || !level.passable[cell] && !level.avoid[cell] || Actor.findChar( cell ) != null) {
			throw new IllegalArgumentException( "the cell is not free" );
		}
		Mob mob = (Mob)Reflection.newInstanceUnhandled( find( name, MOBS, Mob.class ) );
		mob.pos = cell;
		GameScene.add( mob );
		Dungeon.observe();
		return Integer.toString( mob.id() );
	}

	/** what happens when the hero leaves the dungeon with the amulet */
	private static void win() {
		Statistics.amuletObtained = true;
		Statistics.ascended = true;
		if (Dungeon.hero.belongings.getItem( Amulet.class ) == null) new Amulet().collect();
		Game.switchScene( SurfaceScene.class, new Game.SceneChangeCallback() {
			@Override
			public void beforeCreate() {}

			@Override
			public void afterCreate() {
				Badges.validateHappyEnd();
				Dungeon.win( Amulet.class );
				Dungeon.deleteGame( GamesInProgress.curSlot, true );
				Badges.saveGlobal();
			}
		} );
	}
}
