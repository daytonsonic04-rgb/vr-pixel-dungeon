// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Actors {

/// Who looks, for one rendered frame. Positions in the space of the world root (1 = 1 cell).
public struct ActorViewer {
	public Vector3 Eye;
	public bool FirstPerson;
	public float Time, Dt;
	/// GameState.Alpha: how far this rendered frame is between two game ticks.
	public float Alpha;

	/// Height of the surface of a cell, in cells; null where all is flat.
	public System.Func<int, float> Floor;
	public float FloorAt(int cell) => Floor == null || cell < 0 ? 0 : Floor(cell);

	/// Horizontal direction from a point to the viewer, or zero right below.
	public Vector2 From(float x, float z) {
		float ex = Eye.x - x, ez = Eye.z - z, l = Mathf.Sqrt(ex * ex + ez * ez);
		return l < 0.05f ? Vector2.zero : new Vector2(ex / l, ez / l);
	}
}

/// Stands items, chests and everything that imitates them on the floor. Mimics go through the same code as real chests,
/// so there is no difference to find.
public static class ItemPose {
	public static float Scale(in ItemLook look, bool firstPerson) => firstPerson ? look.Scale : look.DioramaScale;

	/// x, z: where it stands; height above the floor; size: extra scale on top of the look's.
	public static void Place(ActorBody b, in ItemLook look, float x, float z, float height, float size, int cell, SquareYaws squares, ref FacingState facing, in ActorViewer v) {
		Vector2 eye = v.From(x, z);
		float yaw;
		if (look.Fixed) yaw = squares.Get(cell, eye.x, eye.y);
		else {
			Facing.Turn(ref facing, Stance.Turn, 90, false, 1, 0, eye.x, eye.y, false, v.Dt);
			yaw = facing.Yaw;
		}
		float s = Scale(look, v.FirstPerson) * size;
		// leaning back turns the solid around its lower edge at the back
		float lean = look.Lean * Mathf.Deg2Rad, half = b.HasMesh ? b.Bounds.extents.z * s : 0;
		b.T.localPosition = new Vector3(x, height + 0.01f + Mathf.Sin(lean) * half, z);
		b.T.localRotation = Quaternion.Euler(look.Lean, yaw, 0);
		b.T.localScale = new Vector3(s, s, s);
	}

	/// Radius of the contact shadow, in cells.
	public static float ShadowRadius(ActorBody b, in ItemLook look, bool firstPerson, float size) =>
		b.HasMesh ? Mathf.Max(b.Bounds.extents.x, b.Bounds.extents.z) * Scale(look, firstPerson) * size * 1.25f : 0;
}

/// One character. Tick once per game tick, Draw once per rendered frame.
public sealed class CharView {
	public readonly ActorBody Body;
	/// Where it stands and how tall it is, for others that put something on it. In cells.
	public Vector3 Ground { get; private set; }
	public float Lift { get; private set; }
	public float Height { get; private set; }
	public float ShadowRadius { get; private set; }
	public float ShadowStrength { get; private set; }
	public bool Hidden { get; private set; }
	/// Never shows a health bar or anything else that a chest has not.
	public bool Disguised { get; private set; }
	public float Yaw => facing.Yaw;

	/// The horizontal direction it looks in, (x, z), as far as its steps, attacks and drawing tell.
	public Vector2 Heading => dir;

	readonly JumpHeight hop = new JumpHeight();
	GameSheet sheet;
	CharLook look;
	TexFrame lookFrame;
	FacingState facing;
	float raise, drawnScale, lift, lunge, zap, hurt, fallen, bob, landed;
	float lastX, lastY, rest;
	Vector2 dir, lungeDir;
	int lastHp;
	CharAnim lastAnim;
	bool ticked, quick, flip, falling, levelled;
	float fallX, fallY, stand;
	bool stood;

	public CharView(ActorBody body) { Body = body; }

	static float Foot(CharState c, float y) => y + c.H * 0.5f - 8;

	/// Looks at the state right after a tick was applied. told: the game tells how high jumps are.
	public void Tick(CharState c, GameSheet s, GameState state, float dt, bool told) {
		if (s == null) return;
		bool fresh = !ticked;
		if (fresh || s != sheet || !c.Frame.Equals(lookFrame)) {
			sheet = s; lookFrame = c.Frame;
			look = SpriteLooks.Char(s.Key, c.Frame.X, c.Frame.Y, c.Frame.W, c.Frame.H);
			if (fresh) raise = SpriteLooks.Raise(s.Key, c.Frame.X, c.Frame.H);
		}
		Disguised = SpriteLooks.Disguised(look, c.Frame.X);
		bool f = c.Has(CharFlags.FlipH), walking = c.Has(CharFlags.Moving);
		if (fresh) {
			ticked = true;
			flip = f; dir = new Vector2(f ? -1 : 1, 0);
			lastHp = c.Hp; lastAnim = c.Anim; lastX = c.X; lastY = c.Y;
			drawnScale = c.Frame.W > 0 ? c.W / c.Frame.W : 1;
			lift = TargetLift(c);
		}

		// falling into a chasm: the game shrinks the sprite to nothing
		float scale = c.Frame.W > 0 ? c.W / c.Frame.W : 1;
		if (!falling && scale < drawnScale * 0.97f && (c.Has(CharFlags.Dying) || c.Hp <= 0 || (c.Mul & 255) < 255)) { falling = true; fallX = lastX; fallY = Foot(c, lastY) + raise; }
		if (falling) fallen = 1 - Mathf.Clamp01(scale / drawnScale);
		else drawnScale = scale;

		float x = c.X, y = Foot(c, c.Y) + raise;
		hop.Tick(x, y, walking, dt, c.Lift, told);
		bool moved = Mathf.Abs(c.X - lastX) + Mathf.Abs(c.Y - lastY) > 0.05f;
		// At rest the feet are in the middle of the cell. That corrects the raise of scaled and unknown sprites.
		rest = moved || walking || hop.Airborne || falling ? 0 : rest + dt;
		var level = state.Level;
		if (rest > 0.05f && level != null && level.Valid(c.Cell)) {
			float cx = (c.Cell % level.Width + 0.5f) * 16, cy = (c.Cell / level.Width + 0.5f) * 16;
			if (Mathf.Abs(cx - x) < 1.5f && Mathf.Abs(cy - y) is float off && off > 0.01f && off < 10) { raise += cy - y; hop.Rest(x, cy, dt); }
		}

		// ---- where it looks
		if (moved && (walking || hop.Now > 0)) {
			var d = new Vector2(c.X - lastX, -(c.Y - lastY + hop.Now - hop.Previous));
			if (d.sqrMagnitude > 0.01f) Look(d.normalized);
		}
		bool struck = c.Anim == CharAnim.Attack || c.Anim == CharAnim.Zap || c.Anim == CharAnim.Operate;
		if (struck && lastAnim != c.Anim || f != flip && !walking) {
			var t = Target(c, state, f);
			if (t != null) {
				var d = new Vector2(t.X - c.X, -(Foot(t, t.Y) - Foot(c, c.Y)));
				if (d.sqrMagnitude > 1) {
					Look(d.normalized);
					if (struck && lastAnim != c.Anim) {
						lungeDir = d.normalized;
						if (c.Anim == CharAnim.Attack && d.magnitude < 40) lunge = 1; else if (c.Anim != CharAnim.Operate) zap = 1;
					}
				}
			} else Look(new Vector2(f ? -1 : 1, 0));
		}
		if (c.Hp < lastHp && !Disguised) hurt = 1;
		flip = f; lastHp = c.Hp; lastAnim = c.Anim; lastX = c.X; lastY = c.Y;
	}

	void Look(Vector2 d) { if (Vector2.Dot(d, dir) < 0.98f) quick = true; dir = d; }

	/// Whom an attack or a turn is meant for. The game sends no target for creatures; the side it turned to excludes most.
	static CharState Target(CharState c, GameState state, bool flip) {
		if (c.Kind == CharKind.Hero && state.Player.AttackTargetCell >= 0)
			foreach (var o in state.Chars) if (o != c && o.Cell == state.Player.AttackTargetCell) return o;
		CharState best = null;
		float bestD = float.MaxValue;
		foreach (var o in state.Chars) {
			if (o == c || o.Has(CharFlags.Dying)) continue;
			bool foe = c.Kind == CharKind.Enemy ? o.Kind == CharKind.Hero || o.Kind == CharKind.Ally
				: c.Kind == CharKind.Neutral ? o.Kind == CharKind.Hero : o.Kind == CharKind.Enemy;
			if (!foe) continue;
			float dx = o.X - c.X, dy = Foot(o, o.Y) - Foot(c, c.Y);
			if (dx > 4 && flip || dx < -4 && !flip) continue;
			float d = dx * dx + dy * dy;
			if (d < bestD) { bestD = d; best = o; }
		}
		return best;
	}

	float TargetLift(CharState c) {
		if (Disguised || c.Has(CharFlags.Dying)) return 0;
		float l = look.Lift;
		if (l == 0 && (c.Has(CharFlags.Flying) || Has(c, 1))) l = 0.25f; // levitating
		return l;
	}

	static bool Has(CharState c, int state) => (c.States & 1u << state) != 0;

	/// Poses the solid. squares: shared with the heaps.
	public void Draw(CharState c, GameState state, SquareYaws squares, in ActorViewer v) {
		if (sheet == null) return;
		Body.SetFrame(sheet, c.Frame, look.Extrude, true);
		var level = state.Level;
		float px = falling ? fallX : c.SmoothX, up = Mathf.Lerp(hop.Previous, hop.Now, v.Alpha);
		float py = falling ? fallY : Foot(c, c.SmoothY) + raise + up;
		float x = px / 16, z = -py / 16, dt = v.Dt;
		Vector2 eye = v.From(x, z);

		var mul = TintUtil.Rgba(c.Mul);
		var add = TintUtil.Add(c.Add);
		float fog = 1;
		int cell = Coords.LocalToCell(new Vector3(x, 0, z), level);
		if (level != null && cell >= 0) fog = 1 - (level.Fog[cell] >> 24) / 255f;

		// steps up and down take a moment; what flies does not dip into the water
		float floor = v.FloorAt(cell);
		if (floor < 0 && TargetLift(c) > 0) floor = 0;
		stand = stood && !Disguised ? Mathf.MoveTowards(stand, floor, dt * 1.5f) : floor;
		stood = true;

		if (Disguised) {
			var chest = SpriteLooks.Item("items", 64, 32);
			ItemPose.Place(Body, chest, x, z, stand, drawnScale, c.Cell, squares, ref facing, v);
			facing.Yaw = Body.T.localEulerAngles.y; facing.Placed = true;
			Body.SetLook(mul, add, Color.clear, chest.Glow, false, fog);
			Finish(new Vector3(x, stand, z), 0, chest.Class == ItemClass.Container ? ItemPose.ShadowRadius(Body, chest, v.FirstPerson, drawnScale) : 0, fog * mul.a, false);
			return;
		}

		float size = look.Scale;
		if (look.Chest) { var chest = SpriteLooks.Item("items", 64, 32); size = ItemPose.Scale(chest, true); if (!v.FirstPerson) size = chest.DioramaScale; }
		else if (!v.FirstPerson) size = 1;
		size *= drawnScale;

		// ---- life
		bool frozen = c.Has(CharFlags.Paralysed) || Has(c, 3) || Has(c, 4), dying = c.Has(CharFlags.Dying) || c.Anim == CharAnim.Die;
		float target = TargetLift(c);
		lift = Mathf.MoveTowards(lift, target, dt * (dying ? 2.5f : 1.2f));
		float y = lift + up / 16;
		if (!frozen && !dying) {
			bob += dt;
			if (target > 0) y += Mathf.Sin(bob * 2.6f + c.Id) * 0.04f;
		}
		float squash = 1;
		if (c.Has(CharFlags.Sleeping) && !frozen) squash = 0.96f + 0.03f * Mathf.Sin(bob * 1.8f + c.Id);
		if (hurt > 0) { hurt = Mathf.Max(0, hurt - dt / 0.18f); squash *= 1 - 0.12f * hurt; add += new Vector4(0.55f, 0.35f, 0.35f, 0) * hurt; }
		if (hop.Airborne && hop.Now > 1) landed = 1;
		else if (landed > 0) { landed = Mathf.Max(0, landed - dt / 0.2f); squash *= 1 - 0.15f * Mathf.Sin(landed * Mathf.PI); }
		if (lunge > 0) {
			lunge = Mathf.Max(0, lunge - dt / 0.3f);
			float reach = 0.3f * Mathf.Sin(lunge * Mathf.PI);
			x += lungeDir.x * reach; z += lungeDir.y * reach;
		}
		if (zap > 0) {
			zap = Mathf.Max(0, zap - dt / 0.3f);
			float back = -0.08f * Mathf.Sin(zap * Mathf.PI);
			x += lungeDir.x * back; z += lungeDir.y * back;
		}
		if (falling) { y -= fallen * 2.5f; facing.Yaw = Facing.Wrap(facing.Yaw + 360 * dt); }

		// ---- stance
		if (look.Stance == Stance.Fixed) facing.Yaw = squares.Get(c.Cell, sheet.Key == "vault_tokens_door" ? 0 : eye.x, eye.y); // that door always faces north and south
		else if (!falling) Facing.Turn(ref facing, look.Stance, look.Gaze, look.FacesLeft, dir.x, dir.y, eye.x, eye.y, quick, dt);
		if (!facing.Turning) quick = false;

		var b = Body.Bounds;
		float tall = b.max.y * size;
		if (look.Stance == Stance.Flat) {
			// lies on the floor, its back up, tipped a little towards the viewer
			const float Tip = 25 * Mathf.Deg2Rad;
			float middle = b.center.y * size, tip = v.FirstPerson ? 1 : 0.5f;
			var tilt = eye == Vector2.zero ? Quaternion.identity : Quaternion.AngleAxis(25 * tip, new Vector3(eye.y, 0, -eye.x));
			var q = tilt * Quaternion.Euler(90, facing.Yaw, 0);
			y += b.extents.z * size + b.extents.y * size * Mathf.Sin(Tip * tip) + 0.02f;
			Body.T.localRotation = q;
			Body.T.localPosition = new Vector3(x, stand + y, z) - q * new Vector3(0, middle, 0);
			Body.T.localScale = new Vector3(size, size, size * squash);
			tall = b.size.z * size + b.extents.y * size;
			y = lift + up / 16;
		} else {
			Body.T.localPosition = new Vector3(x, stand + y, z);
			Body.T.localRotation = Quaternion.Euler(0, facing.Yaw, 0);
			float wide = 1 + (1 - squash) * 0.5f;
			Body.T.localScale = new Vector3(size * wide, size * squash, size * wide);
		}

		Body.SetLook(mul, add, Rim(c, v.Time), Mathf.Max(look.Glow, Has(c, 0) ? 0.35f : 0), facing.Away, fog, c.Additive);
		bool self = Inside(c, x, z, v);
		Height = tall;
		float radius = look.NoShadow || falling || self ? 0 : Mathf.Max(b.extents.x * 0.8f, b.extents.z) * size * 1.15f;
		Finish(new Vector3(x, stand, z), y, radius, fog * mul.a / (1 + Mathf.Max(0, y) * 2), self);
	}

	/// The player's own body would fill the view; from any other place it is visible.
	static bool Inside(CharState c, float x, float z, in ActorViewer v) =>
		c.Kind == CharKind.Hero && v.FirstPerson && Mathf.Abs(v.Eye.x - x) < 0.7f && Mathf.Abs(v.Eye.z - z) < 0.7f;

	/// Once more after everything moved the camera, so that a jump of the view never shows the inside of the body for a frame.
	public void HideSelf(CharState c, in ActorViewer v) {
		if (c.Kind != CharKind.Hero || sheet == null) return;
		Body.Show(!Inside(c, Ground.x, Ground.z, v));
		Hidden = !Body.Visible;
	}

	void Finish(Vector3 ground, float y, float radius, float strength, bool self) {
		Ground = ground; Lift = y; ShadowRadius = radius; ShadowStrength = strength;
		if (Disguised) Height = Body.Bounds.max.y * Body.T.localScale.y;
		Body.Show(!self);
		Hidden = !Body.Visible;
	}

	/// The glow of a state around the outline. The game's particles and halos come from the Fx area; this only ties the body to them.
	public static Color Rim(CharState c, float time) {
		if (c.States == 0) return Color.clear;
		if (Has(c, 0)) return new Color(1, 0.42f, 0.08f, 0.8f + 0.25f * Mathf.PerlinNoise(time * 9, c.Id * 0.37f));
		if (Has(c, 4)) return new Color(0.65f, 0.92f, 1, 0.9f);
		if (Has(c, 6)) return new Color(0.45f, 0.7f, 1, 0.55f);
		if (Has(c, 10)) return new Color(1, 1, 0.75f, 0.6f);
		if (Has(c, 8)) return new Color(0.6f, 0.05f, 0.75f, 0.6f + 0.25f * Mathf.Sin(time * 5));
		if (Has(c, 11)) return new Color(1, 0.35f, 0.6f, 0.5f);
		if (Has(c, 9)) return new Color(0.3f, 1, 0.4f, 0.45f);
		if (Has(c, 5)) return new Color(1, 0.9f, 0.6f, 0.4f);
		return Color.clear;
	}
}
}
