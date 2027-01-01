// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;
using System.Collections.Generic;
using SPDVR.Net;

namespace SPDVR.Actors {

public struct FacingState {
	/// Degrees around the vertical axis, Unity's sense: at 0 a viewer looking along +z sees the sprite as drawn.
	public float Yaw;
	/// Which way along the viewer's horizon the figure looks: 1 right, -1 left.
	public sbyte Side;
	/// Seen from behind: the shader shows the back colours.
	public bool Away;
	public bool Turning, Placed;
}

/// Decides how a sprite solid stands in the room. The solids are flat-bodied and show the same picture on both broad
/// sides, so a figure never turns edge-on: it shows the viewer its broad side, tilted so far that one can still read
/// where it looks. All directions are horizontal unit vectors (x, z) in the space of the world root.
public static class Facing {
	const float MaxTilt = 40, TiltPerDegree = 0.7f, SideFlip = 0.25f, DeadBand = 20, SlowTurn = 300, FastTurn = 720;

	/// dir: where the figure looks. eye: from the figure to the viewer; may be zero when the viewer is right above.
	/// quick: it has just decided to look somewhere else; otherwise only the viewer moved, and small changes are ignored.
	public static void Turn(ref FacingState s, Stance stance, float gaze, bool facesLeft, float dirX, float dirZ, float eyeX, float eyeZ, bool quick, float dt) {
		float target = s.Yaw;
		if (stance == Stance.Flat) {
			if (dirX * dirX + dirZ * dirZ > 0.01f) target = YawOf(dirX, dirZ);
			if (facesLeft) target += 180;
			quick = true;
			s.Away = false;
		} else if (stance == Stance.Watch) {
			if (dirX * dirX + dirZ * dirZ > 0.01f) target = YawOf(-dirZ, dirX); // its front, not its right edge
			s.Turning = true;
			s.Away = false;
		} else {
			if (eyeX * eyeX + eyeZ * eyeZ < 0.01f) { s.Placed = true; return; }
			float rx = -eyeZ, rz = eyeX; // the viewer's right
			if (stance == Stance.Turn || stance == Stance.Fixed) { target = YawOf(rx, rz); s.Away = false; }
			else {
				float r = dirX * rx + dirZ * rz, t = dirX * eyeX + dirZ * eyeZ;
				if (s.Side == 0) s.Side = (sbyte)(r < 0 ? -1 : 1);
				else if (r > SideFlip) s.Side = 1;
				else if (r < -SideFlip) s.Side = -1;
				float towards = (float)(Math.Atan2(t, Math.Abs(r)) * 180 / Math.PI);
				if (towards < -30) s.Away = true;
				else if (towards > -15) s.Away = false;
				double tilt = Math.Max(-MaxTilt, Math.Min(MaxTilt, (towards - gaze) * TiltPerDegree)) * Math.PI / 180;
				float c = (float)Math.Cos(tilt) * s.Side, d = (float)Math.Sin(tilt);
				target = YawOf(c * rx + d * eyeX, c * rz + d * eyeZ);
				if (facesLeft) target += 180;
			}
		}
		target = Wrap(target);
		if (!s.Placed) { s.Placed = true; s.Yaw = target; s.Turning = false; return; }
		float delta = Wrap(target - s.Yaw);
		if (quick || Math.Abs(delta) > DeadBand) s.Turning = true;
		if (!s.Turning) return;
		float step = (quick ? FastTurn : SlowTurn) * dt;
		if (Math.Abs(delta) <= step) { s.Yaw = target; s.Turning = false; }
		else s.Yaw = Wrap(s.Yaw + Math.Sign(delta) * step);
	}

	/// The yaw that points the right edge of the sheet along (x, z).
	public static float YawOf(float x, float z) => (float)(Math.Atan2(-z, x) * 180 / Math.PI);

	public static float Wrap(float a) {
		a %= 360;
		return a > 180 ? a - 360 : a <= -180 ? a + 360 : a;
	}
}

/// Chests, tombs and the mimics that imitate them stand square to the grid and show their front to where the viewer was
/// when something square first stood in that cell. The answer is remembered per cell and shared by items and characters,
/// so neither its position nor a later turn can give a mimic away.
public sealed class SquareYaws {
	readonly Dictionary<int, float> byCell = new Dictionary<int, float>();
	public void Clear() { byCell.Clear(); }
	public float Get(int cell, float eyeX, float eyeZ) {
		if (byCell.TryGetValue(cell, out float yaw)) return yaw;
		// the front, -z of the model, towards the viewer
		if (Math.Abs(eyeX) > Math.Abs(eyeZ)) yaw = eyeX > 0 ? -90 : 90;
		else yaw = eyeZ > 0 ? 180 : 0;
		byCell.Add(cell, yaw);
		return yaw;
	}
}

/// Takes the 2D game's motion apart into movement over the floor and height. The game draws a jump by moving the sprite
/// up the screen, which on a floor seen in 3D would be a detour to the north. It does not tell us about jumps, but the
/// curves it uses are known (CharSprite.JumpTweener, effects/Pushing): the tracker finds the one that fits. Call once per game tick.
public sealed class HopTracker {
	const int Reach = 12, Span = Reach * 2 + 1, Models = 3;
	const float Cell = 16f;

	/// How far the sprite is above the floor, in px, at the last tick and the one before.
	public float Height { get; private set; }
	public float Previous { get; private set; }
	/// From the resting position at the start to the end of the present jump or push.
	public bool Airborne { get; private set; }

	float lastX, lastY, startX, startY, time;
	int still, samples;
	bool placed;
	float[] error;

	public void Reset() { placed = Airborne = false; Height = Previous = 0; }

	/// x, y: where the feet are, px, if the sprite is on the floor. walking: the game's own flag for ordinary steps.
	public void Tick(float x, float y, bool walking, float dt) {
		Previous = Height;
		if (!placed) { placed = true; lastX = x; lastY = y; return; }
		float moved = Math.Abs(x - lastX) + Math.Abs(y - lastY);
		if (!Airborne) {
			// far jumps within one tick are teleports
			if (!walking && moved > 0.3f && moved < 48) {
				Airborne = true; startX = lastX; startY = lastY; time = 0; samples = 0; still = 0;
				if (error == null) error = new float[Span * Span * Models];
				Array.Clear(error, 0, error.Length);
			}
		} else {
			still = moved < 0.05f ? still + 1 : 0;
			if (walking || still >= 2 || moved > 48) { Airborne = false; Height = 0; }
		}
		lastX = x; lastY = y;
		if (!Airborne) { Height = 0; return; }
		time += dt;
		samples++;
		Fit(x - startX, y - startY);
	}

	/// Compares the path so far with every jump and push to a cell nearby.
	void Fit(float x, float y) {
		float best = float.MaxValue, height = 0;
		int k = 0;
		for (int j = -Reach; j <= Reach; j++) for (int i = -Reach; i <= Reach; i++) {
			float cells = (float)Math.Sqrt(i * i + j * j), d = Math.Max(1, cells);
			for (int m = 0; m < Models; m++, k++) {
				if (i == 0 && j == 0) continue;
				float p = Math.Min(1, time / (m == 2 ? 0.15f : 0.1f * d)), rise = 0;
				if (m == 0) rise = 8 * d * p * (1 - p);       // CharSprite.jump: 2 px per cell high, 0.1 s per cell
				else if (m == 2) p = 2 * p - p * p;           // Pushing: 0.15 s, slowing down
				float ex = i * Cell * p - x, ey = j * Cell * p - rise - y;
				error[k] += ex * ex + ey * ey;
				if (error[k] < best) { best = error[k]; height = rise; }
			}
		}
		Height = best > 9 * samples ? 0 : height; // something else is moving it: leave it on the floor
	}
}

/// How high a jumping character is, px. The game says so (CharState.Lift); HopTracker guesses for one that does not.
public sealed class JumpHeight {
	readonly HopTracker hop = new HopTracker();
	/// At the last tick and the one before.
	public float Now { get; private set; }
	public float Previous { get; private set; }
	/// Between the first and the last tick of a jump, or of a push when it is guessed.
	public bool Airborne { get; private set; }

	/// x, y: the feet as drawn, px. lift: what the game says. told: it has said it before, for anyone, so 0 means 0.
	public void Tick(float x, float y, bool walking, float dt, float lift, bool told) {
		if (told) { Previous = Now; Now = lift; Airborne = lift > 0; return; }
		hop.Tick(x, y, walking, dt);
		Previous = hop.Previous; Now = hop.Height; Airborne = hop.Airborne;
	}

	/// It stands at this place, whatever it looked like before.
	public void Rest(float x, float y, float dt) { hop.Reset(); hop.Tick(x, y, false, dt); Now = Previous = 0; Airborne = false; }
}

/// The vault of the Imp's quest is won by staying out of sight of its guards. The 2D game shows which way they go only by
/// their steps and by the side they face; in 3D, where one looks at them from their own height, a mark on the floor before
/// their feet tells the same.
public static class Patrols {
	public static bool Marked(LevelState level, CharState c, bool disguised) =>
		level != null && level.ClassName == "VaultLevel" && c.Kind == CharKind.Enemy && !disguised && c.Hp > 0 &&
		!c.Has(CharFlags.Dying) && !c.Has(CharFlags.Sleeping) && !c.Has(CharFlags.Invisible);
}

/// Reads what a shop asks for something out of the heap's title, which is the translated "%1$dg: %2$s" or "%2$s - %1$d zl.".
public static class ShopPrice {
	/// -1 when there is none.
	public static int Parse(string title) {
		if (string.IsNullOrEmpty(title)) return -1;
		int at = 0;
		if (!Digit(title[0])) {
			at = Math.Max(title.LastIndexOf(':'), title.LastIndexOf('\uFF1A'));
			if (at < 0) at = title.LastIndexOf(" - ", StringComparison.Ordinal);
			if (at < 0) return -1;
		}
		while (at < title.Length && !Digit(title[at])) at++;
		if (at == title.Length) return -1;
		int value = 0;
		for (; at < title.Length && Digit(title[at]) && value < 100000000; at++) value = value * 10 + title[at] - '0';
		return value;
	}
	static bool Digit(char c) => c >= '0' && c <= '9';
}
}
