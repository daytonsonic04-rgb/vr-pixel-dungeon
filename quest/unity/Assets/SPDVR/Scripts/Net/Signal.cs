// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SPDVR.Net {

/// An event whose subscribers are isolated from each other: one that throws is logged, the rest still run.
/// Firing allocates nothing. Subscribing or unsubscribing while it fires is allowed.
public sealed class Signal {
	readonly List<Action> list = new List<Action>();
	public void Add(Action a) { if (a != null) list.Add(a); }
	public void Remove(Action a) { int i = list.IndexOf(a); if (i >= 0) list[i] = null; }
	public void Fire() {
		int n = list.Count;
		bool holes = false;
		for (int i = 0; i < n; i++) {
			var a = list[i];
			if (a == null) { holes = true; continue; }
			try { a(); } catch (Exception e) { Debug.LogException(e); }
		}
		if (holes) list.RemoveAll(IsNull);
	}
	static readonly Predicate<Action> IsNull = a => a == null;
}

/// See <see cref="Signal"/>.
public sealed class Signal<T> {
	readonly List<Action<T>> list = new List<Action<T>>();
	public void Add(Action<T> a) { if (a != null) list.Add(a); }
	public void Remove(Action<T> a) { int i = list.IndexOf(a); if (i >= 0) list[i] = null; }
	public void Fire(T v) {
		int n = list.Count;
		bool holes = false;
		for (int i = 0; i < n; i++) {
			var a = list[i];
			if (a == null) { holes = true; continue; }
			try { a(v); } catch (Exception e) { Debug.LogException(e); }
		}
		if (holes) list.RemoveAll(IsNull);
	}
	static readonly Predicate<Action<T>> IsNull = a => a == null;
}
}
