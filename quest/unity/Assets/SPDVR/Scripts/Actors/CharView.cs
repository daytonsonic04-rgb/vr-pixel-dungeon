// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Actors {

/// Who looks, for one rendered frame. Positions in the space of the world root (1 = 1 cell).
public struct ActorViewer {
	public Vector3 Eye;
	public bool FirstPerson;
	/// The player's own figure is nowhere to be seen in first person, also where he is not in it.
	public bool HideOwn;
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

	/// How far the things on the floor are lifted off it, in cells.
	public const float Above = 0.01f;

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
		b.T.localPosition = new Vector3(x, height + Above + Mathf.Sin(lean) * half, z);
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
	TexFrame lastShown;
	bool ticked, quick, flip, falling, levelled;
	float fallX, fallY, stand;
	bool stood;
	// smooth motions of the 3D body: one act (attack, spell) on top of the idle, or of the gait of the few that have one
	Motion act, steady; // steady: what goes on under the acts, as shown last
	float actTime, clock, idleTime, gaitTime, sinceGait = 1;
	CharAnim actAnim; TexFrame actFrame; // what the game showed when it began
	bool actFar;
	Rig posed;             // whose parts were posed last; null: a still was shown
	bool jumps;            // the act began or ended in the middle of another pose
	float blend, blendOver = 1; // seconds left of passing from the pose held by the body into the present one
	/// What it does on top of its idle right now, and for how long already. For tests.
	internal Motion Doing => act;
	internal float DoingFor => actTime;
	static readonly Poser poser = new Poser();
	float busy; // seconds in which it still looks where it walked or struck

	/// The bit of CharState.States that is no state of the original: it wears the armour of earth that a sapper gives (GnollGuardSprite.earthArmor).
	public const int EarthArmour = 30;
	readonly ActorAssets assets;
	bool worn = true, breaks; // breaks: lost it since the last picture
	/// What fell off it, null most of the time.
	public ActorBody Shards { get; private set; }
	float fallenFor, shardFloor;
	Vector4[] shardsFrom; Rig shardsOn;

	public CharView(ActorBody body, ActorAssets assets) { Body = body; this.assets = assets; }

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
		// Whoever dies in his armour keeps it: the original only ends its dust then.
		bool wears = look.Bare == null || Has(c, EarthArmour);
		if (fresh) worn = wears;
		else if (wears != worn && !falling && c.Hp > 0 && c.Anim != CharAnim.Die && !c.Has(CharFlags.Dying)) { worn = wears; breaks = !wears; }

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
			if (d.sqrMagnitude > 0.01f) { Look(d.normalized); busy = 0.5f; }
		}
		bool struck = c.Anim == CharAnim.Attack || c.Anim == CharAnim.Zap || c.Anim == CharAnim.Operate;
		bool begins = Acts(c, state, f, fresh);
		if (begins && c.Anim == CharAnim.Other && c.Kind != CharKind.Hero) struck = true; // charging, aiming
		begins |= struck && lastAnim != c.Anim;
		if (begins && struck || f != flip && !walking) {
			var t = Target(c, state, f);
			if (t != null) {
				var d = new Vector2(t.X - c.X, -(Foot(t, t.Y) - Foot(c, c.Y)));
				if (d.sqrMagnitude > 1) {
					Look(d.normalized);
					if (struck) busy = 0.8f;
					if (struck && begins) {
						lungeDir = d.normalized;
						if (c.Anim == CharAnim.Attack && d.magnitude < 40) lunge = 1; else if (c.Anim == CharAnim.Attack || c.Anim == CharAnim.Zap) zap = 1;
					}
				}
			} else Look(new Vector2(f ? -1 : 1, 0));
		}
		lastShown = c.Frame;
		if (c.Hp < lastHp && !Disguised) hurt = 1;
		flip = f; lastHp = c.Hp; lastAnim = c.Anim; lastX = c.X; lastY = c.Y;
	}

	static int Column(CharState c) => c.Frame.W > 0 ? c.Frame.X / c.Frame.W : 0;

	/// Finds out which act goes on. True if one begins with this tick.
	bool Acts(CharState c, GameState state, bool flip, bool fresh) {
		if (look.Moves == null || Disguised || c.Anim == CharAnim.Run || c.Anim == CharAnim.Die || c.Has(CharFlags.Dying)) { Drop(); return false; }
		if (c.Anim == CharAnim.Idle) return false; // what it began runs out
		int column = Column(c);
		bool changed = fresh || lastAnim != c.Anim;
		if (!changed && !Again(c, column)) return false;
		if (changed) {
			var t = Target(c, state, flip);
			actFar = c.Anim != CharAnim.Other && t != null && Mathf.Max(Mathf.Abs(t.X - c.X), Mathf.Abs(Foot(t, t.Y) - Foot(c, c.Y))) > 26;
		}
		actAnim = c.Anim; actFrame = c.Frame;
		var m = look.Moves.For((Act)(int)c.Anim, column, actFar);
		// the original's own frames; but a hero who hovers goes back to them as soon as he has struck
		if (m == null && !(c.Kind == CharKind.Hero && c.Anim == CharAnim.Other)) Drop();
		if (m == null || m == look.Moves.Idle) return false;
		Begin(m);
		return true;
	}

	void Begin(Motion m) { Drop(); act = m; actTime = 0; }
	void Drop() { jumps |= act != null; act = null; }

	/// The game repeats an animation without anything between. All it tells is which picture is shown, and many blows show
	/// their first one twice, so that alone does not make a new blow.
	bool Again(CharState c, int column) {
		if (c.Frame.Equals(lastShown)) return false;
		bool first = c.Frame.Equals(actFrame);
		if (act == null) return first || c.Anim == CharAnim.Other;
		if (System.Array.IndexOf(act.Frames, column) < 0) { // from one act of its own into another, as from taking aim into the leap
			var m = look.Moves.For((Act)(int)c.Anim, column, actFar);
			if (m != null && m != act && m != look.Moves.Idle) return true;
		}
		if (!first) return false;
		if (act is Charging) return actTime > act.Hit; // made to be renewed with every round
		return c.Anim != CharAnim.Other && actTime > Over(act); // the others repeat by themselves for as long as the game does, see Pose
	}

	/// The moment from which the first picture of a blow can only mean the next blow.
	static float Over(Motion m) {
		int last = 0;
		for (int i = 1; i < m.Frames.Length; i++) if (m.Frames[i] == m.Frames[0]) last = i;
		return last == 0 ? m.Hit : Mathf.Max(m.Hit, (last + 0.5f) / m.Fps);
	}

	/// The chain of a prison guard flies out; the game has no animation for that. towards: its direction, (x, z).
	public bool ThrowsChain(CharState c, Vector2 towards) {
		if (sheet == null || sheet.Key != "guard" || look.Moves == null || c.Has(CharFlags.Dying)) return false;
		Begin(look.Moves.For(Act.Zap, Column(c), true));
		actAnim = CharAnim.Zap; actFrame = c.Frame;
		if (towards.sqrMagnitude > 0.01f) { Look(towards.normalized); busy = act.Length; }
		return true;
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
		Motion idle = null; // or the gait
		bool frozen = c.Has(CharFlags.Paralysed) || Has(c, 3) || Has(c, 4), dying = c.Has(CharFlags.Dying) || c.Anim == CharAnim.Die, peeps = false;
		if (Disguised) idle = Hide(c, v.Dt, out peeps);
		else if (look.Moves != null && !falling && !dying) {
			int column = Column(c);
			if (c.Anim == CharAnim.Run) idle = look.Moves.For(Act.Run, column, false);
			// without a motion for what the game shows: the original's frames
			else if (act != null || c.Anim == CharAnim.Idle || look.Moves.For((Act)(int)c.Anim, column, false) != null) idle = look.Moves.For(Act.Idle, column, false);
		}
		bool moving = Disguised ? peeps : idle != null || act != null && !falling && !dying;
		if (breaks) Break(c);
		var o = look.Extrude;
		if (!worn) o.Solid = look.Bare;
		if (moving || Disguised && idle != null) {
			var rest = c.Frame; rest.X = (short)look.RestX; rest.Y = (short)look.RestY;
			o.Rigged = moving;
			// the real chest, to the last pixel: column 0. The picture that the original gives the others has its lock 1 px higher.
			if (!moving) { rest.X = 0; o.Solid = null; }
			Body.SetFrame(sheet, rest, o, true);
		} else Body.SetFrame(sheet, c.Frame, o, true);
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
			if (Body.Rig == null) posed = null; else if (peeps) Pose(c, idle, v.Dt, v);
			Body.SetLook(mul, add, Color.clear, chest.Glow, false, fog);
			Finish(new Vector3(x, stand, z), 0, chest.Class == ItemClass.Container ? ItemPose.ShadowRadius(Body, chest, v.FirstPerson, drawnScale) : 0, fog * mul.a, false);
			return;
		}

		float size = look.Scale;
		if (look.Chest) { var chest = SpriteLooks.Item("items", 64, 32); size = ItemPose.Scale(chest, true); if (!v.FirstPerson) size = chest.DioramaScale; }
		else if (!v.FirstPerson) size = look.Tabletop;
		size *= drawnScale;

		// ---- life
		float target = TargetLift(c);
		lift = Mathf.MoveTowards(lift, target, dt * (dying ? 2.5f : 1.2f));
		float y = lift + up / 16 + (look.Chest ? ItemPose.Above : 0); // as high as in its disguise
		if (!frozen && !dying) {
			bob += dt;
			clock += dt; idleTime += dt * (c.Has(CharFlags.Sleeping) ? 0.5f : 1); actTime += dt;
			// the game stands still for a moment between two steps
			if (c.Anim == CharAnim.Run) { if (sinceGait > 0.2f) gaitTime = 0; else gaitTime += dt; sinceGait = 0; } else { sinceGait += dt; gaitTime += dt; }
			if (target > 0) y += Mathf.Sin(bob * 2.6f + c.Id) * 0.04f;
		}
		float squash = 1;
		if (c.Has(CharFlags.Sleeping) && !frozen) squash = 0.96f + 0.03f * Mathf.Sin(bob * 1.8f + c.Id);
		if (hurt > 0) { hurt = Mathf.Max(0, hurt - dt / 0.18f); squash *= 1 - 0.12f * hurt; add += new Vector4(0.55f, 0.35f, 0.35f, 0) * hurt; }
		if (hop.Airborne && hop.Now > 1) landed = 1;
		else if (landed > 0) { landed = Mathf.Max(0, landed - dt / 0.2f); squash *= 1 - 0.15f * Mathf.Sin(landed * Mathf.PI); }
		if (lunge > 0) {
			lunge = Mathf.Max(0, lunge - dt / 0.3f);
			float reach = (act != null ? 0.15f : 0.3f) * Mathf.Sin(lunge * Mathf.PI); // a body with an attack of its own reaches by itself
			if (v.FirstPerson && look.Stance == Stance.Watch) reach = look.Blow > 0 ? 0 : Mathf.Min(reach, Mathf.Max(0, Gap(x, z, size, v) - 0.3f)); // never into the eyes
			x += lungeDir.x * reach; z += lungeDir.y * reach;
		}
		if (zap > 0) {
			zap = Mathf.Max(0, zap - dt / 0.3f);
			float back = -0.08f * Mathf.Sin(zap * Mathf.PI);
			x += lungeDir.x * back; z += lungeDir.y * back;
		}
		float shorter = 1; Vector2 from = eye;
		if (!dying) lies = false; else if (!lies) { lies = true; fell = eye; }
		if (v.FirstPerson && c.Kind != CharKind.Hero) {
			float away = Distance(x, z, v), back = 0;
			if (dying) {
				// what fell lies in its own cell and not over the player; it stays there when he walks round it
				from = fell;
				if (!falling && look.Stance != Stance.Flat) back = Mathf.Max(0, Reach(from, size) - 0.5f);
			} else if (look.Front > 0) back = Mathf.Clamp(0.65f - Gap(x, z, size, v), 0, Mathf.Max(0.3f, look.Front * size / 16 - 0.35f)); // the giants need more room
			if (act != null && look.Blow > 0) {
				float need = Mathf.Clamp(look.Blow * size / 16 + 0.12f - away - back, 0, Mathf.Max(1.2f, look.Front * size / 16 + 0.35f)); // the giants reach further
				back += need * Mathf.SmoothStep(0, 1, Mathf.Min(actTime / Mathf.Max(0.05f, act.Hit * 0.8f), (act.Length - actTime) / 0.3f)); // some strike twice
			}
			if (back > 0.01f) {
				float free = Behind(c, state, x, z, from);
				if (!dying && look.Retreat > 0) free = Mathf.Min(free, look.Retreat);
				room = room < 0 ? free : Mathf.MoveTowards(room, free, dt * 3);
				// with a wall at its back it strikes so much shorter that the blow ends as far from the eyes as if it had drawn back all the way
				if (back > room) { shorter = dying ? (0.5f + room) / (0.5f + back) : Mathf.Max(0.2f, (away + room - Nearest) / Mathf.Max(0.1f, away + back - Nearest)); back = room; }
				x -= from.x * back; z -= from.y * back;
			} else room = -1;
		}
		if (falling) { y -= fallen * 2.5f; facing.Yaw = Facing.Wrap(facing.Yaw + 360 * dt); }

		// ---- stance
		if (look.Stance == Stance.Fixed) facing.Yaw = squares.Get(c.Cell, sheet.Key == "vault_tokens_door" ? 0 : eye.x, eye.y); // that door always faces north and south
		else if (look.Stance == Stance.Watch) {
			busy = Mathf.Max(0, busy - dt);
			var to = c.Kind == CharKind.Hero || busy > 0 ? dir : v.FirstPerson || state.Hero == null ? eye : new Vector2(state.Hero.SmoothX / 16 - x, -Foot(state.Hero, state.Hero.SmoothY) / 16 - z);
			if (!falling && !dying && !frozen) Facing.Turn(ref facing, look.Stance, look.Gaze, false, to.x, to.y, eye.x, eye.y, quick && c.Kind == CharKind.Hero, dt); // the original turns him at once
		} else if (!falling) Facing.Turn(ref facing, look.Stance, look.Gaze, look.FacesLeft, dir.x, dir.y, eye.x, eye.y, quick, dt);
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
			if (shorter < 1) { float to = Mathf.Cos((facing.Yaw - Mathf.Atan2(from.x, from.y) * Mathf.Rad2Deg) * Mathf.Deg2Rad); shorter = Mathf.Lerp(1, shorter, to * to); } // not who strikes another beside the player
			Body.T.localScale = new Vector3(size * wide, size * squash, size * wide * shorter);
		}

		if (Body.Rig == null) posed = null;
		// The next still is not ready yet: who runs glides along at rest instead of in the middle of his idle; all others stay as they are.
		else if (moving || c.Anim == CharAnim.Run && !dying) Pose(c, idle, frozen ? 0 : dt, v);
		Body.SetLook(mul, add, Rim(c, v.Time), Mathf.Max(look.Glow, Has(c, 0) ? 0.35f : 0), facing.Away, fog, c.Additive);
		if (Shards != null) DrawShards(mul, add, fog, c.Additive, v.Dt);
		bool self = Inside(c, x, z, v);
		Height = tall;
		float radius = look.NoShadow || falling || self ? 0 : Mathf.Max(b.extents.x * 0.8f, b.extents.z) * size * 1.15f;
		Finish(new Vector3(x, stand, z), y, radius, fog * mul.a / (1 + Mathf.Max(0, y) * 2), self);
	}

	/// The armour comes off where he stands now and in the pose he was drawn in last; he goes on with what he does.
	void Break(CharState c) {
		breaks = false;
		if (!Body.Visible || look.Shards == null) return;
		Shards ??= assets.Take("Shards");
		var rest = c.Frame; rest.X = (short)look.RestX; rest.Y = (short)look.RestY;
		var o = look.Extrude; o.Solid = look.Shards; o.Rigged = true;
		Shards.SetFrame(sheet, rest, o, false);
		Shards.T.localPosition = Body.T.localPosition; Shards.T.localRotation = Body.T.localRotation; Shards.T.localScale = Body.T.localScale;
		shardFloor = (Ground.y - Body.T.localPosition.y) / Mathf.Max(0.01f, Body.T.localScale.y);
		fallenFor = 0; shardsOn = Body.Rig;
		shardsFrom = (Vector4[])Body.Posed?.Clone(); // null: he runs; the pieces begin as he wears them at rest
	}

	void DrawShards(Color mul, Vector4 add, float fog, bool additive, float dt) {
		Shards.Update();
		if (Shards.Rig != null) {
			if (fallenFor >= FallingClay.Length) { assets.Give(Shards); Shards = null; shardsFrom = null; shardsOn = null; return; }
			poser.Begin(Shards.Rig, 0, 0, 0);
			FallingClay.Pose(Shards.Rig, shardsOn, shardsFrom, shardFloor, fallenFor, poser.Out);
			Shards.SetPose(poser);
			fallenFor += dt;
		}
		Shards.SetLook(mul, add, Color.clear, look.Glow, false, fog, additive);
		Shards.Show(Shards.Rig != null);
	}

	/// A mimic in its disguise: what it does, and whether that shows at this moment. If not, the real chest stands there, as
	/// even at rest a body with moving parts is not exactly the same. Null: it never does anything.
	Motion Hide(CharState c, float dt, out bool peeps) {
		peeps = false;
		var m = look.Moves?.For(Act.Idle, Column(c), false);
		if (m == null) return null;
		idleTime += dt; clock += dt;
		float seed = Seed(c);
		poser.Missing = null; // one pose for all: an other body may have left it
		poser.Begin(Body.Rig ?? noParts, clock, seed, 0);
		m.Idle(poser, Looped(idleTime, seed, m));
		peeps = poser.Moved;
		return m;
	}
	static readonly Rig noParts = new Rig(new System.Collections.Generic.List<Bone>());

	static float Seed(CharState c) => (c.Id * 0.618f) % 1f;
	static float Looped(float time, float seed, Motion m) => (time + seed * m.Length) % m.Length;

	/// The idle or gait, and on top of it the act, of which no more is left when it is over. Whatever does not go on smoothly by itself is
	/// blended: a body at rest (the stills) into the idle, one act into the next.
	void Pose(CharState c, Motion idle, float dt, in ActorViewer v) {
		const float Change = 0.08f, FromStill = 0.15f;
		float seed = Seed(c);
		// who has just stopped running begins his idle from its start, not in the middle of a roll of his skull
		if (c.Anim != CharAnim.Run && sinceGait < 0.3f && idle != null && (posed != Body.Rig || idle != steady)) idleTime = (1 - seed) * idle.Length;
		int row = c.Frame.H > 0 ? look.RestY / c.Frame.H : 0;
		if (act != null && actTime >= act.Length) {
			// goes on for as long as the game does the same; its animation may have ended in the picture of standing
			if (c.Anim == actAnim && c.Anim == CharAnim.Other && look.Moves.For(Act.Other, Column(c), actFar) == act) actTime %= act.Length; else act = null;
		}
		// another row of the sheet is the same body in other colours or clothes: it just goes on
		if (posed != Body.Rig && !Disguised && !Body.Rig.Like(posed)) {
			poser.Begin(Body.Rig, 0, seed, row); poser.Solve();
			Body.SetPose(poser); Body.HoldPose(); blend = blendOver = FromStill;
		} else if (posed != null && (jumps || idle != steady)) { Body.HoldPose(); blend = blendOver = Change; }
		jumps = false; posed = Body.Rig; steady = idle;

		poser.Begin(Body.Rig, clock + seed * 10, seed, row);
		if (idle != null) {
			if (c.Anim == CharAnim.Run && idle != look.Moves.Idle) idle.Pose(poser, gaitTime % idle.Length);
			else idle.Idle(poser, Looped(idleTime, seed, idle));
		}
		if (act != null) {
			float f = Mathf.SmoothStep(0, 1, Mathf.Min(actTime / 0.08f, (act.Length - actTime) / 0.2f));
			poser.Keep(1 + (act.Calm - 1) * f);
			act.Pose(poser, actTime);
		}
		poser.Solve();
		if (v.FirstPerson && !Disguised && c.Kind != CharKind.Hero) {
			var size = Vector3.Max(Body.T.localScale / 16, Vector3.one * 1e-4f); // of 1 px
			var eye = Quaternion.Inverse(Body.T.localRotation) * (v.Eye - Body.T.localPosition);
			if (Body.Rig.Rooms == null && Body.Shown.Boxes != null) Body.Rig.Rooms = Rooms(Body.Rig, Body.Shown.Boxes);
			poser.KeepOff(eye.x / size.x, -eye.z / size.z, Clear / size.z);
		}
		blend = Mathf.Max(0, blend - dt);
		Body.SetPose(poser, Mathf.SmoothStep(0, 1, blend / blendOver));
	}

	const float Clear = 0.45f; // cells between the eyes of the player and the end of a shot that is a part of the body

	/// The room that each part takes up at rest, felt out with lines through the place where it hangs: along each axis, both ways, 3 px apart.
	/// Done once for a body; only for what a motion may show, and for what that hangs on.
	static Rig.Room[] Rooms(Rig rig, SolidBoxes boxes) {
		const float Step = 3, Off = 0.1f, From = 40; // Off: not along the faces of the cubes
		const int Lines = 4; // to each side
		var rooms = new Rig.Room[rig.Count];
		for (int i = 0; i < rig.Count; i++) rooms[i] = new Rig.Room { X0 = float.MaxValue, X1 = float.MinValue };
		for (int i = 1; i < rig.Count; i++) {
			if (!rig.Bones[i].Hidden) continue;
			Feel(rig.Bones[i].Parent);
			for (int k = i; k <= rig.Last[i]; k++) Feel(k);
		}
		return rooms;
		void Feel(int part) {
			if (!rooms[part].Empty) return;
			Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity; var at = rig.Bones[part].Rest;
			for (int n = 0; n < 6; n++) for (int a = -Lines; a <= Lines; a++) for (int b = -Lines; b <= Lines; b++) {
				int axis = n / 2; Vector3 d = Vector3.zero, p = new Vector3(at.X, at.Y, -at.Z);
				d[axis] = n % 2 * 2 - 1; p[axis] -= From * d[axis]; p[(axis + 1) % 3] += a * Step + Off; p[(axis + 2) % 3] += b * Step + Off;
				float t = boxes.Leaves(part, p / 16, d, 0) * 16; if (t <= 0) continue;
				p += d * t; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
			}
			if (lo.x <= hi.x) rooms[part] = new Rig.Room { X0 = lo.x, Y0 = lo.y, Z0 = -hi.z, X1 = hi.x, Y1 = hi.y, Z1 = -lo.z };
		}
	}

	/// How far along a line one is out of the body as it is drawn now: the greatest t at which from + t * along leaves it, or 0 if the line does
	/// not meet it. In the space of the world root.
	public float Through(Vector3 from, Vector3 along) {
		var boxes = Body.Visible ? Body.Shown.Boxes : null;
		if (boxes == null) return 0;
		var turn = Quaternion.Inverse(Body.T.localRotation);
		Vector3 p = turn * (from - Body.T.localPosition), d = turn * along, s = Body.T.localScale;
		if (s.x < 1e-3f || s.y < 1e-3f || s.z < 1e-3f) return 0;
		p = new Vector3(p.x / s.x, p.y / s.y, p.z / s.z); d = new Vector3(d.x / s.x, d.y / s.y, d.z / s.z);
		var pose = Body.Posed;
		float best = 0;
		for (int i = 0; i < boxes.Parts; i++) {
			if (pose == null) { if (Body.Rig == null || !Body.Rig.Bones[i].Hidden) best = boxes.Leaves(i, p, d, best); continue; }
			// back into the place of the part at rest: the rows of the inverse are cross products
			Vector4 a = pose[i * 3], b = pose[i * 3 + 1], c = pose[i * 3 + 2];
			Vector3 bc = Vector3.Cross(b, c), ca = Vector3.Cross(c, a), ab = Vector3.Cross(a, b);
			float det = Vector3.Dot(a, bc);
			if (det > -1e-6f && det < 1e-6f) continue; // not shown
			Vector3 o = new Vector3(p.x - a.w, p.y - b.w, p.z - c.w) / det, v = d / det;
			best = boxes.Leaves(i, bc * o.x + ca * o.y + ab * o.z, bc * v.x + ca * v.y + ab * v.z, best);
		}
		return best;
	}

	const float Nearest = 0.3f; // cells between the eyes of the player and whatever strikes
	bool lies; Vector2 fell; // dying; where the player was then

	/// How far the body as it is now goes from its middle in a direction, in cells.
	float Reach(Vector2 towards, float size) {
		var b = Body.Bounds; var d = Quaternion.Euler(0, -facing.Yaw, 0) * new Vector3(towards.x, 0, towards.y);
		return (b.center.x * d.x + b.center.z * d.z + b.extents.x * Mathf.Abs(d.x) + b.extents.z * Mathf.Abs(d.z)) * size;
	}

	float room = -1; // how far it may draw back, which changes gradually; < 0: it does not

	/// How far a body at (x, z) can draw back from the eyes before its middle is at a wall or at the next creature. Its back may be in there: most are
	/// as thick as their cell, and the player does not see it. eye: the direction to the player.
	static float Behind(CharState c, GameState state, float x, float z, Vector2 eye) {
		const float Most = 2.5f, Step = 0.05f, Before = 0.1f;
		float free = Most; var level = state.Level;
		if (level != null) for (float t = Step; t < free; t += Step) {
			int cell = Coords.LocalToCell(new Vector3(x - eye.x * t, 0, z - eye.y * t), level);
			if (cell < 0 || Blocks(level.Terrain[cell])) free = t;
		}
		for (int i = 0; i < state.Chars.Count; i++) {
			var o = state.Chars[i];
			if (o == c || o.Kind == CharKind.Hero || o.Has(CharFlags.Dying)) continue;
			float dx = o.SmoothX / 16 - x, dz = -Foot(o, o.SmoothY) / 16 - z, along = -(dx * eye.x + dz * eye.y), across = Mathf.Abs(dx * eye.y - dz * eye.x);
			if (along > 0.3f && across < 0.6f) free = Mathf.Min(free, along - 0.5f); // as if its whole cell were full
		}
		return Mathf.Max(0, free - Before);
	}

	static bool Blocks(byte t) => Terrain.IsWall(t) || Terrain.IsDoor(t) && t != Terrain.OPEN_DOOR || t == Terrain.STATUE || t == Terrain.STATUE_SP || t == Terrain.BARRICADE
		|| t == Terrain.MINE_CRYSTAL || t == Terrain.MINE_BOULDER;

	float raised; // by this much a body that swells has lifted its bar

	/// Where the health bar hangs over the ground: above the head, and above the body as it is now when that grows past it
	/// (Goo pumping himself up). It rises with the body and sinks back slowly, so that it does not bounce with every breath.
	public float BarHeight(float dt) {
		float rest = Lift + Height + 0.1f, top = Through(Ground, Vector3.up);
		raised = Mathf.Max(0, Mathf.Max(top + 0.08f - rest, raised - dt * 0.25f)); // with three values at once it would make an array
		return rest + raised;
	}

	/// Between the front of a body at (x, z) and the eyes of the player, in cells.
	float Gap(float x, float z, float size, in ActorViewer v) =>
		Distance(x, z, v) - (look.Front > 0 ? look.Front : 5) / 16 * size;

	static float Distance(float x, float z, in ActorViewer v) => Mathf.Sqrt((v.Eye.x - x) * (v.Eye.x - x) + (v.Eye.z - z) * (v.Eye.z - z));

	/// The player's own body would fill the view; from any other place it is visible, if it may be.
	static bool Inside(CharState c, float x, float z, in ActorViewer v) =>
		c.Kind == CharKind.Hero && v.FirstPerson && (v.HideOwn || Mathf.Abs(v.Eye.x - x) < 0.7f && Mathf.Abs(v.Eye.z - z) < 0.7f);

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

/// How an armour comes off its bearer: every piece drops to the floor from where it was, slides clear of him, tips over outwards and crumbles.
public static class FallingClay {
	public const float Length = 0.6f;
	const float Crumbles = 0.44f, Gravity = 7.5f, Thick = 0.06f; // cells; as fast as things fall where a cell is 2 m

	/// The pose of the pieces t seconds after they broke off, into o (see Poser.Out). pieces: their bones, each in the part of the bearer that wore it;
	/// bearer, from: his parts and how they were posed, null: at rest. floor: its height below the bearer's feet, in cells of the mesh.
	public static void Pose(Rig pieces, Rig bearer, Vector4[] from, float floor, float t, float[] o) {
		for (int i = 0; i < pieces.Count; i++) {
			ref var b = ref pieces.Bones[i];
			int on = from == null ? -1 : bearer.Find(pieces.Bones[b.Parent].Name), k = i * 12;
			Vector4 r0 = new Vector4(1, 0, 0, 0), r1 = new Vector4(0, 1, 0, 0), r2 = new Vector4(0, 0, 1, 0);
			if (on >= 0) { r0 = from[on * 3]; r1 = from[on * 3 + 1]; r2 = from[on * 3 + 2]; }
			var p = new Vector4(b.Rest.X / 16, b.Rest.Y / 16, -b.Rest.Z / 16, 1); // its middle
			var c = new Vector3(Vector4.Dot(r0, p), Vector4.Dot(r1, p), Vector4.Dot(r2, p));
			var away = new Vector3(c.x, 0, c.z); away = away.sqrMagnitude < 1e-4f ? Vector3.back : away.normalized;
			float high = Mathf.Max(0, c.y - floor - Thick), down = Mathf.Min(high, Gravity / 2 * t * t), f = Mathf.Min(1, t / Mathf.Max(0.1f, Mathf.Sqrt(2 * high / Gravity)));
			var turn = Quaternion.AngleAxis((55 + 13 * (i % 3)) * f * f, Vector3.Cross(Vector3.up, away)); // its top goes outwards, not into him
			float size = Mathf.SmoothStep(1, 0, (t - Crumbles) / (Length - Crumbles));
			Vector3 at = c + away * (0.2f * Mathf.Min(1, 2 * f) * (1 - Mathf.Min(1, 2 * f) / 4)) + Vector3.down * (down + (1 - size) * Mathf.Min(Thick, Mathf.Max(0, c.y - floor)));
			for (int n = 0; n < 4; n++) {
				var v = turn * (n < 3 ? new Vector3(r0[n], r1[n], r2[n]) : new Vector3(r0.w, r1.w, r2.w) - c) * size;
				if (n == 3) v += at;
				o[k + n] = v.x; o[k + 4 + n] = v.y; o[k + 8 + n] = v.z;
			}
		}
	}
}
}
