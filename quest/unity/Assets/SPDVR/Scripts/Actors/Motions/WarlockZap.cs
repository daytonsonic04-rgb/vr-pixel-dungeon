// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original, from afar: the same frames as his blow (right hand off the robe, then bent forwards with the bare right arm stretched out, palm to the foe),
/// but a bolt of shadow leaves at the very start (0 s; 0.08 is the least a motion can show) while the arm is still coming up.
/// 0 to 0.08 s: no time for a big wind-up: the right palm snaps up before the chest, the claws flick open upwards, a ball of shadow with three sparks
/// swells before it and violet light flashes up in the eye holes of the skull. 0.08: the ball darts straight ahead and is gone (the game draws the bolt).
/// Then the discharge kicks hand and elbow back, a gust goes through mantle, beard and robe, and he leans into it: shoulder, elbow and palm are pushed out to
/// their full length at chest height, the left claw spreads low and wide beside him for balance. He holds that, commanding, trembling, until about 0.5 s, while the
/// last sparks circle round the palm and shrink. Then the claws close one after the other, the arm sinks in an arc, the head bows over it, the light in
/// the eyes dies; he sways back a little too far and settles into his stoop. No step, no lunge: the feet stay.
sealed class WarlockZap : Motion {
	public WarlockZap() { Length = 1.1f; Hit = 0.08f; Frames = new[] { 0, 5, 6 }; Fps = 12; }

	static readonly Curve
		twist = new Curve(0, 0, 0.04f, 5, 0.08f, -3, 0.13f, 3, 0.26f, -16, 0.52f, -14, 0.8f, 3, 0.96f, -1, 1.1f, 0),
		bow = new Curve(0, 0, 0.04f, -4, 0.08f, 0, 0.13f, -4, 0.27f, 12, 0.52f, 11, 0.82f, -3, 0.97f, 0.8f, 1.1f, 0),
		ahead = new Curve(0, 0, 0.08f, 0.2f, 0.13f, -0.5f, 0.26f, 1.1f, 0.5f, 1, 0.78f, -0.3f, 1.1f, 0),
		sink = new Curve(0, 0, 0.06f, 0.4f, 0.26f, -0.6f, 0.5f, -0.5f, 0.78f, 0.25f, 1.1f, 0),
		// the casting arm
		push = new Curve(0, 0, 0.08f, 0.5f, 0.13f, -0.2f, 0.25f, 1.8f, 0.53f, 1.6f, 0.76f, -0.3f, 1.1f, 0),
		arm = new Curve(0, 0, 0.08f, -46, 0.13f, -44, 0.25f, -54, 0.53f, -52, 0.7f, -28, 0.87f, 8, 1, -2, 1.1f, 0),
		elbow = new Curve(0, 0, 0.04f, -14, 0.08f, 8, 0.13f, -10, 0.25f, 31, 0.53f, 28, 0.72f, -14, 0.9f, 4, 1.1f, 0),
		aside = new Curve(0, 0, 0.08f, 24, 0.25f, 34, 0.53f, 32, 0.74f, 12, 0.9f, -2, 1.1f, 0), // away from the face
		palm = new Curve(0, 0, 0.08f, -4, 0.13f, -19, 0.25f, -6, 0.53f, -8, 0.7f, 20, 1.1f, 0), // how far the upright palm is tilted, whatever the arm does
		wrist = new Curve(0.53f, 0, 0.74f, 16, 0.92f, -6, 1.1f, 0),
		open = new Curve(0, 0, 0.08f, 1, 0.13f, 1.12f, 0.24f, 1, 0.53f, 0.98f, 0.76f, -0.08f, 0.92f, 0.03f, 1.02f, 0),
		// the other
		left = new Curve(0, 0, 0.28f, 1, 0.54f, 1, 0.84f, -0.1f, 1.1f, 0),
		leftArm = new Curve(0, 0, 0.06f, -10, 0.29f, 38, 0.55f, 33, 0.88f, -6, 1.1f, 0),
		leftOut = new Curve(0, 0, 0.29f, 52, 0.55f, 47, 0.9f, -3, 1.1f, 0),
		// what the gust takes along, each later than the one before
		gust = new Curve(0, 0, 0.08f, 0.05f, 0.17f, 1, 0.32f, 0.4f, 0.5f, 0.2f, 0.68f, -0.15f, 0.88f, 0.08f, 1.05f, 0),
		look = new Curve(0, 0, 0.08f, -5, 0.14f, -10, 0.26f, -4, 0.53f, -3, 0.78f, 14, 0.9f, 10, 1.1f, 0),
		// the shadow
		ball = new Curve(0, 0, 0.065f, 1.15f, 0.08f, 1, 0.13f, 0.8f, 0.18f, 0),
		dart = new Curve(0, 0, 0.075f, 0, 0.18f, 15),
		rest = new Curve(0.19f, 0, 0.26f, 0.36f, 0.45f, 0.3f, 0.66f, 0),
		glare = new Curve(0, 0, 0.06f, 1.25f, 0.16f, 0.95f, 0.5f, 0.85f, 0.78f, 0),
		shake = new Curve(0.14f, 0, 0.26f, 1, 0.5f, 0.7f, 0.62f, 0);

	static void Claw(Poser p, string finger, float f, float side) {
		ref var j = ref p[finger];
		j.Move(side * 0.15f * f, 0.7f * f, -0.5f * f); j.Turn(0, -152 * f, -24 * side * f); j.Size(1, 1 + 0.6f * f, 1);
	}

	public override void Pose(Poser p, float t) {
		float s = shake.At(t), tr = Wave.Flicker(p.Time, 7, 1) * s, tw = twist.At(t), b = bow.At(t), g = gust.At(t), late = gust.At(t - 0.05f), later = gust.At(t - 0.1f);
		p["hips"].Move(0, sink.At(t), ahead.At(t)); p["hips"].Turn(tw * 0.3f, b * 0.2f);
		p["skirt"].Turn(tw * 0.2f, late * 3); p["hem"].Turn(0, later * 4);
		p["torso"].Turn(tw * 0.7f, b * 0.8f + tr * 0.4f);
		p["head"].Turn(-tw * 0.9f, look.At(t) - b * 0.7f, tr); p["helmet"].Turn(0, -late * 3 + tr * 0.5f);
		p["beard"].Turn(0, g * 7 - later * 13, tr * 3); p["beardTip"].Turn(0, late * 10 - gust.At(t - 0.14f) * 24, later * 8 + tr * 4);
		p["mantle"].Move(0, late * 0.3f, -g * 0.5f);
		p["furB"].Pitch += late * 42; p["furR"].Roll -= g * 24; p["furL"].Roll += later * 34;

		float o = open.At(t), q = push.At(t);
		p["shoulderR"].Move(0, q * 0.3f, q);
		float a = arm.At(t) + tr * 1.5f, e = elbow.At(t), y = aside.At(t), tilt = 6 + b + a + e, hold = System.Math.Max(0, System.Math.Min(1, o));
		p["foreR"].Move(0.1f * hold, -0.35f * hold, 0.3f * hold); p["handR"].Move(0, -0.3f * hold, 0.7f * hold); // the short arm made as long as it goes
		p["armR"].Turn(y, a); p["foreR"].Pitch += e;
		p["handR"].Turn(-(tw + y) * 0.9f * hold, (palm.At(t) - tilt) * hold + wrist.At(t) + tr * 4, tr * 2);
		Claw(p, "fingR1", o, -1); Claw(p, "fingR2", open.At(t - 0.012f), 0); Claw(p, "fingR3", open.At(t - 0.024f), 1);
		p["thumbR"].Turn(0, -15 * o, 32 * o); p["thumbR"].Size(1 + 0.5f * o, 1, 1);

		float l = left.At(t);
		p["armL"].Turn(0, leftArm.At(t), -leftOut.At(t)); p["foreL"].Pitch -= l > 0 ? l * 22 : 0; p["handL"].Pitch -= later * 14;
		float k = System.Math.Max(0, leftOut.At(t)) * 1.7f;
		p["fingL1"].Turn(0, -k, k * 0.2f); p["fingL2"].Turn(0, -k * 0.8f); p["fingL3"].Turn(0, -k, -k * 0.2f);

		p["glare"].Show = glare.At(t) * (1 + 0.12f * Wave.Flicker(p.Time, 5, 3));
		ref var orb = ref p["orb"]; float spin = t * 900, w;
		if (t < 0.19f) { float d = dart.At(t); orb.Show = ball.At(t); orb.Move(-0.6f * d, d * 0.6f * Sculptor.Sin(palm.At(t)), d * Sculptor.Cos(palm.At(t))); orb.Pitch -= palm.At(t); orb.Yaw -= System.Math.Min(d * 8, 30); orb.Size(1 - d * 0.025f, 1 - d * 0.025f, 1 + d * 0.07f); w = 1; }
		else { orb.Show = rest.At(t); orb.Move(0, 0.9f, -1.6f); w = 2.4f; }
		p["wisp1"].Show = p["wisp2"].Show = p["wisp3"].Show = w;
		p["wisp1"].Yaw += spin; p["wisp2"].Yaw += spin * 1.15f; p["wisp3"].Yaw += spin * 0.9f;
	}
}
}
