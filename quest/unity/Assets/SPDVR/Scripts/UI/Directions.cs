// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.UI {

/// What a direction icon stands for; the order is that in which they get their places.
public enum DirectionClass : byte { Way, Enemy, Friend, Thing }

/// The colour of its arrow: white; an enemy in view that has not noticed the hero; one that sees him.
public enum DirectionTone : byte { Plain, Unaware, Sees }

/// Something on this floor that the player has seen and may want to go to.
public struct DirectionThing {
	public long Key;          // the same for as long as it is the same thing
	public DirectionClass Class;
	public DirectionTone Tone;
	public int Cell;
	public TexFrame Frame;
	public string Name;
	public int Steps;         // blocks from the hero as the game counts them, where a diagonal step is one
	public float Distance;    // cells as the crow flies, for what is nearer
	public float Bearing;     // degrees clockwise from the dungeon's north, -180..180
	public bool Here;         // in the hero's own cell: no direction; it stands where the player faces
}

/// Collects them from the game's state. It knows no more than the original's map has shown: items and ways the game keeps
/// on that map, and creatures, friend or foe, which it does not keep, at the place where they were last seen. Pure logic.
public sealed class DirectionFinder {
	/// So near, in cells, one sees that an enemy is no longer where it was.
	const float GoneRadius = 2.5f;
	const int ForSale = 1; // Heap.Type of the game

	/// Left: its cell has been out of view since.
	/// So many frames in a row it must be missing where one looks: what is in view is told a little later than who is seen.
	public const int GoneFrames = 30;
	sealed class Memory { public SightState Seen; public bool Now, Left; public int Missing; }
	readonly Dictionary<int, Memory> enemies = new Dictionary<int, Memory>();
	readonly List<int> gone = new List<int>();
	LevelState level;
	int here;

	public readonly List<DirectionThing> Things = new List<DirectionThing>(64);

	public void Clear() { enemies.Clear(); Things.Clear(); level = null; }

	/// eye: in the space of the world's root, in cells; front: where the player faces in that space, degrees. To be called also
	/// while nothing is shown, or the enemies that come and die meanwhile are missed.
	public void Collect(GameState s, Vector3 eye, float front) {
		if (s.Level != level) { Clear(); level = s.Level; }
		Things.Clear();
		if (level == null) return;
		here = s.Hero != null ? s.Hero.Cell : -1;
		for (int i = 0; i < s.Ways.Count; i++) {
			var w = s.Ways[i];
			Add(DirectionClass.Way, w.Cell, w.Cell, DirectionTone.Plain, w.Frame, w.Name, eye, front);
		}
		for (int i = 0; i < s.Heaps.Count; i++) {
			var h = s.Heaps[i];
			if (h.Type == ForSale) continue; // a shop would fill the view; its keeper leads there
			// what is hidden is drawn nearly invisible: the player has to find it
			if (!s.VisualById.TryGetValue(h.VisualId, out var v) || (v.Mul & 255) < 128) continue;
			Add(DirectionClass.Thing, h.Cell, h.Cell, DirectionTone.Plain, v.Frame, h.Title, eye, front);
		}

		foreach (var e in enemies) e.Value.Now = false;
		for (int i = 0; i < s.Sights.Count; i++) {
			var x = s.Sights[i];
			// a disguised mimic: in every respect what a chest is above
			if (x.Chest) { Add(DirectionClass.Thing, x.Cell, x.Cell, DirectionTone.Plain, x.Frame, x.Name, eye, front); continue; }
			if (!enemies.TryGetValue(x.Id, out var m)) enemies.Add(x.Id, m = new Memory());
			m.Seen = x; m.Now = true; m.Left = false; m.Missing = 0;
		}
		gone.Clear();
		foreach (var e in enemies) {
			var x = e.Value.Seen;
			if (!level.Valid(x.Cell) || s.CharById.TryGetValue(e.Key, out var c) && (c.Has(CharFlags.Dying) || c.Has(CharFlags.Invisible) || (c.Kind != CharKind.Enemy) != x.Friend)) { gone.Add(e.Key); continue; }
			bool view = level.Visible(x.Cell);
			if (!e.Value.Now) {
				if (!view) { e.Value.Left = true; e.Value.Missing = 0; }
				else if ((e.Value.Left || Flat(x.Cell, eye) < GoneRadius || !WayOut(x.Cell)) && ++e.Value.Missing >= GoneFrames) { gone.Add(e.Key); continue; }
			}
			var tone = !e.Value.Now ? DirectionTone.Plain : x.Sees && x.Noticed ? DirectionTone.Sees : view && !x.Sensed && !x.Friend ? DirectionTone.Unaware : DirectionTone.Plain;
			Add(x.Friend ? DirectionClass.Friend : DirectionClass.Enemy, e.Key, x.Cell, tone, x.Frame, x.Name, eye, front);
		}
		for (int i = 0; i < gone.Count; i++) enemies.Remove(gone[i]);
	}

	/// Whether it can have stepped out of view from there; if not, it is simply gone.
	bool WayOut(int cell) {
		int cx = cell % level.Width, cy = cell / level.Width;
		for (int y = cy - 2; y <= cy + 2; y++) for (int x = cx - 2; x <= cx + 2; x++)
			if (level.Inside(x, y) && !level.Visible(level.Cell(x, y)) && !WallProbe.Solid(level, x, y)) return true;
		return false;
	}

	float Flat(int cell, Vector3 eye) {
		Vector3 d = Coords.CellCentre(cell, level.Width) - eye;
		return Mathf.Sqrt(d.x * d.x + d.z * d.z);
	}

	void Add(DirectionClass cls, int id, int cell, DirectionTone tone, in TexFrame frame, string name, Vector3 eye, float front) {
		if (!level.Valid(cell) || !level.Known(cell) || frame.W <= 0 || frame.H <= 0) return;
		Vector3 d = Coords.CellCentre(cell, level.Width) - eye;
		float far = Flat(cell, eye);
		Things.Add(new DirectionThing {
			Key = (long)cls << 32 | (uint)id, Class = cls, Tone = tone, Cell = cell, Frame = frame, Name = name, Distance = far,
			Steps = here < 0 ? Mathf.RoundToInt(far) : Mathf.Max(Mathf.Abs(cell % level.Width - here % level.Width), Mathf.Abs(cell / level.Width - here / level.Width)),
			Here = cell == here, Bearing = LazyFollow.Wrap(cell == here ? front : UiPose.YawOf(d))
		});
	}
}

/// Gives the things their places around the player. In view each stands at its true bearing, or as little beside it as it
/// takes not to overlap; where that is too much, in a second or third tier above. What is out of view gathers in a clump of
/// small circles at that side of the view. Nothing changes its place, tier or side without a clear reason. Angles in
/// degrees; X and the head's yaw clockwise from the dungeon's north. Pure logic.
public sealed class DirectionRing {
	public const int Tiers = 3;
	/// More than any floor has; the farthest items would be left out.
	public const int Most = 240;
	/// Between the middles of two icons as the eye sees it, and from tier to tier.
	public const float Spacing = 3.75f, TierStep = 5.1f;
	/// The same as a bearing: lower tiers are smaller circles.
	static readonly float[] step = { Spacing / 0.75f, Spacing / 0.8f, Spacing / 0.85f };
	public static float StepOf(int tier) => step[tier];
	const float Off = 12, Slack = 1.5f;      // so far from its bearing an icon may stand before it moves up
	const float HoldBearing = 3, HoldCells = 0.75f; // changes smaller than this do not change the order
	const float Still = 0.3f;                // smaller moves are not made

	/// Where the view ends for icons: of the lowest tier, and of those at the height of a clump, which needs its place.
	public const float Edge = 32, UpperEdge = 16, EdgeSlack = 2;
	const float BackSlack = 15;              // so far past straight behind before one changes sides
	/// Circles shown per side, those that matter most; the others appear as one turns.
	public const int Shown = 13;
	/// Under each circle there is room for its distance: rows are farther apart than columns.
	public const float ClumpSize = 0.78f, ClumpOuter = 31, ClumpStep = 3, ClumpRow = 4, ClumpCos = 0.84f;
	const float HoldSeconds = 3;             // so long an icon waits under a ray; a hand that merely rests must not keep it from its place
	const float MoveSeconds = 0.3f, PulseSeconds = 1.2f;

	public sealed class Slot {
		public DirectionThing Thing;
		public int Tier;
		public float X;             // its place on the ring
		public float Alpha;
		public bool Out;            // out of view: it is or goes into the clump
		public int Side;            // 0 left, 1 right
		public int Index;           // in the clump
		public float Clumped;       // 0 on the ring .. 1 in the clump
		public float Rel;           // bearing of the thing from where the head points
		/// Where it is drawn: degrees from where the head points, and over the lowest tier.
		public float Yaw, Lift;
		public float Arrow;         // 0 up, 90 right
		public float Pulse;         // 1 .. 0 after an enemy noticed the hero behind his back
		internal float Bearing, Far, Target, AtX, AtY; // the first two are what the order goes by
		internal float Value, Weight;
		internal bool Kept, Placed, Pinned, Set;
	}
	public readonly List<Slot> Slots = new List<Slot>(64);
	/// How many things are out of view at the left and right.
	public readonly int[] Count = new int[2];
	/// A clump moves down, into the height of the lowest tier, where a panel hangs at its own. Set by the caller.
	public readonly bool[] Low = new bool[2];
	/// The middle of such a clump over the lowest tier: as far down as that panel reaches.
	public readonly float[] LowLift = { 2.4f, 2.4f };
	readonly float[] low = new float[2], lowLift = { 2.4f, 2.4f };

	readonly Dictionary<long, Slot> byKey = new Dictionary<long, Slot>();
	readonly Stack<Slot> pool = new Stack<Slot>();
	readonly List<Slot> line = new List<Slot>(64), order = new List<Slot>(64);
	readonly List<Slot>[] tiers = { new List<Slot>(64), new List<Slot>(64), new List<Slot>(64) };
	float[] sum = new float[64], weight = new float[64], xs = new float[64];
	int[] count = new int[64];
	float assignIn, heldA, heldB;
	long lastA = -1, lastB = -1;
	bool fresh = true;

	public void Clear() {
		for (int i = 0; i < Slots.Count; i++) pool.Push(Slots[i]);
		Slots.Clear(); byKey.Clear();
		Count[0] = Count[1] = 0; low[0] = low[1] = 0;
		fresh = true;
	}

	/// head: where it points; a, b: keys of the icons under the two rays, which stand still for a while, or -1. cells: radius of the ring.
	public void Update(List<DirectionThing> things, float head, float dt, long a = -1, long b = -1, float cells = 0.38f) {
		heldA = a == lastA ? heldA + dt : 0; lastA = a;
		heldB = b == lastB ? heldB + dt : 0; lastB = b;
		bool changed = Take(things, heldA < HoldSeconds ? a : -1, heldB < HoldSeconds ? b : -1);
		if ((assignIn -= dt) <= 0) changed = true;
		if (changed) { assignIn = 0.25f; Assign(); }
		Arrange(dt);
		Gather(head, dt);
		for (int i = 0; i < Slots.Count; i++) Finish(Slots[i], head, dt, cells);
		fresh = false;
	}

	// ---------------------------------------------------------------- the ring

	bool Take(List<DirectionThing> things, long a, long b) {
		bool changed = false;
		for (int i = 0; i < Slots.Count; i++) { var s = Slots[i]; s.Kept = false; s.Pinned = s.Thing.Key == a || s.Thing.Key == b; }
		int n = Mathf.Min(things.Count, Most);
		for (int i = 0; i < n; i++) { // ways, things and enemies come in this order; only on a floor beyond all measure is it cut
			var t = things[things.Count > Most && i >= Most / 2 ? things.Count - Most + i : i];
			if (!byKey.TryGetValue(t.Key, out var s)) {
				s = pool.Count > 0 ? pool.Pop() : new Slot();
				s.Placed = s.Pinned = s.Set = s.Out = false; s.Alpha = s.Clumped = s.Pulse = 0; s.Tier = 0; s.Index = 0;
				s.Bearing = t.Bearing; s.Far = t.Distance;
				s.Thing = t; s.Thing.Tone = DirectionTone.Plain; // so that one that sees the hero from the start counts as news
				Slots.Add(s); byKey.Add(t.Key, s);
				changed = true;
			}
			if (!fresh && t.Tone == DirectionTone.Sees && s.Thing.Tone != DirectionTone.Sees) s.Pulse = 1;
			s.Thing = t; s.Kept = true;
			float d = LazyFollow.Wrap(t.Bearing - s.Bearing);
			if (Mathf.Abs(d) > HoldBearing) s.Bearing = LazyFollow.Wrap(t.Bearing - Mathf.Sign(d) * HoldBearing);
			d = t.Distance - s.Far;
			if (Mathf.Abs(d) > HoldCells) s.Far = t.Distance - Mathf.Sign(d) * HoldCells;
		}
		for (int i = Slots.Count - 1; i >= 0; i--) {
			var s = Slots[i];
			if (s.Kept) continue;
			byKey.Remove(s.Thing.Key); pool.Push(s); Slots.RemoveAt(i);
			changed = true;
		}
		return changed;
	}

	static readonly System.Comparison<Slot> byNeed = (p, q) => {
		if (p == q) return 0;
		if (p.Pinned != q.Pinned) return p.Pinned ? -1 : 1;
		bool x = p.Thing.Class == DirectionClass.Thing, y = q.Thing.Class == DirectionClass.Thing;
		if (x != y) return x ? 1 : -1;
		// who is in a lower tier stays there unless another is clearly nearer
		float d = p.Far + (p.Placed ? 2 * p.Tier : 0) - q.Far - (q.Placed ? 2 * q.Tier : 0);
		return d != 0 ? d < 0 ? -1 : 1 : p.Thing.Key.CompareTo(q.Thing.Key);
	};
	static readonly System.Comparison<Slot> byBearing = (p, q) => p == q ? 0 : p.Bearing != q.Bearing ? p.Bearing < q.Bearing ? -1 : 1 : p.Thing.Key.CompareTo(q.Thing.Key);
	static readonly System.Comparison<Slot> byRank = (p, q) => {
		if (p == q) return 0;
		int x = Rank(p), y = Rank(q);
		return x != y ? x - y : p.Far != q.Far ? p.Far < q.Far ? -1 : 1 : p.Thing.Key.CompareTo(q.Thing.Key);
	};
	static int Rank(Slot s) => s.Thing.Class == DirectionClass.Enemy ? s.Thing.Tone == DirectionTone.Sees ? 0 : 1 : s.Thing.Class == DirectionClass.Way ? 2 : s.Thing.Class == DirectionClass.Friend ? 3 : 4;

	/// Few enough for a sort that needs no memory of its own; they are nearly in order from one time to the next.
	static void Sort(List<Slot> l, System.Comparison<Slot> by) {
		for (int i = 1; i < l.Count; i++) {
			var s = l[i];
			int k = i - 1;
			for (; k >= 0 && by(l[k], s) > 0; k--) l[k + 1] = l[k];
			l[k + 1] = s;
		}
	}

	/// The tier of each: the lowest in which nobody has to stand too far off.
	void Assign() {
		order.Clear(); order.AddRange(Slots);
		Sort(order, byNeed);
		for (int t = 0; t < Tiers; t++) tiers[t].Clear();
		for (int i = 0; i < order.Count; i++) {
			var s = order[i];
			int best = s.Tier;
			if (!s.Pinned) {
				float least = float.MaxValue;
				for (int t = 0; t < Tiers; t++) {
					if ((tiers[t].Count + 1) * step[t] > 359) continue;
					float worst = Worst(t, s);
					if (worst <= Off + (s.Placed && s.Tier == t ? Slack : -Slack)) { best = t; break; }
					if (worst < least - 2) { least = worst; best = t; }
				}
			}
			if (best != s.Tier) { s.Tier = best; s.Placed = false; s.Alpha = s.Clumped > 0.5f ? s.Alpha : 0; }
			tiers[best].Add(s);
		}
		for (int t = 0; t < Tiers; t++) Sort(tiers[t], byBearing);
	}

	float Worst(int t, Slot with) {
		line.Clear(); line.AddRange(tiers[t]); line.Add(with);
		Sort(line, byBearing);
		for (int i = 0; i < line.Count; i++) { line[i].Value = line[i].Thing.Bearing; line[i].Weight = 1; }
		Cut(line);
		Spread(line, step[t]);
		float worst = 0;
		for (int i = 0; i < line.Count; i++) worst = Mathf.Max(worst, Mathf.Abs(LazyFollow.Wrap(line[i].Value - line[i].Thing.Bearing)));
		return worst;
	}

	void Arrange(float dt) {
		float k = 1 - Mathf.Exp(-dt * 9);
		for (int t = 0; t < Tiers; t++) {
			line.Clear(); line.AddRange(tiers[t]);
			if (line.Count == 0) continue;
			Sort(line, byBearing);
			for (int i = 0; i < line.Count; i++) {
				var s = line[i];
				bool hold = s.Pinned && s.Placed;
				s.Value = hold ? s.X : s.Thing.Bearing; s.Weight = hold ? 1e4f : 1;
			}
			Cut(line);
			Spread(line, step[t]);
			for (int i = 0; i < line.Count; i++) {
				var s = line[i];
				float want = LazyFollow.Wrap(s.Value);
				if (!s.Placed || Mathf.Abs(LazyFollow.Wrap(want - s.Target)) > Still) s.Target = want;
				if (!s.Placed) { s.Placed = true; s.X = s.Target; }
				float d = LazyFollow.Wrap(s.Target - s.X);
				s.Value = s.Pinned ? s.X : Mathf.Abs(d) < 0.02f ? s.Target : s.X + d * k;
			}
			Spread(line, step[t]); // on the way, too, they keep their distance
			for (int i = 0; i < line.Count; i++) {
				var s = line[i];
				float x = LazyFollow.Wrap(s.Value);
				if (Mathf.Abs(LazyFollow.Wrap(x - s.X)) > step[t] * 0.5f) s.Alpha = Mathf.Min(s.Alpha, 0.3f); // two step past each other
				s.X = x;
			}
		}
	}

	/// Turns the line so that it begins behind the widest gap of the circle.
	void Cut(List<Slot> l) {
		int n = l.Count, at = 0;
		float widest = -1;
		for (int i = 0; i < n; i++) {
			float gap = l[i].Bearing - l[i > 0 ? i - 1 : n - 1].Bearing;
			if (i == 0) gap += 360;
			if (gap > widest + 1e-3f) { widest = gap; at = i; }
		}
		if (at == 0) return;
		turned.Clear();
		for (int i = 0; i < n; i++) turned.Add(l[(i + at) % n]);
		l.Clear(); l.AddRange(turned);
	}
	readonly List<Slot> turned = new List<Slot>(64);

	/// Moves the values as little as possible, without changing their order, until all keep the distance: the nearest rising
	/// sequence of value - i * gap. What they weigh tells how much each minds to move.
	void Spread(List<Slot> l, float gap) {
		int n = l.Count, blocks = 0;
		if (xs.Length < n) { int size = n * 2; xs = new float[size]; sum = new float[size]; weight = new float[size]; count = new int[size]; }
		for (int i = 0; i < n; i++) {
			float v = l[i].Value;
			if (i > 0) { float d = LazyFollow.Wrap(v - xs[i - 1]); v = xs[i - 1] + (d < -60 ? d + 360 : d); }
			xs[i] = v;
		}
		for (int i = 0; i < n; i++) {
			float w = l[i].Weight;
			sum[blocks] = (xs[i] - i * gap) * w; weight[blocks] = w; count[blocks++] = 1;
			while (blocks > 1 && sum[blocks - 2] / weight[blocks - 2] >= sum[blocks - 1] / weight[blocks - 1]) {
				sum[blocks - 2] += sum[blocks - 1]; weight[blocks - 2] += weight[blocks - 1]; count[blocks - 2] += count[blocks - 1]; blocks--;
			}
		}
		float total = 0;
		for (int i = 0; i < n; i++) total += xs[i];
		for (int b = 0, i = 0; b < blocks; b++) for (int k = 0; k < count[b]; k++, i++) l[i].Value = sum[b] / weight[b] + i * gap;
		if (n < 2 || l[n - 1].Value - l[0].Value <= 360 - gap) return;
		// they have met at the back: evenly all around
		gap = 360f / n;
		for (int i = 0; i < n; i++) l[i].Value = total / n + (i - (n - 1) * 0.5f) * gap;
	}

	// ---------------------------------------------------------------- the clumps

	void Gather(float head, float dt) {
		for (int h = 0; h < 2; h++) lowLift[h] = fresh || low[h] <= 0 ? LowLift[h] : Mathf.MoveTowards(lowLift[h], LowLift[h], dt * 20);
		for (int h = 0; h < 2; h++) low[h] = fresh ? Low[h] ? 1 : 0 : Mathf.MoveTowards(low[h], Low[h] ? 1 : 0, dt * 4);
		for (int i = 0; i < Slots.Count; i++) {
			var s = Slots[i];
			s.Rel = LazyFollow.Wrap(s.Thing.Bearing - head);
			float at = LazyFollow.Wrap(s.X - head);
			int side = at < 0 ? 0 : 1;
			float edge = EdgeOf(s, s.Out ? s.Side : side);
			bool first = !s.Set;
			if (first) { s.Set = true; s.Side = side; s.Out = Mathf.Abs(at) > edge; s.Clumped = s.Out ? 1 : 0; }
			else if (s.Out) {
				if (Mathf.Abs(at) < edge - EdgeSlack) s.Out = false;
				else if (side != s.Side && Mathf.Abs(at) < 180 - BackSlack) { s.Side = side; s.Alpha = 0; first = true; }
			} else if (Mathf.Abs(at) > edge + EdgeSlack) {
				if (s.Clumped <= 0 || s.Side != side) first = true;
				s.Out = true; s.Side = side;
			}
			if (first) s.Index = -1;
		}
		for (int h = 0; h < 2; h++) {
			line.Clear();
			for (int i = 0; i < Slots.Count; i++) if (Slots[i].Out && Slots[i].Side == h) line.Add(Slots[i]);
			Count[h] = line.Count;
			Sort(line, byRank);
			float k = 1 - Mathf.Exp(-dt * 12);
			for (int i = 0; i < line.Count; i++) {
				var s = line[i];
				PlaceOf(Mathf.Min(i, Shown - 1), out float x, out float y);
				if (s.Index < 0) { s.AtX = x; s.AtY = y; } else { s.AtX += (x - s.AtX) * k; s.AtY += (y - s.AtY) * k; }
				s.Index = i;
			}
		}
	}

	float EdgeOf(Slot s, int side) => Mathf.Lerp(s.Tier == 0 ? Edge : UpperEdge, UpperEdge, low[side]);

	/// Like a honeycomb in columns of three and two, from the edge of view inwards, the middle one first: degrees inwards
	/// from the outermost column, and over the clump's middle.
	public static void PlaceOf(int i, out float inwards, out float up) {
		int column = i / 5 * 2 + (i % 5 >= 3 ? 1 : 0), row = i % 5 >= 3 ? i % 5 - 3 : i % 5;
		inwards = column * ClumpStep * 0.866f / ClumpCos;
		up = (column % 2 == 0 ? row == 0 ? 0 : row == 1 ? 1 : -1 : row - 0.5f) * ClumpRow;
	}
	public static int Columns(int n) { n = Mathf.Min(n, Shown); return n == 0 ? 0 : (n - 1) / 5 * 2 + ((n - 1) % 5 >= 3 ? 2 : 1); }
	/// Of the middle of a clump over the lowest tier; and from there to its upper and lower end.
	public const float ClumpLift = 9.5f, ClumpHalf = ClumpRow + 2 * ClumpSize;
	/// So far the inventory has lifted the ring; the clumps then go under it, beside the inventory, so that the ring keeps its width.
	public float Raised;
	public float Usual => Mathf.Lerp(ClumpLift, -ClumpHalf - DirectionIcons.Below - 1, Raised / 6);
	public float LiftOf(int side) => Mathf.Lerp(Usual, lowLift[side], Mathf.SmoothStep(0, 1, low[side]));

	void Finish(Slot s, float head, float dt, float cells) {
		s.Clumped = Mathf.MoveTowards(s.Clumped, s.Out ? 1 : 0, dt / MoveSeconds);
		s.Alpha = Mathf.MoveTowards(s.Alpha, s.Out && s.Index >= Shown ? 0 : 1, dt * 5);
		if (s.Pulse > 0) s.Pulse = Mathf.Max(0, s.Pulse - dt / PulseSeconds);
		float t = Mathf.SmoothStep(0, 1, s.Clumped), sign = s.Side == 0 ? -1 : 1;
		// what has left the view waits at its edge on the way to the clump
		float at = LazyFollow.Wrap(s.X - head), limit = EdgeOf(s, s.Side) + EdgeSlack;
		if (s.Clumped > 0) at = s.Out && at * sign < 0 ? sign * limit : Mathf.Clamp(at, -limit, limit);
		s.Yaw = Mathf.Lerp(at, sign * (ClumpOuter - s.AtX), t);
		s.Lift = Mathf.Lerp(s.Tier * TierStep, LiftOf(s.Side) + s.AtY, t);
		// on the ring the arrow leads from the icon to the thing; in the clump it is a compass
		float off = LazyFollow.Wrap(s.Thing.Bearing - s.X) * Mathf.Deg2Rad, far = Mathf.Max(s.Thing.Distance, cells + 0.3f);
		float lean = Mathf.Atan2(far * Mathf.Sin(off), Mathf.Max(0.01f, far * Mathf.Cos(off) - cells)) * Mathf.Rad2Deg;
		s.Arrow = LazyFollow.Wrap(lean + LazyFollow.Wrap(s.Rel - lean) * t);
	}
}
}
