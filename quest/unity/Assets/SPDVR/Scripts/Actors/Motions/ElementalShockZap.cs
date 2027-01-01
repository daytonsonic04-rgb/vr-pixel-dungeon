// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: the same three white-hot frames (0.2 s) as the blow, small, swollen, then largest with the mouth open; but from afar, and the shot leaves at
/// once: a ray of light that is at the victim in the same instant and blinds.
///
/// Here, 0.7 s. Unlike the blow it does not lunge: it hangs where it is and lets go.
/// 0-0.03 s: a wince: the ball shrinks and the bolts are drawn in, as far as there is time for it.
/// 0.03-0.08 s: all six bolts snap forwards and meet in one point before the face, like the ribs of a closed umbrella; a star lights up there, and from it
/// the fork of lightning stands straight ahead, link by link, complete at the hit. The ball is white-hot.
/// To 0.19 s: it glares. The ball swells, its mouth opens, the recoil pushes it back a little and it trembles; bolts and fork flip their zigzag, arcs stand
/// round it like a crown and jump on twice. Sparks burst from the star.
/// 0.19 s: cut off. Everything goes out in one instant: the ball is cool, drops, its eyes fall shut, all the bolts hang down. One last
/// little arc runs over it.
/// 0.33-0.65 s: one bolt after the other springs out again, a little too far, left and right in turn, and each gives the ball a jerk to the other side;
/// with the second the eyes open to slits, with the fourth it is awake.
sealed class ElementalShockZap : Motion {
	public ElementalShockZap() { Length = 0.7f; Hit = 0.08f; Calm = 0; Frames = new[] { 4, 5, 6, 0 }; Fps = 15; }

	const float Dark = 0.19f, FocusY = -0.5f, FocusZ = 9.5f;
	// two points close together: a snap
	static readonly Curve
		back = new Curve(0, 0, 0.03f, -0.5f, 0.07f, 0.9f, 0.1f, -0.9f, 0.18f, -1.3f, 0.25f, -0.4f, 0.4f, 0, 0.7f, 0),
		height = new Curve(0, 0, 0.03f, -0.3f, 0.07f, 0.4f, Dark, 0.6f, 0.265f, -1.6f, 0.3f, -1.1f, 0.34f, -1.3f, 0.45f, -0.9f, 0.57f, 0.5f, 0.65f, -0.1f, 0.7f, 0),
		bow = new Curve(0, 0, 0.03f, 5, 0.07f, -3, Dark, -5, 0.265f, 15, 0.33f, 12, 0.46f, 5, 0.58f, -4, 0.66f, 1, 0.7f, 0),
		lean = new Curve(0.17f, 0, 0.27f, 9, 0.33f, 7, 0.355f, -6, 0.385f, -4, 0.405f, 6, 0.43f, 4, 0.45f, -6, 0.475f, -3, 0.495f, 4, 0.55f, -2.5f, 0.6f, 1, 0.66f, 0),
		size = new Curve(0, 1, 0.03f, 0.86f, 0.08f, 1.08f, 0.18f, 1.14f, 0.23f, 0.93f, 0.33f, 0.92f, 0.56f, 1.04f, 0.68f, 1),
		stretch = new Curve(0, 1, 0.03f, 0.95f, 0.075f, 1.08f, 0.12f, 1, Dark, 1, 0.225f, 1.1f, 0.265f, 0.88f, 0.32f, 1.02f, 0.38f, 1),
		mouth = new Curve(0.05f, 0.35f, 0.12f, 0.7f, 0.18f, 1.15f),
		tremble = new Curve(0.05f, 0, 0.085f, 0.45f, 0.18f, 0.55f, Dark, 0),
		snap = new Curve(0.006f, 0, 0.03f, 0.34f, 0.055f, 0.7f, 0.08f, 1, Dark - 0.006f, 1, 0.275f, 0),
		tuck = new Curve(0, 1, 0.028f, 0.6f, 0.078f, 1, Dark - 0.006f, 1, 0.235f, 0.5f, 0.29f, 1),
		limp = new Curve(Dark, 0, 0.275f, 1),
		pop = new Curve(0, 1, 0.055f, 1.45f, 0.09f, 1.3f, 0.13f, 1),
		spring = new Curve(0, 1, 0.06f, -0.25f, 0.095f, 0.08f, 0.13f, 0);

	static readonly string[] bolt = { "bolt1", "bolt2", "bolt3", "bolt4", "bolt5", "bolt6" }, boltB = { "bolt1b", "bolt2b", "bolt3b", "bolt4b", "bolt5b", "bolt6b" },
		boltC = { "bolt1c", "bolt2c", "bolt3c", "bolt4c", "bolt5c", "bolt6c" }, arc = { "arc1", "arc2", "arc3", "arc4", "arc5", "arc6", "arc7", "arc8" },
		spark = { "spark1", "spark2", "spark3", "spark4" };
	// where the bolts point: as the model builds them, and limp; in degrees, pitch > 0 down
	static readonly float[] yaw0 = { 90, -90, 90, -90, 145, -145 }, pitch0 = { -34, -16, 16, 34, -15, -15 }, roll0 = { 0, 35, 70, 105, 0, 0 },
		yawLimp = { 108, -98, 92, -106, 160, -148 }, pitchLimp = { 66, 72, 76, 70, 62, 68 };
	// where the foot of each stands on the ball when it strikes
	static readonly float[] footX = { 4.1f, -4.2f, 2.9f, -2.6f, 1, -0.8f }, footY = { -0.5f, -0.9f, -3, -3.3f, 4, 4.1f }, footZ = { 1.6f, 1.3f, 1.5f, 1.2f, 1.2f, 1.5f };
	static readonly float[] early = { 0.001f, 0.003f, 0.004f, 0, 0.002f, 0.005f }, wake = { 0.33f, 0.43f, 0.475f, 0.38f, 0.57f, 0.525f };
	// worked out from these: how far the foot slides, where the bolt then points (ahead and outwards, clear of the face), and for its last link, which
	// stretches from the kink to the point where all meet, turn and length; twice, for both sides of the zigzag
	static readonly float[] slideX = new float[6], slideY = new float[6], slideZ = new float[6], yawSnap = new float[6], pitchSnap = new float[6];
	static readonly float[] tipYaw = new float[12], tipPitch = new float[12], tipRoll = new float[12], tipFar = new float[12];
	const float Thin = 0.5f;
	const float Deg = (float)(180 / Math.PI);

	static ElementalShockZap() {
		for (int i = 0; i < 6; i++) {
			var a = Affine.Turn(yaw0[i], pitch0[i], roll0[i]); const float root = 3.74f;
			slideX[i] = footX[i] - a.C * root; slideY[i] = footY[i] - a.F * root; slideZ[i] = footZ[i] - a.I * root;
			float x = footX[i] * 0.1f, y = footY[i] * 0.1f, l = (float)Math.Sqrt(x * x + y * y + 1);
			yawSnap[i] = (float)Math.Atan2(x, 1) * Deg; pitchSnap[i] = -(float)Math.Asin(y / l) * Deg;
			for (int side = 0; side < 2; side++) {
				var b = Affine.Turn(yawSnap[i], pitchSnap[i], roll0[i] + side * 180); float flip = i % 2 == 0 ? 1 : -1; int k = i * 2 + side;
				float ex = FocusX(footX[i], b.B, b.C, flip), ey = FocusY - footY[i] + 1.2f * flip * b.E - 2.4f * b.F, ez = FocusZ - footZ[i] + 1.2f * flip * b.H - 2.4f * b.I;
				float dx = b.A * ex + b.D * ey + b.G * ez, dy = b.B * ex + b.E * ey + b.H * ez, dz = b.C * ex + b.F * ey + b.I * ez; // in the axes of the bolt
				float vy = 2.2f * Thin * flip, vz = (float)Math.Sqrt(Math.Max(1, dx * dx + dy * dy + dz * dz - vy * vy));
				var c = Affine.Between(0, vy, vz, dx, dy, dz);
				tipYaw[k] = (float)Math.Atan2(c.C, c.I) * Deg; tipPitch[k] = (float)Math.Asin(Math.Max(-1, Math.Min(1, -c.F))) * Deg; tipRoll[k] = (float)Math.Atan2(-c.D, c.E) * Deg; tipFar[k] = vz / 2.2f;
			}
		}
	}

	static float FocusX(float foot, float up, float ahead, float flip) => -foot + 1.2f * flip * up - 2.4f * ahead;
	static bool In(float t, float from, float to) => t >= from && t < to;
	/// 0..1, another for every n and which.
	static float Any(int n, int which) {
		unchecked {
			uint h = (uint)n * 374761393u + (uint)which * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
			return (h & 0xffff) / 65535f;
		}
	}

	public override void Pose(Poser p, float t) {
		float time = p.Time + p.Seed * 50, shake = tremble.At(t), side = p.Seed < 0.5f ? 1 : -1, big = size.At(t), slim = stretch.At(t);
		int shot = (int)((time - t) * 20 + 0.5f), beat = t < 0.105f ? 0 : t < 0.15f ? 1 : 2; // shot: another for every shot; beat: the lightning strikes anew
		bool lit = In(t, 0.05f, Dark);

		ref var ball = ref p["ball"];
		ball.Move(Wave.Flicker(time, 6.1f, 1) * shake - side * lean.At(t) * 0.1f, height.At(t) + Wave.Flicker(time, 6.7f, 2) * shake, back.At(t) + Wave.Flicker(time, 5.7f, 3) * shake * 0.5f);
		ball.Turn(Wave.Flicker(time, 5.3f, 4) * shake * 4 + side * lean.At(t) * 0.5f, bow.At(t) + Wave.Flicker(time, 5.5f, 6) * shake * 3, side * lean.At(t) + Wave.Flicker(time, 5.9f, 5) * shake * 9);
		float w = big / (float)Math.Sqrt(slim); ball.Size(w, big * slim, w);

		if (In(t, 0.02f, Dark)) {
			p["hot"].Show += 1;
			if (lit) { p["maw"].Show += 1; p["maw"].Size(0.75f + 0.25f * mouth.At(t), mouth.At(t), 1); }
		}
		if (In(t, 0.2f, 0.46f)) { // shut, then the upper half only: slits
			ref var lids = ref p["lids"]; lids.Show += 1;
			if (t < 0.385f) { lids.Size(0.94f, 0.55f, 1); lids.Move(0, 0.76f, -0.85f); } else { lids.Size(0.94f, 0.5f, 1); lids.Move(0, 0.85f, -0.95f); }
		}

		for (int i = 0; i < 6; i++) {
			float ts = t < Hit ? t + early[i] * Math.Min(1, t * 20) : t, s = snap.At(ts), l = t < wake[i] ? limp.At(t) : spring.At(t - wake[i]);
			float yaw = yaw0[i] + (yawSnap[i] - yaw0[i]) * s + (yawLimp[i] - yaw0[i]) * l, pitch = pitch0[i] + (pitchSnap[i] - pitch0[i]) * s + (pitchLimp[i] - pitch0[i]) * l;
			bool other = lit && beat > 0 && (beat + i & 1) == 0; int tip = i * 2 + (other ? 1 : 0);
			var axes = Affine.Turn(yaw0[i], pitch0[i], roll0[i]).Inverse();
			var m = axes * Affine.Turn(yaw, pitch, roll0[i]);
			ref var b = ref p[bolt[i]];
			b.Turn((float)Math.Atan2(m.C, m.I) * Deg, (float)Math.Asin(Math.Max(-1, Math.Min(1, -m.F))) * Deg, (float)Math.Atan2(-m.D, m.E) * Deg + (other ? 180 : 0));
			float hang = Math.Max(0, l), x = slideX[i] * s + yaw0[i] / Math.Abs(yaw0[i]) * 0.5f * hang, y = slideY[i] * s - (1.4f + pitch0[i] * -0.02f) * hang, z = slideZ[i] * s;
			b.Move(axes.A * x + axes.B * y + axes.C * z, axes.D * x + axes.E * y + axes.F * z, axes.G * x + axes.H * y + axes.I * z);
			b.Size(1 - 0.25f * s, 1 - 0.25f * s, tuck.At(t) * (1 - 0.25f * hang) * (t < wake[i] ? 1 : pop.At(t - wake[i])));
			float sway = l > 0 && t < wake[i] ? Wave.Free(t - Dark, 7, i * 0.13f) * 12 * Math.Max(0, 1 - (t - Dark) / 0.17f) : 0; // the last swing of what hangs
			ref var c = ref p[boltC[i]];
			c.Turn(sway + tipYaw[tip] * s, 24 * hang + sway + tipPitch[tip] * s, tipRoll[tip] * s);
			c.Size(1 - (1 - Thin) * s, 1 - (1 - Thin) * s, 1 + (tipFar[tip] - 1) * s);
		}

		// the point where all meet, and the fork from there
		if (lit) {
			int n = (int)(t * 60);
			ref var star = ref p["orb"];
			star.Show += 1; star.Move(0, FocusY + 1.5f, FocusZ - 6.5f); star.Size((beat == 0 ? 0.95f : 0.7f) + 0.25f * Any(n, shot)); star.Roll += beat * 45 + 20 * Any(n, shot + 1);
			if (t >= 0.057f) {
				ref var fork = ref p["fork"];
				fork.Show += 1; fork.Move(0, FocusY + 0.5f, FocusZ - 3.5f); fork.Roll += beat * 130 + 25 * Any(n, 7);
				float thick = beat == 0 ? 0.95f : beat == 1 ? 0.7f : 0.85f; fork.Size(thick, thick, beat == 1 ? 0.7f : 0.85f);
				if (t >= 0.065f) p["forkb"].Show += 1;
				if (t >= 0.072f) p["forkc"].Show += 1;
				p["forkb"].Turn(0, 10 * (Any(n, 90) - 0.5f)); p["forkc"].Turn(14 * (Any(n, 91) - 0.5f), 14 * (Any(n, 92) - 0.5f));
			}
		}

		// arcs: a crown round the ball, elsewhere with every beat; at the end a last one that runs over it in the dark
		if (In(t, 0.068f, 0.098f) || In(t, 0.108f, 0.14f) || In(t, 0.15f, Dark)) for (int i = 0; i < 8; i++) {
			if (beat < 2 && i % 2 == beat) continue;
			float round = i * 45 + 22 + 30 * (Any(beat, shot + i) - 0.5f), wide = 92 + 26 * (Any(beat, shot + i + 20) - 0.5f);
			float dx = Sculptor.Cos(round) * Sculptor.Sin(wide), dy = Sculptor.Sin(round) * Sculptor.Sin(wide), dz = Sculptor.Cos(wide);
			ref var a = ref p[arc[i]];
			a.Show += 1; a.Size(0.55f, 0.9f, 0.8f + 0.3f * Any(beat, shot + i + 40));
			a.Turn((float)Math.Atan2(dx, dz) * Deg, -(float)Math.Asin(dy) * Deg, ((int)(t * 40) & 1) * 180 + i * 40);
		}
		else if (In(t, 0.27f, 0.315f)) {
			int k = (int)((t - 0.27f) * 45); ref var a = ref p["arc2"];
			a.Show += 0.75f; a.Size(0.9f, 1.3f, 0.8f); a.Turn(side * (100 - k * 30), -50 - k * 8, k * 180);
		}

		// sparks burst from the star and fall
		for (int i = 0; i < 4; i++) {
			float k = (t - 0.075f - i * 0.018f) / 0.36f; if (k <= 0 || k >= 1) continue;
			float round = i * 90 + 25 + 50 * Any(i, shot), out_ = 7.5f * (1 - (1 - k) * (1 - k));
			ref var s = ref p[spark[i]];
			s.Show += k < 0.6f ? 1.1f : 1.1f * (1 - k) / 0.4f;
			s.Move(Sculptor.Cos(round) * out_, FocusY + Sculptor.Sin(round) * out_ - 9 * k * k, FocusZ + 2.5f * k);
			s.Turn(Sculptor.Cos(round) * 90, -Sculptor.Sin(round) * 70 + 80 * k);
		}
	}
}
}
