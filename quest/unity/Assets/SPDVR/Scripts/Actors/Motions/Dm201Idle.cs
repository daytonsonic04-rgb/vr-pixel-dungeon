// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 12 13 at 2 fps: hull and arm heave up by one pixel for half a second, sink for half a second: slow, heavy.
/// A gun turret that is bolted down: five heaves of one second, as slow as the original's. Each time the hull strains up off its ring, hangs, and drops back with a thud that
/// squashes it, makes the hatch clap and throws the arms down, the right one first, the left one later. It can only turn while it is up, so it looks round in steps:
/// 1 stares ahead, 2 up and round to its right, 3 all the way over to its left, 4 stays there and glares, eyes narrowed under the brows, 5 back to the front.
/// The bolts in front are dragged up by the strain and jump when the hull lands. The plinth itself never moves.
sealed class Dm201Idle : Motion {
	public Dm201Idle() { Length = 5f; Frames = new[] { 0, 1 }; Fps = 2; }

	/// One heave: up in px, and the blow of the landing.
	static readonly Curve heave = new Curve(0, 0, 0.08f, 0, 0.42f, 1.15f, 0.6f, 1.2f, 0.8f, 0, 0.87f, 0.2f, 0.94f, 0, 1, 0);
	static readonly Curve thud = new Curve(0, 0, 0.78f, 0, 0.83f, 1, 0.91f, -0.35f, 1, 0);
	/// Each arm: droops while the hull goes up, floats as it falls, is thrown down by the landing (no further than 5 degrees: turned aside, it passes just above a bolt), springs back.
	/// Starts late, so it runs on into the next second.
	static readonly Curve nod = new Curve(0, 0, 0.3f, 8, 0.5f, 3, 0.73f, -9, 0.83f, 5, 0.92f, -2.5f, 1, 0);
	static readonly Curve turn = new Curve(0, 0, 1.12f, 0, 1.74f, 20, 2.12f, 20, 2.76f, -20, 4.12f, -20, 4.74f, 0, 5, 0);
	static readonly Curve glare = new Curve(0, 0.3f, 0.5f, 0.85f, 1.1f, 0.3f, 1.75f, 0.75f, 2.2f, 0.2f, 2.85f, 0.7f, 3.3f, 0.95f, 3.95f, 0.95f, 4.5f, 0.1f, 5, 0.3f);

	static float Each(Curve c, float t) { t %= 1; return c.At(t < 0 ? t + 1 : t); }
	float Round(float t) { t %= Length; return turn.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float up = Each(heave, t), hit = Each(thud, t), yaw = Round(t);
		float lag = yaw - Round(t - 0.12f), angry = glare.At(t);

		ref var hull = ref p["hull"];
		hull.Move(0, up, 0);
		// leans only as far as it is off the ring: back while it strains, and out of the turn
		hull.Turn(yaw, up * -2.2f, up * lag * 0.3f);
		hull.Squash(1 - hit * 0.045f);

		p["armR"].Turn(0, Each(nod, t - 0.05f));
		p["armL"].Turn(0, Each(nod, t - 0.2f) * 0.85f);
		// the cylinders slide on their joints when the hull swings round
		p["pistonR"].Z += lag * 0.09f + Each(heave, t - 0.1f) * 0.5f;
		p["pistonL"].Z += lag * -0.09f + Each(heave, t - 0.25f) * 0.4f;

		p["hatch"].Pitch -= System.Math.Max(0, Each(thud, t - 0.04f)) * 12;
		p["tank"].Size(1, 1 + up * 0.06f, 1 + up * 0.06f);
		for (int i = 0; i < 4; i++) p[Slats[i]].Pitch += Each(thud, t - 0.02f * i) * 9;

		p["browR"].Turn(0, 0, -11 * angry); p["browR"].Y -= 0.55f * angry;
		p["browL"].Turn(0, 0, -8 * angry); p["browL"].Y -= 0.45f * angry;
		float shut = 0.05f + 0.4f * angry;
		p["lidR"].Show = 1; p["lidR"].Size(1, shut, 1);
		p["lidL"].Show = 1; p["lidL"].Size(1, shut, 1);

		// the bolt on the side it turns to has to hold it
		float right = 0.5f + yaw / 40, strain = up * 0.3f;
		Bolt(ref p["bolt3"], t, right, strain);
		Bolt(ref p["bolt2"], t - 0.03f, 1 - right, strain);
	}
	static readonly string[] Slats = { "slat0", "slat1", "slat2", "slat3" };
	static readonly Curve jump = new Curve(0, 0.3f, 0.05f, 0, 0.8f, 0, 0.88f, 1, 0.96f, 0, 1, 0.3f);
	static void Bolt(ref Joint b, float t, float share, float strain) {
		share *= share; // little when it looks ahead: then an arm is right above
		b.Y += share * (strain + Each(jump, t) * 0.95f);
		b.Yaw += share * strain * 60;
	}
}
}
