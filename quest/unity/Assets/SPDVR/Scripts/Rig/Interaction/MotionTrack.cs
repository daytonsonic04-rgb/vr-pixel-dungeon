// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using UnityEngine;

namespace SPDVR.Rig.Interaction {

/// The recent path of a hand in tracking space. Speeds are measured over a few frames, so that tracking noise
/// (a millimetre per frame is 7 cm/s at 72 Hz) hardly counts, and a jump of the tracking starts it afresh.
public sealed class MotionTrack {
	const int Size = 32;
	const float MaxSpeed = 14; // m/s; faster than any arm
	readonly Vector3[] points = new Vector3[Size];
	readonly float[] times = new float[Size];
	int head, count;

	public int Count => count;
	public void Clear() { count = 0; }

	/// Returns false when the sample did not fit the path so far and the track was restarted.
	public bool Add(Vector3 p, float time) {
		bool ok = true;
		if (count > 0) {
			int last = (head - 1 + Size) % Size;
			float dt = time - times[last];
			if (dt <= 1e-5f) return true;
			float move = (p - points[last]).magnitude;
			if (dt > 0.12f || move > MaxSpeed * dt && move > 0.12f) { count = 0; ok = false; }
		}
		points[head] = p; times[head] = time;
		head = (head + 1) % Size;
		if (count < Size) count++;
		return ok;
	}

	/// Mean velocity over about the last window seconds.
	public Vector3 Velocity(float window = 0.03f) {
		if (count < 2) return Vector3.zero;
		int last = (head - 1 + Size) % Size, k = last;
		for (int i = 2; i <= count; i++) {
			k = (head - i + Size) % Size;
			if (times[last] - times[k] >= window) break;
		}
		float dt = times[last] - times[k];
		return dt <= 0 ? Vector3.zero : (points[last] - points[k]) / dt;
	}
}
}
