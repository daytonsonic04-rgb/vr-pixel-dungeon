/*
 * VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
 * Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
 */
package com.shatteredpixel.shatteredpixeldungeon.quest;

import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.Statistics;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroAction;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.watabou.noosa.Game;
import com.watabou.utils.Bundle;
import com.watabou.utils.FileUtils;

import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.util.ArrayList;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Saves after every turn. The original saves between floors and when the app goes to the background; what was played since is
 * lost if the process is ended without a word, as by an empty battery.
 *
 * What is to be saved is gathered between two steps of the game, while the thread of the actors waits. Turning that into
 * text, packing and writing it takes longer, so another thread does it, beside the saved game. Only when all of it is on the
 * disk it takes its place, again between two steps: nothing can have died or been deleted meanwhile without being noticed.
 */
class TurnSaves implements FileUtils.BundleWriter {

	private static final java.lang.reflect.Field ACTORS = Fields.of( GameScene.class, "actorThread" );
	private static final String NEW = ".turn";

	private final ExecutorService disk = Executors.newSingleThreadExecutor( r -> {
		Thread t = new Thread( r, "turn saves" );
		t.setDaemon( true );
		t.setPriority( Thread.NORM_PRIORITY - 2 );
		return t;
	} );

	private static class Save {
		final Hero hero = Dungeon.hero;
		final ArrayList<File> files = new ArrayList<>();
		final ArrayList<Bundle> bundles = new ArrayList<>();
		volatile boolean done, failed;
	}

	private Thread game;
	private Save gathering, writing;
	/** the original has saved or deleted something itself since, and that is newer */
	private volatile boolean outdated;
	private float savedAt = -1;
	private Hero savedOf;

	TurnSaves() { FileUtils.bundleWriter = this; }

	/** between two steps, on the thread of the game */
	void step( Object scene ) {
		game = Thread.currentThread();
		Hero hero = Dungeon.hero;
		boolean playing = scene instanceof GameScene && !Game.switchingScene() && hero != null && hero.isAlive() && Dungeon.level != null;
		if (writing != null && writing.done) {
			if (!playing || outdated || writing.failed || writing.hero != hero) drop();
			else if (actorsWait()) place();
		}
		if (!playing || writing != null) return;
		float now = Statistics.duration + Actor.now();
		if (hero == savedOf && now == savedAt || !actorsWait() || !whole( hero )) return;

		gathering = new Save();
		outdated = false;
		try {
			Dungeon.saveAll();
		} catch (IOException e) {
			gathering.failed = true;
		}
		Save s = gathering;
		gathering = null;
		//saving changes what the time is counted from, not the sum
		savedAt = Statistics.duration + Actor.now();
		savedOf = hero;
		if (s.failed || s.files.isEmpty()) return;
		writing = s;
		disk.execute( () -> write( s ) );
	}

	/** nothing is under way that would be lost, such as an item in the air: he waits for an order, or only walks or rests */
	private static boolean whole( Hero hero ) {
		return hero.ready || hero.resting || hero.curAction instanceof HeroAction.Move;
	}

	/** only the game's own steps wake it */
	private static boolean actorsWait() {
		Thread t = Fields.get( ACTORS, null );
		return t != null && t.getState() == Thread.State.WAITING;
	}

	@Override
	public boolean take( String file, Bundle bundle ) {
		if (gathering == null || Thread.currentThread() != game) {
			outdated = true;
			return false;
		}
		gathering.files.add( FileUtils.getFileHandle( file ).file() );
		gathering.bundles.add( bundle );
		return true;
	}

	private static void write( Save s ) {
		try {
			for (int i = 0; i < s.files.size(); i++) {
				File f = new File( s.files.get( i ).getPath() + NEW );
				if (f.getParentFile() != null) f.getParentFile().mkdirs();
				try (FileOutputStream out = new FileOutputStream( f )) {
					java.io.ByteArrayOutputStream packed = new java.io.ByteArrayOutputStream( 1 << 16 );
					if (!Bundle.write( s.bundles.get( i ), packed )) throw new IOException( "not written" );
					packed.writeTo( out );
					out.getFD().sync();
				}
			}
		} catch (Exception e) {
			s.failed = true;
			Game.reportException( e );
		}
		s.done = true;
	}

	private void place() {
		for (File f : writing.files)
			if (!new File( f.getPath() + NEW ).renameTo( f )) Game.reportException( new IOException( "could not replace " + f.getName() ) );
		writing = null;
	}

	private void drop() {
		for (File f : writing.files) new File( f.getPath() + NEW ).delete();
		writing = null;
		savedOf = null;
	}
}
