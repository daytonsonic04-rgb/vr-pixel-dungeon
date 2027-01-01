// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 0 1 2 2 1 at 24 fps. The roots stay; the stem snaps from its backward bow upright (1), the crook stretches and the tip darts 3 px ahead and dips (2), held for two
/// frames, and it is drawing back (1) when the blow lands. Here: the S of the stem coils tighter, the bud drawn back and low, its sepals flat, the front roots clawing into the floor;
/// then it lashes forwards link after link from the roots up, the jaws torn open on the way, and bites shut at the furthest point. It tears once to each side, lets go with a
/// second, smaller gape while the foot of the stem already pulls back and the head drags behind, leans past its rest and sways out; the loose strands and root tips come last.
sealed class RotLasherAttack : Motion {
	public RotLasherAttack() { Length = 1; Hit = 0.208f; Frames = new[] { 0, 1, 2, 2, 1 }; Fps = 24; }

	// The links from the roots up: coil, lash, hold, recoil past rest, sway out; each a little after the one below
	static readonly Curve
		stem1 = new Curve(0, 0, 0.080f, -12, 0.178f, 23, 0.235f, 22, 0.43f, -8, 0.64f, 3, 0.82f, -1, 1, 0),
		stem2 = new Curve(0, 0, 0.086f, -20, 0.188f, 34, 0.240f, 33, 0.46f, -10, 0.67f, 4, 0.85f, -1.5f, 1, 0),
		stem3 = new Curve(0, 0, 0.092f, -7, 0.196f, 10, 0.248f, 10, 0.49f, -5, 0.70f, 2.5f, 0.87f, -1, 1, 0),
		stem4 = new Curve(0, 0, 0.098f, 12, 0.202f, -20, 0.258f, -19, 0.50f, 8, 0.72f, -3, 0.88f, 1, 1, 0),
		stem5 = new Curve(0, 0, 0.104f, 11, 0.206f, -19, 0.266f, -18, 0.52f, 9, 0.74f, -3.5f, 0.89f, 1, 1, 0),
		stem6 = new Curve(0, 0, 0.110f, 8, 0.208f, -15, 0.274f, -14, 0.54f, 8, 0.76f, -4, 0.90f, 1.5f, 1, 0),
		nod = new Curve(0, 0, 0.100f, -5, 0.160f, -20, 0.208f, -3, 0.250f, -5, 0.35f, -14, 0.56f, 9, 0.78f, -4, 0.91f, 1.5f, 1, 0),
	// Sideways: it does not run on a rail, but winds to one side, lashes across and swings out on the other
		lean = new Curve(0, 0, 0.088f, -5, 0.208f, 2, 0.45f, 4, 0.68f, -2.5f, 0.86f, 1, 1, 0),
		wind = new Curve(0, 0, 0.095f, -9, 0.208f, 2, 0.50f, 6, 0.73f, -3, 0.89f, 1, 1, 0),
		shake = new Curve(0, 0, 0.100f, 7, 0.200f, 0, 0.225f, 10, 0.255f, -10, 0.285f, 6, 0.33f, -3, 0.42f, 0, 0.60f, -5, 0.80f, 2, 1, 0),
	// Degrees each jaw opens
		gapeD = new Curve(0, 0, 0.095f, 6, 0.155f, 36, 0.172f, 34, 0.208f, 3, 0.235f, 6, 0.265f, 4, 0.37f, 25, 0.43f, 22, 0.56f, 3, 0.65f, 6, 0.80f, 0, 1, 0),
		gapeU = new Curve(0, 0, 0.092f, 8, 0.160f, 32, 0.176f, 31, 0.208f, 3, 0.240f, 5, 0.270f, 3, 0.39f, 22, 0.45f, 20, 0.58f, 2, 0.68f, 5, 0.83f, 0, 1, 0),
		flare = new Curve(0, 0, 0.085f, -0.18f, 0.165f, 0.32f, 0.230f, 0.25f, 0.30f, 0.05f, 0.42f, 0.22f, 0.66f, -0.04f, 0.85f, 0.02f, 1, 0),
		loose = new Curve(0, 0, 0.100f, -0.07f, 0.220f, 0.12f, 0.36f, -0.04f, 0.58f, 0.07f, 0.80f, -0.02f, 1, 0),
	// The roots: front ones claw in, back ones are tugged when the weight goes forwards
		claw = new Curve(0, 0, 0.085f, 1, 0.215f, 0.55f, 0.29f, 0.75f, 0.50f, -0.1f, 0.70f, 0.15f, 1, 0),
		tug = new Curve(0, 0, 0.090f, -0.1f, 0.220f, 1, 0.29f, 0.8f, 0.52f, -0.1f, 0.75f, 0.15f, 1, 0);

	static float Clamp(float x) => Math.Max(0, Math.Min(1, x));

	static void Jaw(Poser p, string jaw, string fangs, float open) {
		p[jaw].Pitch -= open;
		float k = Clamp(open / 30); p[jaw].Move(0, -0.75f * k, -0.35f * k); // its root stays in the throat
		p[fangs].Show = Clamp((open - 15) / 4);
	}

	public override void Pose(Poser p, float t) {
		float l = lean.At(t), w = wind.At(t), s = shake.At(t);
		float foot = stem1.At(t);
		p["stem1"].Turn(w * 0.3f, foot, l * 0.5f); p["stem1"].Y += Math.Abs(foot) * 0.03f; // its thick foot turns inside the roots, not through the floor
		p["stem2"].Turn(w * 0.5f, stem2.At(t), l);
		p["stem3"].Turn(w * 0.4f, stem3.At(t), l * 0.5f);
		p["stem4"].Turn(0, stem4.At(t), -l * 0.6f);
		p["stem5"].Turn(-w * 0.4f, stem5.At(t), -l * 0.6f);
		p["stem6"].Turn(s * 0.4f - w * 0.4f, stem6.At(t), -l * 0.4f);
		p["head"].Turn(s * 1.1f - w * 0.4f, nod.At(t), s * 1.5f);

		float d = gapeD.At(t), u = gapeU.At(t), v = gapeU.At(t - 0.008f);
		Jaw(p, "jawD", "fangsD", d); Jaw(p, "jawL", "fangsL", u); Jaw(p, "jawR", "fangsR", v);
		p["tongue"].SZ *= 1 - 0.6f * Clamp((d - 4) / 14);
		float f = flare.At(t); p["sepals"].Size(1 + f, 1 + f, 1); p["sepals"].Z += f < 0 ? f * 1.5f : 0;
		float c = loose.At(t); p["coil"].Size(1 + c, 1, 1 + c); p["coil"].Yaw -= c * 60;

		float a = claw.At(t), b = claw.At(t - 0.02f), g = tug.At(t), h = tug.At(t - 0.03f);
		p["root1"].Turn(-3 * a, -9 * a); p["tip1"].Turn(-5 * b, 16 * b);
		p["root5"].Turn(4 * b, -8 * b); p["tip5"].Turn(6 * a, 15 * a);
		p["root2"].Turn(4 * h, -3 * h); p["root4"].Turn(-4 * g, -4 * g);
		p["root3"].Turn(2 * g, -7 * g); p["tip3"].Turn(5 * h, 9 * h);
	}
}
}
