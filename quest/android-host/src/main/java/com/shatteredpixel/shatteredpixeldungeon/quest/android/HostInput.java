/*
 * VR Pixel Dungeon, a Meta Quest version of Shattered Pixel Dungeon
 * Copyright (C) 2012-2015 Oleg Dolya, (C) 2014-2026 Evan Debenham, (C) 2026 the VR contributors
 *
 * This program is free software: you can redistribute it and/or modify it under the terms of the
 * GNU General Public License as published by the Free Software Foundation, either version 3 of the
 * License, or (at your option) any later version. It is distributed WITHOUT ANY WARRANTY; see the
 * GNU General Public License <https://www.gnu.org/licenses/> for details.
 */

package com.shatteredpixel.shatteredpixeldungeon.quest.android;

import com.badlogic.gdx.AbstractInput;
import com.badlogic.gdx.InputProcessor;
import com.badlogic.gdx.input.NativeInputConfiguration;

/**
 * There is no input device here: pointer, key and text events arrive over the bridge, which feeds them to the game's
 * own event queues or to {@link #getInputProcessor()}. This only holds that processor and answers "nothing is pressed".
 */
class HostInput extends AbstractInput {

	private volatile InputProcessor processor;
	private final long startTime = System.nanoTime();

	@Override public void setInputProcessor( InputProcessor processor ) { this.processor = processor; }
	@Override public InputProcessor getInputProcessor() { return processor; }

	@Override public float getAccelerometerX() { return 0; }
	@Override public float getAccelerometerY() { return 0; }
	@Override public float getAccelerometerZ() { return 0; }
	@Override public float getGyroscopeX() { return 0; }
	@Override public float getGyroscopeY() { return 0; }
	@Override public float getGyroscopeZ() { return 0; }
	@Override public int getMaxPointers() { return 20; }
	@Override public int getX() { return 0; }
	@Override public int getX( int pointer ) { return 0; }
	@Override public int getDeltaX() { return 0; }
	@Override public int getDeltaX( int pointer ) { return 0; }
	@Override public int getY() { return 0; }
	@Override public int getY( int pointer ) { return 0; }
	@Override public int getDeltaY() { return 0; }
	@Override public int getDeltaY( int pointer ) { return 0; }
	@Override public boolean isTouched() { return false; }
	@Override public boolean justTouched() { return false; }
	@Override public boolean isTouched( int pointer ) { return false; }
	@Override public float getPressure() { return 0; }
	@Override public float getPressure( int pointer ) { return 0; }
	@Override public boolean isButtonPressed( int button ) { return false; }
	@Override public boolean isButtonJustPressed( int button ) { return false; }

	@Override
	public void getTextInput( TextInputListener listener, String title, String text, String hint ) {
		listener.canceled();
	}

	@Override
	public void getTextInput( TextInputListener listener, String title, String text, String hint, OnscreenKeyboardType type ) {
		listener.canceled();
	}

	//the keyboard is in the VR world, the bridge tells the client when a text field is active
	@Override public void setOnscreenKeyboardVisible( boolean visible ) { }
	@Override public void setOnscreenKeyboardVisible( boolean visible, OnscreenKeyboardType type ) { }
	@Override public void openTextInputField( NativeInputConfiguration configuration ) { }
	@Override public void setKeyboardHeightObserver( KeyboardHeightObserver observer ) { }

	//haptics are the controllers' job, see the "vibrate" event of the bridge protocol
	@Override public void vibrate( int milliseconds ) { }
	@Override public void vibrate( int milliseconds, boolean fallback ) { }
	@Override public void vibrate( int milliseconds, int amplitude, boolean fallback ) { }
	@Override public void vibrate( VibrationType vibrationType ) { }

	@Override public float getAzimuth() { return 0; }
	@Override public float getPitch() { return 0; }
	@Override public float getRoll() { return 0; }
	@Override public void getRotationMatrix( float[] matrix ) { }
	@Override public long getCurrentEventTime() { return System.nanoTime() - startTime; }

	@Override
	public boolean isPeripheralAvailable( Peripheral peripheral ) {
		return peripheral == Peripheral.MultitouchScreen;
	}

	@Override public int getRotation() { return 0; }
	@Override public Orientation getNativeOrientation() { return Orientation.Landscape; }
	@Override public void setCursorCatched( boolean catched ) { }
	@Override public boolean isCursorCatched() { return false; }
	@Override public void setCursorPosition( int x, int y ) { }
}
