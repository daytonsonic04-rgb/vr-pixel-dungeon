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
import com.shatteredpixel.shatteredpixeldungeon.Dungeon;
import com.shatteredpixel.shatteredpixeldungeon.actors.Actor;
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Buff;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Hunger;
import com.shatteredpixel.shatteredpixeldungeon.actors.buffs.Regeneration;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroSubClass;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Talent;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.abilities.ArmorAbility;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mob;
import com.shatteredpixel.shatteredpixeldungeon.items.EquipableItem;
import com.shatteredpixel.shatteredpixeldungeon.items.Heap;
import com.shatteredpixel.shatteredpixeldungeon.items.Item;
import com.shatteredpixel.shatteredpixeldungeon.items.armor.Armor;
import com.shatteredpixel.shatteredpixeldungeon.items.armor.ClassArmor;
import com.shatteredpixel.shatteredpixeldungeon.items.artifacts.Artifact;
import com.shatteredpixel.shatteredpixeldungeon.items.bags.Bag;
import com.shatteredpixel.shatteredpixeldungeon.items.bags.MagicalHolster;
import com.shatteredpixel.shatteredpixeldungeon.items.bags.PotionBandolier;
import com.shatteredpixel.shatteredpixeldungeon.items.bags.ScrollHolder;
import com.shatteredpixel.shatteredpixeldungeon.items.bags.VelvetPouch;
import com.shatteredpixel.shatteredpixeldungeon.items.rings.Ring;
import com.shatteredpixel.shatteredpixeldungeon.items.wands.Wand;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.MagesStaff;
import com.shatteredpixel.shatteredpixeldungeon.items.weapon.melee.MeleeWeapon;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.levels.Terrain;
import com.shatteredpixel.shatteredpixeldungeon.scenes.CellSelector;
import com.shatteredpixel.shatteredpixeldungeon.scenes.GameScene;
import com.shatteredpixel.shatteredpixeldungeon.scenes.PixelScene;
import com.shatteredpixel.shatteredpixeldungeon.ui.InventoryPane;
import com.shatteredpixel.shatteredpixeldungeon.ui.ItemSlot;
import com.shatteredpixel.shatteredpixeldungeon.ui.RenderedTextBlock;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.watabou.gltextures.SmartTexture;
import com.watabou.gltextures.TextureCache;
import com.watabou.noosa.BitmapText;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.Image;
import com.watabou.noosa.NinePatch;
import com.watabou.noosa.PointerArea;
import com.watabou.noosa.RenderedText;
import com.watabou.noosa.TextInput;
import com.watabou.noosa.Tilemap;
import com.watabou.noosa.Visual;
import com.watabou.utils.RectF;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.lang.reflect.Field;
import java.lang.reflect.Method;
import java.lang.reflect.Modifier;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;
import java.util.concurrent.CountDownLatch;
import java.util.jar.JarFile;

/**
 * The unchanged desktop host, with a second way in that no player has: by lines on its standard input a test asks what
 * the game itself thinks (which buttons there are, what it waits for, what it draws) and prepares a situation. All
 * play goes through the protocol; this is only what its messages are held against.
 */
public class Probe {

	static final String BASE = "com.shatteredpixel.shatteredpixeldungeon.";

	public static void main( String[] args ) throws Exception {
		Thread t = new Thread( Probe::listen, "probe" );
		t.setDaemon( true );
		t.start();
		QuestDesktopHost.main( args );
	}

	static void listen() {
		try {
			BufferedReader in = new BufferedReader( new InputStreamReader( System.in, "UTF-8" ) );
			for (String line; (line = in.readLine()) != null; ) {
				String[] p = line.split( "\t" );
				String[] result = new String[1];
				while (Gdx.app == null || Game.instance == null || Game.scene() == null) Thread.sleep( 50 );
				CountDownLatch done = new CountDownLatch( 1 );
				Gdx.app.postRunnable( () -> {
					try {
						result[0] = "ok\t" + run( Arrays.copyOfRange( p, 1, p.length ) );
					} catch (Throwable e) {
						java.io.StringWriter w = new java.io.StringWriter();
						e.printStackTrace( new java.io.PrintWriter( w ) );
						result[0] = "error\t" + w;
					}
					done.countDown();
				} );
				done.await();
				synchronized (System.out) {
					System.out.println( "@@" + p[0] + "\t" + result[0].replace( "\r", "" ).replace( "\n", "\u0001" ) );
					System.out.flush();
				}
			}
			//the test has gone
			Runtime.getRuntime().halt( 0 );
		} catch (Exception e) {
			e.printStackTrace();
		}
	}

	// *** reflection ***

	static Field field( Class<?> c, String name ) {
		for (Class<?> k = c; k != null; k = k.getSuperclass()) {
			try {
				Field f = k.getDeclaredField( name );
				f.setAccessible( true );
				return f;
			} catch (NoSuchFieldException e) {
				//in a class above then
			}
		}
		throw new IllegalArgumentException( c + " has no " + name );
	}

	@SuppressWarnings("unchecked")
	static <T> T get( Object o, String name ) {
		try { return (T)field( o.getClass(), name ).get( o ); } catch (IllegalAccessException e) { throw new RuntimeException( e ); }
	}

	@SuppressWarnings("unchecked")
	static <T> T getStatic( Class<?> c, String name ) {
		try { return (T)field( c, name ).get( null ); } catch (IllegalAccessException e) { throw new RuntimeException( e ); }
	}

	static void set( Object o, String name, Object v ) {
		try { field( o.getClass(), name ).set( o, v ); } catch (IllegalAccessException e) { throw new RuntimeException( e ); }
	}

	static List<Gizmo> members( Group g ) {
		synchronized (g) {
			ArrayList<Gizmo> m = get( g, "members" );
			return m == null ? new ArrayList<>() : new ArrayList<>( m );
		}
	}

	static Class<?> find( String name ) throws Exception {
		if (index.isEmpty()) scan();
		//the same name can be used twice, then the package says which
		Class<?> c = name.contains( "." ) ? Class.forName( BASE + name ) : index.get( name );
		if (c == null) throw new ClassNotFoundException( name );
		return c;
	}

	static final TreeMap<String, Class<?>> index = new TreeMap<>();

	static void scan() throws Exception {
		String jar = System.getProperty( "spdvr.jar" );
		try (JarFile f = new JarFile( jar )) {
			f.stream().forEach( e -> {
				String n = e.getName();
				if (!n.endsWith( ".class" )) return;
				n = n.substring( 0, n.length() - 6 ).replace( '/', '.' );
				if (!n.startsWith( BASE )) return;
				String s = n.substring( BASE.length() );
				if (!(s.startsWith( "items." ) || s.startsWith( "plants." ) || s.startsWith( "actors." ) || s.startsWith( "windows." ))) return;
				String simple = n.substring( n.lastIndexOf( '.' ) + 1 );
				if (simple.matches( ".*\\$[0-9].*" )) return;
				try {
					index.put( simple, Class.forName( n, false, Probe.class.getClassLoader() ) );
				} catch (Throwable x) {
					//not to be loaded
				}
			} );
		}
	}

	// *** commands ***

	static int sampledFrame = -1;

	static String run( String[] c ) throws Exception {
		switch (c[0]) {
			case "state": return state();
			case "ui": return ui();
			case "classes": {
				if (index.isEmpty()) scan();
				StringBuilder b = new StringBuilder();
				Class<?> kind = Class.forName( BASE + c[1] );
				for (Map.Entry<String, Class<?>> e : index.entrySet()) {
					Class<?> k = e.getValue();
					if (!kind.isAssignableFrom( k ) || Modifier.isAbstract( k.getModifiers() )) continue;
					if (k.getEnclosingClass() != null && !Modifier.isStatic( k.getModifiers() )) continue;
					b.append( e.getKey() ).append( '|' ).append( k.getName().substring( BASE.length() ) ).append( '\n' );
				}
				return b.toString();
			}
			case "reset": reset( Integer.parseInt( c[1] ) ); return arena();
			case "arena": return arena();
			case "give": return give( c[1], Integer.parseInt( c[2] ), c[3].equals( "1" ), c.length > 4 ? c[4] : "" );
			case "acts": {
				StringBuilder b = new StringBuilder();
				Item i = item( c[1] );
				for (String a : i.actions( Dungeon.hero )) b.append( a ).append( '|' ).append( i.actionName( a, Dungeon.hero ) ).append( '|' ).append( a.equals( i.defaultAction() ) ).append( '\n' );
				return b.toString();
			}
			case "bag": {
				//opens the page of the pane that this item is on
				Item i = item( c[1] );
				for (Bag b : Dungeon.hero.belongings.getBags()) if (b.items.contains( i )) InventoryPane.lastBag = b;
				InventoryPane.refresh();
				return "";
			}
			case "items": {
				StringBuilder b = new StringBuilder();
				for (Item i : Dungeon.hero.belongings) b.append( i.getClass().getSimpleName() ).append( '|' ).append( i.quantity() ).append( '|' ).append( i.trueLevel() ).append( '|' ).append( i.isEquipped( Dungeon.hero ) ).append( '\n' );
				return b.toString();
			}
			case "hero": return hero( c[1], c[2], c[3], Integer.parseInt( c[4] ) );
			case "set": Level.set( Integer.parseInt( c[1] ), Integer.parseInt( c[2] ) ); refreshMap(); return "";
			case "mob": return mob( c[1], Integer.parseInt( c[2] ), c.length > 3 ? c[3] : "PASSIVE" );
			case "drop": {
				Item i = make( c[1], 1, true, "" );
				Heap h = Dungeon.level.drop( i, Integer.parseInt( c[2] ) );
				h.type = Heap.Type.valueOf( c[3] );
				h.sprite.link( h );
				h.seen = true;
				return "";
			}
			case "field": {
				//field <hero|item:Class|level|static:Class|dungeon> <name> [value]
				Object o = c[1].equals( "hero" ) ? Dungeon.hero : c[1].equals( "level" ) ? Dungeon.level : c[1].startsWith( "item:" ) ? item( c[1].substring( 5 ) ) : null;
				Class<?> k = o != null ? o.getClass() : Class.forName( BASE + c[1].substring( 7 ) );
				Field f = field( k, c[2] );
				if (c.length > 3) f.set( o, value( f.getType(), c[3] ) );
				return String.valueOf( f.get( o ) );
			}
			case "buff": {
				@SuppressWarnings("unchecked") Class<? extends Buff> b = (Class<? extends Buff>)find( c[1] );
				if (c.length > 2) {
					Method m = Buff.class.getMethod( "affect", Char.class, Class.class, float.class );
					return String.valueOf( m.invoke( null, Dungeon.hero, b, Float.parseFloat( c[2] ) ) );
				}
				return String.valueOf( Buff.affect( Dungeon.hero, b ) );
			}
			case "buffs": {
				StringBuilder b = new StringBuilder();
				for (Buff x : Dungeon.hero.buffs()) b.append( x.getClass().getName().substring( BASE.length() ) ).append( '\n' );
				return b.toString();
			}
			case "heaps": {
				StringBuilder b = new StringBuilder();
				for (Heap h : Dungeon.level.heaps.valueList()) b.append( h.pos ).append( '|' ).append( h.type ).append( '|' ).append( h.peek() == null ? "-" : h.peek().getClass().getSimpleName() ).append( '|' ).append( h.items.size() ).append( '\n' );
				return b.toString();
			}
			case "mobs": {
				StringBuilder b = new StringBuilder();
				for (Mob m : Dungeon.level.mobs) b.append( m.id() ).append( '|' ).append( m.getClass().getSimpleName() ).append( '|' ).append( m.pos ).append( '|' ).append( m.HP ).append( '|' ).append( m.alignment ).append( '\n' );
				return b.toString();
			}
			case "tp": place( Integer.parseInt( c[1] ) ); return "";
			case "findterrain": {
				StringBuilder b = new StringBuilder();
				for (int i = 0; i < Dungeon.level.length(); i++) if (Dungeon.level.map[i] == Integer.parseInt( c[1] )) b.append( i ).append( ' ' );
				return b.toString();
			}
			case "map": return Dungeon.level.width() + " " + Dungeon.level.height();
			case "gold": Dungeon.gold = Integer.parseInt( c[1] ); return "";
			case "energy": Dungeon.energy = Integer.parseInt( c[1] ); return "";
			case "vis": sampling = c[1].equals( "on" ); if (sampling) { seen.clear(); post(); } return "";
			case "visget": {
				StringBuilder b = new StringBuilder();
				for (Map.Entry<String, Integer> e : seen.entrySet()) b.append( e.getValue() ).append( '\t' ).append( e.getKey() ).append( '\n' );
				return b.toString();
			}
			default: return Special.run( c );
		}
	}

	static Object value( Class<?> t, String s ) throws Exception {
		if (t == int.class || t == Integer.class) return Integer.parseInt( s );
		if (t == float.class || t == Float.class) return Float.parseFloat( s );
		if (t == boolean.class || t == Boolean.class) return Boolean.parseBoolean( s );
		if (s.equals( "null" )) return null;
		if (t.isEnum()) for (Object e : t.getEnumConstants()) if (((Enum<?>)e).name().equals( s )) return e;
		return s;
	}

	static Item item( String cls ) {
		for (Item i : Dungeon.hero.belongings) if (i.getClass().getName().endsWith( "." + cls )) return i;
		throw new IllegalArgumentException( "the hero has no " + cls );
	}

	static CellSelector.Listener listener() {
		CellSelector s = getStatic( GameScene.class, "cellSelector" );
		return s == null ? null : s.listener;
	}

	static boolean aiming() {
		if (!(Game.scene() instanceof GameScene)) return false;
		CellSelector.Listener l = listener(), d = getStatic( GameScene.class, "defaultCellListener" );
		return l != null && l != d;
	}

	static InventoryPane pane() {
		return Game.scene() instanceof GameScene ? get( Game.scene(), "inventory" ) : null;
	}

	static boolean isText( Group g ) {
		for (Gizmo m : members( g )) {
			if (m == null || !m.exists || !m.visible) continue;
			if (m instanceof TextInput || m instanceof Group && isText( (Group)m )) return true;
		}
		return false;
	}

	static String state() {
		StringBuilder b = new StringBuilder();
		b.append( "scene=" ).append( Game.scene().getClass().getSimpleName() );
		b.append( "\nswitching=" ).append( Game.switchingScene() );
		b.append( "\ntext=" ).append( isText( Game.scene() ) );
		b.append( "\nwindows=" );
		boolean first = true;
		for (Gizmo g : members( Game.scene() )) {
			if (!(g instanceof Window)) continue;
			b.append( first ? "" : "," ).append( g.getClass().getName().substring( g.getClass().getName().lastIndexOf( '.' ) + 1 ) );
			first = false;
		}
		Hero h = Dungeon.hero;
		if (Game.scene() instanceof GameScene && h != null) {
			boolean aim = aiming();
			b.append( "\naiming=" ).append( aim );
			b.append( "\nlistener=" ).append( aim ? listener().getClass().getName().substring( BASE.length() ) : "" );
			b.append( "\nprompt=" ).append( aim && listener().prompt() != null ? listener().prompt().replace( '\n', ' ' ) : "" );
			b.append( "\nselecting=" ).append( pane() != null && pane().isSelecting() );
			b.append( "\npane=" ).append( pane() != null && pane().visible );
			b.append( "\nready=" ).append( h.ready );
			b.append( "\nalive=" ).append( h.isAlive() );
			b.append( "\nhp=" ).append( h.HP );
			b.append( "\npos=" ).append( h.pos );
			b.append( "\nact=" ).append( h.curAction == null ? "" : h.curAction.getClass().getSimpleName() );
			b.append( "\nresting=" ).append( h.resting );
			b.append( "\nparalysed=" ).append( h.paralysed );
			b.append( "\ndepth=" ).append( Dungeon.depth );
			b.append( "\nbranch=" ).append( Dungeon.branch );
		}
		return b.toString();
	}

	// *** what can be clicked ***

	static String label( Group g ) {
		StringBuilder b = new StringBuilder();
		for (Gizmo m : members( g )) {
			if (m == null || !m.exists || !m.visible) continue;
			String s = null;
			if (m instanceof RenderedTextBlock) s = ((RenderedTextBlock)m).text();
			else if (m instanceof BitmapText) s = ((BitmapText)m).text();
			else if (m instanceof Group) s = label( (Group)m );
			if (s != null && !s.isEmpty()) b.append( b.length() == 0 ? "" : " " ).append( s );
		}
		return b.toString().replace( '\n', ' ' ).replace( '\t', ' ' );
	}

	static String ui() {
		StringBuilder b = new StringBuilder();
		int top = -1;
		for (Gizmo g : members( Game.scene() )) {
			top++;
			if (g == null || !g.exists || !g.visible) continue;
			areas( g, g, top, b );
		}
		return b.toString();
	}

	private static void areas( Gizmo g, Gizmo root, int top, StringBuilder b ) {
		if (g instanceof PointerArea) {
			PointerArea a = (PointerArea)g;
			Visual t = a.target;
			Camera cam = t.camera();
			if (cam == null) return;
			float x = (t.x - cam.scroll.x) * cam.zoom + cam.x, y = (t.y - cam.scroll.y) * cam.zoom + cam.y;
			float w = t.width() * cam.zoom, h = t.height() * cam.zoom;
			//what the camera cuts off cannot be hit
			float r = Math.min( x + w, cam.x + cam.width * cam.zoom ), l = Math.max( x, cam.x );
			float d = Math.min( y + h, cam.y + cam.height * cam.zoom ), u = Math.max( y, cam.y );
			Group p = a.parent;
			Item item = p instanceof ItemSlot ? get( p, "item" ) : null;
			if (item == null && p != null && p.getClass().getSimpleName().contains( "Quickslot" )) item = null;
			boolean on = a.isActive() && (p == null || p.isVisible());
			boolean enabled = p == null || p.active;
			String cls = p == null ? "null" : p.getClass().getName();
			String sup = p == null || p.getClass().getSuperclass() == null ? "" : p.getClass().getSuperclass().getSimpleName();
			String rn = root.getClass().getName();
			b.append( top ).append( '\t' ).append( rn.substring( rn.lastIndexOf( '.' ) + 1 ) ).append( '\t' ).append( root instanceof Window ).append( '\t' );
			b.append( cls.substring( cls.lastIndexOf( '.' ) + 1 ) ).append( '\t' ).append( sup ).append( '\t' );
			b.append( Math.round( l ) ).append( ',' ).append( Math.round( u ) ).append( ',' ).append( Math.round( r - l ) ).append( ',' ).append( Math.round( d - u ) ).append( '\t' );
			b.append( on ).append( '\t' ).append( enabled ).append( '\t' ).append( item == null ? "" : item.getClass().getName().substring( item.getClass().getName().lastIndexOf( '.' ) + 1 ) ).append( '\t' );
			b.append( p == null || p instanceof Window || p == Game.scene() ? "" : label( p ) ).append( '\n' );
		} else if (g instanceof Group) {
			for (Gizmo m : members( (Group)g )) if (m != null && m.exists && (m.visible || m instanceof PointerArea)) areas( m, root, top, b );
		}
	}

	// *** what is drawn in the world ***

	static boolean sampling;
	static final LinkedHashMap<String, Integer> seen = new LinkedHashMap<>();
	private static long lastFrame = -1;

	/** once a frame, before anything moves, which is when the last picture and the last tick were made of the same things */
	private static void post() {
		Gdx.app.postRunnable( () -> {
			if (!sampling) return;
			if (Gdx.graphics.getFrameId() != lastFrame) {
				lastFrame = Gdx.graphics.getFrameId();
				sample();
			}
			post();
		} );
	}

	static final HashMap<SmartTexture, String> paths = new HashMap<>();

	static String path( SmartTexture t ) {
		String p = paths.get( t );
		if (p != null) return p;
		HashMap<Object, SmartTexture> all = getStatic( TextureCache.class, "all" );
		for (Map.Entry<Object, SmartTexture> e : all.entrySet()) {
			if (e.getValue() == t && e.getKey() instanceof String && ((String)e.getKey()).contains( "." )) {
				paths.put( t, (String)e.getKey() );
				return (String)e.getKey();
			}
		}
		return "raw" + t.width + "x" + t.height;
	}

	private static void sample() {
		if (!(Game.scene() instanceof GameScene) || Dungeon.level == null || Dungeon.hero == null) return;
		for (Gizmo g : members( Game.scene() )) sample( g, "" );
	}

	private static void sample( Gizmo g, String in ) {
		if (g == null || !g.exists || !g.visible || g instanceof Tilemap || g instanceof PointerArea) return;
		if (g instanceof Group) {
			if (g instanceof RenderedTextBlock) {
				RenderedTextBlock t = (RenderedTextBlock)g;
				if (t.camera() == Camera.main && t.text() != null && !t.text().isEmpty()) see( "text " + t.text() );
				return;
			}
			String n = g.getClass().getName();
			for (Gizmo m : members( (Group)g )) sample( m, n.substring( n.lastIndexOf( '.' ) + 1 ) );
			return;
		}
		if (!(g instanceof Visual) || g.camera() != Camera.main) return;
		Visual v = (Visual)g;
		if (v.am <= 0 && v.aa <= 0 || v.scale.x == 0 || v.scale.y == 0) return;
		String n = v.getClass().getName();
		n = n.substring( n.lastIndexOf( '.' ) + 1 );
		//only where the hero sees, so that no fog can be the reason
		int cx = (int)Math.floor( v.center().x / 16 ), cy = (int)Math.floor( v.center().y / 16 );
		if (cx < 0 || cy < 0 || cx >= Dungeon.level.width() || cy >= Dungeon.level.height() || !Dungeon.level.heroFOV[cx + cy * Dungeon.level.width()]) return;
		if (v instanceof NinePatch) { see( "nine " + n + " in " + in ); return; }
		if (v instanceof BitmapText) { if (((BitmapText)v).text() != null && !((BitmapText)v).text().isEmpty()) see( "text " + ((BitmapText)v).text() ); return; }
		if (v instanceof RenderedText) { if (((RenderedText)v).text() != null && !((RenderedText)v).text().isEmpty()) see( "text " + ((RenderedText)v).text() ); return; }
		if (v instanceof Image) {
			Image i = (Image)v;
			RectF f = get( i, "frame" );
			if (i.texture == null || f == null) return;
			int w = i.texture.width, h = i.texture.height;
			int x = Math.round( f.left * w ), y = Math.round( f.top * h );
			see( "image " + path( i.texture ) + " " + x + "," + y + " " + (Math.round( f.right * w ) - x) + "x" + (Math.round( f.bottom * h ) - y) + "\t" + n + " in " + in );
			return;
		}
		see( "other " + n + " in " + in );
	}

	private static void see( String s ) {
		seen.merge( s, 1, Integer::sum );
	}

	// *** situations ***

	static int centre = -1;
	static final int R = 6;
	private static Level arenaOf;

	static String arena() {
		return centre + " " + Dungeon.level.width();
	}

	static void refreshMap() {
		Dungeon.level.buildFlagMaps();
		Dungeon.level.cleanWalls();
		GameScene.updateMap();
		Dungeon.observe();
	}

	static void place( int cell ) {
		Hero h = Dungeon.hero;
		h.pos = cell;
		h.sprite.interruptMotion();
		h.sprite.place( cell );
		h.curAction = null;
		Dungeon.level.occupyCell( h );
		Dungeon.observe();
		GameScene.updateFog();
	}

	/** an empty room with nothing but the hero, who has all that he needs to use anything */
	static void reset( int lvl ) throws Exception {
		Hero h = Dungeon.hero;
		Level l = Dungeon.level;
		for (Gizmo g : members( Game.scene() )) if (g instanceof Window) ((Window)g).hide();
		if (pane() != null && pane().isSelecting()) { set( pane(), "selector", null ); pane().updateInventory(); }
		GameScene.cancelCellSelector();
		GameScene.ready();

		for (Mob m : l.mobs.toArray( new Mob[0] )) {
			m.destroy();
			l.mobs.remove( m );
			if (m.sprite != null) m.sprite.killAndErase();
		}
		for (Heap x : new ArrayList<>( l.heaps.valueList() )) x.destroy();
		for (com.shatteredpixel.shatteredpixeldungeon.actors.blobs.Blob x : new ArrayList<>( l.blobs.values() )) x.fullyClear();
		for (Integer x : new ArrayList<>( new java.util.HashSet<>( toList( l.plants.keyArray() ) ) )) l.uproot( x );
		for (Integer x : toList( l.traps.keyArray() )) l.traps.remove( x );

		h.belongings.lostInventory( false );
		for (Buff b : new ArrayList<>( h.buffs() )) {
			if (b instanceof Hunger || b instanceof Regeneration) continue;
			b.detach();
		}
		h.belongings.weapon = null;
		h.belongings.secondWep = null;
		h.belongings.armor = null;
		h.belongings.artifact = null;
		h.belongings.misc = null;
		h.belongings.ring = null;
		h.belongings.backpack.items.clear();
		Dungeon.quickslot.reset();
		h.lvl = lvl;
		h.exp = 0;
		h.STR = 30;
		h.updateHT( true );
		h.HT = Math.max( h.HT, 400 );
		h.HP = h.HT / 2;
		h.paralysed = 0;
		h.invisible = 0;
		h.resting = false;
		h.flying = false;
		h.curAction = null;
		h.lastAction = null;
		Dungeon.gold = 5000;
		Dungeon.energy = 100;
		for (Bag b : new Bag[]{ new VelvetPouch(), new ScrollHolder(), new PotionBandolier(), new MagicalHolster() }) h.belongings.backpack.items.add( b );
		InventoryPane.lastBag = h.belongings.backpack;

		if (arenaOf != l) {
			arenaOf = l;
			centre = -1;
			int w = l.width();
			for (int y = R + 2; y < l.height() - R - 2 && centre == -1; y++) {
				for (int x = R + 2; x < w - R - 2 && centre == -1; x++) {
					boolean free = true;
					for (int i = -R - 1; i <= R + 1 && free; i++) for (int j = -R - 1; j <= R + 1 && free; j++) if (l.getTransition( x + i + (y + j) * w ) != null) free = false;
					if (free) centre = x + y * w;
				}
			}
			if (centre == -1) throw new IllegalStateException( "no space for the arena" );
		}
		int w = l.width();
		for (int i = -R; i <= R; i++) for (int j = -R; j <= R; j++) {
			int cell = centre + i + j * w;
			Level.set( cell, Math.abs( i ) == R || Math.abs( j ) == R ? Terrain.WALL : Terrain.EMPTY, l );
			l.visited[cell] = true;
		}
		refreshMap();
		place( centre );
		if (h.sprite instanceof com.shatteredpixel.shatteredpixeldungeon.sprites.HeroSprite) ((com.shatteredpixel.shatteredpixeldungeon.sprites.HeroSprite)h.sprite).updateArmor();
		h.sprite.idle();
		Item.updateQuickslot();
		InventoryPane.refresh();
	}

	static List<Integer> toList( int[] a ) {
		ArrayList<Integer> l = new ArrayList<>();
		for (int i : a) l.add( i );
		return l;
	}

	static Item make( String cls, int quantity, boolean known, String how ) throws Exception {
		Class<?> k = find( cls );
		Item item;
		if (cls.equals( "MagesStaff" )) {
			item = new MagesStaff( new com.shatteredpixel.shatteredpixeldungeon.items.wands.WandOfMagicMissile() );
		} else {
			java.lang.reflect.Constructor<?> con = k.getDeclaredConstructor();
			con.setAccessible( true );
			item = (Item)con.newInstance();
		}
		if (item.stackable) item.quantity( quantity );
		item.cursed = false;
		if (known) item.identify( false );
		else {
			//what was used before is known for the rest of a game
			for (Class<?> h : new Class<?>[]{ com.shatteredpixel.shatteredpixeldungeon.items.scrolls.Scroll.class, com.shatteredpixel.shatteredpixeldungeon.items.potions.Potion.class, Ring.class }) {
				if (h.isInstance( item )) ((java.util.Set<?>)get( getStatic( h, "handler" ), "known" )).remove( k );
			}
		}
		if (item instanceof Wand) {
			item.level( 3 );
			((Wand)item).updateLevel();
			((Wand)item).curCharges = ((Wand)item).maxCharges;
		}
		if (item instanceof MagesStaff) { ((MagesStaff)item).level( 3 ); ((MagesStaff)item).updateWand( true ); }
		if (item instanceof Artifact) {
			Artifact a = (Artifact)item;
			int cap = getInt( a, "levelCap" );
			if (cap > 0) for (int i = 0; i < Math.max( 1, cap / 2 ); i++) a.upgrade();
			set( a, "charge", Math.max( getInt( a, "charge" ), getInt( a, "chargeCap" ) ) );
		}
		if (item instanceof ClassArmor) ((ClassArmor)item).charge = 100;
		return item;
	}

	static int getInt( Object o, String name ) {
		try { return field( o.getClass(), name ).getInt( o ); } catch (IllegalAccessException e) { throw new RuntimeException( e ); }
	}

	/** how: "", or "equip" */
	static String give( String cls, int quantity, boolean known, String how ) throws Exception {
		Item item = make( cls, quantity, known, how );
		Hero h = Dungeon.hero;
		if (how.contains( "equip" ) && item instanceof EquipableItem) {
			if (item instanceof Armor) h.belongings.armor = (Armor)item;
			else if (item instanceof Artifact) h.belongings.artifact = (Artifact)item;
			else if (item instanceof Ring) h.belongings.ring = (Ring)item;
			else if (item instanceof com.shatteredpixel.shatteredpixeldungeon.items.KindOfWeapon) h.belongings.weapon = (com.shatteredpixel.shatteredpixeldungeon.items.KindOfWeapon)item;
			((EquipableItem)item).activate( h );
		} else if (!item.collect()) {
			h.belongings.backpack.items.add( item );
		}
		if (item instanceof MeleeWeapon) {
			MeleeWeapon.Charger ch = Buff.affect( h, MeleeWeapon.Charger.class );
			ch.charges = ch.chargeCap();
		}
		Item.updateQuickslot();
		InventoryPane.refresh();
		return item.getClass().getSimpleName() + " " + item.name();
	}

	static String hero( String cls, String sub, String ability, int points ) throws Exception {
		Hero h = Dungeon.hero;
		h.heroClass = com.shatteredpixel.shatteredpixeldungeon.actors.hero.HeroClass.valueOf( cls );
		h.subClass = sub.equals( "-" ) ? HeroSubClass.NONE : HeroSubClass.valueOf( sub );
		h.armorAbility = ability.equals( "-" ) ? null : (ArmorAbility)find( ability ).getDeclaredConstructor().newInstance();
		h.talents.clear();
		Talent.initClassTalents( h );
		if (h.subClass != HeroSubClass.NONE) Talent.initSubclassTalents( h );
		if (h.armorAbility != null) Talent.initArmorTalents( h );
		for (LinkedHashMap<Talent, Integer> tier : h.talents) for (Talent t : tier.keySet()) tier.put( t, Math.min( points, t.maxPoints() ) );
		return "";
	}

	static String mob( String cls, int cell, String state ) throws Exception {
		Mob m = (Mob)find( cls ).getDeclaredConstructor().newInstance();
		m.pos = cell;
		GameScene.add( m );
		if (!state.equals( "ASIS" )) {
			m.HT = m.HP = 500;
			if (state.equals( "PASSIVE" )) m.state = m.PASSIVE;
			if (state.equals( "HUNTING" )) m.state = m.HUNTING;
		}
		Dungeon.observe();
		Dungeon.hero.checkVisibleMobs();
		return Integer.toString( m.id() );
	}
}
