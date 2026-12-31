// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// How far one can see from a point before something solid is in the way. Pure logic on the level's terrain.
public static class WallProbe {
	/// Rooms are taken as columns: everything as tall as a wall blocks at any height.
	public static bool Solid(LevelState l, int x, int y) {
		if (!l.Inside(x, y)) return true;
		byte t = l.Terrain[l.Cell(x, y)];
		return Terrain.IsWall(t) || Terrain.IsDoor(t) && t != Terrain.OPEN_DOOR || t == Terrain.BARRICADE
			|| t == Terrain.MINE_CRYSTAL || t == Terrain.MINE_BOULDER || t == Terrain.STATUE || t == Terrain.STATUE_SP;
	}

	/// Distance in cells along dir (in world-root space, normalised) from p to the first solid cell, at most max.
	/// The cell one stands in never counts, for example an open door that closed.
	public static float Clear(LevelState l, Vector3 p, Vector3 dir, float max) {
		if (l == null) return max;
		float px = p.x, py = -p.z, dx = dir.x, dy = -dir.z;
		int x = Mathf.FloorToInt(px), y = Mathf.FloorToInt(py);
		int sx = dx > 0 ? 1 : -1, sy = dy > 0 ? 1 : -1;
		float stepX = Mathf.Abs(dx) < 1e-6f ? float.MaxValue : Mathf.Abs(1 / dx), stepY = Mathf.Abs(dy) < 1e-6f ? float.MaxValue : Mathf.Abs(1 / dy);
		float nextX = stepX == float.MaxValue ? float.MaxValue : (dx > 0 ? x + 1 - px : px - x) * stepX;
		float nextY = stepY == float.MaxValue ? float.MaxValue : (dy > 0 ? y + 1 - py : py - y) * stepY;
		for (int i = 0; i < 64; i++) {
			float t;
			if (nextX < nextY) { t = nextX; nextX += stepX; x += sx; } else { t = nextY; nextY += stepY; y += sy; }
			if (t >= max) return max;
			if (Solid(l, x, y)) return t;
		}
		return max;
	}

	/// How much of its distance a panel may keep so that its middle and both sides stay before the walls: 0..1.
	/// Positions in world-root space; cell is metres per cell; the margin is in metres.
	public static float Share(LevelState l, Vector3 eye, Vector3 middle, Vector3 left, Vector3 right, float cell, float margin) =>
		Mathf.Min(One(l, eye, middle, cell, margin), Mathf.Min(One(l, eye, left, cell, margin), One(l, eye, right, cell, margin)));

	static float One(LevelState l, Vector3 eye, Vector3 at, float cell, float margin) {
		Vector3 d = at - eye;
		float length = d.magnitude;
		if (length < 1e-4f) return 1;
		float need = length + margin / cell;
		float clear = Clear(l, eye, d / length, need);
		return clear >= need ? 1 : Mathf.Max(0, clear - margin / cell) / length;
	}
}
}
