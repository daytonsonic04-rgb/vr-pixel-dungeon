// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
using System;

namespace SPDVR.Actors {

/// Original: 7 8 at 5 fps until the wraith is there: claws up beside the head, flashing on and off.
/// 0-0.4 s up into SpectralNecromancerMoves.Peak (exactly, at 0.4), moving as the cast does: it shrinks together while the arms grow out of its sides, then rears up and whips the forearms upright.
/// 0.4-1.7 holding it, with a course that repeats EVERY 0.4 s (the game shows only one round of it, over and over, see Charging). First half (7): the white runs back out of the
///   claws, and they clench one after another, as if they gathered threads out of the floor; the shadow is pulled down by them and bows. Second half (8): the claws spring open
///   one after another, bend in over the hood like horns and flare up, the body jerks upwards, a gust from below blows skirt and rags out, from the front round to the back. The forearms pull against each other,
///   and the left claws play in the opposite order. At the start of a round all of it is at Peak; the trembling comes from p.Time and is still at that moment.
/// 1.7-2.5 released, out of the middle of a round: one last flash that dies at once, then the claws fall limp, the forearms sink, the arms melt into the body (2.3), which sags, sways and settles; rags and
///   hood tip come last.
sealed class SpectralNecromancerCharge : Motion {
	public SpectralNecromancerCharge() { Length = 2.5f; Hit = 0.4f; Calm = 1; Frames = new[] { 5, 6, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 7, 8, 0 }; Fps = 5; }

	// the way up (as SpectralNecromancerCast) and down; from 0.4 to 1.7 all of these stand at the values of Peak
	static readonly Curve
		rise = new Curve(0, 0, 0.11f, -0.5f, 0.3f, 1.3f, 0.4f, 0.5f, 1.7f, 0.5f, 2.12f, -0.5f, 2.34f, 0.15f, 2.5f, 0),
		tall = new Curve(0, 1, 0.11f, 0.87f, 0.28f, 1.09f, 0.4f, 1, 1.7f, 1, 2.12f, 0.9f, 2.34f, 1.02f, 2.5f, 1),
		wide = new Curve(0, 1, 0.11f, 0.94f, 0.28f, 0.96f, 0.4f, 1, 1.7f, 1, 2.12f, 1.05f, 2.34f, 0.99f, 2.5f, 1),
		lean = new Curve(0, 0, 0.11f, 9, 0.28f, -9, 0.4f, -4, 1.7f, -4, 1.82f, -6, 2.12f, 7, 2.34f, -1.5f, 2.5f, 0),
		trail = new Curve(0, 0, 0.13f, -7, 0.31f, 13, 0.4f, 4, 1.7f, 4, 1.87f, 8, 2.17f, -9, 2.38f, 4, 2.5f, 0),
		twist = new Curve(0, 0, 0.1f, 5, 0.25f, -8, 0.4f, 0, 1.7f, 0, 2.08f, 6, 2.32f, -2, 2.5f, 0),
		sway = new Curve(0, 0, 0.1f, -2, 0.24f, 3, 0.4f, 0, 1.7f, 0, 2.1f, -5, 2.34f, 2.5f, 2.5f, 0),
		nod = new Curve(0, 0, 0.13f, 16, 0.3f, -7, 0.4f, 6, 1.7f, 6, 1.84f, 2, 2.16f, 15, 2.38f, -2, 2.5f, 0),
		tip = new Curve(0, 0, 0.14f, 12, 0.24f, -10, 0.34f, 16, 0.4f, 0, 1.7f, 0, 1.86f, -8, 2.08f, 20, 2.26f, -12, 2.4f, 6, 2.5f, 0),
		eyes = new Curve(0, 1, 0.11f, 0.5f, 0.3f, 1.3f, 0.4f, 1, 1.7f, 1, 2.1f, 0.45f, 2.38f, 1, 2.5f, 1),
		rags = new Curve(0, 0, 0.1f, 16, 0.25f, -5, 0.33f, -24, 0.4f, 0, 1.7f, 0, 1.85f, 8, 2.06f, -24, 2.24f, 14, 2.38f, -8, 2.47f, 0),
		show = new Curve(0, 0, 0.1f, 1, 2.02f, 1, 2.32f, 0),
		later = new Curve(0, 0, 0.14f, 0.03f, 0.3f, 0.022f, 0.4f, 0, 1.7f, 0, 1.95f, 0.045f, 2.32f, 0),
		side = new Curve(0, 34, 0.12f, 36, 0.22f, 27, 0.33f, 42, 0.4f, 32, 1.7f, 32, 1.84f, 38, 2.06f, 40, 2.32f, 30),
		arm = new Curve(0, 14, 0.12f, 12, 0.24f, -16, 0.33f, -6, 0.4f, 0, 1.7f, 0, 1.84f, -5, 2.14f, 26, 2.32f, 40),
		fore = new Curve(0, 87, 0.13f, 78, 0.24f, 52, 0.32f, -6, 0.4f, 0, 1.7f, 0, 1.82f, -4, 2.12f, 78, 2.32f, 95),
		hand = new Curve(0, 35, 0.12f, 52, 0.22f, 74, 0.32f, -24, 0.4f, -52, 1.7f, -52, 1.8f, -40, 1.98f, 52, 2.14f, 42, 2.32f, 65),
		claw = new Curve(0, 0, 0.12f, 4, 0.24f, 24, 0.33f, -30, 0.4f, 0, 1.7f, 0, 1.8f, 0, 2, 30, 2.14f, 10, 2.32f, 35),
		hold = new Curve(1.7f, 1, 2.02f, 0), lamp = new Curve(1.84f, 1, 1.98f, 0);

	// one round, 0..1; all but the light are 0 at both ends
	static readonly Curve
		glow = new Curve(0, 1, 0.05f, 1, 0.19f, 0, 0.48f, 0, 0.6f, 1.35f, 0.74f, 1.2f, 0.88f, 1, 1, 1),
		// how the claws clench (1) and spring open (-0.5); each has its own start, the last at 0.24
		pull = new Curve(0, 0, 0.3f, 1, 0.38f, 0.9f, 0.56f, -0.2f, 0.76f, 0),
		// the body: down with the pull, up with the flare
		heave = new Curve(0, 0, 0.34f, -1, 0.66f, 1, 1, 0),
		// the gust under the hem; the rags start one after another, the last at 0.2
		gust = new Curve(0, 0, 0.2f, -0.3f, 0.5f, 1, 0.8f, 0);
	static readonly string[] ragNames = { "rag1", "rag2", "rag3", "rag4", "rag5", "rag6", "rag7" };
	static readonly string[] clawsR = { "clawR1", "clawR2", "clawR3", "clawR4" }, clawsL = { "clawL1", "clawL2", "clawL3", "clawL4" },
		tipsR = { "tipR1", "tipR2", "tipR3" }, tipsL = { "tipL1", "tipL2", "tipL3" },
		lightsR = { "lightR1", "lightR2", "lightR3", "lightR4" }, lightsL = { "lightL1", "lightL2", "lightL3", "lightL4" };

	public override void Pose(Poser p, float t) {
		float on = t < 0.4f ? 0 : hold.At(t), round = t < 0.4f ? 0 : (t - 0.4f) / 0.4f, time = p.Time + p.Seed * 7;
		round -= (float)Math.Floor(round);
		float shake = on * (1 - Wave.Of(round, 1, 1, 0.25f)) / 2, h = on * heave.At(round), flare = Math.Max(0, h);

		float w = wide.At(t) * (1 - 0.025f * h), e = eyes.At(t) * (1 + 0.35f * h), pitch = lean.At(t) - 3.5f * h, turn = twist.At(t) + 2.5f * shake * Wave.Flicker(time, 1.6f, 1), lop = sway.At(t) + 1.5f * shake * Wave.Flicker(time, 1.9f, 2);
		ref var torso = ref p["torso"];
		torso.Y += rise.At(t) + 0.45f * h; torso.Size(w, tall.At(t) * (1 + 0.045f * h), w); torso.Turn(turn, pitch, lop);
		p["skirt"].Turn(-turn * 0.7f, trail.At(t) + 4 * h, -lop * 1.6f);
		float blow = on * gust.At(round);
		p["skirt"].Size(1 + 0.07f * blow, 1, 1 + 0.07f * blow);
		p["head"].Turn(-turn * 0.8f, nod.At(t) - 5 * on * heave.At(round * 1.08f - 0.08f), -lop * 0.5f);
		p["tip"].Pitch += tip.At(t) + 13 * on * gust.At(round * 1.15f - 0.15f);
		p["collar"].Y += 0.15f * h;
		p["eyeR"].Size(1 + (e - 1) * 0.5f, e, 1); p["eyeL"].Size(1 + (e - 1) * 0.5f, e, 1);
		for (int i = 0; i < 7; i++) {
			float back = i > 3 ? 7 - i : i, late = back * 0.9f + (i > 3 ? 0.5f : 0), g = on * gust.At(round - back * 0.06f - (i > 3 ? 0.02f : 0));
			ref var rag = ref p[ragNames[i]];
			rag.Turn(7 * shake * Wave.Flicker(time, 1.7f, i + 20), rags.At(t - later.At(t) * late * 0.6f) * (0.8f + 0.07f * i) - 33 * g + 6 * shake * Wave.Flicker(time, 2, i + 10));
			rag.Size(1, 1 + 0.12f * g, 1);
		}

		SpectralNecromancerMoves.Arms(p, show.At(t));
		Side(p, t, on, round, h, shake, time, 1, "armR", "foreR", "handR", clawsR, tipsR, lightsR);
		Side(p, t - later.At(t), on, round, h, shake, time, -1, "armL", "foreL", "handL", clawsL, tipsL, lightsL);
	}

	static void Side(Poser p, float t, float on, float round, float h, float shake, float time, int s, string armName, string foreName, string handName, string[] claws, string[] tips, string[] lights) {
		// the forearms pull against each other: one a little in while the other goes out
		float against = on * s * Wave.Of(round, 1), which = s * 3 + 40;
		float wrist = on * heave.At(round * 1.06f - 0.06f); // far back in the flare: the claws stand over the hood like horns
		p[armName].Move(0, 0, -1.8f * (1 - show.At(t))); // melts inside the body, not in front of it
		p[armName].Turn(side.At(t) - 3 * against + 7 * Math.Max(0, wrist), arm.At(t) - 5 * h + 1.5f * shake * Wave.Flicker(time, 2.2f, which));
		p[foreName].Turn(0, fore.At(t) - 5 * h + 6 * against + 2 * shake * Wave.Flicker(time, 2.6f, which + 1));
		p[handName].Turn(0, hand.At(t) - (wrist > 0 ? 10 : 22) * wrist + 3 * shake * Wave.Flicker(time, 3, which + 2));
		float limp = claw.At(t);
		for (int i = 0; i < 4; i++) {
			// right: from the thumb outwards; left: from the outer claw to the thumb
			int order = i == 3 ? 0 : i + 1; if (s < 0) order = 3 - order;
			float c = on * pull.At(round - order * 0.08f);
			p[claws[i]].Pitch += limp * (i == 3 ? 0.5f : 1 - 0.12f * ((i + order) % 3)) + c * (i == 3 ? 26 : 38);
			if (i < 3) p[tips[i]].Pitch += limp * 0.65f + c * 48;
			// the white runs out from the root to the point of the claw, and back; over 1 it swells
			float r = round - order * 0.025f; if (r < 0) r += 1;
			float l = t < 0.4f ? (t - 0.3f) / 0.05f : glow.At(r) * lamp.At(t);
			if (t < 0.4f) l = Math.Max(0, Math.Min(1, l));
			if (l < 0.03f) continue;
			ref var light = ref p[lights[i]];
			light.Show = 1;
			if (l > 1) light.Size(1 + (l - 1) * 1.3f, 1 + (l - 1) * 0.75f, 1 + (l - 1) * 0.75f); else light.Size(1, l, l);
		}
	}
}
}
