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

import com.shatteredpixel.shatteredpixeldungeon.effects.BadgeBanner;
import com.shatteredpixel.shatteredpixeldungeon.scenes.QuestScenes;
import com.shatteredpixel.shatteredpixeldungeon.ui.Banner;
import com.shatteredpixel.shatteredpixeldungeon.ui.QuestUi;
import com.shatteredpixel.shatteredpixeldungeon.ui.Toast;
import com.shatteredpixel.shatteredpixeldungeon.ui.Toolbar;
import com.shatteredpixel.shatteredpixeldungeon.ui.Window;
import com.watabou.noosa.Camera;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.PointerArea;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.RenderedText;
import com.watabou.noosa.Visual;
import com.watabou.noosa.particles.Emitter;
import com.watabou.noosa.ui.Component;

/** Finds out where on the surface the parts of the UI are, for the Regions message. */
class Regions {

	private static final int FULL = 0, STATUS = 1, TOOLBAR = 2, LOG = 3, MENU = 4, BOSS_BAR = 5, TAG = 6, WINDOW = 7,
			INVENTORY = 8, TOAST = 9, BANNER = 10, OTHER = 11;

	private final VisualExport names;
	//those of windows and the like; fixed parts have the small numbers
	private final Ids ids = new Ids( 1000 );

	private float left, top, right, bottom;

	Regions( VisualExport names ) {
		this.names = names;
	}

	/** Writes one Regions message, in the order of drawing. parts is null outside the dungeon. */
	void write( QuestScenes.Parts p, Out out ) {
		out.begin( Msg.REGIONS ).u8( 0 );
		int n = 0;
		if (p == null) {
			String scene = Game.scene() == null ? "" : names.name( Game.scene().getClass() );
			out.u8( FULL ).i32( 0 ).i16( 0 ).i16( 0 ).i16( Game.width ).i16( Game.height ).str( scene );
			n = 1;
		} else {
			synchronized (p.scene) {
				for (int i = 0; i < p.scene.length && n < 255; i++) {
					Gizmo g = QuestNoosa.member( p.scene, i );
					if (g == null || !g.exists || !g.visible || g.camera() == Camera.main || QuestScenes.isFader( g )) continue;
					int kind = OTHER, id = 0;
					if (g == p.status) kind = STATUS;
					else if (g == p.toolbar) kind = TOOLBAR;
					else if (g == p.log) kind = LOG;
					else if (g == p.menu) kind = MENU;
					else if (g == p.boss) kind = BOSS_BAR;
					else if (g == p.inventory) kind = INVENTORY;
					else if (g == p.attack) kind = TAG;
					else if (g == p.loot) { kind = TAG; id = 1; }
					else if (g == p.action) { kind = TAG; id = 2; }
					else if (g == p.resume) { kind = TAG; id = 3; }
					else if (g instanceof Window) kind = WINDOW;
					else if (g instanceof Toast) kind = TOAST;
					else if (g instanceof Banner || g instanceof BadgeBanner) kind = BANNER;

					left = top = Float.MAX_VALUE;
					right = bottom = -Float.MAX_VALUE;
					if (kind == WINDOW) window( (Window)g );
					else add( g );
					int x = Math.max( 0, (int)Math.floor( left ) ), y = Math.max( 0, (int)Math.floor( top ) );
					int r = Math.min( Game.width, (int)Math.ceil( right ) ), b = Math.min( Game.height, (int)Math.ceil( bottom ) );
					if (r <= x || b <= y) continue;

					id = kind == WINDOW || kind >= TOAST ? ids.get( g ) : kind * 16 + id;
					n++;
					out.u8( kind ).i32( id ).i16( x ).i16( y ).i16( r - x ).i16( b - y ).str( names.name( g.getClass() ) );
				}
			}
		}
		ids.endRound();
		out.data[out.payload()] = (byte)n;
		out.end();
	}

	/** Its frame, and what sticks out of it, like the tabs. The soft shadow around it is left to the panel. */
	private void window( Window w ) {
		add( QuestUi.chrome( w ) );
		synchronized (w) {
			for (int i = 0; i < w.length; i++) {
				Gizmo g = QuestNoosa.member( w, i );
				if (g instanceof Component && g.exists && g.visible) add( g );
			}
		}
	}

	private void add( Gizmo g ) {
		if (g instanceof PointerArea || g instanceof Emitter || g instanceof Toolbar.PickedUpItem) return;
		if (g instanceof Group) {
			Group group = (Group)g;
			synchronized (group) {
				for (int i = 0; i < group.length; i++) {
					Gizmo m = QuestNoosa.member( group, i );
					if (m != null && m.exists && m.visible) add( m );
				}
			}
			return;
		}
		if (!(g instanceof Visual)) return;
		Visual v = (Visual)g;
		Camera c = v.camera();
		if (c == null || v.am <= 0 && v.aa <= 0) return;
		//it is scaled around its origin, as a badge that flies in is
		float ox = v.x + v.origin.x * (1 - v.scale.x), oy = v.y + v.origin.y * (1 - v.scale.y);
		float x0 = (ox - c.scroll.x) * c.zoom + c.x, y0 = (oy - c.scroll.y) * c.zoom + c.y;
		float x1 = x0 + v.width() * c.zoom, y1 = y0 + v.height() * c.zoom;
		if (!(x1 > x0) || !(y1 > y0)) return;
		if (v instanceof RenderedText) {
			//it is measured without its outline and what hangs below the line
			float line = y1 - y0;
			x0 -= line * 0.15f;
			x1 += line * 0.15f;
			y0 -= line * 0.15f;
			y1 += line * 0.55f;
		}
		if (!c.fullScreen) {
			//cut off by the edges of a window or a list
			x0 = Math.max( x0, c.x );
			y0 = Math.max( y0, c.y );
			x1 = Math.min( x1, c.x + c.width * c.zoom );
			y1 = Math.min( y1, c.y + c.height * c.zoom );
			if (x1 <= x0 || y1 <= y0) return;
		}
		left = Math.min( left, x0 );
		top = Math.min( top, y0 );
		right = Math.max( right, x1 );
		bottom = Math.max( bottom, y1 );
	}
}
