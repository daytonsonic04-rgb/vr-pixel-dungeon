// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// 0-0.15 s: the coils tighten and turn a little round their ring, the neck folds back over them into a tight S, the head is drawn back and low, a little aslant, eyes on the target;
/// the jaw begins to part, the tail tip rises and quivers. A tiny hold. From 0.18 s the strike: the links open one after another from below to above, each sliding out of the one below,
/// the head rises out of the S and flies forwards and down in an arc, thrown back with the mouth wide open and the fangs swinging forwards. At Hit it is furthest out and hangs there for a moment;
/// then the jaws snap shut. It is drawn back more slowly, the top links first, into an S a little deeper than before, swallows at 0.6 s (the throat swells, the head bobs), and settles.
/// The coils are the anchor and only slide on their ring; the lower loop, the tail and its tip each come later than the one before.
sealed class SnakeAttack : Motion {
	public SnakeAttack() { Length = 0.9f; Hit = 0.333f; Frames = new[] { 8, 9, 10, 9, 0 }; Fps = 15; }

	// the neck: how far each link bows, and how far it slides out of the one below; the lower ones lead, the upper ones follow
	static readonly Curve bow0 = new Curve(0, 0, 0.13f, -9, 0.17f, -10, 0.31f, 9, 0.35f, 9, 0.64f, -4, 0.9f, 0),
		bow1 = new Curve(0, 0, 0.135f, -21, 0.17f, -22, 0.315f, 4, 0.35f, 4, 0.62f, -8, 0.9f, 0),
		bow2 = new Curve(0, 0, 0.14f, -23, 0.175f, -24, 0.32f, 6, 0.35f, 6, 0.61f, -9, 0.9f, 0),
		bow3 = new Curve(0, 0, 0.14f, -17, 0.178f, -18, 0.325f, 14, 0.35f, 14, 0.6f, -7, 0.9f, 0),
		bow4 = new Curve(0, 0, 0.145f, 16, 0.18f, 17, 0.33f, 40, 0.35f, 40, 0.58f, 7, 0.9f, 0),
		bow5 = new Curve(0, 0, 0.145f, 24, 0.185f, 25, 0.332f, 18, 0.35f, 18, 0.57f, 10, 0.9f, 0),
		bow6 = new Curve(0, 0, 0.15f, 20, 0.185f, 21, 0.332f, -4, 0.35f, -4, 0.56f, 8, 0.9f, 0);
	static readonly Curve out1 = new Curve(0, 0, 0.15f, -0.15f, 0.17f, -0.15f, 0.31f, 0.9f, 0.36f, 0.9f, 0.66f, -0.1f, 0.9f, 0),
		out3 = new Curve(0, 0, 0.15f, -0.15f, 0.18f, -0.15f, 0.325f, 0.9f, 0.35f, 0.9f, 0.62f, -0.12f, 0.9f, 0),
		out5 = new Curve(0, 0, 0.15f, -0.1f, 0.19f, -0.1f, 0.333f, 0.95f, 0.347f, 0.95f, 0.58f, -0.1f, 0.9f, 0);
	// it winds up a little out of line, and comes back out of line to the other side; the strike itself is straight
	static readonly Curve aside = new Curve(0, 0, 0.14f, 1, 0.18f, 1, 0.3f, 0, 0.36f, 0, 0.56f, -0.8f, 0.9f, 0);
	// the head: level all the while; what the neck bows it takes back, but for this nod: thrown back for the bite, driven down with it, and up and down once to swallow
	static readonly Curve nod = new Curve(0, 0, 0.15f, 7, 0.19f, 4, 0.26f, -24, 0.333f, -16, 0.35f, -16, 0.42f, -1, 0.5f, 5, 0.58f, -7, 0.69f, 5, 0.9f, 0),
		jaw = new Curve(0, 0, 0.16f, 7, 0.19f, 10, 0.28f, 42, 0.333f, 37, 0.35f, 36, 0.4f, 2, 0.46f, 6, 0.55f, 0, 0.9f, 0),
		fangs = new Curve(0, 0, 0.19f, 0, 0.24f, 1, 0.375f, 1, 0.395f, 0, 0.9f, 0), fold = new Curve(0, 50, 0.19f, 50, 0.29f, -18, 0.35f, -18, 0.4f, 20, 0.9f, 20);
	// the coils and the tail
	static readonly Curve coil = new Curve(0, 0, 0.15f, 1, 0.18f, 1, 0.34f, -0.7f, 0.42f, -0.6f, 0.7f, 0.2f, 0.9f, 0),
		lag = new Curve(0, 0, 0.18f, 1, 0.21f, 1, 0.39f, -0.8f, 0.63f, 0.35f, 0.9f, 0),
		tail = new Curve(0, 0, 0.15f, 1, 0.2f, 1, 0.37f, -1, 0.56f, 0.5f, 0.74f, -0.2f, 0.9f, 0),
		tip = new Curve(0, 0, 0.17f, 1, 0.23f, 1, 0.42f, -1, 0.62f, 0.6f, 0.79f, -0.25f, 0.9f, 0),
		quiver = new Curve(0, 0, 0.1f, 1, 0.2f, 1, 0.3f, 0, 0.9f, 0),
		gulp = new Curve(0, 1, 0.5f, 1, 0.6f, 1.9f, 0.74f, 1, 0.9f, 1);

	public override void Pose(Poser p, float t) {
		float a = bow0.At(t), b = bow1.At(t), c = bow2.At(t), d = bow3.At(t), e = bow4.At(t), f = bow5.At(t), g = bow6.At(t);
		p["neck0"].Pitch += a; p["neck1"].Pitch += b; p["neck2"].Pitch += c; p["neck3"].Pitch += d; p["neck4"].Pitch += e; p["neck5"].Pitch += f; p["neck6"].Pitch += g;
		float low = out1.At(t), mid = out3.At(t), high = out5.At(t);
		p["neck1"].Y += low; p["neck2"].Y += low; p["neck3"].Y += mid; p["neck4"].Y += mid; p["neck5"].Y += high; p["neck6"].Y += high;
		p["head"].Pitch += nod.At(t) - (a + b + c + d + e + f + g);
		float way = aside.At(t);
		p["neck1"].Roll += way * 5; p["neck2"].Roll += way * 5; p["neck4"].Roll -= way * 6; p["neck5"].Roll -= way * 6; p["head"].Roll += way * 7;
		p["jaw"].Pitch += jaw.At(t);
		p["fangs"].Show = fangs.At(t); p["fangs"].Pitch += fold.At(t);
		p["throat"].Size(gulp.At(t));

		float turn = coil.At(t), late = lag.At(t), q = quiver.At(t) * Wave.Free(t, 24);
		p["top"].Turn(turn * 9, 0); p["top"].Size(1 - turn * 0.04f, 1 + turn * 0.03f, 1 - turn * 0.04f);
		p["low1"].Turn(-late * 5, 0); p["low2"].Turn(-late * 4, 0);
		float swing = tail.At(t), end = tip.At(t);
		p["tail2"].Roll += swing * 6; p["tail3"].Roll += swing * 10 + q * 3; p["tail4"].Roll += end * 16 + q * 9; p["tail4"].Pitch += end * 8;
	}
}
}
