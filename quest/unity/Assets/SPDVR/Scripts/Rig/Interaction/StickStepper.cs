// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System.Collections.Generic;
using SPDVR.Net;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// Turns the movement stick into single steps in one of eight directions, relative to where the player looks.
/// Holding repeats, but only while the hero really moves and nothing alarming happens: like the original's held keys,
/// a step that is blocked or attacks is not repeated until the stick was let go.
public sealed class StickStepper {
	/// The eight directions clockwise from north; dy grows southwards as in the game.
	public static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
	public static readonly int[] Dy = { -1, -1, 0, 1, 1, 1, 0, -1 };

	const float Engage = 0.6f, Release = 0.38f;
	/// Time for a thumb to arrive at a diagonal.
	const float Settle = 0.06f;
	/// Extra degrees before a held direction gives way to its neighbour.
	const float Sticky = 9;

	bool engaged, needRelease, steppedThisPush;
	float engagedAt, lastStepAt = -10;
	int dir = -1, lastCell = -1, level = -1, hp;
	readonly HashSet<int> seenEnemies = new HashSet<int>();
	readonly List<int> gone = new List<int>();

	/// Direction now pushed, 0..7 clockwise from north, or -1.
	public int Direction => engaged && !needRelease ? dir : -1;
	/// True in the frame in which the stick was pushed.
	public bool Pushed { get; private set; }

	/// The stick does nothing until it was let go: after a window, a cancelled selection, an alarm.
	public void RequireRelease() { needRelease = true; }

	/// heading: where the player looks, degrees clockwise from north (world-root space).
	/// may: a step may be sent now. Returns true with a direction when a step is to be sent.
	public bool Update(InteractionWorld w, Vector2 stick, float heading, float now, float repeat, bool may, out int dx, out int dy) {
		dx = dy = 0;
		Pushed = false;
		bool alarm = Alarm(w);
		float mag = stick.magnitude;
		bool released = false;
		if (!engaged && mag >= Engage) {
			engaged = true; engagedAt = now; dir = -1; lastCell = -1; steppedThisPush = false;
			Pushed = !needRelease;
			alarm = false; // pushed with full knowledge of what is in view
		} else if (engaged && mag < Release) {
			engaged = false; released = true;
		}
		if (!engaged && !released) { needRelease = false; return false; }
		if (engaged && alarm) needRelease = true;
		if (needRelease) { if (released) needRelease = false; return false; }

		if (engaged) {
			float angle = heading + Geo.Heading(new Vector3(stick.x, 0, stick.y));
			if (dir < 0 || Mathf.Abs(Geo.AngleTo(dir * 45f, angle)) > 22.5f + Sticky)
				dir = ((Mathf.RoundToInt(angle / 45f) % 8) + 8) % 8;
		}
		// a quick flick counts as one step even if it was over before the thumb settled
		if (released && steppedThisPush) return false;
		if (dir < 0 || !may || !released && now - engagedAt < Settle || now - lastStepAt < repeat) return false;

		int x = w.HeroCell % Mathf.Max(1, w.Width) + Dx[dir], y = w.HeroCell / Mathf.Max(1, w.Width) + Dy[dir];
		if (!w.Inside(x, y)) return false;
		int cell = x + y * w.Width;
		if (cell == lastCell) return false; // the hero did not get there: blocked, or it was an attack
		lastCell = cell; lastStepAt = now; steppedThisPush = true;
		dx = Dx[dir]; dy = Dy[dir];
		return true;
	}

	/// True when something happened that should stop a running hero: an enemy came into view, or a wound.
	bool Alarm(InteractionWorld w) {
		bool alarm = false;
		if (w.LevelSerial != level) { level = w.LevelSerial; seenEnemies.Clear(); alarm = true; }
		if (w.HeroHp < hp) alarm = true;
		hp = w.HeroHp;
		for (int i = 0; i < w.Chars.Count; i++)
			if (w.Chars[i].Kind == CharKind.Enemy && seenEnemies.Add(w.Chars[i].Id)) alarm = true;
		if (seenEnemies.Count > 0) {
			gone.Clear();
			foreach (int id in seenEnemies) {
				bool here = false;
				for (int i = 0; i < w.Chars.Count && !here; i++) here = w.Chars[i].Id == id;
				if (!here) gone.Add(id);
			}
			for (int i = 0; i < gone.Count; i++) seenEnemies.Remove(gone[i]);
		}
		return alarm;
	}
}
}
