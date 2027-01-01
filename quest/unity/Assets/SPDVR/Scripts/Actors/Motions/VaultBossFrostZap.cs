// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Breathes a wide cone of cold, from where it hovers; no lunge. A tiny gulp back, white floods it, the sleepy eyes become a scowl, the mouth tears
/// open and five clouds burst out at once, the middle one first. It keeps blowing, in waves: the face pushed forwards and trembling, the cheeks
/// swelling with every wave, the head sweeping from its one side to the other like a hose; each cloud flies on in the direction in which it left.
/// The icicles are blown backwards and rattle, the splinters round it are knocked outwards, snow tumbles after the breath and sinks.
/// Then it is empty: the mouth shrinks, the white drains away, it sags and bows with closed eyes, the beard swings forwards past its place, and it
/// rises, a little too high, and drags its eyes open again.
sealed class VaultBossFrostZap : Motion {
	public VaultBossFrostZap() { Length = 1.1f; Hit = 0.08f; Frames = new[] { 4, 5, 6 }; Fps = 12; Calm = 1; }

	static readonly string[] ice = { "ice0", "ice1", "ice2", "ice3", "ice4", "ice5", "ice6", "ice7", "ice8", "ice9", "ice10", "ice11", "ice12", "ice13" };
	static readonly string[] inner = { "in0", "in1", "in2", "in3", "in4", "in5", "in6" };
	static readonly string[] shard = { "shard0", "shard1", "shard2", "shard3", "shard4", "shard5" };
	static readonly string[] flake = { "flake0", "flake1", "flake2", "flake3" };
	static readonly string[] breath = { "breath0", "breath1", "breath2", "breath3", "breath4" };
	/// When each cloud leaves (9: not again). First all in one burst, then raggedly, so that the stream never breaks off; and how long each one lives.
	static readonly float[] leaves = { 0.05f, 0.04f, 0.03f, 0.04f, 0.055f, 0.31f, 0.25f, 0.19f, 0.28f, 0.34f, 9, 0.46f, 0.35f, 0.485f, 9, 9, 9, 0.51f, 9, 9 };
	static readonly float[] life = { 0.25f, 0.2f, 0.155f, 0.21f, 0.26f };

	static readonly Curve
		mine = new Curve(0, 0, 0.05f, 1, 0.75f, 1, 1.1f, 0), // how far the idle steps back
		ahead = new Curve(0, 0, 0.035f, -1.8f, 0.09f, 2, 0.2f, 1.2f, 0.5f, 2, 0.7f, 0, 0.9f, -0.4f, 1.1f, 0),
		height = new Curve(0, 0, 0.035f, 0.7f, 0.1f, 0, 0.5f, 0.5f, 0.72f, -2.2f, 0.96f, 0.6f, 1.1f, 0),
		bow = new Curve(0, 0, 0.035f, -9, 0.09f, 7, 0.5f, 4, 0.72f, 17, 0.96f, -3, 1.1f, 0),
		sweep = new Curve(0, 0, 0.08f, 0, 0.2f, -24, 0.26f, -25, 0.5f, 26, 0.58f, 25, 0.82f, -3, 1.1f, 0),
		tall = new Curve(0, 1, 0.035f, 1.07f, 0.09f, 0.95f, 0.5f, 1, 0.72f, 0.88f, 0.95f, 1.04f, 1.1f, 1),
		cheeks = new Curve(0, 0, 0.035f, 0.09f, 0.1f, 0, 0.21f, 0.09f, 0.3f, 0.01f, 0.42f, 0.08f, 0.52f, 0, 0.72f, -0.03f, 1.1f, 0),
		blow = new Curve(0, 0, 0.05f, 0.2f, 0.11f, 1, 0.5f, 1, 0.6f, 0), // trembling
		white = new Curve(0, 0.8f, 0.03f, 1, 0.53f, 1, 0.65f, 0.8f),
		mouth = new Curve(0, 0, 0.03f, 0.7f, 0.08f, 1, 0.5f, 1, 0.68f, 0.6f, 0.76f, 0),
		jaw = new Curve(0, 1, 0.08f, 1.15f, 0.21f, 0.95f, 0.3f, 1.15f, 0.42f, 0.95f, 0.48f, 1.1f, 0.7f, 0.3f, 1.1f, 1),
		mane = new Curve(0, 0, 0.05f, 0.3f, 0.12f, 1, 0.5f, 1, 0.64f, 0),
		lids = new Curve(0, 1, 0.05f, 0.3f, 0.82f, 0.3f, 0.98f, 1, 1.1f, 1),
		wind = new Curve(0, 0, 0.045f, -8, 0.14f, 46, 0.24f, 34, 0.33f, 46, 0.44f, 36, 0.52f, 42, 0.72f, -20, 0.88f, 8, 1.02f, 0),
		knock = new Curve(0, 0, 0.05f, 0, 0.17f, 5, 0.5f, 3.5f, 1, 0),
		room = new Curve(0, 1, 0.06f, 0, 0.9f, 0, 1.1f, 1), // the idle's own snow makes room for the blown one
		fly = new Curve(0, 0, 0.3f, 0.55f, 1, 1), grow = new Curve(0, 0.35f, 0.3f, 1, 0.65f, 1, 1, 0);

	public override void Pose(Poser p, float t) {
		float w = mine.At(t), yaw = sweep.At(t), pitch = bow.At(t), shake = blow.At(t), time = p.Time + p.Seed * 20;
		ref var b = ref p["ball"];
		float less = 1 - 0.75f * w;
		b.X *= less; b.Y *= less; b.Yaw *= less; b.Pitch *= less; b.Roll *= less;
		b.Move(0.25f * shake * Wave.Free(t, 19), height.At(t) + 0.25f * shake * Wave.Free(t, 23), ahead.At(t));
		b.Turn(yaw, pitch + 1.2f * shake * Wave.Free(t, 17), -yaw * 0.3f);
		b.Squash(tall.At(t)); float c = cheeks.At(t); b.Size(1 + c, 1 - c * 0.3f, 1 - c * 0.2f);

		float h = white.At(t);
		if (h > 0.805f) { p["hot"].Show = h; p["hot"].Size(1 + 0.03f * shake); p["hot"].Z += (1 - h) * 6; } // it drains away from the back to the face
		p["mane"].Show = mane.At(t); p["mane"].Size(1, 1, 1 + 0.12f * shake * Wave.Free(t, 11));
		ref var m = ref p["maw"];
		m.Show = Math.Max(m.Show * (1 - w), mouth.At(t)); m.Size(1, jaw.At(t), 1); m.Move(0, (0.8f - h) * 5, (h - 0.8f) * 6); // in front of the white, clear of the eyes
		Lid(ref p["eyeR"], lids.At(t), w); Lid(ref p["eyeL"], lids.At(t - 0.03f), w);

		for (int i = 0; i < 5; i++) {
			ref var puff = ref p[breath[i]];
			puff.Show *= 1 - w;
			for (int n = 0; n < 4; n++) {
				float left = leaves[n * 5 + i], k = (t - left) / life[i]; if (k <= 0 || k >= 1) continue;
				float a = (i - 2) * 20, turned = sweep.At(left) - yaw + (i - 2) * 5, go = fly.At(k) * 8.8f, wide = 1 + 0.9f * k;
				puff = new Joint { SX = wide, SY = wide * 0.92f, SZ = 1.05f, Show = grow.At(k) };
				Put(ref puff, a, 0, -1.5f, 9, turned, Sculptor.Sin(a) * go, -1.5f + (i % 2 * 2 - 1) * 1.3f * k, 9 + Sculptor.Cos(a) * go);
				puff.Turn(turned, 0, (i % 2 * 2 - 1) * 90 * k);
			}
		}

		float gust = wind.At(t);
		for (int i = 0; i < 14; i++) Blown(p, ice[i], (i + 0.5f) * 360 / 14, t, gust, 0.02f * (i % 3), shake, i);
		for (int i = 0; i < 7; i++) Blown(p, inner[i], i * 360 / 7f, t, gust * 0.75f, 0.03f + 0.015f * (i % 2), shake, i + 14);
		Blown(p, "drip", 0, t, gust, 0.04f, shake, 21);

		float off = knock.At(t);
		for (int i = 0; i < 6; i++) { // outwards from where the idle has them on their circle
			float round = time * 22 % 360;
			p[shard[i]].Move(Sculptor.Sin(round) * off, off * 0.3f, Sculptor.Cos(round) * off);
			p[shard[i]].Roll += off * 14;
		}
		float snow = room.At(t);
		for (int i = 0; i < 4; i++) {
			ref var s = ref p[flake[i]];
			s.Show *= snow;
			float left = 0.09f + i * 0.11f, k = (t - left) / 0.45f; if (k <= 0 || k >= 1) continue;
			float a = (i * 2 % 5 - 1.5f) * 17, far = 9 + 11 * (1 - (1 - k) * (1 - k));
			s = new Joint { SX = 1, SY = 1, SZ = 1, Show = Math.Min(1, Math.Min(k / 0.15f, (1 - k) / 0.4f)) * 0.9f };
			Put(ref s, i * 90 + 45, 11.5f * Sculptor.Sin(i * 90 + 45), 5.5f, 11.5f * Sculptor.Cos(i * 90 + 45), sweep.At(left) - yaw, Sculptor.Sin(a) * far, 1.5f + 4 * k - 12 * k * k, Sculptor.Cos(a) * far);
			s.Turn(k * 300, 0, k * 200);
		}
	}

	static void Lid(ref Joint e, float lid, float w) {
		e.SY += (lid - e.SY) * w; e.Y += ((1 - lid) * 0.5f - e.Y) * w; e.Z += (0.3f - e.Z) * w; // the lower edge stays
	}

	/// Moves a part, which stands at (px, py, pz) with its z axis at this angle, to (x, y, z), turned round the middle of the ball.
	static void Put(ref Joint j, float angle, float px, float py, float pz, float turned, float x, float y, float z) {
		float s = Sculptor.Sin(turned), c = Sculptor.Cos(turned), dx = x * c + z * s - px, dz = z * c - x * s - pz;
		s = Sculptor.Sin(angle); c = Sculptor.Cos(angle);
		j.Move(dx * c - dz * s, y - py, dx * s + dz * c);
	}

	/// An icicle at this angle round the ball, in the wind from the front; those in front have the chin behind them. It lags behind the sweep.
	static void Blown(Poser p, string name, float angle, float t, float gust, float late, float shake, int which) {
		float g = gust + (wind.At(t - late) - wind.At(t)), sin = Sculptor.Sin(angle), cos = Sculptor.Cos(angle);
		if (g > 0) g *= cos > 0.5f ? 0.55f : 1;
		g += 7 * shake * Wave.Flicker(t, 3, which);
		float side = (sweep.At(t - 0.07f - late) - sweep.At(t)) * 0.9f;
		p[name].Turn(0, -g * cos, g * sin - side);
	}
}
}
