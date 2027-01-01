// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the same three white-hot frames (0.2 s), but from afar, and the shot leaves at once: whatever a cursed wand does; it never misses.
/// Here: In a blink it winds itself up to one side, small, everything drawn in. At the hit it whips back to the front, white-hot, the mouth torn open, and
/// spits the orb of fire, ice and lightning straight ahead; in the same moment it bursts like a star: flames, icicles and bolts stand off it to all
/// sides, blue shards, yellow arcs and red embers shoot out between them. The shot throws it back, face up; then a second burst out of its flank throws it
/// sideways and sets it spinning: one whole whirl like a top, flat, leaning, the flames a wheel that trails behind the turn, the icicles a flying skirt,
/// arcs for spokes, embers flung off. While its back is turned it cools. It overshoots, all that hangs on it wraps on round the other way; dizzy,
/// its eyes shut, it lurches from side to side, hiccups one last shard and arc, opens its eyes, and its usual madness has it again.
/// It never leaves its place for the victim and never goes head over heels, unlike in the blow.
sealed class ElementalChaosZap : Motion {
	public ElementalChaosZap() { Length = 1.05f; Hit = 0.08f; Calm = 1; Frames = new[] { 18, 19, 20, 14 }; Fps = 15; }

	// the ball
	static readonly Curve aside = new Curve(0, 0, 0.045f, 0.6f, 0.08f, 0, 0.18f, 0.5f, 0.34f, -4.2f, 0.42f, -3.7f, 0.59f, 2.8f, 0.75f, -1.5f, 0.89f, 0.5f, 1, 0);
	static readonly Curve high = new Curve(0, 0, 0.045f, -1.2f, 0.08f, 0.2f, 0.17f, 1.6f, 0.25f, 0.6f, 0.41f, 3.2f, 0.6f, -1.3f, 0.72f, 1, 0.86f, -0.3f, 1, 0);
	static readonly Curve ahead = new Curve(0, 0, 0.045f, -1.8f, 0.082f, 3.4f, 0.17f, -4.4f, 0.24f, -4, 0.46f, -1.5f, 0.6f, 1, 0.78f, -0.4f, 1, 0);
	static readonly Curve turn = new Curve(0, 0, 0.045f, 30, 0.082f, 4, 0.12f, 2, 0.18f, -14, 0.55f, -382, 0.71f, -342, 0.87f, -369, 1, -360);
	static readonly Curve tilt = new Curve(0, 0, 0.045f, -8, 0.08f, 4, 0.17f, -8, 0.32f, 24, 0.47f, 12, 0.6f, -22, 0.75f, 17, 0.9f, -8, 1.03f, 0);
	static readonly Curve bow = new Curve(0, 0, 0.045f, -12, 0.082f, 8, 0.17f, -22, 0.3f, -4, 0.45f, 9, 0.62f, -7, 0.78f, 5, 0.92f, -2, 1, 0);
	static readonly Curve big = new Curve(0, 1, 0.045f, 0.84f, 0.082f, 1.05f, 0.13f, 1.24f, 0.19f, 1.2f, 0.34f, 1, 1, 1);
	static readonly Curve tall = new Curve(0, 1, 0.045f, 0.82f, 0.08f, 1, 0.2f, 1.03f, 0.36f, 0.8f, 0.48f, 0.84f, 0.63f, 1.2f, 0.76f, 0.91f, 0.89f, 1.04f, 1, 1);
	static readonly Curve mouth = new Curve(0.03f, 0.3f, 0.06f, 0.6f, 0.085f, 1.3f, 0.2f, 1.25f, 0.34f, 0.5f);
	/// How much the zap rules over the idle's tossing about; how much of the idle's own spitting is let out.
	static readonly Curve rule = new Curve(0, 0, 0.07f, 1, 0.75f, 1, 1.05f, 0), spit = new Curve(0, 1, 0.06f, 0, 0.82f, 0, 1.05f, 1);
	// the orb: how far from the ball's place at rest, how big, how drawn out
	static readonly Curve orbZ = new Curve(0, 5.6f, 0.05f, 5.2f, 0.07f, 6.6f, 0.13f, 14, 0.21f, 18.5f), orbSize = new Curve(0, 0, 0.05f, 1, 0.07f, 1.2f, 0.13f, 1.1f, 0.21f, 0), orbLong = new Curve(0.055f, 1, 0.1f, 1.4f, 0.21f, 1.6f);

	// what hangs on it: wound in, standing off like a star, trailing behind the whirl (1: fully), and how long it is
	static readonly Curve wound = new Curve(0, 0, 0.045f, 0.8f, 0.1f, 0, 1, 0);
	static readonly Curve star = new Curve(0.035f, 0, 0.12f, 1, 0.19f, 0.95f, 0.3f, 0, 0.58f, 0, 0.7f, 0.45f, 0.84f, -0.1f, 0.96f, 0);
	static readonly Curve wheel = new Curve(0.18f, 0, 0.31f, 1, 0.46f, 1, 0.62f, -0.5f, 0.77f, 0.25f, 0.9f, -0.08f, 1, 0);
	static readonly Curve drawn = new Curve(0, 1, 0.045f, 0.72f, 0.12f, 1.2f, 0.18f, 1.2f, 0.25f, 1.05f, 0.36f, 1.25f, 0.47f, 1.2f, 0.6f, 0.85f, 0.71f, 1.25f, 0.85f, 0.94f, 1, 1);

	static readonly string[] icicle = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" }, ember = { "ember1", "ember2" }, shard = { "shard1", "shard2", "shard3" }, arc = { "arc1", "arc2", "arc3" };

	/// A part and the turns (pitch and roll; of a bolt yaw and pitch) that bring it to where it points when wound in, in the star, and in the wheel.
	struct Link { public string Name; public float InA, InB, StarA, StarB, WheelA, WheelB; }
	static readonly Link[][] tongues = Tongues();
	static readonly Link[] bolts = { Side("bolt1", 90, 0), Side("bolt2", -90, 35) };

	static Link[][] Tongues() {
		var l = new Link[7][];
		for (int k = 0; k < 7; k++) {
			bool crown = k < 5; float a = crown ? k * 72 + 36 : k == 5 ? 151 : 209, x = Sculptor.Sin(a), z = Sculptor.Cos(a), up = crown ? 0.8f : k == 5 ? -0.25f : 0.2f, flat = crown ? 0.4f : 0;
			// the whirl goes with the front to -x: what trails behind it points along (z, -x)
			l[k] = Aim(crown ? "crown" + (k + 1) : k == 5 ? "flame4" : "flame6", a, crown ? 50 : -5,
				new[] { x + z * 0.5f, crown ? 1.2f : 0.5f, z - x * 0.5f, x * 0.4f + z * 0.7f, crown ? 0.9f : 0.4f, z * 0.4f - x * 0.7f, z * 0.6f - x * 0.4f, 0.5f, -x * 0.6f - z * 0.4f },
				new[] { x, up, z * 0.8f - 0.1f, x, up, z * 0.8f - 0.1f, x, up * 0.9f, z * 0.7f - 0.1f },
				new[] { x + z * 0.25f, flat + 0.15f, z - x * 0.25f, x + z * 0.8f, flat, z - x * 0.8f, x * 0.5f + z, flat * 0.6f, z * 0.5f - x });
		}
		return l;
	}
	/// about, rise: how the tongue stands on the ball, as in ElementalBody. The rest: the directions (x y z) that its three links shall have.
	static Link[] Aim(string name, float about, float rise, params float[][] to) {
		var l = new Link[3]; float c = Sculptor.Cos(rise), oy = Sculptor.Sin(rise);
		for (int pass = 0; pass < 3; pass++) {
			Affine was = Affine.One, now = Affine.One; var d = to[pass];
			for (int k = 0; k < 3; k++) {
				var rest = Affine.Turn(about, (float)(Math.Atan2(c * (1 - k * 0.35f), oy + k * 0.75f) * 180 / Math.PI), 0);
				now = now * (was.Inverse() * rest); was = rest;
				Into(now, d[k * 3], d[k * 3 + 1], d[k * 3 + 2], out float x, out float y, out float z);
				float roll = Arcsine(x), pitch = (float)(Math.Atan2(z, y) * 180 / Math.PI);
				now = now * Affine.Turn(0, pitch, roll);
				l[k].Name = k == 0 ? name : name + (k == 1 ? "b" : "c");
				if (pass == 0) { l[k].InA = pitch; l[k].InB = roll; } else if (pass == 1) { l[k].StarA = pitch; l[k].StarB = roll; } else { l[k].WheelA = pitch; l[k].WheelB = roll; }
			}
		}
		return l;
	}
	static Link Side(string name, float yaw, float roll) {
		float x = yaw > 0 ? 1 : -1; var rest = Affine.Turn(yaw, 0, roll); var l = new Link { Name = name };
		To(rest, x, -0.2f, 0.45f, out l.InA, out l.InB); To(rest, x, 0.45f * x + 0.15f, 0.25f, out l.StarA, out l.StarB); To(rest, x, 0.1f, -0.75f * x, out l.WheelA, out l.WheelB);
		return l;
	}
	static void To(in Affine rest, float x, float y, float z, out float yaw, out float pitch) {
		Into(rest, x, y, z, out float a, out float b, out float c); yaw = (float)(Math.Atan2(a, c) * 180 / Math.PI); pitch = -Arcsine(b);
	}
	static void Into(in Affine m, float x, float y, float z, out float a, out float b, out float c) {
		float f = 1 / (float)Math.Sqrt(x * x + y * y + z * z); x *= f; y *= f; z *= f;
		a = m.A * x + m.D * y + m.G * z; b = m.B * x + m.E * y + m.H * z; c = m.C * x + m.F * y + m.I * z;
	}
	static float Arcsine(float sine) => (float)(Math.Asin(Math.Max(-1, Math.Min(1, sine))) * 180 / Math.PI);
	static float Mix(float a, float b, float f) => a + (b - a) * f;
	/// 0..1, another for every n.
	static float Any(int n) { unchecked { uint h = (uint)n * 374761393u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; } }

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, r = rule.At(t), free = 1 - r, own = spit.At(t), yaw = turn.At(t);
		ref var b = ref p["ball"];
		b.X *= free; b.Y *= free; b.Z *= free; b.Yaw *= free; b.Pitch *= free; b.Roll *= free; // it aims, wherever the idle was about to throw it
		b.SX = Mix(b.SX, 1, r); b.SY = Mix(b.SY, 1, r); b.SZ = Mix(b.SZ, 1, r);
		b.Move(aside.At(t), high.At(t), ahead.At(t)); b.Turn(yaw, bow.At(t), tilt.At(t));
		b.Size(big.At(t)); b.Squash(tall.At(t));

		if (t > 0.02f && t < 0.5f && yaw > -165) { // it cools while nobody in front sees its face
			p["hot"].Show = 1;
			if (t > 0.03f) { ref var m = ref p["maw"]; float o = mouth.At(t); m.Show = 1; m.Size(0.8f + 0.4f * Math.Min(1, o), o, 1); }
		} else if (t > 0.2f && t < 0.7f) { ref var d = ref p["lids"]; d.Show = 1; d.Size(0.93f, 0.72f, 0.87f); d.Y += 0.15f; } // flat on the face, or they stand out like a visor

		if (t > 0 && t < 0.21f) { // it flies straight ahead, however the ball is thrown about: so back into the axes of the ball
			ref var o = ref p["orb"];
			var turned = Affine.Turn(b.Yaw, b.Pitch, b.Roll); float x = -b.X, y = -1.5f - b.Y, z = orbZ.At(t) - b.Z, s = Math.Max(0.01f, orbSize.At(t));
			o.Show = 1; o.X = (turned.A * x + turned.D * y + turned.G * z) / b.SX; o.Y = (turned.B * x + turned.E * y + turned.H * z) / b.SY + 1.5f; o.Z = (turned.C * x + turned.F * y + turned.I * z) / b.SZ - 6.5f;
			o.Yaw = -b.Yaw; o.Pitch = -b.Pitch; o.Roll = t * 1100; o.Size(s / b.SX, s / b.SY, s * orbLong.At(t) / b.SZ);
		}

		// later and later: in the wind-up there is no time to lag
		float slow = Math.Max(0, Math.Min(1, (t - 0.1f) / 0.25f));
		for (int k = 0; k < 7; k++) {
			float late = k * 0.618f % 1 * (0.006f + 0.03f * slow);
			for (int n = 0; n < 3; n++) {
				float u = t - late - n * (0.003f + 0.022f * slow), i = wound.At(u), s = star.At(u), w = wheel.At(u), still = 1 - 0.65f * Math.Min(1, Math.Abs(i) + Math.Abs(s) + Math.Abs(w));
				ref var l = ref tongues[k][n]; ref var j = ref p[l.Name];
				j.Pitch *= still; j.Roll *= still; j.SY = Mix(j.SY, 1, 0.6f * r);
				float flap = (Math.Abs(s) + Math.Abs(w)) * Wave.Free(t, 12, k * 0.37f - n * 0.2f) * (2 + n * 4);
				j.Turn(0, l.InA * i + l.StarA * s + l.WheelA * w + flap, l.InB * i + l.StarB * s + l.WheelB * w + flap * 0.5f);
				float y = drawn.At(u); j.Size(1, n == 0 ? 1 + (y - 1) * 0.5f : y, 1);
			}
		}

		for (int k = 0; k < 7; k++) {
			float u = t - (k * 3 % 7) * (0.001f + 0.006f * slow), a = k * 60 + 30, x = Sculptor.Sin(a), z = Sculptor.Cos(a), s = star.At(u), w = wheel.At(u);
			ref var i = ref p[icicle[k]];
			i.Pitch *= 1 - 0.7f * r; i.Roll *= 1 - 0.7f * r; i.SY = Mix(i.SY, 1, 0.7f * r);
			if (k == 6) i.Turn(0, w * 12, -w * 14); // the long one in the middle swings like a clapper
			else {
				float fan = s * 52 + Math.Max(0, w) * 50, trail = w * 38;
				i.Turn(0, -fan * z + trail * x, -fan * x - trail * z);
			}
			i.Size(1, 1 + (drawn.At(u) - 1) * (k == 6 ? 0.9f : 1.5f), 1);
		}

		for (int k = 0; k < 2; k++) {
			float u = t - k * 0.008f, i = wound.At(u), s = star.At(u), w = wheel.At(u), still = 1 - 0.7f * Math.Min(1, Math.Abs(i) + Math.Abs(s) + Math.Abs(w));
			ref var l = ref bolts[k]; ref var j = ref p[l.Name];
			j.Yaw *= still; j.Pitch *= still;
			j.Turn(l.InA * i + l.StarA * s + l.WheelA * w, l.InB * i + l.StarB * s + l.WheelB * w); j.Size(1, 1, drawn.At(u));
		}

		for (int k = 0; k < 3; k++) { p[shard[k]].Show *= own; p[arc[k]].Show *= own; }
		for (int k = 0; k < 2; k++) p[ember[k]].Show *= own;

		float v = p.Seed * 30; // not two of them burst alike
		// with the shot, to all sides
		Shard(p, t, 0, 0.07f, 0.26f, 68 + v, -28); Shard(p, t, 1, 0.08f, 0.24f, -60 - v, -42); Shard(p, t, 2, 0.085f, 0.28f, 170 + v, -62);
		Flash(p, t, time, 0, 0.075f, 0.17f, -72 + v, 16); Flash(p, t, time, 1, 0.085f, 0.19f, 84 + v, 28); Flash(p, t, time, 2, 0.095f, 0.2f, 20 - v, -66);
		Ember(p, t, 0, 0.08f, 0.36f, 5, 14, 0, 14, 20, -3); Ember(p, t, 1, 0.09f, 0.33f, -4, 6, 4, -14, 8, 8);
		// out of the flank: this throws it sideways and round
		Shard(p, t, 1, 0.245f, 0.42f, 115, -12); Flash(p, t, time, 0, 0.2f, 0.29f, 100, 6); Flash(p, t, time, 1, 0.21f, 0.3f, 128, -24);
		// the spokes of the whirl
		Flash(p, t, time, 2, 0.3f, 0.41f, -80, -8); Flash(p, t, time, 0, 0.34f, 0.45f, 60, -14); Flash(p, t, time, 1, 0.38f, 0.5f, 172, -6);
		Shard(p, t, 0, 0.33f, 0.52f, -125, -16);
		Ember(p, t, 0, 0.38f, 0.66f, 2, 12, 0, 14, 18, -7); Ember(p, t, 1, 0.43f, 0.74f, -6, 11, -3, -15, 13, 5);
		// a last hiccup
		Shard(p, t, 2, 0.64f, 0.85f, -72 - v, -30); Flash(p, t, time, 0, 0.68f, 0.77f, 78 + v, -28); Ember(p, t, 0, 0.7f, 0.97f, 3, 12, -1, 9, 20, -2);
	}

	/// An ice spike that stabs out of the ball between these moments, and shrinks back into it.
	static void Shard(Poser p, float t, int k, float from, float to, float yaw, float pitch) {
		float a = (t - from) / (to - from); if (a <= 0 || a >= 1) return;
		float far = a < 0.25f ? -4 + 6.5f * a / 0.25f : a < 0.6f ? 2.5f : 2.5f - 7 * (a - 0.6f) / 0.4f, flat = Sculptor.Cos(pitch) * far;
		ref var s = ref p[shard[k]]; s = new Joint { SX = 1, SY = 1, SZ = 1.1f, Show = 1 };
		s.Move(Sculptor.Sin(yaw) * flat, -Sculptor.Sin(pitch) * far, Sculptor.Cos(yaw) * flat); s.Turn(yaw, pitch, a * 120);
	}
	/// A bolt that stands for a moment and is another one 24 times a second.
	static void Flash(Poser p, float t, float time, int k, float from, float to, float yaw, float pitch) {
		if (t <= from || t >= to) return;
		int q = (int)(time * 24) * 8 + k * 2;
		ref var s = ref p[arc[k]]; s = new Joint { SX = 1.15f, SY = 1.15f, SZ = 1.05f + 0.3f * Any(q), Show = 1 };
		s.Turn(yaw + (Any(q + 1) - 0.5f) * 22, pitch + (Any(q + 101) - 0.5f) * 16, (q >> 3 & 1) * 180 + 60 * k);
	}
	/// A crumb of fire that flies from one place to the other, slows down and sinks.
	static void Ember(Poser p, float t, int k, float from, float to, float x, float y, float z, float x2, float y2, float z2) {
		float a = (t - from) / (to - from); if (a <= 0 || a >= 1) return;
		float o = a * (2 - a); ref var e = ref p[ember[k]]; e = new Joint { SX = 1, SY = 1, SZ = 1, Show = Math.Min(1, a * 8) * (1 - a * a) };
		float h = p.Rig.Bones[p.Rig.Find(ember[k])].Rest.Y;
		e.Move(Mix(x, x2, o), Mix(y, y2, o) - 3 * a * a - h, Mix(z, z2, o)); e.Turn(a * 300 + k * 50, a * 220, 45);
	}
}
}
