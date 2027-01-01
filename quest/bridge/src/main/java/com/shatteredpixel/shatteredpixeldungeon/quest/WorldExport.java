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
import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.items.Heap;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.Terrain;
import com.shatteredpixel.shatteredpixeldungeon.levels.features.LevelTransition;
import com.shatteredpixel.shatteredpixeldungeon.levels.traps.Trap;
import com.shatteredpixel.shatteredpixeldungeon.plants.Plant;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSprite;
import com.shatteredpixel.shatteredpixeldungeon.tiles.CustomTilemap;
import com.shatteredpixel.shatteredpixeldungeon.tiles.QuestTiles;
import com.watabou.gltextures.SmartTexture;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.Tilemap;
import com.watabou.utils.RectF;

import java.util.ArrayList;
import java.util.Arrays;

/**
 * Writes the level: the Level, Cells, CustomTiles, Heaps, Traps, Plants and Ways messages. It compares with what the client
 * has and sends the differences. Whatever the player has not discovered is not sent, not even in disguise.
 */
class WorldExport {

	static final int VISITED = 1, MAPPED = 2, FOV = 4, DISCOVERABLE = 8, WATER = 16, PIT = 32, PASSABLE = 64, LOS_BLOCKING = 128;

	static final int UNSEEN = 0xFF000000;

	private final Textures textures;
	private final VisualExport visuals;

	private Level level;
	private int serial;
	private boolean levelSent;
	private boolean cellsSent;
	private int w, h;

	//what the client has
	private byte[] terrain, vis, variance;
	private short[] base, raised, feature;
	int[] fog;

	private int[] fogNow;

	//What the hero sees and knows. The level computes that on the actor thread, and asks for the fog to be redrawn when
	//it is done, which is when the 2D game shows it. In between it is not to be trusted
	private byte[] sight;
	private boolean sightTaken;

	private static class Custom {
		Tilemap map;
		int id;
		short[] data;
		int round;
	}
	private final ArrayList<Custom> customs = new ArrayList<>();
	private int customIds;
	private int round;

	private final Out heaps = new Out( 1024 ), heapsSent = new Out( 1024 );
	private final Out traps = new Out( 1024 ), trapsSent = new Out( 1024 );
	private final Out plants = new Out( 1024 ), plantsSent = new Out( 1024 );
	private final Out ways = new Out( 256 ), waysSent = new Out( 256 );

	WorldExport( Textures textures, VisualExport visuals ) {
		this.textures = textures;
		this.visuals = visuals;
	}

	void clientChanged() {
		levelSent = false;
	}

	/** a scene shows a level, which may be the same as before */
	void begin( Level level ) {
		this.level = level;
		serial++;
		levelSent = false;
		w = level.width();
		h = level.height();
		int n = w * h;
		terrain = new byte[n];
		vis = new byte[n];
		variance = new byte[n];
		base = new short[n];
		raised = new short[n];
		feature = new short[n];
		fog = new int[n];
		fogNow = new int[n];
		sight = new byte[n];
		sightTaken = false;
	}

	/** the colours of this moment, for whoever has to know what is hidden */
	int[] currentFog( QuestScenes.Parts p ) {
		if (QuestTiles.fogChanged( p.fog ) || !sightTaken) {
			sightTaken = true;
			boolean[] fov = level.heroFOV, visited = level.visited, mapped = level.mapped, discoverable = level.discoverable;
			for (int c = 0; c < sight.length; c++) {
				sight[c] = (byte)((visited[c] ? VISITED : 0) | (mapped[c] ? MAPPED : 0) | (fov[c] ? FOV : 0) | (discoverable[c] ? DISCOVERABLE : 0));
			}
		}
		int visited, mapped;
		if (SPDSettings.brightness() >= 1) {
			visited = 0x77000000;
			mapped = 0x77193388;
		} else {
			visited = 0x99000000;
			mapped = 0x99193366;
		}
		for (int c = 0; c < fogNow.length; c++) {
			int s = seen( c );
			if (s < 3 && QuestTiles.wall( level.map[c] )) s = Math.max( s, wallFog( c ) );
			fogNow[c] = s == 0 ? 0 : s == 1 ? visited : s == 2 ? mapped : UNSEEN;
		}
		return fogNow;
	}

	/** 0 in view, 1 visited, 2 mapped, 3 unknown: the order in which the fog picks the darkest */
	private int seen( int c ) {
		if ((sight[c] & DISCOVERABLE) == 0) return 3;
		return raw( c );
	}

	private int raw( int c ) {
		int s = sight[c];
		return (s & FOV) != 0 ? 0 : (s & VISITED) != 0 ? 1 : (s & MAPPED) != 0 ? 2 : 3;
	}

	/**
	 * As FogOfWar does it: a wall facing the player is as dark as the floor before it. For one behind another wall the
	 * two halves can differ, by what lies to the left and to the right, and the cell gets the lighter of them.
	 */
	private int wallFog( int c ) {
		if (c + w >= fogNow.length) return 3;
		if (!wall( c + w )) return raw( c + w );
		int left = 3, right = 3;
		if (c % w != 0) {
			if (!wall( c - 1 )) left = raw( c - 1 );
			else if (!wall( c + w - 1 )) left = Math.max( raw( c - 1 ), raw( c + w - 1 ) );
		}
		if ((c + 1) % w != 0) {
			if (!wall( c + 1 )) right = raw( c + 1 );
			else if (!wall( c + w + 1 )) right = Math.max( raw( c + 1 ), raw( c + w + 1 ) );
		}
		return Math.min( left, right );
	}

	private boolean wall( int c ) {
		return QuestTiles.wall( level.map[c] );
	}

	/** call currentFog() before */
	void export( QuestScenes.Parts p, int tick, Out out ) {
		boolean all = !levelSent;
		if (all) {
			levelSent = true;
			level( out );
			customs.clear();
			heapsSent.clear();
			trapsSent.clear();
			plantsSent.clear();
			waysSent.clear();
			heapsHash = 0;
			cellsSent = false;
		}
		//twice in three frames is more than anybody sees
		if (all || tick % 2 == 0) cells( p, out );
		if (all || tick % 3 == 0) customTiles( p, out );

		boolean now = all || tick % 6 == 0;
		if (now || heapsHash( p ) != heapsHash) heaps( p, out );
		if (now) {
			traps( out );
			plants( out );
			ways( p, out );
		}
	}

	private static int region( Level level ) {
		String tiles = level.tilesTex();
		if (Assets.Environment.TILES_SEWERS.equals( tiles )) return 0;
		if (Assets.Environment.TILES_PRISON.equals( tiles )) return 1;
		if (Assets.Environment.TILES_CITY.equals( tiles )) return 3;
		if (Assets.Environment.TILES_HALLS.equals( tiles )) return 4;
		if (tiles != null && tiles.contains( "caves" )) return 2;
		return Math.max( 0, Math.min( 5, (Dungeon.depth - 1) / 5 ) );
	}

	private void level( Out out ) {
		out.begin( Msg.LEVEL ).i32( serial ).i32( Dungeon.depth ).i32( Dungeon.branch ).u8( region( level ) );
		out.str( visuals.name( level.getClass() ) ).i16( w ).i16( h ).str( level.tilesTex() ).str( level.waterTex() );
		out.u8( level.feeling.ordinal() ).i32( level.viewDistance );
		out.i32( known( level.entrance() ) ).i32( known( level.exit() ) ).end();
	}

	/** stairs that have not been found are not given away; the terrain tells once they are */
	private int known( int cell ) {
		return cell >= 0 && cell < terrain.length && raw( cell ) != 3 ? cell : -1;
	}

	private void cells( QuestScenes.Parts p, Out out ) {
		int[] bases = QuestNoosa.data( p.tiles ), features = QuestNoosa.data( p.terrainFeatures ), occlusions = QuestNoosa.data( p.occlusion );
		int[] raiseds = QuestNoosa.data( p.raisedTerrain ), walls = QuestNoosa.data( p.walls );
		byte[] variances = QuestTiles.variance();

		out.begin( Msg.CELLS ).i32( 0 );
		int at = out.payload();
		int n = 0;
		for (int c = 0; c < terrain.length; c++) {
			byte t, v, r;
			short b, u, f;
			int known = raw( c );
			if (known == 3) {
				//says nothing, not even whether there is anything to discover
				t = Terrain.WALL;
				v = r = 0;
				b = u = f = -1;
			} else {
				int m = level.map[c];
				if (m == Terrain.SECRET_DOOR) m = Terrain.WALL;
				else if (m == Terrain.SECRET_TRAP) m = Terrain.EMPTY;
				t = (byte)m;
				int bits = sight[c];
				if (level.water[c]) bits |= WATER;
				if (level.pit[c]) bits |= PIT;
				if (level.passable[c]) bits |= PASSABLE;
				if (level.losBlocking[c]) bits |= LOS_BLOCKING;
				v = (byte)bits;
				r = variances != null && c < variances.length ? variances[c] : 0;
				b = (short)bases[c];
				//two layers in each, as all of them are drawn: 9 bits for the one, the rest for the other
				u = (short)(walls[c] + 1 | raiseds[c] + 1 << 9);
				f = (short)(features[c] + 1 | occlusions[c] << 9);
			}
			int g = fogNow[c];
			if (cellsSent && t == terrain[c] && v == vis[c] && r == variance[c] && b == base[c] && u == raised[c]
					&& f == feature[c] && g == fog[c]) continue;
			terrain[c] = t;
			vis[c] = v;
			variance[c] = r;
			base[c] = b;
			raised[c] = u;
			feature[c] = f;
			fog[c] = g;
			n++;
			out.i32( c ).u8( t ).u8( v ).u8( r ).i16( b ).i16( u ).i16( f ).i32( g );
		}
		cellsSent = true;
		if (n == 0) {
			out.cancel();
		} else {
			out.setI32( at, n );
			out.end();
		}
	}

	// *** custom tiles ***

	private void customTiles( QuestScenes.Parts p, Out out ) {
		round++;
		customTiles( p.customTiles, 0, out );
		customTiles( p.customTerrain, 1, out );
		customTiles( p.customWalls, 2, out );
		for (int i = customs.size() - 1; i >= 0; i--) {
			Custom c = customs.get( i );
			if (c.round != round) {
				out.begin( Msg.CUSTOM_TILES ).u8( 1 ).i32( c.id ).end();
				customs.remove( i );
			}
		}
	}

	private void customTiles( Group group, int layer, Out out ) {
		synchronized (group) {
			for (int i = 0; i < group.length; i++) {
				Gizmo g = QuestNoosa.member( group, i );
				if (!(g instanceof Tilemap) || !g.exists || !g.visible) continue;
				Tilemap t = (Tilemap)g;
				int[] data = QuestNoosa.data( t );
				if (data == null || VisualExport.fading( t )) continue;
				Custom c = null;
				for (int k = 0; k < customs.size() && c == null; k++) if (customs.get( k ).map == t) c = customs.get( k );
				boolean changed = c == null || c.data.length != data.length;
				if (c == null) {
					c = new Custom();
					c.map = t;
					c.id = ++customIds;
					customs.add( c );
				}
				if (changed) c.data = new short[data.length];
				c.round = round;

				int cols = QuestNoosa.columns( t );
				int x = Math.round( t.x / 16 ), y = Math.round( t.y / 16 );
				for (int k = 0; k < data.length; k++) {
					int cx = x + k % cols, cy = y + k / cols;
					short d = -1;
					if (cx >= 0 && cy >= 0 && cx < w && cy < h && raw( cx + cy * w ) != 3) d = (short)data[k];
					if (d != c.data[k]) {
						c.data[k] = d;
						changed = true;
					}
				}
				if (!changed) continue;
				int tex = textures.id( QuestNoosa.texture( t ) );
				out.begin( Msg.CUSTOM_TILES ).u8( 0 ).i32( c.id ).u8( layer ).str( customName( t ) ).i32( tex );
				out.i16( x ).i16( y ).i16( cols ).i16( data.length / cols );
				for (short d : c.data) out.i16( d );
				out.end();
			}
		}
	}

	private String customName( Tilemap t ) {
		for (ArrayList<CustomTilemap> list : Arrays.asList( level.customTiles, level.customTerrain, level.customWalls )) {
			for (CustomTilemap c : list.toArray( new CustomTilemap[0] )) {
				if (c != null && QuestTiles.shown( c ) == t) return visuals.name( c.getClass() );
			}
		}
		return "";
	}

	// *** things on the floor ***

	private int heapsHash;

	private int heapsHash( QuestScenes.Parts p ) {
		int hash = 1;
		synchronized (p.heaps) {
			for (int i = 0; i < p.heaps.length; i++) {
				Gizmo g = QuestNoosa.member( p.heaps, i );
				if (!(g instanceof ItemSprite) || !g.exists) continue;
				Heap heap = ((ItemSprite)g).heap;
				if (heap == null || !heap.seen) continue;
				hash = hash * 31 + visuals.ids.find( g );
				hash = hash * 31 + heap.pos;
				hash = hash * 31 + heap.size();
				hash = hash * 31 + (heap.type == null ? 0 : heap.type.ordinal());
			}
		}
		return hash;
	}

	private void heaps( QuestScenes.Parts p, Out out ) {
		heapsHash = heapsHash( p );
		heaps.clear();
		heaps.begin( Msg.HEAPS ).i16( 0 );
		int n = 0;
		synchronized (p.heaps) {
			for (int i = 0; i < p.heaps.length; i++) {
				Gizmo g = QuestNoosa.member( p.heaps, i );
				if (!(g instanceof ItemSprite) || !g.exists) continue;
				Heap heap = ((ItemSprite)g).heap;
				if (heap == null || !heap.seen || heap.sprite != g || level.heaps.get( heap.pos ) != heap) continue;
				if (fogNow[heap.pos] == UNSEEN) continue;
				Heap.Type type = heap.type;
				int size = heap.size();
				String title;
				try {
					title = heap.title();
				} catch (RuntimeException e) {
					//it is being picked up right now
					continue;
				}
				//how much is in a chest is for the player to find out
				if (type != Heap.Type.HEAP && type != Heap.Type.FOR_SALE) size = 1;
				n++;
				heaps.i32( heap.pos ).u8( type.ordinal() ).i32( visuals.ids.find( g ) ).u8( Math.min( size, 255 ) ).str( title );
			}
		}
		heaps.setI16( heaps.payload(), n );
		heaps.end();
		sendChanged( heaps, heapsSent, out );
	}

	private void traps( Out out ) {
		traps.clear();
		traps.begin( Msg.TRAPS ).i16( 0 );
		int n = 0;
		for (int c = 0; c < terrain.length; c++) {
			if (raw( c ) == 3) continue;
			Trap t = level.traps.get( c );
			if (t == null || !t.visible) continue;
			n++;
			traps.i32( c ).u8( t.color ).u8( t.shape ).bool( t.active ).str( t.name() );
		}
		traps.setI16( traps.payload(), n );
		traps.end();
		sendChanged( traps, trapsSent, out );
	}

	private void plants( Out out ) {
		plants.clear();
		plants.begin( Msg.PLANTS ).i16( 0 );
		int n = 0;
		for (int c = 0; c < terrain.length; c++) {
			if (raw( c ) == 3) continue;
			Plant p = level.plants.get( c );
			if (p == null) continue;
			n++;
			plants.i32( c ).i32( p.image ).str( visuals.name( p.getClass() ) );
		}
		plants.setI16( plants.payload(), n );
		plants.end();
		sendChanged( plants, plantsSent, out );
	}

	/** the stairs and ladders that the player has found; the Level message only has those known from the start */
	private void ways( QuestScenes.Parts p, Out out ) {
		ways.clear();
		ways.begin( Msg.WAYS ).u8( 0 );
		int n = 0;
		for (LevelTransition t : level.transitions.toArray( new LevelTransition[0] )) {
			int c = t == null ? -1 : known( t.cell() );
			if (c < 0) continue;
			int m = level.map[c];
			//some are only opened later, and until then the place shows as something else
			if (m != Terrain.ENTRANCE && m != Terrain.ENTRANCE_SP && m != Terrain.EXIT && m != Terrain.LOCKED_EXIT && m != Terrain.UNLOCKED_EXIT) continue;
			boolean down = t.type == LevelTransition.Type.REGULAR_EXIT, side = t.type == LevelTransition.Type.BRANCH_EXIT;
			RectF f = QuestNoosa.tile( p.tiles, QuestTiles.way( m ) );
			SmartTexture tex = QuestNoosa.texture( p.tiles );
			if (f == null) continue;
			n++;
			ways.i32( c ).u8( down ? 1 : side ? 2 : 0 );
			VisualExport.frame( ways, textures.id( tex ), f, tex.width, tex.height );
			ways.str( level.tileName( m ) );
		}
		ways.data[ways.payload()] = (byte)n;
		ways.end();
		sendChanged( ways, waysSent, out );
	}

	/** whether the client knows that the hero has had the cell in view: then the game shows for good what lies there */
	boolean visited( int cell ) {
		return (vis[cell] & (VISITED | FOV)) != 0;
	}

	/** whether the client has been told of the cell at all */
	boolean told( int cell ) {
		return (vis[cell] & (VISITED | MAPPED | FOV)) != 0;
	}

	/** whether the fog hides a point, in px, or the client has not been told of its cell yet */
	boolean unseen( float x, float y ) {
		int cx = (int)Math.floor( x / 16 ), cy = (int)Math.floor( y / 16 );
		return cx < 0 || cy < 0 || cx >= w || cy >= h || fogNow[cx + cy * w] == UNSEEN || vis[cx + cy * w] == 0;
	}

	static void sendChanged( Out now, Out sent, Out out ) {
		if (same( now, sent )) return;
		out.bytes( now.data, 0, now.size );
		sent.clear();
		sent.bytes( now.data, 0, now.size );
	}

	static boolean same( Out a, Out b ) {
		if (a.size != b.size) return false;
		for (int i = 0; i < a.size; i++) if (a.data[i] != b.data[i]) return false;
		return true;
	}
}
