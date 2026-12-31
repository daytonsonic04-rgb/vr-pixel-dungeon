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

import com.badlogic.gdx.Gdx;
import com.badlogic.gdx.graphics.GL20;
import com.watabou.noosa.Game;

import java.nio.Buffer;
import java.nio.ByteBuffer;
import java.nio.FloatBuffer;
import java.nio.IntBuffer;
import java.nio.ShortBuffer;
import java.util.Arrays;

/**
 * Sits between the game and GL. It does two things:
 *
 * The game blends as if its target were opaque. Here the target is a transparent surface that is laid over a 3D world,
 * so alpha has to be blended in its own way. With that the surface holds correct premultiplied colours.
 *
 * It also computes a hash of all that is drawn. As long as that stays the same so does the picture, and the costly
 * reading back of the surface can be left out.
 */
class UiGL extends ForwardingGL {

	private boolean recording;
	private long hash;

	private int boundTexture;
	private int boundArray;
	private int boundElements;
	private int program;

	//what a texture or buffer holds, by its GL name
	private long[] textureContent = new long[256];
	private long[] bufferContent = new long[1024];
	private long uploads;

	UiGL( GL20 gl ) {
		super( gl );
	}

	/** what was bound or uploaded is gone; the game does all that again */
	void contextLost() {
		boundTexture = boundArray = boundElements = program = 0;
		Arrays.fill( textureContent, 0 );
		Arrays.fill( bufferContent, 0 );
	}

	void startRecording() {
		recording = true;
		//what is still set from before can matter as well
		hash = 1469598103934665603L;
		mix( program );
		mix( boundTexture );
		mix( content( textureContent, boundTexture ) );
	}

	long stopRecording() {
		recording = false;
		return hash;
	}

	private void mix( long v ) {
		hash = (hash ^ v) * 1099511628211L;
		hash ^= hash >>> 29;
	}

	private void mix( float v ) {
		mix( (long)Float.floatToRawIntBits( v ) );
	}

	private void mix( Buffer data ) {
		mix( digest( data ) );
	}

	private static long digest( Buffer data ) {
		long h = 7;
		int end = data.limit();
		if (data instanceof FloatBuffer) {
			FloatBuffer b = (FloatBuffer)data;
			for (int i = data.position(); i < end; i++) h = h * 1000003 + Float.floatToRawIntBits( b.get( i ) );
		} else if (data instanceof ShortBuffer) {
			ShortBuffer b = (ShortBuffer)data;
			for (int i = data.position(); i < end; i++) h = h * 1000003 + b.get( i );
		} else if (data instanceof ByteBuffer) {
			ByteBuffer b = (ByteBuffer)data;
			for (int i = data.position(); i < end; i++) h = h * 1000003 + b.get( i );
		} else {
			//nothing in the game uses another kind; never take such a one for unchanged
			h = System.nanoTime();
		}
		return h;
	}

	private static long content( long[] of, int name ) {
		return name < of.length ? of[name] : name;
	}

	private void textureChanged() {
		if (boundTexture >= textureContent.length) {
			textureContent = Arrays.copyOf( textureContent, boundTexture * 2 );
		}
		textureContent[boundTexture] = ++uploads;
		if (recording) mix( uploads );
	}

	private void bufferChanged( int target, long digest, boolean all ) {
		int name = target == GL_ARRAY_BUFFER ? boundArray : boundElements;
		if (name >= bufferContent.length) {
			bufferContent = Arrays.copyOf( bufferContent, name * 2 );
		}
		bufferContent[name] = all ? digest : bufferContent[name] * 1000003 + digest;
	}

	// *** blending and scissors ***

	@Override
	public void glBlendFunc( int src, int dst ) {
		if (recording) { mix( src ); mix( dst ); }
		if (dst == GL_ONE) {
			//light adds colour but covers nothing
			gl.glBlendFuncSeparate( src, dst, GL_ZERO, GL_ONE );
		} else {
			gl.glBlendFuncSeparate( src, dst, GL_ONE, GL_ONE_MINUS_SRC_ALPHA );
		}
	}

	@Override
	public void glBlendFuncSeparate( int src, int dst, int srcAlpha, int dstAlpha ) {
		//libGDX's SpriteBatch comes this way
		glBlendFunc( src, dst );
	}

	@Override
	public void glScissor( int x, int y, int w, int h ) {
		//the game scales these for the real pixels of a window, but the surface has none but its own
		float sx = Game.width / (float)Gdx.graphics.getBackBufferWidth();
		float sy = Game.height / (float)Gdx.graphics.getBackBufferHeight();
		x = Math.round( x * sx );
		y = Math.round( y * sy );
		w = Math.round( w * sx );
		h = Math.round( h * sy );
		if (recording) { mix( x ); mix( y ); mix( w ); mix( h ); }
		gl.glScissor( x, y, w, h );
	}

	// *** what a picture depends on ***

	@Override
	public void glBindTexture( int target, int texture ) {
		boundTexture = texture;
		if (recording) { mix( texture ); mix( content( textureContent, texture ) ); }
		gl.glBindTexture( target, texture );
	}

	@Override
	public void glTexImage2D( int target, int level, int format, int w, int h, int border, int f, int type, Buffer data ) {
		gl.glTexImage2D( target, level, format, w, h, border, f, type, data );
		textureChanged();
	}

	@Override
	public void glTexSubImage2D( int target, int level, int x, int y, int w, int h, int f, int type, Buffer data ) {
		gl.glTexSubImage2D( target, level, x, y, w, h, f, type, data );
		textureChanged();
	}

	@Override
	public void glTexParameterf( int target, int name, float value ) {
		gl.glTexParameterf( target, name, value );
		textureChanged();
	}

	@Override
	public void glTexParameteri( int target, int name, int value ) {
		gl.glTexParameteri( target, name, value );
		textureChanged();
	}

	@Override
	public void glBindBuffer( int target, int buffer ) {
		if (target == GL_ARRAY_BUFFER) boundArray = buffer;
		else boundElements = buffer;
		gl.glBindBuffer( target, buffer );
	}

	@Override
	public void glBufferData( int target, int size, Buffer data, int usage ) {
		gl.glBufferData( target, size, data, usage );
		bufferChanged( target, data == null ? 0 : digest( data ), true );
	}

	@Override
	public void glBufferSubData( int target, int offset, int size, Buffer data ) {
		gl.glBufferSubData( target, offset, size, data );
		bufferChanged( target, digest( data ) * 31 + offset, false );
	}

	@Override
	public void glUseProgram( int p ) {
		program = p;
		if (recording) mix( p );
		gl.glUseProgram( p );
	}

	@Override
	public void glEnable( int cap ) {
		if (recording) mix( cap );
		gl.glEnable( cap );
	}

	@Override
	public void glDisable( int cap ) {
		if (recording) mix( ~cap );
		gl.glDisable( cap );
	}

	@Override
	public void glVertexAttribPointer( int at, int size, int type, boolean norm, int stride, int offset ) {
		if (recording) { mix( at ); mix( offset ); mix( content( bufferContent, boundArray ) ); }
		gl.glVertexAttribPointer( at, size, type, norm, stride, offset );
	}

	@Override
	public void glVertexAttribPointer( int at, int size, int type, boolean norm, int stride, Buffer data ) {
		if (recording) { mix( at ); mix( data ); }
		gl.glVertexAttribPointer( at, size, type, norm, stride, data );
	}

	@Override
	public void glDrawElements( int mode, int count, int type, int offset ) {
		if (recording) { mix( mode ); mix( count ); mix( offset ); mix( content( bufferContent, boundElements ) ); }
		gl.glDrawElements( mode, count, type, offset );
	}

	@Override
	public void glDrawElements( int mode, int count, int type, Buffer indices ) {
		if (recording) { mix( mode ); mix( count ); mix( indices ); }
		gl.glDrawElements( mode, count, type, indices );
	}

	@Override
	public void glDrawArrays( int mode, int first, int count ) {
		if (recording) { mix( mode ); mix( first ); mix( count ); }
		gl.glDrawArrays( mode, first, count );
	}

	@Override
	public void glUniform1f( int at, float a ) {
		if (recording) { mix( at ); mix( a ); }
		gl.glUniform1f( at, a );
	}

	@Override
	public void glUniform1i( int at, int a ) {
		if (recording) { mix( at ); mix( a ); }
		gl.glUniform1i( at, a );
	}

	@Override
	public void glUniform2f( int at, float a, float b ) {
		if (recording) { mix( at ); mix( a ); mix( b ); }
		gl.glUniform2f( at, a, b );
	}

	@Override
	public void glUniform4f( int at, float a, float b, float c, float d ) {
		if (recording) { mix( at ); mix( a ); mix( b ); mix( c ); mix( d ); }
		gl.glUniform4f( at, a, b, c, d );
	}

	@Override
	public void glUniformMatrix4fv( int at, int count, boolean transpose, float[] value, int offset ) {
		if (recording) {
			mix( at );
			for (int i = offset; i < offset + 16 * count; i++) mix( value[i] );
		}
		gl.glUniformMatrix4fv( at, count, transpose, value, offset );
	}

	@Override
	public void glUniformMatrix4fv( int at, int count, boolean transpose, FloatBuffer value ) {
		if (recording) { mix( at ); mix( value ); }
		gl.glUniformMatrix4fv( at, count, transpose, value );
	}

	@Override
	public void glUniformMatrix3fv( int at, int count, boolean transpose, float[] value, int offset ) {
		if (recording) {
			mix( at );
			for (int i = offset; i < offset + 9 * count; i++) mix( value[i] );
		}
		gl.glUniformMatrix3fv( at, count, transpose, value, offset );
	}
}
