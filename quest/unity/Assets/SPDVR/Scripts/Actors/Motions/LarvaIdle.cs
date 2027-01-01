// VR Pixel Dungeon. Copyright (C) 2026 the VR Pixel Dungeon contributors.
// Free software under the GNU General Public License, version 3 or later; see LICENSE.txt. No warranty.
namespace SPDVR.Actors {

/// Original: frames 4 (1 s) and 5 (0.4 s). The rear lies still, the front stands reared; now and then neck and head stretch up by a pixel and sink back, sniffing.
/// Here three of those rounds make one loop. All the while it breathes: a swelling runs through the fat from the tail to the neck, three breaths to one sway,
/// and the reared front sways in a small flat arc while the head turns against it and keeps looking ahead. Every 1.4 s it gathers itself, stretches up from the
/// middle ring by ring, the head last, holds, and sinks back a little too far. The first and the third stretch are small; in the second, the big one, it peers to
/// one side and then to the other with its maw ajar, and the pincers snap twice;
/// in the small ones it only cocks its head and sniffs. The claws on the chest fidget in turn; the tail curls and wags late.
sealed class LarvaIdle : Motion {
	public LarvaIdle() { Length = 4.2f; Frames = new[] { 4, 4, 4, 4, 4, 5, 5 }; Fps = 5; }

	// these begin Start seconds into the loop, so that the last stretch can sink back beyond its end
	const float Start = 0.35f;
	static readonly Curve
		stretch = new Curve(0, 0, 0.35f, 0, 0.5f, -0.16f, 0.74f, 0.62f, 1.0f, 0.58f, 1.3f, -0.1f, 1.5f, 0, 1.6f, -0.25f, 1.9f, 1, 2.3f, 0.92f, 2.66f, 1, 3.0f, -0.14f, 3.15f, -0.05f, 3.26f, -0.12f, 3.5f, 0.5f, 3.78f, 0.46f, 4.06f, -0.08f, 4.2f, 0),
		look = new Curve(0, 0, 1.65f, 0, 1.98f, 1, 2.16f, 0.94f, 2.58f, -1, 2.74f, -0.94f, 3.14f, 0.08f, 3.35f, 0, 4.2f, 0),
		maw = new Curve(0, 0, 0.6f, 0, 0.8f, 0.3f, 1.05f, 0, 1.75f, 0, 2.0f, 1, 2.2f, 0.45f, 2.45f, 0.95f, 2.85f, 0, 3.4f, 0, 3.6f, 0.25f, 3.85f, 0, 4.2f, 0),
		sniff = new Curve(0, 0, 0.68f, 0, 0.78f, -1, 0.87f, 0.5f, 0.97f, -0.9f, 1.15f, 0.2f, 1.3f, 0, 3.5f, 0, 3.64f, -0.8f, 3.8f, 0.3f, 3.95f, 0, 4.2f, 0),
		cock = new Curve(0, 0, 0.55f, 0, 0.8f, -0.5f, 1.0f, -0.45f, 1.35f, 0, 3.3f, 0, 3.58f, 1, 3.82f, 0.9f, 4.15f, 0, 4.2f, 0),
		snap = new Curve(0, 0, 1.75f, 0, 1.98f, 1, 2.1f, -0.5f, 2.3f, 0.2f, 2.5f, 1, 2.62f, -0.5f, 2.9f, 0, 4.2f, 0);

	float Late(Curve c, float t, float delay) { t -= Start + delay; return c.At(t < 0 ? t + Length : t); }

	public override void Pose(Poser p, float t) {
		// breathing: three breaths per loop, tail first
		p["ring0"].Size(1 + Breath(t, 0) * 0.09f, 1 + Breath(t, 0) * 0.09f, 1);
		p["ring1"].Size(1 + Breath(t, 0.1f) * 0.03f, 1 + Breath(t, 0.1f) * 0.03f, 1);
		Fat(p, "fat2", Breath(t, 0.2f), 0.09f, 0);
		Fat(p, "fat3", Breath(t, 0.31f), 0.1f, Late(stretch, t, 0));
		Fat(p, "fat4", Breath(t, 0.42f), 0.09f, Late(stretch, t, 0.03f));
		Fat(p, "fat5", Breath(t, 0.53f), 0.08f, Late(stretch, t, 0.06f));
		p["ring2"].Move(0, 0.1f + Breath(t, 0.25f) * 0.2f, 0); // the belly rises as it fills

		// the sway, once per loop, each ring a little later; the stretch, from below upwards
		float turned = 0, leant = 0, bowed = 0;
		Spine(p, "ring3", t, 0, 3, 4, -7, 0.2f, 0, ref turned, ref leant, ref bowed);
		Spine(p, "ring4", t, 0.03f, 3, 5, -7, 0.42f, 4, ref turned, ref leant, ref bowed);
		Spine(p, "ring5", t, 0.06f, 2.5f, 4.5f, -2, 0.45f, 7, ref turned, ref leant, ref bowed);
		Spine(p, "ring6", t, 0.09f, 2, 3, 2, 0.42f, 9, ref turned, ref leant, ref bowed);

		// the head comes last, sniffs at the top of the small stretches, cocked to a side, and looks ahead, whatever the neck does
		float up = Late(stretch, t, 0.12f), side = Late(look, t, 0.05f), open = Late(maw, t, 0.05f), bite = Late(snap, t, 0.05f);
		p["head"].Turn(-turned * 0.85f + side * 20, -bowed * 0.8f - up * 7 + Late(sniff, t, 0.08f) * 5, -leant * 0.8f - side * 7 + Late(cock, t, 0.06f) * 11);
		p["head"].Move(0, up * 0.3f, 0);
		p["jaw"].Pitch += 3 + Breath(t, 0.65f) * 3 + open * 26;
		p["pincerR"].Yaw += Wave.Of(t, Length, 3, 0.3f) * 4 + bite * 24;
		p["pincerL"].Yaw += Wave.Of(t, Length, 3, 0.45f) * 4 + Late(snap, t, 0.09f) * 24;

		// the claws fidget in turn
		p["claws4"].Turn(Wave.Of(t, Length, 4, 0) * 9, -6 + Wave.Of(t, Length, 3, 0.2f) * 7, Wave.Of(t, Length, 5, 0.1f) * 11);
		p["claws5"].Turn(Wave.Of(t, Length, 4, 0.35f) * 9, -5 + Wave.Of(t, Length, 3, 0.5f) * 8, Wave.Of(t, Length, 5, 0.45f) * 11);
		p["claws6"].Turn(Wave.Of(t, Length, 4, 0.7f) * 7, 3 + open * 12 + Wave.Of(t, Length, 3, 0.8f) * 5, Wave.Of(t, Length, 5, 0.8f) * 8);

		// the tail answers, late
		float lift = Late(stretch, t, 0.22f);
		p["ring1"].Turn(Wave.Of(t, Length, 1, 0.6f) * 7, lift * 3);
		p["ring0"].Turn(Wave.Of(t, Length, 1, 0.48f) * 12, 3 + Late(stretch, t, 0.3f) * 9);
		p["ring0"].Move(0, 0.1f + Breath(t, 0) * 0.13f, 0); // swells upwards, not into the floor
	}

	float Breath(float t, float late) => Wave.Of(t, Length, 3, -late);

	/// A ring's flesh: round with breath, drawn thin and long by the stretch.
	static void Fat(Poser p, string fat, float breath, float much, float up) {
		float girth = (1 + breath * much) * (1 - up * 0.05f);
		p[fat].Size(girth, girth, 1 + breath * 0.03f + up * 0.1f);
	}

	void Spine(Poser p, string ring, float t, float late, float yaw, float roll, float back, float rise, float turn, ref float turned, ref float leant, ref float bowed) {
		float up = Late(stretch, t, late), s = Wave.Of(t - late * 2, Length), c = Wave.Of(t - late * 2, Length, 2, 0.1f);
		float y = s * yaw + Late(look, t, late) * turn, r = s * roll, b = up * back + c * 1.2f;
		p[ring].Turn(y, b, r); p[ring].Move(0, up * rise, 0);
		turned += s * yaw; leant += r; bowed += b;
	}
}
}
