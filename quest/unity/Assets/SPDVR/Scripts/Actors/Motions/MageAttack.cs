// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// The original, alike for all heroes (13 14 15 0 at 15 fps, 0.27 s until the blow lands): first he drops into a wide stance with both arms out to the
/// sides; then the arm at the left of the picture (armL, his own right) goes up, bent, the fist beside the head, while the other stays out; then the
/// whole body swings round and that fist comes across in front of the chest, the other arm hidden behind the body; then he stands again. No weapon is
/// drawn.
/// Here: Not a fighter: a stiff but determined blow as with a staff. 0 to 0.13 s: shrinks back on the rear foot, shoulders up, the front foot already in
/// the air, fist of armL raised beside the head with the elbow out, the other hand held out to keep the enemy away. Until 0.267 s he throws his whole
/// thin body forward behind it in one long step, eyes squeezed shut, the arm coming over and down in front of the chest, the other one flung back; the
/// heel of the rear foot leaves the floor and then the whole foot: nearly off balance. Short hold, he looks what he has done, then totters back over
/// two small steps, leans too far the other way, rows with the free arm, straightens and pulls himself together. Fringe, goatee, collar and robe come late.
sealed class MageAttack : Motion {
	public MageAttack() { Length = 0.9f; Hit = 0.267f; Frames = new[] { 13, 14, 15, 0 }; Fps = 15; }

	// the hips go first, then the torso, then the arm
	static readonly Curve back = new Curve(0, 0, 0.12f, -1.9f, 0.25f, 3.1f, 0.33f, 3.5f, 0.42f, 2.9f, 0.63f, -1.1f, 0.77f, 0.3f, 0.9f, 0), sink = new Curve(0, 0, 0.11f, -0.5f, 0.17f, -0.2f, 0.28f, -1.1f, 0.38f, -0.6f, 0.5f, -0.1f, 0.64f, -0.5f, 0.9f, 0),
		sway = new Curve(0, 0, 0.12f, -0.5f, 0.27f, 0.3f, 0.41f, 1, 0.6f, -0.8f, 0.75f, 0.3f, 0.9f, 0),
		twist = new Curve(0, 0, 0.13f, -20, 0.26f, 36, 0.32f, 38, 0.46f, 20, 0.66f, -9, 0.8f, 2, 0.9f, 0), bow = new Curve(0, 0, 0.13f, -14, 0.267f, 25, 0.33f, 29, 0.45f, 15, 0.63f, -12, 0.78f, 3, 0.9f, 0),
		lean = new Curve(0, 0, 0.13f, -6, 0.26f, 4, 0.41f, 12, 0.59f, -10, 0.75f, 4, 0.9f, 0);
	// the arm that strikes: out and up beside the head, then over and down in front
	static readonly Curve blowPitch = new Curve(0, 0, 0.13f, -46, 0.18f, -66, 0.267f, -96, 0.32f, -90, 0.46f, -55, 0.64f, -12, 0.79f, 4, 0.9f, 0), blowRoll = new Curve(0, 0, 0.13f, 92, 0.17f, 84, 0.262f, -2, 0.32f, -6, 0.48f, 20, 0.63f, 48, 0.79f, 2, 0.9f, 0),
		blowYaw = new Curve(0, 0, 0.15f, 0, 0.267f, -26, 0.33f, -20, 0.55f, 0, 0.9f, 0), blowBend = new Curve(0, 0, 0.13f, -82, 0.18f, -74, 0.267f, 18, 0.32f, 14, 0.48f, -35, 0.65f, -12, 0.79f, -8, 0.9f, 0),
		blowLift = new Curve(0, 0, 0.13f, 1.1f, 0.267f, 0.1f, 0.5f, 0.4f, 0.62f, 0.5f, 0.9f, 0);
	// the free arm: keeps the enemy away, flies back, then rows in the air
	static readonly Curve freePitch = new Curve(0, 0, 0.12f, -58, 0.16f, -56, 0.28f, 52, 0.36f, 40, 0.5f, -40, 0.65f, -20, 0.79f, -8, 0.9f, 0), freeRoll = new Curve(0, 0, 0.12f, -22, 0.28f, -34, 0.41f, -84, 0.52f, -98, 0.66f, -52, 0.8f, -6, 0.9f, 0),
		freeBend = new Curve(0, 0, 0.12f, 12, 0.27f, -35, 0.41f, 0, 0.53f, -28, 0.66f, 0, 0.79f, -10, 0.9f, 0), freeLift = new Curve(0, 0, 0.12f, 0.8f, 0.27f, 0, 0.5f, 0.9f, 0.9f, 0);
	// one long step with the front foot, and the rear one that loses the floor for a moment; then both stumble back
	static readonly Curve stepZ = new Curve(0, 0, 0.08f, 0.2f, 0.22f, 3.6f, 0.43f, 3.6f, 0.6f, 0.4f, 0.7f, 0.4f, 0.79f, 0, 0.9f, 0), stepY = new Curve(0, 0, 0.06f, 0.2f, 0.14f, 1.4f, 0.22f, 0, 0.43f, 0, 0.52f, 1.2f, 0.6f, 0, 0.7f, 0, 0.745f, 0.4f, 0.79f, 0, 0.9f, 0),
		dragZ = new Curve(0, 0, 0.04f, -1, 0.08f, -1.6f, 0.26f, -1.6f, 0.38f, -0.2f, 0.47f, -1.4f, 0.64f, -1.4f, 0.75f, 0, 0.9f, 0), dragY = new Curve(0, 0, 0.04f, 0.5f, 0.08f, 0, 0.17f, 0, 0.25f, 0.9f, 0.37f, 1.7f, 0.47f, 0, 0.64f, 0, 0.695f, 0.6f, 0.75f, 0, 0.9f, 0);
	static readonly Curve heel = new Curve(0, 0, 0.17f, 0, 0.26f, 20, 0.37f, 24, 0.47f, 0, 0.9f, 0);
	static readonly Curve squint = new Curve(0, 0, 0.19f, 0, 0.215f, 1, 0.33f, 1, 0.37f, 0, 0.9f, 0), robe = new Curve(0, 0, 0.05f, -5, 0.13f, -44, 0.2f, -42, 0.33f, -22, 0.48f, 10, 0.66f, -14, 0.8f, 6, 0.9f, 0),
		robeBack = new Curve(0, 0, 0.14f, -4, 0.3f, 30, 0.42f, 34, 0.64f, -4, 0.79f, 6, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float tw = twist.At(t), bo = bow.At(t), le = lean.At(t);
		p["body"].Move(sway.At(t), sink.At(t), back.At(t)); p["body"].Yaw += tw * 0.25f;
		p["torso"].Turn(tw * 0.75f, bo, le);
		p.Plant("legR", "shinR", "footR", 0.4f * stepZ.At(t) / 3.2f, stepY.At(t), stepZ.At(t)); p.Plant("legL", "shinL", "footL", 0.4f * dragZ.At(t), dragY.At(t), dragZ.At(t)); p["footL"].Pitch += heel.At(t);

		p["armL"].X -= System.Math.Max(0, blowRoll.At(t)) * 0.008f; p["armL"].Turn(blowYaw.At(t), blowPitch.At(t), blowRoll.At(t)); p["armL"].Y += blowLift.At(t); p["foreL"].Pitch += blowBend.At(t);
		p["armR"].Turn(0, freePitch.At(t), freeRoll.At(t)); p["armR"].Y += freeLift.At(t); p["foreR"].Pitch += freeBend.At(t); p["handR"].Pitch += freePitch.At(t) * 0.25f;
		p["padL"].Turn(0, blowPitch.At(t) * 0.15f, blowRoll.At(t) * 0.3f); p["padR"].Turn(0, freePitch.At(t) * 0.15f, freeRoll.At(t) * 0.3f);

		// the eyes stay on the enemy, but for the blow itself he squeezes them shut
		p["head"].Turn(-tw * 0.85f, -bo * 0.75f, -le * 0.6f); p["lids"].Show = System.Math.Max(p["lids"].Show, squint.At(t));

		// what is loose comes late
		float d1 = bow.At(t - 0.05f) - bo, d2 = bow.At(t - 0.09f) - bow.At(t - 0.03f), y1 = twist.At(t - 0.05f) - tw;
		p["fringe"].Turn(y1 * 0.35f, d1 * 0.5f, -y1 * 0.2f); p["crown"].Turn(y1 * 0.2f, d2 * 0.9f); p["nape"].Turn(0, -d1 * 0.5f, y1 * 0.2f);
		p["goatee"].Turn(y1 * 0.5f, -d2 * 1.3f); p["collar"].Turn(-tw * 0.7f + y1 * 0.15f, -bo * 0.62f + d1 * 0.2f, -le * 0.6f + System.Math.Max(0, bo) * tw * 0.004f); 
		p["collar"].Move(tw * 0.03f, 0, System.Math.Max(0, bo) * -0.03f); p["collar"].Size(1 + System.Math.Max(0, bo) * 0.004f, 1, 1); // it goes along with the head, or the hair would come through
		float cut = p.Row == 6 ? 1 : 0.6f, side = -le * 0.6f - bo * tw * 0.009f;
		p["skirtF"].Turn(-tw * 0.4f, robe.At(t) * cut - bo * 0.7f, side); p["skirtB"].Turn(-tw * 0.4f, robeBack.At(t) - bo * 0.5f, side);
		float tall = 1 + sink.At(t) * 0.16f - System.Math.Abs(bo) * 0.004f; p["skirtF"].Size(1.04f - 0.04f * tall, tall, 1); p["skirtB"].Size(1, tall, 1); // the hem stays off the floor
	}
}
}
