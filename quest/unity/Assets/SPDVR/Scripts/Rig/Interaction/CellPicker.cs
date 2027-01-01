// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// Unknown: a cell the player has not seen. It is reported as such and tells nothing about what is there.
public enum PickKind : byte { None, Unknown, Floor, Wall, Object, Door, Heap, Char }

public struct Pick {
	public PickKind Kind;
	public int Cell;
	/// Actor id when Kind is Char, else -1.
	public int CharId;
	/// For a wall: the cell the ray came from. Otherwise the same as Cell.
	public int Front;
	/// Where the ray ends, world-root local space, and how far away that is in cells.
	public Vector3 Point;
	public float Distance;

	public bool Hit => Kind != PickKind.None;
	public bool SameTarget(in Pick o) => Kind == o.Kind && Cell == o.Cell && CharId == o.CharId;
	public static Pick Nothing(Vector3 end, float distance) =>
		new Pick { Kind = PickKind.None, Cell = -1, Front = -1, CharId = -1, Point = end, Distance = distance };
}

/// Finds what a pointing ray means. It walks the cell grid, so it needs no colliders and costs the same on any level.
/// Priority follows the original's click handling: characters, then heaps, then the terrain; but only what the ray
/// reaches before a wall or the floor stops it.
public static class CellPicker {
	public const float MaxDistance = 40; // cells
	/// Forgiveness for a hand that shakes: how much targets grow per cell of distance.
	const float Spread = 0.022f;

	/// Origin and direction in world-root local space; the direction must be normalised.
	/// includeHero: the hero's own body can be pointed at (diorama).
	/// past: a barrel or statue does not stop the ray if there is somewhere to go, or someone, behind it.
	public static Pick Cast(InteractionWorld w, Vector3 origin, Vector3 dir, bool includeHero, bool past = false) {
		Pick hit = CastTerrain(w, origin, dir);
		float reach = hit.Distance;
		if (past && hit.Kind == PickKind.Object && InteractionWorld.Scenery(w.Terrain[hit.Cell])) {
			Pick beyond = CastTerrain(w, origin, dir, true);
			reach = beyond.Distance;
			if (beyond.Kind == PickKind.Wall ? w.Valid(beyond.Front) && w.Known(beyond.Front) && w.Passable(beyond.Front) && beyond.Front != w.HeroCell
				: beyond.Hit && beyond.Kind != PickKind.Unknown) hit = beyond;
		}
		if (!includeHero && OnSelfDisc(w, hit)) {
			if (w.HeapAt(hit.Cell)) hit.Kind = PickKind.Heap;
			return hit;
		}
		// a character pressed against a wall still counts a little beyond the point where the ray ends
		float limit = reach + 0.05f;

		int best = -1;
		float bestT = 0, bestMiss = float.MaxValue;
		for (int i = 0; i < w.Chars.Count; i++) {
			PickChar c = w.Chars[i];
			if (c.Id == w.HeroId && !includeHero) continue;
			float half = Mathf.Clamp(c.Width * 0.5f, 0.28f, 1.2f), h = Mathf.Max(c.Height, 0.45f);
			if (!Box(origin, dir, c.Foot, half, h, limit, out float t, out float miss)) continue;
			// a direct hit beats a near miss; of two direct hits the nearer wins, of two near misses the closer one
			if (miss < bestMiss - 1e-4f || Mathf.Abs(miss - bestMiss) <= 1e-4f && t < bestT) {
				best = i; bestT = t; bestMiss = miss;
			}
		}
		if (best >= 0) {
			PickChar c = w.Chars[best];
			return new Pick { Kind = PickKind.Char, Cell = c.Cell, Front = c.Cell, CharId = c.Id,
				Point = origin + dir * bestT, Distance = bestT };
		}

		int bestHeap = -1;
		bestMiss = float.MaxValue;
		for (int i = 0; i < w.Heaps.Count; i++) {
			int cell = w.Heaps[i].Cell;
			if (!w.Valid(cell)) continue;
			if (!Box(origin, dir, w.Ground(cell), 0.32f, 0.32f, limit, out float t, out float miss)) continue;
			if (miss < bestMiss - 1e-4f || Mathf.Abs(miss - bestMiss) <= 1e-4f && t < bestT) {
				bestHeap = cell; bestT = t; bestMiss = miss;
			}
		}
		if (bestHeap >= 0)
			return new Pick { Kind = PickKind.Heap, Cell = bestHeap, Front = bestHeap, CharId = -1,
				Point = origin + dir * bestT, Distance = bestT };

		// the floor beside someone's feet: the game would act on whoever stands there, so say so
		if (hit.Kind != PickKind.None && hit.Kind != PickKind.Unknown && hit.Kind != PickKind.Wall) {
			int c = w.CharAt(hit.Cell);
			if (c >= 0) { hit.Kind = PickKind.Char; hit.CharId = w.Chars[c].Id; }
			else if (w.HeapAt(hit.Cell)) hit.Kind = PickKind.Heap;
		}
		return hit;
	}

	/// Whoever the hero can strike from his cell, or while he aims whoever he sees, can be pointed at through a wall's corner: in the
	/// original a click on the cell is enough. The hand is often in that corner or behind it while the eyes look past it.
	/// Nothing when nobody like that is in the ray.
	public static Pick CastPastWalls(InteractionWorld w, Vector3 origin, Vector3 dir) {
		int best = -1;
		float bestT = 0, bestMiss = float.MaxValue;
		for (int i = 0; i < w.Chars.Count; i++) {
			PickChar c = w.Chars[i];
			if (c.Id == w.HeroId || !(w.Targeting || w.CanAttack(c))) continue;
			if (!Box(origin, dir, c.Foot, Mathf.Clamp(c.Width * 0.5f, 0.28f, 1.2f), Mathf.Max(c.Height, 0.45f), MaxDistance, out float t, out float miss)) continue;
			if (miss < bestMiss - 1e-4f || Mathf.Abs(miss - bestMiss) <= 1e-4f && t < bestT) { best = i; bestT = t; bestMiss = miss; }
		}
		if (best < 0) return Pick.Nothing(origin + dir * MaxDistance, MaxDistance);
		PickChar who = w.Chars[best];
		return new Pick { Kind = PickKind.Char, Cell = who.Cell, Front = who.Cell, CharId = who.Id, Point = origin + dir * bestT, Distance = bestT };
	}

	/// Radius of the disc on the floor under the player that stands for the hero's own cell, in cells.
	public const float SelfRadius = 0.32f;
	/// The ray ends on that disc. Whoever stands beside it, however broad, does not take it away.
	public static bool OnSelfDisc(InteractionWorld w, in Pick p) =>
		p.Cell == w.HeroCell && p.Kind == PickKind.Floor && Geo.Flat(p.Point - w.Centre(p.Cell)).magnitude <= SelfRadius;

	/// Ray against an upright box standing on foot. Also accepts a miss within the hand-shake allowance and tells its size.
	static bool Box(Vector3 o, Vector3 d, Vector3 foot, float half, float height, float limit, out float t, out float miss) {
		miss = 0;
		if (Slab(o, d, foot, half, height, limit, out t)) return true;
		Vector3 centre = foot + new Vector3(0, height * 0.5f, 0);
		float along = Vector3.Dot(centre - o, d);
		if (along <= 0) return false;
		float grow = along * Spread;
		if (!Slab(o, d, foot - new Vector3(0, grow, 0), half + grow, height + 2 * grow, limit, out t)) return false;
		miss = Vector3.Cross(centre - o, d).magnitude;
		return true;
	}

	static bool Slab(Vector3 o, Vector3 d, Vector3 foot, float half, float height, float limit, out float t) {
		float near = 0, far = limit;
		t = 0;
		if (!Axis(o.x, d.x, foot.x - half, foot.x + half, ref near, ref far)) return false;
		if (!Axis(o.y, d.y, foot.y, foot.y + height, ref near, ref far)) return false;
		if (!Axis(o.z, d.z, foot.z - half, foot.z + half, ref near, ref far)) return false;
		t = near;
		return true;
	}

	static bool Axis(float o, float d, float lo, float hi, ref float near, ref float far) {
		if (Mathf.Abs(d) < 1e-7f) return o >= lo && o <= hi;
		float a = (lo - o) / d, b = (hi - o) / d;
		if (a > b) { float s = a; a = b; b = s; }
		if (a > near) near = a;
		if (b < far) far = b;
		return near <= far;
	}

	/// The first wall, door, furniture or floor along the ray.
	/// past: scenery stops it only where it ends at its foot.
	public static Pick CastTerrain(InteractionWorld w, Vector3 o, Vector3 d, bool past = false) {
		int x = Mathf.FloorToInt(o.x), y = Mathf.FloorToInt(-o.z); // y = row, growing towards -z
		float dRow = -d.z, oRow = -o.z;
		int stepX = d.x > 0 ? 1 : -1, stepY = dRow > 0 ? 1 : -1;
		float invX = Mathf.Abs(d.x) < 1e-7f ? float.PositiveInfinity : 1 / Mathf.Abs(d.x);
		float invY = Mathf.Abs(dRow) < 1e-7f ? float.PositiveInfinity : 1 / Mathf.Abs(dRow);
		float nextX = float.IsInfinity(invX) ? invX : (d.x > 0 ? x + 1 - o.x : o.x - x) * invX;
		float nextY = float.IsInfinity(invY) ? invY : (dRow > 0 ? y + 1 - oRow : oRow - y) * invY;

		float enter = 0;
		int previous = -1;
		bool first = true;
		while (enter < MaxDistance) {
			float leave = Mathf.Min(Mathf.Min(nextX, nextY), MaxDistance);
			if (w.Inside(x, y)) {
				int cell = x + y * w.Width;
				bool known = w.Known(cell);
				if (known) {
					float h = w.BlockHeight(cell);
					// the hand itself may be inside furniture; only what lies ahead can stop the ray
					if (h > 0 && !(past && InteractionWorld.Scenery(w.Terrain[cell]))) {
						byte t = w.Terrain[cell];
						float half = 0.5f - InteractionWorld.Inset(t);
						if (Slab(o, d, w.Centre(cell), half, h, leave + 1e-3f, out float at) && (at > 0 || !first)) {
							PickKind kind = SPDVR.Net.Terrain.IsDoor(t) ? PickKind.Door
								: SPDVR.Net.Terrain.IsWall(t) && w.IsInertWall(cell) ? PickKind.Wall : PickKind.Object;
							return At(kind, cell, previous < 0 ? cell : previous, o, d, at);
						}
					}
				}
				if (d.y < -1e-6f) {
					// water lies lower than the floor beside it; whoever comes from there meets the bank. A ray that is lower still
					// passes under the model from outside and meets nothing
					float floor = (Mathf.Min(0, w.FloorAt(cell)) - o.y) / d.y;
					if (floor >= 0 && floor < enter && previous >= 0 && o.y + d.y * enter >= Mathf.Min(0, w.FloorAt(previous)) - 1e-4f) floor = enter;
					if (floor >= enter - 1e-4f && floor <= leave + 1e-4f) {
						PickKind kind = !known ? PickKind.Unknown
							: SPDVR.Net.Terrain.IsDoor(w.Terrain[cell]) ? PickKind.Door
							: w.BlockHeight(cell) > 0 ? PickKind.Object : PickKind.Floor;
						return At(kind, cell, cell, o, d, Mathf.Max(0, floor));
					}
				}
				previous = cell;
			}
			if (leave >= MaxDistance) break;
			if (nextX < nextY) { enter = nextX; nextX += invX; x += stepX; }
			else { enter = nextY; nextY += invY; y += stepY; }
			first = false;
		}
		return Pick.Nothing(o + d * MaxDistance, MaxDistance);
	}

	static Pick At(PickKind kind, int cell, int front, Vector3 o, Vector3 d, float t) =>
		new Pick { Kind = kind, Cell = cell, Front = front, CharId = -1, Point = o + d * t, Distance = t };
}

/// Steadies the picked target. It holds on to a cell while the ray wavers over its edge, and remembers the last
/// moments so that the jerk of pulling the trigger does not change what was aimed at.
public sealed class HoverTracker {
	const float Hold = 0.07f;      // cells
	const float LookBack = 0.055f; // seconds
	const int Size = 32;
	readonly Pick[] picks = new Pick[Size];
	readonly float[] times = new float[Size];
	int count, head;

	public Pick Current { get; private set; }

	public HoverTracker() { Clear(); }
	public void Clear() { count = head = 0; Current = Pick.Nothing(Vector3.zero, 0); }

	public void Add(InteractionWorld w, Pick p, float time) {
		Pick last = Current;
		if (p.Kind == PickKind.Floor && last.Kind == PickKind.Floor && p.Cell != last.Cell && w.Valid(last.Cell)
			&& w.Adjacent(p.Cell, last.Cell)) {
			Vector3 off = p.Point - w.Centre(last.Cell);
			if (Mathf.Abs(off.x) < 0.5f + Hold && Mathf.Abs(off.z) < 0.5f + Hold) { p.Cell = last.Cell; p.Front = last.Cell; }
		}
		Current = p;
		picks[head] = p; times[head] = time;
		head = (head + 1) % Size;
		if (count < Size) count++;
	}

	/// What was aimed at some time ago, at most as far back as the hand has been pointing.
	public Pick Ago(float now, float seconds) {
		Pick p = Current;
		for (int i = 1; i <= count; i++) {
			int k = (head - i + Size) % Size;
			if (now - times[k] > seconds + 0.1f) break;
			p = picks[k];
			if (now - times[k] >= seconds) break;
		}
		return p;
	}

	/// What was aimed at just before the trigger moved. A character that moved since is followed.
	public Pick BeforeTrigger(InteractionWorld w, float now) {
		Pick p = Ago(now, LookBack);
		// swinging onto a target and clicking at once: trust the present
		if (p.Kind == PickKind.None) p = Current;
		if (p.Kind == PickKind.Char) {
			for (int i = 0; i < w.Chars.Count; i++)
				if (w.Chars[i].Id == p.CharId) { p.Cell = p.Front = w.Chars[i].Cell; return p; }
			return Current;
		}
		return p;
	}
}
}
