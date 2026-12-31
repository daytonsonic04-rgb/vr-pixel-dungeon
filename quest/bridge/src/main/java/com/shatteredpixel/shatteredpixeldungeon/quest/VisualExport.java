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
import com.shatteredpixel.shatteredpixeldungeon.actors.Char;
import com.shatteredpixel.shatteredpixeldungeon.actors.hero.Hero;
import com.shatteredpixel.shatteredpixeldungeon.actors.mobs.Mimic;
import com.shatteredpixel.shatteredpixeldungeon.effects.Beam;
import com.shatteredpixel.shatteredpixeldungeon.effects.CircleArc;
import com.shatteredpixel.shatteredpixeldungeon.effects.Flare;
import com.shatteredpixel.shatteredpixeldungeon.effects.Lightning;
import com.shatteredpixel.shatteredpixeldungeon.effects.QuestEffects;
import com.shatteredpixel.shatteredpixeldungeon.levels.Level;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.sprites.CharSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.ItemSprite;
import com.shatteredpixel.shatteredpixeldungeon.sprites.QuestSprites;
import com.shatteredpixel.shatteredpixeldungeon.ui.CharHealthIndicator;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.shatteredpixel.shatteredpixeldungeon.ui.RenderedTextBlock;
import com.shatteredpixel.shatteredpixeldungeon.ui.TargetHealthIndicator;
import com.watabou.noosa.BitmapText;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.Image;
import com.watabou.noosa.PseudoPixel;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.RenderedText;
import com.watabou.noosa.SkinnedBlock;
import com.watabou.noosa.Tilemap;
import com.watabou.noosa.Visual;
import com.watabou.noosa.particles.Emitter;
import com.watabou.noosa.particles.QuestParticles;
import com.watabou.utils.RectF;

import java.util.HashMap;

/** Goes through all that the game draws in its world, and writes the Visuals, Chars and CharExtra messages. */
class VisualExport {

	//layers of the protocol
	private static final int RIPPLE = 0, LEVEL_VISUAL = 1, FLOOR_EMITTER = 2, HEAP = 3, MOB = 4, EMITTER = 5, EFFECT = 6,
			GAS = 7, SPELL = 8, OVER_FOG = 9, CHECKED_CELL = 10, TARGETED_CELL = 11, STATUS = 12, HEALTH = 13,
			EMOICON = 14, LEVEL_WALL_VISUAL = 15;

	private static final int IMAGE = 0, PARTICLE = 1, TEXT = 2, POLYGON = 3;
	private static final int ADDITIVE = 1, FLIP_H = 2, FLIP_V = 4, FOLLOWS = 8;

	private static final int MAX = 0xFFFF;

	private final Textures textures;
	final Ids ids = new Ids( 1 );

	private final HashMap<String, Integer> classIds = new HashMap<>();
	private final HashMap<Class<?>, String> classNames = new HashMap<>();
	private boolean[] classSent = new boolean[64];

	private final Out visuals = new Out( 1 << 16 );
	private final Out chars = new Out( 1 << 13 );
	private final Out extra = new Out( 256 );
	private int count, charCount, extraCount;

	private int[] fog;
	private int mapW, mapH;

	VisualExport( Textures textures ) {
		this.textures = textures;
	}

	void clientChanged() {
		classSent = new boolean[classSent.length];
	}

	/** fog has the colour of every cell */
	void export( QuestScenes.Parts p, Level level, int[] fog, Out out ) {
		this.fog = fog;
		mapW = level.width();
		mapH = level.height();

		visuals.clear();
		visuals.begin( Msg.VISUALS ).i16( 0 );
		count = 0;
		chars.clear();
		chars.begin( Msg.CHARS ).i16( 0 );
		charCount = 0;
		extra.clear();
		extra.begin( Msg.CHAR_EXTRA ).i16( 0 );
		extraCount = 0;

		//the order is that in which the game draws them
		Camera main = Camera.main;
		synchronized (p.scene) {
			for (int i = 0; i < p.scene.length; i++) {
				Gizmo g = QuestNoosa.member( p.scene, i );
				if (g == null || !g.exists || !g.visible) continue;
				int layer = layer( p, g );
				if (g == p.terrain) {
					terrain( p );
				} else if (layer >= 0) {
					if (g.camera() == main) walk( (Group)g, layer, false, null );
				} else if (!(g instanceof Tilemap) && g.camera() == main) {
					//some effects are put into the scene itself
					if (g instanceof TargetHealthIndicator) {
						Char target = ((TargetHealthIndicator)g).target();
						walk( (Group)g, HEALTH, false, target == null ? null : target.sprite );
					} else if (g instanceof Group) {
						group( (Group)g, OVER_FOG, false, null );
					} else if (g instanceof Visual && !(g instanceof com.shatteredpixel.shatteredpixeldungeon.tiles.FogOfWar)) {
						visual( (Visual)g, OVER_FOG, false, null );
					}
				}
			}
		}
		ids.endRound();

		visuals.setI16( visuals.payload(), count );
		visuals.end();
		chars.setI16( chars.payload(), charCount );
		chars.end();
		extra.setI16( extra.payload(), extraCount );
		extra.end();

		out.bytes( visuals.data, 0, visuals.size );
		out.bytes( chars.data, 0, chars.size );
		out.bytes( extra.data, 0, extra.size );
	}

	private static int layer( QuestScenes.Parts p, Gizmo g ) {
		if (g == p.levelVisuals) return LEVEL_VISUAL;
		if (g == p.floorEmitters) return FLOOR_EMITTER;
		if (g == p.heaps) return HEAP;
		if (g == p.mobs) return MOB;
		if (g == p.levelWallVisuals) return LEVEL_WALL_VISUAL;
		if (g == p.emitters) return EMITTER;
		if (g == p.effects) return EFFECT;
		if (g == p.gases) return GAS;
		if (g == p.spells) return SPELL;
		if (g == p.overFogEffects) return OVER_FOG;
		if (g == p.checkedCells) return CHECKED_CELL;
		if (g == p.targetedCells) return TARGETED_CELL;
		if (g == p.statuses) return STATUS;
		if (g == p.healthIndicators) return HEALTH;
		if (g == p.emoicons) return EMOICON;
		return -1;
	}

	/** tiles fading over to a new look, growing plants, and custom tiles that are partly transparent */
	private void terrain( QuestScenes.Parts p ) {
		synchronized (p.terrain) {
			for (int i = 0; i < p.terrain.length; i++) {
				Gizmo g = QuestNoosa.member( p.terrain, i );
				if (g == null || !g.exists || !g.visible) continue;
				if (g == p.ripples) {
					walk( p.ripples, RIPPLE, false, null );
				} else if (g == p.customTiles || g == p.customTerrain) {
					fading( (Group)g, LEVEL_VISUAL );
				} else if (g instanceof Image && !(g instanceof SkinnedBlock)) {
					visual( (Visual)g, LEVEL_VISUAL, false, null );
				}
			}
		}
		fading( p.customWalls, LEVEL_WALL_VISUAL );
	}

	/** the CustomTiles message has no transparency, so such a map is taken apart */
	private void fading( Group maps, int layer ) {
		synchronized (maps) {
			for (int i = 0; i < maps.length; i++) {
				Gizmo g = QuestNoosa.member( maps, i );
				if (!(g instanceof Tilemap) || !g.exists || !g.visible) continue;
				Tilemap t = (Tilemap)g;
				if (!fading( t )) continue;
				int[] data = QuestNoosa.data( t );
				int cols = QuestNoosa.columns( t );
				int first = ids.get( t, data.length );
				int tex = textures.id( QuestNoosa.texture( t ) );
				for (int c = 0; c < data.length && count < MAX; c++) {
					RectF f = data[c] < 0 ? null : QuestNoosa.tile( t, data[c] );
					if (f == null) continue;
					float x = t.x + (c % cols) * 16 + 8, y = t.y + (c / cols) * 16 + 8;
					if (unseen( x, y )) continue;
					count++;
					visuals.i32( first + c ).u8( IMAGE ).u8( layer ).u8( 0 ).i32( -1 );
					frame( visuals, tex, f, QuestNoosa.texture( t ).width, QuestNoosa.texture( t ).height );
					visuals.f32( x ).f32( y ).f32( 16 ).f32( 16 ).f32( 0 );
					colours( visuals, t );
					visuals.f32( Float.NaN );
				}
			}
		}
	}

	static boolean fading( Tilemap t ) {
		return t.am + t.aa < 1;
	}

	private void group( Group g, int layer, boolean additive, CharSprite owner ) {
		additive |= QuestEffects.additive( g ) || g.getClass().getName().endsWith( "HallsLevel$Stream" );
		if (g instanceof Emitter) {
			additive |= QuestParticles.lightMode( (Emitter)g );
			Visual target = QuestParticles.target( (Emitter)g );
			if (target instanceof CharSprite) owner = (CharSprite)target;
		} else if (g instanceof CharHealthIndicator) {
			Char target = ((CharHealthIndicator)g).target();
			if (target != null) owner = target.sprite;
		} else if (g instanceof RenderedTextBlock) {
			text( (RenderedTextBlock)g, layer );
		}
		walk( g, layer, additive, owner );
	}

	private void walk( Group g, int layer, boolean additive, CharSprite owner ) {
		synchronized (g) {
			for (int i = 0; i < g.length; i++) {
				Gizmo m = QuestNoosa.member( g, i );
				if (m == null || !m.exists || !m.visible) continue;
				//some effects only move once they know their camera, which drawing would tell them
				m.camera();
				if (m instanceof Group) {
					group( (Group)m, layer, additive, owner );
				} else if (m instanceof CharSprite && layer == MOB && isChar( (CharSprite)m )) {
					character( (CharSprite)m );
				} else if (m instanceof Visual) {
					visual( (Visual)m, layer, additive, owner );
				}
			}
		}
	}

	private static boolean isChar( CharSprite s ) {
		//should a character have got a new sprite then the old one is just a picture
		Char ch = s.ch;
		if (ch == null) return false;
		CharSprite now = ch.sprite;
		return now == s || now == null;
	}

	/** whether the fog of war hides what is there */
	private boolean unseen( float x, float y ) {
		int cx = (int)Math.floor( x / 16 ), cy = (int)Math.floor( y / 16 );
		if (cx < 0 || cy < 0 || cx >= mapW || cy >= mapH) return true;
		return fog[cx + cy * mapW] == 0xFF000000;
	}

	private void visual( Visual v, int layer, boolean additive, CharSprite owner ) {
		if (count >= MAX) return;
		if (v instanceof Flare || v instanceof CircleArc) {
			polygon( v, layer );
			return;
		}
		if (v instanceof BitmapText) {
			BitmapText t = (BitmapText)v;
			if (t.text() == null || t.text().isEmpty() || !shows( v )) return;
			if (t.width == 0) t.measure();
			text( t, t.text(), layer, t.x + t.width() / 2, t.y + t.height() / 2, t.width(), t.height(), t );
			return;
		}
		//the words of a RenderedTextBlock are sent as one
		if (v instanceof RenderedText) {
			if (v.parent instanceof RenderedTextBlock) return;
			RenderedText t = (RenderedText)v;
			if (t.text() == null || t.text().isEmpty() || !shows( v )) return;
			text( t, t.text(), layer, t.x + t.width() / 2, t.y + t.height() / 2, t.width(), t.height(), t );
			return;
		}
		if (!(v instanceof Image)) return;

		Image im = (Image)v;
		RectF f = QuestNoosa.frame( im );
		if (im.texture == null || f == null || !shows( im )) return;
		float sx = im.scale.x, sy = im.scale.y;
		if (sx == 0 || sy == 0) return;

		//the middle of the picture under translate(pos + origin) rotate scale translate(-origin)
		float dx = (im.width / 2 - im.origin.x) * sx, dy = (im.height / 2 - im.origin.y) * sy;
		if (im.angle != 0) {
			double a = Math.toRadians( im.angle );
			float cos = (float)Math.cos( a ), sin = (float)Math.sin( a );
			float rx = dx * cos - dy * sin;
			dy = dx * sin + dy * cos;
			dx = rx;
		}
		float x = im.x + im.origin.x + dx, y = im.y + im.origin.y + dy;
		float w = Math.abs( im.width * sx );
		if (layer < SPELL || layer == LEVEL_WALL_VISUAL) {
			if (!(im instanceof Beam || im.parent instanceof Lightning.Arc)) {
				if (unseen( x, y )) return;
			} else {
				//long and thin: only its piece between the first and the last cell that the fog does not hide
				double a = Math.toRadians( im.angle );
				float cos = (float)Math.cos( a ), sin = (float)Math.sin( a );
				int n = Math.max( 1, (int)Math.ceil( w / 8 ) ), from = -1, to = -1;
				for (int i = 0; i < n; i++) {
					float d = ((i + 0.5f) / n - 0.5f) * w;
					if (unseen( x + d * cos, y + d * sin )) continue;
					if (from == -1) from = i;
					to = i;
				}
				if (from == -1) return;
				float d = ((from + to + 1f) / n - 1) * w / 2;
				x += d * cos;
				y += d * sin;
				w *= (to + 1f - from) / n;
			}
		}

		int flags = additive || QuestEffects.additive( im ) ? ADDITIVE : 0;
		if (im.flipHorizontal ^ sx < 0) flags |= FLIP_H;
		if (im.flipVertical ^ sy < 0) flags |= FLIP_V;
		CharSprite attached = QuestEffects.owner( im );
		if (attached != null || layer == HEALTH) flags |= FOLLOWS;
		if (attached != null) owner = attached;

		boolean solid = im instanceof PseudoPixel || im.texture.width == 1 && im.texture.height == 1;
		count++;
		visuals.i32( ids.get( im ) ).u8( solid ? PARTICLE : IMAGE ).u8( layer ).u8( flags ).i32( id( owner ) );
		frame( visuals, textures.id( im.texture ), f, im.texture.width, im.texture.height );
		visuals.f32( x ).f32( y ).f32( w ).f32( Math.abs( im.height * sy ) ).f32( im.angle );
		colours( visuals, im );
		visuals.f32( im instanceof ItemSprite && layer == HEAP ? QuestSprites.dropHeight( (ItemSprite)im ) : Float.NaN );
	}

	private static boolean shows( Visual v ) {
		return v.am > 0 || v.aa > 0;
	}

	private static int id( CharSprite owner ) {
		Char ch = owner == null ? null : owner.ch;
		return ch == null ? -1 : ch.id();
	}

	private void text( RenderedTextBlock t, int layer ) {
		if (count >= MAX) return;
		synchronized (t) {
			RenderedText word = QuestUi.firstWord( t );
			if (word == null || !shows( word )) return;
			text( t, t.text(), layer, t.centerX(), t.centerY(), t.width(), t.height(), word );
		}
	}

	private void text( Object key, String s, int layer, float x, float y, float w, float h, Visual look ) {
		count++;
		visuals.i32( ids.get( key ) ).u8( TEXT ).u8( layer ).u8( 0 ).i32( -1 );
		visuals.i32( -1 ).i16( 0 ).i16( 0 ).i16( 0 ).i16( 0 );
		visuals.f32( x ).f32( y ).f32( w ).f32( h ).f32( look.angle );
		//the colour comes at the end, here is only how opaque it is
		visuals.i32( 0xFFFFFF00 | mul( look.am + look.aa ) ).i32( 0x80808080 ).f32( Float.NaN );
		visuals.str( s );
		visuals.i32( mul( look.rm + look.ra ) << 16 | mul( look.gm + look.ga ) << 8 | mul( look.bm + look.ba ) );
	}

	/** Vertices are sent as they lie in the world, turned and scaled already, and coloured. */
	private void polygon( Visual v, int layer ) {
		if (!shows( v ) || v.scale.x == 0) return;
		if (layer < SPELL && unseen( v.x, v.y )) return;
		boolean flare = v instanceof Flare;
		boolean light;
		int n;
		float radius, sweep = 1;
		if (flare) {
			Flare f = (Flare)v;
			light = QuestEffects.lightMode( f );
			n = Math.min( QuestEffects.rays( f ), 80 );
			radius = QuestEffects.radius( f );
		} else {
			CircleArc a = (CircleArc)v;
			light = QuestEffects.lightMode( a );
			n = Math.min( QuestEffects.triangles( a ), 120 );
			radius = QuestEffects.radius( a );
			sweep = a.getSweep();
		}
		if (n <= 0) return;

		count++;
		CharSprite owner = QuestEffects.owner( v );
		visuals.i32( ids.get( v ) ).u8( POLYGON ).u8( layer ).u8( (light ? ADDITIVE : 0) | (owner == null ? 0 : FOLLOWS) );
		visuals.i32( id( owner ) );
		visuals.i32( -1 ).i16( 0 ).i16( 0 ).i16( 0 ).i16( 0 );
		visuals.f32( v.x ).f32( v.y ).f32( 2 * radius * v.scale.x ).f32( 2 * radius * v.scale.y ).f32( 0 );
		visuals.i32( 0xFFFFFFFF ).i32( 0x80808080 ).f32( Float.NaN );

		int middle, rim;
		if (flare) {
			//what the gradient of a flare gives a quarter and three quarters along it
			middle = colour( v, 0.8f );
			rim = colour( v, 0 );
			//rays with gaps between them: going back to the middle makes triangles without an area
			visuals.u8( 3 * n );
			for (int i = 0; i < n; i++) {
				vertex( v, 0, 0, middle );
				double a = i * Math.PI * 2 / n;
				vertex( v, (float)Math.cos( a ) * radius, (float)Math.sin( a ) * radius, rim );
				a += Math.PI / n;
				vertex( v, (float)Math.cos( a ) * radius, (float)Math.sin( a ) * radius, rim );
			}
		} else {
			middle = rim = colour( v, 1 );
			visuals.u8( n + 2 );
			vertex( v, 0, 0, middle );
			double start = 2 * (Math.PI - Math.PI * sweep) - Math.PI / 2;
			for (int i = 0; i <= n; i++) {
				double a = start + i * Math.PI * 2 / n * sweep;
				vertex( v, (float)Math.cos( a ) * radius, (float)Math.sin( a ) * radius, rim );
			}
		}
	}

	private void vertex( Visual v, float px, float py, int rgba ) {
		px = (px - v.origin.x) * v.scale.x;
		py = (py - v.origin.y) * v.scale.y;
		double a = Math.toRadians( v.angle );
		float cos = (float)Math.cos( a ), sin = (float)Math.sin( a );
		visuals.f32( v.x + v.origin.x + px * cos - py * sin ).f32( v.y + v.origin.y + px * sin + py * cos ).i32( rgba );
	}

	private static int colour( Visual v, float alpha ) {
		return mul( v.rm + v.ra ) << 24 | mul( v.gm + v.ga ) << 16 | mul( v.bm + v.ba ) << 8 | mul( v.am * alpha + (alpha > 0 ? v.aa : 0) );
	}

	private static int mul( float c ) {
		return c <= 0 ? 0 : c >= 1 ? 255 : Math.round( c * 255 );
	}

	private static int add( float c ) {
		return Math.max( 0, Math.min( 255, 128 + Math.round( c * 127 ) ) );
	}

	private static void colours( Out out, Visual v ) {
		out.i32( mul( v.rm ) << 24 | mul( v.gm ) << 16 | mul( v.bm ) << 8 | mul( v.am ) );
		out.i32( add( v.ra ) << 24 | add( v.ga ) << 16 | add( v.ba ) << 8 | add( v.aa ) );
	}

	static void frame( Out out, int tex, RectF f, int w, int h ) {
		int x = Math.round( f.left * w ), y = Math.round( f.top * h );
		out.i32( tex ).i16( x ).i16( y ).i16( Math.round( f.right * w ) - x ).i16( Math.round( f.bottom * h ) - y );
	}

	// *** characters ***

	private void character( CharSprite s ) {
		Char ch = s.ch;
		RectF f = QuestNoosa.frame( s );
		if (s.texture == null || f == null) return;
		float x = s.x + s.width() / 2, y = s.y + s.height() / 2;
		boolean hero = ch instanceof Hero;
		float lift = QuestSprites.jumpHeight( s );
		if (!hero && unseen( x, y + lift )) return;

		charCount++;
		chars.i32( ch.id() );

		//a mimic that nobody has seen through is a chest
		boolean chest = ch instanceof Mimic && ch.alignment == Char.Alignment.NEUTRAL;
		String name = chest ? "Chest" : name( ch.getClass() );
		Integer known = classIds.get( name );
		if (known == null) classIds.put( name, known = classIds.size() );
		int cls = known;
		if (cls >= classSent.length) classSent = java.util.Arrays.copyOf( classSent, cls * 2 );
		chars.i32( cls ).bool( !classSent[cls] );
		if (!classSent[cls]) {
			classSent[cls] = true;
			chars.str( name );
		}

		int anim = QuestSprites.animation( s );
		chars.u8( hero ? 0 : chest || ch.alignment == Char.Alignment.NEUTRAL ? 2 : ch.alignment == Char.Alignment.ALLY ? 3 : 1 );
		chars.i32( ch.pos );
		frame( chars, textures.id( s.texture ), f, s.texture.width, s.texture.height );
		chars.f32( x ).f32( y ).f32( s.width() ).f32( s.height() );
		int flags = 0;
		if (s.flipHorizontal) flags |= 1;
		if (!chest) {
			if (ch.flying) flags |= 2;
			if (QuestSprites.sleeping( s )) flags |= 4;
			if (ch.paralysed > 0) flags |= 8;
			if (ch.invisible > 0) flags |= 16;
			if (Char.hasProp( ch, Char.Property.BOSS )) flags |= 32;
			if (anim == 5 || !ch.isAlive()) flags |= 64;
			if (s.isMoving) flags |= 128;
		}
		chars.u8( flags ).u8( chest ? 0 : anim );
		colours( chars, s );
		if (chest) {
			chars.i32( 0 ).i32( 0 ).i32( 0 ).i32( 0 );
		} else {
			chars.i32( Math.max( 0, ch.HP ) ).i32( ch.HT ).i32( ch.shielding() ).i32( QuestSprites.states( s ) );
		}

		boolean additive = QuestSprites.additive( s );
		if (lift > 0 || additive) {
			extraCount++;
			extra.i32( ch.id() ).f32( lift ).u8( additive ? 1 : 0 );
		}
	}

	/** the simple name; for a nameless class that of what it derives from */
	String name( Class<?> c ) {
		String n = classNames.get( c );
		if (n == null) {
			Class<?> named = c;
			while (named.isAnonymousClass()) named = named.getSuperclass();
			classNames.put( c, n = named.getSimpleName() );
		}
		return n;
	}
}
