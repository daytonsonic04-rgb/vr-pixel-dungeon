// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: turns white-hot and small, swells, then is at its largest with the mouth wide open (0.2 s), and the blow lands. Fire and newborn alike.
/// Here: Shrinks back and down, all flames pressed flat behind it; turns white-hot and hurls itself forwards in a low arc, stretched, like a comet; swells,
/// the mouth tears open, and the collar flames are thrown forwards round the victim like a grasp, one side a little before the other, while a jet of fire
/// and crumbs of it shoot out of the mouth at the hit. The hands of fire close, the crown, which trailed behind, whips over forwards; then the mouth shuts,
/// it cools, drifts back, overshoots and settles, the flames swinging after it link by link. Their licking, from the idle, never stops.
sealed class ElementalFireAttack : Motion {
	public ElementalFireAttack(int first = 0) { Length = 0.9f; Hit = 0.2f; Calm = 1; Frames = new[] { first + 4, first + 5, first + 6, first }; Fps = 15; }

	// the ball
	static readonly Curve ahead = new Curve(0, 0, 0.09f, -2.8f, 0.2f, 5.6f, 0.235f, 5.5f, 0.35f, 3.4f, 0.56f, -1.1f, 0.73f, 0.35f, 0.9f, 0);
	static readonly Curve high = new Curve(0, 0, 0.09f, -1.4f, 0.155f, 0.7f, 0.21f, 0, 0.3f, -0.7f, 0.5f, 0.8f, 0.7f, -0.25f, 0.9f, 0);
	static readonly Curve bow = new Curve(0, 0, 0.085f, -15, 0.155f, 11, 0.2f, -3, 0.24f, -4, 0.36f, 7, 0.56f, -6, 0.73f, 2, 0.9f, 0);
	static readonly Curve lean = new Curve(0, 0, 0.09f, -11, 0.2f, 7, 0.25f, 6, 0.5f, -5, 0.7f, 2, 0.9f, 0);
	static readonly Curve big = new Curve(0, 1, 0.09f, 0.84f, 0.14f, 0.96f, 0.2f, 1.22f, 0.24f, 1.24f, 0.36f, 1.1f, 0.55f, 0.95f, 0.72f, 1.02f, 0.9f, 1);
	static readonly Curve lengthy = new Curve(0, 1, 0.09f, 0.9f, 0.15f, 1.2f, 0.2f, 1, 0.25f, 0.93f, 0.36f, 1.04f, 0.5f, 1, 0.9f, 1);
	static readonly Curve heat = new Curve(0, 0.8f, 0.05f, 0.9f, 0.08f, 1, 0.42f, 1, 0.56f, 0.86f, 0.6f, 0.8f);
	static readonly Curve mouth = new Curve(0.1f, 0.2f, 0.15f, 0.55f, 0.2f, 1.25f, 0.25f, 1.3f, 0.34f, 0.9f, 0.44f, 0.15f);
	static readonly Curve jet = new Curve(0.155f, 0, 0.2f, 1, 0.25f, 1, 0.33f, 0.15f), jetThick = new Curve(0.155f, 0.6f, 0.2f, 1.15f, 0.25f, 1.1f, 0.33f, 0.3f);
	/// How much the attack rules over the idle's looking about.
	static readonly Curve rule = new Curve(0, 0, 0.08f, 1, 0.55f, 1, 0.9f, 0);
	// the flames: pressed back, thrown forwards (1: fully), drawn out
	static readonly Curve back = new Curve(0, 0, 0.075f, 1, 0.095f, 1, 0.19f, 0), grasp = new Curve(0.085f, 0, 0.2f, 1, 0.27f, 1.16f, 0.34f, 0.9f, 0.53f, -0.2f, 0.68f, 0.1f, 0.82f, 0);
	static readonly Curve crownBack = new Curve(0, 0, 0.075f, 0.9f, 0.16f, 1.05f, 0.235f, 0), crownOver = new Curve(0.17f, 0, 0.27f, 1, 0.33f, 0.85f, 0.43f, 0.55f, 0.59f, -0.25f, 0.71f, 0.12f, 0.82f, 0);
	static readonly Curve crownDrawn = new Curve(0, 1, 0.08f, 0.95f, 0.15f, 1.4f, 0.22f, 1.3f, 0.3f, 1.4f, 0.44f, 1.1f, 0.58f, 0.9f, 0.7f, 1.04f, 0.82f, 1),
		drawn = new Curve(0, 1, 0.08f, 0.85f, 0.2f, 1.22f, 0.27f, 1.38f, 0.42f, 1.1f, 0.56f, 0.9f, 0.7f, 1.04f, 0.82f, 1);

	static readonly string[] ember = { "ember1", "ember2", "ember3", "ember4" };

	/// One link of a tongue and the turns that bring it to where it points when pressed back and when thrown forwards.
	struct Link { public string Name; public float BackPitch, BackRoll, OnPitch, OnRoll; }
	static readonly Link[][] tongues = All();

	static Link[][] All() {
		var l = new Link[15][];
		for (int k = 0; k < 9; k++) {
			float turn = 64 + k * 29, side = k < 4 ? 1 : k > 4 ? -1 : 0, rise = k % 2 * 35 - 40; int n = k < 4 ? k : 8 - k;
			float[] back = { side * 0.8f, k % 2 == 0 ? -0.3f : 0.15f, -0.6f, side * 0.35f, k % 2 == 0 ? -0.15f : 0.35f, -1 };
			float[] on = n == 0 ? new[] { side * 0.85f, -0.6f, 0.4f, side * -0.05f, -0.22f, 1 } : n == 1 ? new[] { side * 0.9f, 0.6f, 0.3f, side * 0.42f, 0.6f, 0.75f }
				: n == 2 ? new[] { side * 0.95f, -0.35f, 0.15f, side * 0.45f, -0.1f, 0.9f } : n == 3 ? new[] { side * 0.7f, 0.75f, 0.05f, side * 0.35f, 0.65f, 0.7f } : new[] { 0, -0.4f, -0.9f, 0, 0.1f, -1f };
			l[k] = Aim("flame" + (k + 1), 2, turn, rise, back, on);
		}
		for (int k = 0; k < 5; k++) { float x = Sculptor.Sin(k * 72 + 36); l[9 + k] = Aim("crown" + (k + 1), 3, k * 72 + 36, 50, new[] { x * 0.55f, 0.75f, -0.5f, x * 0.45f, 0.5f, -0.8f, x * 0.3f, 0.2f, -1 }, new[] { x * 0.5f, 0.85f, 0.35f, x * 0.5f, 0.55f, 0.75f, x * 0.3f, 0.15f, 1 }); }
		l[14] = Aim("top", 3, 180, 80, new[] { 0, 0.75f, -0.6f, 0, 0.5f, -0.9f, 0, 0.25f, -1f }, new[] { 0, 0.9f, 0.3f, 0, 0.6f, 0.8f, 0, 0.2f, 1f });
		return l;
	}
	/// turn, rise: how the tongue stands on the ball, as in ElementalBody. back, on: the directions (x y z) that its links shall have.
	static Link[] Aim(string name, int n, float turn, float rise, float[] back, float[] on) {
		var l = new Link[n]; float c = Sculptor.Cos(rise), oy = Sculptor.Sin(rise);
		for (int pass = 0; pass < 2; pass++) {
			Affine was = Affine.One, now = Affine.One; var d = pass == 0 ? back : on;
			for (int k = 0; k < n; k++) {
				var rest = Affine.Turn(turn, (float)(Math.Atan2(c * (1 - k * 0.35f), oy + k * 0.75f) * 180 / Math.PI), 0);
				now = now * (was.Inverse() * rest); was = rest;
				float x = d[k * 3], y = d[k * 3 + 1], z = d[k * 3 + 2], f = 1 / (float)Math.Sqrt(x * x + y * y + z * z); x *= f; y *= f; z *= f;
				float vx = now.A * x + now.D * y + now.G * z, vy = now.B * x + now.E * y + now.H * z, vz = now.C * x + now.F * y + now.I * z;
				float roll = (float)(Math.Asin(Math.Max(-1, Math.Min(1, vx))) * 180 / Math.PI), pitch = (float)(Math.Atan2(vz, vy) * 180 / Math.PI);
				now = now * Affine.Turn(0, pitch, roll);
				l[k].Name = k == 0 ? name : name + (k == 1 ? "b" : "c");
				if (pass == 0) { l[k].BackPitch = pitch; l[k].BackRoll = roll; } else { l[k].OnPitch = pitch; l[k].OnRoll = roll; }
			}
		}
		return l;
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 20, free = 1 - rule.At(t);
		ref var b = ref p["ball"];
		b.Yaw *= free; b.Pitch *= free; b.Roll *= free; // it looks at its victim, whatever the idle was about to do
		b.Move(0, high.At(t), ahead.At(t)); b.Turn(lean.At(t) * 0.7f, bow.At(t), lean.At(t));
		float g = big.At(t), long1 = lengthy.At(t), slim = 1 / (float)Math.Sqrt(long1); b.Size(g * slim, g * slim, g * long1);
		p["lids"].Show *= t < 0.04f || t > 0.6f ? free : 0;

		if (t > 0.03f && t < 0.58f) p["hot"].Show = heat.At(t);
		if (t > 0.1f && t < 0.44f) { ref var m = ref p["maw"]; m.Show = 1; m.Size(0.8f + 0.4f * Math.Min(1, mouth.At(t)), mouth.At(t), 1); }
		if (t > 0.155f && t < 0.33f) {
			ref var j = ref p["jet"]; float w = jetThick.At(t) * (1 + 0.15f * Wave.Flicker(time, 4, 3));
			j.Show = 1; j.Size(w, w, Math.Max(0.02f, jet.At(t)) * 0.9f);
		}
		if (t > 0.165f && t < 0.3f) { // the white-hot head of the jet
			ref var o = ref p["orb"]; float a = (t - 0.165f) / 0.135f;
			o.Show = Math.Min(1, a * 4) * (1 - a * a) * 0.9f; o.Size(0.5f, 0.5f, 1.3f); o.Move(0, 0, 4.2f * Math.Min(1, a * 3.5f));
		}

		for (int k = 0; k < 15; k++) {
			bool crown = k >= 9; var l = tongues[k];
			float late = crown ? (k - 9) * 0.618f % 1 * 0.03f : k < 4 ? 0.012f + k * 0.004f : (8 - k) * 0.004f;
			for (int n = 0; n < l.Length; n++) {
				float u = t - late - n * (t < Hit ? 0.004f : Math.Min(0.022f, 0.004f + (t - Hit) * 0.3f));
				float away = (crown ? crownBack : back).At(u), on = (crown ? crownOver : grasp).At(u), still = 1 - 0.65f * Math.Min(1, Math.Abs(away) + Math.Abs(on));
				ref var j = ref p[l[n].Name];
				j.Pitch *= still; j.Roll *= still;
				j.Turn(0, l[n].BackPitch * away + l[n].OnPitch * on, l[n].BackRoll * away + l[n].OnRoll * on);
				float s = (crown ? crownDrawn : drawn).At(u); if (n == 0) s = 1 + (s - 1) * 0.4f;
				j.Size(1, s, 1);
			}
		}

		// the idle's embers go out; these fly out of the mouth, slow down and sink or rise
		for (int k = 0; k < 4; k++) {
			ref var e = ref p[ember[k]];
			float a = (t - 0.175f - k * 0.018f) / (0.36f + k * 0.03f);
			if (a <= 0 || a >= 1) { e.Show *= t < 0.1f ? 1 - t * 10 : t > 0.7f ? (t - 0.7f) * 5 : 0; continue; }
			float o = a * (2 - a), x = k % 2 == 0 ? 1 : -1;
			e.X = x * (1.2f + o * (4.5f + k * 0.8f)); e.Y = -2 + o * (k < 2 ? 4.5f : -1.5f) + a * a * 1.5f; e.Z = 13 + o * (4.5f - k);
			e.Yaw = a * 260 + k * 50; e.Pitch = a * 190; e.Roll = 45; e.SX = e.SY = e.SZ = 1;
			e.Show = Math.Min(1, a * 8) * (1 - a * a) * 0.75f;
		}
	}
}
}
