// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: A fast, low stab. 0 to 0.12 s: a small step back with the rear foot (R), he ducks deep and coils, torso turned away, armL goes up bent with the
/// fist beside the head, armR guards in front of the chin. From 0.15 s he darts forward and down: hips first, then the torso, a long step of the front foot
/// (L), last the arm, which shoots out of the fold straight at the target; armR flies back like a rudder, the rear heel comes up, the body is nearly
/// sideways, the eyes never leave the target. Furthest at 0.267 s, held for 0.03 s while the knees give a little more. Then he springs back at once into
/// the low guard, blinks, glances quickly aside, and rises. The scarf ends stream out behind, whip up over the knot at the stop and fall; the fringe nods.
sealed class RogueAttack : Motion {
	public RogueAttack() { Length = 0.7f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	static readonly Curve
		// hips
		sink = new Curve(0, 0, 0.11f, -2.1f, 0.16f, -1.9f, 0.25f, -2.1f, 0.3f, -2.4f, 0.41f, -1.5f, 0.54f, -1.35f, 0.65f, 0.12f, 0.7f, 0),
		ahead = new Curve(0, 0, 0.11f, -1.3f, 0.14f, -1.1f, 0.262f, 2.9f, 0.3f, 2.75f, 0.42f, -0.5f, 0.52f, -0.2f, 0.7f, 0),
		hips = new Curve(0, 0, 0.11f, -12, 0.245f, 22, 0.3f, 22, 0.43f, -5, 0.56f, -3, 0.7f, 0),
		// above them, each a little later
		twist = new Curve(0, 0, 0.125f, -30, 0.15f, -29, 0.265f, 44, 0.3f, 43, 0.44f, -10, 0.56f, -6, 0.7f, 0),
		bow = new Curve(0, 0, 0.12f, 12, 0.265f, 29, 0.3f, 28, 0.43f, 8, 0.56f, 11, 0.66f, -2, 0.7f, 0),
		look = new Curve(0, 0, 0.38f, 0, 0.45f, 36, 0.53f, 38, 0.62f, -4, 0.7f, 0),
		// the arm that strikes: up beside the head, straight out, back before the chest
		raise = new Curve(0, 0, 0.12f, -70, 0.18f, -92, 0.267f, -136, 0.3f, -134, 0.44f, -46, 0.56f, -36, 0.7f, 0),
		outL = new Curve(0, 0, 0.12f, 56, 0.18f, 66, 0.267f, 65, 0.3f, 65, 0.44f, 10, 0.7f, 0),
		foreL = new Curve(0, 0, 0.12f, -86, 0.175f, -94, 0.267f, 19, 0.3f, 19, 0.43f, -62, 0.56f, -50, 0.7f, 0),
		// the other: guards, flies back, guards
		swingR = new Curve(0, 0, 0.11f, -52, 0.15f, -48, 0.27f, 36, 0.31f, 44, 0.46f, -34, 0.56f, -26, 0.7f, 0),
		outR = new Curve(0, 0, 0.11f, -6, 0.15f, -10, 0.27f, -58, 0.31f, -62, 0.46f, -8, 0.7f, 0),
		foreR = new Curve(0, 0, 0.11f, -72, 0.16f, -60, 0.275f, 8, 0.31f, 6, 0.46f, -58, 0.56f, -46, 0.7f, 0),
		// feet
		stepL = new Curve(0, 0, 0.13f, 0, 0.245f, 4.4f, 0.31f, 4.4f, 0.41f, 0.7f, 0.56f, 0.7f, 0.66f, 0, 0.7f, 0),
		liftL = new Curve(0, 0, 0.13f, 0, 0.19f, 1, 0.245f, 0, 0.3f, 0, 0.36f, 0.9f, 0.41f, 0, 0.56f, 0, 0.61f, 0.4f, 0.66f, 0, 0.7f, 0),
		stepR = new Curve(0, 0, 0.02f, 0, 0.09f, -1.6f, 0.45f, -1.6f, 0.54f, 0, 0.7f, 0),
		liftR = new Curve(0, 0, 0.02f, 0, 0.055f, 0.7f, 0.09f, 0, 0.45f, 0, 0.495f, 0.5f, 0.54f, 0, 0.7f, 0),
		heelR = new Curve(0, 0, 0.14f, 0, 0.25f, 34, 0.31f, 36, 0.4f, 0, 0.7f, 0),
		lids = new Curve(0, 0, 0.35f, 0, 0.38f, 1, 0.41f, 1, 0.44f, 0, 0.7f, 0),
		// what hangs loose
		pull = new Curve(0, 1, 0.14f, 1, 0.25f, 1.8f, 0.33f, 1.7f, 0.44f, 1, 0.7f, 1),
		scarf = new Curve(0, 0, 0.07f, -14, 0.14f, 6, 0.25f, 82, 0.33f, 128, 0.42f, 30, 0.5f, -14, 0.58f, 16, 0.65f, -5, 0.7f, 0),
		fringe = new Curve(0, 0, 0.1f, 4, 0.25f, -9, 0.33f, 9, 0.44f, -6, 0.54f, 3, 0.7f, 0);

	const float Deg = 180 / 3.14159265f;

	public override void Pose(Poser p, float t) {
		float h = hips.At(t), w = twist.At(t), b = bow.At(t), lk = look.At(t), heel = heelR.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t)); p["body"].Turn(h, 0);
		p["footR"].Turn(0, heel);
		p.Plant("legL", "shinL", "footL", 0, liftL.At(t), stepL.At(t));
		p.Plant("legR", "shinR", "footR", -0.4f * stepR.At(t), liftR.At(t) + heel * 0.03f, stepR.At(t));

		// leans towards the target, however far he is turned
		float all = (w + h) / Deg, sb = (float)System.Math.Sin(b / Deg), cb = (float)System.Math.Cos(b / Deg), sw = (float)System.Math.Sin(all), cw = (float)System.Math.Cos(all);
		float pitch = (float)System.Math.Asin(sb * cw) * Deg, roll = (float)System.Math.Atan2(-sb * sw, cb) * Deg;
		p["torso"].Turn((float)System.Math.Atan2(sw, cb * cw) * Deg - h, pitch, roll);
		p["skirtF"].Turn(-w * 0.5f, -pitch - 8 * sb); p["skirtB"].Turn(-w * 0.5f, pitch * 0.3f);
		float fold = 1 + System.Math.Min(0, sink.At(t)) * (p.Row == 4 ? 0.23f : p.Row == 6 ? 0.04f : 0.1f); // a long tunic gathers on the thighs instead of sweeping the floor
		p["skirtF"].Size(1.06f - 0.06f * fold, fold, 1.15f - 0.15f * fold); p["skirtB"].Size(1.06f - 0.06f * fold, fold, 1.15f - 0.15f * fold);
		p["head"].Turn(-(w + h) + lk, -b * 0.9f);
		p["lids"].Show = lids.At(t); p["lids"].Size(1, 1, 0.75f);

		float r = raise.At(t), o = outL.At(t);
		p["armL"].Turn(0, r, o); p["foreL"].Turn(0, foreL.At(t));
		p["padL"].Turn(0, r * 0.25f, o * 0.35f);
		p["armR"].Turn(0, swingR.At(t), outR.At(t)); p["foreR"].Turn(0, foreR.At(t));
		p["padR"].Turn(0, swingR.At(t) * 0.25f, outR.At(t) * 0.35f);

		p["scarfR"].Turn(0, scarf.At(t), 0); p["scarfL"].Turn(0, scarf.At(t - 0.02f), 0);
		p["scarfR"].Size(1, pull.At(t), 1); p["scarfL"].Size(1, pull.At(t - 0.02f), 1);
		p["fringe"].Turn(0, fringe.At(t), 0);
	}
}
}
