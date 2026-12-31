/*
 * VR Pixel Dungeon. Copyright (C) 2026 the VR contributors.
 * Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
 */

import com.badlogic.gdx.Gdx;
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.GamesInProgress;
import com.shatteredpixel.shatteredpixeldungeon.Statistics;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.quest.desktop.QuestDesktopHost;
import com.shatteredpixel.shatteredpixeldungeon.ui.Button;
import com.shatteredpixel.shatteredpixeldungeon.ui.OptionSlider;
import com.shatteredpixel.shatteredpixeldungeon.ui.RenderedTextBlock;
import com.shatteredpixel.shatteredpixeldungeon.ui.ScrollPane;
import com.shatteredpixel.shatteredpixeldungeon.ui.StyledButton;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.shatteredpixel.shatteredpixeldungeon.windows.WndResurrect;
import com.watabou.input.PointerEvent;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.PointerArea;
import com.watabou.noosa.Visual;
import com.watabou.utils.Signal;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.lang.reflect.Field;
import java.net.InetAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.LinkedList;
import java.util.List;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;

/**
 * Starts the unchanged host and answers questions about what the game itself thinks is on its screen, so that a test
 * can compare that with what the client is told. It only reads. The one thing it changes is the clipboard, which is
 * replaced by one in memory, as tests must not touch that of the user.
 */
public class Probe {

	public static void main( String[] args ) throws Exception {
		ServerSocket server = new ServerSocket( Integer.getInteger( "probe.port", 0 ), 4, InetAddress.getByAddress( new byte[]{ 127, 0, 0, 1 } ) );
		System.out.println( "PROBE on port " + server.getLocalPort() );
		Thread t = new Thread( () -> {
			while (true) try (Socket s = server.accept()) { serve( s ); } catch (Exception e) { /* the next one */ }
		}, "probe" );
		t.setDaemon( true );
		t.start();
		QuestDesktopHost.main( args );
	}

	private static void serve( Socket s ) throws Exception {
		BufferedReader in = new BufferedReader( new InputStreamReader( s.getInputStream(), StandardCharsets.UTF_8 ) );
		OutputStream out = s.getOutputStream();
		for (String line; (line = in.readLine()) != null; ) {
			String q = line.trim(), a;
			if (q.equals( "threads" )) {
				StringBuilder b = new StringBuilder();
				Thread.getAllStackTraces().forEach( ( th, st ) -> {
					if (th.isDaemon() && !th.getName().startsWith( "Thread" )) return;
					b.append( th.getName() ).append( ' ' ).append( th.getState() ).append( '\n' );
					for (StackTraceElement e : st) b.append( "   " ).append( e ).append( '\n' );
				} );
				a = "{\"threads\":" + str( b.toString() ) + "}";
			} else {
				CompletableFuture<String> f = new CompletableFuture<>();
				while (Gdx.app == null) Thread.sleep( 20 );
				Gdx.app.postRunnable( () -> {
					try {
						f.complete( answer( q ) );
					} catch (Throwable e) {
						f.complete( "{\"error\":" + str( e + " " + (e.getStackTrace().length > 0 ? e.getStackTrace()[0] : "") ) + "}" );
					}
				} );
				try {
					a = f.get( Integer.getInteger( "probe.wait", 8 ), TimeUnit.SECONDS );
				} catch (java.util.concurrent.TimeoutException e) {
					a = "{\"error\":\"no answer from the game thread\"}";
				}
			}
			out.write( (a + "\n").getBytes( StandardCharsets.UTF_8 ) );
			out.flush();
		}
	}

	private static boolean clipped;

	private static void clipboard() throws Exception {
		if (clipped) return;
		clipped = true;
		Field f = Class.forName( "com.badlogic.gdx.backends.lwjgl3.Lwjgl3Application" ).getDeclaredField( "clipboard" );
		f.setAccessible( true );
		f.set( Gdx.app, new com.badlogic.gdx.backends.lwjgl3.Lwjgl3Clipboard() {
			private String s;
			@Override public boolean hasContents() { return s != null && !s.isEmpty(); }
			@Override public String getContents() { return s; }
			@Override public void setContents( String c ) { s = c; }
		} );
	}

	private static String answer( String q ) throws Exception {
		clipboard();
		switch (q) {
			case "ui": return ui();
			case "game": return game();
			case "victory": //what taking the Amulet does, see Amulet.showAmuletScene
				com.shatteredpixel.shatteredpixeldungeon.Badges.validateVictory();
				com.shatteredpixel.shatteredpixeldungeon.Badges.saveGlobal();
				return "{\"done\":true}";
			case "read": //a player who has read all. The guidebook of a new one is placed without the seed, see EntranceRoom
				for (com.shatteredpixel.shatteredpixeldungeon.journal.Document d : com.shatteredpixel.shatteredpixeldungeon.journal.Document.values()) for (String p : d.pageNames()) d.readPage( p );
				com.shatteredpixel.shatteredpixeldungeon.journal.Journal.saveGlobal( true );
				return "{\"done\":true}";
			case "bless": //what dropping a full waterskin on it does, without looking for twenty dewdrops
				Dungeon.hero.belongings.getItem( com.shatteredpixel.shatteredpixeldungeon.items.Ankh.class ).bless();
				return "{\"done\":true}";
			default: return "{\"error\":\"unknown\"}";
		}
	}

	static String str( String s ) {
		if (s == null) return "null";
		StringBuilder b = new StringBuilder( "\"" );
		for (char c : s.toCharArray()) {
			if (c == '"' || c == '\\') b.append( '\\' ).append( c );
			else if (c == '\n') b.append( "\\n" );
			else if (c < 32) b.append( ' ' );
			else b.append( c );
		}
		return b.append( '"' ).toString();
	}

	private static String game() {
		StringBuilder b = new StringBuilder( "{" );
		b.append( "\"scene\":" ).append( str( Game.scene() == null ? "" : Game.scene().getClass().getSimpleName() ) );
		b.append( ",\"switching\":" ).append( Game.switchingScene() );
		b.append( ",\"slot\":" ).append( GamesInProgress.curSlot );
		b.append( ",\"depth\":" ).append( Dungeon.depth ).append( ",\"branch\":" ).append( Dungeon.branch );
		b.append( ",\"seed\":" ).append( Dungeon.seed ).append( ",\"customSeed\":" ).append( str( Dungeon.customSeedText ) );
		b.append( ",\"daily\":" ).append( Dungeon.daily ).append( ",\"dailyReplay\":" ).append( Dungeon.dailyReplay );
		b.append( ",\"challenges\":" ).append( Dungeon.challenges );
		b.append( ",\"resurrect\":" ).append( WndResurrect.instance != null );
		b.append( ",\"now\":" ).append( Actor.now() );
		b.append( ",\"turns\":" ).append( Statistics.duration );
		if (Dungeon.hero != null) {
			b.append( ",\"hero\":{\"cls\":" ).append( str( Dungeon.hero.heroClass.name() ) );
			b.append( ",\"hp\":" ).append( Dungeon.hero.HP ).append( ",\"ht\":" ).append( Dungeon.hero.HT );
			b.append( ",\"pos\":" ).append( Dungeon.hero.pos ).append( ",\"lvl\":" ).append( Dungeon.hero.lvl );
			b.append( ",\"exp\":" ).append( Dungeon.hero.exp ).append( ",\"alive\":" ).append( Dungeon.hero.isAlive() );
			b.append( ",\"ready\":" ).append( Dungeon.hero.ready ).append( ",\"gold\":" ).append( Dungeon.gold );
			List<String> items = new ArrayList<>();
			for (Object i : Dungeon.hero.belongings) items.add( str( i.getClass().getSimpleName() + "x" + ((com.shatteredpixel.shatteredpixeldungeon.items.Item)i).quantity() ) );
			b.append( ",\"items\":[" ).append( String.join( ",", items ) ).append( "]" );
			items.clear();
			for (Object i : Dungeon.hero.belongings) if (((com.shatteredpixel.shatteredpixeldungeon.items.Item)i).keptThoughLostInvent) items.add( str( i.getClass().getSimpleName() ) );
			b.append( ",\"kept\":[" ).append( String.join( ",", items ) ).append( "]}" );
		}
		return b.append( "}" ).toString();
	}

	private static final class Found {
		String kind, cls, text;
		Gizmo owner;
		PointerArea area;
		int window;
		boolean active, visible;
		float drawnAlpha;
	}

	private static Object field( Class<?> c, String name, Object o ) {
		try {
			Field f = c.getDeclaredField( name );
			f.setAccessible( true );
			return f.get( o );
		} catch (ReflectiveOperationException e) {
			throw new IllegalStateException( e );
		}
	}

	@SuppressWarnings("unchecked")
	private static List<Gizmo> members( Group g ) {
		synchronized (g) {
			return new ArrayList<>( (ArrayList<Gizmo>)field( Group.class, "members", g ) );
		}
	}

	private static void texts( Group g, List<String> out ) {
		for (Gizmo m : members( g )) {
			if (m == null || !m.exists || !m.visible) continue;
			if (m instanceof RenderedTextBlock) out.add( ((RenderedTextBlock)m).text() );
			else if (m instanceof Group) texts( (Group)m, out );
		}
	}

	private static float alpha( Gizmo g ) {
		if (g instanceof Visual) return ((Visual)g).am + ((Visual)g).aa;
		float best = 0;
		if (g instanceof Group) for (Gizmo m : members( (Group)g )) {
			if (m == null || !m.exists || !m.visible || m instanceof PointerArea) continue;
			best = Math.max( best, alpha( m ) );
		}
		return best;
	}

	private static void find( Group g, int window, List<Window> windows, List<Found> out, List<String> texts ) {
		for (Gizmo m : members( g )) {
			if (m == null || !m.exists) continue;
			if (m instanceof Window && g == Game.scene()) {
				windows.add( (Window)m );
				find( (Group)m, windows.size() - 1, windows, out, texts );
				continue;
			}
			if (m instanceof RenderedTextBlock && m.isVisible()) texts.add( ((RenderedTextBlock)m).text() );
			Found f = new Found();
			if (m instanceof Button) {
				f.kind = "button";
				f.area = (PointerArea)field( Button.class, "hotArea", m );
				List<String> t = new ArrayList<>();
				if (m instanceof StyledButton) t.add( ((StyledButton)m).text() );
				else texts( (Group)m, t );
				f.text = String.join( "|", t );
			} else if (m instanceof OptionSlider) {
				f.kind = "slider";
				f.area = (PointerArea)field( OptionSlider.class, "pointerArea", m );
				f.text = ((RenderedTextBlock)field( OptionSlider.class, "title", m )).text() + "=" + ((OptionSlider)m).getSelectedValue();
			} else if (m instanceof ScrollPane) {
				f.kind = "scroll";
				f.area = (PointerArea)field( ScrollPane.class, "controller", m );
				f.text = "" + ((ScrollPane)m).content().height();
			}
			if (f.kind != null) {
				f.cls = m.getClass().getName().replace( "com.shatteredpixel.shatteredpixeldungeon.", "" );
				f.owner = m;
				f.window = window;
				f.active = f.area.isActive();
				f.visible = m.isVisible();
				f.drawnAlpha = alpha( m );
				out.add( f );
			}
			if (m instanceof Group) find( (Group)m, window, windows, out, texts );
		}
	}

	private static int[] rect( PointerArea a ) {
		Camera c = a.camera();
		if (c == null) return new int[]{ 0, 0, 0, 0 };
		float x0 = (a.x - c.scroll.x) * c.zoom + c.x, y0 = (a.y - c.scroll.y) * c.zoom + c.y;
		float x1 = x0 + a.width * c.zoom, y1 = y0 + a.height * c.zoom;
		if (!c.fullScreen) {
			x0 = Math.max( x0, c.x ); y0 = Math.max( y0, c.y );
			x1 = Math.min( x1, c.x + c.width * c.zoom ); y1 = Math.min( y1, c.y + c.height * c.zoom );
		}
		x0 = Math.max( 0, x0 ); y0 = Math.max( 0, y0 );
		x1 = Math.min( Game.width, x1 ); y1 = Math.min( Game.height, y1 );
		return new int[]{ Math.round( x0 ), Math.round( y0 ), Math.round( x1 - x0 ), Math.round( y1 - y0 ) };
	}

	/** who would take a press at that point; nothing is pressed */
	@SuppressWarnings("unchecked")
	private static PointerArea hit( int x, int y ) {
		Signal<PointerEvent> signal = (Signal<PointerEvent>)field( PointerEvent.class, "pointerSignal", null );
		for (Object l : new ArrayList<>( (LinkedList<Object>)field( Signal.class, "listeners", signal ) )) {
			if (!(l instanceof PointerArea)) continue;
			PointerArea a = (PointerArea)l;
			if (a.target == null || !a.target.overlapsScreenPoint( x, y )) continue;
			if (!a.isActive()) {
				if (a.blockLevel == PointerArea.ALWAYS_BLOCK) return a;
				continue;
			}
			if (l.getClass().getName().contains( "TitleScene$" ) || l.getClass().getName().contains( "HeroSelectScene$" )) {
				//those that watch for any press and never keep one
				if (a.width >= Camera.main.width && a.height >= Camera.main.height) continue;
			}
			if (a.blockLevel != PointerArea.NEVER_BLOCK) return a;
			return a;
		}
		return null;
	}

	private static String ui() {
		List<Window> windows = new ArrayList<>();
		List<Found> found = new ArrayList<>();
		List<String> texts = new ArrayList<>();
		if (Game.scene() != null) find( Game.scene(), -1, windows, found, texts );
		StringBuilder b = new StringBuilder( "{\"scene\":" );
		b.append( str( Game.scene() == null ? "" : Game.scene().getClass().getSimpleName() ) );
		b.append( ",\"switching\":" ).append( Game.switchingScene() ).append( ",\"windows\":[" );
		for (int i = 0; i < windows.size(); i++) {
			Camera c = windows.get( i ).camera;
			b.append( i > 0 ? "," : "" ).append( "{\"cls\":" ).append( str( windows.get( i ).getClass().getName().replace( "com.shatteredpixel.shatteredpixeldungeon.", "" ) ) );
			b.append( ",\"r\":[" ).append( c.x ).append( ',' ).append( c.y ).append( ',' ).append( Math.round( c.width * c.zoom ) ).append( ',' ).append( Math.round( c.height * c.zoom ) ).append( "]}" );
		}
		b.append( "],\"items\":[" );
		boolean first = true;
		for (Found f : found) {
			int[] r = rect( f.area );
			PointerArea h = hit( r[0] + r[2] / 2, r[1] + r[3] / 2 );
			String by = h == f.area ? "" : h == null ? "nothing" : h.getClass().getName().replace( "com.shatteredpixel.shatteredpixeldungeon.", "" );
			b.append( first ? "" : "," );
			first = false;
			b.append( "{\"id\":" ).append( System.identityHashCode( f.owner ) ).append( ",\"kind\":" ).append( str( f.kind ) );
			b.append( ",\"cls\":" ).append( str( f.cls ) ).append( ",\"text\":" ).append( str( f.text ) );
			b.append( ",\"w\":" ).append( f.window ).append( ",\"active\":" ).append( f.active ).append( ",\"visible\":" ).append( f.visible );
			b.append( ",\"alpha\":" ).append( Float.isFinite( f.drawnAlpha ) ? f.drawnAlpha : 0 );
			b.append( ",\"r\":[" ).append( r[0] ).append( ',' ).append( r[1] ).append( ',' ).append( r[2] ).append( ',' ).append( r[3] ).append( "]" );
			b.append( ",\"by\":" ).append( str( by ) ).append( "}" );
		}
		b.append( "],\"texts\":[" );
		for (int i = 0; i < texts.size(); i++) b.append( i > 0 ? "," : "" ).append( str( texts.get( i ) ) );
		return b.append( "]}" ).toString();
	}
}
