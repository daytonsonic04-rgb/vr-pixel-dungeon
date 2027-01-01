// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Slow, burdened and shy. Original: 0 1 0 2 at 5 fps: sinks by a pixel and slides aside over its feet, to either side in turn, the shell riding along.
/// Here: it treads its weight from side to side, sinking under the shell each time and heaving it up again in between; the shell leans after the body late and rocks back.
/// Once per loop it takes fright: a start, then it drops, the shell tips down over it like a lid, the claws fold in before the shell's mouth and the eyes are gone.
/// It waits, trembling. One eye peeps out and looks about, then the other, and only then do the claws rise again, one after the other. The feelers chew, but for the fright.
sealed class HermitCrabIdle : Motion {
	public HermitCrabIdle() { Length = 4.6f; Frames = new[] { 0, 1, 0, 2 }; Fps = 5; }

	// px to +x, and down; both turn at the ends of the loop, so it closes smoothly
	static readonly Curve aside = new Curve(0, 1.2f, 0.85f, -1.3f, 1.6f, 1.1f, 1.88f, 0.2f, 2.8f, 0.1f, 3.85f, -1.1f, 4.6f, 1.2f);
	static readonly Curve height = new Curve(0, -1, 0.42f, 0.25f, 0.88f, -1.1f, 1.27f, 0.25f, 1.55f, -0.5f, 1.68f, 0.1f, 1.88f, -1.8f, 2.02f, -1.5f, 2.55f, -1.6f, 2.8f, -0.9f, 3.46f, -0.55f, 3.8f, -0.95f, 4.2f, 0.25f, 4.6f, -1);
	// 0 at ease, 1 hidden
	static readonly Curve lid = new Curve(0, 0, 1.6f, 0, 1.7f, -0.25f, 1.96f, 1.15f, 2.12f, 0.92f, 2.7f, 1, 3.75f, 0.1f, 4, -0.08f, 4.3f, 0, 4.6f, 0);
	static readonly Curve first = new Curve(0, 0, 1.6f, 0, 1.68f, -0.2f, 1.82f, 1, 2.6f, 1, 2.76f, 0.1f, 2.9f, -0.15f, 3.6f, 0, 4.6f, 0);
	static readonly Curve second = new Curve(0, 0, 1.6f, 0, 1.68f, -0.2f, 1.84f, 1, 3.46f, 1, 3.62f, 0.05f, 3.75f, -0.12f, 4, 0, 4.6f, 0);
	static readonly Curve foldR = new Curve(0, 0, 1.58f, 0, 1.7f, -0.15f, 1.93f, 1.08f, 2.1f, 0.96f, 2.65f, 1, 3.65f, 1.04f, 4.1f, -0.08f, 4.32f, 0, 4.6f, 0);
	static readonly Curve foldL = new Curve(0, 0, 1.62f, 0, 1.73f, -0.15f, 1.98f, 1.08f, 2.35f, 0.96f, 2.7f, 1, 3.8f, 1.04f, 4.32f, -0.07f, 4.52f, 0, 4.6f, 0);
	// the claws sink a little, so that it can look over them, and the eyes stretch
	static readonly Curve peep = new Curve(0, 0, 2.52f, 0, 2.75f, 1, 3.7f, 1, 4.1f, 0, 4.6f, 0);
	static readonly Curve look = new Curve(0, 0, 2.7f, 0, 2.88f, 26, 3.08f, 26, 3.22f, -24, 3.5f, -24, 3.65f, 10, 3.85f, 10, 4.15f, 0, 4.6f, 0);
	static readonly Curve still = new Curve(0, 1, 1.6f, 1, 1.7f, 0, 2.8f, 0, 3.7f, 1, 4.6f, 1);

	static float Late(Curve c, float t) => c.At(t < 0 ? t + 4.6f : t > 4.6f ? t - 4.6f : t);

	public override void Pose(Poser p, float t) {
		float x = aside.At(t), hidden = lid.At(t), calm = still.At(t), breath = Wave.Of(t, Length, 3, 0.1f) * 0.15f;
		float over = peep.At(t), fear = (1 - calm) * Wave.Of(t, Length, 60) * 0.1f;
		float drag = Late(aside, t - 0.14f) - x; // what comes late stays behind by this much
		p["hull"].Move(x + fear, height.At(t) + breath, -0.5f * hidden);
		p["hull"].Turn(x * -2, 0, x * 2.2f);

		float lean = Late(aside, t - 0.24f) * 3.4f + drag * 1.5f, nod = hidden * 6 + (Late(height, t - 0.12f) - height.At(t)) * 2.5f;
		p["house"].Turn(0, nod, lean);
		p["house"].Move(0, breath * 1.5f - 0.35f * hidden, 0);

		for (int side = -1; side <= 1; side += 2) {
			bool right = side > 0;
			// the eyes look out of the shell, so they go where its mouth goes
			float gone = (right ? first : second).At(t), a = lean * 0.01745f, b = nod * 0.01745f;
			ref var eye = ref p[right ? "eyeR" : "eyeL"];
			eye.Move(side * a * 0.8f, -a * 1.5f * side - b * 4 + breath * 1.5f - 0.35f * hidden + 0.7f * over * (1 - gone), b * 0.8f - 2.3f * gone);
			eye.Turn(side * (look.At(t) + x * 5 * calm), 0);

			ref var mouth = ref p[right ? "mouthR" : "mouthL"];
			mouth.Turn(0, Wave.Of(t, Length, 5, right ? 0 : 0.35f) * 14 * calm, (Wave.Of(t, Length, 5, right ? 0.2f : 0.6f) * 16 + 6) * calm);

			float fold = (right ? foldR : foldL).At(t), open = System.Math.Min(fold, Late(right ? foldR : foldL, t + 0.1f)), sway = side * drag, hang = Late(height, t - (right ? 0.1f : 0.16f)) - height.At(t), air = Wave.Of(t, Length, 3, right ? 0 : 0.85f);
			p[right ? "armR" : "armL"].Turn(0, hang * -5 + fold * (66 + 22 * over), sway * 5 + air * 1.5f + fold * 12);
			p[right ? "foreR" : "foreL"].Turn(0, hang * -5 + fold * (12 + 14 * over), sway * 6 - fold * 25);
			p[right ? "clawR" : "clawL"].Turn(open * -20, hang * -6 + air * 2.5f + fold * 5, sway * 8 - open * (68 + 20 * over));
			float shut = fold * 0.9f + (1 - fold) * (0.25f + 0.3f * Wave.Of(t, Length, 2, right ? 0.1f : 0.5f)) * calm;
			p[right ? "thumbR" : "thumbL"].Roll += shut * (right ? 9 : 20);
			p[right ? "tipR" : "tipL"].Roll -= shut * (right ? 8 : 17);
		}
		CrabLegs.Stand(p); // stays the LAST line: it reads what was done to the hull and keeps the feet on their spots
	}
}
}
