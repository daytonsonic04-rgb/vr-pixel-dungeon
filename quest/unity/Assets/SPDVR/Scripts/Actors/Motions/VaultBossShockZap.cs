// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Lightning has no wind-up: in the first hundredths it only winces, pressed flat and bowed; then the mouth is torn open, the
/// whole ball flashes white hot and the bolt is there, link after link, at full length at the hit. The recoil knocks the ball back and throws its face
/// up; there it hangs and trembles while the bolt stands, flicks to another zigzag three times, goes out for a blink and strikes once more.
/// Discharges run over its skin from the back to the mouth, feeding the bolt. The bolts at its sides are sucked forwards with the shot and lash back
/// behind it, link by link, when it breaks off. Then the heat drains away, the ball bobs forwards past its place, shakes itself like a wet dog while the
/// last sparks fly off, and is calm again.
sealed class VaultBossShockZap : Motion {
	public VaultBossShockZap() { Length = 0.75f; Hit = 0.08f; Frames = new[] { 4, 5, 6 }; Fps = 12; }

	static readonly Curve back = new Curve(0,0, 0.035f,0.8f, 0.08f,0, 0.125f,-3, 0.2f,-2.3f, 0.3f,-2.7f, 0.43f,1.3f, 0.56f,-0.4f, 0.68f,0),
		lift = new Curve(0,0, 0.035f,-0.7f, 0.12f,0.9f, 0.3f,0.7f, 0.43f,-0.8f, 0.56f,0.3f, 0.68f,0),
		pitch = new Curve(0,0, 0.035f,7, 0.08f,-4, 0.13f,-15, 0.21f,-10, 0.3f,-13, 0.43f,9, 0.56f,-3, 0.69f,0),
		tall = new Curve(0,1, 0.035f,0.9f, 0.08f,1.02f, 0.13f,1.07f, 0.3f,1.02f, 0.41f,0.92f, 0.52f,1.05f, 0.64f,1),
		heat = new Curve(0,0, 0.03f,0, 0.055f,1, 0.115f,1, 0.13f,0.86f, 0.25f,0.86f, 0.262f,1, 0.28f,1, 0.295f,0.86f, 0.34f,0.8f, 0.36f,0),
		mouth = new Curve(0,0, 0.03f,0.35f, 0.07f,1.15f, 0.31f,1.05f, 0.42f,0.45f, 0.5f,0),
		ray = new Curve(0.04f,0, 0.055f,1, 0.21f,1, 0.222f,0, 0.245f,0, 0.256f,1, 0.3f,1, 0.325f,0),
		ray1 = new Curve(0.05f,0, 0.067f,1, 0.205f,1, 0.217f,0, 0.25f,0, 0.262f,1, 0.295f,1, 0.315f,0),
		ray2 = new Curve(0.06f,0, 0.079f,1, 0.2f,1, 0.212f,0, 0.255f,0, 0.268f,1, 0.29f,1, 0.305f,0),
		shiver = new Curve(0.08f,0, 0.14f,1, 0.29f,1, 0.35f,0),
		shake = new Curve(0.38f,0, 0.44f,18, 0.505f,-16, 0.565f,11, 0.625f,-6, 0.69f,0),
		// the side bolts: forwards with the shot, then the lash
		pull = new Curve(0,0, 0.025f,5, 0.17f,-86, 0.21f,-78, 0.3f,-86, 0.46f,38, 0.56f,-13, 0.65f,5, 0.73f,0),
		tipPull = new Curve(0.02f,0, 0.05f,4, 0.19f,-20, 0.25f,-10, 0.33f,-20, 0.49f,30, 0.59f,-14, 0.67f,5, 0.74f,0);

	// the zigzags, one after the other: as built, and three others
	static readonly float[] yaw1 = { 0, -40, 20, -15 }, pitch1 = { 0, 58, -62, -35 }, yaw2 = { 0, 48, -30, 35 }, pitch2 = { 0, -34, 62, 66 };
	static readonly string[] arcs = { "arc0", "arc1", "arc2", "arc3", "arc4", "arc5" }, sparks = { "spark0", "spark1", "spark2", "spark3", "spark4", "spark5" };

	public override void Pose(Poser p, float t) {
		float tremble = shiver.At(t), b = back.At(t), up = pitch.At(t);
		ref var ball = ref p["ball"];
		ball.Move(Wave.Flicker(t, 9, 1) * 0.6f * tremble, lift.At(t) + Wave.Flicker(t, 9, 2) * 0.5f * tremble, b);
		ball.Turn(shake.At(t) + Wave.Flicker(t, 8, 3) * 4 * tremble, up + Wave.Flicker(t, 8, 4) * 2 * tremble, Wave.Flicker(t, 8, 5) * 5 * tremble + shake.At(t - 0.03f) * 0.5f);
		ball.Squash(tall.At(t));
		p["hot"].Show = heat.At(t);
		ref var m = ref p["maw"];
		m.Show = System.Math.Min(1, mouth.At(t)); m.Size(1, 0.7f + 0.3f * mouth.At(t), 1);

		// the bolt goes straight at the target, however the face is thrown up
		int z = t < 0.115f ? 0 : t < 0.155f ? 1 : t < 0.235f ? 2 : t < 0.28f ? 3 : 1;
		ref var r0 = ref p["ray"]; ref var r1 = ref p["ray1"]; ref var r2 = ref p["ray2"];
		r0.Show = ray.At(t); r1.Show = ray1.At(t); r2.Show = ray2.At(t);
		r0.Turn(0, -up * 0.8f); r0.Size(1.25f, 1.25f, 1); // thicker, not longer
		r1.Turn(yaw1[z], pitch1[z]); r2.Turn(yaw2[z], pitch2[z]);

		Side(p, "boltR", "boltR1", "boltR2", "boltR3", t, 1); Side(p, "boltL", "boltL1", "boltL2", "boltL3", t - 0.012f, -1);
		Rear(p, "backR", "backR1", "backR2", t - 0.02f, 1); Rear(p, "backL", "backL1", "backL2", t - 0.005f, -1);

		// discharges: each starts at the back and slides round its side to the mouth
		for (int i = 0; i < 6; i++) {
			float k = (t - 0.02f - i * 0.045f) / 0.12f; if (k <= 0 || k >= 1) continue;
			float home = i * 60 + 30, side = i % 2 == 0 ? 1 : -1, at = side * (172 - 122 * k);
			ref var a = ref p[arcs[i]];
			a.Show = 1; a.Turn(at - home, 0, Wave.Flicker(t, 6, i) * 10); a.Size(1.12f, 0.75f + 0.3f * k, 1.12f);
		}
		// sparks fly off when the bolt breaks off and when it shakes itself
		for (int i = 0; i < 6; i++) {
			float k = (t - (i % 2 == 0 ? 0.08f : 0.3f) - i * 0.012f) / 0.24f; if (k <= 0 || k >= 1) continue;
			ref var s = ref p[sparks[i]];
			s.Show = k < 0.6f ? 1 : (1 - k) * 2.5f; s.Move(0, 5 * k - 11 * k * k, 4.5f * k); s.Turn(0, 0, 200 * k);
		}
	}

	static void Side(Poser p, string a, string b, string c, string d, float t, float side) {
		float y = pull.At(t), w = tipPull.At(t), w2 = tipPull.At(t - 0.02f), q = shiver.At(t);
		p[a].Turn(y * 0.75f, 0, Wave.Flicker(t, 9, 6 + side) * 9 * q); if (y < 0) p[a].Move(-y * 0.011f, 0, -y * 0.045f);
		p[b].Turn(w * 0.6f, 0, Wave.Flicker(t, 9, 8 + side) * 15 * q); p[c].Turn(w * 0.5f, 0, Wave.Flicker(t, 9, 10 + side) * 18 * q);
		p[d].Turn(w2 * 0.5f, 0, Wave.Flicker(t, 9, 12 + side) * 20 * q);
	}
	static void Rear(Poser p, string a, string b, string c, float t, float side) {
		float w = tipPull.At(t), q = shiver.At(t);
		p[a].Turn(w * 0.35f, 0, Wave.Flicker(t, 8, 14 + side) * 12 * q); p[b].Turn(w * 0.5f, 0, Wave.Flicker(t, 9, 16 + side) * 18 * q); p[c].Turn(w * 0.6f, 0, Wave.Flicker(t, 9, 18 + side) * 20 * q);
	}
}
}
