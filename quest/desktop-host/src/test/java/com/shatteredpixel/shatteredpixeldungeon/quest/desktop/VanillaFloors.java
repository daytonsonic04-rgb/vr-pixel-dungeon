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

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.backends.lwjgl3.Lwjgl3Application;
import com.shatteredpixel.shatteredpixeldungeon.Badges;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.ShatteredPixelDungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.journal.Document;
import com.shatteredpixel.shatteredpixeldungeon.journal.Journal;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.quest.LevelDump;

import com.watabou.utils.FileUtils;

import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.StandardCopyOption;

/**
 * Writes all floors of some games as the original makes them: this runs the original game class, and none of the
 * bridge's. Arguments: DATA_FOLDER OUT_FOLDER CLASS:SEED... Instead of a game, @FOLDER makes each floor N for which there
 * is a file N-0.dat, the game as it was saved when the hero left the floor before.
 */
public class VanillaFloors {

	public static void main( String[] args ) throws Exception {
		ShatteredPixelDungeon game = new ShatteredPixelDungeon( new HostSetup.Platform() ) {
			private int frames;

			@Override
			public void render() {
				super.render();
				if (++frames == 5) {
					try {
						readAll();
						for (int i = 2; i < args.length; i++) {
							if (args[i].startsWith( "@" )) follow( new File( args[1] ), new File( args[i].substring( 1 ) ) );
							else write( new File( args[1] ), args[i] );
						}
					} catch (Throwable e) {
						e.printStackTrace();
						Runtime.getRuntime().halt( 1 );
					}
					Gdx.app.exit();
				}
			}
		};
		new Lwjgl3Application( game, HostSetup.prepare( new File( args[0] ) ) );
		System.exit( 0 );
	}

	/**
	 * The game places the guidebook for new players by a random number that does not come from the seed, see EntranceRoom,
	 * which changes the heights of grass with it. That is so in the original as well, where two runs with the same seed
	 * differ. So these are players who have read all, and the bridge's gets the same journal.
	 */
	private static void readAll() {
		Badges.loadGlobal();
		Journal.loadGlobal();
		for (Document d : Document.values()) for (String page : d.pageNames()) d.readPage( page );
		Journal.saveGlobal( true );
	}

	private static void follow( File out, File saved ) throws Exception {
		out.mkdirs();
		GamesInProgress.curSlot = 1;
		for (int depth = 1; depth <= 26; depth++) {
			File from = new File( saved, depth + "-0.dat" );
			if (!from.exists()) continue;
			File to = FileUtils.getFileHandle( GamesInProgress.gameFile( 1 ) ).file();
			to.getParentFile().mkdirs();
			Files.copy( from.toPath(), to.toPath(), StandardCopyOption.REPLACE_EXISTING );
			Mob.clearHeldAllies();
			Dungeon.loadGame( 1 );
			Dungeon.depth = depth;
			Dungeon.branch = 0;
			Files.write( new File( out, depth + "-0.txt" ).toPath(), LevelDump.dump( Dungeon.newLevel() ).getBytes( StandardCharsets.UTF_8 ) );
		}
	}

	private static void write( File out, String run ) throws Exception {
		String[] parts = run.split( ":" );
		//what a new game does, see HeroSelectScene and InterlevelScene
		GamesInProgress.selectedClass = HeroClass.valueOf( parts[0] );
		GamesInProgress.curSlot = GamesInProgress.firstEmpty();
		SPDSettings.intro( false );
		SPDSettings.customSeed( parts[1] );
		Dungeon.hero = null;
		Dungeon.daily = Dungeon.dailyReplay = false;
		Dungeon.initSeed();
		Mob.clearHeldAllies();
		Dungeon.init();

		File folder = new File( out, parts[0] + "-" + parts[1] );
		folder.mkdirs();
		for (int depth = 1; depth <= 26; depth++) {
			if (depth > 1) {
				Mob.holdAllies( Dungeon.level );
				Dungeon.saveAll();
				Dungeon.depth = depth;
			}
			Level level = Dungeon.newLevel();
			Dungeon.switchLevel( level, -1 );
			Files.write( new File( folder, depth + "-0.txt" ).toPath(), LevelDump.dump( level ).getBytes( StandardCharsets.UTF_8 ) );
		}
	}
}
