// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 9 s, stands like a post in its closed cloak; twice the hood and the eyes come up by a pixel for a second: it lifts its face, looks, and sinks back.
/// Here one of the two looks, 4.5 s: a shallow breath, the head sinks deeper into the shadow (1.7 s); then a deep breath draws him up, the face comes up out of the hood's
/// shadow with wide eyes (2.3 s), looks to one side, blinks, looks slowly across to the other, and sinks back (from 3.3 s) with the breath going out of him.
/// All the while he shifts his weight from side to side; the cloak opens and closes with the breath, and its hem, which stays down on the floor, drags behind, each part
/// in its own time. The arms stay hidden. All of it goes on under the cast (Calm = 1), so it stays moderate.
sealed class NecromancerIdle : Motion {
	public NecromancerIdle() { Length = 4.5f; Frames = new[] { 0, 0, 1, 0 }; Fps = 0.89f; }
	static readonly Curve
		breath = new Curve(0, 0, 0.85f, 0.6f, 1.75f, -0.15f, 2.55f, 1, 3.1f, 0.9f, 4.1f, 0.05f, 4.5f, 0),
		lift = new Curve(0, 0, 1, 0, 1.75f, -0.7f, 2.32f, 1.1f, 2.55f, 1, 3.25f, 0.95f, 3.95f, -0.16f, 4.5f, 0),
		look = new Curve(0, 0, 1.75f, -0.15f, 2.3f, 1, 2.65f, 1, 3.05f, -0.8f, 3.35f, -0.8f, 4.2f, 0, 4.5f, 0),
		eyes = new Curve(0, 1, 1.5f, 1, 1.75f, 0.5f, 2.05f, 0.5f, 2.38f, 1.4f, 2.66f, 1.35f, 2.74f, 0.1f, 2.8f, 0.1f, 2.92f, 1.3f, 3.3f, 1.3f, 3.8f, 0.8f, 4.5f, 1);

	/// A part that hangs on does the same, later.
	float Late(Curve c, float t, float by) => c.At(t >= by ? t - by : t - by + Length);

	public override void Pose(Poser p, float t) {
		float air = breath.At(t), up = air * 0.5f, sway = Wave.Of(t, Length, 1, 0.1f), turn = look.At(t), face = lift.At(t);
		p["torso"].Move(sway * 0.15f, up, 0);
		p["torso"].Turn(turn * 1.5f, -air * 1.5f, sway * 1.9f);
		float chest = Late(breath, t, 0.14f);
		p["collar"].Move(0, chest * 0.12f - 0.12f, 0);
		p["collar"].Turn(0, -chest * 0.4f, -sway * 0.8f);
		p["collar"].Size(1.025f + chest * 0.035f, 1, 1.02f + chest * 0.035f); // wider with the chest, so that the opening cloak stays under it

		p["head"].Move(0, face * 0.5f + air * 0.12f, face * 0.1f + 0.22f); // a little forward: the lip of the hood stays in front of the collar
		p["head"].Turn(turn * 11, face * -11, -sway * 1.5f + turn * 1.5f);
		p["tip"].Pitch += Late(lift, t, 0.22f) * 7 - face * 2;
		p["tip"].Yaw += (Late(look, t, 0.2f) - turn) * 7;
		float open = eyes.At(t);
		p["eyeR"].Size(1, open, 1); p["eyeL"].Size(1, open, 1);

		// the cloak: a door on each side, the left one later; what is below lags and stays down
		float doorR = Late(breath, t, 0.08f), doorL = Late(breath, t, 0.24f);
		p["panelR"].Z -= doorR * 0.25f; p["panelL"].Z -= doorL * 0.25f;
		p["panelR"].Turn(doorR * 5, 0, -sway * 0.8f); p["panelL"].Turn(doorL * 5, 0, sway * 0.8f);
		p["back"].Pitch += Late(breath, t, 0.2f) * 2.5f;
		p["hemR"].Turn(0, -Late(breath, t, 0.38f) * 5 + Wave.Of(t, Length, 1, -0.05f) * 2);
		p["hemL"].Turn(0, -Late(breath, t, 0.52f) * 5 - Wave.Of(t, Length, 1, -0.09f) * 2);
		p["hemB"].Turn(0, Late(breath, t, 0.45f) * 4, Wave.Of(t, Length, 1, -0.07f) * -0.8f);
		// 0.03 per degree: what the roll of the whole takes off one side and puts on the other
		p["hemR"].Y -= up - 0.12f - sway * 0.12f; p["hemL"].Y -= up - 0.12f + sway * 0.12f; p["hemB"].Y -= up - 0.1f;
		p["hemR"].Z += 0.12f; p["hemL"].Z += 0.12f; p["hemB"].Z -= 0.12f; p["hemB"].Size(1.04f, 1, 1); // always over the upper part, or the two flicker where they overlap
	}
}
}
