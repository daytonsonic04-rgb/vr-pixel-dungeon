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

import com.badlogic.gdx.Application;
import com.badlogic.gdx.graphics.GL20;
import com.badlogic.gdx.graphics.glutils.GLVersion;

import java.lang.reflect.Method;
import java.lang.reflect.Proxy;
import java.nio.Buffer;
import java.nio.IntBuffer;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicInteger;

/** A GL that draws nothing, but checks what the real one on Android insists on. */
class FakeGl implements GlSurface {

	final Set<String> violations = ConcurrentHashMap.newKeySet();
	final AtomicInteger contexts = new AtomicInteger();
	final AtomicInteger draws = new AtomicInteger();
	volatile boolean loseContext;
	volatile int width, height;
	volatile boolean current;

	private volatile Thread owner;
	private int nextId;
	private GL20 gl;
	private GLVersion version;

	@Override
	public void create( int width, int height ) {
		owner = Thread.currentThread();
		this.width = width;
		this.height = height;
		current = true;
		contexts.incrementAndGet();
		gl = (GL20) Proxy.newProxyInstance( GL20.class.getClassLoader(), new Class<?>[]{ GL20.class },
				( proxy, method, args ) -> call( method, args == null ? new Object[0] : args ) );
		version = new GLVersion( Application.ApplicationType.Android, "OpenGL ES 3.2 fake", "test", "test" );
	}

	private synchronized Object call( Method method, Object[] args ) {
		String name = method.getName();
		if (Thread.currentThread() != owner) violations.add( name + " on thread " + Thread.currentThread().getName() );
		if (!current) violations.add( name + " without a context" );
		for (Object arg : args) {
			//Android's GL bindings throw for these
			if (arg instanceof Buffer && !((Buffer) arg).isDirect() && !(arg instanceof IntBuffer)) {
				violations.add( name + " with a buffer that is not direct" );
			}
		}
		if (name.startsWith( "glDraw" )) draws.incrementAndGet();
		if (name.startsWith( "glGen" ) && args.length == 2 && args[1] instanceof IntBuffer) {
			IntBuffer out = (IntBuffer) args[1];
			for (int i = 0; i < (Integer) args[0]; i++) out.put( out.position() + i, ++nextId );
			return null;
		}
		switch (name) {
			case "glGetShaderiv":
			case "glGetProgramiv":
				int what = (Integer) args[1];
				boolean isStatus = what == GL20.GL_COMPILE_STATUS || what == GL20.GL_LINK_STATUS;
				((IntBuffer) args[2]).put( ((IntBuffer) args[2]).position(), isStatus ? 1 : 0 );
				return null;
			case "glCheckFramebufferStatus":
				return GL20.GL_FRAMEBUFFER_COMPLETE;
			case "glGetError":
				return 0;
		}
		Class<?> type = method.getReturnType();
		if (type == String.class) return "";
		if (type == int.class) return ++nextId;
		if (type == boolean.class) return false;
		return null;
	}

	@Override
	public void resize( int width, int height ) {
		this.width = width;
		this.height = height;
	}

	@Override
	public boolean endFrame() {
		if (loseContext) {
			loseContext = false;
			return false;
		}
		return true;
	}

	@Override
	public boolean resume() {
		return endFrame();
	}

	@Override
	public void destroy() {
		current = false;
	}

	@Override public GL20 gl() { return gl; }
	@Override public GLVersion version() { return version; }
}
