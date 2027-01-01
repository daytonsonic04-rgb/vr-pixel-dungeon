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

import java.awt.image.BufferedImage;
import java.nio.ByteBuffer;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.TreeMap;

import static com.shatteredpixel.shatteredpixeldungeon.quest.desktop.Failure.unless;

/**
 * What a client knows. It takes nothing on trust: every message has to be used up to its last byte, refer only to what
 * was announced, and stay in range.
 */
class World {

	static class Texture { String path; int w, h; byte[] rgba; }
	static class Custom { int layer, tex, x, y, w, h; String cls; short[] data; }

	static class Visual {
		int id, cls, layer, flags, owner, tex, fx, fy, fw, fh, mul, add, rgb;
		float x, y, w, h, angle, z;
		String text;
		float[] vertices;
		int[] colours;
	}

	static class Char {
		int id, kind, cell, tex, fx, fy, fw, fh, flags, anim, mul, add, hp, ht, shield, states;
		float x, y, w, h, lift;
		boolean additive;
		String cls;
	}

	static class Heap { int cell, type, visual, count; String title; }
	/** an enemy in view, or what passes for a chest; of a way, kind is where it leads */
	static class Sight { int id, cell, bits, tex, fx, fy, fw, fh, kind; String name; }
	static class Trap { int cell, color, shape; boolean active; String name; }
	static class Plant { int cell, image; String cls; }
	static class Region {
		int kind, id, x, y, w, h;
		String cls;
		@Override public String toString() { return cls + "(" + kind + ")@" + x + "," + y + " " + w + "x" + h; }
	}
	static class Slot { boolean has, usable; int tex, qty; String name, status, level; int statusColor, levelColor, icon; }
	static class Event { String name; int a, b; String s; }

	final int[] counts = new int[256];

	String version = "";
	boolean debug;
	String scene = "";
	boolean inGame;
	int ticks;
	boolean betweenTicks;
	double time;

	final Map<Integer, Texture> textures = new HashMap<>();

	int levelSerial, depth, branch, region, w, h, feeling, viewDistance, entrance, exit;
	String levelClass, tilesTex, waterTex;
	byte[] terrain, vis, variance;
	/** raised: (wall + 1) | (raised terrain + 1) << 9, feature: (feature + 1) | occlusion << 9, both -1 where nothing is known */
	short[] base, raised, feature;
	int[] fog;
	boolean cellsReceived;
	final Map<Integer, Custom> customs = new TreeMap<>();
	Map<Integer, Visual> visuals = new HashMap<>();
	Map<Integer, Char> chars = new HashMap<>();
	private final Map<Integer, String> classes = new HashMap<>();
	List<Heap> heaps = new ArrayList<>();
	List<Sight> sights = new ArrayList<>(), ways = new ArrayList<>();
	List<Trap> traps = new ArrayList<>();
	List<Plant> plants = new ArrayList<>();

	int hp, ht, shield, lvl, exp, maxExp, str, gold, energy, statDepth, cell, heroClass, light, attackTarget;
	boolean ready, resting;
	float hunger;
	final Slot[] equipment = new Slot[4];
	Slot[] slots = new Slot[0];
	List<String> buffs = new ArrayList<>();

	List<Region> regions = new ArrayList<>();
	int surfaceW, surfaceH;
	int[] surface;
	final HashSet<String> sounds = new HashSet<>();
	int soundCount;
	String music = "";
	final List<Event> events = new ArrayList<>();
	final List<String> debugAnswers = new ArrayList<>();
	final List<String> log = new ArrayList<>();
	boolean textActive, textMultiline;
	String text = "";
	int textMax;
	boolean targeting;
	String prompt = "";

	//kinds of things that came by, to see what was covered
	final HashSet<String> seenVisuals = new HashSet<>();

	private ByteBuffer in;

	private int u8() { return in.get() & 0xFF; }
	private int u16() { return in.getShort() & 0xFFFF; }
	private int i16() { return in.getShort(); }
	private int i32() { return in.getInt(); }

	private float f32() {
		float f = in.getFloat();
		unless( !Float.isNaN( f ) && !Float.isInfinite( f ), "a number that is none" );
		return f;
	}

	private boolean bool() {
		int b = u8();
		unless( b < 2, "a bool of " + b );
		return b == 1;
	}

	private String str() {
		byte[] b = new byte[u16()];
		in.get( b );
		return new String( b, StandardCharsets.UTF_8 );
	}

	String summary() {
		return "scene " + scene + ", depth " + depth + ", cell " + cell + ", ready " + ready + ", regions " + regions + ", last frame " + lastFrame + ", ticks " + ticks
				+ ", events " + lastEvents() + ", log " + log.subList( Math.max( 0, log.size() - 3 ), log.size() );
	}

	private String lastEvents() {
		StringBuilder s = new StringBuilder();
		for (Event e : events.subList( Math.max( 0, events.size() - 5 ), events.size() )) s.append( e.name ).append( '(' ).append( e.s ).append( ") " );
		return s.toString();
	}

	Region region( int kind ) {
		Region found = null;
		for (Region r : regions) if (r.kind == kind) found = r;
		return found;
	}

	Region topWindow() {
		return region( 7 );
	}

	Char hero() {
		for (Char c : chars.values()) if (c.kind == 0) return c;
		return null;
	}

	boolean known( int c ) {
		return (vis[c] & 7) != 0;
	}

	int events( String name ) {
		int n = 0;
		for (Event e : events) if (e.name.equals( name )) n++;
		return n;
	}

	private void texture( int id, String user ) {
		unless( id == -1 || textures.containsKey( id ), user + " has the unknown texture " + id );
	}

	void message( int type, ByteBuffer data ) {
		in = data;
		counts[type]++;
		betweenTicks = false;
		unless( type == 1 || !version.isEmpty(), "message " + type + " before HelloAck" );
		try {
			decode( type );
		} catch (java.nio.BufferUnderflowException e) {
			throw new Failure( "message " + type + " is too short" );
		}
		unless( !in.hasRemaining(), "message " + type + " has " + in.remaining() + " bytes too many" );
	}

	private void decode( int type ) {
		switch (type) {
			case 1:
				unless( u16() == 1, "protocol version" );
				version = str();
				debug = bool();
				break;
			case 2:
				scene = str();
				inGame = bool();
				bool();
				break;
			case 3: texture(); break;
			case 4: unless( textures.remove( i32() ) != null, "TextureGone of an unknown one" ); break;
			case 5: level(); break;
			case 6: cells(); break;
			case 7: custom(); break;
			case 8: visuals(); break;
			case 9: chars(); break;
			case 10: heaps(); break;
			case 11: traps(); break;
			case 12: plants(); break;
			case 13: player(); break;
			case 14: regions(); break;
			case 15: uiFrame(); break;
			case 16: {
				String asset = str();
				unless( asset.startsWith( "sounds/" ), "sound " + asset );
				sounds.add( asset );
				soundCount++;
				float volume = f32(), pitch = f32(), pan = f32();
				unless( volume > 0 && volume <= 10 && pitch > 0 && pitch < 10 && Math.abs( pan ) <= 1, "sound " + volume + " " + pitch + " " + pan );
				i32();
				break;
			}
			case 17: {
				int op = u8();
				String asset = str();
				bool();
				f32();
				if (op == 0) {
					unless( asset.startsWith( "music/" ), "music " + asset );
					music = asset;
				}
				if (op == 1) music = "";
				unless( op <= 4, "music op " + op );
				break;
			}
			case 18: {
				Event e = new Event();
				e.name = str();
				e.a = i32();
				e.b = i32();
				e.s = str();
				events.add( e );
				if (e.name.equals( "debug" )) debugAnswers.add( e.a + " " + e.s );
				break;
			}
			case 19:
				textActive = bool();
				textMultiline = bool();
				text = str();
				textMax = u16();
				break;
			case 20:
				targeting = bool();
				prompt = str();
				i32();
				break;
			case 21:
				log.add( str() );
				unless( i32() >>> 24 == 0xFF, "a log line that cannot be seen" );
				break;
			case 22: {
				int t = i32();
				unless( ticks == 0 || t == lastTick + 1, "tick " + t + " after " + lastTick );
				lastTick = t;
				time += f32();
				ticks++;
				betweenTicks = true;
				break;
			}
			case 23: {
				for (int n = u16(); n > 0; n--) {
					int id = i32();
					Char c = chars.get( id );
					unless( c != null, "CharExtra for nobody" );
					c.lift = f32();
					c.additive = u8() == 1;
				}
				break;
			}
			case 24: {
				aim = u8();
				unless( aim <= 4, "aim " + aim );
				choosingItem = bool();
				amuletHeld = bool();
				attackable.clear();
				for (int n = u16(); n > 0; n--) attackable.add( i32() );
				hints++;
				break;
			}
			case 25: sights = sights( false ); break;
			case 26: ways = sights( true ); break;
			default:
				throw new Failure( "unknown message " + type );
		}
	}

	private int lastTick;

	int aim, hints;
	boolean choosingItem, amuletHeld;
	final java.util.Set<Integer> attackable = new java.util.HashSet<>();

	private void texture() {
		int id = i32();
		Texture t = new Texture();
		int kind = u8();
		if (kind == 0) {
			t.path = str();
			t.w = u16();
			t.h = u16();
			unless( World.class.getResource( "/" + t.path ) != null, "no asset " + t.path );
		} else {
			unless( kind == 1, "texture kind " + kind );
			t.w = u16();
			t.h = u16();
			t.rgba = new byte[t.w * t.h * 4];
			in.get( t.rgba );
		}
		unless( t.w > 0 && t.h > 0, "an empty texture" );
		textures.put( id, t );
	}

	private void level() {
		int serial = i32();
		unless( serial > 0, "level serial " + serial );
		levelSerial = serial;
		depth = i32();
		branch = i32();
		region = u8();
		levelClass = str();
		w = u16();
		h = u16();
		tilesTex = str();
		waterTex = str();
		feeling = u8();
		viewDistance = i32();
		entrance = i32();
		exit = i32();
		unless( region <= 5 && w > 0 && h > 0 && entrance >= -1 && entrance < w * h && exit >= -1 && exit < w * h, "level data" );
		unless( World.class.getResource( "/" + tilesTex ) != null && World.class.getResource( "/" + waterTex ) != null, "level textures" );
		int n = w * h;
		terrain = new byte[n];
		vis = new byte[n];
		variance = new byte[n];
		base = new short[n];
		raised = new short[n];
		feature = new short[n];
		fog = new int[n];
		cellsReceived = false;
		customs.clear();
		visuals = new HashMap<>();
		chars = new HashMap<>();
		heaps = new ArrayList<>();
		traps = new ArrayList<>();
		plants = new ArrayList<>();
		sights = new ArrayList<>();
		ways = new ArrayList<>();
	}

	private void cells() {
		int n = i32();
		unless( n > 0 && n <= w * h, "a count of cells of " + n );
		unless( cellsReceived || n == w * h, "the first cells after a level are not all of them" );
		cellsReceived = true;
		for (; n > 0; n--) {
			int c = i32();
			terrain[c] = in.get();
			vis[c] = in.get();
			variance[c] = in.get();
			base[c] = in.getShort();
			raised[c] = in.getShort();
			feature[c] = in.getShort();
			fog[c] = i32();
		}
	}

	private void custom() {
		int op = u8(), id = i32();
		if (op == 2) {
			customs.clear();
		} else if (op == 1) {
			unless( customs.remove( id ) != null, "unknown custom tiles are removed" );
		} else {
			Custom c = new Custom();
			c.layer = u8();
			c.cls = str();
			c.tex = i32();
			c.x = i16();
			c.y = i16();
			c.w = u16();
			c.h = u16();
			c.data = new short[c.w * c.h];
			for (int i = 0; i < c.data.length; i++) c.data[i] = in.getShort();
			unless( c.layer < 3 && !c.cls.isEmpty(), "custom tiles " + c.cls + " on layer " + c.layer );
			texture( c.tex, c.cls );
			customs.put( id, c );
		}
	}

	private void frame( int tex, int fx, int fy, int fw, int fh, String user ) {
		texture( tex, user );
		if (tex == -1) return;
		Texture t = textures.get( tex );
		unless( fw > 0 && fh > 0 && fx >= 0 && fy >= 0 && fx + fw <= t.w && fy + fh <= t.h,
				user + " shows " + fx + "," + fy + " " + fw + "x" + fh + " of " + t.path + " " + t.w + "x" + t.h );
	}

	private void visuals() {
		Map<Integer, Visual> all = new HashMap<>();
		for (int n = u16(); n > 0; n--) {
			Visual v = new Visual();
			v.id = i32();
			v.cls = u8();
			v.layer = u8();
			v.flags = u8();
			v.owner = i32();
			v.tex = i32();
			v.fx = i16();
			v.fy = i16();
			v.fw = i16();
			v.fh = i16();
			v.x = f32();
			v.y = f32();
			v.w = f32();
			v.h = f32();
			v.angle = f32();
			v.mul = i32();
			v.add = i32();
			v.z = in.getFloat();
			unless( v.cls < 4 && v.layer < 16 && v.flags < 16, "visual " + v.cls + " " + v.layer + " " + v.flags );
			if (v.cls == 2) {
				v.text = str();
				v.rgb = i32();
				unless( !v.text.isEmpty(), "an empty text" );
			} else if (v.cls == 3) {
				int c = u8();
				unless( c >= 3, "a polygon of " + c );
				v.vertices = new float[c * 2];
				v.colours = new int[c];
				for (int i = 0; i < c; i++) {
					v.vertices[i * 2] = f32();
					v.vertices[i * 2 + 1] = f32();
					v.colours[i] = i32();
				}
			} else {
				unless( v.tex != -1, "a visual without a picture on layer " + v.layer );
				frame( v.tex, v.fx, v.fy, v.fw, v.fh, "a visual on layer " + v.layer );
			}
			unless( all.put( v.id, v ) == null, "visual " + v.id + " twice" );
			String name = v.tex == -1 ? "" : textures.get( v.tex ).path;
			seenVisuals.add( v.layer + ":" + v.cls + ":" + (name == null ? "raw" : name) );
		}
		visuals = all;
	}

	private void chars() {
		Map<Integer, Char> all = new HashMap<>();
		int heroes = 0;
		for (int n = u16(); n > 0; n--) {
			Char c = new Char();
			c.id = i32();
			int cls = i32();
			if (bool()) classes.put( cls, str() );
			c.cls = classes.get( cls );
			unless( c.cls != null && !c.cls.isEmpty(), "class " + cls + " has no name" );
			c.kind = u8();
			c.cell = i32();
			c.tex = i32();
			c.fx = i16();
			c.fy = i16();
			c.fw = i16();
			c.fh = i16();
			c.x = f32();
			c.y = f32();
			c.w = f32();
			c.h = f32();
			c.flags = u8();
			c.anim = u8();
			c.mul = i32();
			c.add = i32();
			c.hp = i32();
			c.ht = i32();
			c.shield = i32();
			c.states = i32();
			unless( c.kind < 4 && c.anim < 7 && c.cell >= 0 && c.cell < w * h, c.cls + " " + c.kind + " " + c.anim + " " + c.cell );
			unless( c.tex != -1, c.cls + " has no picture" );
			frame( c.tex, c.fx, c.fy, c.fw, c.fh, c.cls );
			unless( all.put( c.id, c ) == null, "char " + c.id + " twice" );
			if (c.kind == 0) heroes++;
		}
		unless( heroes <= 1, heroes + " heroes" );
		chars = all;
	}

	private void heaps() {
		heaps = new ArrayList<>();
		for (int n = u16(); n > 0; n--) {
			Heap x = new Heap();
			x.cell = i32();
			x.type = u8();
			x.visual = i32();
			x.count = u8();
			x.title = str();
			heaps.add( x );
		}
	}

	private List<Sight> sights( boolean way ) {
		List<Sight> all = new ArrayList<>();
		HashSet<Integer> ids = new HashSet<>();
		for (int n = way ? u8() : u16(); n > 0; n--) {
			Sight x = new Sight();
			if (!way) x.id = i32();
			x.cell = i32();
			if (way) x.kind = u8(); else x.bits = u8();
			x.tex = i32();
			x.fx = i16();
			x.fy = i16();
			x.fw = i16();
			x.fh = i16();
			x.name = str();
			String who = (way ? "the way " : "the sight of ") + x.name;
			unless( x.cell >= 0 && x.cell < w * h && known( x.cell ), who + " at the unknown cell " + x.cell );
			unless( x.tex != -1 && !x.name.isEmpty(), who + " has no picture or name" );
			frame( x.tex, x.fx, x.fy, x.fw, x.fh, who );
			unless( ids.add( way ? x.cell : x.id ), who + " twice" );
			//a chest that is none sees nobody, or that would give it away
			unless( x.kind <= 2 && (x.bits == 4 || x.bits < 16 && (x.bits & 4) == 0 || x.bits == 16 || x.bits == 24), who + " is a " + x.kind + " with " + x.bits );
			if (way) unless( textures.get( x.tex ).path.equals( tilesTex ), who + " is shown by " + textures.get( x.tex ).path );
			all.add( x );
		}
		return all;
	}

	private void traps() {
		traps = new ArrayList<>();
		for (int n = u16(); n > 0; n--) {
			Trap x = new Trap();
			x.cell = i32();
			x.color = u8();
			x.shape = u8();
			x.active = bool();
			x.name = str();
			traps.add( x );
		}
	}

	private void plants() {
		plants = new ArrayList<>();
		for (int n = u16(); n > 0; n--) {
			Plant x = new Plant();
			x.cell = i32();
			x.image = i32();
			x.cls = str();
			plants.add( x );
		}
	}

	private Slot slot( boolean quick ) {
		Slot s = new Slot();
		s.has = bool();
		s.tex = i32();
		int fx = i16(), fy = i16(), fw = i16(), fh = i16();
		if (s.tex != -1) frame( s.tex, fx, fy, fw, fh, "an item" );
		unless( !s.has || s.tex != -1, "an item without a picture" );
		if (quick) {
			s.qty = i32();
			s.usable = bool();
			s.status = str();
			s.statusColor = i32();
			s.level = str();
			s.levelColor = i32();
			s.icon = i32();
			int ix = i16(), iy = i16(), iw = i16(), ih = i16();
			if (s.icon != -1) frame( s.icon, ix, iy, iw, ih, "the small picture of an item" );
		}
		s.name = str();
		unless( s.has == !s.name.isEmpty(), "an item named '" + s.name + "'" );
		return s;
	}

	private void player() {
		hp = i32();
		ht = i32();
		shield = i32();
		lvl = i32();
		exp = i32();
		maxExp = i32();
		str = i32();
		gold = i32();
		energy = i32();
		statDepth = i32();
		cell = i32();
		ready = bool();
		resting = bool();
		heroClass = u8();
		hunger = f32();
		light = i32();
		for (int i = 0; i < 4; i++) equipment[i] = slot( false );
		slots = new Slot[u8()];
		for (int i = 0; i < slots.length; i++) slots[i] = slot( true );
		buffs = new ArrayList<>();
		for (int n = u8(); n > 0; n--) {
			i16();
			i32();
			f32();
			buffs.add( str() );
		}
		attackTarget = i32();
		unless( ht > 0 && hunger >= 0 && hunger <= 1 && lvl >= 1, "player " + hp + "/" + ht + " " + hunger + " " + lvl );
	}

	private void regions() {
		regions = new ArrayList<>();
		HashSet<Integer> ids = new HashSet<>();
		for (int n = u8(); n > 0; n--) {
			Region r = new Region();
			r.kind = u8();
			r.id = i32();
			r.x = i16();
			r.y = i16();
			r.w = i16();
			r.h = i16();
			r.cls = str();
			unless( r.kind < 12 && r.x >= 0 && r.y >= 0 && r.w > 0 && r.h > 0, "region " + r );
			unless( ids.add( r.id ), "region " + r.id + " twice" );
			regions.add( r );
		}
	}

	int uiFrames, uiBytes;
	String lastFrame = "";

	private void uiFrame() {
		int before = in.remaining();
		int sw = u16(), sh = u16(), x = u16(), y = u16(), fw = u16(), fh = u16(), enc = u8(), size = i32();
		unless( fw > 0 && fh > 0 && x + fw <= sw && y + fh <= sh && size == fw * fh * 4, "UI frame " + x + "," + y + " " + fw + "x" + fh );
		if (sw != surfaceW || sh != surfaceH || surface == null) {
			surfaceW = sw;
			surfaceH = sh;
			surface = new int[sw * sh];
			unless( x == 0 && y == 0 && fw == sw && fh == sh, "the first frame is not the whole surface" );
		}
		byte[] raw = new byte[size];
		if (enc == 0) in.get( raw );
		else {
			unless( enc == 1, "encoding " + enc );
			unpack( raw );
		}
		int at = 0;
		for (int r = y; r < y + fh; r++) {
			for (int c = x; c < x + fw; c++) {
				int red = raw[at++] & 255, green = raw[at++] & 255, blue = raw[at++] & 255, alpha = raw[at++] & 255;
				surface[r * sw + c] = alpha << 24 | red << 16 | green << 8 | blue;
			}
		}
		uiFrames++;
		lastFrame = x + "," + y + " " + fw + "x" + fh;
		uiBytes += before;
	}

	/** an LZ4 block, by the book */
	private void unpack( byte[] out ) {
		int o = 0;
		while (true) {
			int token = u8();
			int n = token >> 4;
			if (n == 15) for (int b = 255; b == 255; n += b) b = u8();
			in.get( out, o, n );
			o += n;
			if (!in.hasRemaining()) break;
			int offset = u16();
			unless( offset > 0 && offset <= o, "LZ4 offset " + offset );
			n = (token & 15);
			if (n == 15) for (int b = 255; b == 255; n += b) b = u8();
			n += 4;
			for (; n > 0; n--, o++) out[o] = out[o - offset];
		}
		unless( o == out.length, "LZ4 gave " + o + " bytes for " + out.length );
	}

	/** the surface over a background, or as it is with its transparency */
	BufferedImage picture( Integer background ) {
		BufferedImage i = new BufferedImage( surfaceW, surfaceH, background == null ? BufferedImage.TYPE_INT_ARGB_PRE : BufferedImage.TYPE_INT_RGB );
		int[] px = surface.clone();
		if (background != null) {
			for (int k = 0; k < px.length; k++) {
				int p = px[k], a = 255 - (p >>> 24);
				int rgb = 0;
				for (int s = 0; s <= 16; s += 8) {
					rgb |= Math.min( 255, (p >> s & 255) + (background >> s & 255) * a / 255 ) << s;
				}
				px[k] = rgb;
			}
		}
		i.getRaster().setDataElements( 0, 0, surfaceW, surfaceH, px );
		return i;
	}
}
