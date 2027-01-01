// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Fx {

/// Who is looking, in world-root local space (cells). Filled once per frame by FxSystem.
public struct FxView {
	public bool FirstPerson;
	public Vector3 Head;      // position of the eyes
	public Vector3 Forward;   // where the head points, unit length
	public Vector3 Hand;      // weapon hand
	public bool HasHand;
	public float CellMetres;  // size of a cell in the real world
	public float Time;
}

/// Turns the 2D position of a visual into a point in world-root local space (1 unit = 1 cell, y up).
/// Pure logic over the game state; draws nothing.
public sealed class FxPlacer {
	public const float Px = 1f / 16f;
	/// The 2D view draws things "raised": the middle of a character or of a raised tile is this far north of the ground
	/// point it stands on (DungeonTilemap.raisedTileCenterToWorld: 0.4 cell).
	public const float RaisePx = 6.4f;
	public const float FlyingLift = 0.25f;
	const float WallGap = 0.05f;
	const float HeroRing = 0.42f;   // effects on the hero stay this far from the eyes' axis in first person

	LevelState level;
	List<CharState> chars;
	Dictionary<int, CharState> charById;
	CharState hero;
	public FxView View;

	public void SetWorld(LevelState level, List<CharState> chars, Dictionary<int, CharState> byId, CharState hero) {
		this.level = level; this.chars = chars; charById = byId; this.hero = hero;
	}

	public CharState Owner(FxTrack t) => t.Owner >= 0 && charById.TryGetValue(t.Owner, out var c) ? c : null;

	// ---------------------------------------------------------------- characters

	/// Point of the floor under a character, px. CharSprite.worldToCamera puts the sprite's lower edge 6 px above the
	/// lower edge of its cell. In a jump the game moves the picture up its screen; the floor stays that much further down.
	public static void Ground(CharState c, out float x, out float y) { x = c.SmoothX; y = c.SmoothY + c.H / 2 - 2 + c.Lift; }
	/// Height of the surface of a cell, cells (ITerrain.StandHeight); null where all is flat.
	public static System.Func<int, float> Stand;
	/// How high above the floor the solid of a character is drawn now, cells: sentries and wards hover without flying, and not all that flies is equally
	/// high. Jumps are in it. NaN: not drawn yet. The Actors area sets it; null when nobody knows it.
	public static System.Func<CharState, float> Raised;
	/// Height of the feet, cells.
	public static float Lift(CharState c) {
		float drawn = Raised != null ? Raised(c) : float.NaN;
		return Under(c) + (float.IsNaN(drawn) ? (c.Has(CharFlags.Flying) ? FlyingLift : 0) + c.Lift * Px : drawn);
	}
	static float Under(CharState c) {
		float h = Stand != null && c.Cell >= 0 ? Stand(c.Cell) : 0;
		return h < 0 && c.Has(CharFlags.Flying) ? 0 : h;
	}
	/// Height of the point of a character's picture at 2D y.
	public static float BodyHeight(CharState c, float y) => Lift(c) + (c.SmoothY + c.H / 2 - y) * Px;
	/// Height of a character's solid above its feet, cells, or a negative number (IActors); null when nobody knows it.
	public static System.Func<CharState, float> Tall;
	/// The top of what is seen of a character: pictures have empty rows above a small creature.
	public static float Top(CharState c) {
		float tall = Tall != null ? Tall(c) : -1;
		return Lift(c) + (tall > 0 ? tall : c.H * Px);
	}

	/// The greatest t at which from + t * along leaves the solid of a character as it is drawn now, posed and turned; 0: the line does not meet
	/// it. The Actors area sets it; null when nobody knows it.
	public static System.Func<CharState, Vector3, Vector3, float> Through;

	const float Clear = 0.03f;      // between the solid and what is drawn on it, cells
	const float EyeRoom = 0.35f;    // nothing is brought nearer to the eyes than this
	const float Settling = 0.25f;   // cells a second at which something sinks back to where the game has it

	/// The 2D game draws its effects over the picture of a character; the solids are thicker than the spread of most of them and would swallow
	/// them. What is in or behind the body, as seen by the player, comes out of it towards him at its own height; if something above it still
	/// hides it, it also comes nearer along the line of sight, and so stays where he sees it. All else stays. half, wide: half its thickness and its width.
	public Vector3 Outside(FxTrack t, Vector3 p, float half, float wide = 0) {
		if (Through == null || t.Anchor != FxAnchor.Body) return p;
		var c = Owner(t);
		if (c != null && c == hero && View.FirstPerson) return p;
		Vector3 to = View.Head - p;
		float flat = Mathf.Sqrt(to.x * to.x + to.z * to.z);
		if (flat > 0.05f) {
			var d = new Vector3(to.x / flat, 0, to.z / flat);
			float far = Leaves(c, p, d, wide);
			if (far > 0) far += half + Clear;
			// A flame that rises past the head does not jump back over the middle. PathLength and PathDir only mean something else for what flies.
			if (t.PathLength > 0) far = Mathf.Max(far, t.PathLength - Mathf.Max(0, View.Time - t.PathDir.x) * Settling);
			t.PathLength = far; t.PathDir.x = View.Time;
			if (View.FirstPerson) far = Mathf.Min(far, Mathf.Max(0, flat - EyeRoom));
			p += d * far;
			to = View.Head - p;
		}
		float way = to.magnitude;
		if (way < 0.05f) return p;
		to /= way;
		float over = Leaves(c, p, to, wide);
		if (over <= 0) return p;
		return p + to * Mathf.Clamp(over + half + Clear, 0, Mathf.Max(0, way - EyeRoom));
	}

	/// The hero's own words hang close before his eyes, but the snout of a big one that strikes reaches further still: then they come nearer yet.
	public Vector3 BeforeAll(Vector3 p, float wide) {
		Vector3 to = View.Head - p;
		float way = to.magnitude, over = 0;
		if (Through == null || way <= EyeRoom) return p;
		to /= way;
		for (int i = 0; i < chars.Count; i++) {
			var c = chars[i];
			if (c == hero) continue;
			Ground(c, out float x, out float y);
			x = x * Px - View.Head.x; y = -y * Px - View.Head.z;
			if (x * x + y * y < 2.5f * 2.5f) over = Mathf.Max(over, Leaves(c, p, to, wide));
		}
		return over > 0 ? p + to * Mathf.Min(over + Clear, way - EyeRoom) : p;
	}

	/// Also for the sides of a wide picture that faces the viewer.
	static float Leaves(CharState c, Vector3 p, Vector3 d, float wide) {
		if (c == null) return 0;
		float far = Through(c, p, d);
		if (wide <= 0) return far;
		float l = Mathf.Sqrt(d.x * d.x + d.z * d.z);
		if (l < 1e-3f) return far;
		var side = new Vector3(d.z, 0, -d.x) * (0.4f * wide / l);
		return Mathf.Max(far, Mathf.Max(Through(c, p + side, d), Through(c, p - side, d)));
	}

	/// How large a ball round the middle of a character must be, at least, to be outside of its solid on the player's side: its radius.
	public float Round(CharState c, Vector3 middle) {
		Vector3 to = View.Head - middle;
		float way = to.magnitude;
		return Through == null || way < 0.05f ? 0 : Mathf.Min(Through(c, middle, to / way), Mathf.Max(0, way - EyeRoom));
	}

	/// Middle of a character's body in local space.
	public static Vector3 Middle(CharState c) {
		Ground(c, out float x, out float y);
		return new Vector3(x * Px, Lift(c) + c.H * Px * 0.5f, -y * Px);
	}

	// ---------------------------------------------------------------- cells

	int CellAt(float x, float y) {
		int cx = Mathf.FloorToInt(x * Px), cy = Mathf.FloorToInt(y * Px);
		return level != null && level.Inside(cx, cy) ? level.Cell(cx, cy) : -1;
	}
	byte TerrainAt(int cell) => cell < 0 ? Terrain.WALL : level.Terrain[cell];
	bool WallAt(int x, int y) => !level.Inside(x, y) || Terrain.IsWall(level.Terrain[level.Cell(x, y)]);

	/// How much of a visual the fog of war lets through, 0..1. Layers below the fog in the 2D game are covered by it.
	public float Fog(VisualState v, FxTrack t) {
		if (level == null || v.Layer >= VisualLayer.Spell && v.Layer != VisualLayer.LevelWallVisual) return 1;
		int cell = CellAt(t.Anchor == FxAnchor.Ground && t.Style == MotionStyle.Planar ? v.SmoothX : t.GroundX,
			t.Anchor == FxAnchor.Ground && t.Style == MotionStyle.Planar ? v.SmoothY : t.GroundY);
		var c = t.Anchor == FxAnchor.Body ? Owner(t) : null;
		if (c != null) { Ground(c, out float x, out float y); cell = CellAt(x, y); }
		if (cell < 0) return 0;
		return 1 - (level.Fog[cell] >> 24) / 255f;
	}

	// ---------------------------------------------------------------- appearing

	/// Decides where a new visual belongs. Call after FxTrack.Begin, with the characters of the same tick.
	public void Begin(VisualState v, FxTrack t, bool trail) {
		var kind = t.Id.Kind;
		if (!float.IsNaN(v.Z)) { // the game knows the height
			t.GroundY = v.Y + v.Z;
			t.Base = v.Z * Px;
			t.Trail = trail;
			return;
		}

		var owner = v.OwnerChar >= 0 && charById.TryGetValue(v.OwnerChar, out var given) ? given : FindOwner(v, kind);
		if (owner != null) {
			t.Owner = owner.Id;
			t.Anchor = FxAnchor.Body;
			if (View.FirstPerson && owner == hero && Overhead(v.Layer, kind)) BeginFront(v, t, owner);
			else if (Rising(v)) WordPlace(owner, v, out t.GroundX, out t.GroundY);
			return;
		}
		if (trail) {
			t.Trail = true;
			t.GroundY = v.Y + RaisePx;
			t.Base = 0.45f + (FxMath.Hash(t.Seed, 2) - 0.5f) * v.W * Px;
			return;
		}

		int cell = CellAt(v.X, v.Y);
		if (cell >= 0 && Wallish(v.Layer) && BeginWall(v, t, cell)) return;
		t.OverPit = TerrainAt(cell) == Terrain.CHASM;

		if (v.Layer == VisualLayer.Status || v.Layer == VisualLayer.Emoicon || v.Layer == VisualLayer.HealthIndicator ||
			v.Layer == VisualLayer.Spell || kind == FxKind.StatusIcon) {
			t.GroundY = v.Y + 8; // floating text over an empty cell starts at the cell's upper edge
			t.Base = 0.7f;
			return;
		}
		if (v.Layer == VisualLayer.LevelVisual && !t.OverPit && level != null) {
			// water running over the edge of a pit falls into it, not onto the floor
			int below = CellAt(v.X, v.Y + 8);
			if (below >= 0 && TerrainAt(below) == Terrain.CHASM) {
				t.GroundY = (Mathf.Floor(v.Y * Px) + 1) * 16 + 1.5f;
				t.OverPit = true;
			}
		}
		t.Base = BaseHeight(v, t);
		if (v.Layer == VisualLayer.Ripple && Stand != null && cell >= 0) t.Base += Mathf.Min(0, Stand(cell));
	}

	static bool Wallish(VisualLayer l) => l == VisualLayer.LevelVisual || l == VisualLayer.LevelWallVisual ||
		l == VisualLayer.Emitter || l == VisualLayer.FloorEmitter || l == VisualLayer.Effect;

	static bool Overhead(VisualLayer l, FxKind k) => l == VisualLayer.Status || l == VisualLayer.Spell || k == FxKind.Text ||
		k == FxKind.StatusIcon || k == FxKind.SpellIcon || k == FxKind.Item;

	/// Words and numbers rise from where the character was when they appeared; the game does not move them with it.
	static bool Rising(VisualState v) => v.Layer == VisualLayer.Status && !v.Has(VisualFlags.FollowsChar);

	/// Middle of a character's picture, px, at the moment a word or its icon appeared over it. The game puts it over the end
	/// of the present step, or over where the character stands, and that may begin its next step in the same tick.
	void WordPlace(CharState c, VisualState v, out float x, out float y) {
		float px = x = c.X, py = y = c.Y;
		if (level == null || !level.Valid(c.Cell)) return;
		float cx = (c.Cell % level.Width + 0.5f) * 16, cy = (c.Cell / level.Width + 0.5f) * 16 + 2 - c.H / 2, dx = px - cx, dy = py - cy;
		if (Mathf.Abs(dx) > 17 || Mathf.Abs(dy) > 17) return; // thrown or jumping
		const float WordHeight = 6.7f; // FloatingText: icon and word begin at the same height
		float best = float.MaxValue;
		for (int i = 0; i < 3; i++) { // where it is, the end of the step, its beginning
			float tx = i == 0 ? px : i == 1 || Mathf.Abs(dx) < 0.5f ? cx : cx + 16 * Mathf.Sign(dx), ty = i == 0 ? py : i == 1 || Mathf.Abs(dy) < 0.5f ? cy : cy + 16 * Mathf.Sign(dy);
			float miss = Mathf.Abs(ty - c.H / 2 - WordHeight - (v.Y - v.H / 2)) + 0.2f * Mathf.Abs(v.X - tx);
			if (miss < best) { best = miss; x = tx; y = ty; }
		}
	}

	/// How far from the eyes the hero's own words and icons are, cells: nearer than the body of an enemy in the next cell.
	const float FrontDistance = 0.6f;

	void BeginFront(VisualState v, FxTrack t, CharState c) {
		t.Anchor = FxAnchor.Front;
		Vector3 f = View.Forward;
		float m = Mathf.Sqrt(f.x * f.x + f.z * f.z);
		if (m < 0.05f) { f = new Vector3(0, 0, 1); m = 1; }
		t.Fixed = View.Head + new Vector3(f.x / m, 0, f.z / m) * FrontDistance;
		t.Fixed.y = View.Head.y - 0.4f * FrontDistance; // below the feet of an enemy in front, or his words and the hero's look alike
		// texts that appear together keep their places relative to the body, so words and icons stay in line
		t.GroundX = c.SmoothX;
		t.GroundY = c.SmoothY - c.H / 2;
	}

	/// The character a visual was born on, when the game did not say.
	CharState FindOwner(VisualState v, FxKind kind) {
		bool above = v.Layer == VisualLayer.Status || v.Layer == VisualLayer.HealthIndicator || v.Layer == VisualLayer.Emoicon ||
			v.Layer == VisualLayer.Spell || kind == FxKind.SpellIcon;
		bool on = v.Layer == VisualLayer.Mob || v.Layer == VisualLayer.Emitter || v.Layer == VisualLayer.Effect;
		if (!above && !on || chars == null) return null;
		CharState best = null;
		float bestD = float.MaxValue;
		for (int i = 0; i < chars.Count; i++) {
			var c = chars[i];
			float x = c.X, y = c.Y;
			if (v.Layer == VisualLayer.Status) WordPlace(c, v, out x, out y);
			float dx = Mathf.Abs(v.X - x), up = y - c.H / 2 - v.Y; // px above the head
			bool hit = above ? dx < c.W / 2 + v.W / 2 + 4 && up > -c.H * 0.6f && up < 26
				: dx <= c.W / 2 + 1 && Mathf.Abs(v.Y - c.Y) <= c.H / 2 + 1 || kind == FxKind.Item && dx < 3 && up > 0 && up < 14;
			float d = dx + (above ? Mathf.Abs(up) * 0.5f : Mathf.Abs(v.Y - c.Y));
			if (hit && d < bestD) { bestD = d; best = c; }
		}
		return best;
	}

	/// Puts something that the 2D game paints on a wall tile onto the face of that wall. 16 px of tile = the wall's height.
	bool BeginWall(VisualState v, FxTrack t, int cell) {
		int cx = cell % level.Width, cy = cell / level.Width;
		if (v.Layer == VisualLayer.LevelWallVisual) {
			// the green flames of the city burn on top of the decoration one row further down
			int low = CellAt(v.X, v.Y + 5);
			byte d = TerrainAt(low);
			if (low >= 0 && (d == Terrain.REGION_DECO || d == Terrain.REGION_DECO_ALT)) {
				t.GroundY = (low / level.Width + 0.5f) * 16;
				t.Base = 1.05f + (FxMath.Hash(t.Seed, 2) - 0.5f) * 0.2f;
				t.GroundX = v.X;
				return true;
			}
		}
		if (!Terrain.IsWall(level.Terrain[cell])) return false;
		float fx = v.X * Px - cx, up = Mathf.Clamp01(cy + 1 - v.Y * Px);
		t.Anchor = FxAnchor.Wall;
		t.Base = up * Coords.WallHeight;
		// the picture is of the south face; if that one is buried, use one that can be seen
		if (!WallAt(cx, cy + 1)) { t.WallOut = new Vector3(0, 0, -1); t.GroundX = v.X; t.GroundY = (cy + 1 + WallGap) * 16; }
		else if (!WallAt(cx, cy - 1)) { t.WallOut = new Vector3(0, 0, 1); t.GroundX = v.X; t.GroundY = (cy - WallGap) * 16; }
		else if (!WallAt(cx - 1, cy)) { t.WallOut = new Vector3(-1, 0, 0); t.GroundX = (cx - WallGap) * 16; t.GroundY = (cy + fx) * 16; }
		else if (!WallAt(cx + 1, cy)) { t.WallOut = new Vector3(1, 0, 0); t.GroundX = (cx + 1 + WallGap) * 16; t.GroundY = (cy + fx) * 16; }
		else { t.WallOut = new Vector3(0, 0, -1); t.GroundX = v.X; t.GroundY = (cy + 1 + WallGap) * 16; }
		return true;
	}

	static float BaseHeight(VisualState v, FxTrack t) {
		float r = FxMath.Hash(t.Seed, 2);
		if (t.Id.Kind == FxKind.Speck) {
			switch (t.Id.Sub) {
				case SpeckSheet.Steam: return v.Layer == VisualLayer.Gas ? 0.12f + 0.95f * r : 0.2f + 0.3f * r;
				case SpeckSheet.Bubble: return 0.62f;
				case SpeckSheet.Up: case SpeckSheet.Healing: case SpeckSheet.Heart: case SpeckSheet.Note: return 0.35f;
				case SpeckSheet.Down: return 1.1f;
				case SpeckSheet.Light: case SpeckSheet.Star: return 0.25f + 0.5f * r;
				case SpeckSheet.Rock: return 0;
				default: return 0.45f;
			}
		}
		switch (v.Layer) {
			case VisualLayer.Ripple: case VisualLayer.CheckedCell: case VisualLayer.TargetedCell: return 0.02f;
			case VisualLayer.FloorEmitter: return 0.05f;
			case VisualLayer.LevelVisual: return 0.06f;
			case VisualLayer.Heap: return 0.2f;
			case VisualLayer.Gas: return t.Id.Kind == FxKind.Pixel ? 0.04f : 0.5f;
			case VisualLayer.Emitter: return t.Id.Kind == FxKind.Pixel ? 0.1f : 0.4f;
			default: return 0.45f;
		}
	}

	/// Movement became readable: some kinds need another starting height, because where they end is what matters.
	public void StyleKnown(VisualState v, FxTrack t) {
		if (t.Anchor != FxAnchor.Ground) return;
		if (t.Style == MotionStyle.Vertical) {
			bool pixel = t.Id.Kind == FxKind.Pixel;
			if (pixel && t.Vy > 4 && Mathf.Abs(t.Ay) < 5 && !t.OverPit) t.Base = Mathf.Max(t.Base, 0.75f + 0.5f * FxMath.Hash(t.Seed, 2)); // snow
			else if (pixel && t.Ay > 15 && t.Vy <= 0 && !t.Trail) t.Base = Mathf.Max(t.Base, 0.3f); // a burst thrown up
			else if (pixel && v.Layer == VisualLayer.Gas && Mathf.Abs(t.Vy) < 3 && Mathf.Abs(t.Ay) < 3)
				t.Base = 0.05f + 0.8f * FxMath.Hash(t.Seed, 2);                                       // webs, light shafts
		} else if (t.Style == MotionStyle.Planar && !t.Trail) {
			if (t.OverPit) t.Base = -0.25f - 0.5f * FxMath.Hash(t.Seed, 2);                          // wind in the chasm
			else if (t.Id.Kind == FxKind.Pixel) t.Base = Mathf.Max(t.Base, 0.45f);
		}
	}

	/// Prepares a thrown thing once its direction is known.
	public void BeginProjectile(FxTrack t) {
		t.Style = MotionStyle.Projectile;
		t.Anchor = FxAnchor.Ground;
		float speed = Mathf.Sqrt(t.Vx * t.Vx + t.Vy * t.Vy);
		t.PathDir = new Vector2(t.Vx / speed, t.Vy / speed);
		t.GroundX = t.SpawnX; t.GroundY = t.SpawnY + RaisePx;
		t.Base = 0.55f;
		t.FromHero = hero != null && Near(hero, t.SpawnX, t.SpawnY, 9);
		t.PathLength = ExpectedPath(t);
		t.Owner = -1;
	}

	static bool Near(CharState c, float x, float y, float r) => (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y) < r * r;

	/// Length of the path to the first character or wall ahead, in cells. The game does not send the target; this only
	/// shapes the arc.
	float ExpectedPath(FxTrack t) {
		if (level == null) return 4;
		for (float s = 0.5f; s < 14; s += 0.25f) {
			float x = t.SpawnX + t.PathDir.x * s * 16, y = t.SpawnY + t.PathDir.y * s * 16;
			int cell = CellAt(x, y + RaisePx);
			if (cell < 0 || Terrain.IsWall(level.Terrain[cell])) return s;
			if (s < 0.9f) continue;
			for (int i = 0; i < chars.Count; i++) if (Near(chars[i], x, y, 6)) return s;
		}
		return 6;
	}

	/// How the picture of a thrown thing is turned. It must not be seen edge-on: the thrower and the one it flies at look
	/// along its path. Items are drawn pointing up and right, so a turn of -45 degrees makes them point along x.
	public static Quaternion Flight(FxTrack t, Vector3 at, Vector3 head) {
		float spin = Mathf.Abs(t.AngularSpeed);
		if (spin > 1000) return FxMath.Yaw(t.Age * 1600 % 360) * FxMath.Flat; // shuriken, boomerang, bolas: flat spin
		var dir = new Vector3(t.PathDir.x, 0, -t.PathDir.y);
		if (spin <= 45) return FxMath.Axial(dir, at, head) * FxMath.Roll(-45);  // straight like a dart
		float forward = Vector3.Dot(dir, FxMath.RightAt(at, head)) < 0 ? 1 : -1;
		return FxMath.Face(at, head) * FxMath.Roll(-45 + forward * (t.Age * spin % 360)); // tumbling
	}

	/// How high above the straight line a projectile is at fraction u of its path.
	public static float Arc(float length, float angularSpeed, float u) {
		float top = Mathf.Abs(angularSpeed) > 45 ? Mathf.Clamp(length * 0.075f, 0.1f, 0.55f) : length * 0.02f;
		return 4 * top * u * (1 - u);
	}

	// ---------------------------------------------------------------- every frame

	public Vector3 Place(VisualState v, FxTrack t) {
		float x = v.SmoothX, y = v.SmoothY;
		switch (t.Anchor) {
			case FxAnchor.Body: {
				var c = Owner(t);
				if (c == null) goto default; // the character is gone: go on from the last ground point
				Ground(c, out t.GroundX, out t.GroundY);
				float side = (x - c.SmoothX) * Px, h = BodyHeight(c, y);
				t.Base = h; t.SpawnX = c.SmoothX; t.SpawnY = y;
				float ox = side * t.Cos, oz = side * t.Sin;
				if (c == hero && View.FirstPerson) {
					float r = Mathf.Abs(side);
					if (r < HeroRing) { float k = HeroRing * (side < 0 ? -1 : 1); ox = k * t.Cos; oz = k * t.Sin; }
				}
				return new Vector3(t.GroundX * Px + ox, Mathf.Max(h, 0.02f), -t.GroundY * Px + oz);
			}
			case FxAnchor.Front:
				return t.Fixed + new Vector3(0, (t.GroundY - y) * Px * 0.13f * FrontDistance, 0);
			case FxAnchor.Wall: {
				float side = (x - t.SpawnX) * Px, h = t.Base + (t.SpawnY - y) * Px;
				Vector3 o = t.WallOut;
				// sideways movement runs along the wall, and half of it away from it
				return new Vector3(t.GroundX * Px - o.z * side + o.x * Mathf.Abs(side) * 0.5f, Mathf.Max(h, 0.02f),
					-t.GroundY * Px + o.x * side + o.z * Mathf.Abs(side) * 0.5f);
			}
			default: break;
		}
		float dx = (x - t.SpawnX) * Px, dy = (y - t.SpawnY) * Px;
		if (t.Style == MotionStyle.Projectile) {
			float s = Mathf.Sqrt(dx * dx + dy * dy), u = Mathf.Clamp01(s / Mathf.Max(t.PathLength, 0.5f));
			var p = new Vector3(t.GroundX * Px + dx, t.Base + (0.5f - t.Base) * u + Arc(t.PathLength, t.AngularSpeed, u), -t.GroundY * Px - dy);
			if (t.FromHero && View.FirstPerson && View.HasHand) {
				float k = Mathf.Clamp01(1 - s / 1.5f);
				p += (View.Hand - new Vector3(t.GroundX * Px, t.Base, -t.GroundY * Px)) * (k * k);
			}
			return p;
		}
		if (t.Style == MotionStyle.Planar)
			return new Vector3(t.GroundX * Px + dx, t.Base, -t.GroundY * Px - dy);
		float height = t.Base - dy;
		if (!t.OverPit) height = Mathf.Max(height, 0.02f);
		return new Vector3(t.GroundX * Px + dx * t.Cos, height, -t.GroundY * Px + dx * t.Sin);
	}

	/// Sideways offset of a picture or word from the middle of its character, in cells along the viewer's right.
	public float SideOffset(VisualState v, FxTrack t) {
		if (t.Anchor == FxAnchor.Body && Rising(v)) return (v.SmoothX - t.GroundX) * Px;
		var c = Owner(t);
		return c == null ? 0 : (v.SmoothX - c.SmoothX) * Px;
	}

	/// The place over (or on) a character without the sideways spread that Place gives to particles.
	public Vector3 PlaceUpright(VisualState v, FxTrack t) {
		var c = Owner(t);
		if (t.Anchor == FxAnchor.Body && Rising(v)) { // over its head wherever it goes, and on the spot when it is gone
			if (c != null) {
				Ground(c, out float x, out float y);
				t.Fixed = new Vector3(x * Px, Lift(c) + (t.GroundY + c.H / 2) * Px, -y * Px);
			}
			return t.Fixed - new Vector3(0, v.SmoothY * Px, 0);
		}
		if (t.Anchor != FxAnchor.Body || c == null) return Place(v, t);
		Ground(c, out float gx, out float gy);
		return new Vector3(gx * Px, BodyHeight(c, v.SmoothY), -gy * Px);
	}

	/// Where a bolt begins: usually the middle of who casts it, but the DM-100 shoots from its eye, 6 to 8 px above that (DM100Sprite.zap).
	public Vector3 StartPoint(float x, float y) {
		for (int i = 0; i < chars.Count; i++) {
			var c = chars[i];
			float up = c.Y - y;
			if (c == hero || up < 4 || up > 10 || Mathf.Abs(c.X - x) > 2) continue;
			var m = Middle(c);
			return new Vector3(m.x, BodyHeight(c, y), m.z);
		}
		return EndPoint(x, y);
	}

	/// Endpoint of a beam or bolt: the middle of the character there, or a point at chest height over the cell.
	public Vector3 EndPoint(float x, float y) {
		CharState best = null;
		float bestD = 7 * 7;
		for (int i = 0; i < chars.Count; i++) {
			var c = chars[i];
			float d = (c.X - x) * (c.X - x) + (c.Y - y) * (c.Y - y);
			if (d < bestD) { bestD = d; best = c; }
		}
		if (best != null) {
			if (best == hero && View.FirstPerson)
				return View.HasHand ? View.Hand : Middle(best) + new Vector3(View.Forward.x, 0, View.Forward.z) * 0.25f;
			return Middle(best);
		}
		// tileCenterToWorld lies in the middle of its cell, raisedTileCenterToWorld a tenth below its upper edge
		float f = y * Px - Mathf.Floor(y * Px);
		float gy = f > 0.35f && f < 0.65f ? y : y + RaisePx;
		return new Vector3(x * Px, 0.5f, -gy * Px);
	}
}

/// Recognises magic bolts. The game draws a bolt as an invisible emitter that flies at a steady 200 px/s and leaves
/// particles behind, so their birthplaces run along a line that starts at a character or at a raised tile centre.
public sealed class TrailFinder {
	struct Source { public float X, Y, Age; }
	struct Head { public float X, Y, Vx, Vy, Age; }
	const float SourceLife = 0.09f, HeadLife = 0.07f, Width = 7f, MinSpeed = 120, MaxSpeed = 700;

	readonly Source[] sources = new Source[16];
	readonly Source[] births = new Source[128]; // recent birthplaces, to tell a standing fire from a passing bolt
	int birth;
	readonly Head[] heads = new Head[16];
	int sourceCount, headCount;

	public int Active => headCount;
	public void Clear() { sourceCount = headCount = 0; for (int i = 0; i < births.Length; i++) births[i].Age = 100; }
	public TrailFinder() { Clear(); }

	/// Call once per tick, before the new particles of that tick.
	public void Tick(float dt) {
		int n = 0;
		for (int i = 0; i < births.Length; i++) births[i].Age += dt;
		for (int i = 0; i < sourceCount; i++) { var s = sources[i]; s.Age += dt; if (s.Age < SourceLife) sources[n++] = s; }
		sourceCount = n; n = 0;
		for (int i = 0; i < headCount; i++) {
			var h = heads[i];
			h.Age += dt; h.X += h.Vx * dt; h.Y += h.Vy * dt;
			if (h.Age < HeadLife) heads[n++] = h;
		}
		headCount = n;
	}

	/// True when a particle born at (x, y) belongs to a bolt. 'couldStart' says that a bolt may begin here.
	public bool Born(float x, float y, bool couldStart) {
		bool standing = Standing(x, y);
		births[birth++ & 127] = new Source { X = x, Y = y };
		for (int i = 0; i < headCount; i++) {
			var h = heads[i];
			float speed = Mathf.Sqrt(h.Vx * h.Vx + h.Vy * h.Vy), ux = h.Vx / speed, uy = h.Vy / speed;
			float dx = x - h.X, dy = y - h.Y, along = dx * ux + dy * uy, across = Mathf.Abs(dx * uy - dy * ux);
			if (across <= Width && along > -14 && along < 14) {
				h.Age = 0;
				h.X += ux * along * 0.5f; h.Y += uy * along * 0.5f;
				heads[i] = h;
				return true;
			}
		}
		for (int i = 0; i < sourceCount; i++) {
			var s = sources[i];
			if (s.Age <= 0) continue;
			float dx = x - s.X, dy = y - s.Y, d = Mathf.Sqrt(dx * dx + dy * dy), speed = d / s.Age;
			if (standing || d < 2.5f || speed < MinSpeed || speed > MaxSpeed || headCount == heads.Length) continue;
			heads[headCount++] = new Head { X = x, Y = y, Vx = dx / d * 200, Vy = dy / d * 200 };
			return true;
		}
		if (couldStart && !standing) {
			for (int i = 0; i < sourceCount; i++) if (Mathf.Abs(sources[i].X - x) < 6 && Mathf.Abs(sources[i].Y - y) < 6) return false;
			if (sourceCount < sources.Length) sources[sourceCount++] = new Source { X = x, Y = y };
		}
		return false;
	}

	/// Particles have been appearing here for longer than a bolt takes to pass.
	bool Standing(float x, float y) {
		int n = 0;
		for (int i = 0; i < births.Length; i++) {
			var b = births[i];
			if (b.Age > 0.1f && b.Age < 0.7f && Mathf.Abs(b.X - x) < 12 && Mathf.Abs(b.Y - y) < 12 && ++n >= 2) return true;
		}
		return false;
	}

	/// The centre of a raised tile, give or take the size of a bolt.
	public static bool RaisedCentre(float x, float y) {
		float fx = x / 16 - Mathf.Floor(x / 16), fy = y / 16 + 0.4f;
		fy -= Mathf.Floor(fy);
		return Mathf.Abs(fx - 0.5f) < 0.33f && Mathf.Abs(fy - 0.5f) < 0.33f;
	}
}
}
