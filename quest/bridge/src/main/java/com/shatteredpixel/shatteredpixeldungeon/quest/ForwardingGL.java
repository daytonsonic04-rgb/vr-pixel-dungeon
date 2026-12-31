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

import com.badlogic.gdx.graphics.GL20;

import java.nio.Buffer;
import java.nio.FloatBuffer;
import java.nio.IntBuffer;

/** Passes every call on. See {@link UiGL} for the ones that matter. */
class ForwardingGL implements GL20 {

	GL20 gl;

	ForwardingGL( GL20 gl ) {
		this.gl = gl;
	}

	@Override public void glActiveTexture( int a ) { gl.glActiveTexture( a ); }
	@Override public void glBindTexture( int a, int b ) { gl.glBindTexture( a, b ); }
	@Override public void glBlendFunc( int a, int b ) { gl.glBlendFunc( a, b ); }
	@Override public void glClear( int a ) { gl.glClear( a ); }
	@Override public void glClearColor( float a, float b, float c, float d ) { gl.glClearColor( a, b, c, d ); }
	@Override public void glClearDepthf( float a ) { gl.glClearDepthf( a ); }
	@Override public void glClearStencil( int a ) { gl.glClearStencil( a ); }
	@Override public void glColorMask( boolean a, boolean b, boolean c, boolean d ) { gl.glColorMask( a, b, c, d ); }
	@Override public void glCompressedTexImage2D( int a, int b, int c, int d, int e, int f, int g, Buffer h ) { gl.glCompressedTexImage2D( a, b, c, d, e, f, g, h ); }
	@Override public void glCompressedTexSubImage2D( int a, int b, int c, int d, int e, int f, int g, int h, Buffer i ) { gl.glCompressedTexSubImage2D( a, b, c, d, e, f, g, h, i ); }
	@Override public void glCopyTexImage2D( int a, int b, int c, int d, int e, int f, int g, int h ) { gl.glCopyTexImage2D( a, b, c, d, e, f, g, h ); }
	@Override public void glCopyTexSubImage2D( int a, int b, int c, int d, int e, int f, int g, int h ) { gl.glCopyTexSubImage2D( a, b, c, d, e, f, g, h ); }
	@Override public void glCullFace( int a ) { gl.glCullFace( a ); }
	@Override public void glDeleteTextures( int a, IntBuffer b ) { gl.glDeleteTextures( a, b ); }
	@Override public void glDeleteTexture( int a ) { gl.glDeleteTexture( a ); }
	@Override public void glDepthFunc( int a ) { gl.glDepthFunc( a ); }
	@Override public void glDepthMask( boolean a ) { gl.glDepthMask( a ); }
	@Override public void glDepthRangef( float a, float b ) { gl.glDepthRangef( a, b ); }
	@Override public void glDisable( int a ) { gl.glDisable( a ); }
	@Override public void glDrawArrays( int a, int b, int c ) { gl.glDrawArrays( a, b, c ); }
	@Override public void glDrawElements( int a, int b, int c, Buffer d ) { gl.glDrawElements( a, b, c, d ); }
	@Override public void glEnable( int a ) { gl.glEnable( a ); }
	@Override public void glFinish() { gl.glFinish(); }
	@Override public void glFlush() { gl.glFlush(); }
	@Override public void glFrontFace( int a ) { gl.glFrontFace( a ); }
	@Override public void glGenTextures( int a, IntBuffer b ) { gl.glGenTextures( a, b ); }
	@Override public int glGenTexture() { return gl.glGenTexture(); }
	@Override public int glGetError() { return gl.glGetError(); }
	@Override public void glGetIntegerv( int a, IntBuffer b ) { gl.glGetIntegerv( a, b ); }
	@Override public String glGetString( int a ) { return gl.glGetString( a ); }
	@Override public void glHint( int a, int b ) { gl.glHint( a, b ); }
	@Override public void glLineWidth( float a ) { gl.glLineWidth( a ); }
	@Override public void glPixelStorei( int a, int b ) { gl.glPixelStorei( a, b ); }
	@Override public void glPolygonOffset( float a, float b ) { gl.glPolygonOffset( a, b ); }
	@Override public void glReadPixels( int a, int b, int c, int d, int e, int f, Buffer g ) { gl.glReadPixels( a, b, c, d, e, f, g ); }
	@Override public void glScissor( int a, int b, int c, int d ) { gl.glScissor( a, b, c, d ); }
	@Override public void glStencilFunc( int a, int b, int c ) { gl.glStencilFunc( a, b, c ); }
	@Override public void glStencilMask( int a ) { gl.glStencilMask( a ); }
	@Override public void glStencilOp( int a, int b, int c ) { gl.glStencilOp( a, b, c ); }
	@Override public void glTexImage2D( int a, int b, int c, int d, int e, int f, int g, int h, Buffer i ) { gl.glTexImage2D( a, b, c, d, e, f, g, h, i ); }
	@Override public void glTexParameterf( int a, int b, float c ) { gl.glTexParameterf( a, b, c ); }
	@Override public void glTexSubImage2D( int a, int b, int c, int d, int e, int f, int g, int h, Buffer i ) { gl.glTexSubImage2D( a, b, c, d, e, f, g, h, i ); }
	@Override public void glViewport( int a, int b, int c, int d ) { gl.glViewport( a, b, c, d ); }
	@Override public void glAttachShader( int a, int b ) { gl.glAttachShader( a, b ); }
	@Override public void glBindAttribLocation( int a, int b, String c ) { gl.glBindAttribLocation( a, b, c ); }
	@Override public void glBindBuffer( int a, int b ) { gl.glBindBuffer( a, b ); }
	@Override public void glBindFramebuffer( int a, int b ) { gl.glBindFramebuffer( a, b ); }
	@Override public void glBindRenderbuffer( int a, int b ) { gl.glBindRenderbuffer( a, b ); }
	@Override public void glBlendColor( float a, float b, float c, float d ) { gl.glBlendColor( a, b, c, d ); }
	@Override public void glBlendEquation( int a ) { gl.glBlendEquation( a ); }
	@Override public void glBlendEquationSeparate( int a, int b ) { gl.glBlendEquationSeparate( a, b ); }
	@Override public void glBlendFuncSeparate( int a, int b, int c, int d ) { gl.glBlendFuncSeparate( a, b, c, d ); }
	@Override public void glBufferData( int a, int b, Buffer c, int d ) { gl.glBufferData( a, b, c, d ); }
	@Override public void glBufferSubData( int a, int b, int c, Buffer d ) { gl.glBufferSubData( a, b, c, d ); }
	@Override public int glCheckFramebufferStatus( int a ) { return gl.glCheckFramebufferStatus( a ); }
	@Override public void glCompileShader( int a ) { gl.glCompileShader( a ); }
	@Override public int glCreateProgram() { return gl.glCreateProgram(); }
	@Override public int glCreateShader( int a ) { return gl.glCreateShader( a ); }
	@Override public void glDeleteBuffer( int a ) { gl.glDeleteBuffer( a ); }
	@Override public void glDeleteBuffers( int a, IntBuffer b ) { gl.glDeleteBuffers( a, b ); }
	@Override public void glDeleteFramebuffer( int a ) { gl.glDeleteFramebuffer( a ); }
	@Override public void glDeleteFramebuffers( int a, IntBuffer b ) { gl.glDeleteFramebuffers( a, b ); }
	@Override public void glDeleteProgram( int a ) { gl.glDeleteProgram( a ); }
	@Override public void glDeleteRenderbuffer( int a ) { gl.glDeleteRenderbuffer( a ); }
	@Override public void glDeleteRenderbuffers( int a, IntBuffer b ) { gl.glDeleteRenderbuffers( a, b ); }
	@Override public void glDeleteShader( int a ) { gl.glDeleteShader( a ); }
	@Override public void glDetachShader( int a, int b ) { gl.glDetachShader( a, b ); }
	@Override public void glDisableVertexAttribArray( int a ) { gl.glDisableVertexAttribArray( a ); }
	@Override public void glDrawElements( int a, int b, int c, int d ) { gl.glDrawElements( a, b, c, d ); }
	@Override public void glEnableVertexAttribArray( int a ) { gl.glEnableVertexAttribArray( a ); }
	@Override public void glFramebufferRenderbuffer( int a, int b, int c, int d ) { gl.glFramebufferRenderbuffer( a, b, c, d ); }
	@Override public void glFramebufferTexture2D( int a, int b, int c, int d, int e ) { gl.glFramebufferTexture2D( a, b, c, d, e ); }
	@Override public int glGenBuffer() { return gl.glGenBuffer(); }
	@Override public void glGenBuffers( int a, IntBuffer b ) { gl.glGenBuffers( a, b ); }
	@Override public void glGenerateMipmap( int a ) { gl.glGenerateMipmap( a ); }
	@Override public int glGenFramebuffer() { return gl.glGenFramebuffer(); }
	@Override public void glGenFramebuffers( int a, IntBuffer b ) { gl.glGenFramebuffers( a, b ); }
	@Override public int glGenRenderbuffer() { return gl.glGenRenderbuffer(); }
	@Override public void glGenRenderbuffers( int a, IntBuffer b ) { gl.glGenRenderbuffers( a, b ); }
	@Override public String glGetActiveAttrib( int a, int b, IntBuffer c, IntBuffer d ) { return gl.glGetActiveAttrib( a, b, c, d ); }
	@Override public String glGetActiveUniform( int a, int b, IntBuffer c, IntBuffer d ) { return gl.glGetActiveUniform( a, b, c, d ); }
	@Override public void glGetAttachedShaders( int a, int b, Buffer c, IntBuffer d ) { gl.glGetAttachedShaders( a, b, c, d ); }
	@Override public int glGetAttribLocation( int a, String b ) { return gl.glGetAttribLocation( a, b ); }
	@Override public void glGetBooleanv( int a, Buffer b ) { gl.glGetBooleanv( a, b ); }
	@Override public void glGetBufferParameteriv( int a, int b, IntBuffer c ) { gl.glGetBufferParameteriv( a, b, c ); }
	@Override public void glGetFloatv( int a, FloatBuffer b ) { gl.glGetFloatv( a, b ); }
	@Override public void glGetFramebufferAttachmentParameteriv( int a, int b, int c, IntBuffer d ) { gl.glGetFramebufferAttachmentParameteriv( a, b, c, d ); }
	@Override public void glGetProgramiv( int a, int b, IntBuffer c ) { gl.glGetProgramiv( a, b, c ); }
	@Override public String glGetProgramInfoLog( int a ) { return gl.glGetProgramInfoLog( a ); }
	@Override public void glGetRenderbufferParameteriv( int a, int b, IntBuffer c ) { gl.glGetRenderbufferParameteriv( a, b, c ); }
	@Override public void glGetShaderiv( int a, int b, IntBuffer c ) { gl.glGetShaderiv( a, b, c ); }
	@Override public String glGetShaderInfoLog( int a ) { return gl.glGetShaderInfoLog( a ); }
	@Override public void glGetShaderPrecisionFormat( int a, int b, IntBuffer c, IntBuffer d ) { gl.glGetShaderPrecisionFormat( a, b, c, d ); }
	@Override public void glGetTexParameterfv( int a, int b, FloatBuffer c ) { gl.glGetTexParameterfv( a, b, c ); }
	@Override public void glGetTexParameteriv( int a, int b, IntBuffer c ) { gl.glGetTexParameteriv( a, b, c ); }
	@Override public void glGetUniformfv( int a, int b, FloatBuffer c ) { gl.glGetUniformfv( a, b, c ); }
	@Override public void glGetUniformiv( int a, int b, IntBuffer c ) { gl.glGetUniformiv( a, b, c ); }
	@Override public int glGetUniformLocation( int a, String b ) { return gl.glGetUniformLocation( a, b ); }
	@Override public void glGetVertexAttribfv( int a, int b, FloatBuffer c ) { gl.glGetVertexAttribfv( a, b, c ); }
	@Override public void glGetVertexAttribiv( int a, int b, IntBuffer c ) { gl.glGetVertexAttribiv( a, b, c ); }
	@Override public void glGetVertexAttribPointerv( int a, int b, Buffer c ) { gl.glGetVertexAttribPointerv( a, b, c ); }
	@Override public boolean glIsBuffer( int a ) { return gl.glIsBuffer( a ); }
	@Override public boolean glIsEnabled( int a ) { return gl.glIsEnabled( a ); }
	@Override public boolean glIsFramebuffer( int a ) { return gl.glIsFramebuffer( a ); }
	@Override public boolean glIsProgram( int a ) { return gl.glIsProgram( a ); }
	@Override public boolean glIsRenderbuffer( int a ) { return gl.glIsRenderbuffer( a ); }
	@Override public boolean glIsShader( int a ) { return gl.glIsShader( a ); }
	@Override public boolean glIsTexture( int a ) { return gl.glIsTexture( a ); }
	@Override public void glLinkProgram( int a ) { gl.glLinkProgram( a ); }
	@Override public void glReleaseShaderCompiler() { gl.glReleaseShaderCompiler(); }
	@Override public void glRenderbufferStorage( int a, int b, int c, int d ) { gl.glRenderbufferStorage( a, b, c, d ); }
	@Override public void glSampleCoverage( float a, boolean b ) { gl.glSampleCoverage( a, b ); }
	@Override public void glShaderBinary( int a, IntBuffer b, int c, Buffer d, int e ) { gl.glShaderBinary( a, b, c, d, e ); }
	@Override public void glShaderSource( int a, String b ) { gl.glShaderSource( a, b ); }
	@Override public void glStencilFuncSeparate( int a, int b, int c, int d ) { gl.glStencilFuncSeparate( a, b, c, d ); }
	@Override public void glStencilMaskSeparate( int a, int b ) { gl.glStencilMaskSeparate( a, b ); }
	@Override public void glStencilOpSeparate( int a, int b, int c, int d ) { gl.glStencilOpSeparate( a, b, c, d ); }
	@Override public void glTexParameterfv( int a, int b, FloatBuffer c ) { gl.glTexParameterfv( a, b, c ); }
	@Override public void glTexParameteri( int a, int b, int c ) { gl.glTexParameteri( a, b, c ); }
	@Override public void glTexParameteriv( int a, int b, IntBuffer c ) { gl.glTexParameteriv( a, b, c ); }
	@Override public void glUniform1f( int a, float b ) { gl.glUniform1f( a, b ); }
	@Override public void glUniform1fv( int a, int b, FloatBuffer c ) { gl.glUniform1fv( a, b, c ); }
	@Override public void glUniform1fv( int a, int b, float[] c, int d ) { gl.glUniform1fv( a, b, c, d ); }
	@Override public void glUniform1i( int a, int b ) { gl.glUniform1i( a, b ); }
	@Override public void glUniform1iv( int a, int b, IntBuffer c ) { gl.glUniform1iv( a, b, c ); }
	@Override public void glUniform1iv( int a, int b, int[] c, int d ) { gl.glUniform1iv( a, b, c, d ); }
	@Override public void glUniform2f( int a, float b, float c ) { gl.glUniform2f( a, b, c ); }
	@Override public void glUniform2fv( int a, int b, FloatBuffer c ) { gl.glUniform2fv( a, b, c ); }
	@Override public void glUniform2fv( int a, int b, float[] c, int d ) { gl.glUniform2fv( a, b, c, d ); }
	@Override public void glUniform2i( int a, int b, int c ) { gl.glUniform2i( a, b, c ); }
	@Override public void glUniform2iv( int a, int b, IntBuffer c ) { gl.glUniform2iv( a, b, c ); }
	@Override public void glUniform2iv( int a, int b, int[] c, int d ) { gl.glUniform2iv( a, b, c, d ); }
	@Override public void glUniform3f( int a, float b, float c, float d ) { gl.glUniform3f( a, b, c, d ); }
	@Override public void glUniform3fv( int a, int b, FloatBuffer c ) { gl.glUniform3fv( a, b, c ); }
	@Override public void glUniform3fv( int a, int b, float[] c, int d ) { gl.glUniform3fv( a, b, c, d ); }
	@Override public void glUniform3i( int a, int b, int c, int d ) { gl.glUniform3i( a, b, c, d ); }
	@Override public void glUniform3iv( int a, int b, IntBuffer c ) { gl.glUniform3iv( a, b, c ); }
	@Override public void glUniform3iv( int a, int b, int[] c, int d ) { gl.glUniform3iv( a, b, c, d ); }
	@Override public void glUniform4f( int a, float b, float c, float d, float e ) { gl.glUniform4f( a, b, c, d, e ); }
	@Override public void glUniform4fv( int a, int b, FloatBuffer c ) { gl.glUniform4fv( a, b, c ); }
	@Override public void glUniform4fv( int a, int b, float[] c, int d ) { gl.glUniform4fv( a, b, c, d ); }
	@Override public void glUniform4i( int a, int b, int c, int d, int e ) { gl.glUniform4i( a, b, c, d, e ); }
	@Override public void glUniform4iv( int a, int b, IntBuffer c ) { gl.glUniform4iv( a, b, c ); }
	@Override public void glUniform4iv( int a, int b, int[] c, int d ) { gl.glUniform4iv( a, b, c, d ); }
	@Override public void glUniformMatrix2fv( int a, int b, boolean c, FloatBuffer d ) { gl.glUniformMatrix2fv( a, b, c, d ); }
	@Override public void glUniformMatrix2fv( int a, int b, boolean c, float[] d, int e ) { gl.glUniformMatrix2fv( a, b, c, d, e ); }
	@Override public void glUniformMatrix3fv( int a, int b, boolean c, FloatBuffer d ) { gl.glUniformMatrix3fv( a, b, c, d ); }
	@Override public void glUniformMatrix3fv( int a, int b, boolean c, float[] d, int e ) { gl.glUniformMatrix3fv( a, b, c, d, e ); }
	@Override public void glUniformMatrix4fv( int a, int b, boolean c, FloatBuffer d ) { gl.glUniformMatrix4fv( a, b, c, d ); }
	@Override public void glUniformMatrix4fv( int a, int b, boolean c, float[] d, int e ) { gl.glUniformMatrix4fv( a, b, c, d, e ); }
	@Override public void glUseProgram( int a ) { gl.glUseProgram( a ); }
	@Override public void glValidateProgram( int a ) { gl.glValidateProgram( a ); }
	@Override public void glVertexAttrib1f( int a, float b ) { gl.glVertexAttrib1f( a, b ); }
	@Override public void glVertexAttrib1fv( int a, FloatBuffer b ) { gl.glVertexAttrib1fv( a, b ); }
	@Override public void glVertexAttrib2f( int a, float b, float c ) { gl.glVertexAttrib2f( a, b, c ); }
	@Override public void glVertexAttrib2fv( int a, FloatBuffer b ) { gl.glVertexAttrib2fv( a, b ); }
	@Override public void glVertexAttrib3f( int a, float b, float c, float d ) { gl.glVertexAttrib3f( a, b, c, d ); }
	@Override public void glVertexAttrib3fv( int a, FloatBuffer b ) { gl.glVertexAttrib3fv( a, b ); }
	@Override public void glVertexAttrib4f( int a, float b, float c, float d, float e ) { gl.glVertexAttrib4f( a, b, c, d, e ); }
	@Override public void glVertexAttrib4fv( int a, FloatBuffer b ) { gl.glVertexAttrib4fv( a, b ); }
	@Override public void glVertexAttribPointer( int a, int b, int c, boolean d, int e, Buffer f ) { gl.glVertexAttribPointer( a, b, c, d, e, f ); }
	@Override public void glVertexAttribPointer( int a, int b, int c, boolean d, int e, int f ) { gl.glVertexAttribPointer( a, b, c, d, e, f ); }
}
