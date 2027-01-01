// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original, 0.3 s round, over and over: the ball hangs still with sleepy slits for eyes; only the glow round it changes: everything at once: flames
/// above, drips below, lightning left and right, on every side. A rainbow bursts out of it all the time.
///
/// Here, 2.4 s, by far the wildest of all: what is in the ball throws it about, and its face sleeps through it. It is flung to the right of who looks at it and tips over,
/// whipped across to the left, slams down flat and wide, shoots up long and thin with every flame tall and every icicle stabbing down, tumbles over
/// to both sides, cramps together, shuddering, and bursts open again. Flames, ice and bolts come late and whip on.
/// All the while: tongues lick at double speed, each in its own rhythm; icicles rattle, and now one, now another shoots down and springs back; the bolts
/// are suddenly different, flip and change length as the original's pixels do; red embers, blue spikes of ice and yellow arcs burst out on all sides,
/// each on an uneven clock of its own by p.Time, so that no round is like the one before. Nothing of it crosses the face, which never turns far away.
sealed class ElementalChaosIdle : Motion {
	public ElementalChaosIdle() { Glances = true; Length = 2.4f; Frames = new[] { 14, 15, 16 }; Fps = 10; }

	// the ball, thrown about: two points close together are a jolt
	static readonly Curve aside = new Curve(0, 0, 0.08f, -0.5f, 0.17f, 2.2f, 0.36f, 1.7f, 0.50f, -2.2f, 0.68f, -1.7f, 0.82f, 0, 1.36f, 0, 1.52f, 1.5f, 1.72f, -1.5f, 1.90f, 0, 2.4f, 0);
	static readonly Curve rise = new Curve(0, 0, 0.17f, 0.5f, 0.34f, -0.3f, 0.50f, 1.3f, 0.66f, 1.6f, 0.80f, -1.5f, 0.98f, -1.7f, 1.12f, 2.6f, 1.32f, 2.2f, 1.52f, 0.2f, 1.62f, 0.8f, 1.74f, 0, 2.06f, -0.6f, 2.16f, 1.1f, 2.28f, -0.2f, 2.4f, 0);
	static readonly Curve tilt = new Curve(0, 0, 0.08f, -5, 0.19f, 20, 0.37f, 14, 0.52f, -22, 0.70f, -15, 0.84f, 3, 1.1f, -3, 1.34f, 0, 1.54f, 24, 1.74f, -20, 1.92f, 4, 2.08f, 0, 2.4f, 0);
	static readonly Curve look = new Curve(0, 0, 0.20f, 14, 0.38f, 10, 0.54f, 4, 0.72f, 2, 0.90f, 0, 1.3f, 4, 1.56f, -2, 1.76f, 13, 1.95f, 0, 2.4f, 0);
	static readonly Curve nod = new Curve(0, 0, 0.30f, 4, 0.60f, -5, 0.82f, 9, 1.0f, 7, 1.13f, -11, 1.35f, -5, 1.60f, 5, 2.04f, 9, 2.16f, -8, 2.3f, 2, 2.4f, 0);
	static readonly Curve tall = new Curve(0, 1, 0.08f, 0.95f, 0.17f, 1.08f, 0.34f, 0.94f, 0.50f, 1.12f, 0.68f, 1.05f, 0.80f, 0.74f, 0.90f, 0.82f, 0.99f, 0.76f, 1.12f, 1.24f, 1.24f, 1.1f, 1.34f, 1.15f, 1.52f, 0.9f, 1.66f, 1.1f, 1.8f, 0.95f, 2.06f, 0.9f, 2.15f, 1.14f, 2.27f, 0.95f, 2.4f, 1);
	static readonly Curve whole = new Curve(0, 1, 1.85f, 1, 2.06f, 0.88f, 2.15f, 1.1f, 2.28f, 0.99f, 2.4f, 1);
	/// How far all that sticks out is drawn in (-1) or bursts out (1).
	static readonly Curve burst = new Curve(0, 0.15f, 0.17f, 0.3f, 0.40f, 0, 0.82f, -0.7f, 0.99f, -0.8f, 1.13f, 1, 1.32f, 0.8f, 1.55f, 0, 1.85f, -0.2f, 2.06f, -1, 2.16f, 1, 2.28f, 0.6f, 2.4f, 0.15f);
	static readonly Curve shudder = new Curve(0, 0, 1.8f, 0, 1.95f, 1, 2.1f, 1, 2.2f, 0, 2.4f, 0);
	/// One lick of a tongue: shoots up, hangs, ducks.
	static readonly Curve lick = new Curve(0, -1, 0.35f, 0.9f, 0.5f, 1, 1, -1);
	/// An icicle that shoots down and springs back.
	static readonly Curve stab = new Curve(0, 0, 0.06f, -0.25f, 0.13f, 1, 0.24f, 0.9f, 0.34f, -0.2f, 0.44f, 0.08f, 0.55f, 0);

	static readonly string[][] tongue = { Links("crown1"), Links("crown2"), Links("crown3"), Links("crown4"), Links("crown5"), Links("flame4"), Links("flame6") };
	static readonly string[] icicle = { "icicle1", "icicle2", "icicle3", "icicle4", "icicle5", "icicle6", "icicle7" }, ember = { "ember1", "ember2" }, shard = { "shard1", "shard2", "shard3" }, arc = { "arc1", "arc2", "arc3" };
	static readonly string[][] bolt = { Links("bolt1"), Links("bolt2") };
	static string[] Links(string s) => new[] { s, s + "b", s + "c" };

	/// 0..1, another for every n and which.
	static float Any(int n, int which) {
		unchecked {
			uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
			return (h & 0xffff) / 65535f;
		}
	}
	/// An uneven clock with about this many ticks per second: which tick it is; past: how much of it is over, 0..1.
	static int Tick(float time, float perSecond, int which, out float past) {
		double x = time * perSecond + which * 7.31 + 0.25 * Math.Sin(time * perSecond * 2.3 + which * 1.7);
		double n = Math.Floor(x); past = (float)(x - n); return (int)n;
	}
	float Ago(Curve c, float t, float late) { t -= late; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, sh = shudder.At(t), hum = 0.15f + 0.3f * sh;
		ref var ball = ref p["ball"];
		ball.Move(aside.At(t) + Wave.Flicker(time, 4.1f, 1) * hum, rise.At(t) + Wave.Flicker(time, 4.7f, 2) * hum, Wave.Of(t, Length, 2, 0.1f) * 0.6f + Wave.Flicker(time, 3.7f, 3) * hum);
		ball.Turn(look.At(t) + Wave.Flicker(time, 3.3f, 4) * (2 + 4 * sh), nod.At(t) + Wave.Flicker(time, 2.9f, 6) * 2, tilt.At(t) + Wave.Flicker(time, 3.9f, 5) * (2 + 4 * sh));
		ball.Squash(tall.At(t)); ball.Size(whole.At(t));

		for (int k = 0; k < 7; k++) Tongue(p, tongue[k], t, time, k);
		for (int k = 0; k < 7; k++) Icicle(p, t, time, k);
		for (int k = 0; k < 2; k++) Bolt(p, t, time, k);
		for (int k = 0; k < 2; k++) Ember(p, time, k, ball.X, ball.Y);
		for (int k = 0; k < 3; k++) { Shard(p, time, k); Arc(p, t, time, k); }
	}

	void Tongue(Poser p, string[] links, float t, float time, int which) {
		float own = which * 0.618f % 1, rate = 2.3f + own * 1.4f;
		bool front = which == 0 || which == 4, low = which > 4;
		for (int n = 0; n < 3; n++) {
			float late = 0.03f + own * 0.04f + n * 0.05f, then = time - n * 0.07f, u = then * rate + which * 0.37f; u -= (float)Math.Floor(u);
			float l = lick.At(u), b = Ago(burst, t, late);
			// what the air does to it while the ball is thrown about
			float drag = (Ago(aside, t, late) - Ago(aside, t, late + 0.07f)) * 7 + (Ago(tilt, t, late) - Ago(tilt, t, late + 0.07f)) * 0.5f, sink = (Ago(rise, t, late) - Ago(rise, t, late + 0.07f)) * 5;
			float sway = Wave.Flicker(then, 1.5f + own * 0.7f, which + 1) * (17 + n * 13) * (b > 0 ? 1 - 0.4f * b : 1) - Math.Max(-32, Math.Min(32, drag)) * (0.5f + n * 0.3f);
			float lean = Wave.Flicker(then, 1.4f + own * 0.6f, which + 31) * (9 + n * 9) - Math.Max(-22, Math.Min(22, sink)) * (0.5f + n * 0.2f) - Math.Max(0, -b) * 8 * (low ? 1 : -1);
			if (front) lean = Math.Min(lean, 8 - n * 3); // never over the face
			ref var j = ref p[links[n]];
			j.Turn(0, lean, sway);
			float thin = 1 - l * 0.08f;
			j.Size(thin, 1 + l * (0.16f + n * 0.12f) + b * (b > 0 ? 0.32f : 0.2f), thin);
		}
	}

	void Icicle(Poser p, float t, float time, int k) {
		int n = Tick(time, 1.1f + k * 0.13f, 50 + k, out float past);
		float s = Any(n, 500 + k) > 0.25f ? stab.At(past) : 0, b = Ago(burst, t, 0.02f + k % 3 * 0.03f), rattle = 6 + 6 * Math.Abs(b);
		float drag = (Ago(aside, t, 0.03f) - Ago(aside, t, 0.11f)) * 7, fan = k == 6 ? 0 : Math.Max(0, b) * 30 + Math.Max(0, s) * 14, a = k * 60 + 30; // bursting, they stand apart like the spikes of a mace
		ref var i = ref p[icicle[k]];
		i.Size(1 - s * 0.12f, 1 + Math.Max(s, 0.9f * Math.Max(0, b)) * (k == 6 ? 0.45f : 0.95f) + Math.Min(0, b) * 0.35f + Math.Min(0, s) * 0.5f, 1 - s * 0.12f);
		i.Turn(0, -fan * Sculptor.Cos(a) + Wave.Free(time, 9.7f + k * 0.9f, k * 0.41f) * rattle, -fan * Sculptor.Sin(a) + Wave.Free(time, 11.3f - k * 0.7f, k * 0.27f) * rattle + Math.Max(-25, Math.Min(25, drag)));
	}

	void Bolt(Poser p, float t, float time, int k) {
		int n = Tick(time, 9.1f - k * 1.3f, k, out _), w = k * 10;
		bool strong = ((Tick(time, 5.3f, 20, out _) + k) & 1) == 0;
		float b = burst.At(t), length = strong ? 1.02f + 0.33f * Any(n, w + 1) : 0.6f + 0.3f * Any(n, w + 1);
		length = b > 0 ? length + (1.25f - length) * b : length * (1 + 0.5f * b);
		float up = Any(n, w + 2) * 32 - 12, roll = k * 35;
		ref var j = ref p[bolt[k][0]];
		j.Turn(-up * Sculptor.Sin(roll), -up * Sculptor.Cos(roll), (n & 1) * 180); j.Size(1, 1, length);
		p[bolt[k][1]].Roll += (Any(n, w + 3) - 0.5f) * 36;
		p[bolt[k][2]].Turn((Any(n, w + 4) - 0.5f) * 30, (Any(n, w + 5) - 0.5f) * 30);
	}

	/// Out to all sides but the front.
	static void Aim(int n, int w, int k, out float yaw, out float pitch) { yaw = ((n + k & 1) == 0 ? 1 : -1) * (76 + 88 * Any(n, w)); pitch = -62 + 110 * Any(n, w + 1); }

	static void Ember(Poser p, float time, int k, float x, float y) {
		int n = Tick(time, 2.7f + k * 0.47f, 30 + k, out float a); Aim(n, 300 + k * 10, k, out float yaw, out float pitch);
		pitch = Math.Min(20, pitch); a /= 0.94f; if (a >= 1) return;
		float far = 3.5f + 9.5f * a * (2 - a), flat = Sculptor.Cos(pitch) * far;
		ref var e = ref p[ember[k]];
		e.Show += Math.Min(1, (1 - a) * 2.2f) * 0.9f;
		e.Move(Sculptor.Sin(yaw) * flat + x * (1 - a), -Sculptor.Sin(pitch) * far + 3.5f * a * a + y * (1 - a), Sculptor.Cos(yaw) * flat);
		e.Turn(a * 400, a * 300, 45);
	}

	static void Shard(Poser p, float time, int k) {
		int n = Tick(time, 1.9f + k * 0.29f, 40 + k, out float a); Aim(n, 400 + k * 10, k, out float yaw, out float pitch);
		a /= 0.8f; if (a >= 1) return;
		// stabs out of the ball, hangs, then flies off
		float far = a < 0.15f ? -3 + 3.5f * a / 0.15f : a < 0.4f ? 0.5f : 0.5f + 8 * (a - 0.4f) / 0.6f, flat = Sculptor.Cos(pitch) * far;
		ref var s = ref p[shard[k]];
		s.Show += a < 0.6f ? 1 : (1 - a) / 0.4f;
		s.Move(Sculptor.Sin(yaw) * flat, -Sculptor.Sin(pitch) * far, Sculptor.Cos(yaw) * flat);
		s.Turn(yaw, pitch, a * 200);
	}

	void Arc(Poser p, float t, float time, int k) {
		int n = Tick(time, 3.1f + k * 0.47f, 60 + k, out float a);
		if (a > 0.45f && burst.At(t) < 0.6f) return;
		Aim(n, 600 + k * 10, k, out float yaw, out float pitch);
		int q = (int)(time * 24) + k; // it writhes while it stands
		ref var s = ref p[arc[k]];
		s.Show += 0.95f + 0.25f * Any(q, 700 + k); s.Size(1.15f, 1.15f, 1 + 0.25f * Any(q, 710 + k));
		s.Turn(yaw + (Any(q, 720 + k) - 0.5f) * 14, pitch, (q & 1) * 180 + 90 * Any(n, 730 + k));
	}
}
}
