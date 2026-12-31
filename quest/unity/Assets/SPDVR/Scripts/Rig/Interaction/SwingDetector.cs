// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Rig.Interaction {

public struct Swing {
	/// Horizontal direction of the blow in tracking space, normalised.
	public Vector3 Direction;
	public float Speed;
}

/// Recognises a blow with the weapon hand and ignores waving, gesturing, walking and controllers being put down.
/// A blow is one fast, straight, long enough movement of the weapon in front of the body. It is reported while
/// the hand is still moving, once, and the hand must come to rest before the next one can count.
public sealed class SwingDetector {
	public const float Cooldown = 0.45f;
	/// The point whose movement counts lies this far along the weapon, so that a flick of the wrist strikes too.
	const float Reach = 0.25f;
	const float MinPath = 0.32f;      // m
	const float MinTime = 0.05f;      // s
	const float Straightness = 0.75f;
	const float RestSpeed = 0.8f;     // m/s
	/// A to-and-fro movement shorter than this is a wave, not a series of blows.
	const float WavePath = 0.5f;
	const float WaveGap = 0.35f;      // s

	readonly MotionTrack track = new MotionTrack(), headTrack = new MotionTrack();
	bool inStroke, spent;
	float strokeStart, path;
	Vector3 start, previous;
	float lastFired = -10, lastStrokeEnd = -10, lastStrokePath;
	Vector3 lastStrokeDir;

	public float Speed { get; private set; }

	public void Reset() { track.Clear(); headTrack.Clear(); inStroke = spent = false; Speed = 0; }

	/// Feed every frame. Returns true once per blow. threshold: speed in m/s from which a movement counts.
	public bool Update(in HandInput hand, Vector3 headPosition, float now, float threshold, out Swing swing) {
		swing = default;
		if (!hand.Tracked) { Reset(); return false; }
		Vector3 forward = hand.Rotation * new Vector3(0, 0, 1);
		Vector3 tip = hand.Position + forward * Reach;
		bool fits = track.Add(tip, now);
		fits &= headTrack.Add(headPosition, now);
		if (!fits) { inStroke = spent = false; previous = tip; Speed = 0; return false; }
		// leaning or walking moves the hand too; that is not a blow
		Vector3 headVelocity = headTrack.Velocity();
		Vector3 v = track.Velocity() - headVelocity;
		float speed = Speed = v.magnitude;
		Vector3 relative = tip - headPosition;

		if (!inStroke) {
			if (speed >= threshold) {
				inStroke = true; spent = false; strokeStart = now; path = 0;
				start = previous = relative;
			}
			return false;
		}

		path += (relative - previous).magnitude;
		previous = relative;
		Vector3 net = relative - start;
		// the hand turned round or slowed down: this stroke is over
		if (speed < RestSpeed || Vector3.Dot(v, net) < 0 && net.magnitude > 0.05f) {
			lastStrokeEnd = now; lastStrokePath = path; lastStrokeDir = net.normalized;
			inStroke = false;
			return false;
		}
		if (spent || now - lastFired < Cooldown || speed < threshold) return false;
		if (path < MinPath || now - strokeStart < MinTime || net.magnitude < Straightness * path) return false;

		Vector3 dir = v / speed, flat = Geo.Flat(relative);
		// up means raising a hand, not striking; the arm's own weight bringing it down from the chest is putting it away
		if (dir.y > 0.75f) { spent = true; return false; }
		if (dir.y < -0.75f && start.y < -0.3f) { spent = true; return false; }
		// next to the head or behind it: scratching, adjusting the headset
		if (flat.magnitude < 0.28f) return false;
		// waving: the way back of a short movement that has just ended
		bool wave = strokeStart - lastStrokeEnd < WaveGap && lastStrokePath < WavePath
			&& Vector3.Dot(net.normalized, lastStrokeDir) < -0.5f;
		if (wave && path < WavePath) return false;

		// a slash moves sideways past the target, a thrust towards it: where the weapon is counts more than where it goes
		Vector3 aim = flat.normalized * 0.65f + Geo.Flat(dir) * 0.35f;
		if (aim.sqrMagnitude < 0.01f) aim = flat;
		spent = true; lastFired = now;
		swing.Direction = aim.normalized;
		swing.Speed = speed;
		return true;
	}

	/// Which character a blow hits: one that can be attacked, within reach degrees of the blow, the one closest to
	/// it, with some weight on where the player looks and on who is nearer. Returns an index into w.Chars or -1.
	/// Directions and the eye are in world-root local space.
	public static int Target(InteractionWorld w, Vector3 eye, Vector3 blow, Vector3 look, float reach = 60) {
		int best = -1;
		float bestScore = float.MaxValue;
		float blowHeading = Geo.Heading(blow), lookHeading = Geo.Heading(look);
		for (int i = 0; i < w.Chars.Count; i++) {
			PickChar c = w.Chars[i];
			if (!w.CanAttack(c)) continue;
			float heading = Geo.Heading(w.Centre(c.Cell) - eye);
			float off = Mathf.Abs(Geo.AngleTo(blowHeading, heading));
			if (off > (c.Spire ? 45 : reach)) continue; // as strict as digging: rock beside it may be meant
			// a spear reaches past the first enemy; one cell farther has to be 25 degrees better aimed at
			int far = Mathf.Max(Mathf.Abs(c.Cell % w.Width - w.HeroCell % w.Width), Mathf.Abs(c.Cell / w.Width - w.HeroCell / w.Width));
			float score = off + 0.35f * Mathf.Abs(Geo.AngleTo(lookHeading, heading)) + 25 * far;
			if (score < bestScore) { bestScore = score; best = i; }
		}
		return best;
	}

	/// The rock a blow with the pickaxe digs: next to the hero and before him, both by the blow and by the look.
	/// Digging costs turns, so this is stricter than an attack. Returns a cell or -1.
	public static int Rock(InteractionWorld w, Vector3 eye, Vector3 blow, Vector3 look) {
		if (!w.PickaxeInHand || !w.Mining || !w.Valid(w.HeroCell)) return -1;
		int best = -1;
		float bestScore = float.MaxValue, blowHeading = Geo.Heading(blow), lookHeading = Geo.Heading(look);
		for (int k = 0; k < 8; k++) {
			int x = w.HeroCell % w.Width + StickStepper.Dx[k], y = w.HeroCell / w.Width + StickStepper.Dy[k];
			if (!w.Inside(x, y) || !w.Mineable(x + y * w.Width)) continue;
			float heading = Geo.Heading(w.Centre(x + y * w.Width) - eye);
			float off = Mathf.Abs(Geo.AngleTo(blowHeading, heading)), seen = Mathf.Abs(Geo.AngleTo(lookHeading, heading));
			if (off > 45 || seen > 45) continue;
			if (off + seen < bestScore) { bestScore = off + seen; best = x + y * w.Width; }
		}
		return best;
	}
}

/// Recognises a throwing motion made while the trigger is held. The target is the one that was aimed at when the
/// arm began to move, because the ray sweeps wildly during a throw.
public sealed class ThrowDetector {
	const float MoveSpeed = 1.1f, ThrowSpeed = 1.9f; // m/s
	const float Late = 0.16f; // the trigger may be let go this long after the fastest moment
	readonly MotionTrack track = new MotionTrack();
	float peak, peakAt = -10;
	Vector3 peakVelocity;
	bool moving;

	/// The arm is moving: keep the target that was locked.
	public bool Moving => moving;

	public void Reset() { track.Clear(); peak = 0; peakAt = -10; moving = false; }

	public void Update(in HandInput hand, float now) {
		if (!hand.Tracked) { Reset(); return; }
		if (!track.Add(hand.Position, now)) { peak = 0; moving = false; return; }
		Vector3 v = track.Velocity();
		float s = v.magnitude;
		if (s >= MoveSpeed) moving = true; else if (now - peakAt > Late) moving = false;
		if (now - peakAt > Late) peak = 0;
		if (s > peak) { peak = s; peakAt = now; peakVelocity = v; }
	}

	/// Call when the trigger is let go. True when that was a throw; velocity is in tracking space.
	public bool Released(float now, out Vector3 velocity) {
		velocity = peakVelocity;
		return peak >= ThrowSpeed && now - peakAt <= Late;
	}

	/// The cell a throw goes to. locked: the cell aimed at before the arm moved, or -1. Returns -1 when the throw
	/// went nowhere sensible, for example over the shoulder; nothing is thrown then.
	public static int Target(InteractionWorld w, Vector3 eye, Vector3 flight, int locked, int maxRange) {
		Vector3 flat = Geo.Flat(flight);
		if (flat.magnitude < 0.35f * flight.magnitude) return -1; // straight up or down
		float heading = Geo.Heading(flat);
		if (w.Valid(locked) && Mathf.Abs(Geo.AngleTo(heading, Geo.Heading(w.Centre(locked) - eye))) <= 50) return locked;
		int best = -1;
		float bestOff = 22;
		for (int i = 0; i < w.Chars.Count; i++) {
			PickChar c = w.Chars[i];
			if (c.Kind != Net.CharKind.Enemy) continue;
			int far = Mathf.Max(Mathf.Abs(c.Cell % w.Width - w.HeroCell % w.Width), Mathf.Abs(c.Cell / w.Width - w.HeroCell / w.Width));
			if (maxRange > 0 && far > maxRange) continue;
			float off = Mathf.Abs(Geo.AngleTo(heading, Geo.Heading(w.Centre(c.Cell) - eye)));
			if (off < bestOff) { bestOff = off; best = c.Cell; }
		}
		return best;
	}
}
}
