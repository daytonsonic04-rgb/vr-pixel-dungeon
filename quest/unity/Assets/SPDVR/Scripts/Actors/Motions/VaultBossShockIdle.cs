// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// A ball of nerves. It hovers in small jerks, low, high, low, as in the original, turns this way and that in starts, and trembles all the time.
/// Once a round it ducks, then giggles: three quick bounces, each smaller, with narrowed eyes and the head tilted to one side; then it pops upright again.
/// The lightning never stops (p.Time): the long bolts at its sides leap to a new zigzag nine times a second, hold, leap again, link after link, one side
/// high while the other is low, and they change over at different moments. The short ones behind shrink into the body and shoot out again at another
/// height. Two discharges at a time flash over its skin and crawl on a little, clear of the face; sparks burst out of it, fall and go out; the lightning
/// on its back switches to its other form now and then.
sealed class VaultBossShockIdle : Motion {
	public VaultBossShockIdle() { Length = 2.4f; Frames = new[] { 0, 1, 2, 3 }; Fps = 10; }

	static readonly string[] boltR = { "boltR", "boltR1", "boltR2", "boltR3" }, boltL = { "boltL", "boltL1", "boltL2", "boltL3" },
		backR = { "backR", "backR1", "backR2" }, backL = { "backL", "backL1", "backL2" },
		arc = { "arc0", "arc1", "arc2", "arc3", "arc4", "arc5" }, spark = { "spark0", "spark1", "spark2", "spark3", "spark4", "spark5" };

	// quick moves with rests between them
	static readonly Curve height = new Curve(0, 0.3f, 0.16f, 0.3f, 0.22f, 1.7f, 0.40f, 1.6f, 0.46f, 0.2f, 0.62f, 0.4f, 0.68f, 1.9f, 0.86f, 1.7f, 0.94f, 0.3f, 1.08f, -0.4f, 1.16f, -0.5f,
		1.27f, 3.2f, 1.38f, -0.3f, 1.48f, 2.7f, 1.58f, -0.1f, 1.67f, 2.1f, 1.76f, 0.3f, 1.98f, 0.5f, 2.06f, 1.8f, 2.22f, 1.6f, 2.3f, 0.3f, 2.4f, 0.3f);
	static readonly Curve tall = new Curve(0, 1, 0.9f, 1, 1.1f, 0.92f, 1.17f, 0.91f, 1.24f, 1.08f, 1.38f, 0.92f, 1.46f, 1.06f, 1.58f, 0.93f, 1.66f, 1.05f, 1.77f, 0.96f, 1.9f, 1, 2.4f, 1);
	static readonly Curve yaw = new Curve(0, -5, 0.3f, -5, 0.37f, 9, 0.66f, 8, 0.74f, -7, 1.05f, -6, 1.3f, 10, 1.85f, 9, 1.98f, -6, 2.4f, -5);
	static readonly Curve tilt = new Curve(0, -3, 0.2f, -3, 0.27f, 3, 0.6f, 2, 0.67f, -4, 1.0f, -3, 1.27f, 15, 1.4f, 11, 1.5f, 16, 1.6f, 12, 1.7f, 16, 1.88f, 14, 2.0f, -6, 2.14f, -2, 2.4f, -3);
	static readonly Curve nod = new Curve(0, 0, 0.9f, 0, 1.12f, 8, 1.27f, -7, 1.38f, 3, 1.48f, -6, 1.58f, 2, 1.67f, -5, 1.8f, 0, 2.4f, 0);
	static readonly Curve squint = new Curve(0, 0, 1.06f, 0, 1.18f, 1, 1.84f, 1, 1.94f, 0, 2.4f, 0);

	/// 0..1, another number for every n and which.
	static float Any(int n, int which) {
		unchecked { uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; }
	}
	static int Count(float x, out float part) { int n = (int)Math.Floor(x); part = x - n; return n; }
	static float Ease(float x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
	/// -1..1: leaps to another value, holds it, leaps on. leap: how much of each beat the leap takes.
	static float Leap(float beats, int which, float leap = 0.5f) {
		int n = Count(beats, out float u); float a = Any(n - 1, which), b = Any(n, which);
		return (a + (b - a) * Math.Min(1, u / leap)) * 2 - 1;
	}
	/// -1 or 1, by turns.
	static float Swap(float beats, float leap) { int n = Count(beats, out float u); float to = (n & 1) == 0 ? 1 : -1; return to * (2 * Math.Min(1, u / leap) - 1); }

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 37, laugh = squint.At(t);

		ref var ball = ref p["ball"];
		ball.Move(Wave.Free(time, 13.3f) * 0.14f + Leap(time * 5, 90) * 0.3f, height.At(t) + Wave.Free(time, 17.1f, 0.3f) * 0.14f, 0);
		ball.Turn(yaw.At(t) + Wave.Free(time, 11.9f, 0.6f) * 0.7f, nod.At(t), tilt.At(t) + Wave.Free(time, 14.7f) * 0.7f);
		ball.Squash(tall.At(t));

		p["eyeR"].Size(1, 1 - laugh * 0.35f, 1); p["eyeL"].Size(1, 1 - laugh * 0.35f, 1);
		p["eyeR"].Move(0, -laugh * 0.7f, laugh * 0.9f); p["eyeL"].Move(0, -laugh * 0.7f, laugh * 0.9f); // the brows come down, the corners of the grin stay

		Side(p, boltR, time * 9, 0, Swap(time * 3.1f, 0.24f), laugh, -tilt.At(t) * 0.7f);
		Side(p, boltL, time * 8.6f + 0.45f, 20, -Swap(time * 3.1f - 0.22f, 0.24f), laugh, tilt.At(t) * 0.7f);
		Behind(p, backR, time * 3.3f, time * 9.4f + 0.2f, 40, 1, -tilt.At(t));
		Behind(p, backL, time * 2.9f + 0.55f, time * 8.8f + 0.7f, 60, -1, tilt.At(t));

		Flash(p, time * 7.1f, 0); Flash(p, time * 6.1f + 0.5f, 1);

		for (int i = 0; i < 6; i++) {
			int n = Count(time * (1.9f + i % 3 * 0.23f) + i * 0.381f, out float u); float a = Any(n, 100 + i), b = Any(n, 110 + i);
			ref var s = ref p[spark[i]];
			s.Show = Ease(u / 0.1f) * Ease((1 - u) / 0.45f);
			s.Move((a - 0.5f) * 9 * u + (i == 0 ? a < 0.5f ? -7 : 7 : i == 1 ? 3 : i == 5 ? -3 : 0), (b - 0.3f) * 9 * u - 9 * u * u + (b - 0.5f) * 6, -4 + 10 * (1 - (1 - u) * (1 - u)));
			s.Turn(0, 0, (a - 0.5f) * 500 * u);
		}

		int m = Count(time * 5.3f, out _);
		p["mark"].Show = Any(m, 120) < 0.45f ? 1 : 0; p["mark"].Size(1.015f);
	}

	/// A long bolt. high: 1 up, -1 down; level: against the tilt of the ball, or the lower one would reach the floor.
	static void Side(Poser p, string[] link, float beats, int which, float high, float laugh, float level) {
		ref var root = ref p[link[0]];
		root.Turn(Leap(beats, which) * 22, 0, -high * (high > 0 ? 30 : 10) + Leap(beats, which + 1) * 9 + level);
		root.Size(1.75f + Leap(beats, which + 2) * 0.25f + laugh * 0.15f, 1.05f, 1); // long and thin, as in the original
		for (int i = 1; i < 4; i++) {
			ref var l = ref p[link[i]]; float b = beats - i * 0.1f;
			l.Turn(0, i == 1 ? Leap(b, which + 3) * 60 : 0, Leap(b, which + 4 + i) * 30 - high * (high > 0 ? 5 : 0));
		}
	}

	/// A short bolt behind: gone for a moment, then out again at the other height. built: where it is at rest, 1 up, -1 down; level: as above.
	static void Behind(Poser p, string[] link, float turns, float beats, int which, int built, float level) {
		int n = Count(turns, out float u); float at = (n & 1) == 0 ? 1 : -1;
		float place = at * (2 * Ease(u / 0.3f) - 1), there = 1 - Ease((u - 0.84f) / 0.16f) * 0.9f - (1 - Ease((u - 0.1f) / 0.16f)) * 0.9f;
		float off = (place - built) * 0.5f; // 0 at its own height, else 1 or -1
		ref var root = ref p[link[0]];
		root.Move(0, off * 8, 0);
		root.Turn(Leap(beats, which) * 15, 0, -off * (built < 0 ? 65 : 45) + Leap(beats, which + 1) * 16 + level - (1 - place) * 8);
		float big = Math.Max(0.1f, there); root.Size(big * (1.45f + Leap(beats, which + 2) * 0.2f), big * 1.1f, big);
		for (int i = 1; i < 3; i++) p[link[i]].Turn(Leap(beats - i * 0.1f, which + 5 + i) * 25, 0, Leap(beats - i * 0.1f, which + 3 + i) * 35);
	}

	/// One discharge after another: each is there for one beat, flickers once and crawls on. Two rows of them, the even and the odd arcs.
	static void Flash(Poser p, float beats, int row) {
		int n = Count(beats, out float u), i = (n % 3 + 3) % 3 * 2 + row; float a = Any(n, 130 + row), b = Any(n, 140 + row), c = Any(n, 150 + row);
		ref var j = ref p[arc[i]];
		j.Show = 0.85f + 0.2f * Math.Min(1, Math.Min(u / 0.08f, (1 - u) / 0.1f));
		bool face = i == 0 || i == 5;
		// those in front lie across the forehead
		if (face) j.Turn((i == 0 ? 1 : -1) * (a * 20 - 20) + (b - 0.5f) * 30 * u, -56 - c * 12, 90 + (a - 0.5f) * 30);
		else j.Turn((i == 1 ? -14 : i == 4 ? 14 : 0) + (a - 0.5f) * 24 + (b - 0.5f) * 40 * u, (c - 0.5f) * 50, (a - 0.5f) * 120 + (c - 0.5f) * 40 * u);
	}
}
}
