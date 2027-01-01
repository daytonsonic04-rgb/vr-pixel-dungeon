// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the same three white-hot frames (0.2 s), but from afar, and the shot leaves at once: a bolt of fire.
/// Here: In a blink it draws breath: shrinks back, chin up, its flames sucked forwards to the mouth, where a ball of fire gathers, and it turns white-hot.
/// At the hit it spits: the head jerks forwards, the mouth tears open, the orb shoots ahead, drawn out like a comet on a short tongue of fire, and is gone
/// 0.13 s later. The shot pushes the ball back and tips it up while it swells to its largest, trembling; all flames are blown flat backwards, link after
/// link. Then it swings forwards again, the flames catch up, whip over the front and flare high, throwing sparks; it cools, blinks once, and they calm down.
/// It never leaves its place, unlike in the blow. The flames' own licking, from the idle, never stops.
sealed class ElementalFireZap : Motion {
	public ElementalFireZap() { Length = 0.85f; Hit = 0.08f; Calm = 1; Frames = new[] { 4, 5, 6, 0 }; Fps = 15; }

	// the ball
	static readonly Curve ahead = new Curve(0, 0, 0.045f, -1.7f, 0.082f, 1.8f, 0.17f, -4.2f, 0.23f, -4f, 0.42f, 0.9f, 0.6f, -0.35f, 0.74f, 0);
	static readonly Curve high = new Curve(0, 0, 0.045f, -0.7f, 0.082f, 0.1f, 0.18f, 1.9f, 0.31f, -0.9f, 0.45f, 1.5f, 0.64f, -0.4f, 0.8f, 0);
	static readonly Curve bow = new Curve(0, 0, 0.045f, -11, 0.082f, 9, 0.165f, -19, 0.22f, -17, 0.38f, 8, 0.54f, -3, 0.7f, 0);
	static readonly Curve lean = new Curve(0, 0, 0.045f, 4, 0.085f, -2, 0.19f, -9, 0.4f, 6, 0.58f, -2, 0.74f, 0);
	static readonly Curve big = new Curve(0, 1, 0.045f, 0.86f, 0.082f, 1.02f, 0.14f, 1.2f, 0.2f, 1.2f, 0.32f, 1.04f, 0.43f, 1.05f, 0.58f, 0.97f, 0.74f, 1);
	static readonly Curve lengthy = new Curve(0, 1, 0.045f, 0.9f, 0.082f, 1.16f, 0.15f, 0.86f, 0.24f, 0.96f, 0.36f, 1.03f, 0.5f, 1);
	static readonly Curve tall = new Curve(0.22f, 1, 0.3f, 0.88f, 0.42f, 1.12f, 0.56f, 0.95f, 0.7f, 1);
	static readonly Curve mouth = new Curve(0.03f, 0.3f, 0.06f, 0.6f, 0.085f, 1.3f, 0.19f, 1.25f, 0.28f, 0.8f, 0.37f, 0.12f);
	static readonly Curve lids = new Curve(0.42f, 1, 0.5f, 1, 0.58f, 0);
	static readonly Curve jet = new Curve(0.07f, 0.1f, 0.1f, 0.6f, 0.12f, 0.7f, 0.16f, 0.15f), jetThick = new Curve(0.07f, 0.9f, 0.1f, 1.5f, 0.12f, 1.45f, 0.16f, 0.7f);
	static readonly Curve tremble = new Curve(0.09f, 0, 0.14f, 1, 0.22f, 0.7f, 0.32f, 0);
	// the orb: how far from the ball's place at rest, how big, how drawn out
	static readonly Curve orbZ = new Curve(0, 5.6f, 0.05f, 5.2f, 0.07f, 6.6f, 0.13f, 14, 0.21f, 18.5f), orbSize = new Curve(0, 0, 0.05f, 0.95f, 0.07f, 1.1f, 0.13f, 0.95f, 0.21f, 0), orbLong = new Curve(0.055f, 1, 0.1f, 1.45f, 0.21f, 1.7f);
	/// How much the attack rules over the idle's looking about.
	static readonly Curve rule = new Curve(0, 0, 0.06f, 1, 0.5f, 1, 0.85f, 0);
	// the flames: sucked in to the mouth, blown back, standing high (1: fully), drawn out
	static readonly Curve suck = new Curve(0, 0, 0.05f, 0.65f, 0.115f, 0, 0.25f, 0, 0.34f, 0.3f, 0.43f, 0);
	static readonly Curve blown = new Curve(0.055f, 0, 0.15f, 1, 0.22f, 0.95f, 0.34f, 0, 0.6f, 0), stand = new Curve(0.24f, 0, 0.4f, 1, 0.5f, 0.95f, 0.66f, -0.18f, 0.75f, 0.06f, 0.82f, 0);
	static readonly Curve drawn = new Curve(0, 1, 0.05f, 0.85f, 0.15f, 1.55f, 0.22f, 1.4f, 0.3f, 0.95f, 0.41f, 1.5f, 0.5f, 1.42f, 0.66f, 0.86f, 0.75f, 1.05f, 0.82f, 1);

	static readonly string[] ember = { "ember1", "ember2", "ember3", "ember4" };

	/// One link of a tongue and the turns that bring it to where it points when sucked in, blown back and standing high.
	struct Link { public string Name; public float InPitch, InRoll, BackPitch, BackRoll, UpPitch, UpRoll; }
	static readonly Link[][] tongues = All();

	static Link[][] All() {
		var l = new Link[15][];
		for (int k = 0; k < 9; k++) {
			float turn = 64 + k * 29, side = k < 4 ? 1 : k > 4 ? -1 : 0, rise = k % 2 * 35 - 40; int n = k < 4 ? k : 8 - k; bool low = k % 2 == 0;
			float x = side * (n == 3 ? 0.55f : 0.85f);
			l[k] = Aim("flame" + (k + 1), 2, turn, rise, k == 4 ? new[] { 0, 0.3f, -0.9f, 0, 0.9f, -0.5f } : new[] { x, low ? -0.35f : 0.4f, 0.35f, side * 0.35f, low ? -0.2f : 0.3f, 1 },
				new[] { x, low ? -0.15f : 0.25f, -0.55f, side * 0.35f, low ? 0.1f : 0.45f, -1 }, new[] { x, 0.35f, -0.2f - n * 0.1f, x * 0.7f, 1, -0.15f });
		}
		for (int k = 0; k < 5; k++) {
			float x = Sculptor.Sin(k * 72 + 36), z = Sculptor.Cos(k * 72 + 36);
			l[9 + k] = Aim("crown" + (k + 1), 3, k * 72 + 36, 50, new[] { x * 0.5f, 0.85f, 0.35f, x * 0.5f, 0.6f, 0.7f, x * 0.3f, 0.2f, 1 },
				new[] { x * 0.55f, 0.7f, -0.6f, x * 0.45f, 0.4f, -0.9f, x * 0.3f, 0.15f, -1 }, new[] { x * 0.5f, 1, z * 0.2f - 0.1f, x * 0.35f, 1, z * 0.1f - 0.1f, x * 0.05f, 1, 0 });
		}
		l[14] = Aim("top", 3, 180, 80, new[] { 0, 0.9f, 0.3f, 0, 0.6f, 0.8f, 0, 0.2f, 1f }, new[] { 0, 0.7f, -0.7f, 0, 0.5f, -0.9f, 0, 0.3f, -1f }, new[] { 0, 1, -0.05f, 0, 1f, 0, 0, 1f, 0.05f });
		return l;
	}
	/// turn, rise: how the tongue stands on the ball, as in ElementalBody. The rest: the directions (x y z) that its links shall have.
	static Link[] Aim(string name, int n, float turn, float rise, params float[][] to) {
		var l = new Link[n]; float c = Sculptor.Cos(rise), oy = Sculptor.Sin(rise);
		for (int pass = 0; pass < 3; pass++) {
			Affine was = Affine.One, now = Affine.One; var d = to[pass];
			for (int k = 0; k < n; k++) {
				var rest = Affine.Turn(turn, (float)(Math.Atan2(c * (1 - k * 0.35f), oy + k * 0.75f) * 180 / Math.PI), 0);
				now = now * (was.Inverse() * rest); was = rest;
				float x = d[k * 3], y = d[k * 3 + 1], z = d[k * 3 + 2], f = 1 / (float)Math.Sqrt(x * x + y * y + z * z); x *= f; y *= f; z *= f;
				float vx = now.A * x + now.D * y + now.G * z, vy = now.B * x + now.E * y + now.H * z, vz = now.C * x + now.F * y + now.I * z;
				float roll = (float)(Math.Asin(Math.Max(-1, Math.Min(1, vx))) * 180 / Math.PI), pitch = (float)(Math.Atan2(vz, vy) * 180 / Math.PI);
				now = now * Affine.Turn(0, pitch, roll);
				l[k].Name = k == 0 ? name : name + (k == 1 ? "b" : "c");
				if (pass == 0) { l[k].InPitch = pitch; l[k].InRoll = roll; } else if (pass == 1) { l[k].BackPitch = pitch; l[k].BackRoll = roll; } else { l[k].UpPitch = pitch; l[k].UpRoll = roll; }
			}
		}
		return l;
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 20, free = 1 - rule.At(t), shake = tremble.At(t);
		ref var b = ref p["ball"];
		b.Yaw *= free; b.Pitch *= free; b.Roll *= free; // it looks at its victim, whatever the idle was about to do
		b.Move(Wave.Free(t, 21) * 0.35f * shake, high.At(t) + Wave.Free(t, 27) * 0.25f * shake, ahead.At(t)); b.Turn(lean.At(t) * 0.5f, bow.At(t), lean.At(t));
		float g = big.At(t), long1 = lengthy.At(t), slim = 1 / (float)Math.Sqrt(long1); b.Size(g * slim, g * slim, g * long1); b.Squash(tall.At(t));
		ref var lid = ref p["lids"]; lid.Show = t < 0.42f ? t < 0.02f ? lid.Show : 0 : Math.Max(lid.Show * free, lids.At(t));

		if (t > 0.02f && t < 0.42f) p["hot"].Show = 1; // all at once, like the original's frames; it cools behind the closed eyes of the blink
		if (t > 0.03f && t < 0.37f) { ref var m = ref p["maw"]; m.Show = 1; m.Size(0.8f + 0.4f * Math.Min(1, mouth.At(t)), mouth.At(t), 1); }
		if (t > 0.07f && t < 0.16f) {
			ref var j = ref p["jet"]; float w = jetThick.At(t) * (1 + 0.15f * Wave.Flicker(time, 4, 3));
			j.Show = 1; j.Size(w, w, jet.At(t));
		}
		if (t > 0 && t < 0.21f) { // it flies straight ahead, however the ball is thrown about: so back into the axes of the ball
			ref var o = ref p["orb"];
			var turned = Affine.Turn(b.Yaw, b.Pitch, b.Roll); float y = -1.5f - b.Y, z = orbZ.At(t) - b.Z, x = -b.X;
			o.Show = 1; o.X = (turned.A * x + turned.D * y + turned.G * z) / b.SX; o.Y = (turned.B * x + turned.E * y + turned.H * z) / b.SY + 1.5f; o.Z = (turned.C * x + turned.F * y + turned.I * z) / b.SZ - 6.5f;
			float s = Math.Max(0.01f, orbSize.At(t)), l = orbLong.At(t);
			o.Yaw = -b.Yaw; o.Pitch = -b.Pitch; o.Roll = t * 900; o.Size(s / b.SX, s / b.SY, s * l / b.SZ);
		}

		for (int k = 0; k < 15; k++) {
			bool crown = k >= 9; var l = tongues[k];
			float own = k * 0.618f % 1;
			for (int n = 0; n < l.Length; n++) {
				// later and later: in the wind-up there is no time to lag, in the flare there is
				float slow = Math.Max(0, Math.Min(1, (t - 0.08f) / 0.25f)), u = t - own * (0.008f + 0.04f * slow) - n * (0.004f + 0.02f * slow);
				float i = suck.At(u), a = blown.At(u), up = stand.At(u), still = 1 - 0.6f * Math.Min(1, Math.Abs(i) + Math.Abs(a) + Math.Abs(up));
				ref var j = ref p[l[n].Name];
				j.Pitch *= still; j.Roll *= still;
				float flap = a * Wave.Free(t, 13, own + n * 0.2f) * (3 + n * 5) + Math.Max(0, up) * Wave.Free(t, 6, own * 3 - n * 0.22f) * (2 + n * 6);
				j.Turn(0, l[n].InPitch * i + l[n].BackPitch * a + l[n].UpPitch * up + flap, l[n].InRoll * i + l[n].BackRoll * a + l[n].UpRoll * up + flap * 0.6f);
				float s = drawn.At(u); s = 1 + (s - 1) * (n == 0 ? 0.4f : 1) * (crown ? 1 : 0.75f) * (1 + (own - 0.5f) * 1.3f * Math.Max(0, up)); // in the flare some stand much higher than others
				float w = 1 + 0.1f * Math.Max(0, up) * n; j.Size(w, s, w); // the thin tips get body in the flare
			}
		}

		// the idle's embers go out; two spray from the mouth with the shot, two are thrown up by the flare
		for (int k = 0; k < 4; k++) {
			ref var e = ref p[ember[k]]; bool spray = k < 2; float x = k % 2 == 0 ? 1 : -1;
			float a = (t - (spray ? 0.085f + k * 0.012f : 0.31f + (k - 2) * 0.05f)) / (spray ? 0.22f : 0.42f);
			if (a <= 0 || a >= 1) { e.Show *= t < 0.06f ? 1 - t / 0.06f : t > 0.65f ? (t - 0.65f) * 5 : 0; continue; }
			float o = a * (2 - a);
			if (spray) { e.X = x * (1 + o * 8); e.Y = -1.5f + o * (2 + k * 3) - a * a * 2; e.Z = 5 + o * 5; }
			else { e.X = x * (1.5f + o * 3) + Wave.Free(a, 1.2f, k * 0.3f) * a; e.Y = 6 + o * 11; e.Z = -1 + o * (k - 2) * 2; }
			e.Yaw = a * 260 + k * 50; e.Pitch = a * 190; e.Roll = 45; e.SX = e.SY = e.SZ = 1;
			e.Show = Math.Min(1, a * 8) * (1 - a * a) * 0.8f;
		}
	}
}
}
