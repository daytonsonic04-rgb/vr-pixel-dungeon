// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Spits a web from afar, with the frames of the bite. The bolt leaves at once, so all is short: the head jerks up and back, fangs wide, a ball of silk between them, the abdomen
/// squeezes; at 0.1 s the head thrusts forwards and the silk shoots out on a thread and opens to a turning cobweb, which is gone when the game's own bolt is under way.
/// The shot throws the spider back on its bent hind legs, the front pair flies up and out; the fangs wipe shut once, what is left of the thread snaps back, dangles and goes, the abdomen
/// bobs late, and the front feet come down one after the other. The other six feet stay where they are, apart from a small step to settle.
sealed class SpinnerZap : Motion {
	public SpinnerZap() { Length = 0.9f; Hit = 0.1f; Frames = new[] { 0, 4, 5, 0 }; Fps = 12; }

	static readonly Curve
		hullZ = new Curve(0, 0, 0.05f, -1.2f, 0.1f, 1, 0.19f, -2.4f, 0.28f, -2.1f, 0.5f, 0.8f, 0.68f, -0.3f, 0.9f, 0),
		hullY = new Curve(0, 0, 0.05f, -0.5f, 0.1f, -0.2f, 0.2f, 1.1f, 0.44f, -0.9f, 0.62f, 0.4f, 0.78f, -0.1f, 0.9f, 0),
		hullPitch = new Curve(0, 0, 0.05f, -5, 0.1f, 3, 0.2f, -13, 0.28f, -11, 0.48f, 4, 0.66f, -1.5f, 0.9f, 0),
		headZ = new Curve(0, 0, 0.05f, -0.7f, 0.1f, 2, 0.14f, 1.7f, 0.25f, -0.3f, 0.45f, 0.2f, 0.7f, 0),
		headPitch = new Curve(0, 0, 0.05f, -24, 0.1f, 4, 0.14f, 5, 0.24f, -6, 0.36f, 9, 0.5f, -3, 0.72f, 0),
		headYaw = new Curve(0.24f, 0, 0.34f, 7, 0.45f, -6, 0.6f, 0),
		open = new Curve(0, 0, 0.05f, 1, 0.16f, 1.1f, 0.26f, 0.8f, 0.34f, -0.5f, 0.41f, -0.45f, 0.54f, 0.25f, 0.72f, 0), // fangs: 1 wide, -0.5 shut
		pump = new Curve(0, 1, 0.05f, 1.14f, 0.11f, 0.84f, 0.22f, 1.08f, 0.36f, 0.95f, 0.52f, 1.03f, 0.7f, 1),
		tail = new Curve(0, 0, 0.06f, -6, 0.13f, 9, 0.27f, -11, 0.42f, 11, 0.57f, -7, 0.72f, 3.5f, 0.9f, 0),
		legUp = new Curve(0, 0, 0.05f, 1.2f, 0.1f, 3, 0.2f, 11.5f, 0.3f, 10.5f, 0.48f, 0, 0.53f, 0.7f, 0.58f, 0),
		legOut = new Curve(0, 0, 0.1f, 0.8f, 0.21f, 5, 0.31f, 4.4f, 0.48f, 0),
		legAhead = new Curve(0, 0, 0.05f, -0.5f, 0.1f, 1.5f, 0.2f, -1.2f, 0.31f, 0, 0.4f, 1, 0.48f, 0),
		step = new Curve(0, 0, 0.06f, 1.9f, 0.13f, 0),
		ballShow = new Curve(0.005f, 0, 0.05f, 1, 0.085f, 1.1f, 0.115f, 0), ballZ = new Curve(0.05f, 0, 0.1f, 2.5f),
		threadShow = new Curve(0.06f, 0, 0.08f, 1, 0.33f, 1, 0.38f, 0), threadLong = new Curve(0.19f, 1, 0.25f, 0.2f, 0.29f, 0.3f, 0.38f, 0.15f), threadThick = new Curve(0.08f, 1, 0.19f, 0.65f, 0.25f, 0.5f), threadHang = new Curve(0.19f, 0, 0.27f, 50, 0.32f, 62, 0.38f, 55),
		netShow = new Curve(0.07f, 0, 0.1f, 0.45f, 0.19f, 1, 0.25f, 1.05f, 0.3f, 0), netZ = new Curve(0.07f, 1, 0.1f, 4, 0.2f, 10.5f, 0.3f, 13), netY = new Curve(0.07f, -3, 0.1f, -2.2f, 0.2f, 1, 0.3f, 2.5f),
		netRoll = new Curve(0.07f, -30, 0.3f, 50);
	static readonly float[] late = { 0, 0.56f, 0.7f, 0.5f, 0.09f, 0.65f, 0.53f, 0.74f }; // when each foot settles

	public override void Pose(Poser p, float t) {
		p["hull"].Move(0, hullY.At(t), hullZ.At(t)); p["hull"].Pitch += hullPitch.At(t);
		p["head"].Z += headZ.At(t); p["head"].Turn(headYaw.At(t), headPitch.At(t) - hullPitch.At(t) * 0.6f);
		float o = open.At(t), q = pump.At(t);
		p["jawR"].Turn(o * 14, -o * 16); p["jawL"].Turn(o * 14, -o * 16);
		p["fangR"].Turn(0, -o * 22, -o * 30); p["fangL"].Turn(0, -o * 22, -open.At(t - 0.015f) * 30);
		p["abdomen"].Size(1 / q, 1 / q, q); p["abdomen"].Pitch += tail.At(t) - hullPitch.At(t) * 0.5f; p["abdomen"].Yaw += tail.At(t - 0.05f) * 0.4f;
		p["spinneret"].Pitch += tail.At(t - 0.04f) * 2;

		for (int i = 0; i < 8; i++) {
			if (i % 4 == 0) { float u = t - late[i] * t / (t + 0.1f); SpinnerLegs.Plant(p, i, (i == 0 ? 1 : -1) * legOut.At(u), legUp.At(u), legAhead.At(u)); }
			else SpinnerLegs.Plant(p, i, 0, step.At(t - late[i]), 0);
		}

		// where the mouth is now, from its place at rest: the silk starts there, but does not turn with the head
		float a = hullPitch.At(t), b = a + headPitch.At(t) - a * 0.6f, nz = 0.9f + headZ.At(t);
		float y = hullY.At(t) + 3.1f - 0.3f * Sculptor.Cos(a) - nz * Sculptor.Sin(a) - 2.2f * Sculptor.Cos(b) - 6.4f * Sculptor.Sin(b),
			z = hullZ.At(t) - 7.3f - 0.3f * Sculptor.Sin(a) + nz * Sculptor.Cos(a) - 2.2f * Sculptor.Sin(b) + 6.4f * Sculptor.Cos(b);
		p["web"].Show = ballShow.At(t); p["web"].Move(0, y, z + ballZ.At(t));
		// the thread reaches from the mouth to the net until it tears; what is left springs back and dangles until the fangs cut it
		float dy = netY.At(t) + 3.1f - y, dz = System.Math.Max(0.5f, netZ.At(t) - z);
		p["strand"].Show = threadShow.At(t); p["strand"].Move(0, y, z); p["strand"].SZ *= (float)System.Math.Sqrt(dy * dy + dz * dz) / 5 * threadLong.At(t);
		float thick = threadThick.At(t); p["strand"].SX *= thick; p["strand"].SY *= thick;
		p["strand"].Pitch += threadHang.At(t) - (float)(System.Math.Atan2(dy, dz) * 180 / System.Math.PI);
		p["net"].Show = netShow.At(t); p["net"].Move(0, netY.At(t), netZ.At(t)); p["net"].Roll += netRoll.At(t);
	}
}
}
