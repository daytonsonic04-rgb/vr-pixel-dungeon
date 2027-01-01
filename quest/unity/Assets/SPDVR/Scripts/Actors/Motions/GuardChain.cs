// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: no frames of its own (he stands) while the chain flies out at once, 0.3-0.4 s long, and then jerks the victim to him.
/// Here: his L fist snatches the chain from the back of his belt and slings it, shackle first, straight at the target with a step into it (away at 0.1 s).
/// He stands braced, the chain taut and trembling, and R comes over and grabs it in front of L. At 0.4 s the haul: he stamps back, drops his hips, leans
/// and turns away, and tears both fists to his L hip while the chain runs in. Then he catches his weight, hooks the chain behind the belt again, where it
/// swings out, and steps back into his stand. The helmet watches the victim all the time.
sealed class GuardChain : Motion {
	public GuardChain() { Length = 1.2f; Hit = 0.1f; Calm = 0.1f; Frames = new[] { 0 }; Fps = 2; }

	static readonly Curve
		// hips and feet: R steps into the throw, L stamps back for the haul
		hipX = new Curve(0, 0, 0.11f, 0.3f, 0.36f, 0.3f, 0.52f, -0.7f, 0.62f, -0.6f, 0.9f, 0.25f, 1.15f, 0),
		hipY = new Curve(0, 0, 0.05f, -0.4f, 0.12f, -0.5f, 0.34f, -0.7f, 0.5f, -1.3f, 0.6f, -1.1f, 0.84f, 0.1f, 0.95f, -0.25f, 1.15f, 0),
		hipZ = new Curve(0, 0, 0.045f, -0.7f, 0.12f, 1.6f, 0.36f, 1.5f, 0.5f, -2.5f, 0.6f, -2.2f, 0.85f, 0.4f, 1.1f, 0),
		footRZ = new Curve(0.02f, 0, 0.12f, 2.2f, 0.69f, 2.2f, 0.82f, 0), footRY = new Curve(0.02f, 0, 0.07f, 0.9f, 0.12f, 0, 0.69f, 0, 0.755f, 0.9f, 0.82f, 0),
		footLZ = new Curve(0.38f, 0, 0.48f, -2.2f, 0.81f, -2.2f, 0.95f, 0), footLY = new Curve(0.38f, 0, 0.43f, 0.8f, 0.48f, 0, 0.81f, 0, 0.88f, 0.8f, 0.95f, 0),
		// torso: + turns the L shoulder forwards
		twist = new Curve(0, 0, 0.045f, -24, 0.115f, 32, 0.18f, 26, 0.33f, -14, 0.38f, -12, 0.52f, -42, 0.62f, -38, 0.88f, 7, 1.15f, 0),
		bow = new Curve(0, 0, 0.045f, -6, 0.12f, 17, 0.2f, 12, 0.36f, 15, 0.51f, -27, 0.6f, -22, 0.84f, 8, 1, -1.5f, 1.15f, 0),
		lean = new Curve(0, 0, 0.12f, 4, 0.36f, 0, 0.52f, -7, 0.64f, -5, 0.9f, 2, 1.15f, 0),
		nod = new Curve(0, 0, 0.06f, 3, 0.14f, -9, 0.36f, -11, 0.47f, 16, 0.6f, 11, 0.88f, -4, 1.02f, 2, 1.18f, 0),
		// the L fist, in the space of the body
		holdL = new Curve(0, 0, 0.035f, 1, 0.8f, 1, 1.05f, 0),
		lx = new Curve(0, -4.8f, 0.045f, -5, 0.08f, -5, 0.115f, -2.4f, 0.2f, -2.4f, 0.35f, -1.9f, 0.43f, -3.2f, 0.52f, -5, 0.6f, -4.9f, 0.7f, -4.8f, 0.8f, -5.2f, 1.05f, -5),
		ly = new Curve(0, 3.2f, 0.045f, 4.4f, 0.08f, 4.4f, 0.115f, 7.6f, 0.2f, 7.3f, 0.35f, 6.7f, 0.52f, 4.5f, 0.6f, 4.7f, 0.7f, 4.6f, 0.8f, 4, 1.05f, 3.2f),
		lz = new Curve(0, 1, 0.045f, -3.6f, 0.08f, 2, 0.115f, 8.6f, 0.2f, 8.1f, 0.35f, 5.8f, 0.38f, 5.9f, 0.52f, -3, 0.6f, -2.8f, 0.7f, -3.2f, 0.8f, -1.5f, 1.05f, 1.2f),
		// the R arm swings against it, then grabs the chain
		holdR = new Curve(0.17f, 0, 0.31f, 1, 0.6f, 1, 0.76f, 0),
		swingR = new Curve(0, 0, 0.05f, -38, 0.13f, 48, 0.2f, 20, 0.33f, -60, 0.6f, -50, 0.84f, 16, 1.02f, -5, 1.18f, 0),
		outR = new Curve(0, 0, 0.05f, 8, 0.13f, 26, 0.33f, 4, 0.6f, 6, 0.8f, 16, 1.18f, 0),
		bendR = new Curve(0, 0, 0.05f, 30, 0.14f, 25, 0.33f, 20, 0.84f, 14, 1.15f, 0),
		shoulder = new Curve(0.02f, 0, 0.12f, 0.6f, 0.36f, 0.9f, 0.52f, 0, 1, 0),
		// the chain: how much is out of the fist, and where it points
		chain = new Curve(0.03f, 0.3f, 0.07f, 0.34f, 0.15f, 0.84f, 0.2f, 0.78f, 0.38f, 0.78f, 0.53f, 0.42f, 0.7f, 0.36f), gone = new Curve(0.02f, 0, 0.05f, 0.6f, 0.105f, 1, 0.6f, 1, 0.71f, 0),
		hung = new Curve(0.015f, 1, 0.055f, 0, 0.65f, 0, 0.72f, 1),
		down = new Curve(0.03f, -1, 0.065f, -0.8f, 0.083f, -0.35f, 0.125f, 0.12f, 0.17f, -0.05f, 0.56f, -0.05f, 0.66f, -1),
		ahead = new Curve(0.03f, -0.3f, 0.065f, 0.4f, 0.083f, 0.9f, 0.12f, 1, 0.56f, 1, 0.66f, 0.25f),
		taut = new Curve(0.14f, 0, 0.2f, 1, 0.46f, 1, 0.56f, 0),
		// late ones
		loop = new Curve(0.68f, 12, 0.8f, 48, 0.93f, -5, 1.04f, 12, 1.13f, -2, 1.2f, 0), rock = new Curve(0.68f, 0, 0.82f, -12, 0.95f, 9, 1.07f, -4, 1.2f, 0),
		flapR = new Curve(0, 0, 0.13f, -28, 0.3f, -16, 0.5f, -22, 0.66f, -16, 0.9f, 4, 1.05f, -4, 1.2f, 0),
		flapL = new Curve(0, 0, 0.07f, 4, 0.18f, -12, 0.36f, -4, 0.5f, 12, 0.64f, -10, 0.95f, -9, 1.1f, 3, 1.2f, 0),
		squint = new Curve(0.34f, 1, 0.44f, 0.35f, 0.58f, 0.4f, 0.66f, 1);

	public override void Pose(Poser p, float t) {
		float shake = taut.At(t), a = Wave.Flicker(p.Time, 5.5f, 0.2f) * shake, b = Wave.Flicker(p.Time, 6.5f, 0.7f) * shake;
		float x = hipX.At(t), y = hipY.At(t), z = hipZ.At(t), turn = twist.At(t), pitch = bow.At(t), roll = lean.At(t);
		p["torso"].Move(x, y, z); p["legR"].Move(x, y, z); p["legL"].Move(x, y, z);
		p["torso"].Turn(turn + a * 1.2f, pitch + b * 0.8f, roll);
		p["head"].Turn(-turn * 0.9f, -pitch * 0.55f + nod.At(t) * 0.5f, -roll * 0.6f);
		p["eyes"].Size(1, squint.At(t), 1);
		p.Plant("legR", "shinR", "footR", footRZ.At(t) * 0.2f, footRY.At(t), footRZ.At(t));
		p.Plant("legL", "shinL", "footL", footLZ.At(t) * 0.3f, footLY.At(t), footLZ.At(t));
		p["flapR"].Pitch += flapR.At(t); p["flapL"].Pitch += flapL.At(t);

		p["armR"].Turn(0, swingR.At(t), -outR.At(t)); p["foreR"].Pitch -= bendR.At(t);
		p["armL"].Z += shoulder.At(t); p["armR"].Z += shoulder.At(t);

		bool thrown = t > 0.02f && t < 0.71f;
		p["loop"].Show = hung.At(t);
		if (t >= 0.65f) p["loop"].Turn(0, loop.At(t), rock.At(t));
		if (thrown) p["cast"].Show = 1; // full size, to read its turn

		float l = holdL.At(t), r = holdR.At(t);
		if (l <= 0) return;
		p.Solve();
		var hand = p.Where("handL"); var other = p.Where("handR");
		p.Reach("armL", "foreL", "handL", hand.x + (lx.At(t) - hand.x) * l + a * 0.15f, hand.y + (ly.At(t) - hand.y) * l + b * 0.2f, hand.z + (lz.At(t) - hand.z) * l);
		if (!thrown) return;
		p.Solve();
		// the chain points at the victim, however the fist is turned
		float dx = a * 0.02f, dy = down.At(t) + b * 0.03f, dz = ahead.At(t), n = 1 / (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
		dx *= n; dy *= n; dz *= n;
		int i = p.Rig.Find("cast"), o = i * 12; if (i < 0) return;
		var rest = p.Rig.Bones[i].Rest; var m = p.Out;
		float ux = m[o] * dx + m[o + 4] * dy - m[o + 8] * dz, uy = m[o + 1] * dx + m[o + 5] * dy - m[o + 9] * dz, uz = -m[o + 2] * dx - m[o + 6] * dy + m[o + 10] * dz;
		float vx = rest.A * ux + rest.D * uy + rest.G * uz, vy = rest.B * ux + rest.E * uy + rest.H * uz, vz = rest.C * ux + rest.F * uy + rest.I * uz;
		const float Deg = 57.29578f;
		p["cast"].Turn((float)Math.Atan2(vx, vz) * Deg, -(float)Math.Asin(Math.Max(-1, Math.Min(1, vy))) * Deg);
		p["cast"].Size(1, 1, chain.At(t)); p["cast"].Show = gone.At(t);
		if (r <= 0) return;
		hand = p.Where("cast");
		p.Reach("armR", "foreR", "handR", other.x + (hand.x + dx * 2.6f - other.x) * r, other.y + (hand.y + dy * 2.6f + 0.3f - other.y) * r, other.z + (hand.z + dz * 2.6f - other.z) * r);
	}
}
}
