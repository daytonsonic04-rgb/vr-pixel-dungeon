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

import com.badlogic.gdx.AbstractGraphics;
import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.Cursor;
import com.badlogic.gdx.graphics.GL20;
import com.badlogic.gdx.graphics.GL30;
import com.badlogic.gdx.graphics.GL31;
import com.badlogic.gdx.graphics.GL32;
import com.badlogic.gdx.graphics.Pixmap;
import com.badlogic.gdx.graphics.glutils.GLVersion;

/** Graphics for a display that does not exist: the size and density are whatever the VR client asks for. */
class HostGraphics extends AbstractGraphics {

	private static final int MIN_SIZE = 64;
	private static final int MAX_SIZE = 4096;

	private final HostApplication app;
	private final GlSurface surface;

	private volatile int width;
	private volatile int height;
	private volatile float density;

	private int pendingWidth;
	private int pendingHeight;

	private GL20 gl20;
	private String extensions;

	private volatile long frameId = -1;
	private float deltaTime;
	private long lastFrame;
	private boolean skipDelta = true;

	private volatile int fps;
	private int frames;
	private long fpsStart;

	HostGraphics( HostApplication app, GlSurface surface, int width, int height, float density ) {
		this.app = app;
		this.surface = surface;
		this.width = pendingWidth = clamp( width );
		this.height = pendingHeight = clamp( height );
		this.density = density > 0 ? density : defaultDensity( this.height );
	}

	private static int clamp( int size ) {
		return Math.max( MIN_SIZE, Math.min( MAX_SIZE, size ) );
	}

	/**
	 * A panel in VR has no physical pixel size, so the headset's own density says nothing useful. This picks the one
	 * at which the game's default interface zoom (ceil(density * 2.5)) shows the 160 virtual pixels of height that its
	 * landscape layout is made for.
	 */
	static float defaultDensity( int height ) {
		return Math.max( 1f, height / 400f );
	}

	// *** called by HostApplication on the game thread ***

	void contextCreated() {
		gl20 = surface.gl();
		extensions = null;
		publish();
		gl20.glViewport( 0, 0, width, height );
		skipDelta = true;
	}

	void publish() {
		Gdx.graphics = this;
		Gdx.gl = Gdx.gl20 = gl20;
		//The context is GLES 3 where possible, but as in the original the game is not told: libGDX would then go through
		// Gdx.gl30 and with that around the bridge, which puts its own object into Gdx.gl
		Gdx.gl30 = null;
	}

	/** applies a requested size, returns true if the size changed */
	boolean applyResize() {
		int w, h;
		synchronized (this) {
			w = pendingWidth;
			h = pendingHeight;
		}
		if (w == width && h == height) return false;
		surface.resize( w, h );
		width = w;
		height = h;
		gl20.glViewport( 0, 0, w, h );
		return true;
	}

	void beginFrame() {
		long now = System.nanoTime();
		deltaTime = skipDelta ? 0 : (now - lastFrame) / 1_000_000_000f;
		skipDelta = false;
		lastFrame = now;
		frameId++;
		if (now - fpsStart >= 1_000_000_000L) {
			fps = frames;
			frames = 0;
			fpsStart = now;
		}
		frames++;
	}

	void skipNextDelta() {
		skipDelta = true;
	}

	// *** for the bridge ***

	/** takes effect at the start of the next frame, callable from any thread */
	@Override
	public synchronized boolean setWindowedMode( int width, int height ) {
		if (width <= 0 || height <= 0) return false;
		pendingWidth = clamp( width );
		pendingHeight = clamp( height );
		return true;
	}

	/** the game reads this once in create(), so a later change must be written to Game.density as well */
	public void setDensity( float density ) {
		if (density > 0) this.density = density;
	}

	@Override public boolean isGL30Available() { return false; }
	@Override public boolean isGL31Available() { return false; }
	@Override public boolean isGL32Available() { return false; }
	@Override public GL20 getGL20() { return gl20; }
	@Override public GL30 getGL30() { return null; }
	@Override public GL31 getGL31() { return null; }
	@Override public GL32 getGL32() { return null; }

	@Override
	public void setGL20( GL20 gl20 ) {
		this.gl20 = gl20;
		publish();
	}

	@Override public void setGL30( GL30 gl30 ) { }
	@Override public void setGL31( GL31 gl31 ) { }
	@Override public void setGL32( GL32 gl32 ) { }

	@Override public int getWidth() { return width; }
	@Override public int getHeight() { return height; }
	@Override public int getBackBufferWidth() { return width; }
	@Override public int getBackBufferHeight() { return height; }
	@Override public int getSafeInsetLeft() { return 0; }
	@Override public int getSafeInsetTop() { return 0; }
	@Override public int getSafeInsetBottom() { return 0; }
	@Override public int getSafeInsetRight() { return 0; }

	@Override public long getFrameId() { return frameId; }
	@Override public float getDeltaTime() { return deltaTime; }
	@Override public float getRawDeltaTime() { return deltaTime; }
	@Override public int getFramesPerSecond() { return fps; }
	@Override public GraphicsType getType() { return GraphicsType.AndroidGL; }
	@Override public GLVersion getGLVersion() { return surface.version(); }

	@Override public float getDensity() { return density; }
	@Override public float getPpiX() { return density * 160f; }
	@Override public float getPpiY() { return density * 160f; }
	@Override public float getPpcX() { return density * 160f / 2.54f; }
	@Override public float getPpcY() { return density * 160f / 2.54f; }

	private static class HostMonitor extends Monitor {
		HostMonitor() { super( 0, 0, "VR panel" ); }
	}

	private static class HostDisplayMode extends DisplayMode {
		HostDisplayMode( int w, int h ) { super( w, h, HostApplication.FPS, 32 ); }
	}

	@Override public boolean supportsDisplayModeChange() { return false; }
	@Override public Monitor getPrimaryMonitor() { return new HostMonitor(); }
	@Override public Monitor getMonitor() { return getPrimaryMonitor(); }
	@Override public Monitor[] getMonitors() { return new Monitor[]{ getPrimaryMonitor() }; }
	@Override public DisplayMode getDisplayMode() { return new HostDisplayMode( width, height ); }
	@Override public DisplayMode getDisplayMode( Monitor monitor ) { return getDisplayMode(); }
	@Override public DisplayMode[] getDisplayModes() { return new DisplayMode[]{ getDisplayMode() }; }
	@Override public DisplayMode[] getDisplayModes( Monitor monitor ) { return getDisplayModes(); }
	@Override public boolean setFullscreenMode( DisplayMode displayMode ) { return false; }
	@Override public boolean isFullscreen() { return true; }
	@Override public BufferFormat getBufferFormat() { return new BufferFormat( 8, 8, 8, 8, 0, 0, 0, false ); }

	@Override
	public boolean supportsExtension( String extension ) {
		if (extensions == null) extensions = String.valueOf( gl20.glGetString( GL20.GL_EXTENSIONS ) );
		return (" " + extensions + " ").contains( " " + extension + " " );
	}

	//the frame rate is fixed by design, the VR side does its own interpolation
	@Override public void setForegroundFPS( int fps ) { }
	@Override public void setVSync( boolean vsync ) { }
	@Override public void setContinuousRendering( boolean isContinuous ) { }
	@Override public boolean isContinuousRendering() { return true; }
	@Override public void requestRendering() { }

	@Override public void setTitle( String title ) { }
	@Override public void setUndecorated( boolean undecorated ) { }
	@Override public void setResizable( boolean resizable ) { }
	@Override public Cursor newCursor( Pixmap pixmap, int xHotspot, int yHotspot ) { return null; }
	@Override public void setCursor( Cursor cursor ) { }
	@Override public void setSystemCursor( Cursor.SystemCursor systemCursor ) { }
}
