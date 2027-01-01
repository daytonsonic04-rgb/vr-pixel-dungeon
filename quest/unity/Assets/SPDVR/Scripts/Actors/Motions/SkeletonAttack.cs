// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original (14 15 16 at 15 fps, lands at 0.2 s): arms fly apart, the near hand goes up beside the skull, and claws down and across the ribs as body and
/// skull lurch forwards; the feet stay. Here: a raking overhand slash with the right (+x) hand, claws spread, the left arm as counterweight, the jaw gapes.
/// 0-0.1 s: pelvis and torso twist away and lean back, the arm flies out to the side and its hand up beside the skull, the other arm comes forwards.
/// 0.1-0.2 s: pelvis, torso, shoulder, elbow, wrist, claws follow each other in an arc over the top, forwards and down to the chest of the enemy.
/// Then the arm rakes on past the opposite hip, the ribs rattle, the skull nods late, the jaw claps shut and chatters once, and all swings back.
/// Both kinds: with a beard (p.Has) that lags behind the lunge and swings on after it, he holds the chin higher and rakes lower, below the beard.
sealed class SkeletonAttack : Motion {
	public SkeletonAttack() { Length = 0.95f; Hit = 0.2f; Frames = new[] { 14, 15, 16 }; Fps = 15; }

	static readonly Curve
		hips = new Curve(0, 0, 0.085f, 16, 0.17f, -20, 0.24f, -22, 0.36f, -24, 0.66f, 4, 0.95f, 0),
		twist = new Curve(0, 0, 0.09f, 34, 0.2f, -32, 0.23f, -34, 0.37f, -46, 0.68f, 8, 0.95f, 0),
		bow = new Curve(0, 0, 0.095f, -11, 0.2f, 21, 0.23f, 22, 0.35f, 26, 0.7f, -4, 0.95f, 0),
		lean = new Curve(0, 0, 0.09f, -3, 0.17f, -7, 0.24f, 1, 0.36f, -5, 0.7f, 2, 0.95f, 0),
		ahead = new Curve(0, 0, 0.085f, -1, 0.2f, 2.6f, 0.25f, 2.6f, 0.4f, 1.9f, 0.72f, -0.35f, 0.95f, 0),
		sink = new Curve(0, 0, 0.08f, 0.15f, 0.2f, -0.7f, 0.34f, -1, 0.7f, 0.1f, 0.95f, 0),
		// the striking arm: yaw swings it round the shoulder (+ out to its side), pitch lifts it, the elbow bends with negative pitch
		armYaw = new Curve(0, 0, 0.05f, 56, 0.1f, 56, 0.145f, 76, 0.175f, 58, 0.208f, 13, 0.24f, 2, 0.36f, -34, 0.5f, -30, 0.95f, 0),
		armPitch = new Curve(0, 0, 0.1f, -90, 0.155f, -108, 0.2f, -94, 0.24f, -82, 0.36f, -72, 0.5f, -38, 0.74f, 16, 0.95f, 0),
		elbow = new Curve(0, 0, 0.04f, 12, 0.105f, -36, 0.145f, -34, 0.205f, 12, 0.24f, 14, 0.36f, -8, 0.56f, -28, 0.8f, 9, 0.95f, 0),
		wrist = new Curve(0, 0, 0.05f, 25, 0.12f, 34, 0.155f, 32, 0.205f, -2, 0.25f, 14, 0.38f, 26, 0.6f, -8, 0.8f, 5, 0.95f, 0),
		claws = new Curve(0, 0, 0.1f, -38, 0.17f, -42, 0.215f, 10, 0.27f, 26, 0.4f, 28, 0.62f, -8, 0.95f, 0),
		// the other one: forwards, then back
		offPitch = new Curve(0, 0, 0.105f, -58, 0.215f, 44, 0.26f, 48, 0.42f, 34, 0.74f, -12, 0.95f, 0),
		offOut = new Curve(0, 0, 0.1f, 24, 0.22f, 30, 0.4f, 22, 0.75f, -3, 0.95f, 0),
		offElbow = new Curve(0, 0, 0.06f, 12, 0.13f, -28, 0.24f, 6, 0.33f, -42, 0.6f, -12, 0.95f, 0),
		offHand = new Curve(0, 0, 0.13f, 24, 0.23f, -30, 0.36f, 20, 0.6f, -8, 0.95f, 0),
		thrust = new Curve(0, 0, 0.1f, -0.5f, 0.205f, 1.1f, 0.27f, 0.9f, 0.5f, 0, 0.95f, 0),
		nod = new Curve(0, 0, 0.12f, 4, 0.2f, -6, 0.3f, 15, 0.42f, -7, 0.56f, 4, 0.72f, -1, 0.95f, 0),
		jaw = new Curve(0, 0, 0.1f, 11, 0.19f, 33, 0.25f, 33, 0.315f, 0, 0.36f, 8, 0.4f, 0, 0.95f, 0),
		beard = new Curve(0, 0, 0.1f, -7, 0.19f, 10, 0.3f, -13, 0.46f, 6, 0.64f, -3, 0.95f, 0),
		beardTip = new Curve(0, 0, 0.12f, -12, 0.21f, 14, 0.35f, -26, 0.52f, 12, 0.7f, -6, 0.95f, 0),
		// only with a beard: the chin up and the arm lower, so that it rakes through below the beard
		room = new Curve(0, 0, 0.15f, 0, 0.25f, 1, 0.42f, 1, 0.62f, 0);

	/// Loose bones after a shock at this moment: a fast swing that dies away.
	static float Rattle(float t, float from, float perSecond, float fade) => t <= from ? 0 : (float)(Math.Sin((t - from) * perSecond * 2 * Math.PI) * Math.Exp((from - t) / fade));

	public override void Pose(Poser p, float t) {
		float tw = twist.At(t), b = bow.At(t), z = ahead.At(t), y = sink.At(t), h = hips.At(t);
		p["torso"].Turn(tw, b, lean.At(t)); p["torso"].Move(0, y, z);
		p["pelvis"].Turn(h - tw, -b * 0.8f, -lean.At(t));
		p["legR"].Move(0, y, z); p["legL"].Move(0, y, z);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");

		bool bearded = p.Has("beard"); float free = bearded ? room.At(t) : 0;
		p["armR"].Turn(armYaw.At(t), armPitch.At(t) + 15 * free); p["foreR"].Pitch += elbow.At(t); p["handR"].Pitch += wrist.At(t); p["fingersR"].Pitch += claws.At(t);
		p["armL"].Turn(0, offPitch.At(t), offOut.At(t)); p["foreL"].Pitch += offElbow.At(t); p["handL"].Pitch += offHand.At(t);

		// the skull looks at the enemy whatever the body does
		p["head"].Turn(-tw * 0.85f, -b * 0.75f + nod.At(t) * (1 - 0.5f * free) - 9 * free, -lean.At(t) * 0.6f); p["head"].Move(0, 0, thrust.At(t));
		float shake = Rattle(t, 0.2f, 11, 0.13f);
		p["ribHi"].Turn(-shake * 4, shake * 6); p["ribLo"].Turn(Rattle(t, 0.22f, 13, 0.14f) * 7, -Rattle(t, 0.22f, 9, 0.14f) * 8);
		p["jaw"].Pitch += jaw.At(t) * (bearded ? 0.6f : 1);
		if (bearded) { p["beard"].Pitch += beard.At(t); p["beardTip"].Pitch += beardTip.At(t); }
	}
}
}
