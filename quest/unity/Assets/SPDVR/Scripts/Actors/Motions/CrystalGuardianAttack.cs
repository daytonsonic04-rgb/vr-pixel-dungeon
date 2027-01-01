// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 8 9 10 at 12 fps, the blow lands after 0.25 s. Eyes burning all the time: both arms open, the right fist goes up beside the helm, then swings
/// down and forwards across the body in a wide step while the left arm is pulled back. Heavy: a long follow-through, the crystals of back and shoulders late.
/// 0.13 s cocked; 0.25 s the blow, hips first, then torso, shoulder, elbow; 0.25-0.29 s the stone shudders; until 0.46 s the weight carries the fist down to
/// his left; then he draws himself up, leans back a little too far, and the left fist comes home before the right one.
sealed class CrystalGuardianAttack : Motion {
	public CrystalGuardianAttack() { Length = 1; Hit = 0.25f; Frames = new[] { 8, 9, 10 }; Fps = 12; }

	// hips and torso
	static readonly Curve ahead = new Curve(0, 0, 0.11f, -1.1f, 0.24f, 1.6f, 0.29f, 1.6f, 0.47f, 1.5f, 0.66f, 0.7f, 0.86f, -0.45f, 1, 0),
		sink = new Curve(0, 0, 0.05f, -0.1f, 0.12f, 0.1f, 0.24f, -0.6f, 0.29f, -0.6f, 0.46f, -1, 0.66f, -0.45f, 0.86f, 0.15f, 1, 0),
		twist = new Curve(0, 0, 0.13f, 29, 0.25f, -34, 0.29f, -35, 0.46f, -42, 0.66f, -18, 0.86f, 5, 1, 0),
		bow = new Curve(0, 0, 0.11f, -8, 0.25f, 15, 0.29f, 16, 0.47f, 24, 0.66f, 11, 0.86f, -5, 1, 0),
		lean = new Curve(0, 0, 0.12f, 5, 0.25f, -4, 0.46f, -7, 0.84f, 1.5f, 1, 0),
		step = new Curve(0, 0, 0.1f, 0, 0.22f, 2, 0.62f, 2, 0.82f, 0, 1, 0), stepUp = new Curve(0.1f, 0, 0.16f, 0.8f, 0.22f, 0, 0.62f, 0, 0.72f, 0.6f, 0.82f, 0),
	// the fist that strikes
		raiseR = new Curve(0, 0, 0.05f, 14, 0.13f, 124, 0.165f, 126, 0.25f, 84, 0.29f, 79, 0.47f, 38, 0.68f, 24, 0.9f, -7, 1, 0),
		outR = new Curve(0, 0, 0.055f, 40, 0.13f, 30, 0.17f, 26, 0.25f, -16, 0.29f, -19, 0.47f, -36, 0.64f, -14, 0.8f, 9, 0.92f, 3, 1, 0),
		bendR = new Curve(0, 0, 0.05f, -12, 0.13f, 24, 0.19f, 30, 0.25f, -38, 0.29f, -38, 0.47f, -12, 0.72f, 16, 0.92f, -4, 1, 0),
	// the one that balances
		raiseL = new Curve(0, 0, 0.05f, 10, 0.13f, 44, 0.25f, -46, 0.34f, -52, 0.52f, -38, 0.78f, 10, 0.92f, -3, 1, 0),
		outL = new Curve(0, 0, 0.06f, 44, 0.13f, 22, 0.25f, 24, 0.35f, 30, 0.55f, 18, 0.8f, -2, 1, 0),
		bendL = new Curve(0, 0, 0.06f, -10, 0.125f, -4, 0.25f, 20, 0.5f, 14, 0.8f, -4, 1, 0),
	// helm, crystals, eyes
		look = new Curve(0, 0, 0.13f, -25, 0.245f, 28, 0.3f, 29, 0.46f, 33, 0.66f, 15, 0.87f, -4, 1, 0),
		nod = new Curve(0, 0, 0.11f, 4, 0.25f, -11, 0.3f, -9, 0.48f, -15, 0.66f, -8, 0.88f, 3, 1, 0),
		spikes = new Curve(0, 0, 0.13f, 8, 0.24f, -20, 0.37f, 22, 0.47f, -9, 0.57f, 7, 0.68f, -4, 0.8f, 2, 1, 0),
		shudder = new Curve(0.24f, 0, 0.26f, 1, 0.4f, 0), burn = new Curve(0, 0, 0.04f, 1, 0.86f, 1, 0.98f, 0);

	public override void Pose(Poser p, float t) {
		float shake = shudder.At(t) * (float)Math.Sin((t - 0.25f) * 2 * Math.PI * 22);
		p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(twist.At(t) + shake * 1.5f, bow.At(t) + shake, lean.At(t));
		p["armR"].Turn(0, -raiseR.At(t) + shake * 2, -outR.At(t)); p["foreR"].Turn(0, -bendR.At(t)); p["handR"].Turn(0, -bendR.At(t) * 0.25f);
		p["armL"].Turn(0, -raiseL.At(t), outL.At(t) + shake * 2); p["foreL"].Turn(0, -bendL.At(t)); p["handL"].Turn(0, -bendL.At(t) * 0.4f);
		p["head"].Turn(look.At(t) - shake, nod.At(t) + shake * 1.5f, -lean.At(t) * 0.7f);
		p["spikeR"].Turn(0, spikes.At(t), 0); p["spikeL"].Turn(0, spikes.At(t - 0.025f) * 0.85f, 0); p["spikeM"].Turn(0, spikes.At(t - 0.045f) * 1.1f, 0);
		// the shins stay steep while the hips travel, the trailing one a little slimmer, else their edges would cut into the floor
		float hips = ahead.At(t); p["shinL"].Pitch -= hips * 14; p["shinR"].Pitch -= (hips - step.At(t)) * 14; p["shinR"].Roll += step.At(t) * 3;
		p["shinL"].Size(1 - 0.14f * Math.Abs(hips), 1, 1 - 0.22f * Math.Abs(hips));
		float e = burn.At(t); p["burnR"].Show = Math.Max(p["burnR"].Show, e); p["burnL"].Show = Math.Max(p["burnL"].Show, e); p["burnR"].Size(1.08f); p["burnL"].Size(1.08f);
		p.Plant("legR", "shinR", "footR", step.At(t) * 0.35f, stepUp.At(t), step.At(t)); p.Plant("legL", "shinL", "footL");
	}
}
}
