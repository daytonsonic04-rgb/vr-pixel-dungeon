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

import com.badlogic.gdx.Net;
import com.badlogic.gdx.net.NetJavaImpl;
import com.badlogic.gdx.net.NetJavaServerSocketImpl;
import com.badlogic.gdx.net.NetJavaSocketImpl;
import com.badlogic.gdx.net.ServerSocket;
import com.badlogic.gdx.net.ServerSocketHints;
import com.badlogic.gdx.net.Socket;
import com.badlogic.gdx.net.SocketHints;

/** The same as libGDX's AndroidNet, which cannot be used as it needs an AndroidApplication. */
class HostNet implements Net {

	interface UriOpener {
		boolean open( String uri );
	}

	private final NetJavaImpl http = new NetJavaImpl( 2 );
	private final UriOpener opener;

	HostNet( UriOpener opener ) {
		this.opener = opener;
	}

	@Override
	public void sendHttpRequest( HttpRequest request, HttpResponseListener listener ) {
		http.sendHttpRequest( request, listener );
	}

	@Override
	public void cancelHttpRequest( HttpRequest request ) {
		http.cancelHttpRequest( request );
	}

	@Override
	public boolean isHttpRequestPending( HttpRequest request ) {
		return http.isHttpRequestPending( request );
	}

	@Override
	public ServerSocket newServerSocket( Protocol protocol, String hostname, int port, ServerSocketHints hints ) {
		return new NetJavaServerSocketImpl( protocol, hostname, port, hints );
	}

	@Override
	public ServerSocket newServerSocket( Protocol protocol, int port, ServerSocketHints hints ) {
		return new NetJavaServerSocketImpl( protocol, port, hints );
	}

	@Override
	public Socket newClientSocket( Protocol protocol, String host, int port, SocketHints hints ) {
		return new NetJavaSocketImpl( protocol, host, port, hints );
	}

	@Override
	public boolean openURI( String uri ) {
		return opener.open( uri );
	}
}
