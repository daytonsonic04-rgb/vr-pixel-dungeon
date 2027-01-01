// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// Decides when the next action may be sent. The game's answer to an action arrives a few ticks later, so "ready" alone
/// is not enough: right after sending, it still describes the time before. The gate stays shut until the game was
/// seen to act (busy, the hero elsewhere, or a cell asked for) or clearly did nothing (a blocked step).
public sealed class ActionGate {
	/// How long the game may take to show a reaction.
	public const float NoReaction = 0.25f;
	const int NoReactionTicks = 3;

	bool waiting, sawBusy, sentTargeting;
	float sentAt;
	uint sentTick;
	int sentCell, sentLevel;
	float notReadySince = -1;

	public bool Waiting => waiting;
	public float LastSent => sentAt;
	/// How long the game has been busy on its own, seconds.
	public float BusyFor(float now) => notReadySince < 0 ? 0 : now - notReadySince;

	public ActionGate() { Reset(); }
	public void Reset() { waiting = sawBusy = false; sentAt = -10; notReadySince = -1; }

	public void Update(InteractionWorld w, float now) {
		if (w.Ready) notReadySince = -1; else if (notReadySince < 0) notReadySince = now;
		if (!waiting) return;
		if (w.LevelSerial != sentLevel) { waiting = false; return; }
		if (!w.Ready) { sawBusy = true; return; }
		if (sawBusy || w.HeroCell != sentCell || w.Targeting != sentTargeting) waiting = false;
		else if (now - sentAt >= NoReaction && w.Tick - sentTick >= NoReactionTicks) waiting = false;
	}

	/// True when an action that takes a turn may be sent now.
	public bool Open(InteractionWorld w, bool walking = false) => w.InGame && w.Alive && (!w.WindowOpen || walking && w.MayWalk) && w.Ready && !waiting;

	/// True when the game is doing something that a player may want to stop: walking a path, resting, searching.
	/// Right after an action it answers no, so that a double click does not stop what the first click started.
	public bool Interruptible(InteractionWorld w, float now) =>
		w.InGame && w.Alive && !w.WindowOpen && !w.Ready && now - sentAt > 0.2f;

	public void Sent(InteractionWorld w, float now) {
		waiting = true; sawBusy = false; sentAt = now; sentTick = w.Tick; sentCell = w.HeroCell; sentLevel = w.LevelSerial;
		sentTargeting = w.Targeting;
	}
}
}
