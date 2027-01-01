// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// From afar: earth magic that hurls a boulder. Original: 2 3 0 at 12 fps: both arms flung out to the sides (0 to 0.08 s), then the near arm sweeps flat across the
/// belly towards the target (to 0.17 s), then it stands again. The boulder flies from where it lay as soon as this begins; Hit is the middle of the sweep.
/// Two open paws, no tool, rock that obeys. 0 to 0.06: it rears up, both arms fly up and out with spread claws, jaw and eye sockets open and glow, earth swells in its
/// palms and the loose stones jump off the floor. To 0.12: knees, torso, shoulders, elbows throw everything forward: the left paw sweeps in flat across the belly and
/// ahead, the right one a little behind it, and the stones shoot away in front of the claws. To 0.32 it leans into it with trembling arms and sunken knees, while
/// the stones spin, fan out and crumble to nothing (gone by 0.45). Then it straightens a little too far, the left arm sinks, then the right one; the glow in the mask dies last, and mane,
/// slabs, ears and tail swing out.
sealed class GnollGeomancerZap : Motion {
	public GnollGeomancerZap() { Length = 1.1f; Hit = 0.12f; Frames = new[] { 2, 3, 0 }; Fps = 12; }

	static readonly Curve
		// hips
		ahead = new Curve(0, 0, 0.045f, -1.1f, 0.115f, 2.1f, 0.18f, 2, 0.32f, 1.8f, 0.6f, -0.5f, 0.9f, 0),
		down = new Curve(0, 0, 0.055f, 0.6f, 0.12f, -0.8f, 0.18f, -1.2f, 0.32f, -1, 0.58f, 0.25f, 0.85f, 0),
		// torso; the head undoes most of it, so the mask stays on the target
		bow = new Curve(0, 0, 0.048f, -19, 0.115f, 10, 0.18f, 10, 0.3f, 11, 0.34f, 9, 0.6f, -9, 0.85f, 1.5f, 1.02f, 0),
		twist = new Curve(0, 0, 0.045f, -10, 0.11f, 18, 0.18f, 22, 0.32f, 18, 0.62f, -4, 0.88f, 0),
		lean = new Curve(0, 0, 0.055f, 2, 0.16f, -6, 0.32f, -5, 0.62f, 1.5f, 0.9f, 0),
		chin = new Curve(0, 0, 0.055f, -8, 0.12f, -5, 0.18f, -4, 0.32f, -6, 0.6f, -3, 0.78f, 5, 1.05f, 0),
		jaw = new Curve(0, 0, 0.055f, 20, 0.12f, 14, 0.17f, 16, 0.3f, 14, 0.46f, 4, 0.58f, 8, 0.8f, 0),
		// the left arm: out to the side, then flat across the belly and ahead
		raiseL = new Curve(0, 0, 0.02f, -14, 0.05f, -36, 0.085f, -54, 0.12f, -70, 0.32f, -67, 0.48f, -40, 0.7f, 9, 0.94f, 0),
		wideL = new Curve(0, 0, 0.018f, 21, 0.036f, 48, 0.05f, 58, 0.063f, 51, 0.085f, 28, 0.108f, 3, 0.125f, -7, 0.17f, -15, 0.32f, -11, 0.48f, -3, 0.7f, 5, 0.9f, 0),
		elbowL = new Curve(0, 0, 0.05f, -18, 0.07f, -14, 0.12f, 27, 0.16f, 31, 0.32f, 27, 0.5f, -10, 0.74f, 4, 0.95f, 0),
		wristL = new Curve(0, 0, 0.055f, 20, 0.13f, -8, 0.32f, -10, 0.52f, 14, 0.76f, -5, 0.95f, 0),
		// the right one, a little behind
		raiseR = new Curve(0, 0, 0.02f, -14, 0.052f, -36, 0.09f, -62, 0.13f, -86, 0.36f, -82, 0.56f, -44, 0.82f, 7, 1.02f, 0),
		wideR = new Curve(0, 0, 0.018f, -20, 0.038f, -53, 0.055f, -68, 0.072f, -60, 0.095f, -38, 0.118f, -18, 0.135f, -12, 0.2f, -8, 0.36f, -9, 0.56f, -13, 0.82f, -3, 1.02f, 0),
		elbowR = new Curve(0, 0, 0.055f, -20, 0.075f, -14, 0.13f, 30, 0.17f, 35, 0.36f, 31, 0.6f, -14, 0.86f, 5, 1.05f, 0),
		wristR = new Curve(0, 0, 0.06f, 26, 0.135f, -8, 0.36f, -12, 0.62f, 14, 0.88f, -5, 1.05f, 0),
		claws = new Curve(0, 0, 0.05f, -45, 0.11f, -20, 0.14f, -40, 0.34f, -30, 0.5f, 24, 0.75f, -6, 0.95f, 0),
		push = new Curve(0, 0, 0.055f, -0.6f, 0.12f, 1.3f, 0.32f, 1.2f, 0.55f, 0),
		strain = new Curve(0, 0, 0.11f, 0, 0.16f, 1, 0.3f, 0.8f, 0.42f, 0, 1, 0),
		clod = new Curve(0, 0, 0.05f, 0.85f, 0.08f, 0.8f, 0.15f, 0, 1, 0),
		glow = new Curve(0, 0, 0.035f, 1, 0.12f, 1.25f, 0.2f, 1, 0.34f, 1.1f, 0.55f, 0.85f, 0.8f, 0),
		drag = new Curve(0, 0, 0.055f, 16, 0.12f, -28, 0.2f, 20, 0.33f, -4, 0.5f, 12, 0.68f, -9, 0.85f, 4, 1, 0),
		// the stones: size, height over the floor, and the way ahead (0..1)
		size = new Curve(0, 0, 0.045f, 0.9f, 0.13f, 0.88f, 0.25f, 0.7f, 0.42f, 0),
		hop = new Curve(0, -0.3f, 0.06f, 0.8f, 0.12f, 1, 0.38f, 1.2f),
		way = new Curve(0, 0, 0.05f, -0.05f, 0.12f, 0.6f, 0.2f, 0.88f, 0.38f, 1);

	static readonly string[] rocks = { "rock1", "rock2", "rock3", "rock4", "rock5" };
	/// For each stone: late by s, height, sideways, ahead, turns in degrees.
	static readonly float[] late = { 0.03f, 0.045f, 0.01f, 0.02f, 0 }, high = { 5.5f, 6.5f, 2.8f, 3.8f, 3.4f }, aside = { -5, 5, -5.5f, 5, -1.5f }, far = { 18, 18.5f, 15, 15, 14 }, spin = { 500, -420, -620, 560, 380 };

	public override void Pose(Poser p, float t) {
		float b = bow.At(t), w = twist.At(t), l = lean.At(t), z = ahead.At(t), y = down.At(t), s = strain.At(t), soft = p.Row == 1 ? 0.4f : 1;
		float shake = Wave.Free(t, 19) * s, shake2 = Wave.Free(t, 23, 0.3f) * s;
		p["body"].Move(0, y, z);
		p.Plant("legR", "shinR", "footR"); p.Plant("legL", "shinL", "footL");
		p["torso"].Turn(w, b + shake * 0.6f, l);
		p["head"].Turn(-w * 0.9f, -b * 0.8f + chin.At(t) + shake2 * 0.7f, -l * 0.8f);
		p["jaw"].Pitch += jaw.At(t) + shake * 2;
		float e = glow.At(t); if (e > 0.02f) { p["eyes"].Show = 1; p["eyes"].Size(1, e, 1); } // it opens in the sockets and closes to slits

		p["armL"].Z += push.At(t); p["armR"].Z += push.At(t - 0.01f);
		p["armL"].Turn(0, raiseL.At(t) + shake * 2.2f, wideL.At(t) + shake2 * 1.5f); p["foreL"].Pitch += elbowL.At(t) + shake2 * 2; p["handL"].Pitch += wristL.At(t);
		p["armR"].Turn(0, raiseR.At(t) + shake2 * 2.2f, wideR.At(t) - shake * 1.5f); p["foreR"].Pitch += elbowR.At(t) + shake * 2; p["handR"].Pitch += wristR.At(t);
		p["clawsL"].Pitch += claws.At(t) + shake2 * 5; p["clawsR"].Pitch += claws.At(t - 0.02f) + shake * 5;
		p["clodL"].Show = clod.At(t); p["clodR"].Show = clod.At(t - 0.01f);

		for (int i = 0; i < 5; i++) { // they belong to the floor, not to the body that moves over it
			float u = t - late[i] * 0.6f, g = way.At(u);
			ref var r = ref p[rocks[i]];
			r.Show = size.At(u);
			r.Move(aside[i] * g, high[i] * hop.At(u) - y, far[i] * g - z);
			r.Turn(spin[i] * t, spin[i] * 0.7f * t);
		}

		// late, from front to back
		p["crest1"].Pitch += soft * drag.At(t); p["crest2"].Pitch += soft * 0.9f * drag.At(t - 0.02f); p["crest3"].Pitch += soft * 0.8f * drag.At(t - 0.035f);
		p["mane1"].Pitch += soft * 0.8f * drag.At(t - 0.03f); p["mane2"].Pitch += soft * 0.9f * drag.At(t - 0.05f); p["mane3"].Pitch += soft * drag.At(t - 0.07f);
		p["earR"].Turn(0, drag.At(t - 0.01f)); p["earL"].Turn(0, 0.85f * drag.At(t - 0.03f));
		p["cheekR"].Roll -= 0.3f * drag.At(t - 0.02f); p["cheekL"].Roll += 0.3f * drag.At(t - 0.03f);
		p["slabR"].Turn(0, 0.2f * drag.At(t - 0.03f), 2 * shake); p["slabL"].Turn(0, 0.2f * drag.At(t - 0.045f), 2 * shake2);
		p["tail1"].Turn(-0.7f * twist.At(t - 0.05f), 1.1f * drag.At(t - 0.05f)); p["tail2"].Turn(-0.8f * twist.At(t - 0.09f), 1.2f * drag.At(t - 0.09f));
	}
}
}
