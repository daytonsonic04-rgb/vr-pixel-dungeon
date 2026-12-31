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

import com.badlogic.gdx.scenes.scene2d.Stage;
import com.badlogic.gdx.scenes.scene2d.ui.TextArea;
import com.badlogic.gdx.scenes.scene2d.ui.TextField;
import com.watabou.noosa.Game;
import com.watabou.noosa.Gizmo;
import com.watabou.noosa.Group;
import com.watabou.noosa.QuestNoosa;
import com.watabou.noosa.TextInput;

/** Connects the text field that the game shows, if any, with the keyboard of the client. */
class Texts {

	private TextInput field;
	//the player has put the keyboard away, until the field is touched again
	private TextInput dismissed;

	private boolean sent;
	private boolean sentActive;
	private String sentText = "";
	private TextInput sentField;

	void clientChanged() {
		sent = false;
	}

	private static TextInput find( Group g ) {
		TextInput found = null;
		if (g == null) return null;
		synchronized (g) {
			//the last is on top
			for (int i = g.length - 1; i >= 0 && found == null; i--) {
				Gizmo m = QuestNoosa.member( g, i );
				if (m == null || !m.exists || !m.visible) continue;
				if (m instanceof TextInput) {
					if (m.isActive()) found = (TextInput)m;
				} else if (m instanceof Group) {
					found = find( (Group)m );
				}
			}
		}
		return found;
	}

	void watch() {
		field = find( Game.scene() );
		if (field == null || field != dismissed) dismissed = null;
	}

	void export( Out out ) {
		boolean active = field != null && field != dismissed;
		String text = active ? field.getText() : "";
		if (sent && active == sentActive && field == sentField && text.equals( sentText )) return;
		sent = true;
		sentActive = active;
		sentText = text;
		sentField = field;
		TextField f = active ? QuestNoosa.field( field ) : null;
		out.begin( Msg.TEXT_INPUT ).bool( active ).bool( f instanceof TextArea ).str( text );
		out.i16( f == null ? 0 : Math.min( 0xFFFF, f.getMaxLength() ) ).end();
	}

	/** a touch anywhere but in the field does it no harm */
	void touched( float x, float y ) {
		if (field != null && field == dismissed && field.camera() != null) {
			com.watabou.utils.PointF p = field.camera().screenToCamera( (int)x, (int)y );
			if (field.inside( p.x, p.y )) dismissed = null;
		}
	}

	void type( int kind, String text ) {
		watch();
		if (field == null) return;
		TextField f = QuestNoosa.field( field );
		Stage stage = QuestNoosa.stage( field );
		if (kind != 3) dismissed = null;
		stage.setKeyboardFocus( f );
		switch (kind) {
			case 0:
				insert( stage, text );
				break;
			case 1:
				stage.keyTyped( '\b' );
				break;
			case 2:
				//a line break in a field with many lines, and the end of the input in any other
				stage.keyTyped( '\n' );
				break;
			case 3:
				dismissed = field;
				break;
			case 4:
				f.setText( "" );
				insert( stage, text );
				break;
		}
	}

	//as if typed, so that the field can refuse what it does not take
	private static void insert( Stage stage, String text ) {
		for (int i = 0; i < text.length(); i++) stage.keyTyped( text.charAt( i ) );
	}
}
