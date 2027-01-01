// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: hovers, 0.4 s round: up a pixel, hang, down to a pixel below the start and up again; the wings shimmer in every frame, the legs hang.
/// Here, 3.2 s round: the big fly hangs in the air in soft uneven bobs (up, hang, down, hang, four times, never twice the same) and drifts about a pixel to
/// the sides and to and fro, leaning into each drift. Wings: 9 whole strokes a second from 44 degrees up to 12 below level, the outer halves bending late,
/// folded back a little on the way up; the body trembles with them. The abdomen pumps and follows the bobs late; the six legs dangle behind every move, front,
/// middle and back one after the other, shins after thighs. The head jerks to one side, waits, jerks to the other.
/// Its own act, 1.6-2.7 s: it steadies, rears a little, bows its head, brings both front feet together under it and rubs them four times, the proboscis dabbing at them;
/// then the legs drop, swing out too far and dangle again.
/// The four small ones are each busy in their own way, in 2-3 px round their own place: 1 flies rounds, fast and slow by turns; 2 flies a lying eight;
/// 3 small quick rounds the other way; 4 darts from spot to spot and hangs there. They look and bank where they go, legs and abdomen trailing.
sealed class SwarmIdle : Motion {
	public SwarmIdle() { Length = 3.2f; Frames = new[] { 0, 1, 2, 3, 4, 5 }; Fps = 15; }

	static readonly Curve
		look = new Curve(0, 0, 0.3f, 0, 0.38f, 15, 0.8f, 14, 0.87f, -4, 1.02f, -4, 1.1f, -15, 1.5f, -14, 1.6f, 0, 2.72f, 0, 2.8f, 9, 3.05f, 9, 3.14f, 0, 3.2f, 0),
		cock = new Curve(0, 0, 0.3f, 0, 0.4f, 7, 0.8f, 7, 0.88f, 0, 1.02f, 0, 1.12f, -8, 1.5f, -8, 1.62f, 0, 3.2f, 0),
		nod = new Curve(0, 0, 0.3f, 0, 0.38f, -5, 0.8f, -4, 0.9f, 2, 1.1f, -3, 1.5f, -3, 1.72f, 13, 2.5f, 12, 2.66f, -6, 2.82f, 0, 3.2f, 0),
		// the front legs: 0 hanging, 1 together under the head; then they fall back past their place
		gather = new Curve(0, 0, 1.55f, 0, 1.62f, -0.12f, 1.82f, 1, 2.5f, 1, 2.68f, -0.32f, 2.84f, 0.12f, 3, 0, 3.2f, 0),
		rub = new Curve(0, 0, 1.78f, 0, 1.88f, 1, 2.42f, 1, 2.52f, 0, 3.2f, 0),
		// the fourth one's spots
		spotX = new Curve(0, 0, 0.3f, 0.1f, 0.46f, -2.4f, 0.95f, -2.2f, 1.12f, 0.6f, 1.6f, 0.4f, 1.8f, 1, 2.3f, 0.7f, 2.46f, -1.2f, 2.85f, -1, 3.05f, 0, 3.2f, 0),
		spotY = new Curve(0, 0, 0.3f, -0.2f, 0.46f, 1.5f, 0.95f, 1.2f, 1.12f, 2.2f, 1.6f, 1.8f, 1.8f, -1.3f, 2.3f, -1.5f, 2.46f, -0.4f, 2.85f, -0.7f, 3.05f, 0, 3.2f, 0),
		spotZ = new Curve(0, 0, 0.3f, 0, 0.46f, -0.8f, 0.95f, -0.7f, 1.12f, -2.2f, 1.6f, -2, 1.8f, -0.4f, 2.3f, -0.5f, 2.46f, 1, 2.85f, 0.9f, 3.05f, 0, 3.2f, 0);

	static float Sin(float a) => (float)Math.Sin(a * 2 * Math.PI);
	static float Cos(float a) => (float)Math.Cos(a * 2 * Math.PI);
	/// Into the loop.
	float In(float t) { t %= Length; return t < 0 ? t + Length : t; }

	/// Where the big fly is, from its place.
	void Hover(float t, out float x, out float y, out float z) {
		float u = In(t) / Length, still = 1 - 0.5f * gather.At(In(t)), s = Sin(u * 4 + 0.04f * Sin(u * 2));
		y = (s * (1.3f - 0.3f * s * s) * 0.85f + 0.3f * Sin(u * 7 + 0.3f)) * still + 0.4f * Sin(u + 0.1f);
		x = 1.0f * Sin(u * 2 + 0.1f) + 0.5f * Sin(u * 3 + 0.55f);
		z = 0.7f * Sin(u + 0.6f) + 0.55f * Sin(u * 3 + 0.2f);
	}
	/// How fast it goes, px a second.
	void Speed(float t, out float x, out float y, out float z) {
		const float d = 0.03f;
		Hover(t - d, out float ax, out float ay, out float az); Hover(t + d, out x, out y, out z);
		x = (x - ax) / (2 * d); y = (y - ay) / (2 * d); z = (z - az) / (2 * d);
	}
	/// Where a small one is, from its place.
	void Roam(int n, float t, out float x, out float y, out float z) {
		t = In(t); float u = t / Length, a;
		switch (n) {
			case 1: a = 2 * u + 0.07f * Sin(u * 4); x = 2.3f * Sin(a) - 1.2f; y = 1.3f * Sin(a + 0.15f) + 0.5f * Sin(u * 5) + 0.8f; z = 2.2f * Cos(a) + 0.8f; break;
			case 2: a = u + 0.05f * Sin(u * 3 + 0.2f); x = 2.5f * Sin(a) + 2.3f; y = 1.4f * Sin(a * 2 + 0.1f) - 0.9f * Sin(a) + 2; z = 1.5f * Sin(a * 2) - 2.8f; break;
			case 3: // makes room while the big one rubs its feet, so that one sees it
				a = -3 * u + 0.05f * Sin(u * 3); x = 1.7f * Sin(a) + 1.8f - 1.1f * Cos(u - 0.15f); y = 0.9f * Cos(a + 0.1f) + 0.4f * Sin(u * 2) + 0.2f; z = 1.7f * Cos(a) + 1.1f * Cos(u - 0.15f) + 0.5f; break;
			default: x = spotX.At(t) - 1.7f; y = spotY.At(t) + 0.3f * Sin(u * 6); z = spotZ.At(t) - 1.2f; break;
		}
	}

	public override void Pose(Poser p, float t) {
		float together = gather.At(t), chafe = rub.At(t) * Cos((t - 1.84f) * 6.4f);
		// ---- the big one
		Hover(t, out float x, out float y, out float z); Speed(t, out float vx, out float vy, out float vz);
		float beat = t / Length * 29;
		ref var fly = ref p["fly"];
		fly.Move(x, y - 0.12f * Cos(beat), z);
		fly.Turn(vx * 0.9f, vz * 1.3f - vy * 0.35f - together * 7, vx * 1.3f);
		Wing(p, "wingR", "tipR", beat, 28, 28); Wing(p, "wingL", "tipL", beat - 0.02f, 28, 28);

		p["wingR"].Pitch += together * 5; p["wingL"].Pitch += together * 5; // upright, though it rears

		p["head"].Turn(look.At(t), nod.At(t) - vz * 0.6f, cock.At(t) - vx * 0.7f);
		float dab = rub.At(t) * (0.5f + 0.5f * Sin((t - 1.84f) * 3.2f));
		ref var snout = ref p["snout"]; snout.Turn(0, dab * 14 + Wave.Of(t, Length, 5, 0.3f) * 4); snout.Y -= dab * 0.5f;

		Speed(t - 0.11f, out float lx, out float ly, out float lz);
		p["abdomen"].Turn(lx * 1.0f, Wave.Of(t, Length, 5) * 4 - ly * 1.1f - lz * 0.7f);

		float hang = 1 - Math.Max(0, Math.Min(1, together));
		Dangle(p, "legRF", "shinRF", t - 0.05f, 1, -1, hang); Dangle(p, "legLF", "shinLF", t - 0.07f, -1, -1, hang);
		Dangle(p, "legRM", "shinRM", t - 0.10f, 1, -0.2f, 1); Dangle(p, "legLM", "shinLM", t - 0.08f, -1, 0.2f, 1);
		Dangle(p, "legRB", "shinRB", t - 0.13f, 1, 1, 1); Dangle(p, "legLB", "shinLB", t - 0.15f, -1, 1, 1);
		Rub(p, "legRF", "shinRF", together, chafe); Rub(p, "legLF", "shinLF", gather.At(In(t - 0.03f)), -chafe);

		// ---- the small ones: whole strokes per loop, then the middle and the swing of the wings, from how each was built
		Small(p, 1, "fly1", "abdomen1", "head1", "legs1", "wingR1", "wingL1", t, 30, 4, 27);
		Small(p, 2, "fly2", "abdomen2", "head2", "legs2", "wingR2", "wingL2", t, 32, 20, 27);
		Small(p, 3, "fly3", "abdomen3", "head3", "legs3", "wingR3", "wingL3", t, 28, -28, 27);
		Small(p, 4, "fly4", "abdomen4", "head4", "legs4", "wingR4", "wingL4", t, 31, 4, 27);
	}

	static void Wing(Poser p, string wing, string tip, float beat, float middle, float swing) {
		p[wing].Turn(6 - 6 * Sin(beat), 0, middle - swing * Cos(beat));
		if (tip != null) p[tip].Roll -= 11 * Sin(beat - 0.06f);
	}

	/// A loose leg hangs behind: against the drift, spread when the fly sinks, drawn together when it rises. side: 1 right; end: -1 front, 1 back.
	void Dangle(Poser p, string leg, string shin, float t, float side, float end, float f) {
		Speed(t, out float x, out float y, out float z); Speed(t - 0.07f, out float x2, out float y2, out float z2);
		p[leg].Turn(0, (z * 1.8f - y * end * 0.9f) * f, (y * 1.5f + x * side * 1.5f) * f);
		p[shin].Turn(0, (z2 * 2.4f - y2 * end * 1.2f) * f, (y2 * 1.9f + x2 * side * 2) * f);
	}

	/// A front leg with its foot before the proboscis; slide -1..1: along the other one, out and in.
	static void Rub(Poser p, string leg, string shin, float f, float slide) {
		p[leg].Turn((-16 - 10 * slide) * f, (-14.5f - 2 * slide) * f, (33 + 6.5f * slide) * f);
		p[shin].Turn((-10 + 9 * slide) * f, (-20 - 1.5f * slide) * f, (15 - 25 * slide) * f);
	}

	void Small(Poser p, int n, string fly, string abdomen, string head, string legs, string right, string left, float t, int strokes, float middle, float swing) {
		const float d = 0.03f;
		Roam(n, t, out float x, out float y, out float z); Roam(n, t - d, out float ax, out float ay, out float az); Roam(n, t + d, out float bx, out float by, out float bz);
		float vx = (bx - ax) / (2 * d), vy = (by - ay) / (2 * d), vz = (bz - az) / (2 * d);
		Roam(n, t - 0.12f, out ax, out ay, out az); Roam(n, t - 0.06f, out bx, out by, out bz);
		float ly = (by - ay) / 0.06f, lz = (bz - az) / 0.06f;
		ref var j = ref p[fly];
		j.Move(x, y, z); j.Turn(Soft(vx * 4, 40), Soft(vz * 1.6f - vy * 1.2f, 20), Soft(vx * 2.2f, 24));
		float beat = t / Length * strokes + n * 0.27f;
		Wing(p, right, null, beat, middle, swing); Wing(p, left, null, beat, middle, swing);
		p[legs].Turn(0, Soft(lz * 2.6f + ly * 1.2f, 32)); p[abdomen].Turn(0, Soft(-ly * 1.6f - lz, 18) + Wave.Of(t, Length, 4 + n, n * 0.3f) * 4);
		p[head].Turn(Soft(vx * 2, 14), 0);
	}
	/// Never more than most, without a corner.
	static float Soft(float v, float most) => v / (1 + Math.Abs(v) / most);
}
}
