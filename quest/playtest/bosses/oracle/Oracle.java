/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 * GNU General Public License, version 3 or (at your option) any later version, WITHOUT ANY WARRANTY;
 * see <https://www.gnu.org/licenses/>.
 */

import com.badlogic.gdx.Gdx;
import com.shatteredpixel.shatteredpixeldungeon.*;
import com.shatteredpixel.shatteredpixeldungeon.actors.*;
import com.shatteredpixel.shatteredpixeldungeon.actors.blobs.Blob;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.effects.TargetedCell;
import com.shatteredpixel.shatteredpixeldungeon.items.*;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.features.LevelTransition;
import com.shatteredpixel.shatteredpixeldungeon.levels.traps.Trap;
import com.shatteredpixel.shatteredpixeldungeon.plants.Plant;
import com.shatteredpixel.shatteredpixeldungeon.quest.desktop.QuestDesktopHost;
import com.shatteredpixel.shatteredpixeldungeon.scenes.*;
import com.shatteredpixel.shatteredpixeldungeon.tiles.*;
import com.shatteredpixel.shatteredpixeldungeon.ui.*;
import com.watabou.noosa.*;

import java.io.*;
import java.lang.reflect.Field;
import java.net.*;
import java.nio.charset.StandardCharsets;
import java.util.*;
import java.util.concurrent.*;

/**
 * Starts the ordinary host and answers, on a port of its own, what the GAME thinks: a second opinion that does not go
 * through the bridge. A few commands set a test up (tp, wep, hp, lvl). Play itself uses the protocol only.
 */
public class Oracle {

	public static void main( String[] args ) throws Exception {
		ServerSocket s = new ServerSocket( Integer.getInteger( "oracle.port" ), 4, InetAddress.getByName( "127.0.0.1" ) );
		Thread t = new Thread( () -> serve( s ), "oracle" );
		t.setDaemon( true );
		t.start();
		QuestDesktopHost.main( args );
	}

	private static void serve( ServerSocket s ) {
		while (true) {
			try (Socket c = s.accept()) {
				BufferedReader in = new BufferedReader( new InputStreamReader( c.getInputStream(), StandardCharsets.UTF_8 ) );
				OutputStream out = c.getOutputStream();
				for (String line; (line = in.readLine()) != null; ) {
					CompletableFuture<String> f = new CompletableFuture<>();
					String l = line;
					Gdx.app.postRunnable( () -> {
						try {
							f.complete( answer( l.trim().split( " " ) ) );
						} catch (Throwable e) {
							StringWriter w = new StringWriter();
							e.printStackTrace( new PrintWriter( w ) );
							f.complete( "{\"error\":" + q( w.toString() ) + "}" );
						}
					} );
					String a;
					try {
						a = f.get( 60, TimeUnit.SECONDS );
					} catch (Exception e) {
						a = "{\"error\":\"the game thread did not answer\"}";
					}
					out.write( (a + "\n").getBytes( StandardCharsets.UTF_8 ) );
					out.flush();
				}
			} catch (IOException e) {
				//the next one then
			}
		}
	}

	private static String answer( String[] c ) throws Exception {
		Hero h = Dungeon.hero;
		switch (c[0]) {
			case "state": return state();
			case "ui": return ui();
			case "targets": {
				List<String> t = new ArrayList<>();
				if (!(Game.scene() instanceof GameScene) || h == null) return "{\"t\":[],\"ready\":false}";
				synchronized (TargetedCell.cells) {
					for (TargetedCell x : TargetedCell.cells.valueList()) if (x.exists && x.visible && x.am > 0) t.add( "" + x.pos );
				}
				return "{\"t\":" + join( t ) + ",\"ready\":" + h.ready + "}";
			}
			case "tp":
				h.pos = Integer.parseInt( c[1] );
				h.sprite.interruptMotion();
				h.sprite.place( h.pos );
				Dungeon.level.occupyCell( h );
				Dungeon.observe();
				return "{}";
			case "wep": {
				KindOfWeapon w = h.belongings.weapon();
				w.level( Integer.parseInt( c[1] ) );
				h.STR = 30;
				return "{}";
			}
			case "hp":
				h.HT = h.HP = Integer.parseInt( c[1] );
				return "{}";
			case "heal":
				h.HP = h.HT;
				return "{}";
			case "lvl": {
				int to = Integer.parseInt( c[1] );
				while (h.lvl < to) h.earnExp( h.maxExp(), Oracle.class );
				return "{}";
			}
			case "mobhp":
				for (Mob m : Dungeon.level.mobs) if (m.id() == Integer.parseInt( c[1] )) m.HP = Integer.parseInt( c[2] );
				return "{}";
			case "set": {
				Class<?> k = Class.forName( "com.shatteredpixel.shatteredpixeldungeon." + c[1] );
				Field f = k.getDeclaredField( c[2] );
				f.setAccessible( true );
				f.set( null, f.getType() == int.class ? (Object)Integer.parseInt( c[3] ) : (Object)Boolean.parseBoolean( c[3] ) );
				return "{}";
			}
			case "sound":
				//what the settings window does
				SPDSettings.soundFx( c[1].equals( "on" ) );
				return "{}";
			case "beams": {
				//lines drawn over the level at this moment
				List<String> o = new ArrayList<>();
				if (Game.scene() instanceof GameScene) leaves( (Gizmo)field( GameScene.class, "mobs", Game.scene() ), "mobs", "", o );
				o.removeIf( x -> !x.contains( "Beam" ) && !x.contains( "Lightning" ) );
				return "{\"b\":" + join( o ) + "}";
			}
			case "duel":
				//the duelist's Challenge, as it stands between the two once the ability was used
				for (Mob m : Dungeon.level.mobs) if (m.pos == Integer.parseInt( c[1] )) {
					com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff.affect( m, com.shatteredpixel.shatteredpixeldungeon.actors.hero.abilities.duelist.Challenge.DuelParticipant.class );
					com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff.affect( h, com.shatteredpixel.shatteredpixeldungeon.actors.hero.abilities.duelist.Challenge.DuelParticipant.class );
				}
				return "{}";
			case "fists":
				//which fists this seed has; the names are kept in a new one just as in the one of the floor
				return "{\"f\":\"" + field( com.shatteredpixel.shatteredpixeldungeon.actors.mobs.YogDzewa.class, "fistSummons", new com.shatteredpixel.shatteredpixeldungeon.actors.mobs.YogDzewa() ) + "\"}";
			case "arm": {
				//in the vault the hero has nothing: a sword, so that the fight does not take an hour
				com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.MeleeWeapon w = new com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.Longsword();
				w.level( Integer.parseInt( c[1] ) );
				w.identify();
				h.STR = 30;
				h.belongings.weapon = w;
				return "{}";
			}
			case "mimic": {
				Class<?> k = Class.forName( "com.shatteredpixel.shatteredpixeldungeon.actors.mobs." + c[1] );
				com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic m = com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic
						.spawnAt( Integer.parseInt( c[2] ), k, new com.shatteredpixel.shatteredpixeldungeon.items.potions.PotionOfHealing() );
				GameScene.add( m );
				Dungeon.observe();
				return "{\"id\":" + m.id() + "}";
			}
			case "static": {
				//a static or instance value of the game, for what no list above has
				Class<?> k = Class.forName( "com.shatteredpixel.shatteredpixeldungeon." + c[1] );
				Field f = k.getDeclaredField( c[2] );
				f.setAccessible( true );
				return "{\"v\":" + q( String.valueOf( f.get( null ) ) ) + "}";
			}
			default: return "{\"error\":\"unknown\"}";
		}
	}

	// *** JSON ***

	static String q( String s ) {
		if (s == null) return "null";
		StringBuilder b = new StringBuilder( "\"" );
		for (char ch : s.toCharArray()) {
			if (ch == '"' || ch == '\\') b.append( '\\' ).append( ch );
			else if (ch < 32) b.append( String.format( "\\u%04x", (int)ch ) );
			else b.append( ch );
		}
		return b.append( '"' ).toString();
	}

	private static Object field( Class<?> k, String name, Object o ) {
		try {
			Field f = k.getDeclaredField( name );
			f.setAccessible( true );
			return f.get( o );
		} catch (ReflectiveOperationException e) {
			throw new RuntimeException( e );
		}
	}

	private static String ints( int[] a ) {
		StringBuilder b = new StringBuilder( "[" );
		for (int i = 0; i < a.length; i++) b.append( i == 0 ? "" : "," ).append( a[i] );
		return b.append( ']' ).toString();
	}

	private static String join( List<String> l ) {
		return "[" + String.join( ",", l ) + "]";
	}

	private static String simple( Class<?> c ) {
		while (c.isAnonymousClass()) c = c.getSuperclass();
		return c.getSimpleName();
	}

	private static String state() {
		StringBuilder s = new StringBuilder( 1 << 17 );
		Scene scene = Game.scene();
		s.append( "{\"scene\":" ).append( q( scene == null ? "" : scene.getClass().getSimpleName() ) );
		s.append( ",\"switching\":" ).append( Game.switchingScene() );
		if (!(scene instanceof GameScene) || Dungeon.level == null || Dungeon.hero == null) return s.append( "}" ).toString();
		Level l = Dungeon.level;
		Hero h = Dungeon.hero;
		s.append( ",\"now\":" ).append( Actor.now() );
		s.append( ",\"ready\":" ).append( h.ready );
		s.append( ",\"depth\":" ).append( Dungeon.depth ).append( ",\"branch\":" ).append( Dungeon.branch );
		s.append( ",\"cls\":" ).append( q( simple( l.getClass() ) ) ).append( ",\"w\":" ).append( l.width() ).append( ",\"h\":" ).append( l.height() );
		s.append( ",\"locked\":" ).append( l.locked ).append( ",\"entrance\":" ).append( l.entrance() ).append( ",\"exit\":" ).append( l.exit() );
		s.append( ",\"viewDistance\":" ).append( l.viewDistance ).append( ",\"heroView\":" ).append( h.viewDistance );
		s.append( ",\"bossBar\":" ).append( BossHealthBar.isAssigned() );
		s.append( ",\"amulet\":" ).append( Statistics.amuletObtained ).append( ",\"ascended\":" ).append( Statistics.ascended );
		List<String> t = new ArrayList<>();
		for (LevelTransition x : l.transitions) {
			t.add( "[" + q( x.type.name() ) + "," + x.centerCell + "," + x.left + "," + x.top + "," + x.right + "," + x.bottom + "," + x.destDepth + "," + x.destBranch + "]" );
		}
		s.append( ",\"transitions\":" ).append( join( t ) );
		int n = l.length();
		int[] flags = new int[n];
		for (int c = 0; c < n; c++) {
			flags[c] = (l.visited[c] ? 1 : 0) | (l.mapped[c] ? 2 : 0) | (l.heroFOV[c] ? 4 : 0) | (l.discoverable[c] ? 8 : 0)
					| (l.water[c] ? 16 : 0) | (l.pit[c] ? 32 : 0) | (l.passable[c] ? 64 : 0) | (l.losBlocking[c] ? 128 : 0);
		}
		s.append( ",\"map\":" ).append( ints( l.map ) ).append( ",\"flags\":" ).append( ints( flags ) );

		t.clear();
		custom( l.customTiles, 0, t );
		custom( l.customTerrain, 1, t );
		custom( l.customWalls, 2, t );
		s.append( ",\"customs\":" ).append( join( t ) );
		//what is drawn, whoever owns it
		t.clear();
		int layer = 0;
		for (String g : new String[]{ "customTiles", "customTerrain", "customWalls" }) {
			Group group = (Group)field( GameScene.class, g, scene );
			for (int i = 0; i < group.length; i++) {
				Gizmo z = QuestNoosa.member( group, i );
				if (z instanceof Tilemap && z.exists && z.visible) t.add( "[" + layer + "," + Math.round( ((Tilemap)z).x / 16 ) + "," + Math.round( ((Tilemap)z).y / 16 ) + "," + (((Tilemap)z).am + ((Tilemap)z).aa) + "]" );
			}
			layer++;
		}
		s.append( ",\"drawnCustoms\":" ).append( join( t ) );

		t.clear();
		Group cells = (Group)field( GameScene.class, "targetedCells", scene );
		for (int i = 0; i < cells.length; i++) {
			Gizmo z = QuestNoosa.member( cells, i );
			if (z instanceof TargetedCell && z.exists && z.visible) t.add( "[" + ((TargetedCell)z).pos + "," + ((TargetedCell)z).time + "," + ((TargetedCell)z).am + "]" );
		}
		s.append( ",\"targeted\":" ).append( join( t ) );

		t.clear();
		for (Mob m : l.mobs.toArray( new Mob[0] )) {
			t.add( mob( m, true ) );
		}
		s.append( ",\"mobs\":" ).append( join( t ) );
		t.clear();
		for (Buff b : h.buffs()) t.add( q( b.getClass().getSimpleName() ) );
		s.append( ",\"hero\":{\"id\":" ).append( h.id() ).append( ",\"pos\":" ).append( h.pos ).append( ",\"hp\":" ).append( h.HP ).append( ",\"ht\":" ).append( h.HT ).append( ",\"buffs\":" ).append( join( t ) ).append( "}" );

		t.clear();
		for (Heap p : l.heaps.valueList()) {
			t.add( "{\"pos\":" + p.pos + ",\"type\":" + p.type.ordinal() + ",\"seen\":" + p.seen + ",\"size\":" + p.size() + ",\"item\":" + q( p.isEmpty() ? "" : p.peek().getClass().getSimpleName() )
					+ ",\"drawn\":" + (p.sprite != null && p.sprite.exists && p.sprite.visible) + "}" );
		}
		s.append( ",\"heaps\":" ).append( join( t ) );
		t.clear();
		for (Trap p : l.traps.valueList()) t.add( "[" + p.pos + "," + p.visible + "," + p.active + "," + p.color + "," + p.shape + "," + q( p.getClass().getSimpleName() ) + "]" );
		s.append( ",\"traps\":" ).append( join( t ) );
		t.clear();
		for (Plant p : l.plants.valueList()) t.add( "[" + p.pos + "," + p.image + "]" );
		s.append( ",\"plants\":" ).append( join( t ) );
		t.clear();
		for (Blob b : l.blobs.values()) {
			if (b == null || b.volume <= 0 || b.cur == null) continue;
			List<String> at = new ArrayList<>();
			for (int c = 0; c < n; c++) if (b.cur[c] > 0) at.add( "" + c );
			t.add( "{\"cls\":" + q( b.getClass().getSimpleName() ) + ",\"always\":" + b.alwaysVisible + ",\"cells\":" + join( at ) + "}" );
		}
		s.append( ",\"blobs\":" ).append( join( t ) );

		//every picture that the 2D game would draw in its world
		t.clear();
		for (int i = 0; i < scene.length; i++) {
			Gizmo g = QuestNoosa.member( scene, i );
			if (g == null || !g.exists || !g.visible || g.camera() != Camera.main || g instanceof Tilemap || g instanceof FogOfWar) continue;
			String name = part( scene, g );
			if (name.equals( "terrain" )) continue;
			leaves( g, name, "", t );
		}
		s.append( ",\"drawn\":" ).append( join( t ) );
		t.clear();
		for (Item i : h.belongings) t.add( "[" + q( i.getClass().getSimpleName() ) + "," + i.quantity() + "," + i.level() + "]" );
		s.append( ",\"items\":" ).append( join( t ) );
		return s.append( "}" ).toString();
	}

	private static String mob( Mob m, boolean full ) {
		List<String> b = new ArrayList<>();
		for (Buff x : m.buffs()) b.add( q( x.getClass().getSimpleName() ) );
		com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite s = m.sprite;
		return "{\"id\":" + m.id() + ",\"cls\":" + q( simple( m.getClass() ) ) + ",\"name\":" + q( m.name() ) + ",\"pos\":" + m.pos + ",\"hp\":" + m.HP + ",\"ht\":" + m.HT + ",\"shield\":" + m.shielding()
				+ ",\"align\":" + q( m.alignment.name() ) + ",\"visible\":" + (s != null && s.exists && s.visible && s.parent != null) + ",\"alpha\":" + (s == null ? 0 : s.am + s.aa)
				+ ",\"alive\":" + m.isAlive() + ",\"invuln\":" + m.isInvulnerable( Hero.class ) + ",\"state\":" + q( m.state == null ? "" : m.state.getClass().getSimpleName() )
				+ ",\"flying\":" + m.flying + ",\"props\":" + q( m.properties().toString() ) + ",\"buffs\":" + join( b ) + "}";
	}

	private static String part( Scene scene, Gizmo g ) {
		for (Field f : GameScene.class.getDeclaredFields()) {
			if (java.lang.reflect.Modifier.isStatic( f.getModifiers() ) || f.getType().isPrimitive()) continue;
			f.setAccessible( true );
			try {
				if (f.get( scene ) == g) return f.getName();
			} catch (IllegalAccessException e) {
				throw new RuntimeException( e );
			}
		}
		return "scene";
	}

	private static void leaves( Gizmo g, String part, String in, List<String> out ) {
		if (g == null || !g.exists || !g.visible) return;
		if (g instanceof Group) {
			String to = in + "/" + g.getClass().getName().replaceAll( ".*\\.", "" );
			synchronized (g) {
				for (int i = 0; i < ((Group)g).length; i++) leaves( QuestNoosa.member( (Group)g, i ), part, to, out );
			}
		} else if (g instanceof Visual) {
			Visual v = (Visual)g;
			if (v.am <= 0 && v.aa <= 0) return;
			//corners of what is drawn, turned and scaled
			float[] c = new float[]{ Float.MAX_VALUE, Float.MAX_VALUE, -Float.MAX_VALUE, -Float.MAX_VALUE };
			double a = Math.toRadians( v.angle );
			for (int k = 0; k < 4; k++) {
				double x = ((k & 1) * v.width - v.origin.x) * v.scale.x, y = ((k >> 1) * v.height - v.origin.y) * v.scale.y;
				float px = (float)(v.x + v.origin.x + x * Math.cos( a ) - y * Math.sin( a )), py = (float)(v.y + v.origin.y + x * Math.sin( a ) + y * Math.cos( a ));
				c[0] = Math.min( c[0], px ); c[1] = Math.min( c[1], py ); c[2] = Math.max( c[2], px ); c[3] = Math.max( c[3], py );
			}
			for (int k = 0; k < 4; k++) if (Float.isNaN( c[k] ) || Float.isInfinite( c[k] )) return;
			out.add( "[" + q( part ) + "," + q( in ) + "," + q( g.getClass().getName().replaceAll( ".*\\.", "" ) ) + "," + c[0] + "," + c[1] + "," + c[2] + "," + c[3] + "," + (v.am + v.aa) + "]" );
		}
	}

	private static void custom( ArrayList<CustomTilemap> list, int layer, List<String> out ) {
		for (CustomTilemap c : list.toArray( new CustomTilemap[0] )) {
			Tilemap v = (Tilemap)field( CustomTilemap.class, "vis", c );
			boolean drawn = v != null && v.exists && v.visible && v.parent != null;
			out.add( "{\"cls\":" + q( simple( c.getClass() ) ) + ",\"layer\":" + layer + ",\"x\":" + c.tileX + ",\"y\":" + c.tileY + ",\"w\":" + c.tileW + ",\"drawn\":" + drawn
					+ ",\"alpha\":" + (v == null ? 0 : v.am + v.aa) + ",\"data\":" + (v == null || QuestNoosa.data( v ) == null ? "[]" : ints( QuestNoosa.data( v ) )) + "}" );
		}
	}

	// *** what a player reads and points at on the panels ***

	private static String ui() {
		List<String> b = new ArrayList<>(), texts = new ArrayList<>(), windows = new ArrayList<>();
		Scene scene = Game.scene();
		if (scene != null) walk( scene, b, texts, windows, false );
		return "{\"scene\":" + q( scene == null ? "" : scene.getClass().getSimpleName() ) + ",\"windows\":" + join( windows ) + ",\"buttons\":" + join( b ) + ",\"texts\":" + join( texts ) + "}";
	}

	private static void walk( Group g, List<String> b, List<String> texts, List<String> windows, boolean inWindow ) {
		synchronized (g) {
			for (int i = 0; i < g.length; i++) {
				Gizmo m = QuestNoosa.member( g, i );
				if (m == null || !m.exists || !m.visible) continue;
				if (m.camera() == Camera.main && Game.scene() instanceof GameScene) continue;
				boolean win = inWindow;
				if (m instanceof Window) {
					windows.add( q( m.getClass().getName().replaceAll( ".*\\.", "" ) ) );
					win = true;
				}
				if (m instanceof Button) {
					Button x = (Button)m;
					Camera c = x.camera();
					String text = "";
					if (m instanceof StyledButton) {
						Object r = field( StyledButton.class, "text", m );
						text = r == null ? "" : ((RenderedTextBlock)r).text();
					} else if (m instanceof ItemSlot) {
						Object r = field( ItemSlot.class, "item", m );
						text = r == null ? "" : r.getClass().getSimpleName();
					}
					if (c != null) b.add( "[" + q( m.getClass().getName().replaceAll( ".*\\.", "" ) ) + "," + q( text ) + "," + ((x.centerX() - c.scroll.x) * c.zoom + c.x) + "," + ((x.centerY() - c.scroll.y) * c.zoom + c.y) + "," + x.isActive() + "," + win + "]" );
				}
				if (m instanceof RenderedTextBlock && win) texts.add( q( ((RenderedTextBlock)m).text() ) );
				if (m instanceof Group) walk( (Group)m, b, texts, windows, win );
			}
		}
	}
}
