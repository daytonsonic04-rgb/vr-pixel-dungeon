// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// Where the tracking space and the world root are, and the conversions between them.
public struct ViewPose {
	public Vector3 RigPosition;
	public float RigYaw;
	public Vector3 RootPosition;
	public float RootYaw, RootScale;

	public Vector3 TrackingToWorld(Vector3 p) => RigPosition + Geo.RotateYaw(p, RigYaw);
	public Vector3 WorldToTracking(Vector3 p) => Geo.RotateYaw(p - RigPosition, -RigYaw);
	public Vector3 WorldToRoot(Vector3 p) => Geo.RotateYaw(p - RootPosition, -RootYaw) / RootScale;
	public Vector3 RootToWorld(Vector3 p) => RootPosition + Geo.RotateYaw(p * RootScale, RootYaw);
	public Vector3 TrackingToRoot(Vector3 p) => WorldToRoot(TrackingToWorld(p));
	public Vector3 DirToRoot(Vector3 trackingDir) => Geo.RotateYaw(trackingDir, RigYaw - RootYaw);
	/// Heading in the level (0 = north) of a heading in tracking space.
	public float HeadingToRoot(float heading) => heading + RigYaw - RootYaw;
}

/// Moves the player's viewpoint: follows the hero, turns, keeps the head out of walls, and switches between standing
/// in the dungeon and looking down on it as a model. Pure arithmetic; the driver copies the results to transforms.
public sealed class ViewRig {
	public const float FirstPersonScale = 2f;      // metres per cell
	public const float DioramaScale = 0.12f;
	/// The smallest shows the largest floors whole, less than a metre wide.
	public const float MinDioramaScale = 0.015f, MaxDioramaScale = 0.4f;
	/// How far from its middle the model is easy to see, metres. It opens so that all that is known of the floor lies
	/// within, if that leaves cells of at least the second size. Never larger than DioramaScale.
	const float Reach = 0.5f, OpenMinScale = 0.02f;
	/// How far the model lies below the eyes. Measured from the head, not from the floor: a floor that the headset has
	/// wrong would bring the model up to the face.
	public const float TableBelowEyes = 0.55f;
	const float TableLowest = 1.4f, TableHighest = 0.15f; // where a hand may drag it, below the eyes
	/// Distance the head keeps from walls, cells. The near clip plane must be closer than this.
	public const float HeadMargin = 0.15f;
	/// How far the head may lean from the hero, cells. Below 0.707, so it can never pass a corner diagonally.
	public const float MaxLean = 0.6f;
	const float StandingEyes = 1.6f;

	// glide, in cells per second
	const float GlideMin = 2f, GlideMax = 6f, FollowMax = 14f, GlideTime = 0.2f;
	const float TravelDistance = 2.5f, JumpDistance = 4f;
	const float FadeOut = 0.07f, FadeIn = 0.14f, ArrivedAfter = 0.12f, LongestTravel = 2.5f;
	/// Blinks never follow each other faster than this, so that holding the stick does not make the view flicker.
	const float BlinkPause = 0.35f;

	public ViewMode Mode { get; private set; } = ViewMode.FirstPerson;
	/// The mode it is changing to, or already in.
	public ViewMode TargetMode => black == BlackReason.Mode ? nextMode : Mode;
	public ViewPose Pose;
	/// 0 clear .. 1 black.
	public float Fade { get; private set; }
	/// 0 none .. 1 strongest narrowing of the view, already scaled by the setting.
	public float Vignette { get; private set; }
	/// The viewpoint is not where the hero is yet.
	public bool Travelling => black != BlackReason.None;

	/// On a way so long that the view goes black on it. Only then is the hero to be seen running ahead; on any other walk the player
	/// would see himself leave his own eyes.
	public bool LongWay { get; private set; }
	int clicks;
	float idleSince, walked, blackAt; // cells he has gone on it, and after which it goes black at the latest

	enum BlackReason { None, Blink, Travel, Mode }
	BlackReason black;
	ViewMode nextMode;
	float blackSince, clearSince = -10;

	bool placed;
	int level = int.MinValue;
	Vector3 follow;        // hero position as followed, world-root space
	Vector3 lastHero;
	float heroMovedAt = -10;
	Vector3 lean;          // rig offset from the followed hero, metres, first person
	float yaw;             // first person rig heading
	float floor;           // height of what the hero stands on, as followed, cells
	float eyeOffset;       // added height for seated players
	/// The player's own correction of the eye height in first person, metres.
	public float ExtraHeight;
	float speedVignette;

	// diorama
	Vector3 anchor = new Vector3(0, 0.9f, 0.55f); // tracking space: where the focus sits
	Vector3 focus;         // world-root space: the point shown at the anchor
	Vector3 focusTarget;
	float tableYaw, tableScale = DioramaScale;
	bool ownScale;         // the player has zoomed: kept until Recentre
	bool dragged;          // the player has moved the model by hand: it only follows the hero's steps then
	Vector3 knownMin, knownMax; // what is known of the floor, world-root space
	uint knownTick;
	InteractionWorld map;  // as of the last frame
	float eyes = StandingEyes; // height of the head in tracking space
	bool grabbing, twoHanded;
	Vector3 grabA, grabB;

	public ViewRig() { Pose.RootScale = FirstPersonScale; }

	public float TableScale => tableScale;

	/// Advances one frame. heroAt: the hero's smoothly moving position in world-root space.
	public void Update(InteractionWorld w, InteractionSettings s, Vector3 head, Quaternion headRotation, float now, float dt) {
		Vector3 hero = Geo.Flat(w.HeroPosition);
		map = w; eyes = head.y;
		if (!placed || level != w.LevelSerial) {
			bool first = !placed;
			placed = true; level = w.LevelSerial;
			follow = focus = focusTarget = lastHero = hero;
			lean = -Geo.Flat(Geo.RotateYaw(head, yaw));
			dragged = false;
			if (first) SetHeight(s, head);
			if (Mode == ViewMode.Diorama) { lastHero = hero; MeasureKnown(); focus = focusTarget = Middle(); }
			black = BlackReason.None; Fade = 1; // a new level fades in
			LongWay = false; clicks = w.Clicks;
			floor = w.HeroPosition.y;
		}
		if (s.Seated != seated) { // changed on the settings board; the eyes jump behind a short darkness, as in Recentre
			SetHeight(s, head);
			if (Mode == ViewMode.FirstPerson) Fade = Mathf.Max(Fade, 0.8f);
		}
		// up a pedestal with the step onto it; behind a fade at once
		floor = Fade >= 1 ? w.HeroPosition.y : Mathf.MoveTowards(floor, w.HeroPosition.y, dt * 0.8f);
		if ((hero - lastHero).magnitude > 0.002f) heroMovedAt = now;
		bool heroMoving = now - heroMovedAt < ArrivedAfter;

		if (w.Clicks != clicks) { clicks = w.Clicks; LongWay = s.Move != MoveMode.Follow && GoesBlack(w, hero, w.ClickedCell, out blackAt); walked = 0; idleSince = now; }
		walked += Geo.Flat(hero - lastHero).magnitude;
		if (heroMoving || black != BlackReason.None || Geo.Flat(hero - follow).magnitude > 0.1f) idleSince = now;
		if (now - idleSince > 1) LongWay = false; // arrived, or never left

		Vector3 before = follow;
		FollowHero(w, s, hero, now, dt, heroMoving);

		float speed = dt > 0 && Mode == ViewMode.FirstPerson && black == BlackReason.None ? (follow - before).magnitude / dt : 0;
		if (speed > 40) speed = 0; // a jump behind a fade
		float want = Mathf.Clamp01(speed / 4f) * s.Vignette;
		if (turningSmoothly) want = Mathf.Max(want, 0.7f * s.Vignette);
		turningSmoothly = false;
		speedVignette = Approach(speedVignette, want, dt / (want > speedVignette ? 0.08f : 0.25f));
		Vignette = speedVignette;

		if (Mode == ViewMode.FirstPerson) {
			// stepping on uses up the lean, so the player returns to the middle without a movement of its own
			float moved = Mathf.Min((follow - before).magnitude, 1);
			Vector3 off = HeadOffset(head);
			if (moved > 0) off *= Mathf.Max(0, 1 - 0.5f * moved);
			off = KeepInside(w, off);
			SetHeadOffset(head, off);
		} else {
			Vector3 step = hero - lastHero;
			if (w.Tick != knownTick) MeasureKnown();
			if (dragged) focusTarget += step; else { lastHero = hero; focusTarget = Middle(); }
			focus = Vector3.Lerp(focus, focusTarget, 1 - Mathf.Exp(-dt / 0.12f));
		}
		lastHero = hero;
		Compose();
	}

	bool turningSmoothly;

	void FollowHero(InteractionWorld w, InteractionSettings s, Vector3 hero, float now, float dt, bool heroMoving) {
		float distance = (hero - follow).magnitude;
		if (black == BlackReason.None) {
			Fade = Mathf.Max(0, Fade - dt / FadeIn);
			if (Mode == ViewMode.Diorama) { follow = hero; return; }
			if (distance < 1e-4f) return;
			bool jump = distance > JumpDistance;
			// whoever has seen himself run ahead does not catch up with himself in the light, should the game be slow at the moment
			bool travel = s.Move != MoveMode.Follow && (distance > TravelDistance || LongWay && heroMoving && walked >= blackAt);
			bool blink = s.Move == MoveMode.Blink && distance > 0.3f && now - clearSince > BlinkPause;
			// between two walls that touch at a corner there is no room for a head: never slide through there
			bool squeeze = Squeezes(w, follow, hero);
			if (jump || travel || blink || squeeze) {
				black = jump || travel ? BlackReason.Travel : BlackReason.Blink;
				blackSince = now;
				return;
			}
			if (s.Move == MoveMode.Blink) return;
			float top = s.Move == MoveMode.Follow ? FollowMax : GlideMax;
			float v = Mathf.Clamp(distance / GlideTime, GlideMin, top);
			follow = Vector3.MoveTowards(follow, hero, v * dt);
			return;
		}
		Fade = Mathf.Min(1, Fade + dt / FadeOut);
		if (Fade < 1) return;
		if (black == BlackReason.Mode) { SwitchNow(); black = BlackReason.None; return; }
		follow = hero;
		bool waitMore = heroMoving && now - blackSince < LongestTravel;
		if (!waitMore) { black = BlackReason.None; clearSince = now; walked = 0; }
	}

	/// The game's hero takes this long for a cell, in seconds (measured). He has to get this much further ahead than needed to count: a
	/// frame more or less must not decide it.
	const float HeroStep = 0.1f, Surely = 0.25f;
	int[] steps = System.Array.Empty<int>();
	readonly System.Collections.Generic.Queue<int> open = new System.Collections.Generic.Queue<int>();

	/// Walks the way the hero will take, with the view behind him as in FollowHero, and sees if he gets too far ahead.
	bool GoesBlack(InteractionWorld w, Vector3 from, int to, out float after) {
		after = 0;
		int at = Mathf.FloorToInt(from.x) + Mathf.FloorToInt(-from.z) * w.Width;
		if (Mode != ViewMode.FirstPerson || !w.Valid(to) || !w.Valid(at) || to == at) return false;
		if (steps.Length != w.Terrain.Length) steps = new int[w.Terrain.Length];
		System.Array.Clear(steps, 0, steps.Length);
		open.Clear(); open.Enqueue(to); steps[to] = 1;
		while (open.Count > 0 && steps[at] == 0) {
			int c = open.Dequeue();
			for (int i = 0; i < 8; i++) {
				int n = Beside(w, c, i);
				if (n < 0 || steps[n] != 0 || n != at && !(w.Known(n) && w.Passable(n))) continue;
				steps[n] = steps[c] + 1; open.Enqueue(n);
			}
		}
		if (steps[at] == 0) return false;
		const float Dt = HeroStep / 8;
		Vector3 hero = from, view = follow;
		while (at != to) {
			int next = -1;
			for (int i = 0; i < 8 && next < 0; i++) { int n = Beside(w, at, i); if (n >= 0 && steps[n] == steps[at] - 1) next = n; }
			if (next < 0) return false;
			Vector3 start = hero, end = Geo.Flat(w.Centre(next));
			for (int k = 1; k <= 8; k++) {
				hero = Vector3.Lerp(start, end, k / 8f); after += (end - start).magnitude / 8;
				float distance = (hero - view).magnitude;
				if (distance > TravelDistance + Surely) return true;
				view = Vector3.MoveTowards(view, hero, Mathf.Clamp(distance / GlideTime, GlideMin, GlideMax) * Dt);
			}
			at = next;
		}
		return false;
	}

	/// The neighbours in the order in which the original tries them: straight ones first. -1 outside.
	static int Beside(InteractionWorld w, int c, int i) {
		int x = c % w.Width + (i == 0 || i == 4 || i == 6 ? -1 : i == 1 || i == 5 || i == 7 ? 1 : 0);
		int y = c / w.Width + (i == 2 || i == 4 || i == 5 ? -1 : i == 3 || i == 6 || i == 7 ? 1 : 0);
		return w.Inside(x, y) ? x + y * w.Width : -1;
	}

	/// A diagonal between two solid cells.
	static bool Squeezes(InteractionWorld w, Vector3 a, Vector3 b) {
		int ax = Mathf.FloorToInt(a.x), ay = Mathf.FloorToInt(-a.z), bx = Mathf.FloorToInt(b.x), by = Mathf.FloorToInt(-b.z);
		int dx = System.Math.Sign(b.x - a.x), dy = System.Math.Sign(a.z - b.z);
		if (Mathf.Abs(b.x - a.x) < 0.1f || Mathf.Abs(b.z - a.z) < 0.1f) return false;
		if (ax == bx && ay == by) return false;
		return w.BlocksHead(ax + dx, ay) && w.BlocksHead(ax, ay + dy);
	}

	// ---- head and walls

	/// Horizontal offset of the head from the followed hero position, in cells of the world root.
	Vector3 HeadOffset(Vector3 head) => Geo.Flat(lean + Geo.RotateYaw(head, yaw)) / FirstPersonScale;
	void SetHeadOffset(Vector3 head, Vector3 cells) => lean = Geo.Flat(cells * FirstPersonScale - Geo.RotateYaw(head, yaw));

	/// The nearest offset that keeps the head within reach of the hero and clear of anything solid or unseen.
	/// When the player physically walks on, the world comes along instead of letting the head through the wall.
	public Vector3 KeepInside(InteractionWorld w, Vector3 off) {
		if (off.magnitude > MaxLean) off = off.normalized * MaxLean;
		int hx = Mathf.FloorToInt(follow.x), hy = Mathf.FloorToInt(-follow.z);
		for (int pass = 0; pass < 2; pass++) {
			for (int y = hy - 1; y <= hy + 1; y++)
				for (int x = hx - 1; x <= hx + 1; x++) {
					if (x == hx && y == hy || !w.BlocksHead(x, y)) continue;
					float px = follow.x + off.x, pz = follow.z + off.z;
					float l = px - (x - HeadMargin), r = x + 1 + HeadMargin - px;
					float f = pz - (-(y + 1) - HeadMargin), b = -y + HeadMargin - pz;
					if (l <= 0 || r <= 0 || f <= 0 || b <= 0) continue;
					// leave towards the hero's own cell, never through to the far side
					bool canX = x != hx, canZ = y != hy;
					float outX = x > hx ? l : r, outZ = y > hy ? b : f;
					if (canX && (!canZ || outX <= outZ)) off.x += x > hx ? -outX : outX;
					else off.z += y > hy ? outZ : -outZ;
				}
		}
		return off;
	}

	/// Current head position in cells relative to the hero; for tests and for the driver's safety fade.
	public Vector3 Lean(Vector3 head) => HeadOffset(head);

	// ---- turning

	public void Turn(float degrees, Vector3 head, bool smooth) {
		if (Mode == ViewMode.Diorama) {
			// turning right shows what is on the right: the model turns the other way, about its focus
			tableYaw = Wrap(tableYaw - degrees);
			Compose();
			return;
		}
		Vector3 off = HeadOffset(head);
		yaw = Wrap(yaw + degrees);
		SetHeadOffset(head, off); // about the head, not about the middle of the room
		if (smooth) turningSmoothly = true;
		Compose();
	}

	// ---- modes

	public void ToggleMode(float now, Vector3 head, Quaternion headRotation, InteractionSettings s) {
		if (black == BlackReason.Mode) return;
		nextMode = Mode == ViewMode.FirstPerson ? ViewMode.Diorama : ViewMode.FirstPerson;
		black = BlackReason.Mode; blackSince = now;
		pendingHead = head; pendingHeading = Geo.Heading(headRotation); pendingSettings = s;
	}

	Vector3 pendingHead;
	float pendingHeading;
	InteractionSettings pendingSettings;

	/// Keeps the pose used when the screen is black up to date while it fades.
	public void TrackHead(Vector3 head, Quaternion rotation) { pendingHead = head; pendingHeading = Geo.Heading(rotation); }

	void SwitchNow() {
		EndGrab();
		if (nextMode == ViewMode.Diorama) {
			// the model lies in front of the player, seen in the direction the player was looking
			tableYaw = Wrap(-yaw);
			Mode = ViewMode.Diorama;
			PlaceTable();
		} else {
			yaw = Wrap(-tableYaw);
			Mode = ViewMode.FirstPerson;
			follow = lastHero;
			lean = -Geo.Flat(Geo.RotateYaw(pendingHead, yaw));
		}
		speedVignette = 0;
		if (pendingSettings != null) SetHeight(pendingSettings, pendingHead);
	}

	/// First person: the hero's cell comes under the player and eye height is measured again.
	/// Diorama: the model comes back in front of the player, and shows all that is known of the floor.
	public void Recentre(Vector3 head, Quaternion headRotation, InteractionSettings s) {
		TrackHead(head, headRotation);
		SetHeight(s, head);
		if (Mode == ViewMode.FirstPerson) SetHeadOffset(head, Vector3.zero);
		else { ownScale = false; PlaceTable(); }
		Fade = Mathf.Max(Fade, 0.8f);
		Compose();
	}

	void PlaceTable() {
		Vector3 ahead = Geo.RotateYaw(new Vector3(0, 0, 1), pendingHeading);
		anchor = Geo.Flat(pendingHead) + ahead * 0.55f;
		anchor.y = pendingHead.y - TableBelowEyes;
		dragged = false;
		MeasureKnown();
		Vector3 size = knownMax - knownMin;
		if (!ownScale) tableScale = Mathf.Clamp(2 * Reach / Mathf.Max(size.x, size.z), OpenMinScale, DioramaScale);
		focus = focusTarget = Middle();
	}

	void MeasureKnown() {
		int hx = Mathf.FloorToInt(lastHero.x), hy = Mathf.FloorToInt(-lastHero.z);
		int left = hx, right = hx, top = hy, bottom = hy;
		if (map != null && map.Width > 0) {
			knownTick = map.Tick;
			for (int i = 0; i < map.Flags.Length; i++) {
				if (!map.Known(i)) continue;
				int x = i % map.Width, y = i / map.Width;
				left = Mathf.Min(left, x); right = Mathf.Max(right, x); top = Mathf.Min(top, y); bottom = Mathf.Max(bottom, y);
			}
		}
		knownMin = new Vector3(left, 0, -bottom - 1); knownMax = new Vector3(right + 1, 0, -top);
	}

	/// What the model is centred on: the middle of the known floor as long as all of it is within reach at this size,
	/// otherwise the hero, but no further out than needed to fill the view.
	Vector3 Middle() {
		float r = Reach / tableScale;
		return new Vector3(Along(lastHero.x, knownMin.x, knownMax.x, r), 0, Along(lastHero.z, knownMin.z, knownMax.z, r));
	}
	static float Along(float hero, float min, float max, float r) => max - min <= 2 * r ? (min + max) * 0.5f : Mathf.Clamp(hero, min + r, max - r);

	bool seated; // as last measured
	void SetHeight(InteractionSettings s, Vector3 head) {
		seated = s.Seated;
		eyeOffset = s.Seated && head.y > 0.3f ? Mathf.Clamp(StandingEyes - head.y, 0, 1.2f) : 0;
	}

	// ---- the model on the table

	public void Zoom(float factor) {
		if (Mode != ViewMode.Diorama) return;
		tableScale = Mathf.Clamp(tableScale * factor, MinDioramaScale, MaxDioramaScale);
		ownScale = true;
		Compose();
	}

	/// One hand drags the model, two hands also turn and scale it. Positions in tracking space.
	public void Grab(Vector3 a, bool second, Vector3 b) {
		if (Mode != ViewMode.Diorama || black != BlackReason.None) { EndGrab(); return; }
		if (!grabbing || twoHanded != second) { grabbing = true; twoHanded = second; grabA = a; grabB = b; return; }
		Vector3 from = second ? (grabA + grabB) * 0.5f : grabA, to = second ? (a + b) * 0.5f : a;
		// the point of the level that was held stays in the hand
		Vector3 held = ToLevel(from);
		if (second) {
			Vector3 v0 = grabB - grabA, v1 = b - a;
			if (v0.magnitude > 0.05f && v1.magnitude > 0.05f) {
				tableScale = Mathf.Clamp(tableScale * v1.magnitude / v0.magnitude, MinDioramaScale, MaxDioramaScale);
				ownScale = true;
				if (Geo.Flat(v0).magnitude > 0.05f && Geo.Flat(v1).magnitude > 0.05f)
					tableYaw = Wrap(tableYaw + Geo.AngleTo(Geo.Heading(v0), Geo.Heading(v1)));
			}
		}
		// no jump when the head has moved since and the model is already beyond the limits
		anchor.y = Mathf.Clamp(anchor.y + to.y - from.y, Mathf.Min(anchor.y, eyes - TableLowest), Mathf.Max(anchor.y, eyes - TableHighest));
		Vector3 shift = held - ToLevel(to);
		shift.y = 0;
		focus += shift; focusTarget = focus; dragged = true;
		grabA = a; grabB = b;
		Compose();
	}
	public void EndGrab() { grabbing = false; }
	public bool Grabbing => grabbing;

	Vector3 ToLevel(Vector3 tracking) => focus + Geo.RotateYaw(Geo.Flat(tracking - anchor), -tableYaw) / tableScale;

	void Compose() {
		if (Mode == ViewMode.FirstPerson) {
			Pose.RootPosition = Vector3.zero; Pose.RootYaw = 0; Pose.RootScale = FirstPersonScale;
			Pose.RigPosition = follow * FirstPersonScale + lean + new Vector3(0, eyeOffset + ExtraHeight + floor * FirstPersonScale, 0);
			Pose.RigYaw = yaw;
		} else {
			Pose.RigPosition = Vector3.zero; Pose.RigYaw = 0;
			Pose.RootYaw = tableYaw; Pose.RootScale = tableScale;
			Pose.RootPosition = anchor - Geo.RotateYaw(focus * tableScale, tableYaw);
		}
	}

	static float Wrap(float a) { a %= 360; return a < 0 ? a + 360 : a; }
	static float Approach(float a, float b, float step) => a < b ? Mathf.Min(b, a + step) : Mathf.Max(b, a - step);
}
}
