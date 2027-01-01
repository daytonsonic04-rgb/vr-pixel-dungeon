// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: turns white-hot and small, swells, then is at its largest with the mouth wide open (0.2 s), and the blow lands. What happens then is the
/// effect of a cursed wand.
/// Here: Squashes flat like a disc and winds itself up to one side, everything drawn in; then it unwinds forwards, white-hot, swelling, the mouth torn
/// open, and everything it is made of comes at once: the flames of the crown whip over its head, the two collar flames and the two bolts close in from the
/// sides like claws, all icicles swing up from below and stab, blue shards shoot out of the face in a fan, yellow arcs flash between them, embers fly.
/// It cannot stop: it hops on into a whole somersault, flames and icicles trailing, lands squashed, and swings back wobbling in two directions, each time
/// spitting a shard, an arc, an ember to another side, until its usual madness has it again. Flames, icicles and bolts never rest: that is the idle's.
sealed class ElementalChaosAttack : Motion {
	public ElementalChaosAttack() { Length = 1.0f; Hit = 0.2f; Calm = 1; Frames = new[] { 18, 19, 20, 14 }; Fps = 15; }

	// the ball
	static readonly Curve ahead = new Curve(0, 0, 0.09f, -2.6f, 0.195f, 5.4f, 0.215f, 5.4f, 0.27f, 3.9f, 0.4f, 1, 0.58f, -1.2f, 0.76f, 0.5f, 1, 0);
	static readonly Curve high = new Curve(0, 0, 0.09f, -1.9f, 0.16f, 0.4f, 0.215f, -0.2f, 0.38f, 3.4f, 0.55f, -1.3f, 0.68f, 0.8f, 0.83f, -0.2f, 1, 0);
	static readonly Curve aside = new Curve(0, 0, 0.09f, 0.8f, 0.2f, 0, 0.3f, 0.3f, 0.58f, 1.9f, 0.75f, -1.3f, 0.9f, 0.4f, 1, 0);
	static readonly Curve twist = new Curve(0, 0, 0.085f, 52, 0.1f, 50, 0.2f, 14, 0.25f, 8, 0.42f, -4, 0.6f, -20, 0.77f, 14, 0.9f, -4, 1, 0);
	static readonly Curve tilt = new Curve(0, 0, 0.09f, 15, 0.2f, -12, 0.25f, -15, 0.42f, 8, 0.6f, 24, 0.77f, -18, 0.9f, 6, 1, 0);
	static readonly Curve bow = new Curve(0, 0, 0.09f, -8, 0.15f, 10, 0.2f, -3, 0.235f, -3, 0.58f, 376, 0.72f, 353, 0.86f, 362, 1, 360);
	static readonly Curve big = new Curve(0, 1, 0.09f, 0.86f, 0.14f, 0.98f, 0.2f, 1.22f, 0.24f, 1.24f, 0.38f, 1, 0.6f, 0.98f, 1, 1);
	static readonly Curve tall = new Curve(0, 1, 0.085f, 0.6f, 0.1f, 0.62f, 0.15f, 0.95f, 0.2f, 1.02f, 0.38f, 1.06f, 0.55f, 0.74f, 0.67f, 1.16f, 0.8f, 0.94f, 0.9f, 1.03f, 1, 1);
	static readonly Curve deep = new Curve(0, 1, 0.09f, 0.95f, 0.15f, 1.22f, 0.2f, 1.02f, 0.25f, 0.95f, 0.4f, 1, 1, 1);
	static readonly Curve heat = new Curve(0, 0.8f, 0.05f, 0.9f, 0.08f, 1, 0.5f, 1, 0.62f, 0.86f, 0.66f, 0.8f);
	static readonly Curve mouth = new Curve(0.09f, 0.2f, 0.15f, 0.6f, 0.2f, 1.25f, 0.25f, 1.3f, 0.4f, 0.8f, 0.54f, 1.05f, 0.64f, 0.15f);
	/// How much the attack rules over the idle's tossing about; how much of the idle's own spitting is let out.
	static readonly Curve rule = new Curve(0, 0, 0.08f, 1, 0.66f, 1, 1, 0), spit = new Curve(0, 1, 0.07f, 0, 0.78f, 0, 1, 1);

	// what hangs on it: trailing (1: fully), thrown forwards (1: fully)
	static readonly Curve back = new Curve(0, 0, 0.07f, 0.6f, 0.15f, 0, 0.22f, 0, 0.38f, 0.8f, 0.48f, 0.7f, 0.6f, -0.15f, 0.72f, 0.2f, 0.84f, 0);
	static readonly Curve over = new Curve(0.065f, 0, 0.1f, 0.25f, 0.19f, 1, 0.215f, 1, 0.33f, 0, 0.5f, 0, 0.6f, 0.4f, 0.73f, -0.12f, 0.86f, 0.05f, 1, 0);
	static readonly Curve drawn = new Curve(0, 1, 0.08f, 0.7f, 0.195f, 1.3f, 0.215f, 1.3f, 0.34f, 0.85f, 0.55f, 0.85f, 0.66f, 1.25f, 0.8f, 0.95f, 1, 1);
	static readonly Curve stab = new Curve(0, 0, 0.08f, 26, 0.2f, -66, 0.25f, -68, 0.46f, -42, 0.62f, 26, 0.76f, -14, 0.88f, 5, 1, 0);
	static readonly Curve spike = new Curve(0, 1, 0.08f, 0.5f, 0.2f, 1.8f, 0.25f, 1.85f, 0.4f, 1, 0.55f, 0.8f, 0.65f, 1.4f, 0.8f, 0.95f, 1, 1);
	static readonly Curve claw = new Curve(0, 0, 0.08f, -0.6f, 0.19f, 1, 0.25f, 1.05f, 0.42f, -0.35f, 0.6f, 0.3f, 0.75f, -0.1f, 1, 0);
	static readonly Curve reach = new Curve(0, 1, 0.08f, 0.5f, 0.19f, 1.4f, 0.26f, 1.4f, 0.42f, 0.8f, 0.6f, 1.35f, 0.78f, 0.9f, 1, 1);

	static readonly string[] icicle = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" }, ember = { "ember1", "ember2" }, shard = { "shard1", "shard2", "shard3" }, arc = { "arc1", "arc2", "arc3" };

	/// A part and the turns that bring it to where it points when it trails and when it is thrown forwards.
	struct Link { public string Name; public float BackA, BackB, OnA, OnB; }
	static readonly Link[][] tongues = Tongues();
	static readonly Link[] bolts = { Side("bolt1", 90, 0, -0.9f, 0.3f, 0.65f, 0.5f, 1), Side("bolt2", -90, 35, -0.95f, -0.05f, 0.7f, 0.1f, 1) };

	static Link[][] Tongues() {
		var l = new Link[7][];
		for (int k = 0; k < 5; k++) {
			float x = Sculptor.Sin(k * 72 + 36);
			l[k] = Aim("crown" + (k + 1), k * 72 + 36, 50, new[] { x * 0.6f, 0.6f, -0.6f, x * 0.5f, 0.25f, -0.9f, x * 0.3f, 0.05f, -1 }, new[] { x * 0.7f, 0.85f, 0.35f, x * 0.7f, 0.5f, 0.75f, x * 0.35f, 0.1f, 1 });
		}
		for (int k = 3; k < 6; k += 2) {
			float side = k == 3 ? 1 : -1, low = k == 3 ? 0.3f : -0.2f;
			l[k == 3 ? 5 : 6] = Aim("flame" + (k + 1), 64 + k * 29, k % 2 * 35 - 40, new[] { side * 0.5f, 0.1f, -0.9f, side * 0.3f, 0.3f, -1, side * 0.1f, 0.5f, -1 }, new[] { side, low, -0.25f, side * 0.9f, low, 0.7f, side * 0.1f, low * 0.5f, 1 });
		}
		return l;
	}
	/// turn, rise: how the tongue stands on the ball, as in ElementalBody. back, on: the directions (x y z) that its three links shall have.
	static Link[] Aim(string name, float turn, float rise, float[] back, float[] on) {
		var l = new Link[3]; float c = Sculptor.Cos(rise), oy = Sculptor.Sin(rise);
		for (int pass = 0; pass < 2; pass++) {
			Affine was = Affine.One, now = Affine.One; var d = pass == 0 ? back : on;
			for (int k = 0; k < 3; k++) {
				var rest = Affine.Turn(turn, (float)(Math.Atan2(c * (1 - k * 0.35f), oy + k * 0.75f) * 180 / Math.PI), 0);
				now = now * (was.Inverse() * rest); was = rest;
				Into(now, d[k * 3], d[k * 3 + 1], d[k * 3 + 2], out float x, out float y, out float z);
				float roll = Arc(x), pitch = (float)(Math.Atan2(z, y) * 180 / Math.PI);
				now = now * Affine.Turn(0, pitch, roll);
				l[k].Name = k == 0 ? name : name + (k == 1 ? "b" : "c");
				if (pass == 0) { l[k].BackA = pitch; l[k].BackB = roll; } else { l[k].OnA = pitch; l[k].OnB = roll; }
			}
		}
		return l;
	}
	/// The same for a bolt, which runs along z: A is yaw, B pitch. Its trailing is just the other way.
	static Link Side(string name, float yaw, float roll, float bx, float by, float x, float y, float z) {
		if (yaw > 0) bx = -bx;
		else x = -x;
		var rest = Affine.Turn(yaw, 0, roll); var l = new Link { Name = name };
		Into(rest, bx, by, -0.5f, out float a, out float b, out float c); l.BackA = (float)(Math.Atan2(a, c) * 180 / Math.PI); l.BackB = -Arc(b);
		Into(rest, x, y, z, out a, out b, out c); l.OnA = (float)(Math.Atan2(a, c) * 180 / Math.PI); l.OnB = -Arc(b);
		return l;
	}
	static void Into(in Affine m, float x, float y, float z, out float a, out float b, out float c) {
		float f = 1 / (float)Math.Sqrt(x * x + y * y + z * z); x *= f; y *= f; z *= f;
		a = m.A * x + m.D * y + m.G * z; b = m.B * x + m.E * y + m.H * z; c = m.C * x + m.F * y + m.I * z;
	}
	static float Arc(float sine) => (float)(Math.Asin(Math.Max(-1, Math.Min(1, sine))) * 180 / Math.PI);
	static float Mix(float a, float b, float f) => a + (b - a) * f;
	/// 0..1, another for every n.
	static float Any(int n) { unchecked { uint h = (uint)n * 374761393u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; } }

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, r = rule.At(t), free = 1 - r, own = spit.At(t);
		ref var b = ref p["ball"];
		b.X *= free; b.Y *= free; b.Z *= free; b.Yaw *= free; b.Pitch *= free; b.Roll *= free; // it looks at its victim, wherever the idle was about to throw it
		b.SX = Mix(b.SX, 1, r); b.SY = Mix(b.SY, 1, r); b.SZ = Mix(b.SZ, 1, r);
		b.Move(aside.At(t), high.At(t), ahead.At(t)); b.Turn(twist.At(t), bow.At(t), tilt.At(t));
		float g = big.At(t), y = tall.At(t), z = deep.At(t); b.Size(g / (float)Math.Sqrt(y * z), g * y, g * z);

		if (t > 0.03f && t < 0.64f) p["hot"].Show = heat.At(t);
		if (t > 0.09f && t < 0.63f) { ref var m = ref p["maw"]; float o = mouth.At(t); m.Show = 1; m.Size(0.8f + 0.4f * Math.Min(1, o), o, 1); }

		for (int k = 0; k < 7; k++) {
			float late = k * 0.618f % 1 * 0.02f;
			for (int n = 0; n < 3; n++) {
				float u = t - late * (t < Hit ? 0.5f : 1.5f) - n * (t < Hit ? 0.004f : Math.Min(0.03f, 0.004f + (t - Hit) * 0.3f));
				float away = back.At(u), on = over.At(u), still = 1 - 0.65f * Math.Min(1, Math.Abs(away) + Math.Abs(on));
				ref var l = ref tongues[k][n]; ref var j = ref p[l.Name];
				j.Pitch *= still; j.Roll *= still;
				j.Turn(0, l.BackA * away + l.OnA * on, l.BackB * away + l.OnB * on);
				float s = drawn.At(u); j.Size(1, n == 0 ? 1 + (s - 1) * 0.5f : s, 1);
			}
		}

		for (int k = 0; k < 7; k++) {
			float late = (k * 3 % 7) * 0.004f, u = t - (t < Hit ? late * 0.4f : late * 2), a = k * 60 + 30, s = spike.At(u), on = Math.Max(0, s - 1);
			ref var i = ref p[icicle[k]];
			i.Pitch *= 1 - 0.7f * r; i.Roll *= 1 - 0.7f * r; i.SY = Mix(i.SY, 1, 0.7f * r);
			i.Turn(0, stab.At(u) + (k == 6 ? 0 : Sculptor.Cos(a) * 10 * on), k == 6 ? 0 : -Sculptor.Sin(a) * 30 * on); i.Size(1, s, 1);
		}

		for (int k = 0; k < 2; k++) {
			float u = t - k * 0.012f, c = claw.At(u), still = 1 - 0.7f * Math.Min(1, Math.Abs(c));
			ref var l = ref bolts[k]; ref var j = ref p[l.Name];
			j.Yaw *= still; j.Pitch *= still;
			j.Turn(c > 0 ? l.OnA * c : -l.BackA * c, c > 0 ? l.OnB * c : -l.BackB * c); j.Size(1, 1, reach.At(u));
		}

		for (int k = 0; k < 3; k++) { p[shard[k]].Show *= own; p[arc[k]].Show *= own; }
		for (int k = 0; k < 2; k++) p[ember[k]].Show *= own;

		// all at once, in a fan around the face
		Shard(p, t, 0, 0.125f, 0.3f, 50, -22); Shard(p, t, 1, 0.14f, 0.32f, -46, -14); Shard(p, t, 2, 0.15f, 0.31f, 8, -58);
		Flash(p, t, time, 0, 0.145f, 0.27f, -34, -50); Flash(p, t, time, 1, 0.16f, 0.3f, 56, 14); Flash(p, t, time, 2, 0.175f, 0.31f, -56, 24);
		Ember(p, t, 0, 0.16f, 0.46f, 8, 13, 8, 13, 15, 15); Ember(p, t, 1, 0.175f, 0.5f, -4, 5, 11, -9, 8, 16.5f);
		// and on the way back to one side after the other
		Shard(p, t, 0, 0.5f, 0.7f, 82, -25); Shard(p, t, 1, 0.6f, 0.82f, -78, -38); Shard(p, t, 2, 0.4f, 0.6f, 150, -20);
		Flash(p, t, time, 0, 0.38f, 0.47f, 75, 10); Flash(p, t, time, 1, 0.53f, 0.63f, -80, -12); Flash(p, t, time, 2, 0.68f, 0.78f, 84, -32);
		Ember(p, t, 0, 0.52f, 0.84f, 4, 10, 1, 11, 13, 4); Ember(p, t, 1, 0.64f, 0.95f, -4, 9, 1, -11, 14, 3);
	}

	/// An ice spike that stabs out of the ball between these moments, and shrinks back into it.
	static void Shard(Poser p, float t, int k, float from, float to, float yaw, float pitch) {
		float a = (t - from) / (to - from); if (a <= 0 || a >= 1) return;
		float far = a < 0.35f ? -4 + 5.5f * a / 0.35f : a < 0.65f ? 1.5f : 1.5f - 6 * (a - 0.65f) / 0.35f, flat = Sculptor.Cos(pitch) * far;
		ref var s = ref p[shard[k]]; s = new Joint { SX = 1, SY = 1, SZ = 1, Show = 1 };
		s.Move(Sculptor.Sin(yaw) * flat, -Sculptor.Sin(pitch) * far, Sculptor.Cos(yaw) * flat); s.Turn(yaw, pitch, a * 120);
	}
	/// A bolt that stands for a moment and is another one 24 times a second.
	static void Flash(Poser p, float t, float time, int k, float from, float to, float yaw, float pitch) {
		if (t <= from || t >= to) return;
		int q = (int)(time * 24) * 8 + k * 2;
		ref var s = ref p[arc[k]]; s = new Joint { SX = 1.15f, SY = 1.15f, SZ = 0.95f + 0.3f * Any(q), Show = 1 };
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
