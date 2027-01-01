// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 16 17 18 at 15 fps, blow at 0.2 s: the near arm (armR) is rammed straight forwards, 2, 5, 8 pixels. One blow.
/// A turret that is bolted down: it cannot roll into the blow, so all force comes from the ring. Wind-up: the hull wrenches far round with the right side to the back and tips onto its rear edge,
/// the cylinder goes to its stop, the left arm comes forward, brows and lids close down on the eyes.
/// Blow: the hull whips round the other way and tips onto its front edge; cylinder, sleeve and ram shoot out one after another, level, and meet the target in front of its middle, all out at Hit.
/// The left arm is flung back as counterweight, exhaust bursts out behind the cylinder, the bolts are torn up: first those behind, then those in front.
/// Impact: held for 4 hundredths under a hard shake; the lid on the roof claps and lets out steam. Then a slow, heavy return: ram, sleeve, cylinder are hauled in one by one, each with a clunk that
/// tugs at the hull; it strains up off its ring, grinds past the middle once and drops back with a thud that claps the lid, throws the arms down and makes the bolts jump. The plinth never moves.
sealed class Dm201Attack : Motion {
	public Dm201Attack() { Length = 1.05f; Hit = 0.2f; Frames = new[] { 4, 5, 6 }; Fps = 15; }

	static readonly Curve
		twist = new Curve(0, 0, 0.08f, 29, 0.09f, 29, 0.125f, 9, 0.16f, -13, 0.19f, -22, 0.25f, -21.5f, 0.42f, -16, 0.47f, -15.5f, 0.58f, -10, 0.8f, 8, 0.95f, -1.5f, 1.05f, 0),
		bow = new Curve(0, 0, 0.085f, -10, 0.1f, -10, 0.18f, 9, 0.25f, 8, 0.36f, 2, 0.43f, 4.5f, 0.5f, 1, 0.57f, 2.5f, 0.72f, -5, 0.81f, 1.8f, 0.91f, -0.7f, 1.05f, 0),
		lean = new Curve(0, 0, 0.1f, 6, 0.2f, -5, 0.25f, -4.5f, 0.5f, 1.5f, 0.76f, -2, 0.92f, 0.5f, 1.05f, 0),
		cylinder = new Curve(0, 0, 0.08f, -2, 0.1f, -1.9f, 0.14f, 1.2f, 0.185f, 4, 0.25f, 4, 0.58f, 3.6f, 0.73f, -0.9f, 0.84f, 0.2f, 1.05f, 0),
		sleeve = new Curve(0, 0, 0.12f, 0, 0.16f, 2, 0.195f, 4, 0.25f, 4, 0.45f, 3.7f, 0.55f, 0, 1.05f, 0),
		ram = new Curve(0, 0, 0.06f, -0.25f, 0.145f, -0.2f, 0.2f, 4.5f, 0.235f, 4.3f, 0.3f, 3.9f, 0.42f, -0.2f, 0.5f, 0, 1.05f, 0),
		kick = new Curve(0, 0, 0.2f, 0, 0.27f, -7, 0.42f, 1.5f, 0.56f, 4, 0.72f, -5, 0.86f, 6, 0.97f, -1.5f, 1.05f, 0),
		other = new Curve(0, 0, 0.1f, 3, 0.21f, -2, 0.32f, -2, 0.62f, 1, 0.84f, -0.4f, 1.05f, 0),
		sway = new Curve(0, 0, 0.11f, -12, 0.24f, 12, 0.46f, -8, 0.7f, -4, 0.84f, 9, 0.95f, -2.5f, 1.05f, 0),
		shake = new Curve(0, 0, 0.05f, 0.3f, 0.18f, 0.3f, 0.2f, 1, 0.25f, 1, 0.42f, 0.2f, 0.75f, 0.1f, 0.95f, 0),
		lid = new Curve(0, 0, 0.19f, 0, 0.27f, -42, 0.41f, 0, 0.46f, -9, 0.53f, 0, 0.8f, 0, 0.86f, -12, 0.92f, 0, 1.05f, 0),
		heave = new Curve(0, 0, 0.5f, 0, 0.7f, 0.9f, 0.8f, 0, 1.05f, 0),
		thud = new Curve(0, 0, 0.77f, 0, 0.82f, 1, 0.91f, -0.35f, 1.05f, 0),
		glare = new Curve(0, 0, 0.08f, 1, 0.32f, 1, 0.75f, 0, 1.05f, 0),
		behind = new Curve(0, 0, 0.13f, 0, 0.2f, 0.85f, 0.3f, 0.6f, 0.4f, 0, 0.44f, 0.25f, 0.49f, 0, 1.05f, 0),
		front = new Curve(0, 0, 0.06f, 0.35f, 0.12f, 0.2f, 0.19f, 0, 0.25f, 0.9f, 0.34f, 0, 0.39f, 0.3f, 0.44f, 0, 0.79f, 0, 0.85f, 0.7f, 0.93f, 0, 1.05f, 0);

	public override void Pose(Poser p, float t) {
		float hard = shake.At(t), a = Wave.Free(t, 31) * hard, b = Wave.Free(t, 43, 0.3f) * hard;
		float bowed = bow.At(t) + b * 0.9f, leant = lean.At(t) + a * 0.8f;
		ref var hull = ref p["hull"];
		// it tips over its lower edges, which stay on the plinth
		hull.Move(a * 0.25f, heave.At(t) + 5.5f * (Math.Abs(Sculptor.Sin(bowed)) + Math.Abs(Sculptor.Sin(leant)) * 0.6f), 0);
		hull.Turn(twist.At(t) + a * 1.2f, bowed, leant);
		float land = thud.At(t); hull.Squash(1 - land * 0.05f);

		// the arm stays level whatever the hull does, until the recoil kicks it up
		p["armR"].Turn(0, -bowed * 0.9f + kick.At(t));
		p["pistonR"].Z += cylinder.At(t); p["sleeveR"].Z += sleeve.At(t); p["ramR"].Z += ram.At(t);
		p["armL"].Turn(0, sway.At(t)); p["pistonL"].Z += other.At(t);

		p["slat0"].Pitch += a * 14 + land * 9; p["slat1"].Pitch += b * 14 + land * 7; p["slat2"].Pitch -= a * 12 - land * 9; p["slat3"].Pitch -= b * 15 - land * 6;
		p["tank"].Move(0, b * 0.25f, a * 0.15f);
		p["hatch"].Pitch += lid.At(t);

		float n = glare.At(t);
		p["browR"].Turn(0, 0, -12 * n); p["browR"].Y -= 0.55f * n;
		p["browL"].Turn(0, 0, -12 * n); p["browL"].Y -= 0.55f * n;
		if (n > 0.02f) { Narrow(ref p["lidR"], n); Narrow(ref p["lidL"], n); }

		Bolt(ref p["bolt1"], behind.At(t)); Bolt(ref p["bolt0"], behind.At(t - 0.015f) * 0.7f);
		Bolt(ref p["bolt2"], front.At(t)); Bolt(ref p["bolt3"], front.At(t - 0.02f) * 0.8f);

		Puff(ref p["puffR"], (t - 0.12f) / 0.5f, 8, cylinder.At(t)); Puff(ref p["puffL"], (t - 0.2f) / 0.32f, 3.5f, other.At(t));
		Steam(ref p["steam0"], (t - 0.22f) / 0.5f, -1); Steam(ref p["steam1"], (t - 0.26f) / 0.5f, 1);
	}

	static void Narrow(ref Joint lid, float how) { lid.Show = 1; lid.Size(1, 0.05f + 0.4f * how, 1); }
	static void Bolt(ref Joint b, float up) { b.Y += up; b.Yaw += up * 50; }

	/// Exhaust: shot out backwards, slows down, swells, thins out. It does not follow the cylinder (drive).
	static void Puff(ref Joint j, float k, float far, float drive) {
		if (k <= 0 || k >= 1) return;
		float slow = 1 - (1 - k) * (1 - k);
		j.Show = Swell(k) * 1.6f;
		j.Move(0, 2.5f * k, -far * slow - drive); j.Yaw += k * 80;
	}
	/// Out of the shaft, when the lid claps.
	static void Steam(ref Joint j, float k, float side) {
		if (k <= 0 || k >= 1) return;
		j.Show = Swell(k) * 0.95f;
		j.Move(side * k, 6.5f * (1 - (1 - k) * (1 - k)), -k); j.Yaw += side * k * 90;
	}
	static float Swell(float k) => k < 0.3f ? 0.3f + k * 2.333f : 1 - (k - 0.3f) * (k - 0.3f) / 0.49f;
}
}
