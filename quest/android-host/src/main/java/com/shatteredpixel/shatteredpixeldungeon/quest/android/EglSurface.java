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

import android.opengl.EGL14;
import android.opengl.EGLConfig;
import android.opengl.EGLContext;
import android.opengl.EGLDisplay;
import android.opengl.EGLExt;
import android.opengl.EGLSurface;
import android.opengl.GLES20;
import android.util.Log;

import com.badlogic.gdx.Application;
import com.badlogic.gdx.backends.android.AndroidGL20;
import com.badlogic.gdx.graphics.GL20;
import com.badlogic.gdx.graphics.glutils.GLVersion;
import com.badlogic.gdx.utils.GdxRuntimeException;

/**
 * An EGL context of the game's own with a pbuffer to draw to. It shares nothing with Unity's renderer, which may well
 * be Vulkan, and never touches the state of another thread.
 */
class EglSurface implements GlSurface {

	private static final int GL_CONTEXT_LOST = 0x0507;

	private EGLDisplay display = EGL14.EGL_NO_DISPLAY;
	private EGLContext context = EGL14.EGL_NO_CONTEXT;
	private EGLSurface surface = EGL14.EGL_NO_SURFACE;
	private EGLConfig config;

	private final GL20 gl = new AndroidGL20();
	private GLVersion version;

	@Override
	public void create( int width, int height ) {
		display = EGL14.eglGetDisplay( EGL14.EGL_DEFAULT_DISPLAY );
		if (display == EGL14.EGL_NO_DISPLAY) throw error( "eglGetDisplay" );
		int[] v = new int[2];
		if (!EGL14.eglInitialize( display, v, 0, v, 1 )) throw error( "eglInitialize" );
		if (!EGL14.eglBindAPI( EGL14.EGL_OPENGL_ES_API )) throw error( "eglBindAPI" );

		if (!createContext( EGLExt.EGL_OPENGL_ES3_BIT_KHR, 3 )) {
			Log.w( SpdHost.TAG, "no GLES 3 context (0x" + Integer.toHexString( EGL14.eglGetError() ) + "), trying GLES 2" );
			if (!createContext( EGL14.EGL_OPENGL_ES2_BIT, 2 )) throw error( "eglCreateContext" );
		}

		surface = createPbuffer( width, height );
		makeCurrent();

		version = new GLVersion( Application.ApplicationType.Android,
				GLES20.glGetString( GLES20.GL_VERSION ),
				GLES20.glGetString( GLES20.GL_VENDOR ),
				GLES20.glGetString( GLES20.GL_RENDERER ) );
	}

	private boolean createContext( int renderableBit, int clientVersion ) {
		int[] attributes = {
				EGL14.EGL_SURFACE_TYPE, EGL14.EGL_PBUFFER_BIT,
				EGL14.EGL_RENDERABLE_TYPE, renderableBit,
				EGL14.EGL_RED_SIZE, 8,
				EGL14.EGL_GREEN_SIZE, 8,
				EGL14.EGL_BLUE_SIZE, 8,
				//the UI is captured with its transparency
				EGL14.EGL_ALPHA_SIZE, 8,
				EGL14.EGL_DEPTH_SIZE, 0,
				EGL14.EGL_STENCIL_SIZE, 0,
				EGL14.EGL_SAMPLE_BUFFERS, 0,
				EGL14.EGL_NONE
		};
		EGLConfig[] configs = new EGLConfig[64];
		int[] count = new int[1];
		if (!EGL14.eglChooseConfig( display, attributes, 0, configs, 0, configs.length, count, 0 )) return false;

		//sizes are minimums and deeper formats sort first, so look for exactly 8888
		config = null;
		for (int i = 0; i < count[0]; i++) {
			if (size( configs[i], EGL14.EGL_RED_SIZE ) == 8
					&& size( configs[i], EGL14.EGL_GREEN_SIZE ) == 8
					&& size( configs[i], EGL14.EGL_BLUE_SIZE ) == 8
					&& size( configs[i], EGL14.EGL_ALPHA_SIZE ) == 8) {
				config = configs[i];
				break;
			}
		}
		if (config == null) return false;

		context = EGL14.eglCreateContext( display, config, EGL14.EGL_NO_CONTEXT,
				new int[]{ EGL14.EGL_CONTEXT_CLIENT_VERSION, clientVersion, EGL14.EGL_NONE }, 0 );
		return context != null && context != EGL14.EGL_NO_CONTEXT;
	}

	private int size( EGLConfig config, int attribute ) {
		int[] value = new int[1];
		return EGL14.eglGetConfigAttrib( display, config, attribute, value, 0 ) ? value[0] : -1;
	}

	private EGLSurface createPbuffer( int width, int height ) {
		EGLSurface s = EGL14.eglCreatePbufferSurface( display, config,
				new int[]{ EGL14.EGL_WIDTH, width, EGL14.EGL_HEIGHT, height, EGL14.EGL_NONE }, 0 );
		if (s == null || s == EGL14.EGL_NO_SURFACE) throw error( "eglCreatePbufferSurface " + width + "x" + height );
		return s;
	}

	private void makeCurrent() {
		if (!EGL14.eglMakeCurrent( display, surface, surface, context )) throw error( "eglMakeCurrent" );
	}

	@Override
	public void resize( int width, int height ) {
		EGLSurface old = surface;
		surface = createPbuffer( width, height );
		makeCurrent();
		EGL14.eglDestroySurface( display, old );
	}

	@Override
	public boolean endFrame() {
		//a pbuffer is never swapped, but the commands must still get going
		GLES20.glFlush();
		return GLES20.glGetError() != GL_CONTEXT_LOST;
	}

	@Override
	public boolean resume() {
		if (EGL14.eglMakeCurrent( display, surface, surface, context )
				&& GLES20.glGetError() != GL_CONTEXT_LOST) {
			return true;
		}
		Log.w( SpdHost.TAG, "context not usable after the pause, EGL error 0x"
				+ Integer.toHexString( EGL14.eglGetError() ) );
		return false;
	}

	@Override
	public void destroy() {
		if (display == EGL14.EGL_NO_DISPLAY) return;
		EGL14.eglMakeCurrent( display, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_SURFACE, EGL14.EGL_NO_CONTEXT );
		if (surface != EGL14.EGL_NO_SURFACE) EGL14.eglDestroySurface( display, surface );
		if (context != EGL14.EGL_NO_CONTEXT) EGL14.eglDestroyContext( display, context );
		EGL14.eglReleaseThread();
		//no eglTerminate: the display belongs to the whole process, Unity and the XR runtime included
		surface = EGL14.EGL_NO_SURFACE;
		context = EGL14.EGL_NO_CONTEXT;
		display = EGL14.EGL_NO_DISPLAY;
	}

	@Override public GL20 gl() { return gl; }
	@Override public GLVersion version() { return version; }

	private static GdxRuntimeException error( String what ) {
		return new GdxRuntimeException( what + " failed, EGL error 0x" + Integer.toHexString( EGL14.eglGetError() ) );
	}
}
