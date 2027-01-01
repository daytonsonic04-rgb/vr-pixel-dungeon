// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 4 5 6 at 15 fps, blow at 0.2 s: the near arm (armR) is rammed straight forwards, 2, 5, 8 pixels, past the front. One blow, nothing is swung.
/// A steam ram. Wind-up: the machine rolls back on its tracks and sits down on their rear ends, the hull leans back and turns away with the right side, the cylinder goes back to its stop, the eyes narrow.
/// Blow: the tracks lurch forwards, the hull twists and bows into it, then cylinder, sleeve and ram shoot out one after another, level, all out at Hit. The left piston recoils; exhaust bursts out behind the right one.
/// Impact: held for 4 hundredths under a hard shake; louvres rattle, the lid on the roof jumps. Then ram, sleeve and cylinder are hauled in, one jerk each, and every jerk tugs at the hull,
/// which swings past its rest and settles on its tracks.
sealed class Dm200Attack : Motion {
	public Dm200Attack() { Length = 0.9f; Hit = 0.2f; Frames = new[] { 4, 5, 6 }; Fps = 15; }

	static readonly Curve
		roll = new Curve(0, 0, 0.09f, -2.2f, 0.17f, 1.3f, 0.24f, 1.2f, 0.42f, 0.3f, 0.62f, -0.9f, 0.77f, 0.2f, 0.9f, 0),
		nose = new Curve(0, 0, 0.09f, -4, 0.19f, 3.5f, 0.24f, 3, 0.36f, -1.5f, 0.48f, 0.8f, 0.64f, -2, 0.76f, 0.5f, 0.86f, 0),
		twist = new Curve(0, 0, 0.1f, 20, 0.19f, -15, 0.25f, -14, 0.36f, -9, 0.42f, -10, 0.49f, -3, 0.54f, -4, 0.66f, 9, 0.78f, -2.5f, 0.9f, 0),
		bow = new Curve(0, 0, 0.09f, -9, 0.19f, 6.5f, 0.24f, 5.5f, 0.33f, 0.5f, 0.4f, 4, 0.48f, -0.5f, 0.54f, 2, 0.65f, -4, 0.77f, 1.5f, 0.9f, 0),
		lean = new Curve(0, 0, 0.1f, 5, 0.2f, -4, 0.25f, -3.5f, 0.45f, 1, 0.66f, 3, 0.79f, -1, 0.9f, 0),
		cylinder = new Curve(0, 0, 0.1f, -2, 0.175f, 3, 0.25f, 3, 0.54f, 2.8f, 0.62f, -1.3f, 0.74f, 0.3f, 0.9f, 0),
		sleeve = new Curve(0, 0, 0.12f, 0, 0.19f, 3.2f, 0.26f, 3.2f, 0.42f, 3, 0.49f, 0, 0.9f, 0),
		ram = new Curve(0, 0, 0.06f, -0.25f, 0.145f, -0.25f, 0.2f, 3.8f, 0.24f, 3.7f, 0.29f, 3.5f, 0.37f, -0.2f, 0.45f, 0, 0.9f, 0),
		aim = new Curve(0, 0, 0.1f, -4, 0.2f, 3.5f, 0.27f, 3, 0.5f, 0, 0.9f, 0),
		kick = new Curve(0, 0, 0.2f, 0, 0.27f, -6, 0.38f, 3, 0.5f, 5, 0.62f, -3, 0.76f, 1.5f, 0.9f, 0),
		other = new Curve(0, 0, 0.1f, 1.8f, 0.21f, -2, 0.3f, -1.8f, 0.55f, 0.8f, 0.72f, -0.3f, 0.9f, 0),
		sway = new Curve(0, 0, 0.11f, -8, 0.24f, 9, 0.42f, -7, 0.6f, 4, 0.77f, -2, 0.9f, 0),
		shake = new Curve(0, 0, 0.04f, 0.25f, 0.18f, 0.3f, 0.2f, 1, 0.25f, 0.9f, 0.42f, 0.2f, 0.7f, 0.1f, 0.85f, 0),
		lid = new Curve(0, 0, 0.19f, 0, 0.26f, -32, 0.37f, 0, 0.43f, -9, 0.5f, 0, 0.9f, 0),
		narrow = new Curve(0, 0, 0.07f, 1, 0.3f, 1, 0.5f, 0, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float hard = shake.At(t), a = Wave.Free(t, 31) * hard, b = Wave.Free(t, 43, 0.3f) * hard;
		// the whole machine, on its tracks: it tips over their front or rear ends, which stay on the floor
		float tip = nose.At(t);
		p["body"].Move(0, 7.5f * Math.Abs(Sculptor.Sin(tip)), roll.At(t)); p["body"].Turn(0, tip);

		float bowed = bow.At(t) + b * 0.9f;
		p["hull"].Move(a * 0.25f, Math.Abs(b) * 0.35f, 0);
		p["hull"].Turn(twist.At(t) + a * 1.2f, bowed, lean.At(t) + a * 0.8f);

		// the arm stays level and nearly straight ahead whatever the hull does, until the recoil kicks it up
		p["armR"].Turn(aim.At(t), -(bowed + tip) * 0.9f + kick.At(t));
		p["pistonR"].Z += cylinder.At(t); p["sleeveR"].Z += sleeve.At(t); p["ramR"].Z += ram.At(t);
		p["armL"].Turn(0, sway.At(t)); p["pistonL"].Z += other.At(t);

		p["slat0"].Pitch += a * 14; p["slat1"].Pitch += b * 14; p["slat2"].Pitch -= a * 12; p["slat3"].Pitch -= b * 15;
		p["tank"].Move(0, b * 0.25f, a * 0.15f);
		p["hatch"].Pitch += lid.At(t);
		float n = narrow.At(t);
		if (n > 0.02f) { Narrow(ref p["lidR"], n); Narrow(ref p["lidL"], n); }
		Puff(ref p["puffR"], (t - 0.12f) / 0.42f, 7, cylinder.At(t)); Puff(ref p["puffL"], (t - 0.2f) / 0.3f, 3.5f, other.At(t));
	}

	static void Narrow(ref Joint lid, float how) { lid.Show = 1; lid.Size(1, 0.05f + 0.35f * how, 1); }

	/// Exhaust: shot out backwards, slows down, swells, thins out. It does not follow the cylinder (out).
	static void Puff(ref Joint j, float k, float far, float drive) {
		if (k <= 0 || k >= 1) return;
		float slow = 1 - (1 - k) * (1 - k);
		j.Show = k < 0.3f ? 0.5f + k * 3.5f : 1.55f * (1 - (k - 0.3f) * (k - 0.3f) / 0.49f);
		j.Move(0, 2.5f * k, -far * slow - drive); j.Yaw += k * 80;
	}
}
}
