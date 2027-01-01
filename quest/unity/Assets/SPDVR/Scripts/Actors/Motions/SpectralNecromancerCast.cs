// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: 5 thin arms grow level out of the sides, claws limp; 6 the forearms swing up; 7 they stand beside the head, claws curved in; 8 the claws flash white; 0.4 s.
/// Must be exactly in SpectralNecromancerMoves.Peak (and nothing else) at Hit: there the charging takes over. So every curve has its value of Peak at 0.4, mostly 0.
/// 0-0.12 s: the shadow draws together and sinks, hood bowed, eyes narrow, while the arms grow level out of its sides, claws hanging. 0.12-0.34: it rears up, the elbows lead, the
/// forearms whip up in an arc, wrists and claws drag behind and snap open, its right a little before its left; rags and hood tip are dragged along. 0.3-0.4: for a moment
/// they are horns, curved in over the hood, and light up so: the pose is Peak. After it: the eyes flare, the claws close in once more, the light dies, they go limp, the arms sink and melt into the body (0.86), which sags, sways and settles, rags and tip last.
sealed class SpectralNecromancerCast : Motion {
	public SpectralNecromancerCast() { Length = 1.1f; Hit = 0.4f; Calm = 1; Frames = new[] { 5, 6, 7, 8, 0 }; Fps = 10; }

	static readonly Curve
		// the body
		rise = new Curve(0, 0, 0.11f, -0.5f, 0.3f, 1.3f, 0.4f, 0.5f, 0.46f, 0.6f, 0.72f, -0.3f, 0.92f, 0.15f, 1.1f, 0),
		tall = new Curve(0, 1, 0.11f, 0.87f, 0.28f, 1.09f, 0.4f, 1, 0.46f, 1, 0.72f, 0.92f, 0.92f, 1.015f, 1.1f, 1),
		wide = new Curve(0, 1, 0.11f, 0.94f, 0.28f, 0.96f, 0.4f, 1, 0.46f, 1, 0.72f, 1.04f, 0.92f, 0.995f, 1.1f, 1),
		lean = new Curve(0, 0, 0.11f, 9, 0.28f, -9, 0.4f, -4, 0.46f, -4, 0.7f, 6, 0.92f, -1.5f, 1.1f, 0),
		trail = new Curve(0, 0, 0.13f, -7, 0.31f, 13, 0.4f, 4, 0.47f, 4, 0.75f, -8, 0.95f, 4, 1.1f, 0),
		twist = new Curve(0, 0, 0.1f, 5, 0.25f, -8, 0.4f, 0, 0.45f, 0, 0.68f, 5, 0.9f, -1.5f, 1.1f, 0),
		sway = new Curve(0, 0, 0.1f, -2, 0.24f, 3, 0.4f, 0, 0.45f, 0, 0.7f, -5, 0.92f, 2.5f, 1.1f, 0),
		nod = new Curve(0, 0, 0.13f, 16, 0.3f, -7, 0.4f, 6, 0.46f, 6, 0.74f, 13, 0.95f, -2, 1.1f, 0),
		tip = new Curve(0, 0, 0.14f, 12, 0.24f, -10, 0.34f, 16, 0.4f, 0, 0.47f, 0, 0.66f, 20, 0.85f, -12, 1, 6, 1.1f, 0),
		eyes = new Curve(0, 1, 0.11f, 0.5f, 0.3f, 1.3f, 0.4f, 1, 0.46f, 1.5f, 0.58f, 1.3f, 0.75f, 0.6f, 0.95f, 1, 1.1f, 1),
		rags = new Curve(0, 0, 0.1f, 16, 0.25f, -5, 0.33f, -24, 0.4f, 0, 0.46f, 0, 0.64f, -22, 0.82f, 14, 0.96f, -8, 1.07f, 0),
		// the arms
		show = new Curve(0, 0, 0.1f, 1, 0.64f, 1, 0.86f, 0),
		light = new Curve(0.305f, 0, 0.33f, 1, 0.56f, 1, 0.59f, 0),
		flare = new Curve(0.3f, 1, 0.34f, 1.12f, 0.4f, 1, 0.46f, 1.22f, 0.6f, 1),
		later = new Curve(0, 0, 0.14f, 0.03f, 0.3f, 0.022f, 0.4f, 0, 0.45f, 0, 0.62f, 0.035f, 0.86f, 0),
		side = new Curve(0, 34, 0.12f, 36, 0.22f, 27, 0.33f, 42, 0.4f, 32, 0.46f, 32, 0.54f, 40, 0.66f, 40, 0.86f, 30),
		arm = new Curve(0, 14, 0.12f, 8, 0.24f, -16, 0.33f, -6, 0.4f, 0, 0.46f, 0, 0.55f, -5, 0.74f, 26, 0.86f, 40),
		fore = new Curve(0, 87, 0.13f, 78, 0.24f, 52, 0.32f, -6, 0.4f, 0, 0.45f, 0, 0.53f, -5, 0.74f, 78, 0.86f, 95),
		hand = new Curve(0, 35, 0.12f, 44, 0.22f, 74, 0.32f, -24, 0.4f, -52, 0.44f, -52, 0.52f, -38, 0.65f, 50, 0.74f, 42, 0.86f, 65),
		claw = new Curve(0, 0, 0.12f, 4, 0.24f, 24, 0.33f, -30, 0.4f, 0, 0.45f, 0, 0.53f, -12, 0.66f, 26, 0.75f, 8, 0.86f, 35);
	static readonly string[] ragNames = { "rag1", "rag2", "rag3", "rag4", "rag5", "rag6", "rag7" };

	public override void Pose(Poser p, float t) {
		float w = wide.At(t), pitch = lean.At(t), e = eyes.At(t);
		ref var torso = ref p["torso"];
		torso.Y += rise.At(t); torso.Size(w, tall.At(t), w); torso.Turn(twist.At(t), pitch, sway.At(t));
		p["skirt"].Turn(-twist.At(t) * 0.7f, trail.At(t), -sway.At(t) * 1.6f);
		p["head"].Turn(-twist.At(t) * 0.8f, nod.At(t), -sway.At(t) * 0.5f);
		p["tip"].Pitch += tip.At(t);
		p["eyeR"].Size(1 + (e - 1) * 0.5f, e, 1); p["eyeL"].Size(1 + (e - 1) * 0.5f, e, 1);
		// the rags: a wave from front to back, which is gathered at the peak
		for (int i = 0; i < 7; i++) {
			float late = (i > 3 ? 7 - i : i) * 0.9f + (i > 3 ? 0.5f : 0);
			p[ragNames[i]].Pitch += rags.At(t - later.At(t) * late * 0.6f) * (0.8f + 0.07f * i);
		}

		SpectralNecromancerMoves.Arms(p, show.At(t));
		SpectralNecromancerMoves.Light(p, light.At(t));
		// claws swell with their light, both together, or the black would show through the white
		float f = flare.At(t);
		p["tipR1"].Size(f); p["tipR2"].Size(f); p["tipR3"].Size(f); p["clawR4"].Size(f);
		p["tipL1"].Size(f); p["tipL2"].Size(f); p["tipL3"].Size(f); p["clawL4"].Size(f);
		float l = t - later.At(t);
		p["armR"].Turn(side.At(t), arm.At(t)); p["armL"].Turn(side.At(l), arm.At(l));
		p["foreR"].Pitch += fore.At(t); p["foreL"].Pitch += fore.At(l);
		p["handR"].Pitch += hand.At(t); p["handL"].Pitch += hand.At(l);
		float c1 = claw.At(t), c2 = claw.At(l);
		p["clawR1"].Pitch += c1; p["clawR2"].Pitch += c1 * 0.85f; p["clawR3"].Pitch += c1 * 1.1f; p["clawR4"].Pitch += c1 * 0.5f;
		p["clawL1"].Pitch += c2 * 1.1f; p["clawL2"].Pitch += c2; p["clawL3"].Pitch += c2 * 0.85f; p["clawL4"].Pitch += c2 * 0.5f;
		p["tipR1"].Pitch += c1 * 0.6f; p["tipR2"].Pitch += c1 * 0.7f; p["tipR3"].Pitch += c1 * 0.6f;
		p["tipL1"].Pitch += c2 * 0.7f; p["tipL2"].Pitch += c2 * 0.6f; p["tipL3"].Pitch += c2 * 0.7f;
	}
}
}
