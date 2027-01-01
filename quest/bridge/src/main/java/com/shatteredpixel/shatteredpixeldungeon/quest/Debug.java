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
	private static final String[] MOBS = { "actors.mobs.", "actors.mobs.npcs.", "actors.hero.abilities.huntress.SpiritHawk$",
			"actors.mobs.quest.vault.", "actors.hero.abilities.rogue.SmokeBomb$", "items.wands.WandOfWarding$",
			"items.wands.WandOfRegrowth$", "items.wands.WandOfLivingEarth$", "items.artifacts.DriedRose$",
			"levels.traps.GuardianTrap$", "levels.rooms.special.SentryRoom$" };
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
	private final Stage stage = new Stage();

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
		stage.update();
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
				return give( c[1], c.length > 2 ? Integer.parseInt( c[2] ) : 1, c.length > 3 ? Integer.parseInt( c[3] ) : -1 );
			case "drop":
				return drop( c[1], Integer.parseInt( c[2] ), c.length > 3 ? Integer.parseInt( c[3] ) : 1 );
			case "reveal":
				reveal( true );
				return "";
			case "map":
				reveal( false );
				return "";
			case "terrain":
				//a cell made into something else, by its number in Terrain
				com.shatteredpixel.shatteredpixeldungeon.levels.Level.set( Integer.parseInt( c[2] ), Integer.parseInt( c[1] ) );
				GameScene.updateMap( Integer.parseInt( c[2] ) );
				Dungeon.observe();
				return "";
			case "well": {
				//the well under a broken floor, at a cell
				com.shatteredpixel.shatteredpixeldungeon.tiles.CustomTilemap well = new com.shatteredpixel.shatteredpixeldungeon.levels.rooms.special.WeakFloorRoom.HiddenWell();
				int cell = Integer.parseInt( c[1] );
				well.pos( cell % Dungeon.level.width(), cell / Dungeon.level.width() );
				Dungeon.level.customTiles.add( well );
				GameScene.add( well, false );
				return "";
			}
			case "spawn":
				return spawn( c[1], Integer.parseInt( c[2] ) );
			case "stage":
				return stage.build();
			case "place":
				return stage.place( c );
			case "act":
				return stage.act( c );
			case "chest":
				return stage.chest( c[1], Integer.parseInt( c[2] ) );
			case "slots": {
				//one of each kind in the quickslots: what one wields, an upgraded weapon, dew, known potions, an unknown scroll
				com.shatteredpixel.shatteredpixeldungeon.items.Item[] all = { Dungeon.hero.belongings.weapon(),
						new com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.Longsword().upgrade( 2 ).identify(),
						Dungeon.hero.belongings.getItem( com.shatteredpixel.shatteredpixeldungeon.items.Waterskin.class ),
						new com.shatteredpixel.shatteredpixeldungeon.items.potions.PotionOfHealing().identify().quantity( 3 ),
						new com.shatteredpixel.shatteredpixeldungeon.items.scrolls.ScrollOfRage() };
				((com.shatteredpixel.shatteredpixeldungeon.items.Waterskin)all[2]).collectDew( new com.shatteredpixel.shatteredpixeldungeon.items.Dewdrop() );
				for (int i = 0; i < all.length; i++) {
					if (!Dungeon.hero.belongings.contains( all[i] )) all[i].collect();
					Dungeon.quickslot.setSlot( i, all[i] );
				}
				Item.updateQuickslot();
				return "";
			}
			case "hurt": {
				//all creatures but the hero: so much health is left
				for (Mob m : Dungeon.level.mobs.toArray( new Mob[0] )) m.HP = Math.min( m.HT, Integer.parseInt( c[1] ) );
				return "";
			}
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
			case "endintro":
				//what the original does when the first book is closed
				GameScene.endIntro();
				return "";
			case "settings":
				GameScene.show( new com.shatteredpixel.shatteredpixeldungeon.windows.WndSettings() );
				return "";
			case "asktext":
				askText( c.length > 1 && c[1].equals( "multi" ) );
				return "";
			case "scene":
				Game.switchScene( Class.forName( BASE + "scenes." + c[1] ).asSubclass( Scene.class ) );
				return "";
			case "die": {
				//as a creature of that class does it
				god = false;
				Buff.detach( Dungeon.hero, Invulnerability.class );
				Object killer = Reflection.newInstanceUnhandled( find( c[1], MOBS, Mob.class ) );
				Dungeon.hero.HP = 0;
				Dungeon.hero.die( killer );
				Dungeon.fail( killer );
				return "";
			}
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
			case "mappicture":
				//all of the floor as the original draws it, without the interface
				return surface.worldPicture( (GameScene)Game.scene(), Gdx.files.absolute( path( c ) ) );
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

	private String give( String name, int quantity, int slot ) throws Exception {
		Item item = (Item)Reflection.newInstanceUnhandled( find( name, ITEMS, Item.class ) );
		if (item.stackable) item.quantity( quantity );
		boolean taken = item.collect();
		if (!taken) Dungeon.level.drop( item, Dungeon.hero.pos ).sprite.drop();
		if (taken && slot >= 0) {
			//it may have joined others of its kind, and is nothing by itself then
			Item there = Dungeon.hero.belongings.contains( item ) ? item : Dungeon.hero.belongings.getSimilar( item );
			Dungeon.quickslot.setSlot( slot, there == null ? item : there );
			Item.updateQuickslot();
		}
		return item.getClass().getSimpleName() + (taken ? "" : " (dropped)");
	}

	/** puts a thing on the floor; a key is one for this floor */
	private static String drop( String name, int cell, int quantity ) throws Exception {
		Item item = (Item)Reflection.newInstanceUnhandled( find( name, ITEMS, Item.class ) );
		if (item.stackable) item.quantity( quantity );
		if (item instanceof com.shatteredpixel.shatteredpixeldungeon.items.keys.Key) {
			((com.shatteredpixel.shatteredpixeldungeon.items.keys.Key)item).depth = Dungeon.depth;
		}
		com.shatteredpixel.shatteredpixeldungeon.items.Heap h = Dungeon.level.drop( item, cell );
		if (Dungeon.level.heroFOV[h.pos]) h.seen = true;
		return item.getClass().getSimpleName() + " " + h.pos;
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

	/**
	 * An empty hall for looking at creatures one at a time: "stage" makes it, "place" puts one there in place of the last and
	 * "act" has it do something at once. The hero's turn never ends meanwhile, so nothing else moves. See docs/UNITY_API.md.
	 */
	private static final class Stage {

		//the hall, with its walls; the hero stands at HERO_X, HERO_Y and looks north
		private static final int SIZE = 17, HERO_X = 8, HERO_Y = 11;

		private Mob mob;
		private int running = -1;

		private int home() {
			return HERO_X + HERO_Y * Dungeon.level.width();
		}

		String build() throws Exception {
			Level level = Dungeon.level;
			if (level.width() < SIZE + 1 || level.height() < SIZE + 1) throw new IllegalStateException( "the floor is too small" );
			clear();
			for (int y = 0; y < SIZE; y++) {
				for (int x = 0; x < SIZE; x++) {
					int cell = x + y * level.width();
					boolean wall = x == 0 || y == 0 || x == SIZE - 1 || y == SIZE - 1;
					level.plants.remove( cell );
					Level.set( cell, !wall ? Terrain.EMPTY : (x + y) % 4 == 2 ? Terrain.WALL_DECO : Terrain.WALL );
					level.mapped[cell] = true;
				}
			}
			//what was solid rock could not be seen before
			level.buildFlagMaps();
			level.cleanWalls();
			GameScene.updateMap();
			//what strikes him there must not end the game, nor hide what it looks like behind rays and blood
			Buff.prolong( Dungeon.hero, Invulnerability.class, 1000000 );
			Dungeon.hero.sprite.clearAura();
			Buff.prolong( Dungeon.hero, com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Light.class, 1000000 );
			bringHome();
			return "";
		}

		private void bringHome() {
			if (Dungeon.hero.pos != home()) {
				Dungeon.hero.pos = home();
				Dungeon.hero.sprite.interruptMotion();
				Dungeon.hero.sprite.place( home() );
			}
			Dungeon.observe();
			GameScene.updateFog();
		}

		/** everything that is there, without what its death would set off */
		private void clear() throws Exception {
			Level level = Dungeon.level;
			for (Mob m : level.mobs.toArray( new Mob[0] )) remove( m );
			//marks of where rocks will fall wait for a time that never comes here
			synchronized (com.shatteredpixel.shatteredpixeldungeon.effects.TargetedCell.cells) {
				for (com.shatteredpixel.shatteredpixeldungeon.effects.TargetedCell t : com.shatteredpixel.shatteredpixeldungeon.effects.TargetedCell.cells.valueList()) t.time = -1;
			}
			if (mob != null) remove( mob );
			mob = null;
			running = -1;
			for (com.shatteredpixel.shatteredpixeldungeon.items.Heap h : level.heaps.valueList().toArray( new com.shatteredpixel.shatteredpixeldungeon.items.Heap[0] )) h.destroy();
			for (com.shatteredpixel.shatteredpixeldungeon.actors.blobs.Blob b : level.blobs.values()) b.fullyClear();
			for (Buff b : Dungeon.hero.buffs().toArray( new Buff[0] )) if (b.type == Buff.buffType.NEGATIVE) b.detach();
		}

		private static void remove( Mob m ) throws Exception {
			//such as the falling rocks of DM-300
			for (Buff b : m.buffs().toArray( new Buff[0] )) Actor.remove( b );
			Actor.remove( m );
			Dungeon.level.mobs.remove( m );
			if (m.sprite == null) return;
			//some only stop their clouds when they die, and would leave them to the next
			for (Class<?> k = m.sprite.getClass(); k != null; k = k.getSuperclass()) {
				for (java.lang.reflect.Field f : k.getDeclaredFields()) {
					if (f.getType() != com.watabou.noosa.particles.Emitter.class) continue;
					f.setAccessible( true );
					com.watabou.noosa.particles.Emitter e = (com.watabou.noosa.particles.Emitter)f.get( m.sprite );
					if (e != null) e.on = false;
				}
			}
			m.sprite.killAndErase();
		}

		/**
		 * class, cell, then any of: foe (it takes the hero for an enemy), hidden (a mimic stays a chest), keep (the others stay),
		 * water (it is in water), sprite=Class, field=value (of the creature, before it has a sprite)
		 */
		String place( String[] c ) throws Exception {
			java.util.List<String> how = java.util.Arrays.asList( c ).subList( 3, c.length );
			int cell = Integer.parseInt( c[2] );
			if (!how.contains( "keep" )) {
				clear();
				bringHome();
			}
			if (Actor.findChar( cell ) != null) throw new IllegalArgumentException( "the cell is not free" );
			ground( how.contains( "water" ) ? Terrain.WATER : Terrain.EMPTY );

			java.lang.reflect.Constructor<? extends Mob> made = find( c[1], MOBS, Mob.class ).getDeclaredConstructor();
			made.setAccessible( true );
			Mob m = made.newInstance();
			if (m instanceof com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Statue) {
				((com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Statue)m).createWeapon( false );
			}
			if (m instanceof com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic) {
				((com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic)m).items = new java.util.ArrayList<>();
				if (!how.contains( "hidden" )) m.alignment = Char.Alignment.ENEMY;
			}
			if (how.contains( "foe" )) m.alignment = Char.Alignment.ENEMY;
			for (String h : how) {
				int is = h.indexOf( '=' );
				if (is < 0) continue;
				String name = h.substring( 0, is ), value = h.substring( is + 1 );
				if (name.equals( "sprite" )) {
					m.spriteClass = Class.forName( BASE + "sprites." + value ).asSubclass( com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite.class );
				} else {
					set( m, name, value );
				}
			}
			//some get their health only from what made them
			if (m.HP <= 0) m.HP = m.HT = Math.max( 20, m.HT );
			if (m.alignment == Char.Alignment.ENEMY) m.state = m.HUNTING;
			else if (m.state == m.SLEEPING) m.state = m.PASSIVE;
			m.pos = cell;
			GameScene.add( m );
			Dungeon.observe();
			//what its first turn would do, and some of its blows count on
			m.fieldOfView = new boolean[Dungeon.level.length()];
			Dungeon.level.updateFieldOfView( m, m.fieldOfView );
			m.sprite.visible = true;
			m.sprite.flipHorizontal = false;
			m.sprite.turnTo( cell, home() );
			mob = m;
			return m.id() + " " + m.sprite.getClass().getSimpleName();
		}

		/** water for a fish from where it starts to just before the hero, and bare dry floor again for the next */
		private void ground( int terrain ) {
			Level level = Dungeon.level;
			boolean changed = false;
			for (int y = 1; y <= 15; y++) {
				for (int x = 1; x <= 15; x++) {
					int at = x + y * level.width();
					int to = y >= 3 && y <= 10 && x >= 5 && x <= 11 ? terrain : Terrain.EMPTY;
					if (level.map[at] == to || level.solid[at]) continue;
					Level.set( at, to );
					changed = true;
				}
			}
			if (changed) GameScene.updateMap();
		}

		/**
		 * attack | zap | operate | idle | die | run cell | leap cell | play animation | set field value | call method [arguments] (of the sprite, else of
		 * the creature; "hero" stands for his cell). With "hero" in front it is the hero who does it, towards the creature or north.
		 */
		String act( String[] c ) throws Exception {
			boolean hero = c[1].equals( "hero" );
			if (hero) c = java.util.Arrays.copyOfRange( c, 1, c.length );
			if (!hero && mob == null) throw new IllegalStateException( "nobody was placed" );
			final Char who = hero ? Dungeon.hero : mob;
			final com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite s = who.sprite;
			if (s == null) throw new IllegalStateException( "it is gone" );
			//a blow at nobody: the same movement, without the word "invulnerable" across the face of who strikes
			if (!hero) field( mob.getClass(), "enemy" ).set( mob, c[1].equals( "attack" ) ? null : Dungeon.hero );
			int to = !hero ? Dungeon.hero.pos : mob != null ? mob.pos : Dungeon.hero.pos - Dungeon.level.width();
			switch (c[1]) {
				case "attack":
					if (hero) s.attack( to, s::idle ); else s.attack( to );
					return "";
				case "zap":
					if (hero) s.zap( to, s::idle ); else s.zap( to );
					return "";
				case "operate":
					if (hero) s.operate( to, s::idle ); else s.operate( to );
					return "";
				case "idle":
					s.idle();
					return "";
				case "die":
					if (!hero) {
						mob.HP = 0;
						Actor.remove( mob );
						Dungeon.level.mobs.remove( mob );
					}
					s.die();
					return "";
				case "run": {
					int cell = Integer.parseInt( c[2] ), from = who.pos;
					if (hero || Actor.findChar( cell ) != null) throw new IllegalArgumentException( "it cannot go there" );
					//as fast as in the game, only further than one step, so that there is something to see
					com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite.setMoveInterval( 0.1f * Math.max( 1, Dungeon.level.distance( from, cell ) ) );
					s.move( from, cell );
					com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite.setMoveInterval( 0.1f );
					mob.move( cell, false );
					running = cell;
					return "";
				}
				case "leap": {
					int cell = Integer.parseInt( c[2] );
					s.jump( who.pos, cell, () -> {
						who.move( cell, false );
						s.idle();
					} );
					return "";
				}
				case "set":
					set( who, c[2], c[3] );
					return "";
				case "play":
					s.play( (com.watabou.noosa.MovieClip.Animation)field( s.getClass(), c[2] ).get( s ) );
					return "";
				case "call":
					String result = call( s, who, c );
					if (result.equals( "false" )) throw new IllegalStateException( "it did not do it" );
					return result;
				default:
					throw new IllegalArgumentException( "it cannot " + c[1] );
			}
		}

		/** at the end of a run the game's next action would show another picture */
		void update() {
			if (running < 0 || mob == null || mob.sprite == null || mob.sprite.isMoving) return;
			running = -1;
			mob.sprite.idle();
		}

		String chest( String type, int cell ) {
			com.shatteredpixel.shatteredpixeldungeon.items.Heap h = Dungeon.level.drop( new com.shatteredpixel.shatteredpixeldungeon.items.Gold( 1 ), cell );
			h.type = com.shatteredpixel.shatteredpixeldungeon.items.Heap.Type.valueOf( type );
			h.seen = true;
			h.sprite.view( h );
			return "";
		}

		private static String call( Object sprite, Object who, String[] c ) throws Exception {
			for (Object o : new Object[]{ sprite, who }) {
				for (Class<?> k = o.getClass(); k != null; k = k.getSuperclass()) {
					for (java.lang.reflect.Method m : k.getDeclaredMethods()) {
						Class<?>[] want = m.getParameterTypes();
						if (!m.getName().equals( c[2] ) || m.isBridge() || want.length != c.length - 3) continue;
						Object[] with = new Object[want.length];
						boolean fits = true;
						for (int i = 0; i < want.length && fits; i++) {
							if (want[i] == int.class) with[i] = c[i + 3].equals( "hero" ) ? Dungeon.hero.pos : Integer.parseInt( c[i + 3] );
							else if (want[i] == boolean.class) with[i] = Boolean.parseBoolean( c[i + 3] );
							else fits = false;
						}
						if (!fits) continue;
						m.setAccessible( true );
						Object result = m.invoke( o, with );
						return result == null ? "" : result.toString();
					}
				}
			}
			throw new NoSuchMethodException( c[2] );
		}

		private static java.lang.reflect.Field field( Class<?> c, String name ) throws NoSuchFieldException {
			for (Class<?> k = c; k != null; k = k.getSuperclass()) {
				try {
					java.lang.reflect.Field f = k.getDeclaredField( name );
					f.setAccessible( true );
					return f;
				} catch (NoSuchFieldException e) {
					//a superclass may have it
				}
			}
			throw new NoSuchFieldException( name );
		}

		@SuppressWarnings({ "unchecked", "rawtypes" })
		private static void set( Object o, String name, String value ) throws Exception {
			java.lang.reflect.Field f = field( o.getClass(), name );
			Class<?> t = f.getType();
			if (value == null) f.set( o, null );
			else if (t == int.class) f.setInt( o, Integer.parseInt( value ) );
			else if (t == float.class) f.setFloat( o, Float.parseFloat( value ) );
			else if (t == boolean.class) f.setBoolean( o, Boolean.parseBoolean( value ) );
			else if (t.isEnum()) f.set( o, Enum.valueOf( (Class)t, value ) );
			else throw new IllegalArgumentException( name + " is a " + t.getSimpleName() );
		}
	}
}
