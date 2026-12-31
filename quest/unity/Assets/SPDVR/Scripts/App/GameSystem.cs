// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.App {

/// One independent part of the client. Create everything from code in Init; never touch another area's objects except
/// through the interfaces in GameContext. Systems run in the order of Order, then of registration.
public abstract class GameSystem {
	/// Suggested: 0 rig and input, 100 world, 200 actors, 300 fx, 400 ui, 500 audio, 900 tools.
	public virtual int Order => 100;
	/// Skips the frame in which a floor arrives. Reading its messages is work enough for one frame, and the view is black.
	public virtual bool WaitsForFloor => false;
	protected GameContext Ctx { get; private set; }
	protected GameState State => Ctx.State;

	internal void Attach(GameContext ctx) { Ctx = ctx; }

	/// Called once, before the first tick arrives. Subscribe to State's signals here. Services other systems provide
	/// may not exist yet: ask for them in Start or later.
	public virtual void Init() { }
	/// Called once after every system was initialised.
	public virtual void Start() { }
	/// Every rendered frame, after new game ticks were applied.
	public virtual void Update(float dt) { }
	/// Every rendered frame after all Update calls; the head and hands have their final pose for this frame.
	public virtual void LateUpdate(float dt) { }
	public virtual void Dispose() { }
}

/// What systems share.
public sealed class GameContext {
	public readonly LaunchOptions Options;
	public readonly GameState State;
	/// Sends player input to the game.
	public readonly BridgeClient Client;
	public readonly GameTextures Textures;
	public readonly UiSurface Ui;
	/// Parent of all persistent objects outside the world and the rig.
	public readonly Transform Scene;
	public readonly HostLauncher Host;

	readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

	public GameContext(LaunchOptions options, GameState state, BridgeClient client, GameTextures textures, UiSurface ui, Transform scene, HostLauncher host) {
		Options = options; State = state; Client = client; Textures = textures; Ui = ui; Scene = scene; Host = host;
	}

	/// Offers an implementation of an interface to the other areas. The last one registered wins, so a real
	/// implementation replaces a placeholder simply by being registered later.
	public void Provide<T>(T service) where T : class { services[typeof(T)] = service; }

	/// The provider of an interface, or null. Cache it in Start.
	public T Get<T>() where T : class => services.TryGetValue(typeof(T), out var s) ? (T)s : null;
}

/// Collects the systems of all areas.
public sealed class SystemList {
	internal readonly List<GameSystem> Items = new List<GameSystem>();
	public void Add(GameSystem s) { Items.Add(s); }
}
}
