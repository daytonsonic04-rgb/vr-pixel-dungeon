// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using SPDVR.App;
using UnityEngine;

namespace SPDVR.Rig.Interaction {

public enum Pulse { Hover, Select, Action, Refused, SwingHit, Hit, Miss, Hurt, HeavyHurt, Pickup, LevelUp, Shake, Death }

/// Vibration for what happens. A stronger pulse replaces a weaker one that still runs, never the other way round.
public sealed class Haptics {
	readonly IInputSource source;
	readonly InteractionSettings settings;
	readonly float[] until = new float[2], strength = new float[2];
	float now, lastHover = -10;

	public Haptics(IInputSource source, InteractionSettings settings) { this.source = source; this.settings = settings; }
	public void Update(float time) { now = time; }

	/// weaponHand: the dominant hand; false for the other one.
	public void Play(Pulse p, bool weaponHand) {
		if (p == Pulse.Hover) { if (now - lastHover < 0.06f) return; lastHover = now; }
		(float s, float t) = Shape(p);
		One(weaponHand == settings.LeftHanded, s, t);
	}
	public void Both(Pulse p) { Play(p, true); Play(p, false); }

	void One(bool leftHand, float s, float t) {
		s *= settings.Haptics;
		if (s <= 0.01f) return;
		int k = leftHand ? 0 : 1;
		if (now < until[k] && strength[k] > s) return;
		until[k] = now + t; strength[k] = s;
		source.Vibrate(leftHand ? Hand.Left : Hand.Right, Mathf.Clamp01(s), t);
	}

	static (float, float) Shape(Pulse p) {
		switch (p) {
			case Pulse.Hover: return (0.12f, 0.012f);
			case Pulse.Select: return (0.3f, 0.02f);
			case Pulse.Action: return (0.35f, 0.03f);
			case Pulse.Refused: return (0.18f, 0.06f);
			case Pulse.SwingHit: return (0.6f, 0.05f);
			case Pulse.Hit: return (0.85f, 0.08f);
			case Pulse.Miss: return (0.25f, 0.05f);
			case Pulse.Hurt: return (0.7f, 0.12f);
			case Pulse.HeavyHurt: return (1f, 0.25f);
			case Pulse.Pickup: return (0.4f, 0.05f);
			case Pulse.LevelUp: return (0.6f, 0.4f);
			case Pulse.Shake: return (0.5f, 0.2f);
			default: return (1f, 0.6f);
		}
	}

	/// One-shot events of the protocol. maxHp scales how bad a wound feels.
	public void OnGameEvent(string name, int a, int b, int maxHp) {
		switch (name) {
			case "heroHit": Play(Pulse.Hit, true); break;
			case "heroMiss": Play(Pulse.Miss, true); break;
			case "heroHurt": Both(maxHp > 0 && a * 5 >= maxHp ? Pulse.HeavyHurt : Pulse.Hurt); break;
			case "pickup": Play(Pulse.Pickup, true); break;
			case "levelUp": Both(Pulse.LevelUp); break;
			case "heroDied": Both(Pulse.Death); break;
			case "shake":
			case "bossSlain":
			case "fall": Both(Pulse.Shake); break;
			case "vibrate": Both(Pulse.Action); break;
		}
	}
}
}
