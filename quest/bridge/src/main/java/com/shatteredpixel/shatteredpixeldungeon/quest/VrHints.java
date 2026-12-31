/*
 * VR Pixel Dungeon
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
 * License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later
 * version. It comes WITHOUT ANY WARRANTY. See <http://www.gnu.org/licenses/>.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest;

import com.badlogic.gdx.utils.I18NBundle;
import com.shatteredpixel.shatteredpixeldungeon.messages.Messages;

import java.lang.reflect.Field;
import java.util.ArrayList;
import java.util.HashMap;

/**
 * The full interface makes the game explain mouse and keyboard. This puts other words before its own ones, made from the
 * game's own translations, so that they are right in every language: the sentence for a controller, and the sentences
 * about buttons without the name of a key.
 */
final class VrHints extends I18NBundle {

	private static final Field BUNDLES = Fields.of( Messages.class, "bundles" );
	private static final String MOVE = "scenes.gamescene.tutorial_move_";
	private static final String[] NAME_A_KEY = {
			"scenes.gamescene.tutorial_guidebook_desktop", "scenes.gamescene.tutorial_ui_desktop",
			"items.journal.guidebook.hint_desktop" };

	private final HashMap<String, String> texts = new HashMap<>();

	private VrHints() {
		texts.put( MOVE + "desktop", Messages.get( MOVE + "controller" ) );
		for (String key : NAME_A_KEY)
			//(%s), (%1$s), also with the wide brackets of Chinese and Japanese
			texts.put( key, Messages.get( key ).replaceAll( "\\s*[(\uFF08]%(\\d\\$)?s[)\uFF09]", "" ) );
	}

	/** Before each new scene: a change of language makes new bundles and then a new scene. */
	static void apply() {
		ArrayList<I18NBundle> bundles = Fields.get( BUNDLES, null );
		if (!(bundles.get( 0 ) instanceof VrHints)) bundles.add( 0, new VrHints() );
	}

	//what Messages takes for "not here"
	@Override
	public String get( String key ) {
		String text = texts.get( key );
		return text != null ? text : "???" + key + "???";
	}
}
