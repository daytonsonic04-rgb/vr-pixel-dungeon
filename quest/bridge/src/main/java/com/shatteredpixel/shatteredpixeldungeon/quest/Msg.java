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

/** Message ids of quest/docs/PROTOCOL.md */
public final class Msg {

	public static final int VERSION = 1;

	//client to server
	public static final int HELLO = 1, HANDLE_CELL = 2, POINTER = 3, SCROLL = 4, GAME_ACTION = 5, STEP = 6, TEXT = 7,
			LIFECYCLE = 8, UI_SIZE = 9, QUICK_SLOT = 10, ACK = 11, PICK_UP = 12, DEBUG = 100;

	//server to client
	public static final int HELLO_ACK = 1, SCENE = 2, TEXTURE = 3, TEXTURE_GONE = 4, LEVEL = 5, CELLS = 6,
			CUSTOM_TILES = 7, VISUALS = 8, CHARS = 9, HEAPS = 10, TRAPS = 11, PLANTS = 12, STATE_PLAYER = 13,
			REGIONS = 14, UI_FRAME = 15, SOUND = 16, MUSIC = 17, EVENT = 18, TEXT_INPUT = 19, TARGETING = 20,
			LOG = 21, TICK_END = 22, CHAR_EXTRA = 23, HINTS = 24, SIGHT = 25, WAYS = 26;

	private Msg() {}
}
