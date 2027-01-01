// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 5 the cloak opens in front, 6 it is flung wide, 7 both arms shoot out level, 8 eyes and hands flash white; 0.4 s, then the ray or the summoning leaves.
/// Must be exactly in NecromancerMoves.Peak (and nothing else) at Hit: there the charging takes over if it is summoning.
/// Here: 0-0.16 s he gathers himself: sinks, bows, pulls the cloak tight, and the sleeves come out of it, hands together before the chest. 0.16-0.4 the force rises from the
/// waist: chest up, cloak flung open, the arms sweep out and up in an arc, upper arm, forearm, hand, fingers one after the other, his right side a little ahead.
/// 0.32-0.4 eyes and hands flare. He holds it for a moment, the light dies, the hands drop, the arms fold in and are gone by 0.8; the cloak falls shut behind them,
/// a little too far, and hems, sleeves and the tip of the hood swing out. The eyes stay on the target.
sealed class NecromancerCast : Motion {
	public NecromancerCast() { Length = 1.1f; Hit = 0.4f; Calm = 1; Frames = new[] { 5, 6, 7, 8, 0 }; Fps = 10; }
	static readonly Curve
		rise = new Curve(0, 0, 0.14f, -0.5f, 0.4f, 0.5f, 0.46f, 0.5f, 0.76f, -0.3f, 0.95f, 0.08f, 1.1f, 0),
		bow = new Curve(0, 0, 0.15f, 7, 0.33f, -4, 0.4f, -3, 0.46f, -3, 0.74f, 4, 0.93f, -0.8f, 1.1f, 0),
		twist = new Curve(0, 0, 0.14f, 5, 0.3f, -4, 0.4f, 0, 0.6f, 2, 0.85f, -1, 1.1f, 0),
		face = new Curve(0, 0, 0.13f, 7, 0.34f, -4, 0.4f, -3, 0.47f, -3, 0.78f, 2, 1.1f, 0),
		tip = new Curve(0, 0, 0.18f, -5, 0.3f, 12, 0.4f, 0, 0.5f, -5, 0.7f, 8, 0.9f, -4, 1.1f, 0),
		collar = new Curve(0, 0, 0.14f, 0.25f, 0.3f, -0.1f, 0.4f, 0, 0.7f, 0.15f, 1.1f, 0),
		// the cloak
		panel = new Curve(0, 0, 0.1f, -5, 0.2f, 14, 0.33f, 66, 0.4f, 62, 0.48f, 62, 0.86f, -5, 0.98f, 2.5f, 1.1f, 0),
		hem = new Curve(0, 0, 0.12f, 4, 0.22f, 10, 0.35f, -13, 0.4f, -8, 0.5f, -4, 0.72f, -12, 0.9f, 7, 1.01f, -3, 1.1f, 0),
		flare = new Curve(0, 0, 0.2f, 0, 0.32f, -4, 0.4f, 0, 0.5f, 0, 0.7f, -8, 0.92f, 2, 1.1f, 0), // the lower ends swing out
		lift = new Curve(0, 0, 0.14f, 0.5f, 0.3f, 0.2f, 0.4f, 0, 0.5f, 0, 0.72f, 0.5f, 0.95f, 0.1f, 1.1f, 0), // or the hem would dip into the floor
		back = new Curve(0, 0, 0.16f, -2, 0.33f, 5, 0.4f, 0, 0.55f, -1.5f, 0.75f, 3, 0.95f, -1, 1.1f, 0),
		hemB = new Curve(0, 0, 0.2f, -5, 0.35f, 9, 0.4f, 0, 0.55f, -3, 0.8f, 8, 0.97f, -3, 1.1f, 0),
		// the arms
		show = new Curve(0.07f, 0, 0.16f, 1, 0.64f, 1, 0.8f, 0),
		armYaw = new Curve(0.07f, -25, 0.16f, -27, 0.34f, 22, 0.4f, 20, 0.46f, 20, 0.7f, -24, 0.84f, -25),
		armPitch = new Curve(0.07f, 40, 0.16f, 15, 0.23f, 15, 0.34f, -11, 0.4f, -8, 0.46f, -7, 0.56f, 6, 0.68f, 16, 0.82f, 32),
		foreYaw = new Curve(0.07f, -60, 0.17f, -70, 0.23f, -62, 0.37f, 3, 0.4f, 0, 0.48f, -4, 0.7f, -62, 0.84f, -60),
		forePitch = new Curve(0.07f, -10, 0.18f, -14, 0.3f, 10, 0.4f, 0, 0.5f, 5, 0.7f, -8, 0.84f, 0),
		hand = new Curve(0.07f, 10, 0.18f, -14, 0.3f, 22, 0.4f, 0, 0.44f, -4, 0.56f, 34, 0.72f, 5, 0.84f, 10),
		fingers = new Curve(0.07f, 30, 0.18f, 12, 0.3f, 28, 0.4f, 0, 0.45f, -6, 0.6f, 34, 0.84f, 45),
		clear = new Curve(0.07f, 0, 0.15f, 0.8f, 0.24f, 0.7f, 0.36f, 0, 0.5f, 0, 0.63f, 0.7f, 0.76f, -1.5f, 0.84f, -1.5f), // the sleeve keeps outside the cloak
		drape = new Curve(0.07f, 0, 0.22f, -20, 0.33f, 24, 0.4f, 0, 0.47f, -14, 0.58f, 9, 0.7f, -12, 0.84f, 0),
		// how far his left side is behind, in s; not at Hit
		late = new Curve(0, 0, 0.14f, 0.02f, 0.3f, 0.02f, 0.4f, 0, 0.5f, 0.015f, 0.7f, 0.03f, 0.9f, 0.025f, 1.1f, 0),
		eyes = new Curve(0.3f, 0, 0.36f, 0.9f, 0.4f, 1, 0.46f, 1, 0.56f, 0), hands = new Curve(0.32f, 0, 0.38f, 1, 0.4f, 1, 0.45f, 1, 0.56f, 0);

	public override void Pose(Poser p, float t) {
		float b = bow.At(t), w = twist.At(t);
		ref var torso = ref p["torso"]; torso.Y += rise.At(t); torso.Turn(w, b);
		// before and after the cast the head looks at the target out of the bowed body
		p["head"].Turn(-w, face.At(t));
		p["tip"].Pitch += tip.At(t); p["collar"].Y += collar.At(t);
		p["back"].Pitch += back.At(t); p["hemB"].Pitch += hemB.At(t);
		NecromancerMoves.Arms(p, show.At(t)); NecromancerMoves.Light(p, eyes.At(t), hands.At(t));
		float l = t - late.At(t);
		p["panelR"].Y += lift.At(t); p["panelL"].Y += lift.At(l);
		p["panelR"].Roll += flare.At(t); p["panelL"].Roll += flare.At(l);
		p["panelR"].Yaw += panel.At(t); p["hemR"].Pitch += hem.At(t);
		p["panelL"].Yaw += panel.At(l); p["hemL"].Pitch += hem.At(l);
		p["armR"].X += clear.At(t); p["armR"].Turn(armYaw.At(t), armPitch.At(t)); p["foreR"].Turn(foreYaw.At(t), forePitch.At(t));
		p["drapeR"].Pitch += drape.At(t); p["handR"].Pitch += hand.At(t); p["fingersR"].Pitch += fingers.At(t); p["thumbR"].Pitch += fingers.At(t) * 0.6f;
		p["armL"].X += clear.At(l); p["armL"].Turn(armYaw.At(l), armPitch.At(l)); p["foreL"].Turn(foreYaw.At(l), forePitch.At(l));
		p["drapeL"].Pitch += drape.At(l); p["handL"].Pitch += hand.At(l); p["fingersL"].Pitch += fingers.At(l); p["thumbL"].Pitch += fingers.At(l) * 0.6f;
	}
}
}
