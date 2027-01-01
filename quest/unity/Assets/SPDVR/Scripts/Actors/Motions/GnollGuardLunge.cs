// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// At two cells, its strongest blow: the spear far back over the shoulder, then a step and the whole body behind a long level thrust,
/// the shaft sliding out through the paw; the shield swings aside.
sealed class GnollGuardLunge : Motion {
	public GnollGuardLunge() { Length = 1.1f; Hit = 0.25f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	// hips first, then torso, arm, spear; on the way back: spear, arm, feet, body, and the shield last
	static readonly Curve ahead = new Curve(0, 0, 0.11f, -1.4f, 0.25f, 2.7f, 0.3f, 2.5f, 0.64f, -0.4f, 0.9f, 0),
		sink = new Curve(0, 0, 0.1f, -0.35f, 0.16f, 0, 0.25f, -0.8f, 0.31f, -0.9f, 0.62f, 0.2f, 0.9f, 0),
		stepZ = new Curve(0, 0, 0.09f, 0, 0.22f, 3.2f, 0.38f, 3.2f, 0.58f, 0, 1.1f, 0), stepY = new Curve(0, 0, 0.09f, 0, 0.15f, 1.2f, 0.22f, 0, 0.38f, 0, 0.48f, 1, 0.58f, 0, 1.1f, 0),
		heel = new Curve(0, 0, 0.13f, 0, 0.25f, 1, 0.34f, 1, 0.56f, 0, 1.1f, 0),
		twist = new Curve(0, 0, 0.11f, -32, 0.25f, 31, 0.31f, 29, 0.64f, -6, 0.92f, 0), bow = new Curve(0, 0, 0.12f, -12, 0.25f, 15, 0.31f, 13.5f, 0.64f, -4, 0.92f, 0),
		lean = new Curve(0, 0, 0.11f, 2.5f, 0.25f, -3, 0.64f, 1, 0.92f, 0),
		armYaw = new Curve(0, 0, 0.12f, -18, 0.24f, 0, 1.1f, 0), armUp = new Curve(0, 0, 0.12f, -62, 0.25f, -91, 0.3f, -89, 0.46f, -38, 0.7f, 6, 1, 0),
		armOut = new Curve(0, 0, 0.11f, 58, 0.25f, -4, 0.3f, -4, 0.5f, 8, 0.8f, 0),
		fore = new Curve(0, 0, 0.1f, -28, 0.14f, -13, 0.22f, 44, 0.25f, 57, 0.3f, 55, 0.48f, -6, 0.68f, -9, 1, 0),
		level = new Curve(0, 0, 0.1f, -32, 0.13f, -15, 0.22f, 70, 0.25f, 86, 0.3f, 85, 0.5f, 38, 0.72f, -12, 0.92f, 3, 1.1f, 0), aim = new Curve(0, 0, 0.12f, 14, 0.24f, 3, 0.3f, 3, 0.6f, 0, 1.1f, 0),
		slide = new Curve(0, 0, 0.13f, -1, 0.25f, 3, 0.3f, 3, 0.5f, 0, 1.1f, 0),
		shieldUp = new Curve(0, 0, 0.11f, -12, 0.26f, 42, 0.35f, 44, 0.84f, -6, 1.03f, 0), shieldOut = new Curve(0, 0, 0.11f, -16, 0.27f, -38, 0.37f, -38, 0.84f, 2, 1.03f, 0),
		shieldYaw = new Curve(0, 0, 0.11f, -14, 0.27f, 34, 0.37f, 36, 0.84f, -5, 1.03f, 0), shieldRoll = new Curve(0, 0, 0.11f, 4, 0.27f, -16, 0.37f, -16, 0.84f, 3, 1.03f, 0),
		shieldIn = new Curve(0, 0, 0.11f, 30, 0.27f, 0, 1.1f, 0), headYaw = new Curve(0, 0, 0.11f, -7, 0.25f, 2, 0.6f, 0, 1.1f, 0), headUp = new Curve(0, 0, 0.11f, 5, 0.25f, -7, 0.33f, -6, 0.66f, 2, 0.95f, 0),
		jaw = new Curve(0, 0, 0.1f, 5, 0.23f, 42, 0.34f, 38, 0.55f, 5, 0.8f, 0), ears = new Curve(0, 0, 0.12f, -18, 0.24f, -50, 0.36f, -46, 0.62f, 9, 0.85f, 0),
		tailWag = new Curve(0, 0, 0.16f, 20, 0.33f, -32, 0.58f, 22, 0.8f, -11, 0.98f, 4, 1.1f, 0), quiver = new Curve(0, 0, 0.24f, 0, 0.26f, 2.2f, 0.285f, -1.8f, 0.31f, 1.3f, 0.335f, -0.8f, 0.37f, 0, 1.1f, 0), tailLift = new Curve(0, 0, 0.14f, -8, 0.3f, 34, 0.6f, -6, 0.85f, 4, 1.1f, 0);

	public override void Pose(Poser p, float t) {
		float w = twist.At(t), b = bow.At(t), l = lean.At(t), h = heel.At(t);
		p["body"].Move(0, sink.At(t), ahead.At(t));
		p["torso"].Turn(w, b, l);
		var torso = Affine.Turn(w, b, l); int chest = p.Rig.Find("torso");
		Face(p, "head", p.Rig.Bones[chest].Rest * torso, Affine.Turn(headYaw.At(t), headUp.At(t), 0), 0); // on the target all the time

		float ay = armYaw.At(t), ap = armUp.At(t), ar = armOut.At(t), f = fore.At(t);
		p["armL"].Turn(ay, ap, ar); p["foreL"].Pitch += f;
		Point(p, "armL", "foreL", "handL", torso, Affine.Turn(ay, ap, ar), Affine.Turn(0, f, 0), Affine.Turn(aim.At(t), level.At(t) + quiver.At(t), 0), slide.At(t));

		ay = shieldIn.At(t); ap = shieldUp.At(t); ar = shieldOut.At(t);
		p["armR"].Turn(ay, ap, ar);
		Point(p, "armR", "foreR", "handR", torso, Affine.Turn(ay, ap, ar), Affine.One, Affine.Turn(shieldYaw.At(t), 0, shieldRoll.At(t)), 0);

		p["jaw"].Pitch += jaw.At(t);
		p["earL"].Pitch += ears.At(t); p["earR"].Pitch += ears.At(t - 0.015f);
		p["tail1"].Turn(tailWag.At(t), tailLift.At(t));
		p["tail2"].Turn(tailWag.At(t - 0.05f) * 0.9f, tailLift.At(t - 0.05f) * 0.7f);
		p.Plant("legL", "shinL", "footL", 0, stepY.At(t), stepZ.At(t));
		p.Plant("legR", "shinR", "footR", 0, h * 0.9f, h * 0.4f); // on its toes, pushing
		p["footR"].Pitch += h * 28;
	}

	/// Turns what a hand holds to this direction of the whole body, whatever this motion does with torso and arm (given: their turns); slide: px along its own shaft.
	static void Point(Poser p, string arm, string fore, string hand, in Affine torso, in Affine armTurn, in Affine foreTurn, in Affine to, float slide) {
		var bones = p.Rig.Bones; int a = p.Rig.Find(arm), e = p.Rig.Find(fore), body = p.Rig.Find("torso");
		if (a < 0 || e < 0 || body < 0) return;
		Face(p, hand, bones[body].Rest * torso * bones[a].FromParent * armTurn * bones[e].FromParent * foreTurn, to, slide);
	}

	/// The same for any part; carrier: how what carries it lies in the body now.
	static void Face(Poser p, string part, in Affine carrier, in Affine to, float slide) {
		int i = p.Rig.Find(part); if (i < 0) return;
		var r = p.Rig.Bones[i].Rest; r.X = r.Y = r.Z = 0;
		var held = carrier * p.Rig.Bones[i].FromParent; held.X = held.Y = held.Z = 0;
		var back = held.Inverse(); var m = back * to * r;
		const float Deg = (float)(180 / Math.PI);
		ref var j = ref p.Joints[i];
		float sx = to.B * slide, sy = to.E * slide, sz = to.H * slide;
		j.Move(back.A * sx + back.B * sy + back.C * sz, back.D * sx + back.E * sy + back.F * sz, back.G * sx + back.H * sy + back.I * sz);
		j.Turn((float)Math.Atan2(m.C, m.I) * Deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * Deg, (float)Math.Atan2(-m.D, m.E) * Deg);
	}
}
}
