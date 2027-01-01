// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original (15 fps, lands after 0.2 s): the sword (in handL) rises slantwise before his face, stands upright behind his shoulder while the other fist (handR)
/// points at the enemy and the front foot steps out, and comes down level in front of him with the whole body sinking behind it.
/// Here: he twists back to the sword side and throws the blade up over his shoulder, roaring, the free fist thrust out for aim and the front foot (footR)
/// lifted into a step; the foot stamps, hips, torso, shoulder, forearm and wrist whip round one after the other, and the blade lands level, straight at the
/// enemy, the free fist torn back to the hip. The blade sinks and rebounds, the cape flies up link by link, beard and crown swing after; then the old king
/// heaves himself upright, steps back and lays the sword level at his side again.
sealed class KingAttack : Motion {
	public KingAttack() { Length = 1; Hit = 0.2f; Frames = new[] { 9, 10, 11 }; Fps = 15; }

	static readonly Curve
		// The long blade goes up and comes down in 15 pictures: this clock, only for wind-up and blow, gives its point an even, high speed both ways
		// with a short halt over the shoulder, so that it never jumps and arrives unbraked.
		pace = new Curve(0, 0, 0.0125f, 0.0215f, 0.025f, 0.0337f, 0.0375f, 0.0438f, 0.05f, 0.0534f, 0.0625f, 0.0634f, 0.07f, 0.07f, 0.0775f, 0.0779f, 0.085f, 0.0877f,
			0.0925f, 0.1064f, 0.1f, 0.1131f, 0.1075f, 0.1194f, 0.115f, 0.1267f, 0.125f, 0.1352f, 0.1375f, 0.1444f, 0.15f, 0.1529f, 0.1625f, 0.1614f, 0.175f, 0.1706f, 0.1825f, 0.1769f, 0.19f, 0.1841f, 0.195f, 0.1902f, 0.2f, 0.2f, 0.2125f, 0.216f),
		// hips
		down = new Curve(0, 0, 0.09f, 0.4f, 0.2f, -1.1f, 0.25f, -1.35f, 0.48f, -1, 0.68f, 0.3f, 0.79f, -0.4f, 0.89f, 0.1f, 1, 0),
		ahead = new Curve(0, 0, 0.08f, -0.8f, 0.2f, 2.1f, 0.27f, 1.8f, 0.46f, 1.2f, 0.74f, -0.3f, 1, 0),
		// torso
		twist = new Curve(0, 0, 0.085f, -23, 0.19f, 24, 0.25f, 27, 0.46f, 20, 0.74f, -5, 1, 0),
		bow = new Curve(0, 0, 0.09f, -8, 0.2f, 17, 0.26f, 20, 0.36f, 16, 0.48f, 16, 0.72f, -4, 0.82f, 1, 1, 0),
		// sword arm
		arm = new Curve(0, 0, 0.1f, -84, 0.2f, -58, 0.26f, -54, 0.34f, -58, 0.48f, -48, 0.74f, -7, 1, 0),
		fore = new Curve(0, 0, 0.1f, -10, 0.2f, 33, 0.3f, 33, 0.48f, 24, 0.75f, -5, 1, 0),
		wrist = new Curve(0, 0, 0.1f, -3, 0.13f, -6, 0.2f, 10, 0.25f, 15, 0.32f, 3, 0.4f, 10, 0.56f, 4, 0.76f, -6, 0.88f, 2, 1, 0),
		// free arm
		armR = new Curve(0, 0, 0.09f, -34, 0.2f, 46, 0.27f, 54, 0.46f, 38, 0.77f, -8, 1, 0),
		foreR = new Curve(0, 0, 0.09f, 50, 0.2f, -16, 0.3f, -22, 0.48f, -14, 0.8f, 4, 1, 0),
		// front foot
		step = new Curve(0, 0, 0.03f, 0.3f, 0.16f, 3.4f, 0.56f, 3.4f, 0.76f, 0, 1, 0),
		lift = new Curve(0, 0, 0.09f, 2.2f, 0.17f, 0, 0.56f, 0, 0.66f, 1.1f, 0.76f, 0, 1, 0),
		// the rear foot shuffles after it
		drag = new Curve(0, 0, 0.11f, 0, 0.2f, 1.3f, 0.5f, 1.3f, 0.64f, 0, 1, 0),
		dragUp = new Curve(0, 0, 0.11f, 0, 0.15f, 0.5f, 0.2f, 0, 0.5f, 0, 0.57f, 0.6f, 0.64f, 0, 1, 0),
		// face, and what hangs loose
		roar = new Curve(0, 0, 0.09f, 0.8f, 0.2f, 1, 0.34f, 0.9f, 0.56f, 0, 1, 0),
		beard = new Curve(0, 0, 0.1f, 1, 0.2f, -16, 0.28f, -24, 0.42f, 0, 0.58f, -6, 0.78f, 3, 0.9f, -1, 1, 0),
		tip = new Curve(0, 0, 0.13f, 8, 0.22f, 8, 0.33f, -24, 0.48f, 10, 0.64f, -7, 0.84f, 3, 1, 0),
		crown = new Curve(0, 0, 0.11f, -2, 0.2f, 0, 0.27f, 9, 0.5f, 7, 0.66f, -2, 0.8f, 0, 1, 0),
		cape = new Curve(0, 0, 0.1f, 2, 0.17f, 4, 0.29f, 26, 0.5f, 4, 0.66f, 7, 0.84f, -2, 1, 0),
		cape2 = new Curve(0, 0, 0.13f, -4, 0.2f, 2, 0.33f, 24, 0.55f, -3, 0.72f, 5, 0.88f, -1, 1, 0),
		cape3 = new Curve(0, 0, 0.16f, -5, 0.23f, 0, 0.37f, 24, 0.6f, -6, 0.77f, 5, 0.91f, -1, 1, 0),
		rattle = new Curve(0, 0, 0.2f, 0, 0.24f, 7, 0.29f, -5, 0.34f, 3, 0.4f, 0, 0.77f, 0, 0.81f, 3.5f, 0.86f, -2, 0.91f, 0, 1, 0);

	public override void Pose(Poser p, float t) {
		if (t < Hit) t = pace.At(t);
		float h = down.At(t), w = twist.At(t), b = bow.At(t), a = arm.At(t), r = roar.At(t), k = rattle.At(t), aR = armR.At(t);
		p["body"].Move(0, h, ahead.At(t));
		p["torso"].Turn(w, b);
		p["head"].Turn(-w * 0.85f, -b * 0.75f);
		p["armL"].Turn(0, a); p["foreL"].Turn(0, fore.At(t));
		p["handL"].Turn(0, wrist.At(t) * 0.5f); p["sword"].Turn(-w * 0.2f, wrist.At(t) * 0.5f);
		p["plateL"].Turn(0, a * 0.12f, -a * 0.2f + k); p["plateR"].Turn(0, aR * 0.15f, k * 0.8f);
		p["armR"].Turn(-w * 1.2f, aR); p["foreR"].Turn(0, foreR.At(t));
		p["chest"].Size(1 + 0.02f * r, 1, 1 + 0.05f * r);
		p["skirtR"].Turn(0, -b * 0.9f); p["skirtL"].Turn(0, -b * 0.8f);
		float tuck = System.Math.Max(0, -h) * 0.9f; p["skirtR"].Y += tuck; p["skirtL"].Y += tuck; // the tunic rides up when he crouches
		p["cape"].Turn(0, cape.At(t)); p["cape2"].Turn(0, cape2.At(t)); p["cape3"].Turn(0, cape3.At(t));
		p["beard"].Y -= 2.6f * r; p["beard"].SY *= 1 - 0.12f * r; p["maw"].Show = System.Math.Min(1, r * 1.3f); p["beard"].Pitch += beard.At(t) - 8 * r; p["beardEnd"].Pitch += tip.At(t);
		p["brows"].Y -= 0.5f * r;
		p["crown"].Turn(0, crown.At(t), crown.At(t) * 0.4f);
		p.Plant("legR", "shinR", "footR", 0.3f * step.At(t) / 2.8f, lift.At(t), step.At(t));
		p.Plant("legL", "shinL", "footL", -0.3f * drag.At(t), dragUp.At(t), drag.At(t));
	}
}
}
