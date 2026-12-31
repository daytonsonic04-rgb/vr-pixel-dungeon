// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;

namespace SPDVR.Rig.Interaction {

/// A guess of the way the hero will walk, drawn as dots. Only a hint: the game finds the real path itself.
/// It uses nothing but cells the player already knows.
public sealed class PathHint {
	/// Cells from the one after the hero to the target. Empty when no way is known.
	public readonly List<int> Cells = new List<int>(64);
	int[] from = System.Array.Empty<int>();
	int[] stamp = System.Array.Empty<int>();
	int[] queue = System.Array.Empty<int>();
	int run, lastStart = -1, lastTarget = -1, lastLevel = -1;
	uint lastTick;

	public void Clear() { Cells.Clear(); lastTarget = lastStart = -1; }

	/// Recomputes when the start, the target or the level changed, and now and then as characters move.
	public void Update(InteractionWorld w, int start, int target) {
		if (start == lastStart && target == lastTarget && w.LevelSerial == lastLevel && w.Tick - lastTick < 30) return;
		lastStart = start; lastTarget = target; lastLevel = w.LevelSerial; lastTick = w.Tick;
		Find(w, start, target);
	}

	void Find(InteractionWorld w, int start, int target) {
		Cells.Clear();
		int n = w.Flags.Length;
		if (!w.Valid(start) || !w.Valid(target) || start == target || !w.Known(target)) return;
		if (from.Length < n) { from = new int[n]; stamp = new int[n]; queue = new int[n]; run = 0; }
		run++;
		// characters in view are walked around, as the game does
		for (int i = 0; i < w.Chars.Count; i++) {
			int c = w.Chars[i].Cell;
			if (w.Valid(c) && c != target) stamp[c] = run;
		}
		int head = 0, tail = 0;
		stamp[start] = run; from[start] = -1; queue[tail++] = start;
		bool found = false;
		while (head < tail && !found) {
			int c = queue[head++], cx = c % w.Width, cy = c / w.Width;
			for (int k = 0; k < 8; k++) {
				int x = cx + StickStepper.Dx[k], y = cy + StickStepper.Dy[k];
				if (!w.Inside(x, y)) continue;
				int m = x + y * w.Width;
				if (stamp[m] == run) continue;
				if (m != target && (!w.Known(m) || !w.Passable(m))) continue;
				stamp[m] = run; from[m] = c;
				if (m == target) { found = true; break; }
				queue[tail++] = m;
			}
		}
		if (!found) return;
		for (int c = target; c != start && c >= 0; c = from[c]) Cells.Add(c);
		Cells.Reverse();
	}
}

/// Where a thrown item or a bolt would stop, for the aiming preview. It follows the line of the original's
/// Ballistica over cells the player knows; the game decides the real outcome.
public static class AimTrace {
	/// Cell where the flight from a to b ends. Unknown cells count as open so that the preview gives nothing away.
	public static int Stop(InteractionWorld w, int a, int b) {
		if (!w.Valid(a) || !w.Valid(b) || a == b) return b;
		int dx = b % w.Width - a % w.Width, dy = b / w.Width - a / w.Width;
		int sx = dx > 0 ? 1 : -1, sy = dy > 0 ? w.Width : -w.Width;
		if (dx < 0) dx = -dx;
		if (dy < 0) dy = -dy;
		int stepA = dx > dy ? sx : sy, stepB = dx > dy ? sy : sx;
		int dA = dx > dy ? dx : dy, dB = dx > dy ? dy : dx;
		int cell = a, err = dA / 2, previous = a;
		for (int i = 0; i <= dA; i++) {
			if (!w.Valid(cell)) return previous;
			if (cell != a && w.Known(cell)) {
				if (w.CharAt(cell) >= 0) return cell;
				byte t = w.Terrain[cell];
				// 0.5 counts: the tabletop model cuts everything solid down to that height. Wells and pedestals are lower.
				bool solid = SPDVR.Net.Terrain.IsWall(t) ? t != SPDVR.Net.Terrain.UNLOCKED_EXIT : w.BlockHeight(cell) >= 0.5f;
				if (solid) return t == SPDVR.Net.Terrain.DOOR ? cell : previous;
			}
			if (cell == b) return cell;
			previous = cell;
			cell += stepA;
			err += dB;
			if (err >= dA) { err -= dA; cell += stepB; }
		}
		return b;
	}
}
}
