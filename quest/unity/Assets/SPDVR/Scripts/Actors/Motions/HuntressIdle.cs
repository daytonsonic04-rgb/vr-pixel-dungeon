// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (0 0 0 1 0 0 1 1 at 1 fps, 8 s): he stands with both arms a little out from the body and looks to one side for
/// three seconds, then head and body are turned to the other side for a second, back for two seconds, and over there again for two. Arms and legs stay
/// where they are; nothing breathes or steps.
/// Here: Calm and alert like somebody in a wood, her face always to the player (the kit sees to that: of a turn or tilt of the head only a hint is left).
/// Quiet breathing, upright, weight on one hip. 0.4 to 1.6 s: a sound. She draws herself up, chin and chest lift, and, as in the second frame, the body
/// turns to the other side with the arms a little wider, under a head that stays and listens. Nothing. 1.7 to 2.8 s: her own act: the weight goes to the
/// other hip, armL comes up to the long lock while the head bows to it, and with a small toss of the head it flies out of her face. To 3.8 s the arm
/// sinks, and the drawing shoulder rolls up, back and down. The lock swings in two links, bun and loose end or the tip of the hood stir late.
sealed class HuntressIdle : Motion {
	public HuntressIdle() { Length = 4.2f; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 1; }

	static readonly Curve
		yaw = new Curve(0, 0, 0.4f, -5, 0.78f, 34, 1.15f, 38, 1.5f, 36, 2.05f, -4, 2.42f, -9, 2.7f, 25, 3.15f, 4, 3.55f, 8, 4.2f, 0),
		nod = new Curve(0, 0, 0.4f, 4, 0.8f, -11, 1.5f, -8, 2.05f, 3, 2.42f, 14, 2.68f, -19, 3.1f, 3, 3.6f, -2, 4.2f, 0),
		tilt = new Curve(0, 0, 0.75f, -2, 1.1f, 11, 1.5f, 11, 2, -2, 2.42f, -10, 2.68f, 12, 3.1f, -3, 3.5f, 6, 4.2f, 0),
		twist = new Curve(0, 0, 0.45f, -5, 0.95f, 21, 1.55f, 19, 2.2f, -7, 2.5f, -9, 2.8f, 7, 3.4f, -15, 3.85f, 2, 4.2f, 0),
		hip = new Curve(0, 0, 0.4f, 0, 1.05f, 1.05f, 1.6f, 1, 2.3f, -0.95f, 3.3f, -0.8f, 4.2f, 0),
		neck = new Curve(0, 0, 0.45f, 0.1f, 1, -0.6f, 1.5f, -0.6f, 2.42f, -0.5f, 2.7f, 0.7f, 3.1f, -0.1f, 3.5f, 0.4f, 4.2f, 0),
		tall = new Curve(0, 0, 0.4f, -0.3f, 0.85f, 0.35f, 1.5f, 0.25f, 2.4f, -0.3f, 2.7f, 0.25f, 3.1f, -0.1f, 4.2f, 0),
		open = new Curve(0, 0, 0.5f, 0, 1.05f, 1, 1.5f, 0.9f, 2.1f, 0, 4.2f, 0),
		raise = new Curve(0, 0, 1.6f, 0, 1.78f, 6, 2.2f, -88, 2.45f, -98, 2.68f, -100, 3.15f, -14, 3.45f, 14, 3.8f, 0, 4.2f, 0),
		away = new Curve(0, 0, 1.7f, 0, 2.2f, 10, 2.45f, 8, 2.7f, 44, 3.1f, 20, 3.7f, 0, 4.2f, 0),
		bend = new Curve(0, 0, 1.6f, 0, 2.1f, -62, 2.45f, -46, 2.7f, -58, 3.1f, -40, 3.55f, -8, 3.9f, 0, 4.2f, 0),
		up = new Curve(0, 0, 1.8f, 0, 2.3f, 0.7f, 2.85f, 0.4f, 3.2f, 1.5f, 3.5f, 0.6f, 3.75f, -0.35f, 4.2f, 0),
		back = new Curve(0, 0, 1.8f, 0, 2.3f, 0.6f, 3, 0.5f, 3.42f, -1.2f, 3.7f, -0.7f, 4.05f, 0, 4.2f, 0),
		blink = new Curve(0, 0, 0.4f, 0, 0.45f, 1, 0.52f, 1, 0.6f, 0, 2.3f, 0, 2.38f, 1, 2.54f, 1, 2.62f, 0, 4.2f, 0),
		// the fist stays outside of cheek and hood
		clear = new Curve(0, 0, 1.85f, 0, 2.15f, 1, 2.5f, 1, 2.75f, 0.5f, 3.1f, 0, 4.2f, 0),
		// the hand lifts the lock and throws it
		flick = new Curve(0, 0, 2.2f, 0, 2.46f, 8, 2.66f, 48, 2.9f, -12, 3.12f, 8, 3.35f, -3, 3.6f, 0, 4.2f, 0);

	float At(Curve c, float t) => c.At(t < 0 ? t + Length : t);
	/// How a loose thing swings after what it hangs on: first it stays behind, then it goes past, ever less.
	float Drag(Curve c, float t, float late) =>
		At(c, t) - At(c, t - late) - 0.55f * (At(c, t - late * 2) - At(c, t - late * 3)) + 0.25f * (At(c, t - late * 4) - At(c, t - late * 5));

	/// What the loose hair feels of the head's turn and of the body's.
	float Turned(float t, float late) => 0.4f * Drag(yaw, t, late) + 0.5f * Drag(twist, t, late);

	public override void Pose(Poser p, float t) {
		float breath = Wave.Of(t, Length, 2, -0.1f), late = Wave.Of(t, Length, 2, -0.22f), h = hip.At(t), o = open.At(t);
		bool hood = p.Row == 6; float c = clear.At(t) * (hood ? 1.9f : 1), loose = hood ? 0.3f : 1;

		p["body"].Move(h, -0.22f - 0.12f * h * h + breath * 0.06f + tall.At(t) * 0.5f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(twist.At(t), -1 - breath * 1.2f - tall.At(t) * 9, -h * 4);
		p["torso"].Size(1, 1 + breath * 0.025f + tall.At(t) * 0.05f, 1 + breath * 0.045f);
		p["skirtF"].Turn(0, breath, At(hip, t - 0.15f) * 3); p["skirtB"].Turn(0, breath, At(hip, t - 0.15f) * 3);

		p["head"].Turn(yaw.At(t) - twist.At(t) * 0.5f, nod.At(t) + late * 1.2f, tilt.At(t) + h * 2.5f);
		p["head"].Move(neck.At(t), 0, 0);
		p["lids"].Show = blink.At(t); p["lids"].Move(0, -0.15f, -0.3f);

		p["armR"].Move(0, late * 0.35f, 0);
		p["armR"].Turn(0, late * 2 + o * 6 + Drag(twist, t, 0.18f), -4 - o * 9 - late * 1.5f);
		p["foreR"].Turn(0, -4 - o * 16 + late * 2);
		p["armL"].Move(0, late * 0.35f + up.At(t), back.At(t) + c * 0.45f);
		p["armL"].Turn(0, late * 2 - o * 5 + raise.At(t) + c * 9, 4 + o * 7 + late * 1.5f + away.At(t) + c * 9);
		p["foreL"].Turn(0, -4 - o * 10 + late * 2 + bend.At(t));
		p["padL"].Move(0, up.At(t) * 0.7f, back.At(t) * 0.6f); p["padL"].Turn(0, raise.At(t) * 0.12f, 0);

		float side = Turned(t, 0.1f), fore = Drag(nod, t, 0.1f);
		// under the hood the lock is thrown forwards, past the edge, instead of out to the side
		float f1 = flick.At(t), f2 = At(flick, t - 0.07f);
		p["lock1"].Turn(0, (-fore * 0.7f + late * 1.5f) * loose - f1 * (hood ? 0.9f : 0.3f), (side * 0.7f + breath * 2) * loose + f1 * (hood ? 0.1f : 0.85f));
		p["lock2"].Turn(0, -Drag(nod, t, 0.14f) * 1.2f * loose - f2 * (hood ? 0.6f : 0.1f), (Turned(t, 0.14f) * 1.1f + late * 3) * loose + f2 * (hood ? 0.25f : 0.8f));
		p["lockR"].Turn(0, -fore * 0.5f, side * 0.5f);
		p["knot"].Turn(-Turned(t, 0.08f) * 0.3f, -fore * 0.5f, side * 0.25f);
		p["wisp"].Turn(-Turned(t, 0.16f) * 1.2f, Drag(nod, t, 0.16f), breath * 5);
		p["hoodTip"].Turn(-Turned(t, 0.12f) * 0.4f, -Drag(nod, t, 0.12f) * 0.7f, side * 0.4f);
		p["hoodBack"].Turn(-Turned(t, 0.1f) * 0.25f, fore * 0.3f, 0);
	}
}
}
