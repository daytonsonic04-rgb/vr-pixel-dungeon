/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.ui;

import com.shatteredpixel.shatteredpixeldungeon.SPDSettings;
import com.shatteredpixel.shatteredpixeldungeon.quest.Fields;
import com.watabou.noosa.BitmapText;
import com.watabou.noosa.Image;
import com.watabou.noosa.NinePatch;
import com.watabou.noosa.RenderedText;

import java.lang.reflect.Field;
import java.util.ArrayList;

/** Opens what is only visible within this package, for the bridge. */
public final class QuestUi {

	/** while the original fades the bar in after the first book */
	private static float fading;

	/** In a first game the original hides the toolbar until the first book was read. In VR nobody would know that there is one. */
	public static void keepBar( Toolbar bar, float elapsed ) {
		if (!bar.visible || !bar.active) {
			bar.visible = bar.active = true;
			fading = 3;
		} else if (fading > 0 && !SPDSettings.intro()) {
			fading -= elapsed;
			bar.alpha( 1 );
		}
	}

	private static final Field SLOTS = Fields.of( QuickSlotButton.class, "instance" );
	private static final Field PICKUP_LEFT = Fields.of( Toolbar.PickedUpItem.class, "left" );
	private static final Field PICKUP = Fields.of( Toolbar.class, "pickedUp" );
	private static final Field LOG_PENDING = Fields.of( GameLog.class, "textsToAdd" );

	private QuestUi() {}

	/** as if the button of a quickslot was held */
	public static void longClick( int slot ) {
		QuickSlotButton[] all = Fields.get( SLOTS, null );
		if (slot >= 0 && slot < all.length && all[slot] != null) all[slot].onLongClick();
	}

	private static final Field SLOT = Fields.of( QuickSlotButton.class, "slot" );

	/** what is drawn of a quickslot in the bar; null if there is no bar */
	private static ItemSlot slot( int i ) {
		QuickSlotButton[] all = Fields.get( SLOTS, null );
		return i >= all.length || all[i] == null ? null : (ItemSlot)Fields.get( SLOT, all[i] );
	}

	/** the number at the top left: how many, or the charges; never null */
	public static BitmapText slotStatus( int i ) { ItemSlot s = slot( i ); return s == null ? NOTHING : s.status; }
	/** the upgrades, at the bottom right; never null */
	public static BitmapText slotLevel( int i ) { ItemSlot s = slot( i ); return s == null ? NOTHING : s.level; }
	/** what a known potion, scroll or ring does, at the top right; null if there is none */
	public static Image slotIcon( int i ) { ItemSlot s = slot( i ); return s == null ? null : s.itemIcon; }
	private static final BitmapText NOTHING = new BitmapText();

	/** counts down while an item flies to the toolbar */
	public static float pickupLeft( Toolbar t ) {
		Toolbar.PickedUpItem item = Fields.get( PICKUP, t );
		return item == null || !item.visible ? 0 : Fields.getFloat( PICKUP_LEFT, item );
	}

	/** lines the log has received but not shown yet; synchronize on it */
	public static ArrayList<String> logPending() {
		return Fields.get( LOG_PENDING, null );
	}

	/** the first word stands for the colour of all; null if there is none */
	public static RenderedText firstWord( RenderedTextBlock t ) {
		ArrayList<RenderedText> words = t.words;
		for (int i = 0; i < words.size(); i++) {
			RenderedText w = words.get( i );
			if (w != null && w.text() != null && !w.text().isEmpty()) return w;
		}
		return null;
	}

	public static NinePatch chrome( Window w ) {
		return w.chrome;
	}
}
