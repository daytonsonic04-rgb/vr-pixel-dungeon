// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// A sentry at its post: spear upright at its side, shield before the other. It breathes heavily under the clay, shifts its weight once from leg to
/// leg, and as in the original lifts its muzzle and sniffs: briefly at 1.5 s, and from 3 s on longer, with a look past its shield. Each time the chest
/// fills with the sniffing. The ears turn to the scent one after the other, one twitches with a blink in between, and the tail flicks when it is done.
sealed class GnollGuardIdle : Motion {
	public GnollGuardIdle() { Length = 4; Frames = new[] { 0, 0, 0, 1, 0, 0, 1, 1 }; Fps = 2; }

	// 0 breathed out, 1 full
	static readonly Curve breath = new Curve(0, 0.72f, 0.75f, 0, 1.75f, 0.85f, 2.7f, 0, 3.65f, 1, 4, 0.72f);
	// 1: on the leg at the shield's side, -1: at the spear's
	static readonly Curve weight = new Curve(0, 1, 0.5f, 0.9f, 1.4f, -0.9f, 2.1f, -1, 2.7f, -0.9f, 3.6f, 0.9f, 4, 1);
	static readonly Curve give = new Curve(0, 0, 0.45f, 0, 0.95f, 1, 1.5f, 0, 2.65f, 0, 3.1f, 1, 3.7f, 0, 4, 0);
	// 1: nose in the air
	static readonly Curve lift = new Curve(0, -0.12f, 0.3f, 0, 1.2f, 0, 1.3f, -0.15f, 1.52f, 1, 1.85f, 0.92f, 2.15f, -0.1f, 2.4f, 0, 2.7f, 0, 2.82f, -0.15f, 3.08f, 1.15f, 3.66f, 1.05f, 4, -0.12f);
	static readonly Curve sniff = new Curve(0, 0, 1.5f, 0, 1.58f, 1, 1.67f, -0.3f, 1.76f, 1, 1.88f, 0,
		3.1f, 0, 3.17f, 1, 3.26f, -0.3f, 3.34f, 0.9f, 3.43f, -0.3f, 3.51f, 1, 3.62f, 0, 4, 0);
	static readonly Curve look = new Curve(0, 0, 0.35f, 0, 0.8f, -9, 1.2f, -8, 1.5f, 3, 1.9f, 3, 2.3f, 0, 2.9f, 0, 3.3f, 24, 3.52f, 24, 3.88f, 0, 4, 0);
	static readonly Curve jaw = new Curve(0, 0, 1.5f, 0, 1.65f, 5, 1.95f, 0, 3.1f, 0, 3.25f, 12, 3.6f, 10, 3.85f, 0, 4, 0);
	static readonly Curve earR = new Curve(0, 0, 1.2f, 0, 1.36f, 1, 1.9f, 0.9f, 2.3f, 0, 2.7f, 0, 2.86f, 1.2f, 3.6f, 1.1f, 3.95f, 0, 4, 0);
	static readonly Curve earL = new Curve(0, 0, 1.42f, 0, 1.58f, 1, 1.95f, 0.9f, 2.25f, 0, 3.02f, 0, 3.2f, 1.2f, 3.66f, 1.1f, 3.98f, 0, 4, 0);
	static readonly Curve twitch = new Curve(0, 0, 2.36f, 0, 2.42f, 1, 2.48f, -0.3f, 2.54f, 0.8f, 2.66f, 0, 4, 0);
	static readonly Curve blink = new Curve(0, 0, 2.42f, 0, 2.45f, 1, 2.55f, 1, 2.59f, 0, 4, 0);
	// begins 1 s before the loop does
	static readonly Curve flick = new Curve(0, 0, 0.62f, 0, 0.74f, -14, 0.9f, 34, 1.08f, -18, 1.3f, 8, 1.55f, 0, 4, 0);

	static float Late(float t, float by) => (t - by + 4) % 4;

	public override void Pose(Poser p, float t) {
		float b = breath.At(t), w = weight.At(t), g = give.At(t), up = lift.At(t), n = sniff.At(t);
		float b2 = breath.At(Late(t, 0.12f)), b3 = breath.At(Late(t, 0.26f)), w2 = weight.At(Late(t, 0.15f)), w3 = weight.At(Late(t, 0.3f));

		// hips over the one leg, then the other; the shoulders lean against it
		p["body"].Move(w * 0.7f, -g * 0.45f + b * 0.2f - 0.1f, 0);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		float yaw = w2 * 2.5f, pitch = 1.5f - b * 5 + g * 1.5f, roll = -w2 * 3;
		p["torso"].Move(0, b * 0.45f, 0);
		p["torso"].Turn(yaw, pitch, roll);

		// the shoulders with their clay go up with the breath, the arms give way
		// the spear paw stays where it is while the body sways, and the shield makes way for the look past it
		float turn = look.At(t), aside = System.Math.Max(0, look.At(Late(t, 0.06f))) / 24;
		float armL = b2 * 3, armR = b2 * 2 - 1 + aside * 5, outL = b2 * 2 + w * 4 + 2.5f, outR = -b2 * 2 - aside * 7;
		p["armL"].Move(0, b2 * 0.5f, 0); p["armL"].Turn(0, armL, outL);
		p["armR"].Move(0, b2 * 0.5f, 0); p["armR"].Turn(0, armR, outR);
		float foreR = -b3 * 5 + 2;
		p["foreR"].Turn(0, foreR);
		GnollGuardBody.Hold(p, "handL", -yaw, -pitch - armL + b3 * 1.5f, -roll - outL + w3 * 2 - 1, 0.75f - b2 * 0.95f + g * 0.4f); // the butt stays just above the floor
		GnollGuardBody.Hold(p, "handR", -yaw + w3 * 3 + aside * 9, -pitch - armR - foreR - b3 * 4 + 2, -roll - outR + aside * 3);

		// the head stays level while the body moves, until something is in the air
		p["head"].Move(0, up * 0.5f + n * 0.25f, up * 0.5f + n * 0.3f);
		p["head"].Turn(turn - yaw, -pitch * 0.7f - up * 11 - n * 5, -roll - turn * 0.2f);
		p["jaw"].Turn(0, jaw.At(t) + n * 2);

		float er = earR.At(t), el = earL.At(t), tw = twitch.At(t);
		p["earR"].Turn(er * 24, er * 10 - b3 * 3, -er * 7);
		p["earL"].Turn(el * 22 - tw * 20, el * 10 - b3 * 3 - tw * 12, el * 6 - tw * 16);
		p["lidL"].Show = p["lidR"].Show = blink.At(t);

		p["tail1"].Turn(Wave.Of(t, Length, 1, 0.1f) * 13 + flick.At(Late(t, 3)), b3 * 7 - 3);
		p["tail2"].Turn(Wave.Of(t, Length, 1, -0.06f) * 17 + flick.At(Late(t, 3.09f)) * 1.2f, breath.At(Late(t, 0.4f)) * 9 - 4);
	}
}
}
