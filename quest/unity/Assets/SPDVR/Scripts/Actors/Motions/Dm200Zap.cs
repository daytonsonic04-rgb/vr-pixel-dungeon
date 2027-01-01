// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 7 8 8 7 at 15 fps, the gas leaves at once: arms back by a pixel, the slot under the eyes opens black, the hull rises by a pixel; then it closes again.
/// From afar. Both arms are hauled back and spread, the hull jumps up and leans back, the tank behind swells, the louvres snap thin: a black vent. At the hit the hull bears down and forwards
/// and shudders while cloud after cloud of green gas pours out of the vent, grows and thins away; the tank empties, the arms tremble, the roof lid rattles over a little steam.
/// Then the louvres clap shut one after the other, the hull rocks back, settles, and the arms slide home, the left one later. Nothing is punched: the arms never pass their rest.
sealed class Dm200Zap : Motion {
	public Dm200Zap() { Length = 1.0f; Hit = 0.1f; Frames = new[] { 7, 8, 8, 7 }; Fps = 15; }

	static readonly string[] gas = { "gas0", "gas1", "gas2", "gas3", "gas4", "gas5" }, slat = { "slat0", "slat1", "slat2", "slat3" }, steam = { "steam0", "steam1" };
	static readonly Curve
		lean = new Curve(0, 0, 0.08f, -9, 0.11f, -8.5f, 0.21f, 9, 0.4f, 7.5f, 0.58f, 7, 0.7f, -4.5f, 0.84f, 1.6f, 1, 0),
		lift = new Curve(0, 0, 0.09f, 1.5f, 0.21f, 0.1f, 0.58f, 0.2f, 0.69f, 1, 0.84f, -0.1f, 1, 0),
		ahead = new Curve(0, 0, 0.08f, -1, 0.2f, 1.2f, 0.58f, 0.8f, 0.74f, -0.4f, 1, 0),
		shake = new Curve(0, 0, 0.1f, 0, 0.17f, 1, 0.5f, 0.8f, 0.66f, 0, 1, 0),
		back = new Curve(0, 0, 0.1f, -3.2f, 0.2f, -3.8f, 0.58f, -3.3f, 0.66f, -3.5f, 0.88f, 0, 1, 0),
		spread = new Curve(0, 0, 0.1f, 16, 0.24f, 20, 0.58f, 17, 0.82f, -1.5f, 1, 0),
		droop = new Curve(0, 0, 0.1f, 9, 0.22f, -9, 0.58f, -6, 0.76f, 4, 0.9f, -1, 1, 0),
		open = new Curve(0, 0, 0.055f, 1, 0.56f, 1, 0.63f, 0, 1, 0),
		swell = new Curve(0, 0, 0.1f, 0.24f, 0.18f, 0.2f, 0.58f, -0.16f, 0.76f, 0.05f, 1, 0),
		lid = new Curve(0, 0, 0.14f, 0, 0.22f, -24, 0.36f, -12, 0.46f, -19, 0.62f, 0, 0.67f, -4, 0.72f, 0, 1, 0),
		// over the life of one cloud
		fly = new Curve(0, 0, 0.3f, 4.8f, 0.7f, 10.8f, 1, 14), grow = new Curve(0, 0.45f, 0.3f, 0.85f, 0.7f, 1.4f, 1, 1.7f), there = new Curve(0, 0, 0.06f, 1, 0.72f, 1, 1, 0);
	const float First = 0.075f, Every = 0.05f, Life = 0.3f; // six clouds, each used again as soon as it is gone
	const int Clouds = 11;

	public override void Pose(Poser p, float t) {
		float s = shake.At(t);
		p["hull"].Turn(Wave.Free(t, 13) * s * 1.2f, lean.At(t) + Wave.Free(t, 17, 0.3f) * s * 1.1f, Wave.Free(t, 11, 0.6f) * s * 1.3f);
		p["hull"].Move(Wave.Free(t, 16) * s * 0.3f, lift.At(t) + Wave.Free(t, 19) * s * 0.25f, ahead.At(t));
		Arm(p, "armR", "pistonR", t, s, 0); Arm(p, "armL", "pistonL", t - 0.025f, s, 0.4f);

		float w = swell.At(t) + Wave.Free(t, 18, 0.2f) * s * 0.03f;
		p["tank"].Size(1 + w * 0.4f, 1 + w, 1 + w);
		for (int i = 0; i < 4; i++) {
			float o = open.At(t - (3 - i) * 0.012f);
			p[slat[i]].Size(1, 1 - 0.85f * o, 1 - 0.5f * o);
			p[slat[i]].Pitch += Wave.Free(t, 21, i * 0.27f) * s * 6;
		}
		p["hatch"].Pitch += lid.At(t) + (Wave.Free(t, 15) - 1) * s * 2;
		for (int i = 0; i < 2; i++) {
			float a = (t - 0.19f - i * 0.13f) / 0.4f;
			if (a <= 0 || a >= 1) continue;
			ref var c = ref p[steam[i]];
			c.Show = there.At(a) * 0.8f; c.Move((i - 0.5f) * 2 * a, 5.5f * a, -2 * a); c.Size(0.6f + 0.6f * a);
		}

		// the mouth of the vent goes where the hull goes; a cloud leaves it there and then flies on by itself
		float bow = lean.At(t), mouthY = lift.At(t) - 7 * Sculptor.Sin(bow), mouthZ = ahead.At(t) + 3.25f * Sculptor.Sin(bow);
		for (int n = 0; n < Clouds; n++) {
			float a = (t - First - n * Every) / Life;
			if (a <= 0 || a >= 1) continue;
			int i = n % 6; ref var c = ref p[gas[i]];
			float side = Wave.Free(n, 0.382f), up = Wave.Free(n, 0.237f, 0.1f); // each its own way
			c.Show = there.At(a); c.Size(grow.At(a));
			c.Move(side * 3 * a, mouthY * (1 - a) + (up * 1.5f + 0.8f) * a, mouthZ * (1 - a) + fly.At(a));
			c.Turn(side * 90 * a, 60 * a, up * 70 * a);
		}
	}

	static void Arm(Poser p, string arm, string piston, float t, float s, float shift) {
		p[arm].Turn(spread.At(t) + Wave.Free(t, 14, shift) * s * 1.5f, droop.At(t) + Wave.Free(t, 18, shift) * s * 2.2f);
		p[piston].Z += back.At(t) * 0.5f + Wave.Free(t, 20, shift) * s * 0.2f;
		p[arm].Z += back.At(t) * 0.5f;
	}
}
}
