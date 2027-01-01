// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// The original: one bite. 0.1 s at rest, 0.1 s lid lifting and teeth showing, 0.1 s wide open with the tongue swung up and out to the side,
/// 0.1 s slammed shut with the tongue gone and two teeth over the lower rim; the blow lands when that ends, at 0.4 s.
/// Here: a short squat; it rears up on its back edge while the lid flies open; springs at the victim in an arc, tipping over its front edge, the mouth as
/// wide as it goes and the tongue whipping up and out to the side, link after link; the tongue snaps back into the throat and the lid slams shut,
/// furthest ahead, at 0.4 s. A moment pressed flat with the lock rattling, the back edge thumps down, it chews left and right from corner to corner,
/// hops back to its place, lands with a squash, the lid bounces open past its rest, and last of all the tongue rolls out over the lip again.
sealed class MimicAttack : Motion {
	public MimicAttack() { Length = 1.05f; Hit = 0.4f; Frames = new[] { 3, 7, 8, 9 }; Fps = 10; }

	static readonly Curve
		ahead = new Curve(0, 0, 0.06f, -0.2f, 0.19f, -1.5f, 0.3f, 3.8f, 0.4f, 5.6f, 0.45f, 5.5f, 0.6f, 5.2f, 0.78f, 0, 1.05f, 0),
		up = new Curve(0, 0, 0.2f, 0, 0.29f, 2, 0.4f, 0, 0.6f, 0, 0.69f, 1.8f, 0.78f, 0, 1.05f, 0),
		tall = new Curve(0, 1, 0.06f, 0.88f, 0.17f, 1.07f, 0.22f, 1, 0.3f, 1.1f, 0.38f, 1.02f, 0.415f, 0.84f, 0.5f, 1.03f, 0.6f, 0.9f, 0.68f, 1.07f, 0.77f, 1.02f, 0.81f, 0.88f, 0.89f, 1.04f, 0.97f, 1),
		rear = new Curve(0, 0, 0.05f, 0, 0.18f, -17, 0.28f, 0, 0.6f, 0, 0.68f, -7, 0.78f, 0, 1.05f, 0),
		tip = new Curve(0, 0, 0.21f, 0, 0.32f, 13, 0.4f, 9, 0.44f, 9, 0.5f, 0, 1.05f, 0),
		lid = new Curve(0, 0, 0.05f, 5, 0.19f, -29, 0.3f, -46, 0.335f, -44, 0.4f, 14, 0.48f, 14, 0.54f, 1, 0.6f, 14, 0.7f, 10, 0.78f, 11, 0.86f, -17, 0.91f, -14, 0.985f, 3, 1.05f, 0),
		lockOut = new Curve(0, 0, 0.07f, 5, 0.2f, -32, 0.28f, -8, 0.36f, -38, 0.41f, 3, 0.45f, -20, 0.49f, 2, 0.53f, -10, 0.58f, 0, 0.7f, -14, 0.8f, 3, 0.87f, -16, 0.95f, 2, 1.05f, 0),
		fangs = new Curve(0, 1, 0.1f, 1, 0.28f, 1.25f, 0.36f, 1.25f, 0.42f, 1, 1.05f, 1),
		yaw = new Curve(0, 0, 0.18f, -6, 0.32f, 3, 0.45f, 0, 0.5f, 10, 0.56f, -10, 0.62f, 4, 0.7f, 0, 1.05f, 0),
		roll = new Curve(0, 0, 0.45f, 0, 0.5f, 5, 0.56f, -5, 0.62f, 0, 1.05f, 0),
		// the tongue
		there = new Curve(0, 1, 0.33f, 1, 0.385f, 0, 0.8f, 0, 0.9f, 1, 1.05f, 1),
		lift = new Curve(0, 0, 0.08f, 2, 0.2f, -6, 0.29f, -12, 0.36f, -8, 0.4f, 0, 0.78f, -14, 0.88f, -12, 0.97f, 0, 1.05f, 0),
		curl = new Curve(0, 0, 0.06f, 5, 0.17f, -14, 0.27f, -26, 0.33f, -19, 0.4f, -20, 0.85f, -22, 0.94f, 6, 0.985f, 0),
		side = new Curve(0, 0, 0.17f, -8, 0.29f, 15, 0.34f, 13, 0.4f, 0, 0.82f, 0, 0.88f, 7, 0.94f, -6, 0.985f, 0),
		pull = new Curve(0, 0, 0.17f, 0, 0.28f, 1, 0.38f, 0, 1.05f, 0);
	static readonly string[] links = { "tongue2", "tongue3", "tongue4", "tongue5", "tongue6" };

	public override void Pose(Poser p, float t) {
		ref var body = ref p["body"]; float r = roll.At(t);
		body.Turn(yaw.At(t), 0, r); body.Move(0, up.At(t) + Math.Abs(r) * 0.122f, ahead.At(t)); body.Squash(tall.At(t)); // rolls over its lower side edges
		p["rear"].Pitch += rear.At(t); p["box"].Pitch += tip.At(t);
		// the idle, which holds the lid open, is damped under an attack (CharView.Pose): this makes up for it
		float f = Math.Max(0, Math.Min(1, Math.Min(t / 0.08f, (Length - t) / 0.2f))); f = f * f * (3 - 2 * f);
		p["lid"].Pitch -= MimicBody.Open * (1 - Calm) * f;
		MimicBody.Alive(p, there.At(t));
		p["lid"].Pitch += lid.At(t); p["lock"].Pitch += lockOut.At(t); p["fangs"].Size(1, fangs.At(t), 1);

		ref var root = ref p["tongue1"]; root.Turn(side.At(t) * 0.6f, lift.At(t));
		for (int i = 0; i < links.Length; i++) {
			ref var k = ref p[links[i]]; float late = t - i * 0.013f;
			k.Turn(side.At(late), curl.At(late)); k.Z += pull.At(t);
		}
	}
}
}
