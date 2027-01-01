// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 0.2 s: jerks up 2, then 3 pixels with the foremost foot flung out in front, then plunges forwards and down for the last two frames; the bite lands at the end.
/// Here: 0-0.09 s the big fly jerks up and back, nose up, abdomen curled under, the foremost foot flung out level in front, the other front leg lifted wide and cocked,
/// the rest drawn in; the eyes stay on the victim.
/// 0.09-0.2 s it goes over the top and plunges: body, then head, then the front legs snap forwards and close round the victim, and at 0.2 s the proboscis stabs.
/// Middle and back legs and the abdomen stream out behind. The four small ones pull outwards first, then dart in from their four sides, the front two ahead.
/// 0.2-0.25 s it holds on, squashed, shaking its head, while the abdomen swings on. Then it lets go and bounces back on an arc, a little past its place,
/// the legs swinging forwards and hanging again, the abdomen last; the small ones scatter outwards and find their way home one after the other.
/// The wings beat on all the time: that is the idle's.
sealed class SwarmAttack : Motion {
	public SwarmAttack() { Length = 0.9f; Hit = 0.2f; Calm = 1; Frames = new[] { 6, 7, 8, 9 }; Fps = 20; }

	static readonly Curve
		// the big fly
		up = new Curve(0, 0, 0.1f, 3.2f, 0.2f, -0.8f, 0.24f, -1, 0.4f, 2.4f, 0.6f, -0.5f, 0.75f, 0.25f, 0.9f, 0),
		ahead = new Curve(0, 0, 0.08f, -2, 0.2f, 7.6f, 0.24f, 7.4f, 0.54f, -1.2f, 0.72f, 0.3f, 0.9f, 0),
		bow = new Curve(0, 0, 0.085f, -24, 0.165f, 21, 0.2f, 15, 0.24f, 13, 0.4f, -13, 0.6f, 5, 0.76f, -1.5f, 0.9f, 0),
		lean = new Curve(0, 0, 0.09f, -6, 0.2f, 5, 0.42f, -7, 0.63f, 3, 0.9f, 0),
		tall = new Curve(0, 1, 0.08f, 0.94f, 0.15f, 1.0f, 0.2f, 1, 0.225f, 0.87f, 0.3f, 1.05f, 0.42f, 1, 0.9f, 1),
		// head and proboscis
		look = new Curve(0, 0, 0.085f, 17, 0.16f, -8, 0.2f, -14, 0.25f, -10, 0.42f, 9, 0.62f, -4, 0.9f, 0),
		thrust = new Curve(0, 0, 0.09f, -0.3f, 0.19f, 0.8f, 0.25f, 0.7f, 0.36f, 0, 0.9f, 0),
		shake = new Curve(0, 0, 0.195f, 0, 0.215f, 9, 0.24f, -10, 0.265f, 7, 0.3f, -3, 0.34f, 0, 0.9f, 0),
		stab = new Curve(0, 0, 0.1f, -0.5f, 0.15f, -0.4f, 0.2f, 1.7f, 0.25f, 1.5f, 0.33f, 0, 0.9f, 0),
		aim = new Curve(0, 0, 0.1f, 14, 0.2f, -42, 0.25f, -38, 0.38f, 6, 0.5f, 0, 0.9f, 0),
		// abdomen: late
		tail = new Curve(0, 0, 0.1f, -26, 0.19f, 14, 0.27f, -24, 0.43f, -6, 0.56f, 12, 0.7f, -6, 0.82f, 2, 0.9f, 0),
		sway = new Curve(0, 0, 0.12f, 6, 0.25f, -7, 0.48f, 8, 0.68f, -4, 0.9f, 0),
		// front legs: thigh turned, swung forwards (-), spread (-); the shin from the knee; pushed out of the belly and stretched for the grab
		turnF = new Curve(0, 0, 0.1f, -3, 0.19f, -21, 0.25f, -16, 0.4f, -12, 0.9f, 0),
		thigh = new Curve(0, 0, 0.1f, -24, 0.14f, -26, 0.195f, -44, 0.25f, -42, 0.38f, -26, 0.54f, 14, 0.7f, -6, 0.9f, 0),
		spread = new Curve(0, 0, 0.1f, -44, 0.14f, -38, 0.2f, -14, 0.25f, -2, 0.36f, -18, 0.55f, 4, 0.9f, 0),
		shin = new Curve(0, 0, 0.1f, 8, 0.14f, 4, 0.2f, -40, 0.25f, -22, 0.4f, -24, 0.57f, 12, 0.73f, -6, 0.9f, 0),
		clasp = new Curve(0, 0, 0.1f, 14, 0.16f, -14, 0.2f, -4, 0.235f, 27, 0.28f, 22, 0.37f, -14, 0.55f, 5, 0.9f, 0),
		push = new Curve(0, 0, 0.1f, 0, 0.195f, 1.6f, 0.26f, 1.5f, 0.42f, 0, 0.9f, 0),
		// the foremost foot is flung out in front at once, as in the original, while the other one is still cocked
		fling = new Curve(0, 0, 0.02f, 0, 0.085f, 1, 0.13f, 0.8f, 0.19f, 0, 0.9f, 0),
		// the others: drawn in, streaming out behind, swinging through
		trail = new Curve(0, 0, 0.09f, -10, 0.2f, 40, 0.25f, 30, 0.42f, -30, 0.6f, 14, 0.76f, -5, 0.9f, 0),
		tuck = new Curve(0, 0, 0.09f, 26, 0.2f, -4, 0.3f, -8, 0.45f, 6, 0.9f, 0),
		// the small ones: how far out (-) or in, ahead, up; each reads them in its own time
		near = new Curve(0, 0, 0.08f, -1.6f, 0.2f, 2, 0.24f, 1.9f, 0.42f, -3.2f, 0.62f, 0.7f, 0.78f, 0, 0.9f, 0),
		dart = new Curve(0, 0, 0.08f, -1.8f, 0.19f, 7, 0.23f, 6.8f, 0.48f, -2, 0.66f, 0.6f, 0.8f, 0, 0.9f, 0),
		rise = new Curve(0, 0, 0.09f, 1.6f, 0.2f, 0, 0.35f, 2.4f, 0.55f, -0.5f, 0.72f, 0.4f, 0.82f, 0, 0.9f, 0),
		face = new Curve(0, 0, 0.1f, 0.7f, 0.18f, 1, 0.28f, 1, 0.46f, -0.8f, 0.68f, 0.25f, 0.82f, 0, 0.9f, 0),
		nose = new Curve(0, 0, 0.08f, -20, 0.18f, 22, 0.25f, 16, 0.4f, -18, 0.6f, 6, 0.78f, 0, 0.9f, 0);

	public override void Pose(Poser p, float t) {
		float side = p.Seed < 0.5f ? -1 : 1; // which front foot leads, and which way it leans
		float pitch = bow.At(t);
		ref var fly = ref p["fly"];
		fly.Move(side * lean.At(t) * -0.08f, up.At(t), ahead.At(t)); fly.Turn(0, pitch, side * lean.At(t)); fly.Squash(tall.At(t));
		p["head"].Turn(side * shake.At(t), look.At(t), side * shake.At(t) * 0.7f); p["head"].Z += thrust.At(t);
		ref var snout = ref p["snout"]; snout.Turn(0, aim.At(t)); snout.Y -= stab.At(t) * 0.7f; snout.Z += stab.At(t) * 0.6f; snout.SY *= 1 + Math.Max(0, stab.At(t)) * 0.35f;
		p["abdomen"].Turn(side * sway.At(t), tail.At(t));
		// the wings stay upright while the body bows, as in the original
		p["wingR"].Pitch -= pitch * 0.6f; p["wingL"].Pitch -= pitch * 0.6f;

		Front(p, side > 0 ? "legRF" : "legLF", side > 0 ? "shinRF" : "shinLF", t, fling.At(t));
		Front(p, side > 0 ? "legLF" : "legRF", side > 0 ? "shinLF" : "shinRF", Late(t, 0.008f), 0);
		Hind(p, "legRM", "shinRM", Late(t, 0.008f), 0.9f); Hind(p, "legLM", "shinLM", Late(t, 0.02f), 0.8f);
		Hind(p, "legRB", "shinRB", Late(t, 0.03f), 1.05f); Hind(p, "legLB", "shinLB", Late(t, 0.018f), 1.15f);

		// name, its time, where it is from the big one, heading at the victim minus its own at rest, where it scatters to
		Small(p, "fly1", "abdomen1", "head1", "legs1", t, -1.5f, 1.1f, 0.95f, 45, 0.9f);
		Small(p, "fly2", "abdomen2", "head2", "legs2", Late(t, 0.03f), 0.5f, 0.9f, 0.95f, -55, 1.25f);
		Small(p, "fly3", "abdomen3", "head3", "legs3", Late(t, 0.012f), 0.5f, 0, 0.85f, -32, 1);
		Small(p, "fly4", "abdomen4", "head4", "legs4", Late(t, 0.042f), -0.2f, -0.1f, 1.15f, 58, 1.1f);
	}

	/// The same course, this many seconds later, but over in time.
	static float Late(float t, float by) => t < by ? 0 : t < 0.5f ? t - by : t - by * (0.9f - t) / 0.4f;

	static void Front(Poser p, string leg, string shank, float t, float f) {
		float o = push.At(t) + f * 0.3f, c = 1 - f;
		ref var a = ref p[leg]; ref var b = ref p[shank];
		a.Move(f * 0.3f, f * -0.5f, o); // clear of the eye above it
		a.Turn(turnF.At(t) - f * 20, thigh.At(t) * c - f * 2, spread.At(t) * c + f * 4);
		b.Turn(0, shin.At(t) * c - f * 62, clasp.At(t) * c - f * 14); b.SY *= 1 + o * 0.2f + f * 0.2f;
	}
	static void Hind(Poser p, string leg, string shank, float t, float f) {
		p[leg].Turn(0, trail.At(t) * f, tuck.At(t)); p[shank].Turn(0, trail.At(Late(t, 0.025f)) * f * 0.7f, tuck.At(Late(t, 0.02f)) * 0.8f);
	}
	static void Small(Poser p, string fly, string abdomen, string head, string legs, float t, float side, float high, float far, float turn, float wild) {
		float n = near.At(t); if (n < 0) { n *= wild; high *= 0.5f; }
		ref var j = ref p[fly];
		j.Move(-(n < 0 ? Math.Sign(side) : side) * n, rise.At(t) * wild - high * n, dart.At(t) * far); j.Turn(turn * face.At(t), nose.At(t), -Math.Sign(side) * n * 6);
		p[abdomen].Pitch += tail.At(Late(t, 0.02f)) * 0.8f; p[head].Pitch -= nose.At(t) * 0.5f; p[legs].Pitch += swing.At(t);
	}
	static readonly Curve swing = new Curve(0, 0, 0.09f, 12, 0.2f, -38, 0.25f, -34, 0.45f, 20, 0.65f, -8, 0.9f, 0);
}
}
