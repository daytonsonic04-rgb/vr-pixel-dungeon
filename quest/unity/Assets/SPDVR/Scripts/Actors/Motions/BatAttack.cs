// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, 12 frames a second: wings thrown up high with a small red mouth, wings beaten far down with the mouth torn open, then one ordinary beat; the bite counts after the fourth.
/// Here: rears back and sinks with wings high, ears flat and feet drawn up; one great downbeat throws it forward in a shallow arc, the mouth torn open on the
/// way and snapped shut at Hit, the wings closing round the prey. It clings and gulps twice, shaking its head, while the feet swing in under it; then it kicks
/// off, throws the wings open, beats once, flutters back a little too far and settles; ears, tail and wingtips come last. Three beats of its own, so only a little
/// of the idle's goes on underneath (Calm): with more, a downbeat of the idle would spoil the high wings of the wind-up.
sealed class BatAttack : Motion {
	public BatAttack() { Length = 0.95f; Hit = 0.33f; Calm = 0.15f; Frames = new[] { 2, 3, 0, 1 }; Fps = 12; }

	static readonly Curve
		// the whole animal
		ahead = new Curve(0, 0, 0.13f, -2.8f, 0.17f, -2.6f, 0.33f, 8.3f, 0.42f, 7.8f, 0.62f, 0.6f, 0.73f, -1.3f, 0.95f, 0),
		up = new Curve(0, 0, 0.13f, -1.5f, 0.24f, 1.9f, 0.33f, 1, 0.43f, 0.5f, 0.55f, 1.9f, 0.64f, 2.1f, 0.8f, -0.4f, 0.95f, 0),
		bow = new Curve(0, 0, 0.13f, -16, 0.26f, 17, 0.33f, 25, 0.43f, 20, 0.58f, -13, 0.74f, 4, 0.95f, 0),
		lean = new Curve(0, 0, 0.14f, 4, 0.33f, -5, 0.45f, -3, 0.62f, 5, 0.78f, -2, 0.95f, 0),
		chest = new Curve(0, 0, 0.14f, -7, 0.33f, 9, 0.43f, 6, 0.56f, -5, 0.75f, 2, 0.95f, 0),
		gulp = new Curve(0.32f, 0, 0.36f, 0.08f, 0.39f, -0.02f, 0.43f, 0.07f, 0.5f, 0),
		// the head
		nod = new Curve(0, 0, 0.13f, 13, 0.24f, -26, 0.33f, -14, 0.37f, -20, 0.4f, -12, 0.44f, -19, 0.58f, 11, 0.75f, -4, 0.95f, 0),
		neck = new Curve(0, 0, 0.13f, -0.8f, 0.33f, 1.1f, 0.44f, 0.6f, 0.6f, 0, 0.95f, 0),
		shake = new Curve(0.32f, 0, 0.355f, 9, 0.395f, -9, 0.435f, 6, 0.5f, 0),
		jaw = new Curve(0, 0, 0.12f, 13, 0.16f, 15, 0.24f, 40, 0.285f, 38, 0.33f, 2, 0.37f, 10, 0.4f, 3, 0.44f, 9, 0.52f, 0),
		mouth = new Curve(0, 0, 0.05f, 1, 0.5f, 1, 0.57f, 0),
		ears = new Curve(0, 0, 0.11f, -26, 0.24f, -40, 0.33f, -44, 0.37f, -34, 0.45f, -42, 0.64f, 14, 0.78f, -6, 0.95f, 0),
		// the wings, from the shoulder outwards: each later than the one before
		armRoll = new Curve(0, 0, 0.1f, -20, 0.15f, -22, 0.25f, 29, 0.33f, 30, 0.43f, 26, 0.53f, -20, 0.64f, 20, 0.77f, -9, 0.95f, 0),
		armYaw = new Curve(0, 0, 0.12f, 10, 0.16f, 8, 0.28f, -52, 0.34f, -54, 0.385f, -49, 0.43f, -54, 0.54f, 14, 0.65f, -20, 0.79f, 5, 0.95f, 0),
		// keeps the wings upright over the head while the body rears back
		armPitch = new Curve(0, 0, 0.13f, 24, 0.27f, -6, 0.43f, 0, 0.56f, 14, 0.7f, 0),
		hand = new Curve(0, 0, 0.04f, 5, 0.13f, -30, 0.17f, -22, 0.29f, 80, 0.335f, 84, 0.385f, 70, 0.43f, 82, 0.5f, 52, 0.58f, -5, 0.69f, 62, 0.83f, -4, 0.95f, 0),
		tip = new Curve(0, 0, 0.06f, 12, 0.16f, -12, 0.22f, -26, 0.32f, 14, 0.44f, 20, 0.53f, 24, 0.62f, -16, 0.73f, 14, 0.87f, -5, 0.95f, 0),
		// feet and tail hang: they come last
		feet = new Curve(0, 0, 0.14f, -38, 0.27f, 34, 0.4f, -42, 0.46f, -48, 0.6f, 12, 0.76f, -12, 0.95f, 0),
		tail = new Curve(0, 0, 0.15f, -22, 0.27f, 30, 0.41f, -18, 0.55f, -26, 0.7f, 22, 0.84f, -8, 0.95f, 0);

	public override void Pose(Poser p, float t) {
		ref var bat = ref p["bat"];
		bat.Move(0, up.At(t), ahead.At(t)); bat.Turn(0, bow.At(t), lean.At(t));
		float g = gulp.At(t);
		p["chest"].Turn(0, chest.At(t)); p["chest"].Size(1 + g, 1 + g * 0.5f, 1 + g);
		p["head"].Turn(shake.At(t), nod.At(t), -lean.At(t) * 0.8f); p["head"].Z += neck.At(t);
		float j = jaw.At(t), m = mouth.At(t);
		p["jaw"].Show = m; p["jaw"].Pitch += j; p["jaw"].Y -= j * 0.02f; p["fangs"].Show = m;
		p["earR"].Turn(0, ears.At(t)); p["earL"].Turn(0, ears.At(t - 0.015f));
		Wing(p, "armR", "handR", "fingerR", "tipR", t); Wing(p, "armL", "handL", "fingerL", "tipL", t - 0.01f);
		p["footR"].Turn(0, feet.At(t)); p["footL"].Turn(0, feet.At(t - 0.025f) * 0.9f);
		p["tail"].Turn(0, tail.At(t));
	}

	static void Wing(Poser p, string arm, string palm, string finger, string end, float t) {
		p[arm].Turn(armYaw.At(t), armPitch.At(t), armRoll.At(t));
		float h = hand.At(t);
		p[palm].Roll += h; p[finger].Roll += h * (h > 0 ? 0.5f : 0.1f); // spread upwards, the third finger stays, or its skin leaves the hip
		p[end].Roll += tip.At(t);
	}
}
}
